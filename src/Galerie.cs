using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Lichtspielhaus {
 public class Galerie {
    public int Art,Route,Staerke,Rahmen,Untergrund,Farbwahl=1,Pause=0;
    public int Breite=9,Radius=10,Schatten=48,Deckkraft=100,Sekunden=60;
    public bool Weich=true,Doppel=true,Qualitaet=true,Aufloesung=true,Vollwahl=true,Ausgleich=false;
    public string Farbe="#19232D";
    public static readonly int[] Pausen={0,25,50,100,250,500};
    internal static readonly string[] Routen={"Intelligent","Horizontal","Vertical","Diagonal","Free Flight","Deep Zoom","Horizontal → vertikal"};
    internal static readonly string[] Farben={"Natürlich","Harmonisch","Kontrastreich","Warm","Kühl","Monochrom","Farbverlauf","Tageszeit"};
    internal static readonly string[] Rahmenarten={"Rahmenlos","Galerie weiß","Galerie schwarz","Abgerundet","Schlagschatten","Passepartout","Polaroid","Überlappend"};
    internal static readonly string[] Gruende={"Schwarz","Weiß","Eigene Farbe","Durchschnittsfarbe","Weiches Foto","Animierter Farbverlauf","Lichtschein"};
    internal static int Max(int z,int x,int y){return Math.Max(x,Math.Min(y,z));}
    internal static Color Ton(string hex){
        if(hex!=null&&hex.Length==7&&hex[0]=='#')try{return (Color)ColorConverter.ConvertFromString(hex);}catch{}
        return Color.FromRgb(25,35,45);
    }
    internal Galerie Kopie(){return (Galerie)MemberwiseClone();}
    internal void Pruefen(){
        Art=Max(Art,0,2);Route=Max(Route,0,6);Staerke=Max(Staerke,0,100);Rahmen=Max(Rahmen,0,7);
        Untergrund=Max(Untergrund,0,6);Farbwahl=Max(Farbwahl,0,7);Pause=Max(Pause,0,5);
        Breite=Max(Breite,0,48);Radius=Max(Radius,0,70);Schatten=Max(Schatten,0,100);
        Sekunden=Max(Sekunden,30,150);Deckkraft=Max(Deckkraft,10,100);
        Farbe="#"+Ton(Farbe).ToString().Substring(3);
    }
    internal static IEnumerable<Stil> Neu(){
        var namen=new[]{"Infinity Gallery","Floating Memories","Fine Art","Luxury Ambient","Color Journey","Photo Exhibition","Cinematic Gallery"};
        for(int i=0;i<namen.Length;i++){
            var s=new Stil{Name=namen[i],Modus=5,Minimum=4,Maximum=9,Zoom=80,Schwenk=85,Grenzen=46,
                Abstand=4,DauerZehntel=28,Plan=new Ablauf{FotoVon=6,FotoBis=12,FormVon=16,FormBis=28,VollVon=26,VollBis=42,HaltVon=9,HaltBis=15,Formzeit=34}};
            var g=s.Galerie;
            switch(i){
                case 0:g.Art=1;g.Sekunden=52;g.Untergrund=2;g.Staerke=14;s.Vollbilder=false;break;
                case 1:g.Art=1;g.Route=4;g.Staerke=82;g.Rahmen=7;g.Breite=14;g.Untergrund=4;s.Abstand=16;break;
                case 2:g.Rahmen=5;g.Breite=25;g.Untergrund=1;g.Schatten=30;s.Minimum=2;s.Maximum=4;s.Einpassen=1;s.Abstand=16;s.Tempo=1;break;
                case 3:g.Rahmen=4;g.Untergrund=6;g.Sekunden=112;g.Art=1;g.Staerke=20;g.Breite=16;s.Tempo=1;s.Vollbilder=false;s.Zoom=58;s.Schwenk=60;break;
                case 4:g.Art=2;g.Farbwahl=6;g.Untergrund=3;g.Rahmen=3;g.Staerke=38;s.Abstand=12;break;
                case 5:g.Rahmen=6;g.Breite=19;g.Untergrund=5;g.Staerke=25;s.Abstand=16;s.Plan.Wahl=2;s.Plan.Layouts=127;s.Maximum=6;break;
                default:s.Regisseur.Aktiv=true;g.Art=2;g.Staerke=46;g.Untergrund=2;g.Farbe="#10181E";s.Minimum=5;s.Abstand=4;break;
            }
            yield return s;
        }
    }
 }
 public class Speicherplan{
    public bool Index, Merkmale;
    public int Grenze=256;
    internal Speicherplan Kopie(){return (Speicherplan)MemberwiseClone();}
 }
 public class Anzeige{
    public int Nummer;
    public bool EigenerText,Ausblenden;
    // XML names retained for the two custom text lines from earlier versions.
    public string Uhr="",Titel="";
    public int X=5,Y=88;
    public string Profil="",Pfad="";
 }
 public class Schirme{
    public int Art;
    public bool Trennen=true;
    public List<Anzeige> Liste=new List<Anzeige>();
    internal Schirme Kopie(){return new Schirme{Art=Art,Trennen=Trennen,Liste=Liste.Where(x=>x!=null).Select(x=>new Anzeige{Nummer=x.Nummer,EigenerText=x.EigenerText,Ausblenden=x.Ausblenden,Uhr=x.Uhr,Titel=x.Titel,X=x.X,Y=x.Y,Profil=x.Profil??"",Pfad=x.Pfad??""}).ToList()};}
 }
}
