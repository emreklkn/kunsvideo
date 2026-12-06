@echo off
setlocal
chcp 65001 >nul
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0scripts\install-local.ps1"
if errorlevel 1 (
    echo.
    echo Kurulum sirasinda bir hata olustu.
    pause
    exit /b 1
)
timeout /t 2 >nul
