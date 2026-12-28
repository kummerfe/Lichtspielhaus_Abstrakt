# Lichtspielhaus abstrakt 0.1.3 – Take Three

Mit Lichtspielhaus abstrakt gestaltest du aus deinen Fotos einen Bildschirmschoner für Windows 11. Die [Anleitung](Abstrakt/Liesmich.txt) erklärt die Vorschau, die Bedienung und die Sicherung deiner Galerie.

## Wechsel von 0.1.2

„Take Three“ erscheint im Editor, im Setup und in den Windows-Dateieigenschaften. Die Galerie und die eigenen Profile bleiben am selben Speicherort. Beim Speichern erhält das Projekt die Versionsnummer `0.1.3`. Die vorherige Fassung liegt in `Projekt.xml.bak`. Auch die portable EXE verwendet das vorhandene Projekt.

## Unter Windows 11 bauen

Die Ordner `Abstrakt` und `src` müssen nebeneinander liegen. Führe im Hauptverzeichnis in PowerShell folgenden Befehl aus.

```powershell
.\Abstrakt\Erstellen.cmd
```

Das Skript verwendet .NET Framework, WPF und Windows-Metadaten. In `Abstrakt\bin` entstehen die portable EXE, der Bildschirmschoner als SCR und das Setup. Zum Ausprobieren genügt `Lichtspielhaus-Abstrakt.exe`.

## Tests

```powershell
Set-Location .\Abstrakt
.\Erstellen.cmd test
.\bin\Test.exe
.\bin\Lichtspielhaus-Abstrakt-Setup.exe /test
```

Die WPF-Tests erzeugen Bilder und Projekte unter `bin`. Der Setup-Test prüft die eingebettete SCR in einem temporären Ordner. Mit `.\bin\Test.exe "Fotoordner" lang` läuft die vollständige Generalprobe mit mindestens zehn lesbaren Fotos. `.\bin\Test.exe --bestand` liest die vorhandene Galerie und die lokalen Profile zur Prüfung.

## Quellcode

- `Abstrakt/Edition.cs` enthält Versionsnummer und Namen für Editor und Setup.
- `src/` enthält den gemeinsamen Code aus Lichtspielhaus 0.9.4 – A New Team. Dessen Oberfläche und Projekte sind eigenständig. Nur der Build von abstrakt setzt `ABSTRAKT` für zusätzliche XML-Einstellungen im gemeinsamen Profiltyp.
- Persönliche Fotos, Testausgaben und Binärdateien bleiben lokal.
