@echo off
setlocal
pushd "%~dp0"
set "net=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%net%\csc.exe" set "net=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319"
if not exist bin mkdir bin
set refs=/nologo /codepage:65001 /optimize+ /r:"%net%\WPF\PresentationFramework.dll" /r:"%net%\WPF\PresentationCore.dll" /r:"%net%\WPF\WindowsBase.dll" /r:System.Xaml.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xml.dll /r:System.Core.dll
set refs=%refs% /define:ABSTRAKT /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:"%net%\System.Runtime.dll" /r:"%net%\System.Runtime.InteropServices.WindowsRuntime.dll"
set meta=%SystemRoot%\System32\WinMetadata
set refs=%refs% /r:"%meta%\Windows.Foundation.winmd" /r:"%meta%\Windows.Graphics.winmd" /r:"%meta%\Windows.Storage.winmd" /r:"%meta%\Windows.Media.winmd" /r:"%meta%\Windows.AI.winmd"
set kern=..\src\Profilkarten091.cs ..\src\Analog094.cs ..\src\Profile.cs ..\src\Profilablage094.cs ..\src\Schrift.cs ..\src\Typografie.cs ..\src\Galerie.cs ..\src\Monitore.cs
set kern=%kern% ..\src\Fotos.cs ..\src\Archiv.cs ..\src\Motive.cs ..\src\Speicher.cs ..\src\Fotoauswahl09.cs ..\src\Collage.cs ..\src\Layouts.cs ..\src\Regie.cs ..\src\Kino.cs ..\src\Effekte.cs ..\src\Studio.cs ..\src\Direktion.cs ..\src\Raum.cs ..\src\Ausstellung.cs ..\src\Programm09.cs ..\src\Filmregie09.cs ..\src\Filmoptik09.cs ..\src\Tiefe09.cs
set files=Begruessung.cs Vorlagen.cs Edition.cs Einrichten.cs Projekt.cs Bilder.cs Buehne.cs Wiedergabe.cs Zeitplan.cs LiveStatus.cs Szenenwahl.cs Editor.cs Direkt.cs Werkzeuge.cs Kontext.cs Nachklang.cs Profilbruecke.cs Collagen.cs Animationswahl.cs Farbwelt.cs Farbwerkzeug.cs Musterlauf.cs Zufallswahl.cs Lotterie.cs %kern%
"%net%\csc.exe" %refs% /out:bin\Symbol.exe Symbol.cs
if errorlevel 1 goto fehler
".\bin\Symbol.exe"
if errorlevel 1 goto fehler
set ui=/win32icon:bin\Lichtspielhaus.ico /resource:Fenster.xaml,Fenster.xaml
"%net%\csc.exe" %refs% %ui% /target:winexe /out:bin\Lichtspielhaus-Abstrakt.exe %files%
if errorlevel 1 goto fehler
copy /y "bin\Lichtspielhaus-Abstrakt.exe" "bin\Lichtspielhaus-Abstrakt.scr" >nul
if errorlevel 1 goto fehler
"%net%\csc.exe" %refs% /win32icon:bin\Lichtspielhaus.ico /define:SETUP /resource:bin\Lichtspielhaus-Abstrakt.scr,Bildschirmschoner /target:winexe /out:bin\Lichtspielhaus-Abstrakt-Setup.exe Edition.cs Einrichten.cs
if errorlevel 1 goto fehler
if /I not "%~1"=="test" goto ok
"%net%\csc.exe" %refs% %ui% /out:bin\Test.exe /main:Lichtspielhaus.Test %files% Test.cs Tests012.cs Profiltests.cs SzenenTests.cs ZeitTests.cs TestsCollagen.cs TestsFarbwelt.cs ZufallsTests.cs
if errorlevel 1 goto fehler
:ok
popd
exit /b 0
:fehler
popd
exit /b 1
