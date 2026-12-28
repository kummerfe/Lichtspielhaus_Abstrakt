using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Input;

namespace Lichtspielhaus {
 public class Zeile{
    public bool An,Schatten=true,Schild,Verlauf,Glas,Kontrast,Automatisch;
    public string Inhalt="",Endfarbe="#E1B87D";
    public int Kontur,Leuchten,Laufweite,Zeilen=115,Winkel,Animation;
    public string Familie="Segoe UI",Farbe="#FFFFFF";
    public int X=50,Y=50,Groesse=50,Stil=0,Deckkraft=100,Format=0;
    internal void Pruefen(){
        X=Galerie.Max(X,0,100);Y=Galerie.Max(Y,0,100);
        Groesse=Galerie.Max(Groesse,12,220);Stil=Galerie.Max(Stil,0,4);Deckkraft=Galerie.Max(Deckkraft,10,100);
        Inhalt=(Inhalt??"");if(Inhalt.Length>1000)Inhalt=Inhalt.Substring(0,Char.IsHighSurrogate(Inhalt[999])?999:1000);
        Winkel=Galerie.Max(Winkel,-180,180);Zeilen=Galerie.Max(Zeilen,80,200);Laufweite=Galerie.Max(Laufweite,0,40);
        Kontur=Galerie.Max(Kontur,0,10);Leuchten=Galerie.Max(Leuchten,0,15);Endfarbe="#"+Galerie.Ton(Endfarbe).ToString().Substring(3);
        Format=Galerie.Max(Format,0,4);if(String.IsNullOrEmpty(Familie))Familie="Segoe UI";
        Animation=Galerie.Max(Animation,0,8);
        Farbe="#"+Galerie.Ton(Farbe).ToString().Substring(3);
    }
    internal Zeile Kopie(){return (Zeile)MemberwiseClone();}
 }
 public class Beschriftung{
    public int Uhrdesign=0,Durchmesser=18;
    public bool Sekundenzeiger=true,Gleitend=true;
    internal bool Analog{get{return Uhr.An&&Uhrdesign>0;}}
    public Zeile Uhr=new Zeile{Y=10,Groesse=112,Stil=1,Familie="Segoe UI"};
    public Zeile Datum=new Zeile{Y=23,Groesse=33,Familie="Georgia"};
    public Zeile Titel=new Zeile{X=50,Y=93,Groesse=54,Familie="Palatino Linotype",Stil=4};
    public string Text="";
    public Zeile Zweite=new Zeile{Y=78,Groesse=43},Dritte=new Zeile{Y=8,Groesse=32};
    public bool Fotodatum;
    internal bool Fotodaten{get{return Fotodatum||new[]{Text,Zweite.Inhalt,Dritte.Inhalt}.Any(x=>x!=null&&x.Contains("{"));}}
    internal Zeile Teil(int n){return n==0?Uhr:n==1?Datum:n==2?Titel:n==3?Zweite:Dritte;}
    internal static Beschriftung Aus(Stil s){
        if(s.Schrift!=null)return s.Schrift.Kopie();
        var b=new Beschriftung();b.Uhr.An=b.Datum.An=s.Uhr;return b;
    }
    internal void Pruefen(){
        if(Uhrdesign<0||Uhrdesign>3)Uhrdesign=0;
        Durchmesser=Galerie.Max(Durchmesser,5,50);
        var b=new Beschriftung();if(Uhr==null)Uhr=b.Uhr;if(Datum==null)Datum=b.Datum;if(Titel==null)Titel=b.Titel;
        if(Zweite==null)Zweite=b.Zweite;if(Dritte==null)Dritte=b.Dritte;Zweite.Pruefen();Dritte.Pruefen();Uhr.Pruefen();Datum.Pruefen();Titel.Pruefen();Text=Text??"";
        if(Text.Length>1000)Text=Text.Substring(0,Char.IsHighSurrogate(Text[999])?999:1000);
    }
    internal Beschriftung Kopie(){return new Beschriftung{
        Uhrdesign=Uhrdesign,Durchmesser=Durchmesser,Sekundenzeiger=Sekundenzeiger,Gleitend=Gleitend,
        Uhr=Uhr.Kopie(),Datum=Datum.Kopie(),Titel=Titel.Kopie(),Zweite=Zweite.Kopie(),Dritte=Dritte.Kopie(),Fotodatum=Fotodatum,Text=Text};}
 }
 internal sealed partial class SchriftEbene:FrameworkElement{
    static readonly CultureInfo at=CultureInfo.GetCultureInfo("de-AT");
    internal static readonly string[] Uhrarten={"HH:mm","HH:mm:ss","H:mm","hh:mm tt","hh:mm:ss tt"};
    internal static readonly string[] Tage={"dddd, d. MMMM","dddd, d. MMMM yyyy","dd.MM.yyyy","d. MMMM yyyy","ddd, dd.MM."};
    internal static readonly string[] Favoriten={"Bodoni MT","Baskerville Old Face","Garamond","Gill Sans MT","Century Gothic",
        "Palatino Linotype","Book Antiqua","Bahnschrift","Georgia","Segoe UI","Segoe UI Variable Display","Goudy Old Style",
        "Perpetua","Rockwell","Lucida Calligraphy","Edwardian Script ITC","Monotype Corsiva","Gabriola","Segoe Script","Constantia","Corbel","Candara"};
    // Only installed font families. An XML profile cannot supply a path or a remote font.
    internal static readonly Dictionary<string,FontFamily> Lokal=Fonts.SystemFontFamilies
        .Where(f=>!f.Source.StartsWith("@")&&!f.Source.Contains("://")&&!f.Source.Contains("#"))
        .GroupBy(f=>f.Source,StringComparer.OrdinalIgnoreCase).ToDictionary(g=>g.Key,g=>g.First(),StringComparer.OrdinalIgnoreCase);
    internal static readonly string[] Schriften=Favoriten.Where(Lokal.ContainsKey)
        .Concat(Lokal.Keys.OrderBy(n=>n)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    internal static FontFamily Familie(string name){
        FontFamily f;return Lokal.TryGetValue(name??"",out f)?f:new FontFamily("Segoe UI");
    }
    internal Beschriftung Daten;
    internal readonly Rect[] Boxen=Enumerable.Repeat(Rect.Empty,5).ToArray();
    DateTime jetzt;
    double spielzeit,animationsStart;
    bool animiert,gleitend;
    DrawingGroup uhrbild;
    double durchmesser;
    internal SchriftEbene(Beschriftung b){
        Daten=b;IsHitTestVisible=false;UseLayoutRounding=false;TextOptions.SetTextFormattingMode(this,TextFormattingMode.Ideal);
        Aktualisieren(b);
    }
    internal void Aktualisieren(Beschriftung b){
        Daten=b;
        animiert=Enumerable.Range(0,5).Any(i=>(i!=0||!b.Analog)&&b.Teil(i).An&&b.Teil(i).Animation>0);
        gleitend=b.Analog&&b.Sekundenzeiger&&b.Gleitend;
        uhrbild=b.Analog?new DrawingGroup():null;durchmesser=0;
        jetzt=DateTime.Now;InvalidateVisual();
    }
    // The WPF display list retains this group. A moving hand never requires
    // rebuilding the glyphs, photo metadata or date in the rest of the overlay.
    void Zeiger(DateTime t){
        if(durchmesser<=0)return;
        using(var dc=uhrbild.Open())Zifferblatt(dc,Daten,durchmesser,t);
    }
    internal void Animation(double t){
        if(gleitend)Zeiger(DateTime.Now);
        if(!animiert)return;
        spielzeit=t;InvalidateVisual();
    }
    internal void Takt(bool ohneFilm=false){
        var t=DateTime.Now;
        if(gleitend&&ohneFilm)Zeiger(t);
        if(t.Ticks/TimeSpan.TicksPerSecond==jetzt.Ticks/TimeSpan.TicksPerSecond)return;
        if(Daten.Analog&&!gleitend)Zeiger(t);
        bool neu=Daten.Uhr.An&&!Daten.Analog&&(Daten.Uhr.Format==1||Daten.Uhr.Format==4||t.Minute!=jetzt.Minute||t.Hour!=jetzt.Hour)||
            Daten.Datum.An&&t.Date!=jetzt.Date;
        if(Daten.Fotodaten&&t.Minute!=jetzt.Minute)neu=true;jetzt=t;if(neu)InvalidateVisual();
    }
    internal static string Inhalt(Beschriftung b,int n,DateTime t){
        if(n==0)return t.ToString(Uhrarten[b.Uhr.Format],b.Uhr.Format>2?CultureInfo.InvariantCulture:at);
        if(n==1)return t.ToString(Tage[b.Datum.Format],at);
        return ((n==2?b.Text:b.Teil(n).Inhalt)??"").Trim();
    }
    internal static Rect Bereich(double w,double h){double r=.022*Math.Min(w,h);return new Rect(r,r,w-2*r,h-2*r);}
 }
}
