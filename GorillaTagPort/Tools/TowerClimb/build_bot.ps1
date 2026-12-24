param(
    [string]$Project = 'C:/Users/USER/Single/TowerCoopVerify',
    [ValidateSet('BuildAndValidate','BuildAndExport','InspectBuildReport')]
    [string]$Step = 'BuildAndExport'
)
$ErrorActionPreference='Stop'
$repository=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$projectPath=(Resolve-Path -LiteralPath $Project).Path
if ((Split-Path -Path $projectPath -Leaf) -ne 'TowerCoopVerify') { throw 'Use the dedicated TowerCoopVerify project.' }
$editor=Join-Path $projectPath 'Assets/Editor/TowerBot'
$rules=Join-Path $projectPath 'Assets/Port/TowerBot'
New-Item -ItemType Directory -Force -Path $editor,$rules | Out-Null
Get-ChildItem -LiteralPath (Join-Path $repository 'Assets/Editor/TowerBot') -Filter '*.cs' | Copy-Item -Destination $editor -Force
$artEditor=Join-Path $projectPath 'Assets/Editor/TowerCoop'
New-Item -ItemType Directory -Force -Path $artEditor | Out-Null
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/TowerClimb/TowerCoopArt.cs') -Destination $artEditor -Force
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/TowerClimb/TowerCoopArt.cs.meta') -Destination $artEditor -Force
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Port/TowerBot/TowerBot.txt') -Destination $rules -Force
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Port/MultiplayerCommon.txt') -Destination (Join-Path $projectPath 'Assets/Port/MultiplayerCommon.txt') -Force
foreach ($folder in @('TowerClimb','TowerCoopArt')) {
    $destination=Join-Path $projectPath "Assets/Port/$folder"
    New-Item -ItemType Directory -Force -Path $destination | Out-Null
    Get-ChildItem -LiteralPath (Join-Path $repository "Assets/Port/$folder") | Copy-Item -Destination $destination -Recurse -Force
    $folderMeta=Join-Path $repository "Assets/Port/$folder.meta"
    if (Test-Path -LiteralPath $folderMeta) { Copy-Item -LiteralPath $folderMeta -Destination (Join-Path $projectPath 'Assets/Port') -Force }
}
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Port/CompanionCommon.txt') -Destination (Join-Path $projectPath 'Assets/Port') -Force
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/CompanionMarkers.cs') -Destination $editor -Force
$temporary=Join-Path $projectPath 'TempTowerCoopSDK'
New-Item -ItemType Directory -Force -Path $temporary | Out-Null
$start=[Diagnostics.ProcessStartInfo]::new('C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Unity.exe')
$log=Join-Path $repository "Reports/Tower/logs/bot-$Step.log"
$start.Arguments="-batchmode -quit -force-d3d11 -buildTarget Android -projectPath `"$projectPath`" -executeMethod TowerBotRelease.$Step -logFile `"$log`""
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
