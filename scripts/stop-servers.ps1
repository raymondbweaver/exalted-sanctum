param([int]$Set = -1, [switch]$All, [int]$Drain = -1, [ValidateSet('', 'a', 'b')][string]$Slot = '')
if ($Set -lt 0 -and $env:PSERVER_SET) { $Set = [int]$env:PSERVER_SET }
$root = Split-Path $PSScriptRoot
$folder = if ($Set -gt 0) { Join-Path $root "_local\set$Set" } else { Join-Path $root 'server\bin\Release' }
$stop = Join-Path $folder 'stop.ps1'
if (-not (Test-Path -LiteralPath $stop)) { $stop = Join-Path $root 'server\deploy\stop.ps1' }
$drainArgs = @{}; if ($Drain -ge 0) { $drainArgs.Drain = $Drain }
if ($Slot) { $drainArgs.Slot = $Slot }
if ($Set -ge 0) { & $stop -Set $Set @drainArgs } else { & $stop -All:$All @drainArgs }
exit $LASTEXITCODE
# Last modified by raymond at 11:41 AM EST December 8th, 2026
