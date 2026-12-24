param(
    [string]$Project = 'C:/Users/USER/Single/PlungerCoopVerify',
    [ValidateSet('Export','Report')][string]$Action = 'Export'
)
$ErrorActionPreference = 'Stop'
$repository = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../..')).Path
$resolvedProject = (Resolve-Path -LiteralPath $Project).Path
if ((Split-Path -Path $resolvedProject -Leaf) -ne 'PlungerCoopVerify') {
    throw 'Use the dedicated PlungerCoopVerify project.'
}
foreach ($folder in @('Assets/Port/PlungerBot','Assets/Editor/PlungerBot','Assets/Editor/PlungerLaunch')) {
    New-Item -ItemType Directory -Path (Join-Path $resolvedProject $folder) -Force | Out-Null
}
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Port/MultiplayerCommon.txt') -Destination (Join-Path $resolvedProject 'Assets/Port/MultiplayerCommon.txt')
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Port/PlungerBot/PlungerBot.txt') -Destination (Join-Path $resolvedProject 'Assets/Port/PlungerBot/PlungerBot.txt')
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/PlungerBot/PlungerBotRelease.cs') -Destination (Join-Path $resolvedProject 'Assets/Editor/PlungerBot/PlungerBotRelease.cs')
foreach ($name in @('PlungerLaunchArt.cs','PlungerCoopArt.cs')) {
    Copy-Item -LiteralPath (Join-Path $repository ('Assets/Editor/PlungerLaunch/' + $name)) -Destination (Join-Path $resolvedProject ('Assets/Editor/PlungerLaunch/' + $name))
}
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Port/CompanionCommon.txt') -Destination (Join-Path $resolvedProject 'Assets/Port/CompanionCommon.txt')
Copy-Item -LiteralPath (Join-Path $repository 'Assets/Editor/CompanionMarkers.cs') -Destination (Join-Path $resolvedProject 'Assets/Editor/CompanionMarkers.cs')
$models = Join-Path $resolvedProject 'Assets/Port/ArtModels/PlungerLaunch'
New-Item -ItemType Directory -Path $models -Force | Out-Null
Get-ChildItem -LiteralPath (Join-Path $repository 'Assets/Port/ArtModels/PlungerLaunch') | Copy-Item -Destination $models -Recurse -Force
$artManifest = Get-Content -Raw -LiteralPath (Join-Path $repository 'Reports/Plunger/ArtCoop/source-hashes.json') | ConvertFrom-Json
$synchronized = @()
foreach ($asset in $artManifest.source_sha256.PSObject.Properties) {
    if ($asset.Name -like 'Assets/Port/Materials/Plunger*' -or $asset.Name -like 'Assets/Port/ArtMeshes/Plunger*') {
        $source = Join-Path $repository $asset.Name
        $destination = Join-Path $resolvedProject $asset.Name
        $hash = (Get-FileHash -LiteralPath $source).Hash.ToLowerInvariant()
        if ($hash -ne $asset.Value) { throw ('Frozen Plunger art hash differs: ' + $asset.Name) }
        New-Item -ItemType Directory -Path (Split-Path -Parent $destination) -Force | Out-Null
        Copy-Item -LiteralPath $source -Destination $destination -Force
        if (Test-Path -LiteralPath ($source + '.meta')) { Copy-Item -LiteralPath ($source + '.meta') -Destination ($destination + '.meta') -Force }
        $synchronized += [ordered]@{ path = $asset.Name; source_sha256 = $hash; copy_sha256 = (Get-FileHash -LiteralPath $destination).Hash.ToLowerInvariant() }
    }
}
$synchronized | ConvertTo-Json | Set-Content -Encoding utf8 -LiteralPath (Join-Path $repository 'Reports/Plunger/Coop/input-art-sync.json')
$temporary = Join-Path $resolvedProject 'TempPlungerCoopSDK'
New-Item -ItemType Directory -Path $temporary -Force | Out-Null
$start = [Diagnostics.ProcessStartInfo]::new('C:/Program Files/Unity/Hub/Editor/6000.1.9f1/Editor/Unity.exe')
$method = if ($Action -eq 'Export') { 'PlungerBotRelease.BuildAndExport' } else { 'PlungerBotRelease.InspectBuildReport' }
$log = Join-Path $repository ('Reports/Plunger/bot-sdk-' + $Action.ToLowerInvariant() + '.log')
$start.Arguments = "-batchmode -quit -force-d3d11 -projectPath `"$resolvedProject`" -executeMethod $method -logFile `"$log`""
$start.UseShellExecute = $false
$start.CreateNoWindow = $true
$start.WindowStyle = [Diagnostics.ProcessWindowStyle]::Hidden
$start.EnvironmentVariables['TEMP'] = $temporary
$start.EnvironmentVariables['TMP'] = $temporary
$start.EnvironmentVariables['ANDROID_ADB_SERVER_PORT'] = '5074'
$process = [Diagnostics.Process]::Start($start)
Write-Output "Plunger cooperative $Action process $($process.Id), log $log"
$process.WaitForExit()
if ($process.ExitCode -ne 0) { throw "Unity exited $($process.ExitCode). See $log" }
Write-Output "Plunger cooperative $Action completed."
