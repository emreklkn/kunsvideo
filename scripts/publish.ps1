[CmdletBinding()]
param(
    [string]$Version = "1.0.0",
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$appProject = Join-Path $repoRoot "src\kunsvideo.App\kunsvideo.App.csproj"
$publishDir = Join-Path $repoRoot "artifacts\publish\win-x64"
$zipPath = Join-Path $repoRoot "artifacts\kunsvideo-$Version-win-x64-portable.zip"

if (Test-Path $publishDir) {
    Remove-Item $publishDir -Recurse -Force
}

if (Test-Path $zipPath) {
    Remove-Item $zipPath -Force
}

New-Item -ItemType Directory -Path (Split-Path -Parent $zipPath) -Force | Out-Null

Write-Host "Publishing kunsvideo $Version ($Configuration, win-x64 self-contained)..."
dotnet publish $appProject `
    -c $Configuration `
    -r win-x64 `
    --self-contained true `
    -p:Platform=x64 `
    -p:Version=$Version `
    -o $publishDir

if ($LASTEXITCODE -ne 0) {
    throw "dotnet publish failed with exit code $LASTEXITCODE"
}

Write-Host "Creating portable zip at $zipPath..."
Compress-Archive -Path (Join-Path $publishDir "*") -DestinationPath $zipPath -Force

Write-Host "Publish complete:"
Write-Host "  Folder: $publishDir"
Write-Host "  Zip:    $zipPath"
