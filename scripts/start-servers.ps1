param([switch]$Hidden, [int]$Set = -1, [ValidateSet('', 'a', 'b')][string]$Slot = '')
if ($Set -lt 0 -and $env:PSERVER_SET) { $Set = [int]$env:PSERVER_SET }
$root = Split-Path $PSScriptRoot
$release = Join-Path $root 'server\bin\Release'
if (-not (Test-Path -LiteralPath (Join-Path $release 'start.ps1'))) { throw "No $release\start.ps1. Run scripts\build-server.ps1 first." }
$slotArgs = @{}; if ($Slot) { $slotArgs.Slot = $Slot }
& (Join-Path $release 'start.ps1') -Hidden:$Hidden -Set $Set @slotArgs
exit $LASTEXITCODE

# Last modified by raymond at 11:41 AM EST December 8th, 2026
