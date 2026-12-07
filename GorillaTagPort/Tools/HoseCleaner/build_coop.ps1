param([string]$Project='C:/Users/USER/Single/HoseCleanerCoopVerify', [switch]$InspectReport)
$ErrorActionPreference='Stop'
$repository=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$target=[IO.Path]::GetFullPath($Project)
if ((Split-Path -Path $target -Leaf) -ne 'HoseCleanerCoopVerify') { throw 'Expected isolated HoseCleanerCoopVerify.' }
if (-not (Test-Path -LiteralPath $target)) {
    $seed=Join-Path $repository '../.codex/HoseCleanerVerify'
    New-Item -ItemType Directory -Path $target -Force | Out-Null
    & robocopy $seed $target /E /R:1 /W:1 /MT:8 /NFL /NDL /NP /NJH /NJS /XD Temp TempHoseCleaner Logs obj > $null
    if ($LASTEXITCODE -gt 7) { throw "Project seed copy failed with $LASTEXITCODE" }
}
$coopAssets=Join-Path $target 'Assets/Port/HoseCleanerCoop'
New-Item -ItemType Directory -Path $coopAssets -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Port/HoseCleanerCoop/HoseCleanerCoop.txt') -Destination $coopAssets -Force
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/HoseCleanerCoop/HoseCleanerCoopBuilder.cs') -Destination (Join-Path $target 'Assets/Editor/HoseCleanerCoopBuilder.cs') -Force
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/HoseCleanerCoop/HoseCleanerCoopRelease.cs') -Destination (Join-Path $target 'Assets/Editor/HoseCleanerCoopRelease.cs') -Force
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/HoseCleanerWashBay.cs') -Destination (Join-Path $target 'Assets/Editor/HoseCleanerWashBay.cs') -Force
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Port/HandHit.txt'),(Join-Path $repository 'Assets/Port/MultiplayerCommon.txt') -Destination (Join-Path $target 'Assets/Port') -Force
$art=Join-Path $target 'Assets/Port/HoseCleaner'
New-Item -ItemType Directory -Path $art -Force | Out-Null
Get-ChildItem -LiteralPath (Join-Path $repository 'Assets/Port/HoseCleaner') | Copy-Item -Destination $art -Recurse -Force
$temporary=Join-Path $target 'TempHoseCleanerCoopSDK'
New-Item -ItemType Directory -Path $temporary -Force | Out-Null
$method=if ($InspectReport) {'InspectBuildReport'} else {'BuildAndExport'}
$log=Join-Path $repository ('Reports/HoseCleaner/coop-'+$method+'-1.5.0.log')
$start=[Diagnostics.ProcessStartInfo]::new('C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Unity.exe')
$start.Arguments="-batchmode -quit -force-d3d11 -projectPath `"$target`" -executeMethod HoseCleanerCoopRelease.$method -logFile `"$log`""
$start.UseShellExecute=$false
$start.CreateNoWindow=$true
$start.WindowStyle=[Diagnostics.ProcessWindowStyle]::Hidden
$start.EnvironmentVariables['TEMP']=$temporary
$start.EnvironmentVariables['TMP']=$temporary
$process=[Diagnostics.Process]::Start($start)
$process.WaitForExit()
if ($process.ExitCode -ne 0) { throw "Unity exited $($process.ExitCode). See $log" }
Write-Output "PASS $method. See $log"
