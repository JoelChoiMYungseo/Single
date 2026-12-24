param([string]$Project = 'C:/Users/USER/Single/SurvivorDuoVerify',[switch]$ReportOnly)
$ErrorActionPreference = 'Stop'
$repository = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../../..')).Path
$resolvedProject = [IO.Path]::GetFullPath($Project)
if ((Split-Path -Path $resolvedProject -Leaf) -ne 'SurvivorDuoVerify') { throw 'Use the isolated SurvivorDuoVerify project.' }
if (-not (Test-Path -LiteralPath $resolvedProject)) {
    New-Item -ItemType Directory -Path $resolvedProject -Force | Out-Null
    $baseline = Join-Path $repository '../.codex/SurvivorArenaVerify'
    foreach ($folder in @('Assets','Packages','ProjectSettings')) {
        & robocopy (Join-Path $baseline $folder) (Join-Path $resolvedProject $folder) /E /R:1 /W:1 /NFL /NDL /NJH /NJS /NP
        if ($LASTEXITCODE -ge 8) { throw "Copy failed for $folder" }
    }
}
$duoAssets = Join-Path $resolvedProject 'Assets/Port/SurvivorBot'
New-Item -ItemType Directory -Path $duoAssets -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Port/SurvivorBot/SurvivorBot.txt') -Destination $duoAssets
foreach ($file in @('HandHit.txt','MultiplayerCommon.txt','CompanionCommon.txt')) {
    Copy-Item -LiteralPath (Join-Path $repository ('Assets/Port/'+$file)) -Destination (Join-Path $resolvedProject 'Assets/Port')
}
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/SurvivorBot/SurvivorBotRelease.cs') -Destination (Join-Path $resolvedProject 'Assets/Editor/SurvivorBotRelease.cs')
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Port/SurvivorBot/SurvivorBotDriver.txt') -Destination $duoAssets
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/CompanionMarkers.cs') -Destination (Join-Path $resolvedProject 'Assets/Editor/CompanionMarkers.cs')
$artEditor=Join-Path $resolvedProject 'Assets/Editor/SurvivorArena'
New-Item -ItemType Directory -Path $artEditor -Force | Out-Null
foreach ($file in @('SurvivorArenaArt.cs','SurvivorDuoArt.cs')) {
    Copy-Item -LiteralPath (Join-Path $repository ('Assets/Editor/SurvivorArena/'+$file)) -Destination $artEditor
}
$artAssets=Join-Path $resolvedProject 'Assets/Port/SurvivorArena'
& robocopy (Join-Path $repository 'Assets/Port/SurvivorArena') $artAssets /E /R:1 /W:1 /NFL /NDL /NJH /NJS /NP
if ($LASTEXITCODE -ge 8) { throw 'Art copy failed.' }
$temporary = Join-Path $resolvedProject 'TempSurvivorDuoSDK'
New-Item -ItemType Directory -Path $temporary -Force | Out-Null
$method=if ($ReportOnly) { 'SurvivorBotRelease.InspectBuildReport' } else { 'SurvivorBotRelease.BuildAndExport' }
$log=Join-Path $repository ('Reports/Survivor/Bot/'+$(if($ReportOnly){'build-report.log'}else{'sdk-export.log'}))
$start=[Diagnostics.ProcessStartInfo]::new('C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Unity.exe')
$start.Arguments="-batchmode -quit -force-d3d11 -projectPath `"$resolvedProject`" -executeMethod $method -logFile `"$log`""
$start.UseShellExecute=$false
$start.CreateNoWindow=$true
$start.WindowStyle=[Diagnostics.ProcessWindowStyle]::Hidden
$start.EnvironmentVariables['TEMP']=$temporary
$start.EnvironmentVariables['TMP']=$temporary
$process=[Diagnostics.Process]::Start($start)
$process.WaitForExit()
if ($process.ExitCode -ne 0) { throw "Unity exited with $($process.ExitCode). See $log" }
Write-Output "Duo SDK step finished. See $log"
