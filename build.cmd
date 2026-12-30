@echo off
rem Builds app\GlowUp.exe with the C# compiler that ships inside Windows. Nothing to install.
rem Compile app\GlowUp.exe avec le compilateur C# deja present dans Windows. Rien a installer.
setlocal
cd /d "%~dp0src" || exit /b 1
set "F=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
set "S=%WINDIR%\Microsoft.NET\assembly\GAC_MSIL\System.Runtime\v4.0_4.0.0.0__b03f5f7f11d50a3a\System.Runtime.dll"
set "W=%WINDIR%\System32\WinMetadata\Windows"
"%F%\csc.exe" /nologo /optimize+ /target:winexe /win32manifest:glowup.manifest /codepage:65001 /nowarn:1701,1702,0618 "/out:..\app\GlowUp.exe" "/lib:%F%\WPF" ^
 /r:PresentationCore.dll /r:PresentationFramework.dll /r:WindowsBase.dll /r:System.Xaml.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Data.dll /r:System.Management.dll /r:System.Core.dll /r:Microsoft.CSharp.dll /r:System.Web.Extensions.dll /r:System.Security.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:Accessibility.dll ^
 "/r:%S%" "/r:%F%\System.Runtime.InteropServices.WindowsRuntime.dll" "/r:%F%\System.Runtime.WindowsRuntime.dll" "/r:%W%.Media.winmd" "/r:%W%.Devices.winmd" "/r:%W%.System.winmd" "/r:%W%.Foundation.winmd" "/r:%W%.Storage.winmd" "/r:%W%.Data.winmd" "/r:%W%.ApplicationModel.winmd" "/r:%W%.UI.winmd" "/r:%W%.Networking.winmd" /resource:iphone.html,iphone.html /resource:images\ecouteurs-embouts.png,ecouteurs-embouts.png /resource:images\ecouteurs-sans.png,ecouteurs-sans.png /resource:images\casque-noir.png,casque-noir.png /resource:images\casque-blanc.png,casque-blanc.png *.cs
if errorlevel 1 exit /b 1
echo GlowUp.exe : OK
