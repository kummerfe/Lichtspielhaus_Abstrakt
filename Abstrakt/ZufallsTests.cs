using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Lichtspielhaus {
 internal static partial class Test {
    static void AutomatikTests(){
        var rng=new Random(13);
        var p=new Projekt();p.Szenen.Add(new Szene());p.Normal();var s=p.Szene;
        s.ImmerAnders=true;s.Dauer=4;s.Zufallszeit=9;s.Fotozeit=2;
        s.Sperren=Lotterie.Alle^1;s.Animation=3;s.Uhr=4;s.Anzahl=5;
        var z=new Zeitplan(p,false);
        z.Eintritt(0);z.Eintritt(4);z.Eintritt(8);
        Check(z.LosFaellig&&z.Lostermin==9&&z.Fototermin==10,"Zufallszeit aus mehreren Runden");
        z.Los(9);Check(z.FotoFaellig&&z.Termin==10&&z.Ende==12,"Unabhängige Zeitgeber");
        var neu=Lotterie.Los(s,10,rng);
        Check(neu.Stil!=s.Stil&&neu.Uhr==4&&neu.Anzahl==5&&neu.Animation==3&&neu.Fotozeit==2,"Nur Stimmung entsperrt");
        var stil=Profilbruecke.Erstellen(p,"Überraschung");
        var xml=Path.Combine(ziel,"Zufallsprofil.xml");
        Profilablage094.Export(xml,stil);
        var q=new Projekt();q.Szenen.Add(new Szene());q.Normal();Profilbruecke.Anwenden(q,Profilablage094.Import(xml).Single());
        Check(q.Szene.Sperren==s.Sperren&&q.Szene.ImmerAnders&&q.Szene.Zufallszeit==9,"Sperren und Takt im XML-Profil");
        s.Sperren=0;
        s.Farbwelt.Fixiert=s.Farbwelt.Eigene;
        for(int i=1;i<=200;i++){
            int n=1+i%10;
            var los=Lotterie.Los(s,n,rng);
            Check(los.Anzahl>=1&&los.Anzahl<=n&&los.Minimum<=los.Anzahl&&los.Farbwelt.Fixiert==s.Farbwelt.Fixiert&&
                los.Dauer==s.Dauer&&los.Fotozeit==s.Fotozeit&&los.Zufallszeit==s.Zufallszeit&&los.Farbwelt!=s.Farbwelt,
                "Verfügbare Bilder, eingefrorene Palette und Takt");
        }
    }
    static async Task ZufallsTests(string[] fotos){
        AutomatikTests();
        var datei=Path.Combine(ziel,"Zufall.xml");
        var projekt=new Projekt{Mischen=false,Quellen=fotos.Take(5).ToList()};
        projekt.Szenen.Add(new Szene());projekt.Normal();
        projekt.Szene.Stil=1;projekt.Szene.Anzahl=2;projekt.Szene.Uhr=3;
        projekt.Szene.Unbegrenzt=true;
        e=new Editor(projekt,datei);
        e.W.WindowStartupLocation=WindowStartupLocation.Manual;e.W.Left=e.W.Top=-24000;
        e.W.ShowActivated=false;e.W.ShowInTaskbar=false;e.W.Show();
        Func<bool> bereit=()=>e.aktuell!=null&&e.aktuell.S==e.P.Szene&&((Grid)e.W.FindName("Editor")).IsVisible;
        await Warte(bereit,24000);e.W.UpdateLayout();Klick("Vorlagen");Klick("Zufallseinstellungen");
        var panel=(StackPanel)e.W.FindName("Werkzeuge");
        Func<string,Button> knopf=name=>Kinder<Button>(panel).Single(b=>AutomationProperties.GetName(b)==name);
        Klick("Alles sperren");
        Check(e.P.Szene.Sperren==Lotterie.Alle&&!knopf("Neu würfeln").IsEnabled,"Vollständige Sperre");
        Klick("Alles entsperren");
        Check(e.P.Szene.Sperren==0&&knopf("Neu würfeln").IsEnabled,"Alle freigeben");
        Klick("Rückgängig (Strg+Z)");await Warte(bereit);e.W.UpdateLayout();
        Check(e.P.Szene.Sperren==Lotterie.Alle,"Sperrengruppe rückgängig");
        Klick("Alles entsperren");Klick("Sperre "+Lotterie.Namen[0]);
        Check(e.P.Szene.Sperren==1,"Einzelsperre");
        var a=Kinder<CheckBox>(panel).Single(x=>(string)x.Content=="Immer wieder anders");
        a.IsChecked=true;a.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));e.W.UpdateLayout();
        var feld=Kinder<TextBox>(panel).Single(f=>AutomationProperties.GetName(f)=="Zufallsintervall Sekunden");
        feld.Text="17";
        Check(e.P.Szene.ImmerAnders&&e.P.Szene.Zufallszeit%60==17,"Zeitintervall der Automatik");
        var vorher=e.P.Szene;
        Klick("Neu würfeln");await Warte(()=>bereit()&&e.P.Szene!=vorher,24000);e.W.UpdateLayout();
        Check(e.P.Szene.Sperren==1&&e.P.Szene.ImmerAnders&&e.P.Szene.Zufallszeit==vorher.Zufallszeit,"Würfeln bewahrt Steuerung");
        Check(e.stage.Bild==e.aktuell&&e.aktuell.Originale.Select(f=>f.Name).SequenceEqual(e.P.Szene.Bilder.Take(e.aktuell.Fotos.Length).Select(b=>b.Pfad)),"Vorschau synchron");
        Klick("Zurück zu Vorlagen");Klick("Zufallseinstellungen");
        await Task.Delay(150);Ausblenden();FotoAusgabe("Zufallswahl");
        var gewuerfelt=e.P.Szene;
        Klick("Vorherige Variante");await Warte(()=>bereit()&&e.P.Szene!=gewuerfelt,24000);e.W.UpdateLayout();
        Check(e.P.Szene.Uhr==3&&e.P.Szene.Stil==1&&e.P.Szene.Anzahl==2&&e.P.Szene.Bilder[0].Pfad==vorher.Bilder[0].Pfad,"Vorherige Variante nach Seitenwechsel");
        NameTest("Als Szene speichern","Liebling_01","Meine Kombination");
        await Warte(()=>bereit()&&e.P.Szenen.Count==2,24000);e.W.UpdateLayout();
        Check(e.P.Szene.Name=="Meine Kombination"&&!e.P.Szene.ImmerAnders&&e.P.Szenen[0].ImmerAnders&&e.P.Szene.Sperren==1,"Favorit ohne automatische Änderungen");
        string warn;
        var gespeichert=Projekt.Lesen(datei,out warn);
        Check(warn==""&&gespeichert.Szenen.Count==2&&gespeichert.Szene.Sperren==1&&gespeichert.Szenen[0].ImmerAnders,"Favorit und Sperren in XML");
        Klick("Rückgängig (Strg+Z)");await Warte(()=>bereit()&&e.P.Szenen.Count==1);e.W.UpdateLayout();
        Check(e.P.Szene.ImmerAnders&&e.P.Szene.Sperren==1,"Favorit rückgängig");
        e.P.Szene.Sperren=Lotterie.Alle^(1<<3);
        e.P.Szene.Zufallszeit=1;
        var original=e.P.Szene;var pfad=original.Bilder[0].Pfad;
        Klick("Abspielen");var laufend=e.stage.Jetzt;await Warte(()=>e.stage.Bild.S.Uhr!=original.Uhr,8000);
        Check(e.stage.Jetzt==laufend,"Neue Uhr ohne Neustart der Animation");
        int uhr=e.stage.Bild.S.Uhr;
        Check(e.stage.Bild.S.Bilder[0].Pfad==pfad&&e.stage.Bild.S.Stil==original.Stil,"Nur Uhr automatisch wechseln");
        Klick("Pausieren");
        Check(e.letzteAutomatik!=null&&e.letzteAutomatik.Uhr==uhr&&e.P.Szene==original&&original.Uhr==3,"Wiedergabe ändert die Quellszene nicht");
        Klick("Zurück zur Gestaltung");Klick("Vorlagen");Klick("Zufallseinstellungen");
        NameTest("Letzte Automatik sichern","Liebling_01","Letzte Variante");
        await Warte(()=>bereit()&&e.P.Szenen.Count==2,24000);
        Check(e.P.Szene.Uhr==uhr&&e.P.Szenen[0].Uhr==3&&!e.P.Szene.ImmerAnders,"Letzte Wiedergabe als neue Szene");
        Klick("Rückgängig (Strg+Z)");await Warte(()=>bereit()&&e.P.Szenen.Count==1);
        Klick("Abspielen");await Warte(()=>e.stage.Bild.S.Uhr!=e.P.Szene.Uhr);
        int direkt=e.stage.Bild.S.Uhr;
        NameTest("Genau so!","Liebling_01","Live-Favorit");
        await Warte(()=>bereit()&&e.P.Szenen.Count==2);
        Check(e.P.Szene.Uhr==direkt&&!e.P.Szene.ImmerAnders&&e.P.Szenen[0].Uhr==3,"Genau so behält die Automatikvariante");
        // Von der festen Kopie zur Automatik wechseln. Die aktive Editor-Szene
        // und die gerade sichtbare Szene sind dann zwei verschiedene Objekte.
        e.P.Szene.Unbegrenzt=false;e.P.Szene.Dauer=1;e.P.Wiederholen=true;
        e.P.Szenen[0].Text="Zweite Szene";
        Klick("Zurück zur Gestaltung");Klick("Vorlagen");Klick("Zufallseinstellungen");Klick("Abspielen");
        await Warte(()=>e.stage.Bild.S.Text=="Zweite Szene"&&e.stage.Bild.S.Uhr!=3);
        int sichtbar=e.stage.Bild.S.Uhr;
        NameTest("Als Szene speichern","Liebling_01","Nach Szenenwechsel");
        await Warte(()=>bereit()&&e.P.Szenen.Count==3);
        Check(e.P.Szene.Uhr==sichtbar&&e.P.Szene.Text=="Zweite Szene"&&!e.P.Szene.ImmerAnders&&
            e.P.Szenen[0].Uhr==3&&e.P.Szenen[1].Uhr==direkt,"Favorit aus der sichtbaren Folgeszene");
        e.W.Close();
        Console.WriteLine("OK  Überraschung, Sperren, Intervall, Wiederherstellen, Favoriten und Undo");
    }
 }
}
