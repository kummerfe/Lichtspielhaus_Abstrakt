using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media.Imaging;

namespace Lichtspielhaus {
 internal class Sammlung {
    public static bool Bild(string f){return Quelle.Bildformat(f);}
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

 // Gemeinsamer Kern aus 0.9.4. Nur die bereits geprüften Projektpfade zulassen,
 // auch bei leerer Sammlung. Index, Verlauf und Miniaturen bleiben im Arbeitsspeicher.
 internal partial class Quelle {
    internal static bool Bildformat(string path){return Formate.Contains(Path.GetExtension(path));}
    internal Foto Miniatur(string path,int kante){
        try{return Miniatur09(path,kante,56);}
        catch(Exception){return Foto.Laden(path,kante);}
    }
    internal void AuswahlStart(Sammlung sammlung,bool mischen){
        opt.Mischen=mischen;opt.Film.Gesichter=false;
        Vorschau=false;CacheFreigabe=false;opt.Speicher.Merkmale=false;opt.Speicher.Index=false;
        opt.Regisseur.Voraus=4;opt.Regisseur.RAM=128;
        liste.AddRange(sammlung.Fotos);Mischen();
        if(opt.Gruppe!=null&&Monitor!=1&&liste.Count>1){
            // Der Nebenmonitor beginnt auch bei alphabetischer Reihenfolge versetzt.
            int versatz=(Monitor-1)*Math.Max(1,liste.Count/Monitor);
            position=versatz%liste.Count;
        }
        gesehen=new HashSet<string>();
    }
    internal int Lesefehler{get{return defekt.Count;}}
    static int Zielkante(int kante,int n,int i){
        if(n==1)return kante;
        // Für das Hauptfoto und größere Rahmen mehr Auflösung vorsehen.
        double faktor=i==0?(n<=3?1:.75):Math.Min(.8,1.25/Math.Sqrt(n));
        return Math.Min(kante,Math.Max(480,(int)Math.Ceiling(kante*faktor)));
    }
    internal Ansicht Zusammenstellen(Sammlung sammlung,Quelle gross,Szene sz,bool start,string[] vorher,int kante,CancellationToken token){
        opt.Galerie=sz.Vorlage==null?new Galerie{Farbwahl=0,Doppel=false,Qualitaet=false,Aufloesung=false}:sz.Vorlage.Galerie.Kopie();
        opt.Film.Trennen=sz.Vorlage==null||sz.Vorlage.Film.Trennen;
        opt.Film.Farbe=sz.Vorlage==null||sz.Vorlage.Film.Farbe;
        // Kandidat nutzt einen nach Pixelzahl und Anzahl begrenzten Puffer.
        // Bei einer geänderten Gesichtserkennung keine früheren Ergebnisse verwenden.
        bool gesichter=sz.Gesichter&&Analyse.WindowsStatus>=0;
        if(gross.opt.Film.Gesichter!=gesichter)gross.puffer.Clear();
        gross.opt.Film.Gesichter=gesichter;
        gross.opt.Regisseur.Voraus=4;gross.opt.Regisseur.RAM=384;
        int n=Math.Min(sz.Anzahl,liste.Count-defekt.Count);
        if(!start&&sz.Dynamisch&&sz.Minimum<n)n=Zufall.Next(sz.Minimum,n+1);
        var fotos=new Foto[start?sz.Anzahl:n];
        var belegt=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var da=new List<Foto>();
        // Erst alle gültigen Startfotos reservieren. Ein leeres Feld davor darf
        // einem festen Foto weder den Platz noch seinen Ausschnitt wegnehmen.
        if(start)for(int i=0;i<fotos.Length&&da.Count<n;i++){
            token.ThrowIfCancellationRequested();
            string path=sz.Bilder[i].Pfad;
            if(!sammlung.Namen.Contains(path)||defekt.Contains(path)||belegt.Contains(path))continue;
            var f=gross.Kandidat(path,Zielkante(kante,n,i));
            if(f==null){defekt.Add(path);continue;}
            f.Nummer=liste.FindIndex(p=>String.Equals(p,path,StringComparison.OrdinalIgnoreCase))+1;f.Gesamt=liste.Count;
            fotos[i]=f;belegt.Add(path);da.Add(f);Benutzt(f);
            if(opt.Gruppe!=null)opt.Gruppe.Wahl(Monitor,path);
        }
        for(int i=0;i<n&&da.Count<n;i++){
            if(fotos[i]!=null)continue;
            while(belegt.Count+defekt.Count<liste.Count){
                token.ThrowIfCancellationRequested();
                string alt=i<vorher.Length?vorher[i]:null;
                bool meiden=alt!=null&&liste.Count-defekt.Count>n&&belegt.Add(alt);
                // Die Farb- und Ähnlichkeitsauswahl prüft kleine Kandidaten.
                // Erst das ausgesuchte Bild groß laden und ggf. Gesichter suchen.
                int probe=Math.Min(kante,288);
                // Bei unabhängiger Wiedergabe bereits sichtbare Motive anderer Monitore meiden.
                var gesperrt=belegt;
                if(opt.Gruppe!=null){
                    gesperrt=new HashSet<string>(belegt,StringComparer.OrdinalIgnoreCase);
                    foreach(var pfad in liste.Skip(position).Concat(liste.Take(position)).Take(32))
                        if(opt.Gruppe.Belegt(Monitor,pfad))gesperrt.Add(pfad);
                }
                var kandidat=KinoBild(probe,da,gesperrt);
                if(kandidat==null&&gesperrt!=belegt)kandidat=KinoBild(probe,da,belegt);
                if(meiden){
                    belegt.Remove(alt);
                    if(kandidat==null)kandidat=KinoBild(probe,da,belegt);
                }
                token.ThrowIfCancellationRequested();
                if(kandidat==null)break;
                string path=kandidat.Name;
                var f=gross.Kandidat(path,Zielkante(kante,n,i));
                if(f==null){defekt.Add(path);continue;}
                f.Nummer=kandidat.Nummer;f.Gesamt=kandidat.Gesamt;
                fotos[i]=f;belegt.Add(path);da.Add(f);
                sz.Bilder[i]=sz.Bilder[i].NeuesFoto(path);
                break;
            }
        }
        token.ThrowIfCancellationRequested();
        // Bei Lesefehlern Lücken schließen. Verdeckte Slots für spätere
        // Layoutänderungen und deren Kameraeinstellungen bleiben erhalten.
        int platz=0;
        for(int i=0;i<fotos.Length;i++)if(fotos[i]!=null){
            if(platz!=i){
                var temp=sz.Bilder[platz];sz.Bilder[platz]=sz.Bilder[i];sz.Bilder[i]=temp;
                fotos[platz]=fotos[i];
            }
            platz++;
        }
        Array.Resize(ref fotos,platz);
        return new Ansicht(sz,fotos.Select(f=>f.Bild).ToArray(),fotos.Select(f=>f.Info).ToArray(),fotos);
    }
 }

 internal partial class Bilder {
    public readonly Sammlung Quelle;
    public bool Zufall;
    readonly Quelle mini=new Quelle(new Optionen(),0),gross=new Quelle(new Optionen(),0);
    readonly SemaphoreSlim limit=new SemaphoreSlim(2),auswahl=new SemaphoreSlim(1);
    Quelle regie;
    int neustart=1;
    bool gemischt;
    readonly Abgleich abgleich;
    readonly int monitor;
    public int Fehler{get;private set;}
    public Bilder(Sammlung quelle,bool mix,Abgleich gruppe=null,int nr=1){
        Quelle=quelle;Zufall=mix;abgleich=gruppe;monitor=nr;
    }
    public void Neustart(){Interlocked.Exchange(ref neustart,1);}
    public async Task<Foto> LadeFoto(string f,int size,CancellationToken token){
        if(String.IsNullOrEmpty(f))return null;
        await limit.WaitAsync(token);
        try{
            var foto=await Task.Run(()=>size<=320?mini.Miniatur(f,size):Foto.Laden(f,size),token);
            token.ThrowIfCancellationRequested();
            if(foto!=null&&size>320){
                foto.Nummer=Quelle.Fotos.IndexOf(f)+1;foto.Gesamt=Quelle.Fotos.Count;
            }
            return foto;
        }finally{limit.Release();}
    }
    public async Task<BitmapSource> Lade(string f,int size,CancellationToken token){
        var foto=await LadeFoto(f,size,token);
        return foto==null?null:foto.Bild;
    }
    internal async Task<Inhalt> AnalyseFuer(string path,BitmapSource bild,bool gesichter,CancellationToken token){
        if(bild==null)return null;
        await limit.WaitAsync(token);
        try{
            var f=new Foto{Name=path,Bild=bild};
            var info=await Task.Run(()=>Analyse.Pruefen(f,gesichter&&Analyse.WindowsStatus>=0),token);
            token.ThrowIfCancellationRequested();return info;
        }finally{limit.Release();}
    }
    public async Task<Ansicht> Folge(Szene sz,bool start,Ansicht vorher,int kante,CancellationToken token){
        var s=sz.Kopie();
        string[] alt=vorher==null?new string[0]:vorher.S.Bilder.Take(vorher.Fotos.Length).Select(a=>a.Pfad).ToArray();
        bool mischen=Zufall;
        await auswahl.WaitAsync(token);
        try{
            return await Task.Run(delegate{
                if(Interlocked.Exchange(ref neustart,0)!=0||regie==null||gemischt!=mischen){
                    regie=new Quelle(new Optionen{Gruppe=abgleich,Reise=0},Guid.NewGuid().GetHashCode()){Monitor=monitor};
                    regie.AuswahlStart(Quelle,mischen);gemischt=mischen;
                }
                regie.Stop=false;
                using(token.Register(()=>regie.Stop=true)){
                    var a=regie.Zusammenstellen(Quelle,gross,s,start,alt,kante,token);
                    Fehler=regie.Lesefehler;return a;
                }
            },token);
        }finally{auswahl.Release();}
    }
 }
 internal class Ansicht {
    internal CollagenSchritt Schritt;
    public Szene S;
    public BitmapSource[] Fotos;
    internal Inhalt[] Infos;
    internal Foto[] Originale;
    public Ansicht(Szene s,BitmapSource[] fotos,Inhalt[] infos=null,Foto[] originale=null){
        S=s;Fotos=fotos;Infos=infos??new Inhalt[fotos.Length];
        Originale=originale??fotos.Select((b,i)=>new Foto{Name=s.Bilder[i].Pfad,Bild=b,Info=Infos[i]}).ToArray();
    }
    public Ansicht Kopie(){return new Ansicht(S.Kopie(),Fotos.ToArray(),Infos.ToArray(),Originale.ToArray());}
 }
}
