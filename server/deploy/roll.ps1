param([string]$From = '', [int]$Drain = 120, [int]$Set = -1, [switch]$Hidden)
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot.TrimEnd('\')

$supervisor = @(Get-CimInstance Win32_Process -Filter "Name = 'ExaltedSanctumService.exe'" | Where-Object { $_.ExecutablePath -and $_.ExecutablePath.StartsWith($here + '\', [StringComparison]::OrdinalIgnoreCase) })

$worlds = @(Get-CimInstance Win32_Process -Filter "Name = 'wServer.exe'" | Where-Object { $_.ExecutablePath -and $_.ExecutablePath.StartsWith($here + '\', [StringComparison]::OrdinalIgnoreCase) })
$single = @($worlds | Where-Object { $_.CommandLine -notmatch '--slot\s' })
if ($single.Count -and $supervisor.Count) { Write-Host 'The service runs the world server without a slot. Switch once (players are let go): add serviceSlots:true to wServer.cfg, then Restart-Service ExaltedSanctum. Roll from then on.'; exit 1 }
if ($single.Count) { Write-Host 'The world server runs without a slot. Switch once (players are let go): .\stop.ps1 -Drain 120, then .\start.ps1 -Slot a. Roll from then on.'; exit 1 }
$running = @($worlds | ForEach-Object { if ($_.CommandLine -match '--slot\s+([ab])\b') { $Matches[1] } } | Sort-Object -Unique)
if ($running.Count -gt 1) { Write-Host 'Both slots run: a roll is under way. Wait for the old slot to exit (wserver-a.log, wserver-b.log).'; exit 1 }
$setArgs = @{}; if ($Set -ge 0) { $setArgs.Set = $Set }

function Copy-Build([string]$source) {
    $source = (Resolve-Path -LiteralPath $source).Path.TrimEnd('\')
    if ($source -eq $here) { throw '-From names this folder' }
    if (-not (Test-Path -LiteralPath (Join-Path $source 'wServer.exe'))) { throw "No wServer.exe in $source" }
    Get-ChildItem -LiteralPath $here -Recurse -File -Filter '*.roll-old' -ErrorAction SilentlyContinue | ForEach-Object { Remove-Item -LiteralPath $_.FullName -ErrorAction SilentlyContinue }
    $skipDirs = 'logs', 'outbox', 'cert', 'news', 'win-acme', 'maps\editor'
    $skipFiles = 'server.cfg', 'wServer.cfg', '.set-ports', 'dev-cert.pem', 'dev-cert.key', 'channel.key', 'channel-a.key', 'channel-b.key'
    $copied = 0; $renamed = 0
    foreach ($f in Get-ChildItem -LiteralPath $source -Recurse -File) {
        $rel = $f.FullName.Substring($source.Length + 1)
        if ($skipFiles -contains $rel -or $rel -like '*.state' -or $rel -like '*.request' -or $rel -like '*.stop' -or $rel -like '*.log') { continue }
        if (@($skipDirs | Where-Object { $rel.StartsWith($_ + '\', [StringComparison]::OrdinalIgnoreCase) }).Count) { continue }
        $dest = Join-Path $here $rel
        $old = Get-Item -LiteralPath $dest -ErrorAction SilentlyContinue
        if ($old -and $old.Length -eq $f.Length -and $old.LastWriteTimeUtc -eq $f.LastWriteTimeUtc) { continue }
        New-Item -ItemType Directory -Path (Split-Path $dest) -Force | Out-Null
        try { [IO.File]::Copy($f.FullName, $dest, $true) }
        catch [System.IO.IOException], [System.UnauthorizedAccessException] {
            $aside = $dest + '.roll-old'
            if (Test-Path -LiteralPath $aside) { $aside = $dest + '.' + (Get-Date -Format 'yyyyMMddHHmmss') + '.roll-old' }
            [IO.File]::Move($dest, $aside)
            [IO.File]::Copy($f.FullName, $dest, $true)
            $renamed++
        }
        (Get-Item -LiteralPath $dest).LastWriteTimeUtc = $f.LastWriteTimeUtc
        $copied++
    }
    Write-Host "Copied $copied files from $source ($renamed in use, renamed to .roll-old)."
}

if ($supervisor.Count) {
    if ($From) { Copy-Build $From }
    $request = Join-Path $here 'roll.request'; $result = Join-Path $here 'roll.result'
    $asked = Get-Date
    [IO.File]::WriteAllText($request, "$Drain")
    Write-Host "Asked the service for a roll (drain up to $Drain s); it restarts the account server and the platform, starts the other slot and drains the old one. logs\service.log follows it."
    $until = $asked.AddSeconds($Drain + 360)
    $said = $null
    do {
        Start-Sleep -Milliseconds 500
        if ((Test-Path -LiteralPath $result) -and (Get-Item -LiteralPath $result).LastWriteTime -ge $asked.AddSeconds(-1)) { $said = ([IO.File]::ReadAllText($result)).Trim() }
    } while (-not $said -and (Get-Date) -lt $until)
    if (-not $said) { Write-Host "The service said nothing within $([int]($until - $asked).TotalSeconds) s; see logs\service.log."; exit 1 }
    Write-Host "Service: $said"
    if ($said -match '\srolled: slot (\w) holds the front') { Write-Host "Rolled: slot $($Matches[1]) holds the front and admits." }
    exit $(if ($said -match '\srolled:') { 0 } else { 1 })
}

if ($From) {
    Copy-Build $From
    foreach ($p in Get-CimInstance Win32_Process -Filter "Name = 'server.exe'" | Where-Object { $_.ExecutablePath -and $_.ExecutablePath.StartsWith($here + '\', [StringComparison]::OrdinalIgnoreCase) }) { Stop-Process -Id $p.ProcessId -Force -ErrorAction SilentlyContinue }
    foreach ($p in Get-CimInstance Win32_Process -Filter "Name = 'dotnet.exe'" | Where-Object { $_.CommandLine -like '*Platform.Api.dll*' -and $_.CommandLine.IndexOf($here + '\', [StringComparison]::OrdinalIgnoreCase) -ge 0 }) { Stop-Process -Id $p.ProcessId -Force -ErrorAction SilentlyContinue }
    Start-Sleep -Seconds 1
}

if (-not $running.Count) {
    Write-Host 'No slot runs: starting slot a.'
    & (Join-Path $here 'start.ps1') -Slot a -Hidden:$Hidden @setArgs
    exit $LASTEXITCODE
}
$old = $running[0]; $new = if ($old -eq 'a') { 'b' } else { 'a' }
Write-Host "Rolling: slot $old runs; starting slot $new."
& (Join-Path $here 'start.ps1') -Slot $new -Hidden:$Hidden @setArgs
if ($LASTEXITCODE) { throw "start.ps1 -Slot $new failed ($LASTEXITCODE)" }

function Read-State([string]$letter) {
    $f = Join-Path $here "slot-$letter.state"
    $s = @{}
    try { foreach ($l in [IO.File]::ReadAllLines($f)) { $i = $l.IndexOf('='); if ($i -gt 0) { $s[$l.Substring(0, $i)] = $l.Substring($i + 1) } } } catch { }
    return $s
}
$until = (Get-Date).AddSeconds(180)
do { Start-Sleep -Milliseconds 500; $state = Read-State $new } while ((Get-Date) -lt $until -and $state.admits -ne '1')
if ($state.admits -ne '1') { throw "Slot $new did not admit within 180 s; slot $old keeps running. See wserver-$new.log; stop it with .\stop.ps1 -Slot $new" }
Write-Host "Slot $new admits on port $($state.port) (v$($state.version)). Draining slot $old, up to $Drain s."
& (Join-Path $here 'stop.ps1') -Slot $old -Drain $Drain
$until = (Get-Date).AddSeconds(10)
do { Start-Sleep -Milliseconds 250; $state = Read-State $new } while ((Get-Date) -lt $until -and $state.front -ne '1')
Write-Host $(if ($state.front -eq '1') { "Rolled: slot $new holds the front and admits; slot $old is gone." } else { "Slot $old is gone, but slot $new does not hold the front yet; see wserver-$new.log." })
# Last modified by raymond at 11:20 PM EST January 1st, 2027
