param(
    [ValidateSet('Compare', 'CaptureAndExportQuest', 'ExportQuest')]
    [string]$Action = 'ExportQuest',
    [string]$Project = 'C:/Users/USER/Single/SquishyVerify'
)
$ErrorActionPreference = 'Stop'
$resolved = (Resolve-Path -LiteralPath $Project).Path
if ((Split-Path $resolved -Leaf) -ne 'SquishyVerify') {
    throw 'Use the dedicated SquishyVerify project.'
}
$temporary = Join-Path $resolved 'TempSquishySDK'
New-Item -ItemType Directory -Path $temporary -Force | Out-Null
$start = New-Object System.Diagnostics.ProcessStartInfo
$start.FileName = 'C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Unity.exe'
$log = Join-Path $resolved ($Action + '.log')
$start.Arguments = "-batchmode -quit -force-d3d11 -projectPath `"$resolved`" -executeMethod SquishySquadVerification.$Action -logFile `"$log`""
$start.UseShellExecute = $false
$start.CreateNoWindow = $true
$start.WindowStyle = [System.Diagnostics.ProcessWindowStyle]::Hidden
$start.EnvironmentVariables['TEMP'] = $temporary
$start.EnvironmentVariables['TMP'] = $temporary
$process = [Diagnostics.Process]::Start($start)
$process.WaitForExit()
if ($process.ExitCode -ne 0) { throw "Unity exited with $($process.ExitCode). See $log" }
