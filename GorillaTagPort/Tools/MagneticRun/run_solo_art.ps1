$ErrorActionPreference = 'Stop'
$project = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$verification = Join-Path (Split-Path $project -Parent) '.codex/MagneticArtVerify'
if (-not (Test-Path -LiteralPath "$verification/Assets/Scenes/MagneticPort.unity")) {
    throw 'Prepare the dedicated .codex/MagneticArtVerify project copy first.'
}
$processes = Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" |
    Where-Object { $_.CommandLine -like "*$verification*" }
if ($processes) {
    throw 'Magnetic art verification Unity is already running.'
}
Copy-Item -LiteralPath "$project/Assets/Editor/MagneticSoloArt.cs" -Destination "$verification/Assets/Editor" -Force
Copy-Item -LiteralPath "$project/Assets/Editor/MagneticRunArt.cs" -Destination "$verification/Assets/Editor" -Force
Copy-Item -LiteralPath "$project/Assets/Port/MagneticRun/SoloArt" -Destination "$verification/Assets/Port/MagneticRun" -Recurse -Force
Copy-Item -LiteralPath "$PSScriptRoot/MagneticSoloArtReview.cs" -Destination "$verification/Assets/Editor" -Force
$taskTemp = Join-Path $verification 'TempMagneticSoloArt'
New-Item -ItemType Directory -Force -Path $taskTemp | Out-Null
$oldTemp = $env:TEMP
$oldTmp = $env:TMP
try {
    $env:TEMP = $taskTemp
    $env:TMP = $taskTemp
    $log = Join-Path $verification 'SoloArtReview.log'
    $process = Start-Process 'C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Unity.exe' -ArgumentList @(
        '-batchmode', '-quit', '-projectPath', $verification,
        '-executeMethod', 'MagneticSoloArtReview.Run', '-logFile', $log
    ) -WindowStyle Hidden -PassThru -Wait
    if ($process.ExitCode -ne 0) {
        throw "Unity exited with $($process.ExitCode). Read $log"
    }
    Write-Output $log
}
finally {
    $env:TEMP = $oldTemp
    $env:TMP = $oldTmp
}
