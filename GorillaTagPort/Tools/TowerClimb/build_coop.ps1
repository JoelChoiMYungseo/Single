param(
    [string]$Project = 'C:/Users/USER/Single/TowerCoopVerify',
    [ValidateSet('BuildAndValidate','BuildAndExport','InspectBuildReport')]
    [string]$Step = 'BuildAndExport'
)
$ErrorActionPreference='Stop'
$repository=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$projectPath=(Resolve-Path -LiteralPath $Project).Path
if ((Split-Path -Path $projectPath -Leaf) -ne 'TowerCoopVerify') { throw 'Use the dedicated TowerCoopVerify project.' }
$editor=Join-Path $projectPath 'Assets/Editor/TowerCoop'
$rules=Join-Path $projectPath 'Assets/Port/TowerCoop'
New-Item -ItemType Directory -Force -Path $editor,$rules | Out-Null
Get-ChildItem -LiteralPath (Join-Path $repository 'Assets/Editor/TowerCoop') -Filter '*.cs' | Copy-Item -Destination $editor -Force
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/TowerClimb/TowerCoopArt.cs') -Destination $editor -Force
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/TowerClimb/TowerCoopArt.cs.meta') -Destination $editor -Force
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Port/TowerCoop/TowerCoop.txt') -Destination $rules -Force
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Port/MultiplayerCommon.txt') -Destination (Join-Path $projectPath 'Assets/Port/MultiplayerCommon.txt') -Force
foreach ($folder in @('TowerClimb','TowerCoopArt')) {
    $destination=Join-Path $projectPath "Assets/Port/$folder"
    New-Item -ItemType Directory -Force -Path $destination | Out-Null
    Get-ChildItem -LiteralPath (Join-Path $repository "Assets/Port/$folder") | Copy-Item -Destination $destination -Recurse -Force
    $folderMeta=Join-Path $repository "Assets/Port/$folder.meta"
    if (Test-Path -LiteralPath $folderMeta) { Copy-Item -LiteralPath $folderMeta -Destination (Join-Path $projectPath 'Assets/Port') -Force }
}
$temporary=Join-Path $projectPath 'TempTowerCoopSDK'
New-Item -ItemType Directory -Force -Path $temporary | Out-Null
$start=[Diagnostics.ProcessStartInfo]::new('C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Unity.exe')
$log=Join-Path $repository "Reports/Tower/logs/coop-$Step.log"
$start.Arguments="-batchmode -quit -force-d3d11 -buildTarget Android -projectPath `"$projectPath`" -executeMethod TowerCoopRelease.$Step -logFile `"$log`""
$start.UseShellExecute=$false
$start.CreateNoWindow=$true
$start.WindowStyle=[Diagnostics.ProcessWindowStyle]::Hidden
$start.EnvironmentVariables['TEMP']=$temporary
$start.EnvironmentVariables['TMP']=$temporary
$process=[Diagnostics.Process]::Start($start)
Write-Output "Tower cooperative $Step PID=$($process.Id) log=$log"
$process.WaitForExit()
if ($process.ExitCode -ne 0) { throw "Unity exit=$($process.ExitCode). See $log" }
Write-Output "PASS $Step exit=0"
