@echo off
setlocal
pushd "%~dp0"
set "net=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%net%\csc.exe" set "net=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319"
if not exist bin mkdir bin
set refs=/nologo /codepage:65001 /optimize+ /r:"%net%\WPF\PresentationFramework.dll" /r:"%net%\WPF\PresentationCore.dll" /r:"%net%\WPF\WindowsBase.dll" /r:System.Xaml.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xml.dll /r:System.Core.dll
set files=Einrichten.cs Projekt.cs Foto.cs Buehne.cs Wiedergabe.cs Editor.cs Direkt.cs Werkzeuge.cs ..\src\Analog094.cs
"%net%\csc.exe" %refs% /out:bin\Symbol.exe Symbol.cs
if errorlevel 1 goto fehler
".\bin\Symbol.exe"
if errorlevel 1 goto fehler
set ui=/win32icon:bin\Lichtspielhaus.ico /resource:Fenster.xaml,Fenster.xaml
"%net%\csc.exe" %refs% %ui% /target:winexe /out:bin\Lichtspielhaus-Abstrakt.exe %files%
if errorlevel 1 goto fehler
copy /y "bin\Lichtspielhaus-Abstrakt.exe" "bin\Lichtspielhaus-Abstrakt.scr" >nul
if errorlevel 1 goto fehler
if /I "%~1"=="test" goto tests
"%net%\csc.exe" %refs% /win32icon:bin\Lichtspielhaus.ico /define:SETUP /resource:bin\Lichtspielhaus-Abstrakt.scr,Bildschirmschoner /target:winexe /out:bin\Lichtspielhaus-Abstrakt-Setup.exe Einrichten.cs
if errorlevel 1 goto fehler
goto ok
:tests
"%net%\csc.exe" %refs% %ui% /out:bin\Test.exe /main:Lichtspielhaus.Test %files% Test.cs
if errorlevel 1 goto fehler
:ok
popd
exit /b 0
:fehler
popd
exit /b 1
