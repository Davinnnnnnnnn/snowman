@echo off
rem Builds DesktopSnowman.exe with the C# compiler that ships with Windows. Nothing to install.
cd /d "%~dp0"
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /optimize+ /target:winexe /platform:anycpu /win32manifest:src\app.manifest /win32icon:src\snowman.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:DesktopSnowman.exe src\World.cs src\Painter.cs src\Demo.cs src\App.cs
