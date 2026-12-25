@echo off
cd /d "%~dp0"
rem Already installed: closes GlowUp, then builds the new version. / Deja installe : ferme GlowUp, puis fabrique la nouvelle version.
if exist app\GlowUp.exe powershell -NoProfile -ExecutionPolicy Bypass -Command ". .\app\commun.ps1; Stop-GlowUp"
call "%~dp0build.cmd"
if errorlevel 1 echo Build failed / Compilation impossible & pause & exit /b 1
powershell -NoProfile -ExecutionPolicy Bypass -File app\installer.ps1
"%SystemRoot%\System32\timeout.exe" /t 4 >nul
