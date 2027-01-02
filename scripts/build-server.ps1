param([switch]$Force, [switch]$Full, [switch]$Test, [Parameter(ValueFromRemainingArguments = $true)]$Unknown)
$ErrorActionPreference = 'Stop'
if ($Unknown) { Write-Host "Unknown argument: $($Unknown -join ' '). build-server.ps1 takes -Force, -Full and -Test (the test build; or set EXALTEDSANCTUM_TEST_SERVER=1). Nothing was built."; exit 2 }
if ($Test) { $env:EXALTEDSANCTUM_TEST_SERVER = '1' }
$root = Split-Path $PSScriptRoot
$env:MSBUILDDISABLENODEREUSE = '1'; $env:UseSharedCompilation = 'false'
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

$log = Join-Path $root '_local\build-server.log'
New-Item -ItemType Directory -Force (Split-Path $log) | Out-Null
[IO.File]::WriteAllText($log, "build-server $(Get-Date -Format s) test=$([bool]$env:EXALTEDSANCTUM_TEST_SERVER)`r`n")
$sw = [Diagnostics.Stopwatch]::StartNew()
function Step([string]$what, [scriptblock]$run) {
    $eap = $ErrorActionPreference; $ErrorActionPreference = 'Continue'
    $out = @(& $run 2>&1 | ForEach-Object { "$_".Replace("$root\", '') })
    $code = $LASTEXITCODE
    $ErrorActionPreference = $eap
    [IO.File]::AppendAllLines($log, [string[]](@("=== $what (exit $code)") + $out))
    if ($Full) { $out | ForEach-Object { Write-Host $_ } }
    if ($code -ne 0) {
        $err = @($out | Where-Object { $_ -match '(:|^) *error ' } | ForEach-Object { $_ -replace ' \[[^\]]*\.csproj\]$', '' } | Select-Object -Unique -First 15)
        if (-not $err.Count) { $err = @($out | Select-Object -Last 10) }
        $err | ForEach-Object { Write-Host $_ }
        Write-Host "BUILD FAILED: $what. server\bin\Release is not a good build now (old or missing files): test nothing on it. Whole log: $log"
        exit 1
    }
    $global:LASTEXITCODE = 0
    return @($out | Where-Object { $_ -match ': warning ' } | Select-Object -Unique).Count
}

$protocol = "$root\client\Assets\Scripts\Protocol"
function InputStamp {
    $files = @(foreach ($d in $s, "$root\platform", "$root\site", $protocol, "$root\tests\PluginHarness") { Get-ChildItem -LiteralPath $d -Recurse -File -Force -ErrorAction SilentlyContinue | Where-Object { $_.FullName -notmatch '\\(bin|obj)\\' -and $_.FullName -notmatch '\\site\\game\\' } }) +
        @(Get-Item -LiteralPath "$root\VERSION", "$PSScriptRoot\build-server.ps1", "$PSScriptRoot\sync-data.ps1")
    $ticks = [decimal]0; $bytes = [decimal]0
    foreach ($f in $files) { $ticks += $f.LastWriteTimeUtc.Ticks; $bytes += $f.Length }
    return "files=$($files.Count) bytes=$bytes ticks=$ticks test=$([bool]$env:EXALTEDSANCTUM_TEST_SERVER)"
}
$stampFile = Join-Path $rel '.build-stamp'
$startFile = Join-Path $rel '.build-start'
if (Test-Path -LiteralPath $startFile) {
    $prevTicks = 0L
    if ([long]::TryParse(([IO.File]::ReadAllText($startFile).Trim()), [ref]$prevTicks)) {
        $prev = [DateTime]::new($prevTicks, [DateTimeKind]::Utc)
        foreach ($d in $s, "$root\platform", $protocol) {
            Get-ChildItem -LiteralPath $d -Recurse -File -Force -ErrorAction SilentlyContinue |
                Where-Object { $_.Extension -in '.cs', '.csproj', '.props', '.targets', '.resx' -and $_.FullName -notmatch '\\(bin|obj)\\' -and $_.LastWriteTimeUtc -gt $prev } |
                ForEach-Object { $_.LastWriteTimeUtc = [DateTime]::UtcNow }
        }
    }
}
$buildStart = [DateTime]::UtcNow
$stamp = InputStamp
$outputs = 'server.exe', 'wServer.exe', 'ExaltedSanctumService.exe', 'start.ps1', 'platform\Platform.Api.dll'
if (-not $Force -and (Test-Path -LiteralPath $stampFile) -and ([IO.File]::ReadAllText($stampFile).Trim() -eq $stamp) -and
    @($outputs | Where-Object { -not (Test-Path -LiteralPath (Join-Path $rel $_)) }).Count -eq 0) {
    Write-Host "Server build up to date: nothing it reads changed since the last good build in $rel (-Force rebuilds)"
    exit 0
}
& "$PSScriptRoot\release-free.ps1" -Root $root
if ($LASTEXITCODE -ne 0) { exit 1 }
Remove-Item -LiteralPath $stampFile -ErrorAction SilentlyContinue

if (Test-Path $rel) { Get-ChildItem -Path "$rel\*", "$rel\platform\*" -File -Include *.dll, *.pdb -ErrorAction SilentlyContinue | Remove-Item -Force }
$warnings = 0
foreach ($proj in 'server\AppEngine.csproj', 'wServer\World Server.csproj', 'ServiceHost\ServiceHost.csproj') {
    $warnings += Step "Server build: $proj" { & dotnet publish "$s\$proj" -c Release -o $rel --nologo -v q }
}
$warnings += Step 'Map tools build' { & dotnet build "$s\Json2Wmap\JSON Map Converter.csproj" -c Release --nologo -v q }
foreach ($old in 'server.exe.config', 'wServer.exe.config', 'ExaltedSanctumService.exe.config', 'MySql.Data.dll', 'Ionic.Zlib.dll',
                 'Simplify.Resources.dll', 'Simplify.Windows.Forms.dll', 'Newtonsoft.Json.xml', 'log4net.xml') {
    Remove-Item -LiteralPath "$rel\$old" -ErrorAction SilentlyContinue
}
[void](Step 'sync-data' { & "$PSScriptRoot\sync-data.ps1" *>&1 })
Remove-Item -LiteralPath "$rel\platform\wwwroot" -Recurse -Force -ErrorAction SilentlyContinue
$warnings += Step 'Platform build' { & dotnet publish "$root\platform\Platform.Api" -c Release -o "$rel\platform" --nologo -v q }
if (Test-Path -LiteralPath "$root\tests\PluginHarness\PluginHarness.csproj") {
    $checker = "$rel\plugin-checker"
    if (Test-Path -LiteralPath $checker) { Remove-Item -LiteralPath $checker -Recurse -Force }
    $warnings += Step 'Plugin checker build' { & dotnet publish "$root\tests\PluginHarness\PluginHarness.csproj" -c Release -o $checker --artifacts-path "$root\_local\plugin-checker-build" --nologo -v q }
    [void](Step 'Plugin checker data' { & "$checker\PluginHarness.exe" --publish $root "$checker\checker" ([IO.File]::ReadAllText("$root\VERSION").Trim()) --beside-servers })
}
robocopy "$s\maps" "$rel\maps" /E /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { Write-Host "BUILD FAILED: copying the maps (robocopy $LASTEXITCODE)"; exit 1 }
$global:LASTEXITCODE = 0
robocopy "$s\db\migrations" "$rel\migrations" /MIR /XF README.md /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { Write-Host "BUILD FAILED: copying the migrations folder (robocopy $LASTEXITCODE)"; exit 1 }
Remove-Item -LiteralPath (Join-Path $rel 'schema') -Recurse -Force -ErrorAction SilentlyContinue
$global:LASTEXITCODE = 0
$py = @("$env:LOCALAPPDATA\Python\bin\python.exe", 'python') | Where-Object { Get-Command $_ -ErrorAction SilentlyContinue } | Select-Object -First 1
if ($py) { & $py -I "$PSScriptRoot\make-site-items.py" *>> $log; if ($LASTEXITCODE -ne 0) { Write-Host "WARNING: make-site-items.py failed (see $log); the site's Account tab has no item pictures" } }
else { Write-Host 'WARNING: no python, so site\game (the Account tab''s item pictures) was not made' }
$global:LASTEXITCODE = 0
robocopy "$root\site" "$rel\site" /MIR /XD downloads .well-known news play /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { Write-Host "BUILD FAILED: copying the site (robocopy $LASTEXITCODE)"; exit 1 }
$global:LASTEXITCODE = 0
Copy-Item "$s\deploy\*" $rel -Force
Copy-Item "$root\VERSION" $rel -Force
[IO.File]::WriteAllText($stampFile, $stamp)
[IO.File]::WriteAllText($startFile, $buildStart.Ticks.ToString())
Write-Host ("Built to $rel (servers, platform, site, maps, start.ps1 and stop.ps1) in {0:0} s{1}; {2} warnings, log: {3}" -f $sw.Elapsed.TotalSeconds, $(if ($env:EXALTEDSANCTUM_TEST_SERVER) { ', the TEST build' } else { '' }), $warnings, $log)
# Last modified by raymond at 11:20 PM EST January 1st, 2027
