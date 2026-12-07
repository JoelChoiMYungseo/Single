param(
    [string]$OutputDirectory = (Join-Path $PSScriptRoot '../Logs/Quest'),
    [string]$Serial
)

$ErrorActionPreference = 'Stop'
$adb = 'C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Data/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb.exe'
if (!(Test-Path -LiteralPath $adb)) { throw "ADB missing: $adb" }
$devices = @(& $adb devices | Where-Object { $_ -match '^\S+\s+device$' })
if (!$Serial) {
    if ($devices.Count -ne 1) { throw 'Connect one Quest and approve USB debugging in the headset, or pass -Serial.' }
    $Serial = ($devices[0] -split '\s+')[0]
}
New-Item -ItemType Directory -Force -Path $OutputDirectory | Out-Null
$stamp = Get-Date -Format 'yyyyMMdd-HHmmss'
$logPath = Join-Path $OutputDirectory "single-1.3.1-qa-$stamp.log"
Write-Host "Recording to $logPath"
Write-Host 'Keep this window open while entering and playing each CUSTOM map. Press Ctrl+C after testing.'
& $adb -s $Serial logcat -T 1 -v threadtime -s 'Unity:*' 'AndroidRuntime:E' 'DEBUG:E' | Tee-Object -FilePath $logPath
