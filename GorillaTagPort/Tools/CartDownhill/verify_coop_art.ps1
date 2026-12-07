param(
    [string]$VerifyRoot = (Join-Path (Resolve-Path "$PSScriptRoot/../../..").Path '.codex/CartArtVerify'),
    [string]$Method = 'CartCoopArtVerify.Preview'
)
$ErrorActionPreference='Stop'
$source=(Resolve-Path "$PSScriptRoot/../..").Path
New-Item -ItemType Directory -Force $VerifyRoot | Out-Null
$VerifyRoot=(Resolve-Path $VerifyRoot).Path
if($VerifyRoot -eq $source){throw 'Use an isolated art verification project.'}
$active=Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" |
    Where-Object {$_.CommandLine -and $_.CommandLine.Contains($VerifyRoot)}
if($active){throw 'Cart art verification is already running.'}
foreach($folder in @('Assets','Packages','ProjectSettings')){
    robocopy "$source/$folder" "$VerifyRoot/$folder" /E /MT:8 /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if($LASTEXITCODE -ge 8){throw "Copy failed: $folder"}
}
Copy-Item "$PSScriptRoot/CartCoopArtVerify.cs" "$VerifyRoot/Assets/Editor" -Force
$cartTemp=Join-Path $VerifyRoot 'CartArtTemp'
New-Item -ItemType Directory -Force $cartTemp | Out-Null
$previousTmp,$previousTemp=$env:TMP,$env:TEMP
try {
    $env:TMP,$env:TEMP=$cartTemp,$cartTemp
    $arguments='-batchmode -force-d3d11 -projectPath "{0}" -executeMethod {1} -quit -logFile "{0}/coop-art.log"' -f $VerifyRoot,$Method
    $process=Start-Process 'C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Unity.exe' -ArgumentList $arguments -WindowStyle Hidden -PassThru
    $process.WaitForExit()
    if($process.ExitCode -ne 0){throw 'Cart art verification failed. Read coop-art.log.'}
} finally {
    $env:TMP,$env:TEMP=$previousTmp,$previousTemp
}
Write-Output "Cart art captures are in $VerifyRoot/ArtMedia."
