param([string]$Project='C:/Users/USER/Single/HoseCleanerBotVerify', [switch]$InspectReport, [switch]$VerifyWindows)
$ErrorActionPreference='Stop'
$repository=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$target=[IO.Path]::GetFullPath($Project)
if ((Split-Path -Path $target -Leaf) -ne 'HoseCleanerBotVerify') { throw 'Expected isolated HoseCleanerBotVerify.' }
if (-not (Test-Path -LiteralPath $target)) {
    $seed=Join-Path $repository '../HoseCleanerCoopVerify'
    New-Item -ItemType Directory -Path $target -Force | Out-Null
    & robocopy $seed $target /E /R:1 /W:1 /MT:8 /NFL /NDL /NP /NJH /NJS /XD Temp TempHoseCleaner Logs obj > $null
    if ($LASTEXITCODE -gt 7) { throw "Project seed copy failed with $LASTEXITCODE" }
}
$coopAssets=Join-Path $target 'Assets/Port/HoseCleanerBot'
New-Item -ItemType Directory -Path $coopAssets -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Port/HoseCleanerBot/HoseCleanerBot.txt') -Destination $coopAssets -Force
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/HoseCleanerCoop/HoseCleanerCoopBuilder.cs') -Destination (Join-Path $target 'Assets/Editor/HoseCleanerCoopBuilder.cs') -Force
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/HoseCleanerBot/HoseCleanerBotRelease.cs') -Destination (Join-Path $target 'Assets/Editor/HoseCleanerBotRelease.cs') -Force
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/HoseCleanerWashBay.cs') -Destination (Join-Path $target 'Assets/Editor/HoseCleanerWashBay.cs') -Force
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Port/HandHit.txt'),(Join-Path $repository 'Assets/Port/MultiplayerCommon.txt') -Destination (Join-Path $target 'Assets/Port') -Force
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Port/CompanionCommon.txt') -Destination (Join-Path $target 'Assets/Port') -Force
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/CompanionMarkers.cs') -Destination (Join-Path $target 'Assets/Editor/CompanionMarkers.cs') -Force
$art=Join-Path $target 'Assets/Port/HoseCleaner'
New-Item -ItemType Directory -Path $art -Force | Out-Null
Get-ChildItem -LiteralPath (Join-Path $repository 'Assets/Port/HoseCleaner') | Copy-Item -Destination $art -Recurse -Force
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Shaders/3DText_WithCulling.shader'),(Join-Path $repository 'Assets/Shaders/3DText_WithCulling.shader.meta') -Destination (Join-Path $target 'Assets/Shaders') -Force
$temporary=Join-Path $target 'TempHoseCleanerCoopSDK'
New-Item -ItemType Directory -Path $temporary -Force | Out-Null
$method=if ($VerifyWindows) {'VerifyWindowsReport'} elseif ($InspectReport) {'InspectBuildReport'} else {'BuildAndExport'}
$log=Join-Path $repository ('Reports/HoseCleaner/coop-'+$method+'-1.6.0.log')
$start=[Diagnostics.ProcessStartInfo]::new('C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Unity.exe')
$start.Arguments="-batchmode -quit -force-d3d11 -projectPath `"$target`" -executeMethod HoseCleanerBotRelease.$method -logFile `"$log`""
$start.UseShellExecute=$false
$start.CreateNoWindow=$true
$start.WindowStyle=[Diagnostics.ProcessWindowStyle]::Hidden
$start.EnvironmentVariables['TEMP']=$temporary
$start.EnvironmentVariables['TMP']=$temporary
$process=[Diagnostics.Process]::Start($start)
$nativeReports=Join-Path $repository 'Exports/HoseCleaner-1.6.0-bot-qa/NativeBuildReports'
New-Item -ItemType Directory -Path $nativeReports -Force | Out-Null
$lastReport=Join-Path $target 'Library/LastBuild.buildreport'
$lastReportWrite=if (Test-Path -LiteralPath $lastReport) { (Get-Item -LiteralPath $lastReport).LastWriteTimeUtc.Ticks } else { 0 }
while (-not $process.WaitForExit(250)) {
    if (-not $InspectReport -and (Test-Path -LiteralPath $lastReport)) {
        $reportWrite=(Get-Item -LiteralPath $lastReport).LastWriteTimeUtc.Ticks
        if ($reportWrite -ne $lastReportWrite) {
            try {
                Copy-Item -LiteralPath $lastReport -Destination (Join-Path $nativeReports "$reportWrite.buildreport") -Force -ErrorAction Stop
                $lastReportWrite=$reportWrite
            } catch { Write-Verbose 'Native report is still being written. Retrying.' }
        }
    }
}
if (-not $InspectReport -and (Test-Path -LiteralPath $lastReport)) {
    $reportWrite=(Get-Item -LiteralPath $lastReport).LastWriteTimeUtc.Ticks
    Copy-Item -LiteralPath $lastReport -Destination (Join-Path $nativeReports "$reportWrite.buildreport") -Force
}
if ($process.ExitCode -ne 0) { throw "Unity exited $($process.ExitCode). See $log" }
Write-Output "PASS $method. See $log"
