using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Lichtspielhaus {
 internal partial class Einstellungen {
    // Abfragen sind nebenwirkungsfrei. Erst der ausdrücklich gewählte Button darf
    // die Voraussetzung ändern. Danach kann noch eine zweite Voraussetzung fehlen.
    sealed class Sperre091 {
        internal readonly string Grund,Aktion;
        internal readonly Action Ausfuehren;
        internal Sperre091(string grund,string aktion=null,Action ausfuehren=null){
            Grund=grund;Aktion=aktion;Ausfuehren=ausfuehren;
        }
    }

    internal string Sperrgrund091(string name,int seite,out string aktion,out Action ausfuehren){
        var s=Abhaengigkeit091(name,seite);
        aktion=s==null?null:s.Aktion;
        ausfuehren=null;
        if(s!=null&&s.Ausfuehren!=null)ausfuehren=delegate{
            // Bei einem inzwischen geänderten Profil keine veraltete Aktion ausführen.
            var neu=Abhaengigkeit091(name,seite);
            if(neu!=null&&neu.Aktion==s.Aktion&&neu.Ausfuehren!=null)neu.Ausfuehren();
        };
        return s==null?null:s.Grund;
    }

    // Die vorhandenen Click-Handler synchronisieren Auswahl, Regie, Profil und Vorschau.
    void Schalten091(string name,bool wert){
        var feld=F<CheckBox>(name);
        if(feld.IsChecked==wert||!feld.IsEnabled)return;
        feld.IsChecked=wert;
        feld.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
    }
    void Druecken091(string name){
        var feld=F<Button>(name);
        if(feld.IsEnabled)feld.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
    void Filmmodus091(bool aktiv){
        kino09.Aktiv=aktiv;
        FilmZeigen09(kino09);
        FilmAenderung09();
    }
    Sperre091 Bildfolge091(string grund,string aktion,int modus){
        bool film=kino09.Aktiv&&modus!=5;
        if(film)grund+=" Der Wechsel schaltet Cinematic Memories aus. Deine Filmwerte bleiben erhalten.";
        return new Sperre091(grund,aktion,delegate{
            if(film)Filmmodus091(false);
            Combo("Modus").SelectedIndex=modus;
        });
    }
    internal static bool BrauchtKino091(int seite){
        return seite>=5&&seite<=7||seite>=9&&seite<=12||seite==16||seite==17;
    }
    Sperre091 SeitenSperre091(int seite){
        if((seite==3||seite==4)&&!ProModus)
            return Bildfolge091("Layouts und getrennte Zeitfenster gibt es in den Bildfolgen „Living Collage Pro“ und „Cinematic Pro“.",
                "Living Collage Pro aktivieren",4);
        if(BrauchtKino091(seite)&&!Kino){
            string titel=AutomationProperties.GetName(F<RadioButton>("Tab"+seite));
            return Bildfolge091("Für „"+titel+"“ brauchst du die Bildfolge „Cinematic Pro“. Du findest sie unter „Darstellung“.",
                "Cinematic Pro aktivieren",5);
        }
        return null;
    }

    Sperre091 Abhaengigkeit091(string name,int seite){
        if(String.IsNullOrEmpty(name)||name=="AktivierePro"||name=="KinoAn")return null;
        if(name=="Standard"){
            if(F<Button>(name).IsEnabled)return null;
            return SeitenSperre091(Reiter)??new Sperre091("Dieser Bereich hat keine gemeinsamen Standardwerte. Öffne den Bereich, dessen Werte du zurücksetzen möchtest.");
        }
        // Die Navigation blendet Expertentreffer beim Sprung selbst ein.
        var seitenSperre=SeitenSperre091(seite);
        if(seitenSperre!=null)return seitenSperre;
        if(seite==15&&name!="Tab15"){
            bool film=name.StartsWith("Kino:",StringComparison.Ordinal)||name=="ZuKino09";
            if(film&&!kino09.Aktiv)
                return new Sperre091("Die sechs Szenenanteile gehören zu Cinematic Memories. Beim Einschalten wechselt die Bildfolge zu „Cinematic Pro“.",
                    "Cinematic Memories aktivieren",()=>Filmmodus091(true));
            if(!film&&kino09.Aktiv)
                return new Sperre091("Cinematic Memories verwendet Szenenanteile. Schalte es aus, um die vier Abschnitte von Cinematic Gallery zu bearbeiten. Die Anteile bleiben gespeichert.",
                    "Cinematic Memories ausschalten",()=>Filmmodus091(false));
        }
        switch(name){
            case "Minimum":case "Maximum":case "Abstand":
                if(Nr("Modus")==1)
                    return Bildfolge091("Bei „Nur Einzelbilder“ gibt es keine Kacheln. Deren Anzahl und Abstand kannst du in einer Bildfolge mit Collagen festlegen.",
                        "Einzelbilder und Collagen wählen",0);
                break;
            case "Sekunden":
                if(ProModus)
                    return Bildfolge091("Die Pro-Bildfolgen haben getrennte Zeitfenster unter „Ablauf“. Für ein einziges Intervall kannst du zu „Living Collage“ wechseln.",
                        "Living Collage aktivieren",3);
                break;
            case "Wechsel":
                if(Nr("Modus")>=3)
                    return Bildfolge091("Bewegte Collagen steuern den Wechsel selbst. Diese Übergangsliste gibt es bei Einzelbildern und klassischen Collagen.",
                        "Einzelbilder und Collagen wählen",0);
                break;
            case "Vollbilder":case "Grenzen":
                if(Nr("Modus")<3)
                    return Bildfolge091("Bewegliche Trennlinien und das Herauslösen einzelner Fotos benötigen eine bewegte Collage.",
                        "Living Collage aktivieren",3);
                break;
            case "ZuZeiten":
                if(!ProModus)return SeitenSperre091(4);
                break;
            case "ZuEffekten":
                if(!Kino)return SeitenSperre091(6);
                break;
            case "Zoom":case "Schwenk":
                if(Nr("Tempo")==0)
                    return new Sperre091("Die Bewegungsstärke steht auf „Aus“. Wähle unter „Bewegung“ eine Stärke, um Zoom und Schwenk einzustellen.",
                        "Bewegungsstärke auf „Normal“ setzen",()=>Combo("Tempo").SelectedIndex=2);
                break;
            case "AlleLayouts":case "Leeren":
                if(Fest)
                    return new Sperre091("Bei „Fest“ läuft genau ein Layout. Für eine Mehrfachauswahl brauchst du ein wechselndes Auswahlverfahren.",
                        "„Intelligent“ wählen",()=>Combo("Wahl").SelectedIndex=1);
                break;
            case "Sperre":
                if(Nr("Wahl")>1)
                    return new Sperre091("Die Wiederholungssperre greift bei „Zufällig“ und „Intelligent“, wenn mindestens zwei Layouts markiert sind.",
                        "„Intelligent“ wählen",()=>Combo("Wahl").SelectedIndex=1);
                if(!F<CheckBox>(name).IsEnabled)
                    return new Sperre091("Wähle mindestens zwei Layouts aus, damit nach jedem Wechsel eine andere Anordnung verfügbar ist.",
                        "Alle Layouts auswählen",()=>Druecken091("AlleLayouts"));
                break;
            case "Formzeit":
                if(!Haken("Fliessend"))
                    return new Sperre091("Das Layout wechselt sofort. Für eine einstellbare Dauer aktiviere unter „Layouts“ die fließenden Übergänge.",
                        "Fließende Übergänge aktivieren",()=>Schalten091("Fliessend",true));
                break;
            case "Effekt":
                if(Nr("Modus")!=4)
                    return Bildfolge091("Diese Auswahl für das Entfalten gehört zu „Living Collage Pro“. In „Cinematic Pro“ findest du die einzelnen Effekte unter „Übergänge“.",
                        "Living Collage Pro aktivieren",4);
                goto case "VollVon";
            case "VollVon":case "VollBis":case "HaltVon":case "HaltBis":case "FormVon":case "FormBis":
                if(Kino&&Nr("Wand")>0)
                    return new Sperre091("Die Fotowand folgt dem Galeriezyklus oder deiner Regie. Getrennte Zeitfenster für Layouts und Vollbilder gibt es mit „Klassische Collage“.",
                        "Klassische Collage wählen",()=>Combo("Wand").SelectedIndex=0);
                if(name!="FormVon"&&name!="FormBis"&&!Haken("Vollbilder"))
                    return new Sperre091("Unter „Darstellung“ ist das Herauslösen einzelner Fotos ausgeschaltet. Erst mit Vollbildern gelten diese Werte.",
                        "Vollbilder aktivieren",()=>Schalten091("Vollbilder",true));
                break;
            case "Gleiten094":case "Sekundenzeiger094":case "Uhrdatum094":case "Durchmesser094":
                if(texte.Uhrdesign==0)
                    return new Sperre091("Diese Einstellung gehört zu den Analoguhren. Wähle unter „Uhrdesign“ eine der drei Uhren.",
                        "Élégance einblenden",()=>Uhrwahl094(1));
                if(name=="Gleiten094"&&!texte.Sekundenzeiger)
                    return new Sperre091("Der Sekundenzeiger ist ausgeblendet.","Sekundenzeiger einblenden",()=>Schalten091("Sekundenzeiger094",true));
                break;
            case "Familie":case "Schnitt":case "Grad":case "Tinte":case "TinteWahl":case "Schild":
            case "Schrift0":case "Schrift1":case "Schrift2":
                if(teil==0&&texte.Uhrdesign>0)
                    return new Sperre091("Die Analoguhr hat ein festes Zifferblatt. Die Schrift kannst du für Datum, Digitaluhr und die Textfelder anpassen.",
                        "Datum auswählen",()=>F<RadioButton>("Teil1").IsChecked=true);
                break;
            case "Position":case "Waagrecht":case "Senkrecht":case "Mitte":
                if(teil==1&&texte.Analog)
                    return new Sperre091("Das Datum bewegt sich gemeinsam mit der Uhr.","Uhr auswählen",()=>F<RadioButton>("Teil0").IsChecked=true);
                break;
            case "EigenerText":
                if(teil<2)
                    return new Sperre091("Uhr und Datum werden automatisch erzeugt. Wähle eine der drei Textebenen, um selbst zu schreiben.",
                        "Text 1 auswählen",()=>F<RadioButton>("Teil2").IsChecked=true);
                break;
            case "Format":
                if(teil==0&&texte.Uhrdesign>0)
                    return new Sperre091("Zeitformate gehören zur Digitaluhr.","Digitaluhr einblenden",()=>Uhrwahl094(0));
                if(teil>=2)
                    return new Sperre091("Das Format bestimmt, wie die Uhrzeit oder das Datum erscheint. Gerade ist eine Textebene ausgewählt.",
                        "Uhr auswählen",()=>F<RadioButton>("Teil0").IsChecked=true);
                break;
            case "Route":case "Zyklus":
                if(Nr("Wand")==0)
                    return new Sperre091("Die klassische Collage hat keine Kameraroute und keinen Galeriezyklus. Beides gibt es mit „Infinity Photo Wall“ und „Cinematic Gallery“.",
                        "Infinity Photo Wall wählen",()=>Combo("Wand").SelectedIndex=1);
                if(name=="Zyklus"&&Nr("Wand")==2&&dreh.Aktiv)
                    return new Sperre091("Deine eigene Regie legt die Dauer jedes Abschnitts fest. Für eine gemeinsame Zyklusdauer kannst du sie ausschalten. Die Einzelzeiten bleiben erhalten.",
                        "Eigene Regie ausschalten",()=>Schalten091("RegieAktiv",false));
                break;
            case "Rund":
                if(Nr("Rahmen")!=3)
                    return new Sperre091("Den Eckradius kannst du am Rahmen „Abgerundet“ einstellen.",
                        "Abgerundeten Rahmen wählen",()=>Combo("Rahmen").SelectedIndex=3);
                break;
            case "Grundton":case "GrundWahl":
                if(!Eing("Grundton").IsEnabled)
                    return new Sperre091("Eine Grundfarbe verwenden die Hintergründe „Eigene Farbe“, „Animierter Farbverlauf“ und „Lichtschein“.",
                        "„Eigene Farbe“ wählen",()=>Combo("Grund").SelectedIndex=2);
                break;
            case "Eigenstil":case "QuelleMonitor":
                if(schirme.Art!=4)
                    return new Sperre091("Eigene Fotoordner und Profile je Bildschirm brauchen den Monitormodus „Individuell“.",
                        "„Individuell“ wählen",()=>Combo("Monitorart").SelectedIndex=4);
                break;
            case "Getrennt":
                if(schirme.Art==1||schirme.Art==2)
                    return new Sperre091("Bei „Synchron“ und „Panorama“ teilen sich die Bildschirme eine Wiedergabe. Getrennte Fotowahlen sind im Modus „Unabhängig“ möglich.",
                        "„Unabhängig“ wählen",()=>Combo("Monitorart").SelectedIndex=0);
                break;
            case "SchirmText":case "SchirmZeile1":case "SchirmZeile2":case "SchirmX":case "SchirmY":
                if(Haken("SchirmLeer"))
                    return new Sperre091("Für diesen Bildschirm ist „Alles ausblenden“ aktiviert. Das schaltet auch die eigene Beschriftung aus.",
                        "„Alles ausblenden“ ausschalten",()=>Schalten091("SchirmLeer",false));
                if(name!="SchirmText"&&!Haken("SchirmText"))
                    return new Sperre091("Für eigene Zeilen und Positionen aktiviere die eigene Beschriftung des gewählten Bildschirms.",
                        "Eigene Beschriftung aktivieren",()=>Schalten091("SchirmText",true));
                break;
            case "Zeit0":case "Zeit1":case "Zeit2":case "Zeit3":
                int i=name[4]-'0';
                if(!Haken("Ein"+i)){
                    string abschnitt=Drehbuch.Teile[dreh.Reihe[i]];
                    return new Sperre091("Der Abschnitt „"+abschnitt+"“ ist abgewählt. Beim Einschalten wird die eigene Regie in Cinematic Gallery aktiv.",
                        "„"+abschnitt+"“ aktivieren",()=>Schalten091("Ein"+i,true));
                }
                break;
            case "Rauf0":return new Sperre091("Dieser Abschnitt steht bereits ganz oben. Du kannst ihn nach unten verschieben.");
            case "Runter3":return new Sperre091("Dieser Abschnitt steht bereits ganz unten. Du kannst ihn nach oben verschieben.");
            case "Zip094":
                if(eigene.Count==0)return new Sperre091("Lege zuerst ein eigenes Profil an oder importiere eines.");
                break;
            case "Laden":case "Ersetzen":case "Loeschen":case "EigeneKarte":case "Umbenennen094":case "Einzel094":
                if(Liste.SelectedIndex<0)
                    return new Sperre091(Liste.Items.Count==0?"Lege unter „Profile“ ein eigenes Profil an oder importiere eines.":"Markiere zuerst einen Eintrag in der Liste deiner eigenen Profile.");
                break;
            case "Gewicht":
                if(!Combo(name).IsEnabled)
                    return new Sperre091(ordner.Items.Count==0?"Füge unter „Fotoordner“ einen Pfad hinzu, um dessen Anteil einzustellen.":"Wähle unter „Sammlung“ zuerst einen Fotoordner.");
                break;
            case "Speichern":case "Testen":case "Durchsuchen":case "Hinzufuegen":case "Entfernen":case "Aendern":
                if(prueft)return new Sperre091("Der Ordnerpfad wird gerade geprüft. Warte auf das Ergebnis oder brich die Eingabe mit Esc ab.");
                if(name=="Hinzufuegen"&&String.IsNullOrWhiteSpace(Eingabe.Text))
                    return new Sperre091("Gib zuerst den Pfad zum Fotoordner ein oder wähle ihn über „Durchsuchen“ aus.");
                if((name=="Entfernen"||name=="Aendern")&&ordner.SelectedIndex<0)
                    return new Sperre091(ordner.Items.Count==0?"Die Ordnerliste ist leer. Füge zuerst einen Fotoordner hinzu.":"Markiere zuerst den gewünschten Eintrag in der Ordnerliste.");
                break;
            case "ZurueckSchritt":case "Wieder":
                if(!F<Button>(name).IsEnabled)
                    return new Sperre091(name=="Wieder"?"Es gibt keinen rückgängig gemachten Schritt, den du wiederholen kannst.":"Es gibt noch keine Änderung, die du rückgängig machen kannst.");
                break;
            case "Weiter":
                if(F<Button>(name).IsEnabled)break;
                if(PlanLeer)return new Sperre091("Für die nächste Szene fehlt ein Layout. Wähle unter „Layouts“ mindestens eine Anordnung.",
                    "Alle Layouts auswählen",()=>Druecken091("AlleLayouts"));
                if(KinoLeer){
                    bool kamera=Maske(kam)==0;
                    return new Sperre091(kamera?"Wähle unter „Kamera“ mindestens eine Kamerafahrt.":"Wähle unter „Übergänge“ mindestens einen Effekt.",
                        kamera?"Slow Zoom aktivieren":"Soft Expand aktivieren",()=>Schalten091(kamera?"Fahrt0":"Effekt0",true));
                }
                return new Sperre091("Die Vorschau übernimmt gerade deine Änderungen. Danach kannst du weiterschalten.");
            case "Uebernehmen07":
                if(!F<Button>(name).IsEnabled){
                    var stand=F<TextBlock>("Messwert07").Text;
                    if(stand.StartsWith("Messung läuft",StringComparison.Ordinal)||stand.StartsWith("Vorschau wird gemessen",StringComparison.Ordinal))
                        return new Sperre091("Der Leistungstest läuft. Warte bis zum Ende der Messung.");
                    return new Sperre091("Eine Empfehlung gibt es nach einem erfolgreichen Leistungstest. Beim Start wird die Bildrate auf „Automatisch“ gestellt.",
                        "Leistungstest starten (10 s)",()=>Druecken091("Messen07"));
                }
                break;
            case "Kino:Vorschau-Benchmark":case "Kino:Vollbild-Benchmark":
                if(benchmark09!=null&&benchmark09.IsEnabled)return new Sperre091("Eine Messung läuft bereits. Warte, bis der Benchmark abgeschlossen ist.");
                break;
        }
        return null;
    }
 }
}
