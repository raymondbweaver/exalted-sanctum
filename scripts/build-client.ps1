param([switch]$Deploy)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$project = Join-Path $root 'client'
$version = [regex]::Match([IO.File]::ReadAllText("$project\ProjectSettings\ProjectVersion.txt"), 'm_EditorVersion:\s*(\S+)').Groups[1].Value
$unity = if ($env:UNITY_EXE) { $env:UNITY_EXE } else { "C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe" }
if (-not (Test-Path -LiteralPath $unity)) { throw "Unity $version was not found at $unity. Install that version with Unity Hub (README.md), or set UNITY_EXE to your Unity.exe." }
foreach ($u in Get-CimInstance Win32_Process -Filter "Name = 'Unity.exe'" -ErrorAction SilentlyContinue) {
    if ($u.CommandLine -like "*$project*") { throw 'Close the Unity editor first: the project is locked while it is open.' }
}
$out = Join-Path $project $(if ($Deploy) { 'BuildDeploy' } else { 'BuildNew' })
if ($Deploy -and (Test-Path -LiteralPath $out)) { Remove-Item -LiteralPath $out -Recurse -Force }
$env:EXALTEDSANCTUM_OUT = Join-Path $out 'ExaltedSanctum.exe'
$settings = Join-Path $project 'ProjectSettings\ProjectSettings.asset'
$release = ([IO.File]::ReadAllText((Join-Path $root 'VERSION'))).Trim()
$text = [IO.File]::ReadAllText($settings)
if ($text -notmatch "(?m)^  bundleVersion: $([regex]::Escape($release))\r?$") {
    [IO.File]::WriteAllText($settings, [regex]::Replace($text, '(?m)^  bundleVersion: .*?(\r?)$', "  bundleVersion: $release`$1"), (New-Object Text.UTF8Encoding $false))
}
$log = Join-Path $project 'Logs\unity-build.log'
New-Item -ItemType Directory -Force (Split-Path $log) | Out-Null
Remove-Item -LiteralPath $log -ErrorAction SilentlyContinue
# Exalt's pictures, sounds and data are not in the repository: get-exalt-assets.py takes them from an installed Exalt client. Every
# such file has its Unity .meta here, so a .meta without its file means that script has not run.
$streaming = Join-Path $project 'Assets\StreamingAssets'
$missing = Get-ChildItem -LiteralPath $streaming -Recurse -Filter *.meta | Where-Object { -not (Test-Path -LiteralPath $_.FullName.Substring(0, $_.FullName.Length - 5)) } | Select-Object -First 1
if ($missing) { throw "Exalt's assets are not here yet (no $($missing.FullName.Substring(0, $missing.FullName.Length - 5)), among others): run 'python get-exalt-assets.py' at the repository root first (README.md, step 3)." }
# The TextMesh Pro font atlas is baked from Exalt's ChronoType.ttf once, by the editor script that made the original.
$sdf = Join-Path $project 'Assets\TextMesh Pro\Resources\Fonts & Materials\ChronoType SDF.asset'
if (-not (Test-Path -LiteralPath $sdf)) {
    if (-not (Test-Path -LiteralPath (Join-Path $project 'Assets\Resources\ChronoType.ttf'))) { throw "Assets\Resources\ChronoType.ttf is missing: run 'python get-exalt-assets.py' first." }
    $fontLog = Join-Path $project 'Logs\unity-font.log'
    Write-Host 'Making the ChronoType font atlas (once; Unity imports the project first, which takes a while)...'
    $bake = Start-Process -FilePath $unity -ArgumentList @('-batchmode', '-nographics', '-quit', '-projectPath', "`"$project`"", '-executeMethod', 'TmpSetup.MakeChronoTypeSdf', '-logFile', "`"$fontLog`"") -PassThru -WindowStyle Hidden
    $bake.WaitForExit()
    if ($bake.ExitCode -ne 0 -or -not (Test-Path -LiteralPath $sdf)) { Write-Host "The font atlas was not made (Unity exit code $($bake.ExitCode)). The log is $fontLog"; exit 1 }
}
$arguments = @('-batchmode', '-nographics', '-quit', '-projectPath', "`"$project`"", '-executeMethod', 'BuildScript.BuildWindows',
    $(if ($Deploy) { '-exaltedsanctumDeploy' } else { '-noDeploy' }), '-logFile', "`"$log`"")
Write-Host "Building the client with Unity $version (the first build imports the project and takes a while)..."
$proc = Start-Process -FilePath $unity -ArgumentList $arguments -PassThru -WindowStyle Hidden
$proc.WaitForExit()
Select-String -Path $log -Pattern 'error CS\d+|Build result|BuildFailed|Deploy build:' | ForEach-Object { $_.Line.Trim() } | Select-Object -Unique | Select-Object -First 25
if ($proc.ExitCode -ne 0) { Write-Host "Unity exited with code $($proc.ExitCode). The full log is $log"; exit 1 }
Write-Host "Built: $env:EXALTEDSANCTUM_OUT"
# Last modified by raymond at 12:52 AM EST December 6th, 2026
