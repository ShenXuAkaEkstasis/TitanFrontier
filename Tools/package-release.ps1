param([string]$Version = "v0.1.0")
$Root = Split-Path -Parent $PSScriptRoot
$ReleaseDir = Join-Path $Root "Releases"
New-Item -ItemType Directory -Force -Path $ReleaseDir | Out-Null

$Windows = Join-Path $Root "Builds/Windows"
if (Test-Path $Windows) {
    Compress-Archive -Path "$Windows/*" -DestinationPath (Join-Path $ReleaseDir "TitanFrontier-$Version-Windows.zip") -Force
}

$Linux = Join-Path $Root "Builds/Linux"
if (Test-Path $Linux) {
    Compress-Archive -Path "$Linux/*" -DestinationPath (Join-Path $ReleaseDir "TitanFrontier-$Version-Linux.zip") -Force
}

Write-Host "Release archives are in Releases/."
