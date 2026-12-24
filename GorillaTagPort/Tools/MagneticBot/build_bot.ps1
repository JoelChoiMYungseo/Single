param([ValidateSet('BuildAndExport','InspectBuildReport','PrepareOnly')][string]$Action='BuildAndExport')
$ErrorActionPreference='Stop'
$repository=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$project=Join-Path (Split-Path $repository -Parent) 'MagneticBotVerify'
if (-not (Test-Path -LiteralPath "$project/ProjectSettings/ProjectVersion.txt")) {
    New-Item -ItemType Directory -Force -Path $project | Out-Null
    foreach ($folder in @('Assets','Packages','ProjectSettings')) {
        & robocopy (Join-Path (Split-Path $repository -Parent) "MagneticCoopVerify/$folder") "$project/$folder" /E /R:1 /W:1 /NFL /NDL /NJH /NJS
        if ($LASTEXITCODE -ge 8) { throw "Verification project copy failed: $folder" }
    }
}
if (-not (Test-Path -LiteralPath "$project/Library/SourceAssetDB")) {
    & robocopy (Join-Path (Split-Path $repository -Parent) 'MagneticCoopVerify/Library') "$project/Library" /E /R:1 /W:1 /NFL /NDL /NJH /NJS /XF '*-lock' '*.lock' 'EditorInstance.json' 'ilpp.pid'
    if ($LASTEXITCODE -ge 8) { throw 'Warm verification cache copy failed.' }
}
New-Item -ItemType Directory -Force -Path "$project/Assets/Port/MagneticCoop" | Out-Null
Get-ChildItem -LiteralPath "$repository/Assets/Port/MagneticCoop" -File | Copy-Item -Destination "$project/Assets/Port/MagneticCoop" -Force
Get-ChildItem -LiteralPath "$repository/Assets/Editor/MagneticBot" -Filter '*.cs' | Copy-Item -Destination "$project/Assets/Editor" -Force
Copy-Item -LiteralPath "$repository/Assets/Editor/MagneticCoopArt.cs" -Destination "$project/Assets/Editor/MagneticCoopArt.cs" -Force
foreach ($file in @('HandHit.txt','MultiplayerCommon.txt')) {
    Copy-Item -LiteralPath "$repository/Assets/Port/$file" -Destination "$project/Assets/Port/$file" -Force
}
$art="$project/Assets/Port/MagneticRun/DuoArt"
New-Item -ItemType Directory -Force -Path $art | Out-Null
Get-ChildItem -LiteralPath "$repository/Assets/Port/MagneticRun/DuoArt" | Copy-Item -Destination $art -Recurse -Force
New-Item -ItemType Directory -Force -Path "$project/Assets/Port/MagneticBot" | Out-Null
Get-ChildItem -LiteralPath "$repository/Assets/Port/MagneticBot" -File | Copy-Item -Destination "$project/Assets/Port/MagneticBot" -Force
Copy-Item -LiteralPath "$repository/Assets/Port/CompanionCommon.txt" -Destination "$project/Assets/Port/CompanionCommon.txt" -Force
Copy-Item -LiteralPath "$repository/Assets/Editor/CompanionMarkers.cs" -Destination "$project/Assets/Editor/CompanionMarkers.cs" -Force
if ($Action -eq 'PrepareOnly') { Write-Output 'Prepared bot release inputs. Unity not started.'; return }
$temporary=Join-Path $project 'TempMagneticBotSDK'
New-Item -ItemType Directory -Force -Path $temporary | Out-Null
$log=Join-Path $repository "Reports/Magnetic/Bot/Unity-$Action.log"
$start=[Diagnostics.ProcessStartInfo]::new('C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Unity.exe')
$start.Arguments="-batchmode -quit -force-d3d11 -projectPath `"$project`" -executeMethod MagneticBotRelease.$Action -logFile `"$log`""
$start.UseShellExecute=$false
$start.CreateNoWindow=$true
$start.WindowStyle=[Diagnostics.ProcessWindowStyle]::Hidden
$start.EnvironmentVariables['TEMP']=$temporary
$start.EnvironmentVariables['TMP']=$temporary
$process=[Diagnostics.Process]::Start($start)
$process.WaitForExit()
if ($process.ExitCode -ne 0) { throw "Unity exited with $($process.ExitCode). See $log" }
Write-Output "Magnetic cooperation $Action completed. $log"
