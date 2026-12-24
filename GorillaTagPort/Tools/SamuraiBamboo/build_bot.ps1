param(
    [string]$Project='C:/Users/USER/Single/SamuraiCoopVerify',
    [switch]$BuildReportOnly,
    [switch]$NativeAuditOnly
)
$ErrorActionPreference='Stop'
$repository=(Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$verification=[IO.Path]::GetFullPath($Project)
if((Split-Path $verification -Leaf) -ne 'SamuraiCoopVerify'){throw 'Use the dedicated SamuraiCoopVerify project.'}
New-Item -ItemType Directory -Force $verification | Out-Null
if(-not $BuildReportOnly -and -not $NativeAuditOnly){
    # Copy SDK/art data, and an explicit editor dependency list to isolate concurrent game work.
    foreach($folder in 'Assets','Packages','ProjectSettings'){
        $copyArgs=@((Join-Path $repository $folder),(Join-Path $verification $folder),'/E','/NFL','/NDL','/NJH','/NJS','/NP')
        if($folder -eq 'Assets'){$copyArgs+=@('/XD',(Join-Path $repository 'Assets/Editor'))}
        & robocopy @copyArgs
        if($LASTEXITCODE -ge 8){throw "Copy failed for $folder"}
    }
    $editor=Join-Path $verification 'Assets/Editor'
    New-Item -ItemType Directory -Force $editor | Out-Null
    foreach($file in @(
        'Assets/Editor/CompanionMarkers.cs','Assets/Editor/PortBuildCommon.cs','Assets/Editor/PortArt.cs',
        'Assets/Editor/SamuraiPortBuilder.cs','Assets/Editor/SamuraiModelImporter.cs',
        'Assets/Editor/SamuraiCoop/SamuraiBotRelease.cs','Assets/Editor/SamuraiArt/SamuraiCoopArt.cs'
    )){
        Copy-Item -LiteralPath (Join-Path $repository $file) -Destination $editor -Force
    }
}
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/SamuraiCoop/SamuraiBotRelease.cs') -Destination (Join-Path $verification 'Assets/Editor/SamuraiBotRelease.cs') -Force
$temporary=Join-Path $verification 'TempSamuraiBotSDK' 
New-Item -ItemType Directory -Force $temporary | Out-Null
$start=[Diagnostics.ProcessStartInfo]::new('C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Unity.exe')
$method=if($NativeAuditOnly){'AuditNativePlatforms'}elseif($BuildReportOnly){'InspectBuildReport'}else{'BuildAndExport'}
$log=Join-Path $repository ("Reports/Samurai/bot-"+$method+"-1.5.0.log")
$start.Arguments="-batchmode -quit -force-d3d11 -projectPath `"$verification`" -executeMethod SamuraiBotRelease.$method -logFile `"$log`""
$start.UseShellExecute=$false
$start.CreateNoWindow=$true
$start.WindowStyle=[Diagnostics.ProcessWindowStyle]::Hidden
$start.EnvironmentVariables['TEMP']=$temporary
$start.EnvironmentVariables['TMP']=$temporary
$process=[Diagnostics.Process]::Start($start)
$process.WaitForExit()
if($process.ExitCode -ne 0){throw "Unity exit $($process.ExitCode). See $log"}
Write-Output "Samurai cooperative $method finished. See $log"
