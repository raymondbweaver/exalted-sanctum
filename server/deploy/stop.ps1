param([int]$Set = -1, [switch]$All)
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
# Last modified by raymond at 12:52 AM EST December 6th, 2026
