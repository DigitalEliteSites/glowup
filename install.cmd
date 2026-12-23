@echo off
cd /d "%~dp0"
if not exist app\GlowUp.exe call "%~dp0build.cmd"
if not exist app\GlowUp.exe (echo Build failed / Compilation impossible & pause & exit /b 1)
powershell -NoProfile -ExecutionPolicy Bypass -File app\installer.ps1
"%SystemRoot%\System32\timeout.exe" /t 4 >nul
