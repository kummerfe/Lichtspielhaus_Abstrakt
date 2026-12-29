using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Xml;
using System.Xml.Serialization;

namespace Lichtspielhaus {
 public class Ausschnitt {
    public string Pfad="";
    public int Kamera=-1, Uebergang=-1, Zehntel=0;
    public double X=.5,Y=.5,Zoom=1;
    public Ausschnitt Kopie(){return (Ausschnitt)MemberwiseClone();}
    public void Normal(){
        Pfad=Pfad??"";Kamera=Galerie.Max(Kamera,-1,7);
        Uebergang=Galerie.Max(Uebergang,-1,4);Zehntel=Galerie.Max(Zehntel,0,80);
        X=Grenze(X,0,1);Y=Grenze(Y,0,1);Zoom=Grenze(Zoom,1,6);
    }
    internal Ausschnitt NeuesFoto(string pfad){
        return new Ausschnitt{Pfad=pfad,Kamera=Kamera,Uebergang=Uebergang,Zehntel=Zehntel};
    }
    public static double Grenze(double x,double a,double b){return double.IsNaN(x)?a:Math.Min(b,Math.Max(a,x));}
 }
 public partial class Szene {
    public string Name="Meine Galerie", Text="";
    public int Anzahl=1, Stil=0, Uhr=1, Dauer=12, Rahmen=3, Wechsel=1;
    // Null bedeutet kein zusätzlicher Fotowechsel. Alte Projekte behalten ihren Takt.
    public int Fotozeit=0, Szenenwechsel=-1, Szeneneffektzeit=0;
    public bool Unbegrenzt;
    public double UhrX=.055,UhrY=.875,TextX=.94,TextY=.89,UhrGroesse=17,TextGroesse=5;
    public bool Datum=true, Bewegung=true, Ganz=false, Sekunde=true, UhrAutomatisch;
    public string Profil="", Schriftart="Georgia", Textfarbe="", Rahmenfarbe="#FFFAF0";
    public bool Gleitend=true, Dynamisch=false, Gesichter=true, Motive=true, Lebt=false;
    public int Minimum=1, Kamera=0, Tempo=2, Zoom=100, Schwenk=100, Abstand=2, Effektzeit=0;
    public int Muster=0, Palette=0, Musterzeit=8, Variante=0;
    public Stil Vorlage;
    public const int Limit=10;
    public Ausschnitt[] Bilder=Enumerable.Range(0,Limit).Select(i=>new Ausschnitt()).ToArray();
    public Szene Kopie(){
        var s=(Szene)MemberwiseClone();s.Farbwelt=Farbwelt.Kopie();s.Bilder=Bilder.Select(a=>a.Kopie()).ToArray();
        if(Vorlage!=null)s.Vorlage=Vorlage.Kopie<Stil>(Vorlage.Name);
        return s;
    }
    public void Normal(){
        if(Animation<0||Animation>Collagen.Namen.Length)Animation=0;
        Sperren&=Lotterie.Alle;Zufallszeit=Galerie.Max(Zufallszeit,1,3599999);
        Anzahl=Galerie.Max(Anzahl,1,Limit);Stil=Galerie.Max(Stil,0,3);Uhr=Galerie.Max(Uhr,0,4);
        Minimum=Galerie.Max(Minimum,1,Anzahl);Kamera=Galerie.Max(Kamera,0,7);Tempo=Galerie.Max(Tempo,1,3);
        Zoom=Galerie.Max(Zoom,0,200);Schwenk=Galerie.Max(Schwenk,0,200);Abstand=Galerie.Max(Abstand,0,24);
        Wechsel=Galerie.Max(Wechsel,0,18);Dauer=Galerie.Max(Dauer,1,3599999);Rahmen=Galerie.Max(Rahmen,0,10);
        Fotozeit=Galerie.Max(Fotozeit,0,3599999);Szenenwechsel=Galerie.Max(Szenenwechsel,-1,18);
        Effektzeit=Galerie.Max(Effektzeit,0,80);Szeneneffektzeit=Galerie.Max(Szeneneffektzeit,0,80);
        if(Farbwelt==null)Farbwelt=new Farbwelt();Farbwelt.Normal(Lebt);
        Muster=Galerie.Max(Muster,0,6);Palette=Galerie.Max(Palette,0,3);Musterzeit=Galerie.Max(Musterzeit,1,3599999);
        if(Vorlage!=null){Vorlage.Abstrakt=null;Vorlage.Pruefen();}
        Profil=Profil??"";Schriftart=Schriftart??"Georgia";Textfarbe=Textfarbe??"";
        if(!System.Text.RegularExpressions.Regex.IsMatch(Rahmenfarbe??"",@"\A#[0-9A-Fa-f]{6}\z"))Rahmenfarbe="#FFFAF0";
        if(!System.Text.RegularExpressions.Regex.IsMatch(Textfarbe,@"\A#[0-9A-Fa-f]{6}\z"))Textfarbe="";
        UhrX=Ausschnitt.Grenze(UhrX,0,1);UhrY=Ausschnitt.Grenze(UhrY,0,1);TextX=Ausschnitt.Grenze(TextX,0,1);TextY=Ausschnitt.Grenze(TextY,0,1);
        UhrGroesse=Ausschnitt.Grenze(UhrGroesse,7,32);TextGroesse=Ausschnitt.Grenze(TextGroesse,2,12);
        if(string.IsNullOrWhiteSpace(Name))Name="Szene"; if(Text==null)Text="";
        // Alte Projekte enthalten drei Plätze. Vorhandene Ausschnitte unverändert mitnehmen.
        if(Bilder==null||Bilder.Length!=Limit)Array.Resize(ref Bilder,Limit);
        for(int i=0;i<Limit;i++){if(Bilder[i]==null)Bilder[i]=new Ausschnitt();Bilder[i].Normal();}
    }
 }
 public class Projekt {
    public bool Wiederholen=true, Statuszeile=true, Technik=false, Fortschritt=true;
    public bool Hell=false, Unterordner=true, Mischen=true;
    public int Aktiv, Monitor=1;
    [XmlAttribute] public string Version="";
    public List<string> Quellen=new List<string>(), Aus=new List<string>();
    public List<Szene> Szenen=new List<Szene>();
    public void Normal(){
        Monitor=Galerie.Max(Monitor,0,2);
        if(Szenen==null)Szenen=new List<Szene>(); Szenen.RemoveAll(s=>s==null);
        Aktiv=Math.Max(0,Math.Min(Szenen.Count-1,Aktiv)); foreach(var s in Szenen)s.Normal();
        if(Quellen==null)Quellen=new List<string>(); if(Aus==null)Aus=new List<string>();
    }
    public Szene Szene {get{return Szenen.Count==0?null:Szenen[Aktiv];}}
    public Projekt Kopie(){
        var p=(Projekt)MemberwiseClone();p.Quellen=Quellen.ToList();p.Aus=Aus.ToList();p.Szenen=Szenen.Select(s=>s.Kopie()).ToList();return p;
    }
    public string Vorschlag(string basis){
        for(int i=1;;i++){string n=basis+"_"+i.ToString("00");if(!Szenen.Any(s=>string.Equals(n,s.Name,StringComparison.CurrentCultureIgnoreCase)))return n;}
    }
    public void Verschiebe(int a,int b){
        if(a<0||b<0||a>=Szenen.Count||b>=Szenen.Count)return;
        var alt=Szene;var s=Szenen[a];Szenen.RemoveAt(a);Szenen.Insert(b,s);Aktiv=Szenen.IndexOf(alt);
    }
    [XmlIgnore] public static string Pfad {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LichtspielhausAbstrakt","Projekt.xml");}}
    static readonly XmlSerializer Ser=new XmlSerializer(typeof(Projekt));
    public static Projekt Lesen(string path,out string warn){
        warn="";
        foreach(var f in new[]{path,path+".bak"}){
            if(!File.Exists(f))continue;
            try{
                var limits=new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=32000000};
                using(var r=XmlReader.Create(f,limits)){
                    var p=(Projekt)Ser.Deserialize(r); p.Normal();
                    // In 0.1.1 lagen die Standardpositionen der Uhr noch relativ zum ganzen Bildschirm.
                    if(String.IsNullOrEmpty(p.Version))foreach(var sz in p.Szenen.Where(x=>x.Stil==2)){
                        if(sz.UhrX==.88&&sz.UhrY==.34||sz.UhrX==.50&&sz.UhrY==.95){sz.UhrX=.50;sz.UhrY=.39;}
                    }
                    if(f!=path)warn="Die Sicherung des Projekts wurde geladen.";
                    return p;
                }
            }catch{warn="Das Projekt konnte nicht gelesen werden. Bitte eine Sicherung öffnen.";}
        }
        var leer=new Projekt();leer.Normal();return leer;
    }
    public void Speichern(string path){
        Normal();
        // Die Zieldatei kann nach einem Projektimport aus einer anderen Version stammen.
        if(File.Exists(path)){
            string sicherung=null;
            try{
                using(var r=XmlReader.Create(path,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=32000000})){
                    r.MoveToContent();
                    if(r.LocalName=="Projekt"){
                        var version=r.GetAttribute("Version");
                        if(string.IsNullOrEmpty(version))sicherung=path+".0.1.1.bak";
                        else if(version=="0.1.2"||version=="0.1.3")sicherung=path+"."+version+".bak";
                    }
                }
            }catch(XmlException){}
            if(sicherung!=null&&!File.Exists(sicherung))File.Copy(path,sicherung);
        }
        Version=Edition.Nummer;
        string dir=Path.GetDirectoryName(Path.GetFullPath(path));Directory.CreateDirectory(dir);
        string tmp=Path.Combine(dir,Guid.NewGuid().ToString("N")+".tmp");
        try{
            using(var o=File.Open(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))Ser.Serialize(o,this);
            if(File.Exists(path))File.Replace(tmp,path,path+".bak");else File.Move(tmp,path);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
 }
}
