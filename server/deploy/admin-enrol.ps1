param([Parameter(Position = 0)][string]$Account = '', [switch]$Remove, [switch]$List, [string]$KeyFile = '')
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$assembly = Join-Path $here 'platform\Platform.Api.dll'
if (-not (Test-Path -LiteralPath $assembly)) { throw "No platform in $here\platform. Run this in the servers' folder." }
if (-not $List -and -not $Account) { Write-Host 'Name the account: .\admin-enrol.ps1 <account name>, or -List'; exit 1 }
$elevated = ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)
if (-not $List -and -not $elevated -and (Get-Service -Name 'ExaltedSanctum' -ErrorAction SilentlyContinue)) { Write-Host 'Run this in a PowerShell run as administrator: the service keeps the key.'; exit 1 }
$what = if ($List) { @('--admin-list') } elseif ($Remove) { @('--admin-remove', $Account) } else { @('--admin-enrol', $Account) }
if (-not $KeyFile -and (Test-Path -LiteralPath (Join-Path $here '.set-ports'))) { $KeyFile = Join-Path $here 'logs\admin.key' }
if ($KeyFile) { $what += "--Admin:KeyFile=$KeyFile" }
$dotnet = Join-Path $env:ProgramFiles 'dotnet\dotnet.exe'
if (-not (Test-Path -LiteralPath $dotnet)) { $dotnet = 'dotnet' }
& $dotnet $assembly --contentRoot (Join-Path $here 'platform') @what
exit $LASTEXITCODE
# Last modified by raymond at 11:20 PM EST January 1st, 2027
