param(
    [ValidateSet('Check', 'Capture')]
    [string]$Action = 'Check',
    [string]$Project = 'C:/Users/USER/Single/.codex/SquishyArtCoopVerify'
)
$ErrorActionPreference = 'Stop'
$resolved = (Resolve-Path -LiteralPath $Project).Path
if ((Split-Path $resolved -Leaf) -ne 'SquishyArtCoopVerify') {
    throw 'Use the dedicated SquishyArtCoopVerify copy.'
}
$temporary = Join-Path $resolved 'TempSquishyArtCoop'
New-Item -ItemType Directory -Path $temporary -Force | Out-Null
$start = New-Object Diagnostics.ProcessStartInfo
$start.FileName = 'C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Unity.exe'
$log = Join-Path $resolved ("coop-art-" + $Action + '.log')
$start.Arguments = "-batchmode -quit -force-d3d11 -projectPath `"$resolved`" -executeMethod SquishyCoopArtVerify.$Action -logFile `"$log`""
$start.UseShellExecute = $false
$start.CreateNoWindow = $true
$start.WindowStyle = [Diagnostics.ProcessWindowStyle]::Hidden
$start.EnvironmentVariables['TEMP'] = $temporary
$start.EnvironmentVariables['TMP'] = $temporary
$process = [Diagnostics.Process]::Start($start)
$process.WaitForExit()
if ($process.ExitCode -ne 0) { throw "Unity exited with $($process.ExitCode). See $log" }
