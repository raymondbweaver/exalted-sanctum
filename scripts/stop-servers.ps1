param([int]$Set = -1, [switch]$All, [int]$Drain = -1, [ValidateSet('', 'a', 'b')][string]$Slot = '', [switch]$DryRun)
$callLine = if ($MyInvocation.Line) { $MyInvocation.Line } else { [Environment]::CommandLine }
if ($Set -lt 0 -and $env:PSERVER_SET -and [int]$env:PSERVER_SET -gt 0) { $Set = [int]$env:PSERVER_SET }
if ($Set -gt 99) { throw "Set ${Set}: sets run 1 to 99 (#456)." }
if ($Set -lt 0 -and -not $All) { throw 'Give the set: -Set n (1 to 99, or PSERVER_SET), -Set 0 typed for the user''s play servers, or -All for every pair on this PC. Nothing was stopped (#2446).' }
if ($Set -eq 0 -and $callLine -notmatch '(?i)-Set(\s+|\s*:\s*)0(?![\d.])') { throw 'Set 0 is the user''s play servers: it is stopped only when "-Set 0" is typed in the call, never from a variable that came out empty or 0. Nothing was stopped (#2446).' }
$root = Split-Path $PSScriptRoot
$folder = if ($Set -gt 0) { Join-Path $root "_local\set$Set" } else { Join-Path $root 'server\bin\Release' }
$stop = Join-Path $folder 'stop.ps1'
if (-not (Test-Path -LiteralPath $stop)) { $stop = Join-Path $root 'server\deploy\stop.ps1' }
$drainArgs = @{}; if ($Drain -ge 0) { $drainArgs.Drain = $Drain }
if ($Slot) { $drainArgs.Slot = $Slot }
if ($DryRun) { Write-Output ("DRY RUN: would run {0} {1}" -f $stop, $(if ($Set -ge 0) { "-Set $Set" } else { '-All' })); exit 0 }
if ($Set -eq 0) { & $stop -Set 0 @drainArgs } elseif ($Set -gt 0) { & $stop -Set $Set @drainArgs } else { & $stop -All @drainArgs }
exit $LASTEXITCODE
# Last modified by raymond at 5:17 PM EST December 12th, 2026
