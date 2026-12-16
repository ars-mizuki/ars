@echo off
cd /d "%~dp0"
taskkill /f /im DynamicCyae.exe >nul 2>&1
taskkill /f /im Island.exe >nul 2>&1
taskkill /f /im "ARS Launcher.exe" >nul 2>&1
timeout /t 1 >nul
set F=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319
if not exist "%F%\csc.exe" set F=%WINDIR%\Microsoft.NET\Framework\v4.0.30319
set M=%WINDIR%\System32\WinMetadata
"%F%\csc.exe" /nologo /codepage:65001 /target:winexe /optimize+ /out:DynamicCyae.exe /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:System.Management.dll /r:"%M%\Windows.Graphics.winmd" /r:"%M%\Windows.Globalization.winmd" /r:"%F%\System.Runtime.dll" /r:"%F%\System.Runtime.InteropServices.WindowsRuntime.dll" /r:"%M%\Windows.Foundation.winmd" /r:"%M%\Windows.Media.winmd" /r:"%M%\Windows.Storage.winmd" /r:"%M%\Windows.UI.winmd" /r:"%M%\Windows.ApplicationModel.winmd" DynamicCyae.cs Pages.cs Fx.cs Notif.cs Config.cs Atur.cs Maskot.cs Deco.cs Pesan.cs Hello.cs Notch.cs Style.cs > log.txt 2>&1
if errorlevel 1 (type log.txt & echo. & echo GAGAL. Kirim file log.txt & pause & exit /b 1)
"%F%\csc.exe" /nologo /codepage:65001 /target:winexe /optimize+ /out:"ARS Launcher.exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll ArsLauncher.cs > log.txt 2>&1
if errorlevel 1 (type log.txt & echo. & echo GAGAL. Kirim file log.txt & pause & exit /b 1)
set D=%LOCALAPPDATA%\DynamicCyae
if not exist "%D%" mkdir "%D%"
copy /y DynamicCyae.exe "%D%\" >nul
copy /y "ARS Launcher.exe" "%D%\" >nul
powershell -NoProfile -Command "$w=New-Object -ComObject WScript.Shell; foreach($d in 'Desktop','Programs'){$s=$w.CreateShortcut([Environment]::GetFolderPath($d)+'\DynamicCyae.lnk'); $s.TargetPath=$env:LOCALAPPDATA+'\DynamicCyae\DynamicCyae.exe'; $s.Save(); $a=$w.CreateShortcut([Environment]::GetFolderPath($d)+'\ARS Launcher.lnk'); $a.TargetPath=$env:LOCALAPPDATA+'\DynamicCyae\ARS Launcher.exe'; $a.Save()}"
start "" "%D%\DynamicCyae.exe"
