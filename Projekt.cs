using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;
using System.Xml;
using System.Xml.Serialization;
using System.Reflection;
[assembly:AssemblyTitle("Lichtspielhaus abstrakt")]
[assembly:AssemblyProduct("Lichtspielhaus abstrakt")]
[assembly:AssemblyVersion("0.1.1.0")]
[assembly:AssemblyFileVersion("0.1.1.0")]

namespace Lichtspielhaus {
 public class Ausschnitt {
    public string Pfad="";
    public double X=.5,Y=.5,Zoom=1;
    public Ausschnitt Kopie(){return (Ausschnitt)MemberwiseClone();}
    public void Normal(){X=Grenze(X,0,1);Y=Grenze(Y,0,1);Zoom=Grenze(Zoom,1,6);}
    public static double Grenze(double x,double a,double b){return double.IsNaN(x)?a:Math.Min(b,Math.Max(a,x));}
 }
 public class Szene {
    public string Name="Meine Galerie", Text="";
    public int Anzahl=1, Stil=0, Uhr=1, Dauer=12, Rahmen=3, Wechsel=1;
    public double UhrX=.055,UhrY=.875,TextX=.94,TextY=.89,UhrGroesse=17,TextGroesse=5;
    public bool Datum=true, Bewegung=true, Ganz=false, Sekunde=true;
    public Ausschnitt[] Bilder={new Ausschnitt(),new Ausschnitt(),new Ausschnitt()};
    public Szene Kopie(){var s=(Szene)MemberwiseClone();s.Bilder=Bilder.Select(a=>a.Kopie()).ToArray();return s;}
    public void Normal(){
        Anzahl=Math.Max(1,Math.Min(3,Anzahl));Stil=Math.Max(0,Math.Min(2,Stil));Uhr=Math.Max(0,Math.Min(4,Uhr));
        Wechsel=Math.Max(0,Math.Min(2,Wechsel));Dauer=Math.Max(4,Math.Min(120,Dauer));Rahmen=Math.Max(0,Math.Min(10,Rahmen));
        UhrX=Ausschnitt.Grenze(UhrX,0,1);UhrY=Ausschnitt.Grenze(UhrY,0,1);TextX=Ausschnitt.Grenze(TextX,0,1);TextY=Ausschnitt.Grenze(TextY,0,1);
        UhrGroesse=Ausschnitt.Grenze(UhrGroesse,7,32);TextGroesse=Ausschnitt.Grenze(TextGroesse,2,12);
        if(string.IsNullOrWhiteSpace(Name))Name="Szene"; if(Text==null)Text="";
        if(Bilder==null||Bilder.Length!=3||Bilder.Any(p=>p==null))Bilder=new[]{new Ausschnitt(),new Ausschnitt(),new Ausschnitt()};
        foreach(var b in Bilder)b.Normal();
    }
 }
 public class Projekt {
    public bool Hell=false, Unterordner=true, Mischen=true;
    public int Aktiv;
    public List<string> Quellen=new List<string>(), Aus=new List<string>();
    public List<Szene> Szenen=new List<Szene>();
    public void Normal(){
        if(Szenen==null)Szenen=new List<Szene>(); Szenen.RemoveAll(s=>s==null);
        if(Szenen.Count==0) Szenen.Add(new Szene());
        Aktiv=Math.Min(Szenen.Count-1,Math.Max(0,Aktiv)); foreach(var s in Szenen)s.Normal();
        if(Quellen==null)Quellen=new List<string>(); if(Aus==null)Aus=new List<string>();
    }
    public Szene Szene {get{return Szenen[Aktiv];}}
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
                    if(f!=path)warn="Die Sicherung des Projekts wurde geladen.";
                    return p;
                }
            }catch{warn="Das Projekt konnte nicht gelesen werden. Bitte eine Sicherung öffnen.";}
        }
        var leer=new Projekt();leer.Normal();return leer;
    }
    public void Speichern(string path){
        Normal();
        string dir=Path.GetDirectoryName(Path.GetFullPath(path));Directory.CreateDirectory(dir);
        string tmp=Path.Combine(dir,Guid.NewGuid().ToString("N")+".tmp");
        try{
            using(var o=File.Open(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))Ser.Serialize(o,this);
            if(File.Exists(path))File.Replace(tmp,path,path+".bak");else File.Move(tmp,path);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
 }
 internal class Sammlung {
    static readonly HashSet<string> Ext=new HashSet<string>(".jpg .jpeg .jpe .jfif .bmp .png .tif .tiff .gif .webp .heic .heif .avif".Split(' '),StringComparer.OrdinalIgnoreCase);
    public static bool Bild(string f){return Ext.Contains(Path.GetExtension(f));}
    public readonly List<string> Fotos=new List<string>();
    public readonly HashSet<string> Namen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    public int Fehler;
    public static Sammlung Lesen(Projekt p,CancellationToken cancel){
        var s=new Sammlung();var ordner=new Queue<string>();
        var besuche=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var aus=new HashSet<string>(p.Aus,StringComparer.OrdinalIgnoreCase);
        Action<string> add=delegate(string path){path=Foto.NormalPfad(path);if(Bild(path)&&!aus.Contains(path)&&s.Namen.Add(path))s.Fotos.Add(path);};
        foreach(string q in p.Quellen){
            cancel.ThrowIfCancellationRequested();
            try{
                var path=Path.GetFullPath(q);
                if(Directory.Exists(Foto.DateiPfad(path)))ordner.Enqueue(path);
                else if(File.Exists(Foto.DateiPfad(path))&&Bild(path))add(path);
                else s.Fehler++;
            }catch{s.Fehler++;}
        }
        while(ordner.Count>0){
            string d=ordner.Dequeue();
            if(!besuche.Add(d.TrimEnd('\\')))continue;
            try{
                foreach(var f in new DirectoryInfo(Foto.DateiPfad(d)).EnumerateFileSystemInfos()){
                    cancel.ThrowIfCancellationRequested();
                    if((f.Attributes&(FileAttributes.System|FileAttributes.Hidden))!=0)continue;
                    if(f is DirectoryInfo){if(p.Unterordner && (f.Attributes&FileAttributes.ReparsePoint)==0)ordner.Enqueue(Foto.NormalPfad(f.FullName));}
                    else add(f.FullName);
                }
            }catch(OperationCanceledException){throw;}catch{s.Fehler++;}
        }
        s.Fotos.Sort(StringComparer.CurrentCultureIgnoreCase);
        return s;
    }
 }
 internal class Bilder {
    public Sammlung Quelle;
    public bool Zufall;
    readonly Random rand=new Random();
    readonly List<string> stapel=new List<string>(); int pos;
    readonly HashSet<string> defekt=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string,BitmapSource> cache=new Dictionary<string,BitmapSource>(StringComparer.OrdinalIgnoreCase);
    readonly Queue<string> keys=new Queue<string>();
    readonly SemaphoreSlim limit=new SemaphoreSlim(2);
    public int Fehler{get{return defekt.Count;}}
    public Bilder(Sammlung quelle,bool mix){Quelle=quelle;Zufall=mix;}
    public void Neustart(){stapel.Clear();pos=0;}
    string Weiter(){
        if(pos>=stapel.Count){
            stapel.Clear();stapel.AddRange(Quelle.Fotos);pos=0;
            if(Zufall)for(int i=stapel.Count-1;i>0;i--){int j=rand.Next(i+1);var v=stapel[i];stapel[i]=stapel[j];stapel[j]=v;}
        }
        return stapel[pos++];
    }
    public async Task<BitmapSource> Lade(string f,int size,CancellationToken token){
        if(String.IsNullOrEmpty(f))return null;
        token.ThrowIfCancellationRequested();
        string key=size+"|"+f; BitmapSource b;
        if(cache.TryGetValue(key,out b))return b;
        await limit.WaitAsync(token);
        try{
            if(cache.TryGetValue(key,out b))return b;
            var foto=await Task.Run(()=>Foto.Laden(f,size),token);
            token.ThrowIfCancellationRequested();
            if(foto==null)return null;
            if(!cache.ContainsKey(key)){
                int max=size>2200?3:12;
                while(keys.Count>=max)cache.Remove(keys.Dequeue());
                cache[key]=foto.Bild;keys.Enqueue(key);
            }
            return foto.Bild;
        }finally{limit.Release();}
    }
    // Nur beim Einrichten werden gewählte Startbilder vorgezogen. Der nächste Wechsel füllt jedes Feld neu.
    public async Task<Ansicht> Folge(Szene sz, bool start, Ansicht vorher, int kante,CancellationToken token){
        var s=sz.Kopie();var bilder=new List<BitmapSource>();var platz=new List<Ausschnitt>();
        int anzahl=Math.Min(Quelle.Fotos.Count,s.Anzahl);
        var used=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for(int i=0;i<anzahl;i++){
            string wunsch=start?s.Bilder[i].Pfad:"";
            int versuche=0;
            while(versuche++<Quelle.Fotos.Count*2+2){
                token.ThrowIfCancellationRequested();
                bool fest=versuche==1&&!String.IsNullOrEmpty(wunsch)&&Quelle.Namen.Contains(wunsch);
                string f=fest?wunsch:Weiter();
                if(used.Contains(f)||defekt.Contains(f))continue;
                if(!fest && versuche<=Quelle.Fotos.Count && vorher!=null && Quelle.Fotos.Count-defekt.Count>anzahl && vorher.S.Bilder[i].Pfad==f)continue;
                int size=(i>0&&anzahl==3)?Math.Max(640,kante*2/3):kante;
                var img=await Lade(f,size,token);
                if(img==null){defekt.Add(f);continue;}
                used.Add(f);bilder.Add(img);platz.Add(fest?s.Bilder[i]:new Ausschnitt{Pfad=f});break;
            }
        }
        for(int i=0;i<3;i++)s.Bilder[i]=i<platz.Count?platz[i]:new Ausschnitt();
        return new Ansicht(s,bilder.ToArray());
    }
 }
 internal class Ansicht {
    public Szene S;public BitmapSource[] Fotos;
    public Ansicht(Szene s,BitmapSource[] fotos){S=s;Fotos=fotos;}
    public Ansicht Kopie(){return new Ansicht(S.Kopie(),Fotos.ToArray());}
 }
}
