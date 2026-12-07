param(
    [string]$Project = 'C:/Users/USER/Single/SquishyVerify'
)
$ErrorActionPreference = 'Stop'
throw 'Archived solo release is excluded. Build the two-player cooperative release with build_coop.ps1.'
$repository = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$resolvedProject = (Resolve-Path -LiteralPath $Project).Path
if ((Split-Path -Path $resolvedProject -Leaf) -ne 'SquishyVerify') {
    throw 'The solo release builder expects the existing SquishyVerify project.'
}
$soloAssets = Join-Path $resolvedProject 'Assets/Port/SquishySolo'
New-Item -ItemType Directory -Path $soloAssets -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Port/SquishySolo/SquishySolo.txt') -Destination $soloAssets
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/SquishySolo/SquishySoloRelease.cs') -Destination (Join-Path $resolvedProject 'Assets/Editor/SquishySoloRelease.cs')
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/SquishySquadArt.cs') -Destination (Join-Path $resolvedProject 'Assets/Editor/SquishySquadArt.cs')
$artAssets = Join-Path $resolvedProject 'Assets/Port/SquishySquad'
New-Item -ItemType Directory -Path $artAssets -Force | Out-Null
Get-ChildItem -LiteralPath (Join-Path $repository 'Assets/Port/SquishySquad') |
    Copy-Item -Destination $artAssets -Recurse -Force
$temporary = Join-Path $resolvedProject 'TempSquishySoloSDK'
New-Item -ItemType Directory -Path $temporary -Force | Out-Null
$start = [Diagnostics.ProcessStartInfo]::new('C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Unity.exe')
$log = Join-Path $repository 'Reports/Squishy/solo-sdk-export-1.3.2.log'
$start.Arguments = "-batchmode -quit -force-d3d11 -projectPath `"$resolvedProject`" -executeMethod SquishySoloRelease.BuildAndExport -logFile `"$log`""
$start.UseShellExecute = $false
$start.CreateNoWindow = $true
$start.WindowStyle = [Diagnostics.ProcessWindowStyle]::Hidden
$start.EnvironmentVariables['TEMP'] = $temporary
$start.EnvironmentVariables['TMP'] = $temporary
$process = [Diagnostics.Process]::Start($start)
$process.WaitForExit()
if ($process.ExitCode -ne 0) { throw "Unity exited with $($process.ExitCode). See $log" }
Write-Output "Solo SDK export finished. See $log"
