using System;
using System.Collections.Generic;
using System.Windows.Controls;

namespace Lichtspielhaus {
 internal partial class Einstellungen {
    // Manche Begriffe kommen in mehreren Listen vor und steuern dort verschiedene Funktionen.
    static Dictionary<string,string> Beschreiben091(string[] werte,params string[] texte){
        var d=new Dictionary<string,string>(StringComparer.Ordinal);
        for(int i=0;i<Math.Min(werte.Length,texte.Length);i++)d[werte[i]]=texte[i];
        return d;
    }

    static readonly Dictionary<string,Dictionary<string,string>> wahltexte091=new Dictionary<string,Dictionary<string,string>>{
        {"Uhrdesign094",Beschreiben091(Uhrmodelle094,
            "Zeit als Text mit frei wählbarem Format, Schrift und Farbe.",
            "Goldene Zeiger und feine Markierungen auf einem Zifferblatt in Anthrazit.",
            "Zwölf weiße Striche und schlanke Zeiger lassen das Foto durchscheinen. Auf hellem Grund hilft der Schatten.",
            "Europäische Bahnhofsuhr mit schwarzen Markierungen, mattweißem Zifferblatt und rotem Sekundenzeiger.")},
        {"Gleiten094",Beschreiben091(new[]{"Gleitend","Tickend"},
            "Der Sekundenzeiger bewegt sich kontinuierlich.","Der Sekundenzeiger rückt einmal pro Sekunde weiter.")},
        {"Modus",Beschreiben091(new[]{"Einzelbilder und Collagen im Wechsel","Nur Einzelbilder","Nur Collagen","Living Collage","Living Collage Pro","Cinematic Pro"},
            "Einzelne Motive wechseln sich mit Gruppen von Fotos ab.",
            "Zeigt immer ein Foto auf der gesamten Fläche. Die Collagenregler pausieren.",
            "Zeigt mehrere Bilder nebeneinander und passt die Aufteilung an die Fotos an.",
            "Einzelne Fotos wechseln innerhalb der Collage, während die Trennlinien wandern.",
            "Du bestimmst Layouts und getrennte Zeitfenster für Fotos, Anordnungen und Vollbilder.",
            "Ergänzt die Pro-Layouts um Kamerafahrten, Motivschutz, Fotowand und erweiterte Bildauswahl.")},
        {"Tempo",Beschreiben091(new[]{"Aus","Dezent","Normal","Lebhaft"},
            "Schaltet Zoom und Schwenk aus. Die Trennlinien einer Collage können sich weiterhin bewegen.",
            "Kleine Bewegungen halten den Blick bei der Bildkomposition.",
            "Verwendet die übliche Bewegungsstärke. Den Zoom und den Schwenk kannst du getrennt abstimmen.",
            "Vergrößert den Bewegungsumfang von Zoom und Schwenk. Am Bildrand kann mehr vom Motiv verschwinden.")},
        {"Wechsel",Beschreiben091(new[]{"Automatisch","Überblenden","Kachel für Kachel","Foto entfalten"},
            "Passt den Übergang an die Bildfolge an. Bei bewegten Einzelbildern und Collagen kann sich ein Foto entfalten.",
            "Das nächste Bild wird langsam über dem bisherigen sichtbar.",
            "Die Fotos der nächsten Collage erscheinen zeitlich versetzt.",
            "Ein Foto wächst aus der Collage ins Vollbild und kehrt zurück. Wähle dafür die abwechselnde Bildfolge.")},
        {"Einpassen",Beschreiben091(new[]{"Fläche ausfüllen und Ränder beschneiden","Ganzes Foto mit schwarzen Rändern"},
            "Das Foto füllt die Kachel proportional aus. Überstehende Bildränder entfallen.",
            "Behält den gesamten Bildausschnitt bei. Je nach Seitenverhältnis bleiben freie Randflächen.")},
        {"Wahl",Beschreiben091(new[]{"Zufällig","Intelligent","Nacheinander","Fest"},
            "Lost die nächste Anordnung aus den markierten Layouts aus.",
            "Vergleicht die Seitenverhältnisse und bevorzugt Anordnungen, die wenig vom Foto abschneiden.",
            "Spielt die markierten Layouts zeilenweise von links nach rechts ab und beginnt dann von vorn.",
            "Behält das ausgewählte Layout bei. Ein Klick auf eine andere Karte wechselt die feste Anordnung.")},
        {"Effekt",Beschreiben091(new[]{"Soft Expand","Push & Flow","Beide im Wechsel"},
            "Das ausgewählte Foto wächst über die benachbarten Kacheln ins Vollbild.",
            "Nachbarbilder weichen zur Seite, während das ausgewählte Foto größer wird.",
            "Wechselt bei jedem Entfalten zwischen Überdecken und Wegschieben der Nachbarbilder.")},
        {"Uebernahme",Beschreiben091(new[]{"Möglichst alle austauschen","Ein Foto behalten","Wie in Version 1.5"},
            "Bevorzugt beim Layoutwechsel neue Motive. Bei kleinen Sammlungen können einzelne Fotos bleiben.",
            "Ein möglichst frisches Motiv bildet die Verbindung zur nächsten Collage.",
            "Nimmt möglichst viele Bilder mit. Nur zusätzliche Kacheln bekommen neue Fotos.")},
        {"Wand",Beschreiben091(new[]{"Klassische Collage","Infinity Photo Wall","Cinematic Gallery"},
            "Zeitfenster unter „Ablauf“ bestimmen, wann Fotos, Layouts und Vollbilder wechseln.",
            "Eine Fahrt über viele Fotos verbindet die Bildgruppen. Wähle Route und Zyklusdauer auf dieser Seite.",
            "Verbindet Collagen, Fotowände, Vollbilder und Parallaxe. Unter „Regie“ kannst du die Abschnitte einzeln planen.")},
        {"Route",Beschreiben091(Galerie.Routen,
            "Wechselt zwischen fünf Kamerarouten und vermeidet zweimal hintereinander dieselbe Route.",
            "Führt seitlich über die Fotowand. Die Richtung kann bei jeder Fahrt wechseln.",
            "Die Kamera folgt der Fotowand nach oben oder unten.",
            "Kombiniert eine seitliche Bewegung mit einem Höhenwechsel.",
            "Die Kamera beschreibt eine geschwungene Bahn mit wechselnder Höhe und seitlichen Bögen.",
            "Zeigt eine größere Übersicht der Wand zwischen zwei besonders nahen Ansichten.",
            "Die Richtung der Fahrt geht von einer seitlichen Bewegung in eine vertikale über.")},
        {"Rahmen",Beschreiben091(Galerie.Rahmenarten,
            "Verzichtet auf einen gemalten Rahmen. Der Bildabstand bestimmt die Lücke zwischen den Fotos.",
            "Ein heller Rand hebt das Foto von dunklen Hintergründen ab.",
            "Ein schwarzer Rand trennt das Motiv von einem hellen Hintergrund.",
            "Rundet die Bildecken ab. Mit „Eckradius“ bestimmst du die Rundung.",
            "Ein Schatten lässt das Foto vor dem Hintergrund schweben.",
            "Ein breiter, gebrochen weißer Rand gibt dem Motiv mehr Raum.",
            "Ein heller Rahmen mit breiterem unteren Rand erinnert an Sofortbilder.",
            "Vergrößert und neigt die Fotos leicht, sodass sich ihre Ränder überlagern können.")},
        {"Grund",Beschreiben091(Galerie.Gruende,
            "Eine gleichmäßig schwarze Fläche füllt die Zwischenräume.",
            "Eine gleichmäßig weiße Fläche füllt die Zwischenräume.",
            "Nutzt die eingestellte Grundfarbe für die gesamte Fläche hinter den Bildern.",
            "Mischt einen Hintergrundton aus den Farben der gezeigten Fotos.",
            "Ein vergrößertes, weichgezeichnetes Foto füllt den Hintergrund.",
            "Ein bewegter Verlauf verbindet die Bildfarben und die Grundfarbe mit dunklen Tönen.",
            "Ein weicher Lichtschein geht von der mittleren Bildfarbe in die Grundfarbe über.")},
        {"Palette",Beschreiben091(Galerie.Farben,
            "Die Farbe spielt bei der Auswahl der nächsten Fotos keine Rolle.",
            "Bevorzugt Fotos mit ähnlichen Farbtönen wie die benachbarten Bilder.",
            "Bevorzugt Fotos, deren Farben sich deutlich von den Nachbarbildern unterscheiden.",
            "Gibt Fotos mit mehr Rot als Blau den Vorzug.",
            "Gibt Fotos mit mehr Blau als Rot den Vorzug.",
            "Bevorzugt Motive mit wenig Farbunterschieden. Die Originalfarben bleiben erhalten.",
            "Verschiebt die bevorzugte Farbe nach und nach, während neue Fotos erscheinen.",
            "Bevorzugt tagsüber hellere, abends wärmere und nachts dunklere Bilder.")},
        {"Monitorart",Beschreiben091(Schirmplan.Arten,
            "Jeder Bildschirm spielt eine eigene Bildfolge mit denselben Grundeinstellungen.",
            "Spiegelt die laufende Präsentation auf die anderen Bildschirme. Beschriftungen können abweichen.",
            "Alle Bildschirme bilden eine zusammenhängende Fläche, die auch über die Bildschirmränder hinweg reicht.",
            "Der Hauptbildschirm zeigt Einzelbilder, auf den Nebenbildschirmen laufen Collagen.",
            "Du kannst jedem Bildschirm einen eigenen Fotoordner und ein eigenes Profil zuweisen.",
            "Die Fotowand wandert über die gemeinsame Fläche mehrerer Bildschirme hinweg.",
            "Ein Foto vom Nebenbildschirm entfaltet sich auf dem Hauptbildschirm.")},
        {"Schnitt",Beschreiben091(new[]{"Normal","Fein","Halbfett","Fett","Kursiv"},
            "Verwendet die normale Strichstärke der ausgewählten Schrift.",
            "Dünnere Striche wirken zurückhaltend. Prüfe den Kontrast vor hellen Fotos.",
            "Hebt den Text mit etwas kräftigeren Strichen hervor.",
            "Kräftige Striche erleichtern das Lesen aus größerer Entfernung.",
            "Neigt die Buchstaben. Der genaue Schnitt hängt von der Schriftfamilie ab.")},
        {"Position",Beschreiben091(new[]{"Frei positioniert","Oben links","Oben Mitte","Oben rechts","Mitte links","Zentriert","Mitte rechts","Unten links","Unten Mitte","Unten rechts"},
            "Ziehe den Text in der Vorschau an die gewünschte Stelle oder bewege die beiden Positionsregler.",
            "Setzt die Ebene oben links in den sicheren Bildbereich. Beide Regler stehen auf 0 %.",
            "Zentriert die Ebene am oberen Rand. Horizontal 50 %, vertikal 0 %.",
            "Platziert die Ebene oben rechts. Horizontal 100 %, vertikal 0 %.",
            "Platziert die Ebene auf halber Höhe links. Horizontal 0 %, vertikal 50 %.",
            "Stellt beide Positionsregler auf 50 % und setzt die Ebene in die Bildmitte.",
            "Platziert die Ebene auf halber Höhe rechts. Horizontal 100 %, vertikal 50 %.",
            "Platziert die Ebene unten links. Horizontal 0 %, vertikal 100 %.",
            "Zentriert die Ebene am unteren Rand. Horizontal 50 %, vertikal 100 %.",
            "Platziert die Ebene unten rechts im sicheren Bildbereich. Beide Regler stehen auf 100 %.")},
        {"TypAnimation",Beschreiben091(SchriftEbene.Animationen,
            "Zeigt die gewählte Ebene ohne Textanimation.",
            "Blendet den Text langsam ein und vor dem nächsten Durchlauf wieder aus.",
            "Die Buchstaben erscheinen nacheinander mit etwa neun Zeichen pro Sekunde.",
            "Der Text gleitet von rechts an seinen Platz und wird dabei sichtbar.",
            "Ein Schreibcursor begleitet den Text mit etwa 15 Zeichen pro Sekunde.",
            "Ein schmaler Lichtstreifen läuft über die Buchstaben.",
            "Die weichen Konturen am Anfang werden allmählich klarer.",
            "Der Text steigt leicht von unten auf und blendet dabei ein.",
            "Der Abstand zwischen den Buchstaben nimmt über mehrere Sekunden zu.")},
        {"TypToken",Beschreiben091(SchriftEbene.Variablen,
            "Fügt die aktuelle Uhrzeit mit Stunden und Minuten ein.",
            "Zeigt das heutige Datum mit Tag, Monat und Jahr.",
            "Schreibt den heutigen Wochentag aus.",
            "Zeigt das Aufnahmedatum aus dem aktuellen Foto, sofern vorhanden.",
            "Zeigt das in der Bilddatei angegebene Kameramodell.",
            "Zeigt die Objektivangabe aus den Fotodaten.",
            "Übernimmt den im Bild hinterlegten Ortsnamen, sofern vorhanden.",
            "Zeigt den Namen des Ordners, der das aktuelle Foto enthält.",
            "Zeigt die Position des Fotos zusammen mit der Gesamtanzahl.",
            "Fügt das aktuelle Kalenderjahr ein.",
            "Zeigt die laufende Kalenderwoche mit Montag als Wochenbeginn.",
            "Zeigt die aktuelle Jahreszeit. Der Frühling beginnt im März.",
            "Liest die Brennweite aus den Aufnahmedaten.",
            "Zeigt die bei der Aufnahme verwendete Blende.",
            "Zeigt die Lichtempfindlichkeit der Kamera bei der Aufnahme.",
            "Fügt die Belichtungszeit aus den Aufnahmedaten ein.",
            "Zeigt Breite und Höhe des Originalbilds in Pixeln.",
            "Berechnet seit der Aufnahme vergangene volle Jahre oder im ersten Jahr die Anzahl der Tage.",
            "Zeigt die Gesamtanzahl der erfassten Fotos.")},
        {"Kino:Mosaikform",Beschreiben091(Kinoprogramm.Formen,
            "Ordnet die Miniaturen in einem rechteckigen Raster an.",
            "Platziert runde Miniaturen auf Ringen um die Mitte.",
            "Ordnet runde Miniaturen in einer Spirale von innen nach außen an.",
            "Verteilt die Bilder in versetzten Reihen aus Sechsecken.",
            "Teilt die Fläche in unterschiedlich große Rechtecke auf.",
            "Wechselt im Lauf der Präsentation zwischen den fünf Mosaikformen.")},
        {"Kino:Layout-Animation",Beschreiben091(Kinoprogramm.Layouts,
            "Die Kacheln ändern Breite und Höhe gegenläufig, sodass das Raster fließt.",
            "Die Fotos werden im Wechsel etwas größer und kleiner.",
            "Zusätzliche Kacheln öffnen sich mit einer kurzen Verzögerung.",
            "Die Fotos bewegen sich zur Bildmitte hin und wieder von ihr weg.",
            "Die Flächen entfalten sich nacheinander wie eine fallende Reihe Dominosteine.",
            "Neue Fotos wachsen aus einer schmalen waagerechten Linie.",
            "Die Kacheln bewegen sich auf kleinen Kreisbahnen und ändern dabei ihre Größe.",
            "Die Bilder schweben mit kleinen seitlichen und vertikalen Bewegungen über dem Hintergrund.",
            "Wählt für jede dynamische Collage eine der acht Animationen aus.")},
        {"Kino:Tiefenfahrt",Beschreiben091(new[]{"Horizontal","Vertikal","Annäherung","Perspektive"},
            "Vordergrund und Hintergrund bewegen sich seitlich gegeneinander.",
            "Die Tiefenebenen verschieben sich gegeneinander nach oben und unten.",
            "Die Ebenen ändern leicht ihre Größe und wandern seitlich und in der Höhe.",
            "Kombiniert Versatz und Größenänderung der Tiefenebenen. Aktuell entspricht die Bewegung der Annäherung.")},
        {"Kino:Übergang",Beschreiben091(Kinoprogramm.Uebergaenge,
            "Rückt ähnliche Bildschwerpunkte oder erkannte Gesichter beim Wechsel näher zusammen.",
            "Blendet die hellen Bereiche des neuen Motivs zuerst ein, wenn eine Helligkeitsmaske vorliegt.",
            "Ein warmer Lichtschein zieht über den Szenenwechsel.",
            "Das neue Bild wird kurz weichgezeichnet und gewinnt dann an Schärfe.",
            "Ein kräftiger orangefarbener Lichtblitz erinnert an überbelichteten Film.",
            "Eine schmale glänzende Kante schiebt sich mit dem neuen Bild über die Szene.",
            "Die neue Szene beginnt vergrößert und gleitet in ihren normalen Ausschnitt.",
            "Eine weiche, schräge Wischkante gibt das neue Bild frei.",
            "Mit Inhaltsautomatik bestimmen etwa Gesichter, Helligkeit und Horizont den Wechsel. Sonst wechseln die Effekte der Reihe nach.",
            "Lässt das neue Motiv gleichmäßig über dem bisherigen erscheinen.")},
        {"Kino:Wiederholung begrenzen",Beschreiben091(new[]{"Aus","30 Minuten ohne dasselbe Foto","24 Stunden ohne dasselbe Foto","7 Tage ohne dasselbe Vollbild"},
            "Es gibt keine zeitliche Sperre. Weitere Regeln zur Fotoauswahl bleiben wirksam.",
            "Stellt Fotos aus der letzten halben Stunde zurück, solange genügend andere Motive verfügbar sind.",
            "Bevorzugt Fotos, die in den vergangenen 24 Stunden noch nicht zu sehen waren.",
            "Vermeidet möglichst eine Woche lang dasselbe Vollbild. In einer Collage kann das Foto früher wieder auftauchen.")},
        {"Kino:Thema",Beschreiben091(Kinoprogramm.Geschichten,
            "Wählt nach den vorhandenen Daten eine Ortsgeschichte, einen Jahresrückblick oder Landschaftsmotive.",
            "Gruppiert Fotos nach gespeichertem Ortsnamen. Mit dem Ortsfeld kannst du die Auswahl eingrenzen.",
            "Sucht Fotos aus der Zeit vor fünf Jahren, bis zu sieben Tage vor oder nach dem heutigen Kalendertag.",
            "Zeigt Bilder aus dem gewählten Aufnahmejahr. Ohne Vorgabe gewinnt das Jahr mit den meisten Treffern.",
            "Sucht nach passenden Ordnernamen oder breiten Bildern mit erkanntem Horizont.",
            "Nutzt vorhandene Ortsangaben oder Ordnernamen mit „Stadt“ oder „Architektur“.",
            "Bevorzugt Fotos mit ausgeprägten Rottönen oder dem Ordnernamen „Sonnenuntergang“.",
            "Verwendet Aufnahmen von Dezember bis Februar oder Bilder aus Winter- und Schneeordnern.",
            "Sortiert die Fotos mit Aufnahmedatum vom ältesten zum neuesten Bild.")}
    };

    internal static string Wahltext091(Ziel091 z,string w){
        if(String.IsNullOrEmpty(w))return z.Kurz;
        Dictionary<string,string> liste;
        string text;
        if(wahltexte091.TryGetValue(z.Id,out liste)&&liste.TryGetValue(z.Id=="TypToken"?w.Trim('{','}'):w,out text))return text;
        switch(z.Id){
            case "Profil":return w=="Individuell"?"Kennzeichnet deine aktuelle, frei zusammengestellte Auswahl.":"Öffne die Profilkarte, um „"+w+"“ vor dem Übernehmen anzusehen.";
            case "Eigenstil":return w=="Wie im Hauptfenster"?"Übernimmt die aktuelle Gestaltung des Hauptfensters für diesen Bildschirm.":"Verwendet das Profil „"+w+"“ für den gewählten Bildschirm.";
            case "Bildschirm":return w.Contains("offline")?"Du kannst diesen Bildschirm schon einrichten. Er ist derzeit nicht verbunden.":w.Contains("Hauptbildschirm")?"Bearbeitet den Hauptbildschirm. Nur dort erscheinen Uhrzeit und Datum.":"Bearbeitet den gewählten Nebenbildschirm und zeigt seine Vorschau.";
            case "Bildrate":return w=="Automatisch"?"Verzichtet auf eine feste Obergrenze. Adaptive Bildrate und Energiesparmodus können weiterhin begrenzen.":"Begrenzt die Wiedergabe auf höchstens "+w.Replace("Bis ","")+". Monitor und Auslastung bestimmen die erreichbare Bildrate.";
            case "Abstand":return w=="Ohne"?"Die Kacheln liegen direkt aneinander.":"Lässt zwischen den Fotos einen Abstand von "+w+" bei der Referenzgröße. Er skaliert mit der Bildfläche.";
            case "Sekunden":return "Plant etwa "+w+" bis zum nächsten Wechsel ein. Lange Übergänge können den Abstand verlängern.";
            case "Minimum":return "Die Collage soll mindestens "+w+" Fotos zeigen, soweit genügend Bilder verfügbar sind.";
            case "Maximum":return "Begrenzt die Collage auf "+w+" Fotos. Mit demselben Mindestwert bleibt die Anzahl fest.";
            case "FotoVon":return "Vor einem einzelnen Fotoaustausch vergehen mindestens "+w+" Sekunden.";
            case "FotoBis":return "Für den nächsten einzelnen Fotoaustausch sind bis zu "+w+" Sekunden vorgesehen.";
            case "FormVon":return "Plant mindestens "+w+" Sekunden bis zum nächsten Layoutwechsel ein.";
            case "FormBis":return "Setzt das obere Ende der Wartezeit bis zum nächsten Layoutwechsel auf "+w+" Sekunden.";
            case "VollVon":return "Plant mindestens "+w+" Sekunden bis zum nächsten Entfalten ein.";
            case "VollBis":return "Für die Wartezeit bis zum nächsten Entfalten sind bis zu "+w+" Sekunden vorgesehen.";
            case "HaltVon":return "Das entfaltete Foto bleibt mindestens "+w+" Sekunden im Vollbild.";
            case "HaltBis":return "Das entfaltete Foto bleibt bis zu "+w+" Sekunden im Vollbild.";
            case "GewichtOrdner":return "Wähle diesen Fotoordner, um seinen Anteil an der zufälligen Bildauswahl einzustellen.";
            case "Gewicht":return "Gibt dem Ordner "+w+(w=="1"?" Gewichtspunkt.":" Gewichtspunkte.")+" Sein Anteil hängt von den Gewichten der anderen Ordner ab.";
            case "Grenze":return "Setzt das Speicherziel für lokale Zwischendateien auf "+w+". Bei Bedarf werden ältere Cachedateien entfernt.";
            case "Verlauf":return w.StartsWith("Gesamte",StringComparison.Ordinal)?"Bevorzugt bisher ungenutzte Bilder, bis die Sammlung einmal durchlaufen ist.":"Stellt die letzten "+w+" bei der Auswahl zurück. Bei kleinen Sammlungen kann sich die Sperre verkürzen.";
            case "TypTeil":return w=="Uhrzeit"||w=="Datum"?"Bearbeitet die Gestaltung der Ebene „"+w+"“. Das Format wählst du unter „Uhr & Text“.":"Bearbeitet die Gestaltung von „"+w+"“. Den Inhalt legst du unter „Uhr & Text“ fest.";
            case "TypToken":return "Wähle einen Platzhalter, um den passenden Wert an die aktuelle Textebene anzuhängen.";
            case "Familie":return "Setzt die Schrift der gewählten Ebene auf „"+w+"“. Die übrigen Ebenen behalten ihre Schrift.";
            case "Format":{
                var box=z.Feld as ComboBox;
                // Nach 10 Uhr sehen die Beispiele für HH und H gleich aus.
                // Der Datenkontext des Listeneintrags bewahrt das ursprüngliche Objekt.
                int i=-1;
                if(box!=null){
                    for(int n=0;n<box.Items.Count;n++)if(Object.ReferenceEquals(box.Items[n],w)){i=n;break;}
                    if(i<0)i=box.Items.IndexOf(w);
                }
                if(i<0||i>4)return "Zeigt die Uhrzeit oder das Datum im gewählten Beispielformat.";
                return w.Contains(":")?new[]{"24-Stunden-Uhr mit zweistelliger Stunde und Minuten.","24-Stunden-Uhr mit Stunden, Minuten und Sekunden.","24-Stunden-Uhr ohne führende Null bei einstelligen Stunden.","12-Stunden-Uhr mit Minuten und AM oder PM.","12-Stunden-Uhr mit Sekunden und AM oder PM."}[i]:
                    new[]{"Ausgeschriebener Wochentag, Tag und Monatsname.","Langes Datum mit Wochentag, Monatsname und Jahr.","Tag, Monat und Jahr als Zahlen.","Tag, ausgeschriebener Monat und Jahr.","Kurzer Wochentag mit Tag und Monat in Ziffern."}[i];
            }
        }
        return z.Kurz;
    }
 }
}
