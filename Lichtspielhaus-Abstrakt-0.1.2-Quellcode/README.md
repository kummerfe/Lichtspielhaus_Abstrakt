# Lichtspielhaus

Windows-11-Bildschirmschoner.
- [Lichtspielhaus abstrakt 0.1.2](Abstrakt/Liesmich.txt) verbindet die Oberfläche aus 0.1.1 mit Profilen, Bildanalyse, Kamera und Filmübergängen aus 0.9.4. Unter Windows 11 erzeugt `Abstrakt\Erstellen.cmd` Programm, Bildschirmschoner und Setup in `Abstrakt\bin`. Beide Quellordner müssen nebeneinander liegen.
- Für die WPF-Prüfungen zuerst `Abstrakt\Erstellen.cmd test` und dann im Ordner `Abstrakt` die Datei `bin\Test.exe` ausführen. Die Tests erzeugen eigene Bilder und ein temporäres Projekt unter `bin`. Mit `bin\Test.exe "Fotoordner" lang` werden eigene Bilder und die ganze Generalprobe getestet. Dafür mindestens zehn lesbare Fotos verwenden. `bin\Test.exe --bestand` prüft die lokalen Profile und das gespeicherte Projekt im Lesemodus. `bin\Lichtspielhaus-Abstrakt-Setup.exe /test` überprüft das eingebettete Programm in einem temporären Verzeichnis.
- Die Oberfläche und die Projekte bleiben getrennt von 0.9.4. Nur der Build von abstrakt definiert `ABSTRAKT` für die zusätzlichen XML-Einstellungen im gemeinsamen Profiltyp.
- `src/`: stabile Version 0.9.4 – A New Team; Build: `src\Setup-Erstellen.cmd`.
- `Testversion-0.9.5/src/`: Galerie-Test, Quellcode-Snapshot. Private Referenzbilder und generierte Bilddateien sind nicht enthalten; diese Ressourcen sind für den vollständigen Build lokal bereitzustellen.
- `design/`: vorhandene Design-Quelltexte.
Die Builds verwenden Windows .NET Framework / WPF und Windows-Metadaten. Persönliche Testbilder, lokale Ausgaben und Binärdateien gehören nicht in dieses Repository.
