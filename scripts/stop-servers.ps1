param([int]$Set = -1, [switch]$All)
if ($Set -lt 0 -and $env:PSERVER_SET) { $Set = [int]$env:PSERVER_SET }
$root = Split-Path $PSScriptRoot
$folder = if ($Set -gt 0) { Join-Path $root "_local\set$Set" } else { Join-Path $root 'server\bin\Release' }
$stop = Join-Path $folder 'stop.ps1'
if (-not (Test-Path -LiteralPath $stop)) { $stop = Join-Path $root 'server\deploy\stop.ps1' }
if ($Set -ge 0) { & $stop -Set $Set } else { & $stop -All:$All }
exit $LASTEXITCODE
# Last modified by raymond at 12:52 AM EST December 6th, 2026
