param(
    [string]$Project = 'C:/Users/USER/Single/CartCoopVerify',
    [switch]$PrepareOnly
)
$ErrorActionPreference = 'Stop'
$repository = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$projectPath = [IO.Path]::GetFullPath($Project)
if ((Split-Path $projectPath -Leaf) -ne 'CartCoopVerify') { throw 'Use a dedicated CartCoopVerify directory.' }
if (-not (Test-Path (Join-Path $projectPath 'ProjectSettings/ProjectVersion.txt'))) {
    $baseline = Join-Path $env:LOCALAPPDATA 'Temp/CartDownhill-ArtVerify'
    if (-not (Test-Path (Join-Path $baseline 'ProjectSettings/ProjectVersion.txt'))) { $baseline = $repository }
    foreach ($folder in @('Assets','Packages','ProjectSettings')) {
        robocopy (Join-Path $baseline $folder) (Join-Path $projectPath $folder) /E /MT:8 /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
        if ($LASTEXITCODE -ge 8) { throw "Copy failed for $folder" }
    }
}
$active = Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" | Where-Object { $_.CommandLine -and $_.CommandLine.Contains($projectPath) }
if ($active) { throw 'CartCoopVerify is already running.' }
$coopAssets = Join-Path $projectPath 'Assets/Port/CartBot'
New-Item -ItemType Directory -Force $coopAssets | Out-Null
Copy-Item (Join-Path $repository 'Assets/Port/CartBot/CartBot.txt') $coopAssets -Force
$editorFolder = Join-Path $projectPath 'Assets/Editor/CartBot'
New-Item -ItemType Directory -Force $editorFolder | Out-Null
Copy-Item (Join-Path $repository 'Assets/Editor/CartBot/CartBotRelease.cs') $editorFolder -Force
$campaignBuilder = 'Assets/Editor/CoopAdventure/CoopAdventurePortBuilder.cs'
if (Test-Path (Join-Path $repository $campaignBuilder)) {
    Copy-Item (Join-Path $repository $campaignBuilder) (Join-Path $projectPath $campaignBuilder) -Force
}
foreach ($name in @('HandHit.txt','MultiplayerCommon.txt','CompanionCommon.txt')) {
    Copy-Item (Join-Path $repository ('Assets/Port/' + $name)) (Join-Path $projectPath ('Assets/Port/' + $name)) -Force
}
Copy-Item (Join-Path $repository 'Assets/Editor/CompanionMarkers.cs') (Join-Path $projectPath 'Assets/Editor/CompanionMarkers.cs') -Force
$art = Join-Path $repository 'Assets/Port/CartDownhill' 
robocopy $art (Join-Path $projectPath 'Assets/Port/CartDownhill') /E /MT:8 /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
if ($LASTEXITCODE -ge 8) { throw 'Cart-specific art copy failed.' }
if ($PrepareOnly) { Write-Output "CartCoopVerify prepared at $projectPath"; exit 0 }
$temporary = Join-Path $projectPath 'TempCartCoopSDK'
New-Item -ItemType Directory -Force $temporary | Out-Null
$reports = Join-Path $repository 'Reports/Cart'
foreach ($method in @('BuildAndExport','InspectBuildReport')) {
    $start = [Diagnostics.ProcessStartInfo]::new('C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Unity.exe')
    $log = Join-Path $reports ("bot-$method-2.1.0.log")
    $start.Arguments = "-batchmode -quit -force-d3d11 -projectPath `"$projectPath`" -executeMethod CartBotRelease.$method -logFile `"$log`""
    $start.UseShellExecute = $false
    $start.CreateNoWindow = $true
    $start.WindowStyle = [Diagnostics.ProcessWindowStyle]::Hidden
    $start.EnvironmentVariables['TEMP'] = $temporary
    $start.EnvironmentVariables['TMP'] = $temporary
    $process = [Diagnostics.Process]::Start($start)
    $process.WaitForExit()
    if ($process.ExitCode -ne 0) { throw "Unity $method exited $($process.ExitCode). See $log" }
}
Write-Output "Cart cooperative export and native report inspection finished. See $reports"
