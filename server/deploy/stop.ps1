param([int]$Set = -1, [switch]$All, [int]$Drain = -1, [ValidateSet('', 'a', 'b')][string]$Slot = '')
$callLine = if ($MyInvocation.Line) { $MyInvocation.Line } else { [Environment]::CommandLine }
if ($Set -eq 0 -and $callLine -notmatch '(?i)-Set(\s+|\s*:\s*)0(?![\d.])') { throw 'Set 0 is stopped only when "-Set 0" is typed in the call, never from a variable that came out empty or 0. Nothing was stopped.' }
if ($Set -lt 0 -and -not $All -and -not $Slot) {
    $dev = $PSScriptRoot -match '\\_local\\set\d+\\?$'
    if (-not $dev -and $PSScriptRoot -match '^(.+)\\server\\bin\\Release\\?$') { $dev = Test-Path -LiteralPath (Join-Path $Matches[1] '.git') }
    if ($dev) { throw 'Give the set: -Set n (1 to 99), -Set 0 typed for the user''s play servers, or -All for every pair on this PC. Nothing was stopped.' }
}
function Get-SlotSuffix($process) { if ($process.CommandLine -match '--slot\s+([ab])\b') { return '-' + $Matches[1] } else { return '' } }
function Stop-Draining($worlds) {
    $worlds = @($worlds | Where-Object { $_ })
    if (-not $worlds.Count) { Write-Host 'No world server to drain.'; return }
    foreach ($w in $worlds) {
        $dir = Split-Path $w.ExecutablePath
        $sfx = Get-SlotSuffix $w
        Set-Content -LiteralPath (Join-Path $dir "wServer$sfx.stop") -Value 'stop.ps1 -Drain'
        Set-Content -LiteralPath (Join-Path $dir "drain$sfx.request.tmp") -Value $Drain
        Move-Item -LiteralPath (Join-Path $dir "drain$sfx.request.tmp") -Destination (Join-Path $dir "drain$sfx.request") -Force
    }
    $ids = @($worlds | ForEach-Object { $_.ProcessId })
    Write-Host "Draining the world server ($($ids -join ', ')): up to $Drain s, then its saves."
    $until = (Get-Date).AddSeconds($Drain + 60)
    while ((Get-Date) -lt $until -and @(Get-Process -Id $ids -ErrorAction SilentlyContinue).Count) { Start-Sleep -Milliseconds 500 }
    if (@(Get-Process -Id $ids -ErrorAction SilentlyContinue).Count) { Write-Host "The world server did not finish its drain within $($Drain + 60) s; it is stopped at once."; return }
    $dirs = @($worlds | ForEach-Object { Split-Path $_.ExecutablePath })
    $loopGone = $false
    for ($i = 0; $i -lt 20 -and -not $loopGone; $i++) {
        Start-Sleep -Milliseconds 500
        $loopGone = -not @(Get-CimInstance Win32_Process -Filter "Name = 'cmd.exe'" | Where-Object { $c = $_.CommandLine; $_.CommandLine -match 'run-server' -and $_.CommandLine -match 'wServer' -and (-not $Slot -or (Test-SlotLoop $c)) -and @($dirs | Where-Object { $c.IndexOf($_ + '\', [StringComparison]::OrdinalIgnoreCase) -ge 0 }).Count }).Count
    }
    Write-Host ('The world server drained and exited' + $(if ($loopGone) { '; its restart loop ended by itself.' } else { '; its restart loop is still there (stopped below).' }))
}
function Test-SlotLoop([string]$commandLine) { return $commandLine -match "wServer\.exe\s+\S+\s+$Slot\s*`"?\s*$" }
if ($Slot) {
    $here = $PSScriptRoot.TrimEnd('\') + '\'
    $mineSlot = { param($p) $p.ExecutablePath -and $p.ExecutablePath.StartsWith($here, [StringComparison]::OrdinalIgnoreCase) -and $p.CommandLine -match "--slot\s+$Slot\b" }
    $worlds = @(Get-CimInstance Win32_Process -Filter "Name = 'wServer.exe'" | Where-Object { & $mineSlot $_ })
    if ($Drain -ge 0 -and $worlds.Count) { Stop-Draining $worlds }
    foreach ($l in Get-CimInstance Win32_Process -Filter "Name = 'cmd.exe'" | Where-Object { $_.CommandLine -match 'run-server' -and $_.CommandLine.IndexOf($here, [StringComparison]::OrdinalIgnoreCase) -ge 0 -and (Test-SlotLoop $_.CommandLine) }) {
        Stop-Process -Id $l.ProcessId -Force -ErrorAction SilentlyContinue
    }
    Start-Sleep -Milliseconds 500
    foreach ($w in @(Get-CimInstance Win32_Process -Filter "Name = 'wServer.exe'" | Where-Object { & $mineSlot $_ })) { Stop-Process -Id $w.ProcessId -Force -ErrorAction SilentlyContinue }
    Remove-Item -LiteralPath (Join-Path $here "slot-$Slot.state") -ErrorAction SilentlyContinue
    Write-Host "Slot $Slot stopped ($PSScriptRoot)."
    exit 0
}
if ($Set -ge 0) {
    $folders = @{ $PSScriptRoot.TrimEnd('\') = $true }
    $owners = @(Get-NetTCPConnection -State Listen -ErrorAction SilentlyContinue | Where-Object { $_.LocalPort -in (2050 + $Set), $(if ($Set) { 8200 + $Set } else { 8080 }), $(if ($Set) { 8300 + $Set } else { 8090 }) -and $_.OwningProcess -gt 4 } |
        ForEach-Object OwningProcess | Sort-Object -Unique)
    foreach ($id in $owners) {
        $p = Get-CimInstance Win32_Process -Filter "ProcessId = $id"
        if (-not $p) { continue }
        if ($p.Name -eq 'dotnet.exe' -and $p.CommandLine -match '"?([^"]+)\\platform\\Platform\.Api\.dll') { $folders[$Matches[1].TrimEnd('\')] = $true }
        elseif ($p.ExecutablePath) { $folders[(Split-Path $p.ExecutablePath).TrimEnd('\')] = $true }
    }
    $mine = { param($text) foreach ($f in $folders.Keys) { if ($text -and $text.IndexOf($f + '\', [StringComparison]::OrdinalIgnoreCase) -ge 0) { return $true } }; return $false }
    if ($Drain -ge 0) { Stop-Draining @(Get-CimInstance Win32_Process -Filter "Name = 'wServer.exe'" | Where-Object { & $mine $_.ExecutablePath }) }
    $processes = Get-CimInstance Win32_Process
    foreach ($l in $processes | Where-Object { $_.Name -eq 'cmd.exe' -and $_.CommandLine -match 'run-server' -and (& $mine $_.CommandLine) }) { Stop-Process -Id $l.ProcessId -Force -ErrorAction SilentlyContinue }
    Start-Sleep -Milliseconds 500
    $servers = { @(Get-CimInstance Win32_Process | Where-Object { $_.Name -in 'server.exe', 'wServer.exe' -and (& $mine $_.ExecutablePath) }) }
    foreach ($s in & $servers) { Stop-Process -Id $s.ProcessId -Force -ErrorAction SilentlyContinue }
    Start-Sleep -Seconds 1
    $left = & $servers
    if ($left.Count) { throw "Still running: $($left.Name -join ', ')" }
    foreach ($p in Get-CimInstance Win32_Process -Filter "Name = 'dotnet.exe'" | Where-Object { $_.CommandLine -like '*Platform.Api.dll*' -and (& $mine $_.CommandLine) }) {
        Stop-Process -Id $p.ProcessId -Force -ErrorAction SilentlyContinue
    }
    $ports = @((2050 + $Set), $(if ($Set) { 8200 + $Set } else { 8080 }), $(if ($Set) { 8300 + $Set } else { 8090 }))
    for ($i = 0; $i -lt 40; $i++) {
        if (-not @(Get-NetTCPConnection -State Listen -ErrorAction SilentlyContinue | Where-Object { $_.LocalPort -in $ports }).Count) { break }
        Start-Sleep -Milliseconds 250
    }
    Write-Host "Set $Set stopped ($($folders.Keys -join ', '))."
    exit 0
}
$service = Get-CimInstance Win32_Service -Filter "Name = 'ExaltedSanctum'" -ErrorAction SilentlyContinue
if ($service -and $service.State -ne 'Stopped' -and ($All -or $service.PathName -like "*$PSScriptRoot\*")) {
    try { Stop-Service -Name ExaltedSanctum -ErrorAction Stop; Write-Host 'The ExaltedSanctum service is stopped.' }
    catch { throw "The ExaltedSanctum service is running. Stop it in an elevated PowerShell: Stop-Service ExaltedSanctum" }
}
$here = $PSScriptRoot.TrimEnd('\') + '\'
$ours = { param($text) $All -or ($text -and $text.IndexOf($here, [StringComparison]::OrdinalIgnoreCase) -ge 0) }
if ($Drain -ge 0) { Stop-Draining @(Get-CimInstance Win32_Process -Filter "Name = 'wServer.exe'" | Where-Object { & $ours $_.ExecutablePath }) }
$loops = Get-CimInstance Win32_Process -Filter "Name = 'cmd.exe'" | Where-Object { $_.CommandLine -match 'run-server' -and (& $ours $_.CommandLine) }
foreach ($l in $loops) { Stop-Process -Id $l.ProcessId -Force -ErrorAction SilentlyContinue }
Start-Sleep -Milliseconds 500
$servers = { @(Get-CimInstance Win32_Process | Where-Object { $_.Name -in 'server.exe', 'wServer.exe' -and (& $ours $_.ExecutablePath) }) }
foreach ($s in & $servers) { Stop-Process -Id $s.ProcessId -Force -ErrorAction SilentlyContinue }
Start-Sleep -Seconds 1
$left = & $servers
if ($left.Count) { throw "Still running: $($left.Name -join ', ')" }
$platforms = Get-CimInstance Win32_Process -Filter "Name = 'dotnet.exe'" | Where-Object { $_.CommandLine -like '*Platform.Api.dll*' -and (& $ours $_.CommandLine) }
foreach ($p in $platforms) { Stop-Process -Id $p.ProcessId -Force -ErrorAction SilentlyContinue }
Write-Host $(if ($All) { 'Servers stopped (every folder).' } else { "Servers stopped ($PSScriptRoot)." })
# Last modified by raymond at 7:52 PM EST December 23rd, 2026
