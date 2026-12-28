using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace Lichtspielhaus {
 public class Ablauf {
    public int Layouts=119, Wahl=1, Fest=0, Formzeit=28, Effekt=2;
    public bool Sperre=true, Fliessend=true;
    // 0 = exchange as many as possible, 1 = retain one, 2 = 1.5 behaviour
    public int Uebernahme=0;
    public int FotoVon=4,FotoBis=9,FormVon=12,FormBis=25,VollVon=20,VollBis=40,HaltVon=8,HaltBis=15;
    internal Ablauf Kopie(){return (Ablauf)MemberwiseClone();}
    static int Limit(int x,int a,int b){return Math.Max(a,Math.Min(b,x));}
    static void Paar(ref int a,ref int b){a=Limit(a,2,600);b=Limit(b,a,600);}
    internal void Pruefen(){
        if(Uebernahme<0||Uebernahme>2)Uebernahme=0;
        Layouts&=127;if(Layouts==0)Layouts=1;
        Wahl=Limit(Wahl,0,3);Fest=Limit(Fest,0,6);Effekt=Limit(Effekt,0,2);
        Formzeit=Limit(Formzeit,5,80);
        Paar(ref FotoVon,ref FotoBis);Paar(ref FormVon,ref FormBis);
        Paar(ref VollVon,ref VollBis);Paar(ref HaltVon,ref HaltBis);
    }
 }
 public class Stil {
#if ABSTRAKT
    public Profilzusatz Abstrakt;
#endif
    public Ablauf Plan=new Ablauf();
    public Drehbuch Regisseur=new Drehbuch();
    public Galerie Galerie=new Galerie();
    public Beschriftung Schrift;
    public Filmstil Film=new Filmstil();
    public Kinoprogramm Kino09=new Kinoprogramm();
    // The existing field names are kept for 1.0–1.2 preferences.
    public bool Mischen=true, Uhr=false, Bewegung=true;
    public int Modus=0, Sekunden=10, Wechsel=0, Abstand=2, Maximum=5, Einpassen=0, Tempo=2;
    public int Minimum=2, Zoom=100, Schwenk=100, Grenzen=60, DauerZehntel=15, Bildrate=0;
    public bool Vollbilder=true;
    public string Name="",Beschreibung="";
    internal const int BeschreibungLimit=500;
    internal static string Kurztext(string wert){
        string text=(wert??"").Trim();
        if(text.Length<=BeschreibungLimit)return text;
        // Never split a surrogate pair at the XML field boundary.
        return text.Substring(0,Char.IsHighSurrogate(text[BeschreibungLimit-1])?BeschreibungLimit-1:BeschreibungLimit);
    }
    internal double Dauer {get{return DauerZehntel/10.0;}}
    internal double Intervall(bool klein){return Math.Max(klein?Math.Min(5,Sekunden):Sekunden,Dauer+.4);}
    internal static readonly int[] Zeiten={3,4,5,6,8,10,12,15,20,30,45,60,90,120,180,300,600};
    internal static readonly int[] Abstaende={0,1,2,4,8,12,16};
    internal void Pruefen(){
        if(!Zeiten.Contains(Sekunden))Sekunden=10;
        if(!Abstaende.Contains(Abstand))Abstand=2;
        if(Tempo<0||Tempo>3)Tempo=2;
        if(Modus<0||Modus>5)Modus=0;
        if(Regisseur==null)Regisseur=new Drehbuch();Regisseur.Pruefen();
        if(Galerie==null)Galerie=new Galerie();Galerie.Pruefen();
        if(Schrift!=null)Schrift.Pruefen();
        if(Film==null)Film=new Filmstil();Film.Pruefen();
        if(Kino09==null)Kino09=new Kinoprogramm();Kino09.Pruefen();
        if(Plan==null)Plan=new Ablauf();Plan.Pruefen();
        if(Wechsel<0||Wechsel>3)Wechsel=0;
        if(Einpassen<0||Einpassen>1)Einpassen=0;
        Maximum=Math.Max(2,Math.Min(9,Maximum));Minimum=Math.Max(2,Math.Min(Maximum,Minimum));
        Zoom=Math.Max(0,Math.Min(200,Zoom));Schwenk=Math.Max(0,Math.Min(200,Schwenk));
        Grenzen=Math.Max(0,Math.Min(100,Grenzen));
        DauerZehntel=Math.Max(5,Math.Min(50,DauerZehntel));
        if(!new[]{30,60,90,120,144}.Contains(Bildrate))Bildrate=0;
        if(!Bewegung||Tempo==0){Tempo=0;Bewegung=false;}
        if(Name==null)Name="";
        Beschreibung=Kurztext(Beschreibung);
    }
    internal T Kopie<T>(string name) where T:Stil,new(){
        return new T{
#if ABSTRAKT
            Abstrakt=Abstrakt==null?null:Abstrakt.Kopie(),
#endif
            Name=name,Beschreibung=Kurztext(Beschreibung),Regisseur=Regisseur.Kopie(),Galerie=Galerie.Kopie(),Schrift=Schrift==null?null:Schrift.Kopie(),Plan=Plan.Kopie(),Film=Film.Kopie(),Kino09=Kino09.Kopie(),Modus=Modus,Minimum=Minimum,Maximum=Maximum,Wechsel=Wechsel,Abstand=Abstand,
            Einpassen=Einpassen,Tempo=Tempo,Sekunden=Sekunden,Mischen=Mischen,Uhr=Uhr,Bewegung=Bewegung,
            Grenzen=Grenzen,Zoom=Zoom,Schwenk=Schwenk,DauerZehntel=DauerZehntel,Vollbilder=Vollbilder,Bildrate=Bildrate};
    }
    internal static List<Stil> Vorlagen(){
        return new List<Stil>{
            new Stil{Name="Living Collage",Modus=3,Minimum=3,Maximum=7,Sekunden=5,Grenzen=70,Zoom=100,Schwenk=105,DauerZehntel=18,Abstand=2},
            new Stil{Name="Windows Classic",Modus=0,Sekunden=10,Abstand=0,Maximum=5,Wechsel=3,Uhr=true,DauerZehntel=15},
            new Stil{Name="Cinematic",Modus=0,Minimum=2,Maximum=3,Sekunden=15,Abstand=0,Wechsel=3,Schwenk=65,Zoom=60,DauerZehntel=32},
            new Stil{Name="Gallery",Modus=1,Sekunden=20,Wechsel=1,Einpassen=1,Tempo=1,Zoom=50,Schwenk=45,DauerZehntel=20},
            new Stil{Name="Dynamic",Modus=3,Sekunden=3,Minimum=2,Maximum=9,Grenzen=95,Tempo=3,Schwenk=140,Zoom=135,DauerZehntel=10,Abstand=1},
            new Stil{Name="Ambient",Modus=3,Minimum=2,Maximum=4,Sekunden=30,Grenzen=28,Tempo=1,Schwenk=40,Zoom=35,DauerZehntel=45,Vollbilder=false,Abstand=0},
            new Stil{Name="Living Collage Pro",Modus=4,Minimum=3,Maximum=7,Sekunden=6,Grenzen=65,Zoom=85,Schwenk=90,DauerZehntel=24,Abstand=2},
            new Stil{Name="Cinematic Pro",Modus=5,Minimum=3,Maximum=7,Sekunden=8,Grenzen=55,Zoom=75,Schwenk=85,DauerZehntel=30,Abstand=2,
                Plan=new Ablauf{FotoVon=5,FotoBis=12,FormVon=15,FormBis=30,VollVon=25,VollBis=45,HaltVon=10,HaltBis=18,Formzeit=34}}
        }.Concat(Kinoprogramm.Vorlagen()).Concat(Galerie.Neu()).ToList();
    }
 }
 public class Optionen:Stil {
    public List<string> Favoriten=new List<string>();
    public Speicherplan Speicher=new Speicherplan();
    public Schirme Monitore=new Schirme();
    public bool Einfach;
    [XmlIgnore] internal System.Windows.Rect Hauptschirm=System.Windows.Rect.Empty;
    [XmlIgnore] internal int Reise;
    [XmlIgnore] internal Abgleich Gruppe;
    public List<string> Ordner=new List<string>();
    public bool Unterordner=true,Messung=false;
    [XmlIgnore] public bool Dunkel=true;
    [XmlAttribute] public bool Profilordner;
    [XmlIgnore] internal bool Lesefehler;
    public List<QuelleRegel> Regeln=new List<QuelleRegel>();
    public List<string> Ignoriert=new List<string>();
    [XmlIgnore] internal bool Echt;
    [XmlIgnore] internal string Testpfad=null;
    public List<Stil> Eigene=new List<Stil>();
    internal static string Datei {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Lichtspielhaus","Optionen.xml");}}
    internal static Optionen Lesen(string path){
        if(path==Datei&&!File.Exists(path)){
            var alt=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Lichtspiel","Optionen.xml");
            if(File.Exists(alt))path=alt;
        }
        if(!File.Exists(path)){
            var neu=Vorlagen().Last().Kopie<Optionen>("Cinematic Gallery");
            neu.Dunkel=true;
            return neu;
        }
        try{
            using(var f=File.OpenRead(path)){
                var o=(Optionen)new XmlSerializer(typeof(Optionen)).Deserialize(f);
                o.Pruefen();
                if(o.Speicher==null)o.Speicher=new Speicherplan();
                if(o.Monitore==null)o.Monitore=new Schirme();
                o.Monitore.Art=Galerie.Max(o.Monitore.Art,0,6);
                o.Speicher.Grenze=Galerie.Max(o.Speicher.Grenze,32,8192);
                o.Regeln=o.Regeln.Where(x=>x!=null&&!String.IsNullOrWhiteSpace(x.Pfad)).ToList();
                o.Ignoriert=o.Ignoriert.Where(x=>!String.IsNullOrWhiteSpace(x)).ToList();
                o.Ordner=o.Ordner.Where(x=>!String.IsNullOrWhiteSpace(x)).ToList();
                var namen=new HashSet<string>(Vorlagen().Select(v=>v.Name),StringComparer.OrdinalIgnoreCase);
                if(o.Modus!=4&&o.Name=="Living Collage Pro"&&!o.Eigene.Any(x=>x!=null&&x.Name==o.Name))o.Name="";
                foreach(string basis in Vorlagen().Select(v=>v.Name)){
                var reserviert=o.Eigene.FirstOrDefault(x=>x!=null&&String.Equals(x.Name,basis,StringComparison.OrdinalIgnoreCase));
                if(reserviert!=null){
                    string neuer=basis+" (eigen)";int suffix=2;
                    while(o.Eigene.Any(x=>x!=null&&String.Equals(x.Name,neuer,StringComparison.OrdinalIgnoreCase)))neuer=basis+" ("+(suffix++)+")";
                    if(o.Name==reserviert.Name)o.Name=neuer;
                    reserviert.Name=neuer;
                }
                }
                o.Eigene=o.Eigene.Where(x=>x!=null&&!String.IsNullOrWhiteSpace(x.Name)&&namen.Add(x.Name)).ToList();
                foreach(var profil in o.Eigene)profil.Pruefen();
                if(!namen.Contains(o.Name))o.Name="";
                return o;
            }
        }catch{return new Optionen{Lesefehler=true};}
    }
    internal void Speichern(string path){
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            using(var f=File.Create(tmp)) new XmlSerializer(typeof(Optionen)).Serialize(f,this);
            if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
 }
}
