param(
    [string]$Project = 'C:/Users/USER/Single/SquishyVerify'
)
$ErrorActionPreference = 'Stop'
$repository = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$resolvedProject = (Resolve-Path -LiteralPath $Project).Path
if ((Split-Path -Path $resolvedProject -Leaf) -ne 'SquishyVerify') {
    throw 'The coop release builder expects the existing SquishyVerify project.'
}
$coopAssets = Join-Path $resolvedProject 'Assets/Port/SquishyBot'
New-Item -ItemType Directory -Path $coopAssets -Force | Out-Null
Get-ChildItem -LiteralPath (Join-Path $repository 'Assets/Port/SquishyBot') | Copy-Item -Destination $coopAssets -Recurse -Force
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Port/CompanionCommon.txt') -Destination (Join-Path $resolvedProject 'Assets/Port')
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/CompanionMarkers.cs') -Destination (Join-Path $resolvedProject 'Assets/Editor/CompanionMarkers.cs')
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Port/HandHit.txt'),(Join-Path $repository 'Assets/Port/MultiplayerCommon.txt') -Destination (Join-Path $resolvedProject 'Assets/Port')
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/SquishyCoop/SquishyCoopMarkers.cs') -Destination (Join-Path $resolvedProject 'Assets/Editor/SquishyCoopMarkers.cs')
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/SquishyCoop/SquishyBotRelease.cs') -Destination (Join-Path $resolvedProject 'Assets/Editor/SquishyBotRelease.cs')
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/SquishySquadArt.cs') -Destination (Join-Path $resolvedProject 'Assets/Editor/SquishySquadArt.cs')
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Shaders/3DText_WithCulling.shader') -Destination (Join-Path $resolvedProject 'Assets/Shaders/3DText_WithCulling.shader')
$artAssets = Join-Path $resolvedProject 'Assets/Port/SquishySquad'
New-Item -ItemType Directory -Path $artAssets -Force | Out-Null
Get-ChildItem -LiteralPath (Join-Path $repository 'Assets/Port/SquishySquad') |
    Copy-Item -Destination $artAssets -Recurse -Force
$temporary = Join-Path $resolvedProject 'TempSquishyBotSDK'
New-Item -ItemType Directory -Path $temporary -Force | Out-Null
$start = [Diagnostics.ProcessStartInfo]::new('C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Unity.exe')
$log = Join-Path $repository 'Reports/Squishy/bot-sdk-export-2.1.0.log'
$start.Arguments = "-batchmode -quit -force-d3d11 -projectPath `"$resolvedProject`" -executeMethod SquishyBotRelease.BuildAndExport -logFile `"$log`""
$start.UseShellExecute = $false
$start.CreateNoWindow = $true
$start.WindowStyle = [Diagnostics.ProcessWindowStyle]::Hidden
$start.EnvironmentVariables['TEMP'] = $temporary
$start.EnvironmentVariables['TMP'] = $temporary
$process = [Diagnostics.Process]::Start($start)
$process.WaitForExit()
if ($process.ExitCode -ne 0) { throw "Unity exited with $($process.ExitCode). See $log" }
Write-Output "Companion SDK export finished. See $log"
