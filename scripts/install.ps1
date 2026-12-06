[CmdletBinding()]
param(
    [string]$InstallDir = (Join-Path $env:LocalAppData "Programs\kunsvideo")
)

$ErrorActionPreference = "Stop"

$repo = "emreklkn/kunsvideo"
$apiUrl = "https://api.github.com/repos/$repo/releases/latest"

Write-Host "Fetching latest kunsvideo release from GitHub..." -ForegroundColor Cyan
$headers = @{ "User-Agent" = "kunsvideo-installer" }
$release = Invoke-RestMethod -Uri $apiUrl -Headers $headers

$asset = $release.assets | Where-Object { $_.name -like "kunsvideo-*-win-x64-portable.zip" } | Select-Object -First 1
if (-not $asset) {
    throw "No win-x64 portable zip asset found in release $($release.tag_name)."
}

$tempZip = Join-Path $env:TEMP $asset.name
Write-Host "Downloading $($asset.name) ($($release.tag_name))..." -ForegroundColor Cyan
Invoke-WebRequest -Uri $asset.browser_download_url -OutFile $tempZip -UseBasicParsing

if (Test-Path $InstallDir) {
    Write-Host "Updating existing installation at $InstallDir..." -ForegroundColor Yellow
    Remove-Item $InstallDir -Recurse -Force
}

New-Item -ItemType Directory -Path $InstallDir -Force | Out-Null
Expand-Archive -Path $tempZip -DestinationPath $InstallDir -Force
Remove-Item $tempZip -Force

$exePath = Join-Path $InstallDir "kunsvideo.App.exe"
if (-not (Test-Path $exePath)) {
    throw "Expected executable not found after extraction: $exePath"
}

$startMenuDir = Join-Path ([Environment]::GetFolderPath("Programs")) "kunsvideo"
New-Item -ItemType Directory -Path $startMenuDir -Force | Out-Null
$shortcutPath = Join-Path $startMenuDir "kunsvideo.lnk"

$wsh = New-Object -ComObject WScript.Shell
$shortcut = $wsh.CreateShortcut($shortcutPath)
$shortcut.TargetPath = $exePath
$shortcut.WorkingDirectory = $InstallDir
$shortcut.Description = "kunsvideo Screen & Webcam Recorder"
$shortcut.IconLocation = "$exePath,0"
$shortcut.Save()

$desktopShortcut = Join-Path ([Environment]::GetFolderPath("Desktop")) "kunsvideo.lnk"
$dShortcut = $wsh.CreateShortcut($desktopShortcut)
$dShortcut.TargetPath = $exePath
$dShortcut.WorkingDirectory = $InstallDir
$dShortcut.Description = "kunsvideo Screen & Webcam Recorder"
$dShortcut.IconLocation = "$exePath,0"
$dShortcut.Save()

Write-Host ""
Write-Host "kunsvideo $($release.tag_name) installed successfully!" -ForegroundColor Green
Write-Host "  Install folder: $InstallDir"
Write-Host "  Desktop:        $desktopShortcut"
Write-Host "  Start Menu:     $shortcutPath"
Write-Host ""
Write-Host "Launching kunsvideo..." -ForegroundColor Cyan
Start-Process -FilePath $exePath
