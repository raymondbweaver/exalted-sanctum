$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$s    = "$root\server"
if ((Test-Path "$root\exalt-templates\data") -and -not (Test-Path "$s\db\data\exalt_items_weapons.xml")) { throw "The game data from Exalt is not here yet: run 'python get-exalt-assets.py' at the repository root first (README.md, step 3)." }
$vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
$ms = if (Test-Path $vswhere) { & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1 }
if (-not $ms) { throw 'MSBuild not found: install Visual Studio 2026 (Community or Build Tools) with the .NET desktop build tools and the .NET Framework 4.7.2 and 4.8 targeting packs' }
$madeCfg = $false
foreach ($cfg in 'server\server.cfg', 'wServer\wServer.cfg') {
    if (-not (Test-Path "$s\$cfg")) { Copy-Item "$s\$cfg.example" "$s\$cfg"; $madeCfg = $true; Write-Host "Created $s\$cfg from its .example" }
}
if ($madeCfg) {
    Write-Warning "The new cfg files hold CHANGE_ME as the database password. Set the real password in server\server\server.cfg and server\wServer\wServer.cfg before you start the servers. See README.md."
}
& $ms "$s\ExaltedSanctum.sln" /t:Build /p:Configuration=Release /p:RestorePackages=false /p:DownloadNuGetExe=false `
      /v:minimal /nologo /m
if ($LASTEXITCODE -ne 0) { throw 'Server build failed' }
& $ms "$s\ServiceHost\ServiceHost.csproj" /t:Build /p:Configuration=Release /v:minimal /nologo
if ($LASTEXITCODE -ne 0) { throw 'Service build failed' }
& "$PSScriptRoot\sync-data.ps1"
$rel = "$s\bin\Release"
& dotnet publish "$root\platform\Platform.Api" -c Release -o "$rel\platform" --nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'Platform build failed' }
robocopy "$s\maps" "$rel\maps" /E /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { throw 'Copying the maps failed' }
$global:LASTEXITCODE = 0
robocopy "$s\db\schema" "$rel\schema" /MIR /XF README.md /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { throw 'Copying the schema folder failed' }
$global:LASTEXITCODE = 0
robocopy "$root\site" "$rel\site" /MIR /XD downloads .well-known news /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { throw 'Copying the site failed' }
$global:LASTEXITCODE = 0
Copy-Item "$s\deploy\*" $rel -Force
Copy-Item "$root\VERSION" $rel -Force
Write-Host "Built to $rel (servers, platform, site, maps, start.ps1 and stop.ps1)"
# Last modified by raymond at 12:52 AM EST December 6th, 2026
