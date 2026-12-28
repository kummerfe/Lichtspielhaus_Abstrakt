using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Lichtspielhaus {
 internal sealed class Filmszene09 {
    internal int Art;
    internal readonly List<Foto> Bilder=new List<Foto>();
    internal Foto Leitbild;
    internal string Titel="";
    internal bool Intro;
    internal BitmapSource[] Luma;
    internal int Gesamt;
 }
 internal sealed class Sichtzeit09 {
    internal Foto Foto;
    internal double Sekunden, Gewicht;
    internal bool Vollbild, Collage;
 }
 internal sealed class Spielverlauf09 {
    sealed class Eintrag {
        internal long Zuletzt,Vollbild,Collage;
        internal int Auftritte;
        internal double Sekunden,Gewicht;
    }
    static readonly object schreiben=new object();
    static readonly object gemeinsameSperre=new object();
    static readonly Dictionary<string,WeakReference> gemeinsame=new Dictionary<string,WeakReference>(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<string,Eintrag> bilder=new Dictionary<string,Eintrag>(StringComparer.Ordinal);
    readonly Queue<string> kombinationen=new Queue<string>();
    readonly HashSet<string> runde=new HashSet<string>();
    readonly object datenSperre=new object();
    readonly string pfad;
    DateTime naechsteVerdichtung=DateTime.UtcNow;
    static readonly CultureInfo invariant=CultureInfo.InvariantCulture;
    internal Spielverlauf09(string datei){
        pfad=datei;
        if(pfad==null)return;
        try{lock(schreiben)if(File.Exists(pfad))foreach(string zeile in File.ReadLines(pfad))Einlesen(zeile);}catch(IOException){}catch(UnauthorizedAccessException){}
    }
    internal static Spielverlauf09 Oeffnen(string pfad){
        if(pfad==null)return new Spielverlauf09(null);
        lock(gemeinsameSperre){
            WeakReference r;Spielverlauf09 v;
            if(gemeinsame.TryGetValue(pfad,out r)&&(v=r.Target as Spielverlauf09)!=null)return v;
            v=new Spielverlauf09(pfad);gemeinsame[pfad]=new WeakReference(v);return v;
        }
    }
    void Einlesen(string zeile){
        var s=zeile.Split('\t');long zeit;double sek,gew;
        if(s.Length==1&&s[0]=="Rotation"){runde.Clear();return;}
        if(s.Length==2&&s[0]=="K"){
            kombinationen.Enqueue(s[1]);while(kombinationen.Count>64)kombinationen.Dequeue();return;
        }
        if(s.Length==9&&s[0]=="S"){
            long voll,collage;int anzahl;
            if(Int64.TryParse(s[2],out zeit)&&Int64.TryParse(s[3],out voll)&&Int64.TryParse(s[4],out collage)&&Int32.TryParse(s[5],out anzahl)
                &&Double.TryParse(s[6],NumberStyles.Float,invariant,out sek)&&Double.TryParse(s[7],NumberStyles.Float,invariant,out gew)){
                bilder[s[1]]=new Eintrag{Zuletzt=zeit,Vollbild=voll,Collage=collage,Auftritte=anzahl,Sekunden=sek,Gewicht=gew};
                if(s[8]=="1")runde.Add(s[1]);
            }
            return;
        }
        if(s.Length!=6||!Int64.TryParse(s[1],out zeit)||!Double.TryParse(s[2],NumberStyles.Float,invariant,out sek)||!Double.TryParse(s[3],NumberStyles.Float,invariant,out gew))return;
        Eintrag e;if(!bilder.TryGetValue(s[0],out e))bilder[s[0]]=e=new Eintrag();
        e.Zuletzt=Math.Max(zeit,e.Zuletzt);e.Auftritte++;e.Sekunden+=sek;e.Gewicht+=gew;
        if(s[4]=="1")e.Vollbild=Math.Max(zeit,e.Vollbild);
        if(s[5]=="1")e.Collage=Math.Max(zeit,e.Collage);
        runde.Add(s[0]);
    }
    internal bool InRunde(string id){lock(datenSperre)return runde.Contains(id);}
    internal bool Kombination(string id){lock(datenSperre)return kombinationen.Contains(id);}
    internal bool Sperrt(string id,int regel,bool voll,long jetzt){
        lock(datenSperre){
            Eintrag e;if(regel==0||!bilder.TryGetValue(id,out e))return false;
            if(regel==3)return voll&&jetzt-e.Vollbild<TimeSpan.TicksPerDay*7;
            return jetzt-e.Zuletzt<(regel==1?TimeSpan.TicksPerMinute*30:TimeSpan.TicksPerDay);
        }
    }
    internal double Wert(string id,bool selten,long jetzt,bool voll){
        lock(datenSperre){
            Eintrag e;if(!bilder.TryGetValue(id,out e))return 0;
            double alter=Math.Max(0,(jetzt-e.Zuletzt)/(double)TimeSpan.TicksPerMinute);
            long bezug=voll?e.Vollbild:e.Collage;
            double zuletzt=bezug==0?0:1/(1+Math.Max(0,(jetzt-bezug)/(double)TimeSpan.TicksPerMinute)/20);
            return Math.Min(5,e.Gewicht/24)/(1+alter/18)+zuletzt+(selten?.22*Math.Log(1+e.Auftritte)+.1*Math.Log(1+e.Sekunden/30):0);
        }
    }
    internal void RotationNeu(){Schreiben(new[]{"Rotation"});}
    internal void Merken(IEnumerable<Sichtzeit09> bilder,string kombination,Func<string,string> id){
        var jetzt=DateTime.UtcNow.Ticks.ToString(invariant);
        var zeilen=bilder.Where(b=>b.Sekunden>=.25).Select(b=>String.Join("\t",new[]{id(b.Foto.Name),jetzt,
            b.Sekunden.ToString("0.00",invariant),b.Gewicht.ToString("0.00",invariant),b.Vollbild?"1":"0",b.Collage?"1":"0"})).ToList();
        if(kombination!=null&&zeilen.Count>1)zeilen.Add("K\t"+kombination);
        Schreiben(zeilen);
    }
    void Schreiben(IEnumerable<string> zeilen){
        lock(datenSperre){
            foreach(var zeile in zeilen)Einlesen(zeile);
            if(pfad==null)return;
            try{lock(schreiben){
                Directory.CreateDirectory(Path.GetDirectoryName(pfad));File.AppendAllLines(pfad,zeilen);
                if(DateTime.UtcNow>=naechsteVerdichtung){
                    naechsteVerdichtung=DateTime.UtcNow.AddHours(12);
                    if(new FileInfo(pfad).Length>32*1024*1024)Verdichten();
                }
            }}catch(IOException){}catch(UnauthorizedAccessException){}
        }
    }
    void Verdichten(){
        string tmp=pfad+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            var gesamt=bilder.Select(p=>String.Join("\t",new[]{"S",p.Key,p.Value.Zuletzt.ToString(invariant),p.Value.Vollbild.ToString(invariant),
                p.Value.Collage.ToString(invariant),p.Value.Auftritte.ToString(invariant),p.Value.Sekunden.ToString("0.00",invariant),
                p.Value.Gewicht.ToString("0.00",invariant),runde.Contains(p.Key)?"1":"0"}));
            File.WriteAllLines(tmp,gesamt.Concat(kombinationen.Select(k=>"K\t"+k)));File.Replace(tmp,pfad,null);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
 }
 internal partial class Quelle {
    Spielverlauf09 filmverlauf;
    readonly Dictionary<string,Foto> rastermini=new Dictionary<string,Foto>(StringComparer.OrdinalIgnoreCase);
    readonly Queue<string> miniReihe=new Queue<string>();
    string Kombination09(IEnumerable<Foto> fotos){return Kennung(String.Join("|",fotos.Select(x=>Id(x.Name)).OrderBy(x=>x,StringComparer.Ordinal)));}
    Spielverlauf09 Verlauf09(){
        if(filmverlauf==null){
            string sammlung=Kennung(String.Join("|",opt.Ordner.OrderBy(x=>x,StringComparer.OrdinalIgnoreCase))+"|"+opt.Unterordner);
            filmverlauf=Spielverlauf09.Oeffnen(opt.Echt&&opt.Film.Historie?Path.Combine(Basis,"Wiedergabe-"+sammlung+".tsv"):null);
        }
        return filmverlauf;
    }
    internal void FilmGezeigt(List<Sichtzeit09> daten,bool collage){
        if(daten==null||daten.Count==0)return;
        Verlauf09().Merken(daten,collage?Kombination09(daten.Where(x=>x.Collage).OrderByDescending(x=>x.Gewicht).Take(12).Select(x=>x.Foto)):null,Id);
    }
    Foto Miniatur09(string pfad,int kante,int hoechst){
        string key=kante.ToString(CultureInfo.InvariantCulture)+"|"+pfad;
        Foto f;lock(rastermini)if(rastermini.TryGetValue(key,out f))return f;
        f=MosaikDatei(pfad,kante);
        if(f==null)return null;
        Filmregie09.Mittel(f);
        lock(rastermini){
            if(rastermini.ContainsKey(key))return rastermini[key];
            while(miniReihe.Count>=hoechst)rastermini.Remove(miniReihe.Dequeue());
            rastermini.Add(key,f);miniReihe.Enqueue(key);return f;
        }
    }
    Foto MosaikDatei(string pfad,int kante){
        if(!opt.Film.Cache)return Foto.Laden(pfad,kante,opt.Regisseur.ICC);
        try{
            var original=new FileInfo(Foto.DateiPfad(pfad));
            string id=Kennung(pfad+"|"+original.Length+"|"+original.LastWriteTimeUtc.Ticks+"|"+kante+"|"+opt.Regisseur.ICC);
            string ziel=Path.Combine(CacheOrdner,"Mosaik-"+id+".jpg");
            var fertig=File.Exists(ziel)?Foto.Laden(ziel,kante):null;
            if(fertig!=null){fertig.Name=pfad;return fertig;}
            var foto=Foto.Laden(pfad,kante,opt.Regisseur.ICC);
            if(foto==null)return null;
            var jpeg=new JpegBitmapEncoder{QualityLevel=87};jpeg.Frames.Add(BitmapFrame.Create(foto.Bild));
            lock(schreiben){
                Directory.CreateDirectory(CacheOrdner);
                string tmp=ziel+"."+Guid.NewGuid().ToString("N")+".tmp";
                try{
                    using(var datei=File.Open(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))jpeg.Save(datei);
                    if(File.Exists(ziel))File.Replace(tmp,ziel,null);else File.Move(tmp,ziel);
                    Begrenzen();
                }finally{if(File.Exists(tmp))File.Delete(tmp);}
            }
            return foto;
        }catch(IOException){}catch(UnauthorizedAccessException){}catch(NotSupportedException){}
        return Foto.Laden(pfad,kante,opt.Regisseur.ICC);
    }
    void MosaikLaden09(List<string> pfade,int n,int kante,Filmszene09 szene,bool sparsam){
        int parallel=sparsam||pfade.Any(p=>p.StartsWith("\\\\",StringComparison.Ordinal))?2:Math.Min(4,Environment.ProcessorCount);
        var optionen=new ParallelOptions{MaxDegreeOfParallelism=parallel};
        for(int i=0;i<pfade.Count&&szene.Bilder.Count<n&&!Stop;){
            int anzahl=Math.Min(Math.Min(20,n-szene.Bilder.Count),pfade.Count-i);
            var fotos=new Foto[anzahl];int beginn=i;
            Parallel.For(0,anzahl,optionen,j=>{if(!Stop)fotos[j]=Miniatur09(pfade[beginn+j],kante,n);});
            foreach(var f in fotos)if(f!=null){f.Gesamt=liste.Count;f.Nummer=szene.Bilder.Count+1;szene.Bilder.Add(f);}
            i+=anzahl;
        }
    }
    internal Filmszene09 FilmLaden(int art,int kante,Foto vorbild,bool klein,bool sparsam){
        if(!eingelesen)Einlesen();else Nachladen();Synchronisieren();
        var ergebnis=new Filmszene09{Art=Math.Max(0,art),Intro=art<0,Gesamt=liste.Count};
        if(liste.Count==0)return ergebnis;
        var k=opt.Kino09;var verlauf=Verlauf09();
        long jetzt=DateTime.UtcNow.Ticks;
        bool voll=art==3||art==4;
        int n=art==2?k.Miniaturen:art==1?Math.Max(18,opt.Regisseur.Anzahl):art==5?32:art==0?Math.Max(7,opt.Maximum):art<0||art==3&&opt.Einpassen==0?5:1;
        if(sparsam)n=Math.Min(n,art==2?120:art==1?24:n);
        n=Math.Min(n,liste.Count);
        int budget=Math.Min(opt.Regisseur.RAM/3,k.TexturMB/4);
        int dekodieren=art==2?Galerie.Max((int)Math.Sqrt(budget*1048576.0/Math.Max(1,n)/4),64,sparsam?112:168):
            Math.Max(280,Math.Min(kante,(int)Math.Sqrt(budget*1048576.0/Math.Max(1,n)/4)));
        if(voll&&n==1)dekodieren=kante;
        int probe=Math.Min(liste.Count,Math.Max(art==5?110:52,n*3));
        var kandidaten=new List<string>();
        for(int i=0;i<probe;i++)kandidaten.Add(liste[(position+i)%liste.Count]);
        if(k.Wiederholung>0&&probe<liste.Count){
            int frei=kandidaten.Count(p=>!verlauf.Sperrt(Id(p),k.Wiederholung,voll,jetzt));
            for(int i=probe;i<liste.Count&&frei<n&&!Stop;i++){
                string p=liste[(position+i)%liste.Count];
                if(!verlauf.Sperrt(Id(p),k.Wiederholung,voll,jetzt)){kandidaten.Add(p);frei++;}
            }
        }
        position=(position+probe)%liste.Count;
        if(k.Rotation&&kandidaten.All(p=>verlauf.InRunde(Id(p)))){
            var neu=liste.Where(p=>!verlauf.InRunde(Id(p))).Take(probe).ToList();
            if(neu.Count==0)verlauf.RotationNeu();else kandidaten.InsertRange(0,neu);
        }
        if(k.Unterordner){
            var gruppen=kandidaten.GroupBy(p=>Path.GetDirectoryName(p)??"",StringComparer.OrdinalIgnoreCase).Select(g=>g.ToList()).ToList();
            kandidaten=gruppen.SelectMany(g=>g.Select((p,i)=>new{Pfad=p,Index=i})).OrderBy(x=>x.Index).Select(x=>x.Pfad).ToList();
        }
        var namen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var ordner=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
        var signaturen=new List<Inhalt>();
        var nachScore=kandidaten.Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(p=>verlauf.Sperrt(Id(p),k.Wiederholung,voll,jetzt))
            .ThenBy(p=>k.Rotation&&verlauf.InRunde(Id(p)))
            .ThenBy(p=>k.Unterordner?0:verlauf.Wert(Id(p),k.Seltene,jetzt,voll)).ToList();
        if(art==2)MosaikLaden09(nachScore,n,dekodieren,ergebnis,sparsam);
        if(art==5){
            ergebnis.Bilder.AddRange(Geschichte09(nachScore,dekodieren,k,ergebnis,n));
            if(ergebnis.Bilder.Count>0)ergebnis.Leitbild=ergebnis.Bilder[0];
            else ergebnis.Art=0;
        }
        if(ergebnis.Bilder.Count==0){
            foreach(string p in nachScore.Where(p=>vorbild==null||!String.Equals(vorbild.Name,p,StringComparison.OrdinalIgnoreCase))
                .Concat(nachScore.Where(p=>vorbild!=null&&String.Equals(vorbild.Name,p,StringComparison.OrdinalIgnoreCase)))){
                if(Stop||ergebnis.Bilder.Count>=n)break;
                if(!namen.Add(p))continue;
                var f=art==2?Miniatur09(p,dekodieren,k.Miniaturen):Foto.Laden(p,dekodieren,opt.Regisseur.ICC);
                if(f==null)continue;
                f.Gesamt=liste.Count;f.Nummer=ergebnis.Bilder.Count+1;
                if(art!=2){
                    f.Info=Analyse.Pruefen(f,opt.Film.Gesichter&&(ergebnis.Bilder.Count==0));
                    if(opt.Film.Trennen&&nachScore.Count>n+4&&ergebnis.Bilder.Count>0&&signaturen.Any(i=>i.Aehnlich(f.Info)))continue;
                    signaturen.Add(f.Info);
                }
                ergebnis.Bilder.Add(f);
            }
            if(ergebnis.Bilder.Count>1&&art==0&&k.Kombinationen&&verlauf.Kombination(Kombination09(ergebnis.Bilder))){
                foreach(string p in nachScore.Where(p=>!namen.Contains(p)).Take(12)){
                    var f=Foto.Laden(p,dekodieren,opt.Regisseur.ICC);
                    if(f==null)continue;
                    f.Info=Analyse.Pruefen(f,false);f.Gesamt=liste.Count;
                    ergebnis.Bilder[ergebnis.Bilder.Count-1]=f;break;
                }
            }
        }
        if(ergebnis.Bilder.Count==0)return ergebnis;
        if(ergebnis.Leitbild==null){
            var f=ergebnis.Bilder[0];
            ergebnis.Leitbild=(art==2||voll&&n>1)?Foto.Laden(f.Name,kante,opt.Regisseur.ICC)??f:f;
            ergebnis.Leitbild.Gesamt=liste.Count;
            ergebnis.Leitbild.Info=ergebnis.Leitbild.Info??Analyse.Pruefen(ergebnis.Leitbild,opt.Film.Gesichter);
        }
        if(ergebnis.Art==4&&k.Tiefenwirkung&&k.Tiefenstaerke>0&&!klein&&!Stop)Tiefenbild09.Vorbereiten(ergebnis.Leitbild);
        if((k.Uebergang==1||k.Uebergang==8)&&!Stop)ergebnis.Luma=Filmregie09.LumaMasken(ergebnis.Leitbild);
        return ergebnis;
    }
    IEnumerable<Foto> Geschichte09(List<string> kandidaten,int kante,Kinoprogramm k,Filmszene09 szene,int n){
        var fotos=new List<Foto>();
        foreach(string p in kandidaten){
            if(Stop)break;
            var f=Foto.Laden(p,Math.Min(kante,920),opt.Regisseur.ICC);
            if(f==null)continue;
            f.Info=Analyse.Pruefen(f,false);f.Gesamt=liste.Count;f.Nummer=fotos.Count+1;fotos.Add(f);
        }
        string titel;
        var gruppe=Geschichten09.Waehlen(fotos,k.Geschichte,DateTime.Today,out titel,k.GeschichtenOrt,k.GeschichtenJahr);
        szene.Titel=titel;
        return gruppe.Take(n);
    }
 }
 internal static class Geschichten09 {
    internal static List<Foto> Waehlen(List<Foto> fotos,int art,DateTime heute,out string titel,string ortFilter="",string jahrFilter=""){
        var zeit=fotos.Where(f=>f.Aufnahme!=DateTime.MinValue).ToList();
        List<Foto> gruppe;
        if(art==0)art=fotos.Count(f=>f.Ort.Length>0)>=3?1:zeit.Count>=3?3:4;
        titel=Kinoprogramm.Geschichten[art];
        if(art==1){
            var ort=fotos.Where(f=>f.Ort.Length>0&&(ortFilter.Length==0||f.Ort.IndexOf(ortFilter,StringComparison.CurrentCultureIgnoreCase)>=0)).GroupBy(f=>f.Ort,StringComparer.CurrentCultureIgnoreCase).OrderByDescending(g=>g.Count()).FirstOrDefault();
            gruppe=ort==null?new List<Foto>():ort.ToList();if(ort!=null)titel=ort.Key;
        }else if(art==2){
            var tag=heute.AddYears(-5);gruppe=zeit.Where(f=>Math.Abs((f.Aufnahme.Date-tag).TotalDays)<=7).OrderBy(f=>Math.Abs((f.Aufnahme.Date-tag).TotalDays)).ToList();
        }else if(art==3){
            int auswahl;Int32.TryParse(jahrFilter,out auswahl);
            var jahr=zeit.Where(f=>auswahl==0||auswahl==f.Aufnahme.Year).GroupBy(f=>f.Aufnahme.Year).OrderByDescending(g=>g.Count()).FirstOrDefault();
            gruppe=jahr==null?new List<Foto>():jahr.OrderByDescending(f=>f.Info.Wert).ToList();if(jahr!=null)titel=jahr.Key.ToString();
        }else if(art==8)gruppe=zeit.OrderBy(f=>f.Aufnahme).ToList();
        else{
            gruppe=fotos.Where(f=>Passt(f,art)).ToList();
        }
        if(gruppe.Count<2)return new List<Foto>();
        var jahre=gruppe.Where(f=>f.Aufnahme!=DateTime.MinValue).Select(f=>f.Aufnahme.Year).ToList();
        if(jahre.Count>0&&(art!=3))titel+="  ·  "+jahre.Min()+(jahre.Min()==jahre.Max()?"":"–"+jahre.Max());
        return gruppe;
    }
    static bool Passt(Foto f,int thema){
        string s=(Path.GetDirectoryName(f.Name)??"").ToLowerInvariant();var info=f.Info;
        if(thema==4)return s.Contains("natur")||s.Contains("landschaft")||f.Ratio>1.3&&info!=null&&info.Horizont!=.5;
        if(thema==5)return f.Ort.Length>0||s.Contains("architektur")||s.Contains("stadt");
        if(thema==6)return s.Contains("sonnenuntergang")||info!=null&&info.R>info.B*1.35&&info.R>info.G*1.16;
        return s.Contains("winter")||s.Contains("schnee")||f.Aufnahme!=DateTime.MinValue&&(f.Aufnahme.Month<=2||f.Aufnahme.Month==12);
    }
 }
}
