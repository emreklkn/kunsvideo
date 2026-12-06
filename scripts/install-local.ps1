[CmdletBinding()]
param(
    [string]$InstallDir = (Join-Path $env:LocalAppData "Programs\kunsvideo"),
    [switch]$NoLaunch
)

$ErrorActionPreference = "Stop"

$repoRoot = Split-Path -Parent $PSScriptRoot
$publishDir = Join-Path $repoRoot "artifacts\publish\win-x64"
$sourceExe = Join-Path $publishDir "kunsvideo.App.exe"

if (-not (Test-Path $sourceExe)) {
    if (Get-Command dotnet -ErrorAction SilentlyContinue) {
        Write-Host "Hazir paket bulunamadi; derleniyor..." -ForegroundColor Cyan
        & (Join-Path $PSScriptRoot "publish.ps1") -Version "1.1.0" -Configuration "Release"
    }
    else {
        Write-Host "Yerel paket ve .NET SDK bulunamadi; GitHub Releases uzerinden indiriliyor..." -ForegroundColor Yellow
        & (Join-Path $PSScriptRoot "install.ps1") -InstallDir $InstallDir
        exit 0
    }
}

Get-Process -Name "kunsvideo.App" -ErrorAction SilentlyContinue | ForEach-Object {
    try {
        if ($_.MainModule -and $_.MainModule.FileName.StartsWith($InstallDir, [StringComparison]::OrdinalIgnoreCase)) {
            $null = $_.CloseMainWindow()
            if (-not $_.WaitForExit(3000)) {
                $_.Kill()
            }
        }
    }
    catch {
    }
}

Write-Host "Kuruluyor: $InstallDir" -ForegroundColor Cyan
New-Item -ItemType Directory -Path $InstallDir -Force | Out-Null
Copy-Item (Join-Path $publishDir "*") $InstallDir -Recurse -Force

$installedExe = Join-Path $InstallDir "kunsvideo.App.exe"
if (-not (Test-Path $installedExe)) {
    throw "Kurulum tamamlanamadi: $installedExe bulunamadi."
}

$wsh = New-Object -ComObject WScript.Shell

$startMenuDir = Join-Path ([Environment]::GetFolderPath("Programs")) "kunsvideo"
New-Item -ItemType Directory -Path $startMenuDir -Force | Out-Null
$startMenuShortcut = Join-Path $startMenuDir "kunsvideo.lnk"
$s1 = $wsh.CreateShortcut($startMenuShortcut)
$s1.TargetPath = $installedExe
$s1.WorkingDirectory = $InstallDir
$s1.Description = "kunsvideo Ekran ve Kamera Kaydedici"
$s1.IconLocation = "$installedExe,0"
$s1.Save()

$desktopShortcut = Join-Path ([Environment]::GetFolderPath("Desktop")) "kunsvideo.lnk"
$s2 = $wsh.CreateShortcut($desktopShortcut)
$s2.TargetPath = $installedExe
$s2.WorkingDirectory = $InstallDir
$s2.Description = "kunsvideo Ekran ve Kamera Kaydedici"
$s2.IconLocation = "$installedExe,0"
$s2.Save()

Write-Host ""
Write-Host "kunsvideo basariyla kuruldu!" -ForegroundColor Green
Write-Host "  Kurulum klasoru : $InstallDir"
Write-Host "  Masaustu kisayolu: $desktopShortcut"
Write-Host "  Baslat Menusu    : $startMenuShortcut"

if (-not $NoLaunch) {
    Write-Host ""
    Write-Host "kunsvideo baslatiliyor..." -ForegroundColor Cyan
    Start-Process -FilePath $installedExe
}
