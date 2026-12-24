param([Parameter(Mandatory)][string]$Root)
$release = (Join-Path $Root 'server\bin\Release') + '\'
$holders = @(Get-CimInstance Win32_Process -Filter "Name = 'server.exe' or Name = 'wServer.exe' or Name = 'ExaltedSanctumService.exe' or Name = 'dotnet.exe'" |
    Where-Object { ($_.ExecutablePath -and $_.ExecutablePath.StartsWith($release, [StringComparison]::OrdinalIgnoreCase)) -or
        ($_.Name -eq 'dotnet.exe' -and $_.CommandLine -and $_.CommandLine.IndexOf($release, [StringComparison]::OrdinalIgnoreCase) -ge 0 -and $_.CommandLine -match 'Platform\.Api\.dll') })
if (-not $holders.Count) { exit 0 }
Write-Host "$release is in use by $(($holders | ForEach-Object { "$($_.Name) $($_.ProcessId)" }) -join ', '): nothing can be built into it."
exit 1
# Last modified by raymond at 7:52 PM EST December 23rd, 2026
