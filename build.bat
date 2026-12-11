@echo off
echo Compiling GamingNetTools.exe...
"C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /target:winexe /win32icon:"%~dp0app.ico" /out:"%~dp0GamingNetTools.exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.ServiceProcess.dll "%~dp0Program.cs"
if %errorlevel% equ 0 (
    echo Build succeeded: GamingNetTools.exe
) else (
    echo Build failed!
)
pause
