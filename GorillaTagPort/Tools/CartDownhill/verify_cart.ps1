param(
    [string]$VerifyRoot = (Join-Path $env:LOCALAPPDATA 'Temp/CartDownhill-ArtVerify'),
    [string]$Unity = 'C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Unity.exe'
)
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
New-Item -ItemType Directory -Force $VerifyRoot | Out-Null
$VerifyRoot = (Resolve-Path $VerifyRoot).Path
if ($VerifyRoot -eq $project) { throw 'Use an isolated Cart verification directory.' }
$active = Get-CimInstance Win32_Process -Filter "Name='Unity.exe'" |
    Where-Object { $_.CommandLine -and $_.CommandLine.Contains($VerifyRoot) }
if ($active) { throw 'The Cart verification editor is already running.' }

foreach ($folder in @('Assets','Packages','ProjectSettings')) {
    robocopy (Join-Path $project $folder) (Join-Path $VerifyRoot $folder) /E /MT:8 /R:1 /W:1 /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "Copy failed for $folder." }
}
$builderPath = Join-Path $VerifyRoot 'Assets/Editor/CartPortBuilder.cs'
$builder = Get-Content -Raw $builderPath
if (-not ($builder.Contains('PortMapArt.DressCourse(content, "Cart");') -or $builder.Contains('CartDownhillArt.Apply(content);'))) {
    throw 'CartPortBuilder changed. Review the Cart art integration point.'
}
$builder.Replace('PortMapArt.DressCourse(content, "Cart");','CartDownhillArt.Apply(content);') |
    Set-Content -Encoding utf8 $builderPath
Copy-Item (Join-Path $PSScriptRoot 'CartArtVerify.cs') (Join-Path $VerifyRoot 'Assets/Editor/CartArtVerify.cs') -Force
$exporterPath = Join-Path $VerifyRoot 'Assets/Editor/PortBatchExporter.cs'
$exporter = Get-Content -Raw $exporterPath
$exporter.Replace('"PortSuite-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")',
    '"CartOutput-" + DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")') |
    Set-Content -Encoding utf8 $exporterPath

$oldTmp, $oldTemp = $env:TMP, $env:TEMP
try {
    $cartTemp = Join-Path $VerifyRoot 'CartTemp'
    New-Item -ItemType Directory -Force $cartTemp | Out-Null
    $env:TMP, $env:TEMP = $cartTemp, $cartTemp
    foreach ($job in @(
        @{ Method = 'CartArtVerify.BuildAndCapture'; Log = 'art-resumed.log' },
        @{ Method = 'CartArtVerify.Export'; Log = 'quest-isolated.log' }
    )) {
        $arguments = '-batchmode -force-d3d11 -projectPath "{0}" -executeMethod {1} -quit -logFile "{0}/{2}"' -f $VerifyRoot,$job.Method,$job.Log
        $process = Start-Process -FilePath $Unity -ArgumentList $arguments -WindowStyle Hidden -PassThru
        $process.WaitForExit()
        if ($process.ExitCode -ne 0) { throw "Cart verification failed. Read $($job.Log)." }
    }
} finally {
    $env:TMP, $env:TEMP = $oldTmp, $oldTemp
}
Write-Output "Cart captures and exported ZIP are in $VerifyRoot."

