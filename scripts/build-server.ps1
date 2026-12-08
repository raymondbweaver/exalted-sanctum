$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$s    = "$root\server"
if ((Test-Path "$root\exalt-templates\data") -and -not (Test-Path "$s\db\data\exalt_items_weapons.xml")) { throw "The game data from Exalt is not here yet: run 'python get-exalt-assets.py' at the repository root first (README.md, step 3)." }
$madeCfg = $false
foreach ($cfg in 'server\server.cfg', 'wServer\wServer.cfg') {
    if (-not (Test-Path "$s\$cfg")) { Copy-Item "$s\$cfg.example" "$s\$cfg"; $madeCfg = $true; Write-Host "Created $s\$cfg from its .example" }
}
if ($madeCfg) {
    Write-Warning "The new cfg files hold CHANGE_ME as the database password. Set the real password in server\server\server.cfg and server\wServer\wServer.cfg before you start the servers. See README.md."
}
$rel = "$s\bin\Release"
if (Test-Path $rel) { Get-ChildItem -Path "$rel\*", "$rel\platform\*" -File -Include *.dll, *.pdb -ErrorAction SilentlyContinue | Remove-Item -Force }
foreach ($proj in 'server\AppEngine.csproj', 'wServer\World Server.csproj', 'ServiceHost\ServiceHost.csproj') {
    & dotnet publish "$s\$proj" -c Release -o $rel --nologo -v q
    if ($LASTEXITCODE -ne 0) { throw "Server build failed: $proj" }
}
& dotnet build "$s\Json2Wmap\JSON Map Converter.csproj" -c Release --nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'Map tools build failed' }
foreach ($old in 'server.exe.config', 'wServer.exe.config', 'ExaltedSanctumService.exe.config', 'MySql.Data.dll', 'Ionic.Zlib.dll',
                 'Simplify.Resources.dll', 'Simplify.Windows.Forms.dll', 'Newtonsoft.Json.xml', 'log4net.xml') {
    Remove-Item -LiteralPath "$rel\$old" -ErrorAction SilentlyContinue
}
& "$PSScriptRoot\sync-data.ps1"
& dotnet publish "$root\platform\Platform.Api" -c Release -o "$rel\platform" --nologo -v q
if ($LASTEXITCODE -ne 0) { throw 'Platform build failed' }
robocopy "$s\maps" "$rel\maps" /E /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { throw 'Copying the maps failed' }
$global:LASTEXITCODE = 0
robocopy "$s\db\migrations" "$rel\migrations" /MIR /XF README.md /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { throw 'Copying the migrations folder failed' }
Remove-Item -LiteralPath (Join-Path $rel 'schema') -Recurse -Force -ErrorAction SilentlyContinue
$global:LASTEXITCODE = 0
robocopy "$root\site" "$rel\site" /MIR /XD downloads .well-known news play /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { throw 'Copying the site failed' }
$global:LASTEXITCODE = 0
Copy-Item "$s\deploy\*" $rel -Force
Copy-Item "$root\VERSION" $rel -Force
Write-Host "Built to $rel (servers, platform, site, maps, start.ps1 and stop.ps1)"
# Last modified by raymond at 11:41 AM EST December 8th, 2026
