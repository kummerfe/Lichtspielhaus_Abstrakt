using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using R=System.Drawing.Rectangle;

namespace Lichtspielhaus {
 internal static partial class Pruefung {
    static void Haus08(string temp){
        string datei=Path.Combine(temp,"Optionen08.xml");
        var o=new Optionen{Uhr=true,Schrift=new Beschriftung{Text="Galerie, {Datum}"}};
        o.Schrift.Uhr.An=o.Schrift.Datum.An=o.Schrift.Titel.An=true;
        o.Schrift.Zweite.An=true;o.Schrift.Zweite.Inhalt="{Wochentag}, {Datum}";
        o.Schrift.Dritte.An=true;o.Schrift.Dritte.Inhalt="{Fotodatum}";
        var w=new Einstellungen(o,datei).fenster;
        w.WindowStartupLocation=WindowStartupLocation.Manual;
        w.Left=w.Top=-19000;w.ShowActivated=false;w.ShowInTaskbar=false;
        w.Show();
        var tab=(RadioButton)w.FindName("Tab14");tab.IsChecked=true;
        var auswahl=(ComboBox)w.FindName("Bildschirm");
        var eigen=(CheckBox)w.FindName("SchirmText");
        var erste=(TextBox)w.FindName("SchirmZeile1");
        var zweite=(TextBox)w.FindName("SchirmZeile2");
        Action<string> klick=n=>((Button)w.FindName(n)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Action<string,string> beschriften=(a,b)=>{
            eigen.IsChecked=true;eigen.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            erste.Text=a;zweite.Text=b;
        };
        beschriften("Wien","Hauptsaal");
        auswahl.SelectedIndex=1;
        Check(!erste.IsEnabled,"Monitor ohne eigene Beschriftung");
        beschriften("Salzburg ({Uhrzeit})","{Wochentag}, {Datum}");
        klick("Speichern");
        Check(w.IsVisible&&tab.IsChecked==true&&auswahl.SelectedIndex==1,"Speichern lässt Fenster und Reiter offen");
        Check(((TextBlock)w.FindName("Fuss")).Text=="Einstellungen gespeichert.","Speicherbestätigung");
        zweite.Text="Foyer · {Fotodatum}";klick("Speichern");
        auswahl.SelectedIndex=0;
        Check(erste.Text=="Wien"&&zweite.Text=="Hauptsaal","Getrennte Texte im Einstellungsfenster");
        erste.Text="Ungespeichert";klick("Abbruch");
        Check(!w.IsVisible,"Abbrechen schließt die Einstellungen");

        var gespeichert=Optionen.Lesen(datei);
        Check(gespeichert.Monitore.Liste.Single(x=>x.Nummer==1).Uhr=="Wien","Erste Beschriftung gespeichert");
        Check(gespeichert.Monitore.Liste.Single(x=>x.Nummer==2).Titel=="Foyer · {Fotodatum}","Zweite Speicherung im selben Fenster");
        Check(Schirmplan.Aufschrift(gespeichert,3,gespeichert).Zweite.Inhalt=="","Datumsplatzhalter auf Nebenmonitor unterdrückt");

        var flaechen=new[]{new R(-13000,-15000,800,1024),new R(-11000,-15000,1280,720),new R(-15000,-15000,1920,1080)};
        for(int art=0;art<Schirmplan.Arten.Length;art++){
            gespeichert.Monitore.Art=art;
            gespeichert.Monitore.Liste.Single(x=>x.Nummer==2).Profil="Windows Classic";
            var vollbild=new Vollbild(gespeichert,delegate{},flaechen);
            try{
                var fenster=Application.Current.Windows.Cast<Window>().ToArray();
                Check(fenster.Length==(art==2||art>=5?1:3),"Vollbildfenster, Modus "+art);
                foreach(var f in fenster)f.UpdateLayout();
                var ebenen=fenster.SelectMany(f=>{
                    var b=f.Content as Buehne;
                    if(b==null)return ((Grid)f.Content).Children.OfType<SchriftEbene>();
                    return fenster.Length==1?b.schriften.AsEnumerable():new[]{b.schrift};
                }).ToList();
                Check(ebenen.Count==3,"Eine Textebene pro Bildschirm, Modus "+art);
                var haupt=ebenen.Single(e=>e.Daten.Text=="Wien");
                var neben=ebenen.Single(e=>e.Daten.Text=="Salzburg");
                var gemeinsam=ebenen.Single(e=>e.Daten.Text=="Galerie");
                Check(haupt.Daten.Uhr.An&&haupt.Daten.Datum.An&&haupt.Daten.Zweite.Inhalt=="Hauptsaal","Uhr, Datum und Text auf Hauptbildschirm, Modus "+art);
                Check(ebenen.Count(e=>e.Daten.Uhr.An||e.Daten.Datum.An)==1,"Uhr und Datum nur einmal, Modus "+art);
                Check(neben.Daten.Zweite.Inhalt=="Foyer · {Fotodatum}"&&gemeinsam.Daten.Dritte.Inhalt=="{Fotodatum}","Freitext und Fotodatum auf Nebenmonitoren, Modus "+art);
                if(fenster.Length==1)Check(haupt.Margin.Left==0&&neben.Margin.Left>0,"Texte in den Teilflächen, Modus "+art);
            }finally{vollbild.Ende();}
        }
        var klassisch=new Optionen{Uhr=true};
        Check(Schirmplan.Aufschrift(klassisch,1,klassisch).Uhr.An&&!Schirmplan.Aufschrift(klassisch,2,klassisch).Uhr.An,"Alte Konfiguration ohne Schrift-Abschnitt");
        klassisch.Monitore.Liste.Add(new Anzeige{Nummer=1,Ausblenden=true});
        Check(!Schirmplan.Aufschrift(klassisch,1,klassisch).Uhr.An,"Alles ausblenden auf Hauptbildschirm");
        Console.WriteLine("OK: Speichern bei offenem Fenster, getrennte Texte, Uhr und Datum auf dem Hauptbildschirm in allen sieben Vollbildmodi");
    }
 }
}
