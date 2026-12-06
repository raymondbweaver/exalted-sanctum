param([switch]$Hidden, [int]$Set = -1)
if ($Set -lt 0 -and $env:PSERVER_SET) { $Set = [int]$env:PSERVER_SET }
$root = Split-Path $PSScriptRoot
$release = Join-Path $root 'server\bin\Release'
if (-not (Test-Path -LiteralPath (Join-Path $release 'start.ps1'))) { throw "No $release\start.ps1. Run scripts\build-server.ps1 first." }
& (Join-Path $release 'start.ps1') -Hidden:$Hidden -Set $Set
exit $LASTEXITCODE

# Last modified by raymond at 12:52 AM EST December 6th, 2026
