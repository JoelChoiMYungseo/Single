param(
    [ValidateSet('Build', 'Capture')]
    [string]$Action = 'Build',
    [string]$Project = 'C:/Users/USER/Single/.codex/SquishyArtSoloVerify'
)
$ErrorActionPreference = 'Stop'
$resolved = (Resolve-Path -LiteralPath $Project).Path
if ((Split-Path $resolved -Leaf) -ne 'SquishyArtSoloVerify') {
    throw 'Use the dedicated SquishyArtSoloVerify copy.'
}
$temporary = Join-Path $resolved 'TempSquishyArtSolo'
New-Item -ItemType Directory -Path $temporary -Force | Out-Null
$start = New-Object System.Diagnostics.ProcessStartInfo
$start.FileName = 'C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Unity.exe'
$log = Join-Path $resolved ("solo-art-" + $Action + '.log')
$start.Arguments = "-batchmode -quit -force-d3d11 -projectPath `"$resolved`" -executeMethod SquishySoloArtVerify.$Action -logFile `"$log`""
$start.UseShellExecute = $false
$start.CreateNoWindow = $true
$start.WindowStyle = [System.Diagnostics.ProcessWindowStyle]::Hidden
$start.EnvironmentVariables['TEMP'] = $temporary
$start.EnvironmentVariables['TMP'] = $temporary
$process = [Diagnostics.Process]::Start($start)
$process.WaitForExit()
if ($process.ExitCode -ne 0) { throw "Unity exited with $($process.ExitCode). See $log" }
