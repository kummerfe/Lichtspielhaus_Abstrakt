using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lichtspielhaus {
 internal static partial class Test {
    static async Task SzenenTests(string[] fotos){
        var projekt=new Projekt{Mischen=false,Quellen=fotos.Take(5).ToList()};
        foreach(var f in projekt.Quellen){
            var sz=new Szene{Name="Szene "+(projekt.Szenen.Count+1),UhrX=.17,UhrY=.91};
            sz.Bilder[0].Pfad=f;
            projekt.Szenen.Add(sz);
        }
        e=new Editor(projekt,Path.Combine(ziel,"Szenenwahl.xml"));
        e.W.WindowStartupLocation=WindowStartupLocation.Manual;e.W.Left=e.W.Top=-24000;
        e.W.ShowActivated=false;e.W.ShowInTaskbar=false;e.W.Show();
        Func<bool> bereit=()=>e.aktuell!=null&&e.aktuell.S==e.P.Szene&&((Grid)e.W.FindName("Editor")).IsVisible;
        await Warte(bereit,24000);Klick("Szenen");
        var panel=(StackPanel)e.W.FindName("Werkzeuge");
        Func<string,TextBox> feld=name=>Kinder<TextBox>(panel).Single(x=>AutomationProperties.GetName(x)==name);
        Action<string,bool> schalter=(name,wert)=>{
            var c=Kinder<CheckBox>(panel).Single(x=>(string)x.Content==name);
            c.IsChecked=wert;c.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));e.W.UpdateLayout();
        };
        Func<string> reihe=()=>string.Join("",e.P.Szenen.Select(s=>s.Name.Last()));
        e.SzeneWaehlen(2,ModifierKeys.Control);await Warte(bereit);e.W.UpdateLayout();
        Klick("Uhren zentrieren (2)");
        Check(e.P.Szenen[0].UhrX==.5&&e.P.Szenen[2].UhrY==.5&&e.P.Szenen[1].UhrY==.91,"Strg-Auswahl und gemeinsame Uhrposition");
        Klick("Rückgängig (Strg+Z)");await Warte(bereit);e.W.UpdateLayout();
        Check(e.P.Szenen.All(s=>s.UhrX==.17&&s.UhrY==.91),"Sammelaktion rückgängig");
        Klick("Später");Check(reihe()=="21435","Nicht benachbarte Szenen später");
        Klick("Früher");Check(reihe()=="12345","Nicht benachbarte Szenen früher");
        e.SzenenZiehen(0,3);await Warte(bereit);e.W.UpdateLayout();
        Check(reihe()=="24135"&&e.P.Szene.Name=="Szene 3","Gemeinsam ziehen");
        Klick("Rückgängig (Strg+Z)");await Warte(bereit);e.W.UpdateLayout();
        Check(reihe()=="12345","Ziehen rückgängig");
        e.SzeneWaehlen(1,ModifierKeys.None);e.SzeneWaehlen(3,ModifierKeys.Shift);
        await Warte(bereit);e.W.UpdateLayout();
        feld("Szenendauer Stunden").Text="2";feld("Szenendauer Minuten").Text="03";feld("Szenendauer Sekunden").Text="04";
        Check(e.P.Szenen.Select(s=>s.Dauer).SequenceEqual(new[]{12,7384,7384,7384,12}),"Dauer im Bereich");
        feld("Szenendauer Sekunden").Text="65";
        Check(e.P.Szene.Dauer==7384,"Ungültige Sekunden ignorieren");
        feld("Szenendauer Sekunden").Text="04";
        schalter("Alle Fotos wechseln",true);
        feld("Fotoabstand Sekunden").Text="17";
        Klick("Fotoübergang Dauer anpassen");
        Check(e.P.Szenen.Skip(1).Take(3).All(s=>s.Fotozeit==17&&s.Effektzeit==15)&&e.P.Szenen[4].Fotozeit==0,"Fototakt und Übergang in Auswahl");
        schalter("Unbegrenzt",true);
        Check(e.P.Szenen.Count(s=>s.Unbegrenzt)==3&&e.P.Szene.Fotozeit==17,"Unbegrenzt mit eigenem Fototakt");
        schalter("Unbegrenzt",false);schalter("Szenen wiederholen",false);
        Check(!e.P.Wiederholen&&e.P.Szene.Dauer==7384,"Dauer erhalten und Wiederholung ausschalten");
        await Task.Delay(150);Ausblenden();FotoAusgabe("Szenenwahl");
        Klick("Duplizieren");await Warte(bereit);e.W.UpdateLayout();
        Check(e.P.Szenen.Count==8&&e.P.Szenen.Select(s=>s.Name).Distinct().Count()==8,"Eindeutige Namen der Duplikate");
        Check(e.P.Szenen[4].Dauer==7384&&!Object.ReferenceEquals(e.P.Szenen[1].Bilder[0],e.P.Szenen[4].Bilder[0]),"Unabhängige Szenenkopien");
        Check(e.SzenenTaste(Key.Delete,ModifierKeys.None,false),"Entf");await Warte(bereit);e.W.UpdateLayout();
        Check(reihe()=="12345","Nur Duplikate gelöscht");
        Klick("Rückgängig (Strg+Z)");await Warte(bereit);e.W.UpdateLayout();
        Check(e.P.Szenen.Count==8,"Duplikate zusammen wiederhergestellt");
        Klick("Wiederholen (Strg+Y)");await Warte(bereit);e.W.UpdateLayout();
        Check(reihe()=="12345","Sammellöschung wiederholt");
        Check(e.SzenenTaste(Key.A,ModifierKeys.Control,false),"Strg+A");
        e.W.UpdateLayout();Klick("Uhren zentrieren (5)");
        Check(e.P.Szenen.All(s=>s.UhrX==.5&&s.UhrY==.5),"Alle Seiten markiert");
        e.SzenenTaste(Key.Delete,ModifierKeys.None,false);await Warte(bereit);e.W.UpdateLayout();
        Check(e.P.Szenen.Count==1&&e.P.Szene.Name=="Meine Galerie"&&e.P.Quellen.Count==5,"Neue Startszene, Quellen behalten");
        Klick("Rückgängig (Strg+Z)");await Warte(bereit);
        Check(reihe()=="12345"&&e.Speichere(),"Alle Szenen wiederhergestellt");
        e.W.Close();
        Console.WriteLine("OK  Strg und Umschalt, Mehrfachauswahl über Seiten, Zeiten, Uhr, Ziehen, Kopien und Sammel-Undo");
    }
 }
}
