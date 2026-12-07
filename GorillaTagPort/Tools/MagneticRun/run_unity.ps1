param(
    [ValidateSet('RecaptureSavedScene', 'ExportQuest', 'CaptureAndCheck', 'ValidateMultiplayer')]
    [string] $Action = 'RecaptureSavedScene'
)

$ErrorActionPreference = 'Stop'
$workspace = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
$verification = Join-Path (Split-Path $workspace -Parent) 'MagneticArtVerify'
$unity = 'C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Unity.exe'
$probe = Join-Path $PSScriptRoot 'MagneticRunArtCheck.cs'
if (-not (Test-Path -LiteralPath "$verification/Assets/Editor/MagneticPortBuilder.cs")) {
    throw "Prepare the MagneticArtVerify project copy first."
}

Copy-Item -LiteralPath $probe -Destination "$verification/Assets/Editor/MagneticRunArtCheck.cs" -Force
$method = "MagneticRunArtCheck.$Action"
if ($Action -eq 'ValidateMultiplayer') {
    Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'MagneticMultiplayerVerify.cs') -Destination "$verification/Assets/Editor/MagneticMultiplayerVerify.cs" -Force
    foreach ($source in @('HandHit.txt', 'MultiplayerCommon.txt', 'MagneticRun.txt', 'MultiplayerSources.json')) {
        Copy-Item -LiteralPath (Join-Path $workspace "Assets/Port/$source") -Destination "$verification/Assets/Port/$source" -Force
    }
    foreach ($builder in @('PortBuildCommon.cs', 'PortBatchExporter.cs', 'MagneticPortBuilder.cs')) {
        Copy-Item -LiteralPath (Join-Path $workspace "Assets/Editor/$builder") -Destination "$verification/Assets/Editor/$builder" -Force
    }
    $method = 'MagneticMultiplayerVerify.Run'
}
$taskTemp = Join-Path $verification 'TempMagneticArt'
New-Item -ItemType Directory -Force -Path $taskTemp | Out-Null
$oldTemp = $env:TEMP
$oldTmp = $env:TMP
try {
    $env:TEMP = $taskTemp
    $env:TMP = $taskTemp
    $log = Join-Path $verification "$Action.log"
    if ($Action -eq 'ValidateMultiplayer') {
        $log = Join-Path $workspace 'Reports/Magnetic/logs/Unity-SDK-validation.log'
    }
    $process = Start-Process -FilePath $unity -ArgumentList @(
        '-batchmode', '-quit', '-projectPath', $verification,
        '-executeMethod', $method, '-logFile', $log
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
