# Lichtspielhaus abstrakt 0.1.3 – Take Three

Mit Lichtspielhaus abstrakt gestaltest du aus deinen Fotos einen Bildschirmschoner für Windows 11. Die [Anleitung](Abstrakt/Liesmich.txt) erklärt die Vorschau, die Bedienung und die Sicherung deiner Galerie.

## Neu in Take Three

- Szenen, Fotos, Muster und Zufallsvarianten haben eigene Zeitintervalle. Die Live-Anzeige unter der Vorschau zeigt die nächsten Wechsel.
- Mehrere Szenen lassen sich gemeinsam verschieben, duplizieren, zentrieren und zeitlich abstimmen. Strg+Z setzt die gesamte Aktion zurück.
- Zehn Animationen aus 0.9.4 lassen sich mit bis zu zehn Fotos, allen vier Stimmungen und den Uhren kombinieren. Die Vorschau zeigt sechs Karten direkt und vier weitere unter „Alle anzeigen“.
- „Nachklang lebt“ animiert sechs Motive. Sieben Farbquellen, Farbharmonien und die lokale Tageszeit gestalten die Musterfläche.
- „Überrasche mich“ würfelt die Gestaltung einmal, „Immer wieder anders“ in einem eigenen Takt. Schlösser schützen gewählte Einstellungen. Favoriten werden als neue Szenen gespeichert.

## Wechsel von 0.1.2

Die Galerie und die eigenen Profile bleiben am selben Speicherort. Auch die portable EXE verwendet das vorhandene Projekt. Beim ersten Speichern eines 0.1.2-Projekts bleibt die ursprüngliche Fassung als `Projekt.xml.0.1.2.bak` erhalten. Eine vorhandene Versionskopie wird beibehalten. Die laufende Sicherung `Projekt.xml.bak` enthält den vorigen Stand.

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
