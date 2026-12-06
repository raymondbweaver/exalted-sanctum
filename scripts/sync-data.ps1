$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$source = "$root\server\db\data"
foreach ($target in "$root\server\bin\Release\data", "$root\client\Assets\StreamingAssets\Data") {
    New-Item -ItemType Directory -Force $target | Out-Null
    Copy-Item "$source\*.xml" $target -Force
    Write-Host "Data copied to $target"
}
# Last modified by raymond at 12:52 AM EST December 6th, 2026
