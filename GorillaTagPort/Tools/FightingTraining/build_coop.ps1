param([string]$Project='C:/Users/USER/Single/FightingCoopVerify',[switch]$InspectOnly)
$ErrorActionPreference='Stop'
$repository=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$target=(Resolve-Path -LiteralPath $Project).Path
if ((Split-Path $target -Leaf) -ne 'FightingCoopVerify') { throw 'Use the dedicated FightingCoopVerify project.' }
$port=Join-Path $target 'Assets/Port'
New-Item -ItemType Directory -Force -Path (Join-Path $port 'FightingCoop'),(Join-Path $target 'Assets/Editor/FightingTraining') | Out-Null
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Port/FightingCoop/FightingCoop.txt') -Destination (Join-Path $port 'FightingCoop/FightingCoop.txt')
foreach($name in @('HandHit.txt','MultiplayerCommon.txt')) {
 Copy-Item -LiteralPath (Join-Path $repository "Assets/Port/$name") -Destination (Join-Path $port $name)
}
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/FightingCoop/FightingCoopRelease.cs') -Destination (Join-Path $target 'Assets/Editor/FightingCoopRelease.cs')
Get-ChildItem -LiteralPath (Join-Path $repository 'Assets/Editor/FightingTraining') -Filter '*.cs' | Copy-Item -Destination (Join-Path $target 'Assets/Editor/FightingTraining') -Force
Get-ChildItem -LiteralPath (Join-Path $repository 'Assets/Port/FightingTraining') | Copy-Item -Destination (Join-Path $port 'FightingTraining') -Recurse -Force
$temp=Join-Path $target 'TempFightingCoopSDK'
New-Item -ItemType Directory -Force -Path $temp | Out-Null
$method=if($InspectOnly){'FightingCoopRelease.InspectBuildReport'}else{'FightingCoopRelease.BuildAndExport'}
$log=Join-Path $repository ('Reports/Fighting/'+$(if($InspectOnly){'coop-native-report.log'}else{'coop-sdk-export.log'}))
$start=[Diagnostics.ProcessStartInfo]::new('C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Unity.exe')
$start.Arguments="-batchmode -quit -force-d3d11 -projectPath `"$target`" -executeMethod $method -logFile `"$log`""
$start.UseShellExecute=$false;$start.CreateNoWindow=$true;$start.WindowStyle=[Diagnostics.ProcessWindowStyle]::Hidden
$start.EnvironmentVariables['TMP']=$temp;$start.EnvironmentVariables['TEMP']=$temp
$process=[Diagnostics.Process]::Start($start)
$process.WaitForExit()
if($process.ExitCode -ne 0){throw "Unity exit $($process.ExitCode). See $log"}
Write-Output "Fighting cooperative build finished. See $log"
