param(
    [string]$Project = 'C:/Users/USER/Single/EchoSoloVerify'
)
$ErrorActionPreference = 'Stop'
$repository = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$resolvedProject = (Resolve-Path -LiteralPath $Project).Path
if ((Split-Path -Path $resolvedProject -Leaf) -ne 'EchoSoloVerify') {
    throw 'The solo release builder expects the existing EchoSoloVerify project.'
}
$soloAssets = Join-Path $resolvedProject 'Assets/Port/EchoSolo'
New-Item -ItemType Directory -Path $soloAssets -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Port/EchoSolo/EchoSolo.txt') -Destination $soloAssets
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/EchoSolo/EchoSoloRelease.cs') -Destination (Join-Path $resolvedProject 'Assets/Editor/EchoSoloRelease.cs')
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/EchoEscapeArt.cs') -Destination (Join-Path $resolvedProject 'Assets/Editor/EchoEscapeArt.cs')
$artAssets = Join-Path $resolvedProject 'Assets/Port/EchoEscape'
New-Item -ItemType Directory -Path $artAssets -Force | Out-Null
Get-ChildItem -LiteralPath (Join-Path $repository 'Assets/Port/EchoEscape') |
    Copy-Item -Destination $artAssets -Recurse -Force
$temporary = Join-Path $resolvedProject 'TempEchoSoloSDK'
New-Item -ItemType Directory -Path $temporary -Force | Out-Null
$start = [Diagnostics.ProcessStartInfo]::new('C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Unity.exe')
$log = Join-Path $repository 'Reports/Echo/solo-sdk-export-1.3.2.log'
$start.Arguments = "-batchmode -quit -force-d3d11 -projectPath `"$resolvedProject`" -executeMethod EchoSoloRelease.BuildAndExport -logFile `"$log`""
$start.UseShellExecute = $false
$start.CreateNoWindow = $true
$start.WindowStyle = [Diagnostics.ProcessWindowStyle]::Hidden
$start.EnvironmentVariables['TEMP'] = $temporary
$start.EnvironmentVariables['TMP'] = $temporary
$process = [Diagnostics.Process]::Start($start)
$process.WaitForExit()
if ($process.ExitCode -ne 0) { throw "Unity exited with $($process.ExitCode). See $log" }
Write-Output "Solo SDK export finished. See $log"
