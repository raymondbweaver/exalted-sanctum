param([switch]$Uninstall)
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$name = 'ExaltedSanctum'
$principal = [Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) { throw 'Run this in an elevated PowerShell (Run as administrator).' }
$existing = Get-Service -Name $name -ErrorAction SilentlyContinue

if ($Uninstall) {
    if (-not $existing) { Write-Host "No $name service."; exit 0 }
    if ($existing.Status -ne 'Stopped') { Stop-Service -Name $name; (Get-Service $name).WaitForStatus('Stopped', [TimeSpan]::FromMinutes(2)) }
    & sc.exe delete $name | Out-Null
    Write-Host "Service $name removed. .\start.ps1 runs the servers in console windows again."
    exit 0
}

$exe = Join-Path $here 'ExaltedSanctumService.exe'
if (-not (Test-Path -LiteralPath $exe)) { throw "No ExaltedSanctumService.exe in $here. Copy a build made by scripts\build-server.ps1." }
if ($existing) { throw "The $name service is already installed. To update a deploy: Stop-Service $name, copy, Start-Service $name (docs\SERVER.md)." }
$running = @(Get-Process wServer, server -ErrorAction SilentlyContinue | Where-Object { $_.Path -like "$here\*" })
if ($running.Count) { throw "Servers are running from this folder in console windows. Run .\stop.ps1 first." }

New-Service -Name $name -BinaryPathName "`"$exe`"" -DisplayName 'Exalted Sanctum servers' -StartupType Automatic `
    -Description "The platform, the account server and the world server from $here (logs\service.log)." | Out-Null
& sc.exe config $name obj= "NT SERVICE\$name" | Out-Null
$maria = Get-Service -Name 'MariaDB*', 'MySQL*' -ErrorAction SilentlyContinue | Select-Object -First 1
if ($maria) { & sc.exe config $name depend= $maria.Name start= delayed-auto | Out-Null } else { & sc.exe config $name start= delayed-auto | Out-Null }
& sc.exe failure $name reset= 86400 actions= restart/30000/restart/30000/restart/60000 | Out-Null
$cfg = Join-Path $here 'server.cfg'
$bind = (Select-String -LiteralPath $cfg -Pattern '^bindHost:\s*(\S+)' | Select-Object -First 1).Matches.Groups[1].Value
$port = (Select-String -LiteralPath $cfg -Pattern '^port:\s*(\d+)' | Select-Object -First 1).Matches.Groups[1].Value
if (-not $port) { $port = '8080' }
if (-not $bind -or $bind -in '+', '*') {
    & netsh http add urlacl url="http://+:$port/" user="NT SERVICE\$name" | Out-Null
    if ($LASTEXITCODE -eq 0) { Write-Host "Reserved http://+:$port/ for NT SERVICE\$name (bindHost:+)." }
    else { Write-Warning "http://+:$port/ is already reserved for another account (netsh http show urlacl). Either set bindHost:127.0.0.1 in server.cfg, or replace it: netsh http delete urlacl url=http://+:$port/ ; netsh http add urlacl url=http://+:$port/ user=`"NT SERVICE\$name`"" }
}
& icacls $here /grant "NT SERVICE\${name}:(OI)(CI)M" /T /Q | Out-Null
$outbox = Join-Path $here 'outbox'
if (-not (Test-Path -LiteralPath $outbox)) { New-Item -ItemType Directory -Path $outbox | Out-Null }
& icacls $outbox /setowner "NT SERVICE\$name" /T /Q | Out-Null
& icacls $outbox /grant "NT SERVICE\${name}:(OI)(CI)F" /T /Q | Out-Null
Write-Host "Service $name installed as NT SERVICE\$name$(if ($maria) { ", after $($maria.Name)" }). Start it with: Start-Service $name"
Write-Host "Its log is $here\logs\service.log; the servers' own logs are wserver.log, server.log and logs\platform.log as before."
# Last modified by raymond at 12:52 AM EST December 6th, 2026
