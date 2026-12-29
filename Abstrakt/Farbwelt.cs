using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Xml.Serialization;

namespace Lichtspielhaus {
 public partial class Szene {
    public Farbwelt Farbwelt=new Farbwelt();
    // In älteren Projekten bedeutete „Lebt“ nur den regelmäßigen Variantenwechsel.
    [XmlIgnore] public bool MusterUhr {
        get{return Farbwelt.Periodisch??Lebt;}
        set{Farbwelt.Periodisch=value;}
    }
 }

 public sealed class Farbwelt {
    public int Quelle,Harmonie,Kontrast=100;
    public string Eigene="#F7ECD8 #588F8A #193748 #E9AA5A",Fixiert="";
    public int Intensitaet,Tempo=100;
    public bool Tageszeit,MusterBeimBild,Weich=true;
    public bool? Periodisch;
    internal Farbwelt Kopie(){return (Farbwelt)MemberwiseClone();}
    internal void Normal(bool lebt){
        if(!Periodisch.HasValue)Periodisch=lebt;
        Quelle=Galerie.Max(Quelle,0,6);Harmonie=Galerie.Max(Harmonie,0,5);
        Kontrast=Galerie.Max(Kontrast,25,175);Intensitaet=Galerie.Max(Intensitaet,0,2);
        Tempo=Galerie.Max(Tempo,10,300);
        Farbsatz s;
        if(!Farbsatz.Lesen(Eigene,out s))Eigene=new Farbwelt().Eigene;
        if(!Farbsatz.Lesen(Fixiert,out s))Fixiert="";
    }
 }

 // Vier Farben für Grundfläche, Landschaft, Schatten und Akzent.
 // Im Profil stehen ausschließlich Farbwerte und Einstellungen, keine Bilder.
 internal struct Farbsatz {
    internal readonly Color Papier,Ton,Tinte,Akzent;
    internal Farbsatz(Color papier,Color ton,Color tinte,Color akzent){
        Papier=papier;Ton=ton;Tinte=tinte;Akzent=akzent;
    }
    internal static string Hex(Color c){return "#"+c.R.ToString("X2")+c.G.ToString("X2")+c.B.ToString("X2");}
    internal string Speichern(){return Hex(Papier)+" "+Hex(Ton)+" "+Hex(Tinte)+" "+Hex(Akzent);}
    internal static bool Lesen(string text,out Farbsatz s){
        s=new Farbsatz();
        if(text==null||text.Length!=31)return false;
        var teile=text.Split(' ');if(teile.Length!=4)return false;
        var farben=new Color[4];
        for(int i=0;i<4;i++){
            int n;
            if(teile[i].Length!=7||teile[i][0]!='#'||!Int32.TryParse(teile[i].Substring(1),NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture,out n))return false;
            farben[i]=Color.FromRgb((byte)(n>>16),(byte)(n>>8),(byte)n);
        }
        s=new Farbsatz(farben[0],farben[1],farben[2],farben[3]);return true;
    }
    internal static byte Kanal(double x){return (byte)Math.Round(Math.Min(255,Math.Max(0,x)));}
    internal static Color RGB(double r,double g,double b){return Color.FromRgb(Kanal(r),Kanal(g),Kanal(b));}
    internal static Color Mix(Color a,Color b,double t){return RGB(a.R+(b.R-a.R)*t,a.G+(b.G-a.G)*t,a.B+(b.B-a.B)*t);}
    internal Farbsatz Bis(Farbsatz b,double t){
        if(t<=0)return this;if(t>=1)return b;
        return new Farbsatz(Mix(Papier,b.Papier,t),Mix(Ton,b.Ton,t),Mix(Tinte,b.Tinte,t),Mix(Akzent,b.Akzent,t));
    }
    internal static double Grau(Color c){return .299*c.R+.587*c.G+.114*c.B;}
    static Color Helligkeit(Color c,double wert){
        double y=Grau(c);
        return y>wert?Mix(c,Colors.Black,1-wert/y):Mix(c,Colors.White,(wert-y)/Math.Max(1,255-y));
    }
    // Farbwinkel im RGB-Farbkreis drehen, danach den Helligkeitswert angleichen.
    internal static Color Drehen(Color c,double grad){
        double r=c.R,g=c.G,b=c.B,m=Math.Min(Math.Min(r,g),b),v=Math.Max(Math.Max(r,g),b),a=v-m;
        if(a<.5)return c;
        double h=((v==r?(g-b)/a:v==g?2+(b-r)/a:4+(r-g)/a)+6+grad/60.0)%6;
        double t=m+a*(1-Math.Abs(h%2-1));
        return h<1?RGB(v,t,m):h<2?RGB(t,v,m):h<3?RGB(m,v,t):h<4?RGB(m,t,v):h<5?RGB(t,m,v):RGB(v,m,t);
    }
    internal static Farbsatz Farben(Color c,Color? zweiter,int stimmung,Farbwelt welt){
        Farbsatz eigene=new Farbsatz();
        bool benutzer=welt.Quelle==6&&Lesen(welt.Eigene,out eigene);
        if(benutzer)c=eigene.Ton;
        byte grau=Kanal(Grau(c));var neutral=Color.FromRgb(grau,grau,grau);
        if(!benutzer)c=Mix(neutral,c,1.45);
        if(stimmung==1)c=Mix(c,Color.FromRgb(213,107,48),.55);
        if(stimmung==2)c=Mix(c,Color.FromRgb(41,133,173),.58);
        if(stimmung==3)c=neutral;
        bool unveraendert=benutzer&&stimmung==0&&welt.Harmonie==0;
        var ton=benutzer&&stimmung==0?c:Helligkeit(c,103+.20*grau);
        var hell=stimmung==3?Colors.White:Color.FromRgb(255,251,242);
        var dunkel=stimmung==3?Colors.Black:Color.FromRgb(20,29,44);
        var papier=unveraendert?eigene.Papier:Mix(ton,hell,.84);
        var tinte=unveraendert?eigene.Tinte:Mix(Helligkeit(ton,36),dunkel,.36);
        var akzent=unveraendert?eigene.Akzent:Mix(ton,stimmung==3?Colors.White:zweiter??Color.FromRgb(249,183,99),.65);
        if(stimmung!=3)switch(welt.Harmonie){
            case 1:
                ton=Helligkeit(Drehen(ton,180),Grau(ton));papier=Mix(ton,hell,.84);
                tinte=Helligkeit(ton,36);akzent=Helligkeit(c,178);break;
            case 2:akzent=Helligkeit(Drehen(ton,180),174);break;
            case 3:case 4:
                double a=welt.Harmonie==3?32:120;
                papier=Helligkeit(Drehen(ton,-a),228);
                tinte=Helligkeit(Drehen(ton,-a),42);akzent=Helligkeit(Drehen(ton,a),171);break;
            case 5:papier=Helligkeit(ton,230);tinte=Helligkeit(ton,37);akzent=Helligkeit(ton,188);break;
        }
        double k=.01*welt.Kontrast;
        return new Farbsatz(Mix(ton,papier,k),ton,Mix(ton,tinte,k),Mix(ton,akzent,k));
    }
    internal static double Tageslicht(double stunde){return .5-.5*Math.Cos(stunde*Math.PI/12);}
    internal Farbsatz Tageszeit(double stunde,bool grau){
        double licht=Tageslicht(stunde);
        double daemmerung=1-Math.Abs(2*licht-1);
        var nacht=grau?RGB(50,50,50):RGB(36,52,89);
        var gold=grau?RGB(208,208,208):RGB(255,185,121);
        return new Farbsatz(Mix(Mix(Papier,nacht,.90*(1-licht)),gold,daemmerung*.28),
            Mix(Ton,nacht,.56*(1-licht)),Mix(Tinte,Colors.Black,.44*(1-licht)),Mix(Akzent,gold,.55*daemmerung));
    }
    internal static Farbsatz Bestimmen(Ansicht v,Rect[] rahmen){
        var s=v.S;var welt=s.Farbwelt;
        Farbsatz fest;if(Lesen(welt.Fixiert,out fest))return fest;
        if(welt.Quelle==6)return Farben(Colors.Gray,null,s.Palette,welt);
        int n=welt.Quelle<=1?Math.Min(1,v.Fotos.Length):v.Fotos.Length;
        var raster=welt.Quelle==1||welt.Quelle==3||welt.Quelle==4||welt.Quelle==5?new Probe[512]:null;
        var gesamt=new Probe();
        for(int i=0;i<n;i++){
            var info=v.Infos[i]??Analyse.Pruefen(v.Originale[i],false);
            double gewicht=1;
            if(welt.Quelle==4&&rahmen!=null&&i<rahmen.Length&&!rahmen[i].IsEmpty)
                gewicht=Math.Max(.001,rahmen[i].Width*rahmen[i].Height);
            gesamt.Add(info.R,info.G,info.B,gewicht);
            if(raster!=null)Proben(raster,info,gewicht);
        }
        Color haupt=gesamt.Summe==0?RGB(93,130,137):gesamt.Farbe;
        Color? neben=null;
        if(raster!=null&&gesamt.Summe>0){
            var erste=Beste(raster,null,welt.Quelle==5);
            var naechste=Beste(raster,erste.Farbe,false);
            if(erste.Summe>0&&welt.Quelle!=4)haupt=erste.Farbe;
            if(naechste.Summe>0&&welt.Quelle!=1)neben=naechste.Farbe;
        }
        return Farben(haupt,neben,s.Palette,welt);
    }
    struct Probe {
        double r,g,b;
        internal double Summe;
        internal void Add(double rot,double gruen,double blau,double gewicht){
            r+=gewicht*rot;g+=gewicht*gruen;b+=gewicht*blau;Summe+=gewicht;
        }
        internal Color Farbe{get{return Summe==0?Colors.Gray:RGB(r/Summe,g/Summe,b/Summe);}}
    }
    // Das Raster verwendet die bereits vorliegenden, winzigen Analysebilder.
    // Jedes Foto wird zuerst auf ein Gesamtgewicht normiert, unabhängig vom Format.
    static void Proben(Probe[] raster,Inhalt info,double gewicht){
        var b=info.Weich;
        if(b==null||b.Format!=PixelFormats.Bgr32||b.PixelWidth>80||b.PixelHeight>80){
            byte rot=Kanal(info.R),gruen=Kanal(info.G),blau=Kanal(info.B);
            raster[(rot>>5)*64+(gruen>>5)*8+(blau>>5)].Add(rot,gruen,blau,gewicht);return;
        }
        int n=b.PixelWidth*b.PixelHeight;
        var daten=new byte[4*n];b.CopyPixels(daten,4*b.PixelWidth,0);
        for(int j=0;j<daten.Length;j+=4){
            byte r=daten[j+2],g=daten[j+1],bl=daten[j];
            raster[(r>>5)*64+(g>>5)*8+(bl>>5)].Add(r,g,bl,gewicht/n);
        }
    }
    static Probe Beste(Probe[] raster,Color? abstand,bool leuchtend){
        double max=0;var beste=new Probe();
        foreach(var p in raster){
            if(p.Summe==0)continue;
            var c=p.Farbe;double wert=p.Summe;
            if(abstand.HasValue){
                var a=abstand.Value;
                if(Math.Abs(a.R-c.R)+Math.Abs(a.G-c.G)+Math.Abs(a.B-c.B)<105)continue;
            }
            if(leuchtend){
                double chroma=Math.Max(c.R,Math.Max(c.G,c.B))-Math.Min(c.R,Math.Min(c.G,c.B));
                wert=Math.Sqrt(wert)*(chroma+1);
            }
            if(wert>max){beste=p;max=wert;}
        }
        return beste;
    }
 }
}
