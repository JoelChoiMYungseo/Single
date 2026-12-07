param(
    [string]$VerificationProject = 'C:/Users/USER/Single/PlungerArtVerify'
)

$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath $VerificationProject).Path
$temporary = Join-Path $project 'PlungerTemp'
New-Item -ItemType Directory -Force -Path $temporary | Out-Null
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'PlungerLaunchVerification.cs') -Destination (Join-Path $project 'Assets/Editor/PlungerLaunch/PlungerLaunchVerification.cs')
$editor = 'C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Unity.exe'
$arguments = @('-batchmode', '-quit', '-force-d3d11', '-projectPath', ('"' + $project + '"'),
    '-executeMethod', 'PlungerLaunchVerification.Export', '-logFile', ('"' + (Join-Path $project 'export-isolated.log') + '"'))
$process = Start-Process -FilePath $editor -ArgumentList $arguments -Environment @{ TMP = $temporary; TEMP = $temporary } -WindowStyle Hidden -PassThru
Write-Output "Plunger export process $($process.Id)"
