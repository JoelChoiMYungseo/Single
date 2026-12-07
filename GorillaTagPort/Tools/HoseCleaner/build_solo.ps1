param([string]$Project='C:/Users/USER/Single/HoseCleanerSoloVerify', [switch]$InspectReport)
$ErrorActionPreference='Stop'
$repository=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$target=[IO.Path]::GetFullPath($Project)
if ((Split-Path -Path $target -Leaf) -ne 'HoseCleanerSoloVerify') { throw 'Expected isolated HoseCleanerSoloVerify.' }
if (-not (Test-Path -LiteralPath $target)) {
    $seed=Join-Path $repository '../.codex/HoseCleanerVerify'
    New-Item -ItemType Directory -Path $target -Force | Out-Null
    & robocopy $seed $target /E /R:1 /W:1 /MT:8 /NFL /NDL /NP /NJH /NJS /XD Temp TempHoseCleaner Logs obj > $null
    if ($LASTEXITCODE -gt 7) { throw "Project seed copy failed with $LASTEXITCODE" }
}
$solo=Join-Path $target 'Assets/Port/HoseCleanerSolo'
New-Item -ItemType Directory -Path $solo -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Port/HoseCleanerSolo/HoseCleanerSolo.txt') -Destination $solo -Force
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/HoseCleanerSolo/HoseCleanerSoloRelease.cs') -Destination (Join-Path $target 'Assets/Editor/HoseCleanerSoloRelease.cs') -Force
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/HoseCleanerWashBay.cs') -Destination (Join-Path $target 'Assets/Editor/HoseCleanerWashBay.cs') -Force
$art=Join-Path $target 'Assets/Port/HoseCleaner'
New-Item -ItemType Directory -Path $art -Force | Out-Null
Get-ChildItem -LiteralPath (Join-Path $repository 'Assets/Port/HoseCleaner') | Copy-Item -Destination $art -Recurse -Force
$temporary=Join-Path $target 'TempHoseCleanerSoloSDK'
New-Item -ItemType Directory -Path $temporary -Force | Out-Null
$method=if ($InspectReport) {'InspectBuildReport'} else {'BuildAndExport'}
$log=Join-Path $repository ('Reports/HoseCleaner/solo-'+$method+'-1.3.2.log')
$start=[Diagnostics.ProcessStartInfo]::new('C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Unity.exe')
$start.Arguments="-batchmode -quit -force-d3d11 -projectPath `"$target`" -executeMethod HoseCleanerSoloRelease.$method -logFile `"$log`""
$start.UseShellExecute=$false
$start.CreateNoWindow=$true
$start.WindowStyle=[Diagnostics.ProcessWindowStyle]::Hidden
$start.EnvironmentVariables['TEMP']=$temporary
$start.EnvironmentVariables['TMP']=$temporary
$process=[Diagnostics.Process]::Start($start)
$process.WaitForExit()
if ($process.ExitCode -ne 0) { throw "Unity exited $($process.ExitCode). See $log" }
Write-Output "PASS $method. See $log"
