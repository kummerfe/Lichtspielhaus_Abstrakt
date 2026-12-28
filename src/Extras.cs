using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Xml;
using System.Xml.Serialization;
using Microsoft.Win32;

namespace Lichtspielhaus {
 internal sealed partial class Buehne {
    Regie probe;
    TextBlock name;
    EventHandler spiel;
    void DemoEnde(){
        if(spiel!=null){CompositionTarget.Rendering-=spiel;spiel=null;}
        if(probe!=null){Children.Remove(probe);Children.Remove(name);probe=null;}
    }
    internal bool Vorfuehren(bool kamera,int i,Optionen ein){
        if(ende||regie==null||regie.Pro==null||regie.Pro.Fotos==null)return false;
        DemoEnde();var fotos=regie.Pro.Fotos.Select(b=>b.Foto).ToList();
        if(kamera)ein.Film.Fahrten=1<<i;else ein.Film.Effekte=1<<i;
        ein.Galerie.Art=0;ein.Plan.Wahl=3;ein.Plan.Fest=regie.Pro.Raster.Art;
        probe=new Regie(ein,174,w,h,true);probe.Beginnen(fotos,5,0);
        name=new TextBlock{Text=(kamera?Filmstil.Kameras:Filmstil.Namen)[i],HorizontalAlignment=HorizontalAlignment.Left,
            VerticalAlignment=VerticalAlignment.Bottom,Foreground=Brushes.White,Background=new SolidColorBrush(Color.FromArgb(180,12,25,30)),Margin=new Thickness(9),Padding=new Thickness(9,4,9,4),FontSize=12};
        Children.Add(probe);Children.Add(name);int phase=0;
        var zeit=System.Diagnostics.Stopwatch.StartNew();
        spiel=delegate{
            double t=zeit.Elapsed.TotalSeconds+.56;
            var s=probe.Pro;
            if(!kamera&&t>=1&&phase==0){
                s.Naechste.Art=Aktion.Auf;s.Naechste.Index=0;
                probe.Beginnen(s.Naechste.Fotos,8,t);phase=1;
            }else if(!kamera&&phase==1&&t>=1.8+s.Dauer){
                s.Naechste.Art=Aktion.Zu;probe.Beginnen(s.Naechste.Fotos,8,t);phase=2;
            }
            if(t>(kamera?7:2.55+2*s.Dauer)){DemoEnde();return;}
            probe.Zeit(t);
        };CompositionTarget.Rendering+=spiel;return true;
    }
 }
 internal partial class Einstellungen {
    readonly Dictionary<string,object> hell=new Dictionary<string,object>();
    void Thema(){
        var felder=new Dictionary<string,string>{{"Surface","#202F3C"},{"Rail","#2B4050"},{"Base","#13202B"},{"Well","#182733"},
            {"Ink","#F0F6FA"},{"Ink2","#DBE8EC"},{"Detail","#BACDD7"},{"Detail2","#B1CAD2"},{"Detail3","#B4C7D3"},
            {"Detail4","#A1B8C5"},{"Note","#B6ECE1"},{"Info","#1B4746"},{"Muted","#47626C"},{"Edge","#354C58"},{"Accent","#7DE0CC"}};
        bool dunkel=Haken("Dunkel");
        foreach(var p in felder){
            string key="LS"+p.Key;if(!hell.ContainsKey(key))hell[key]=fenster.Resources[key];
            fenster.Resources[key]=dunkel?Farbe(p.Value):hell[key];
        }
        F<TextBlock>("Status").Foreground=Farbe(dunkel?"#B4C7D3":"#506574");
        SterneAktualisieren091();
        Aktivieren();
    }
    internal static void Exportieren(string datei,Stil stil){
        using(var stream=File.Create(datei))new XmlSerializer(typeof(Stil)).Serialize(stream,stil.Kopie<Stil>(stil.Name));
    }
    internal static Stil Importieren(string datei){
        using(var r=XmlReader.Create(datei,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=65536})){
            var stil=(Stil)new XmlSerializer(typeof(Stil)).Deserialize(r);
            stil.Pruefen();return stil;
        }
    }
    void Zurueck(){
        int j=Reiter;var alt=Werte();var s=Stil.Vorlagen().First(p=>p.Name=="Cinematic Pro");
        if(j>=8){NeuZurueck(j,alt);return;}
        if(j==0){alt.Maximum=s.Maximum;alt.Minimum=s.Minimum;alt.Einpassen=0;alt.Abstand=2;alt.Mischen=true;alt.Uhr=false;alt.Schrift.Uhr.An=alt.Schrift.Datum.An=false;alt.Vollbilder=true;alt.Sekunden=10;alt.Wechsel=0;alt.Plan.Effekt=2;}
        if(j==1){alt.Tempo=2;alt.Bewegung=true;alt.Zoom=s.Zoom;alt.Schwenk=s.Schwenk;alt.Grenzen=s.Grenzen;alt.Bildrate=0;alt.DauerZehntel=s.DauerZehntel;}
        if(j==3){alt.Plan.Layouts=119;alt.Plan.Wahl=1;alt.Plan.Fest=0;alt.Plan.Sperre=true;alt.Plan.Fliessend=true;}
        if(j==4){var a=alt.Plan;alt.Plan=s.Plan.Kopie();alt.Plan.Layouts=a.Layouts;alt.Plan.Wahl=a.Wahl;alt.Plan.Fest=a.Fest;alt.Plan.Sperre=a.Sperre;alt.Plan.Fliessend=a.Fliessend;alt.Plan.Effekt=a.Effekt;}
        if(j==5){alt.Film.Automatik=true;alt.Film.Fahrten=127;alt.Film.Gesichter=alt.Film.Motive=true;}
        if(j==6){alt.Film.Effekte=63;alt.Film.Zeiten=s.Film.Zeiten;alt.Film.Zufall=true;}
        if(j==7){alt.Film.Historie=alt.Film.Trennen=alt.Film.Farbe=alt.Film.Nachladen=true;alt.Film.Cache=false;anteile.Clear();}
        Anzeigen(alt);StilGeaendert(null,EventArgs.Empty);
    }
    Window gross;
    void Extras(){
        Thema();
        F<Button>("Standard").Click+=delegate{Zurueck();};
        F<CheckBox>("Dunkel").Click+=delegate{Thema();};
        F<Button>("Gross").Click+=delegate{
            if(gross!=null){gross.Activate();return;}
            var flaeche=new VisualBrush(F<Grid>("Vorschau")){Stretch=Stretch.Uniform};
            gross=new Window{Title="Lichtspielhaus 0.9.4 · Live-Vorschau",Owner=fenster,Width=Math.Min(1180,SystemParameters.WorkArea.Width*.85),
                Height=Math.Min(704,SystemParameters.WorkArea.Height*.85),Background=Brushes.Black,WindowStartupLocation=WindowStartupLocation.CenterOwner,
                Content=new Border{Background=flaeche}};
            gross.KeyDown+=delegate(object x,System.Windows.Input.KeyEventArgs a){if(a.Key==System.Windows.Input.Key.Escape)gross.Close();};
            gross.Closed+=delegate{gross=null;};gross.Show();
        };
        Profilwerkzeuge094();
        var zaehler=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(500)};
        zaehler.Tick+=delegate{
            if(buehne==null||!fenster.IsVisible)return;
            string anzahl=buehne.Gesamt==0?"Fotoordner":buehne.Gesamt+" Bilddateien";
            string text=anzahl+"   ·   "+buehne.Anzahl+" sichtbar";
            if(Haken("Messung")){
                using(var p=System.Diagnostics.Process.GetCurrentProcess())text+="   ·   "+Math.Round(buehne.Frequenz)+" FPS   ·   "+p.WorkingSet64/1048576+" MB   ·   "+Math.Round(buehne.Ladezeit)+" ms";
            }else if(Kino)text+="   ·   "+buehne.Kamera;
            F<TextBlock>("Statistik").Text=text;
            F<TextBlock>("KameraInfo").Text=Maske(kam)==0?"Bitte eine Kamerafahrt auswählen.":!Haken("Gesichter")?"Gesichtserkennung aus. Mit ▶ testest du eine Kamerafahrt.":
                Analyse.WindowsStatus<0?"Windows-Gesichtserkennung nicht verfügbar. Lichtspielhaus nutzt die gewählte Motivausrichtung.":
                Analyse.WindowsStatus==0?"Lokale Bildanalyse. Mit ▶ testest du die Kamerafahrten.":
                "Lokal erkannt · "+buehne.Gesichter+" Gesichter in der Collage. Mit ▶ testest du eine Kamerafahrt.";
        };
        fenster.Closed+=delegate{zaehler.Stop();};zaehler.Start();
    }
 }
}


