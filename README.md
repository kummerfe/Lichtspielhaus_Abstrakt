# Lichtspielhaus abstrakt 0.1.4 – Curtain Up

Mit Lichtspielhaus abstrakt gestaltest du aus deinen Fotos einen Bildschirmschoner für Windows 11. Die [Anleitung](Abstrakt/Liesmich.txt) erklärt die Vorschau, die Bedienung und die Sicherung deiner Galerie.

## Neu in Curtain Up

- Ein leeres Projekt begrüßt dich mit einem von drei Designs und einem von zehn Slogans. Du kannst alle Szenen löschen und mit Strg+Z wiederherstellen. Deine Fotos und gespeicherten Profile bleiben erhalten.
- Füge einzelne Fotos oder ganze Ordner hinzu. Unter „Vorlagen“ siehst du die mitgelieferten und übernommenen Designs mit deinen Fotos in der großen Vorschau. „Eigene“ zeigt deine gespeicherten Profile.
- „Überrasche mich“ wählt eine passende Vorlage. „Noch einmal“ zeigt einen weiteren Entwurf. Mit „Als Szene übernehmen“ fügst du eine Szene zum Zeitstrahl hinzu.
- In den Zufallseinstellungen kannst du einzelne Bereiche sperren, Varianten würfeln und Favoriten speichern. „Immer wieder anders“ wechselt die Gestaltung während der Wiedergabe.
- Unter „Uhr & Text“ kannst du die Position der digitalen oder analogen Uhr alle 60 Sekunden automatisch wechseln lassen. Das Datum zieht mit.
- Bei Nachklang schaltet „Variante wechselt bei Fotowechsel“ zum nächsten der sechs Motive. Die Farbwelt folgt deiner gewählten Palette. Ältere Projekte und Profile lassen sich weiterhin öffnen.

## Wechsel von 0.1.3

Die Galerie und die eigenen Profile bleiben am selben Speicherort. Auch die portable EXE verwendet das vorhandene Projekt. Beim ersten Speichern eines 0.1.3-Projekts bleibt die ursprüngliche Fassung als `Projekt.xml.0.1.3.bak` erhalten. Eine vorhandene Versionskopie wird beibehalten. Die laufende Sicherung `Projekt.xml.bak` enthält den vorigen Stand.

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
.\bin\Test.exe --lang
Start-Process .\bin\Lichtspielhaus-Abstrakt-Setup.exe -ArgumentList /test -Wait -PassThru -WindowStyle Hidden
```

Die WPF-Tests erzeugen Bilder und Projekte unter `bin`. Ohne Argumente läuft der kurze Test. `--lang` führt zusätzlich die vollständige Generalprobe und einen Belastungstest mit simulierter Laufzeit aus. Der Pixelvergleich rendert je zwei Zeitpunkte mit der Originalvorlage und der eingebundenen Animation. Die Monitortests verwenden simulierte Bildschirmflächen. Der Setup-Test prüft die eingebettete SCR in einem temporären Ordner. Alle Prüfungen melden bei Erfolg den Exitcode 0.

Mit `.\bin\Test.exe "Fotoordner" lang` lassen sich mindestens zehn eigene lesbare Fotos einsetzen. `.\bin\Test.exe --bestand` liest die vorhandene Galerie und die lokalen Profile zur Prüfung.

## Quellcode

- `Abstrakt/Edition.cs` enthält Versionsnummer und Namen für Editor und Setup.
- `src/` enthält den gemeinsamen Code aus Lichtspielhaus 0.9.4 – A New Team. Dessen Oberfläche und Projekte sind eigenständig. Nur der Build von abstrakt setzt `ABSTRAKT` für zusätzliche XML-Einstellungen im gemeinsamen Profiltyp.
- Persönliche Fotos, Testausgaben und Binärdateien bleiben lokal.
