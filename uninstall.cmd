@echo off
cd /d "%~dp0"
powershell -NoProfile -ExecutionPolicy Bypass -File app\restaurer.ps1
pause
