using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using R=System.Drawing.Rectangle;

namespace Lichtspielhaus {
 internal static partial class Pruefung {
    [StructLayout(LayoutKind.Sequential)]struct NativeGrenzen{public int Links,Oben,Rechts,Unten;}
    [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr hwnd,out NativeGrenzen grenzen);
    [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr hwnd,int index);

    static void Haus085(string temp){
        // The primary area is listed last for the same numbering as full screen playback.
        var flaechen=new[]{new R(-13000,-15000,900,1600),new R(-11000,-15000,1280,720),new R(-15000,-15000,1920,1080)};
        var o=new Optionen{Uhr=true,Schrift=new Beschriftung{Text="Gemeinsamer Text"}};
        o.Schrift.Uhr.An=o.Schrift.Datum.An=o.Schrift.Titel.An=true;
        o.Film.Gesichter=false;
        o.Monitore.Liste.Add(new Anzeige{Nummer=1,EigenerText=true,Uhr="Wien"});
        o.Monitore.Liste.Add(new Anzeige{Nummer=2,EigenerText=true,Uhr="Graz",Titel="Foyer"});
        o.Monitore.Liste.Add(new Anzeige{Nummer=4,EigenerText=true,Uhr="Offline"});
        var einstellungen=new Einstellungen(o,null,()=>flaechen);
        var w=einstellungen.fenster;
        w.WindowStartupLocation=WindowStartupLocation.Manual;w.Left=w.Top=-19000;
        w.ShowActivated=false;w.ShowInTaskbar=false;
        w.Show();
        try{
            var tab=(RadioButton)w.FindName("Tab14");
            var auswahl=(ComboBox)w.FindName("Bildschirm");
            var erste=(TextBox)w.FindName("SchirmZeile1");
            var vorschauLabel=(TextBlock)w.FindName("VorschauMonitor");
            var vorschau=(Grid)w.FindName("Vorschau");
            Action<string> klick=n=>((Button)w.FindName(n)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            tab.IsChecked=true;
            Warte(()=>einstellungen.buehne.schrift!=null);
            Check(vorschauLabel.IsVisible&&vorschauLabel.Text.Contains("Hauptbildschirm"),"Vorschau für den Hauptbildschirm beschriftet");
            Check(einstellungen.buehne.schrift.Daten.Text=="Wien"&&einstellungen.buehne.schrift.Daten.Uhr.An&&einstellungen.buehne.schrift.Daten.Datum.An,"Hauptbildschirm live mit Uhr und Datum");

            auswahl.SelectedIndex=1;
            Warte(()=>einstellungen.buehne.schrift!=null);
            var buehne=einstellungen.buehne;
            var schrift=buehne.schrift;
            Check(schrift.IsVisible&&schrift.Daten.Text=="Graz"&&schrift.Daten.Zweite.Inhalt=="Foyer","Nebenmonitor in der Live-Vorschau");
            Check(!schrift.Daten.Uhr.An&&!schrift.Daten.Datum.An,"Nebenmonitor ohne Uhr und Datum");
            Check(Math.Abs(buehne.Width/buehne.Height-900.0/1600)<.001&&buehne.Height<=vorschau.ActualHeight,"Hochformat des Nebenmonitors");
            erste.Text="München · {Uhrzeit}";
            ((Slider)w.FindName("SchirmX")).Value=82;
            ((Slider)w.FindName("SchirmY")).Value=65;
            Check(einstellungen.buehne==buehne&&schrift.Daten.Text=="München"&&schrift.Daten.Titel.X==82&&schrift.Daten.Zweite.Y==65,"Texte und Positionen aktualisieren ohne Neustart");
            var ausblenden=(CheckBox)w.FindName("SchirmLeer");
            ausblenden.IsChecked=true;ausblenden.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(!schrift.Daten.Titel.An&&!schrift.Daten.Zweite.An,"Alles ausblenden aktualisiert die Vorschau");
            ausblenden.IsChecked=false;ausblenden.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            klick("Vergleich");Warte(()=>einstellungen.buehne.schrift!=null);
            Check(einstellungen.buehne.schrift.Daten.Text=="Graz","Vorher-Vergleich für den gewählten Bildschirm");
            klick("Vergleich");Warte(()=>einstellungen.buehne.schrift!=null);
            Check(einstellungen.buehne.schrift.Daten.Text=="München","Aktuelle Beschriftung im Vergleich");

            auswahl.SelectedIndex=3;Warte(()=>einstellungen.buehne.schrift!=null);
            Check(vorschauLabel.Text.Contains("offline")&&einstellungen.buehne.schrift.Daten.Text=="Offline","Vorschau für einen getrennten Bildschirm");
            auswahl.SelectedIndex=1;Warte(()=>einstellungen.buehne.schrift!=null);
            FotoSpeichern((FrameworkElement)w.Content,Path.Combine(temp,"Monitore085.png"));

            klick("MonitoreIdentifizieren");
            var nummern=w.OwnedWindows.Cast<Window>().OrderBy(x=>(int)x.Tag).ToArray();
            Check(nummern.Length==3&&nummern.All(x=>x.IsVisible&&!x.IsActive),"Nur angeschlossene Bildschirme werden ohne Fokuswechsel markiert");
            for(int i=0;i<flaechen.Length;i++){
                var flaeche=flaechen[i];
                int nummer=Schirmplan.Nummer(i,flaechen.Length);
                var hwnd=new WindowInteropHelper(nummern[nummer-1]).Handle;
                NativeGrenzen rect;
                Check(GetWindowRect(hwnd,out rect),"Fensterposition für Bildschirm "+nummer);
                Check(Math.Abs(rect.Links+rect.Rechts-flaeche.Left-flaeche.Right)<=2&&Math.Abs(rect.Oben+rect.Unten-flaeche.Top-flaeche.Bottom)<=2,"Nummer auf der richtigen Bildschirmfläche zentriert");
                Check((GetWindowLong(hwnd,-20)&0x08080020)==0x08080020,"Kennung lässt Eingaben durch und übernimmt keinen Fokus");
            }
            klick("MonitoreIdentifizieren");
            Check(w.OwnedWindows.Count==3,"Wiederholtes Identifizieren ersetzt die Kennungen");
            Warte(()=>w.OwnedWindows.Count==0);

            flaechen=new[]{flaechen[2]};
            klick("MonitoreIdentifizieren");
            Check(w.OwnedWindows.Count==1&&vorschauLabel.Text.Contains("offline"),"Identifizieren aktualisiert die angeschlossenen Geräte");
            ((RadioButton)w.FindName("Tab0")).IsChecked=true;
            Warte(()=>einstellungen.buehne.schrift!=null);
            Check(!vorschauLabel.IsVisible&&einstellungen.buehne.schrift.Daten.Text=="Gemeinsamer Text","Allgemeine Vorschau nach Verlassen des Monitorreiters");
            w.Hide();
            Check(w.OwnedWindows.Count==0,"Ausblenden der Einstellungen entfernt die Kennungen sofort");
        }finally{w.Close();}
        Console.WriteLine("OK: Bildschirmnummern, Position, Zeitablauf und Live-Vorschau mit Haupt-, Neben- und Offline-Bildschirm");
    }
 }
}
