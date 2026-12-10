$ErrorActionPreference = 'Stop'
$project = (Resolve-Path (Join-Path $PSScriptRoot '../../..')).Path
$verify = Join-Path (Split-Path $project -Parent) '.codex/MagneticArtVerify'
if (-not (Test-Path -LiteralPath "$verify/Assets/Scenes/MinimalExample.unity")) {
    throw 'Prepare .codex/MagneticArtVerify with the official SDK project first.'
}
if (Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" |
    Where-Object { $_.CommandLine -like "*$verify*" }) {
    throw 'The Magnetic art verification project is already open.'
}
foreach ($file in 'PortBuildCommon.cs', 'PortArt.cs') {
    Copy-Item -LiteralPath "$project/Assets/Editor/$file" -Destination "$verify/Assets/Editor/$file" -Force
}
Copy-Item -LiteralPath "$project/Assets/Editor/MagneticCoop/MagneticCoopBuilder.cs" -Destination "$verify/Assets/Editor" -Force
Copy-Item -LiteralPath "$project/Assets/Editor/MagneticCoopArt.cs" -Destination "$verify/Assets/Editor" -Force
Copy-Item -LiteralPath "$PSScriptRoot/MagneticCoopArtReview.cs" -Destination "$verify/Assets/Editor" -Force
Copy-Item -LiteralPath "$project/Assets/Port/MagneticRun/DuoArt" -Destination "$verify/Assets/Port/MagneticRun" -Recurse -Force
$taskTemp = Join-Path $verify 'TempMagneticCoopArt'
New-Item -ItemType Directory -Force -Path $taskTemp | Out-Null
$previousTemp = $env:TEMP
$previousTmp = $env:TMP
try {
    $env:TEMP = $taskTemp
    $env:TMP = $taskTemp
    $process = Start-Process 'C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Unity.exe' -ArgumentList @(
        '-batchmode', '-quit', '-projectPath', $verify,
        '-executeMethod', 'MagneticCoopArtReview.Run', '-logFile', "$verify/CoopArtReview.log"
    ) -WindowStyle Hidden -PassThru -Wait
    if ($process.ExitCode -ne 0) {
        throw "Unity exited with $($process.ExitCode). Read $verify/CoopArtReview.log"
    }
    Write-Output "$verify/CoopArtReview.log"
}
finally {
    $env:TEMP = $previousTemp
    $env:TMP = $previousTmp
}
