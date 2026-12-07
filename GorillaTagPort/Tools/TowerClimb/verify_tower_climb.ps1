param(
    [string]$ProjectPath = (Join-Path $PSScriptRoot '../../../.codex/TowerClimbVerify'),
    [ValidateSet('Baseline','Candidate','ExportQuest')]
    [string[]]$Steps = @('Candidate','ExportQuest')
)

$ErrorActionPreference = 'Stop'
$project = (Resolve-Path -LiteralPath $ProjectPath).Path
if (-not (Test-Path -LiteralPath (Join-Path $project 'Assets/Editor/TowerClimb/TowerClimbVerify.cs'))) {
    throw 'Prepare the dedicated Tower validation copy and copy TowerClimbVerify.cs into its Editor folder.'
}
$unity = 'C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Unity.exe'
$privateTemp = New-Item -ItemType Directory -Force -Path (Join-Path $project 'TowerClimbTemp')
$oldTemp = $env:TEMP
$oldTmp = $env:TMP
try {
    $env:TEMP = $privateTemp.FullName
    $env:TMP = $privateTemp.FullName
    foreach ($step in $Steps) {
        $log = Join-Path $project ("TowerClimb-$step-" + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.log')
        $arguments = "-batchmode -quit -force-d3d11 -buildTarget Android -projectPath `"$project`" -executeMethod TowerClimbVerify.$step -logFile `"$log`""
        $process = Start-Process -WindowStyle Hidden -FilePath $unity -ArgumentList $arguments -PassThru -Wait
        if ($process.ExitCode -ne 0) {
            Get-Content -LiteralPath $log -Tail 40
            throw "Tower Climb $step failed with exit code $($process.ExitCode)."
        }
        Write-Output $log
    }
}
finally {
    $env:TEMP = $oldTemp
    $env:TMP = $oldTmp
}
