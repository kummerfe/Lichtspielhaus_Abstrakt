@echo off
setlocal
pushd "%~dp0"
set "net=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
if not exist "%net%\csc.exe" set "net=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319"
"%net%\csc.exe" /nologo /codepage:65001 /optimize+ /out:Ressourcen.exe Ressourcen.cs
if errorlevel 1 exit /b 1
"%~dp0Ressourcen.exe"
if errorlevel 1 exit /b 1
set "ziel=/target:winexe /out:Lichtspielhaus.scr /main:Lichtspielhaus.Programm"
if /I "%~1"=="test" set "ziel=/target:exe /out:Pruefung.exe /main:Lichtspielhaus.Pruefung Pruefung.cs Tests13.cs Tests14.cs Tests15.cs Tests06.cs Tests07.cs Tests08.cs Tests085.cs Tests09.cs Tests091.cs Tests092.cs Tests094.cs TestsAblage094.cs"
if /I "%~1"=="foto" set "ziel=/target:exe /out:Fototest.exe /main:Lichtspielhaus.Fototest Fototest.cs"
"%net%\csc.exe" /nologo /codepage:65001 /optimize+ /platform:anycpu %ziel% /resource:Fenster.xaml.gz,Fenster.xaml.gz /resource:Hilfe.xml.gz,Hilfe.xml.gz /r:"%net%\WPF\PresentationFramework.dll" /r:"%net%\WPF\PresentationCore.dll" /r:"%net%\WPF\WindowsBase.dll" /r:System.Xaml.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Xml.dll /r:System.Core.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll /r:"%net%\System.Runtime.dll" /r:"%net%\System.Runtime.InteropServices.WindowsRuntime.dll" /r:"%SystemRoot%\System32\WinMetadata\Windows.Foundation.winmd" /r:"%SystemRoot%\System32\WinMetadata\Windows.Graphics.winmd" /r:"%SystemRoot%\System32\WinMetadata\Windows.Storage.winmd" /r:"%SystemRoot%\System32\WinMetadata\Windows.Media.winmd" /r:"%SystemRoot%\System32\WinMetadata\Windows.AI.winmd" Lichtspielhaus.cs Ordnerwahl.cs Fotos.cs Buehne.cs Regie.cs Profile.cs Collage.cs Bedienung.cs Studio.cs Layouts.cs LayoutTab.cs Kino.cs Archiv.cs Motive.cs Effekte.cs FilmTab.cs Extras.cs Galerie.cs Schrift.cs Ausstellung.cs Werkstatt.cs Speicher.cs Monitore.cs MonitorNummern.cs Direktion.cs Raum.cs Typografie.cs Pult.cs Programm09.cs Fotoauswahl09.cs Tiefe09.cs Filmregie09.cs Filmoptik09.cs Filmfenster09.cs Profilkarten091.cs Hilfetexte091.cs Abhaengigkeiten091.cs Komfort091.cs Hilfe091.cs Suche091.cs Wahltexte091.cs Kompakt092.cs Analog094.cs Uhren094.cs Profilablage094.cs Profilverwaltung094.cs
set "rc=%errorlevel%"
popd
exit /b %rc%





