param(
    [string]$Project = 'C:/Users/USER/Single/EchoDuoVerify',
    [ValidateSet('BuildAndExport', 'InspectBuildReport')]
    [string]$Action = 'BuildAndExport'
)
$ErrorActionPreference = 'Stop'
$repository = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$resolvedProject = (Resolve-Path -LiteralPath $Project).Path
if ((Split-Path -Path $resolvedProject -Leaf) -ne 'EchoDuoVerify') {
    throw 'The duo release builder expects the existing EchoDuoVerify project.'
}
$duoAssets = Join-Path $resolvedProject 'Assets/Port/EchoBot'
New-Item -ItemType Directory -Path $duoAssets -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Port/EchoBot/EchoBotRun.txt') -Destination $duoAssets
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/EchoBot/EchoBotRelease.cs') -Destination (Join-Path $resolvedProject 'Assets/Editor/EchoBotRelease.cs')
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/EchoEscapeArt.cs') -Destination (Join-Path $resolvedProject 'Assets/Editor/EchoEscapeArt.cs')
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/CompanionMarkers.cs') -Destination (Join-Path $resolvedProject 'Assets/Editor/CompanionMarkers.cs')
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Port/EchoBot/EchoBotDriver.txt') -Destination $duoAssets
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/EchoDuoArt.cs') -Destination (Join-Path $resolvedProject 'Assets/Editor/EchoDuoArt.cs')
foreach ($source in @('HandHit.txt','MultiplayerCommon.txt','CompanionCommon.txt')) {
    Copy-Item -LiteralPath (Join-Path $repository ('Assets/Port/' + $source)) -Destination (Join-Path $resolvedProject ('Assets/Port/' + $source))
}
$artAssets = Join-Path $resolvedProject 'Assets/Port/EchoEscape'
New-Item -ItemType Directory -Path $artAssets -Force | Out-Null
Get-ChildItem -LiteralPath (Join-Path $repository 'Assets/Port/EchoEscape') |
    Copy-Item -Destination $artAssets -Recurse -Force
$temporary = Join-Path $resolvedProject 'TempEchoDuoSDK'
New-Item -ItemType Directory -Path $temporary -Force | Out-Null
$start = [Diagnostics.ProcessStartInfo]::new('C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Unity.exe')
$logName = if ($Action -eq 'InspectBuildReport') { 'bot-build-report-2.1.0.log' } else { 'bot-sdk-export-2.1.0.log' }
$log = Join-Path $repository ('Reports/Echo/' + $logName)
$start.Arguments = "-batchmode -quit -force-d3d11 -projectPath `"$resolvedProject`" -executeMethod EchoBotRelease.$Action -logFile `"$log`""
$start.UseShellExecute = $false
$start.CreateNoWindow = $true
$start.WindowStyle = [Diagnostics.ProcessWindowStyle]::Hidden
$start.EnvironmentVariables['TEMP'] = $temporary
$start.EnvironmentVariables['TMP'] = $temporary
$process = [Diagnostics.Process]::Start($start)
$process.WaitForExit()
if ($process.ExitCode -ne 0) { throw "Unity exited with $($process.ExitCode). See $log" }
Write-Output "Duo SDK export finished. See $log"
