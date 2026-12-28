@echo off
setlocal
pushd "%~dp0"
call Erstellen.cmd
if errorlevel 1 exit /b 1
"%~dp0Ressourcen.exe" Lichtspielhaus.scr
if errorlevel 1 exit /b 1
set "net=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%net%\csc.exe" set "net=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319"
"%net%\csc.exe" /nologo /codepage:65001 /optimize+ /platform:anycpu /target:winexe /out:Lichtspielhaus-Setup.exe /resource:Lichtspielhaus.scr.gz,Lichtspielhaus.scr.gz /r:"%net%\WPF\PresentationFramework.dll" /r:"%net%\WPF\PresentationCore.dll" /r:"%net%\WPF\WindowsBase.dll" /r:System.Xaml.dll Einrichten.cs
set "rc=%errorlevel%"
popd
exit /b %rc%
