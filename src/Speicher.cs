using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Media;

namespace Lichtspielhaus{
 internal partial class Quelle{
    readonly Queue<string> chronik=new Queue<string>(),reihenfolge=new Queue<string>();
    readonly Queue<Inhalt> letzteSignaturen=new Queue<Inhalt>();
    readonly List<Foto> puffer=new List<Foto>();
    int Limit{get{return Galerie.Pausen[opt.Galerie.Pause];}}
    void Gemerkt(string id){
        if(!gesehen.Add(id))return;
        chronik.Enqueue(id);
        if(Limit>0)while(chronik.Count>Limit)gesehen.Remove(chronik.Dequeue());
    }
    void Benutzt(Foto f){
        if(genutzt.Add(f.Name))reihenfolge.Enqueue(f.Name);
        if(Limit>0)while(reihenfolge.Count>Limit)genutzt.Remove(reihenfolge.Dequeue());
        if(f.Info!=null)letzteSignaturen.Enqueue(new Inhalt{Hash=f.Info.Hash,R=f.Info.R,G=f.Info.G,B=f.Info.B});
        while(letzteSignaturen.Count>Math.Max(25,Limit))letzteSignaturen.Dequeue();
    }
    static bool Kopie(Inhalt a,Inhalt b){
        if(a==null||b==null||a.Abstand(b)>19)return false;
        int n=0;for(ulong d=a.Hash^b.Hash;d!=0;d&=d-1)n++;return n<=3;
    }
    internal double Farbwert(Inhalt v,List<Foto> neben){
        int art=opt.Galerie.Farbwahl;
#if ABSTRAKT
        // Übernommene Profile können noch die frühere Tageszeit-Auswahl enthalten.
        if(art==7)return 0;
#endif
        if(art==0)return 0;
        double r=v.R,g=v.G,b=v.B;
        double diff=neben.Where(f=>f.Info!=null).Select(f=>v.Abstand(f.Info)).DefaultIfEmpty().Average()/765;
        switch(art){
            case 1:return diff*1.35;
            case 2:return neben.Count==0?0:Math.Max(0,.62-diff);
            case 3:return Math.Max(0,.37+(b-r)/270);
            case 4:return Math.Max(0,.37+(r-b)/270);
            case 5:return (Math.Max(r,Math.Max(g,b))-Math.Min(r,Math.Min(g,b)))/180+diff*.4;
            case 6:
                double a=(reihenfolge.Count/9)*.74;
                return (Math.Abs(r-128-108*Math.Cos(a))+Math.Abs(g-128-108*Math.Cos(a-2.094))+Math.Abs(b-128-108*Math.Cos(a+2.094)))/600;
            default:
                int h=DateTime.Now.Hour;
                double hell=h>=22||h<6?64:h>17?125:175;
                return Math.Abs((r*.30+g*.59+b*.11)-hell)/225+(h>=17&&h<22?Math.Max(0,(b-r)/280):0);
        }
    }
    bool DarfIndex{get{return opt.Modus==5&&opt.Speicher.Index&&opt.Ordner.Count>0&&(opt.Echt||opt.Testpfad!=null||Vorschau);}}
    string IndexPfad{get{return Path.Combine(Basis,"Index",Kennung(String.Join("|",opt.Ordner)+"\n"+opt.Unterordner+"\n"+String.Join("|",opt.Ignoriert))+".lst");}}
    bool IndexLesen(){
        if(!DarfIndex)return false;
        try{
            lock(schreiben)if(File.Exists(IndexPfad)){
                var pfade=File.ReadLines(IndexPfad).Where(p=>opt.Ordner.Any(d=>Innerhalb(p,d))&&!opt.Ignoriert.Any(d=>Innerhalb(p,d))
                    &&!p.Contains(@"\..\")&&Formate.Contains(Path.GetExtension(p))).Distinct(StringComparer.OrdinalIgnoreCase);
                liste.AddRange(pfade);
            }
        }catch{liste.Clear();}
        return liste.Count>0;
    }
    void IndexSchreiben(){
        if(!DarfIndex||liste.Count==0||Stop)return;
        try{lock(schreiben){
            var p=IndexPfad;Directory.CreateDirectory(Path.GetDirectoryName(p));
            File.WriteAllLines(p+".tmp",liste.Distinct(StringComparer.OrdinalIgnoreCase));
            if(File.Exists(p))File.Replace(p+".tmp",p,null);else File.Move(p+".tmp",p);
            Begrenzen();
        }}catch{}
    }
    internal static FileInfo[] Eintraege(string basis){
        var ergebnis=new List<FileInfo>();
        foreach(string name in new[]{"Miniaturen","Index","Analyse"}){
            var dir=new DirectoryInfo(Path.Combine(basis,name));
            if(!dir.Exists||(dir.Attributes&FileAttributes.ReparsePoint)!=0)continue;
            var ext=name=="Miniaturen"?".jpg":name=="Index"?".lst":".bin";
            ergebnis.AddRange(dir.EnumerateFiles("*"+ext,SearchOption.TopDirectoryOnly).Where(f=>f.Extension==ext&&
                Path.GetFileNameWithoutExtension(f.Name).Length==32&&Path.GetFileNameWithoutExtension(f.Name).All(Uri.IsHexDigit)&&
                (f.Attributes&FileAttributes.ReparsePoint)==0));
        }
        return ergebnis.ToArray();
    }
    internal static long Groesse(string basis,bool loeschen){
        try{lock(schreiben){
            long bytes=0;
            foreach(var datei in Eintraege(basis)){
                if(loeschen)datei.Delete();else bytes+=datei.Length;
            }
            return bytes;
        }}catch{return -1;}
    }
    int seitPruefung;
    void Begrenzen(){
        if(seitPruefung++%12!=0)return;
        try{
            var files=Eintraege(Basis);long diff=files.Sum(f=>f.Length)-opt.Speicher.Grenze*1048576L;
            if(diff>0)foreach(var f in files.OrderBy(f=>f.LastWriteTimeUtc)){
                long n=f.Length;f.Delete();if((diff-=n)<=0)break;
            }
        }catch{}
    }
    // Only the small derived colour and contrast metrics are persisted. Face boxes stay in RAM.
    Inhalt Merkmale(Foto foto){
        string p=null;
        if(opt.Speicher.Merkmale&&(opt.Testpfad!=null||opt.Echt||Vorschau))try{
            var f=new FileInfo(Foto.DateiPfad(foto.Name));
            p=Path.Combine(Basis,"Analyse",Kennung(foto.Name+"|"+f.Length+"|"+f.LastWriteTimeUtc.Ticks)+".bin");
            if(File.Exists(p)){
                var a=new Inhalt();
                using(var sr=new BinaryReader(File.OpenRead(p))){
                    if(sr.ReadInt32()!=701)throw new InvalidDataException();
                    a.Hash=sr.ReadUInt64();a.R=sr.ReadDouble();a.G=sr.ReadDouble();a.B=sr.ReadDouble();
                    a.X=sr.ReadDouble();a.Y=sr.ReadDouble();a.Wert=sr.ReadDouble();a.Horizont=sr.ReadDouble();
                    if(!(a.Horizont>=0&&a.Horizont<=1))throw new InvalidDataException();
                    int anzahl=sr.ReadInt32();if(anzahl<0||anzahl>3)throw new InvalidDataException();
                    for(int i=0;i<anzahl;i++){
                        double x=sr.ReadDouble(),y=sr.ReadDouble();if(!(x>=0&&x<=1&&y>=0&&y<=1))throw new InvalidDataException();
                        a.Ziele.Add(new System.Windows.Point(x,y));
                    }
                    if(!(a.R>=0&&a.R<=255&&a.B>=0&&a.B<=255&&a.G>=0&&a.G<=255&&a.X>=0&&a.X<=1&&a.Y>=0&&a.Y<=1&&a.Wert>=0&&a.Wert<=1))throw new InvalidDataException();
                }
                Analyse.Ergaenzen(foto,a,opt.Film.Gesichter);return a;
            }
        }catch{}
        var neu=Analyse.Pruefen(foto,opt.Film.Gesichter);
        if(p!=null)try{lock(schreiben){
            Directory.CreateDirectory(Path.GetDirectoryName(p));
            using(var sw=new BinaryWriter(File.Create(p))){
                sw.Write(701);sw.Write(neu.Hash);sw.Write(neu.R);sw.Write(neu.G);sw.Write(neu.B);sw.Write(neu.X);sw.Write(neu.Y);sw.Write(neu.Wert);sw.Write(neu.Horizont);sw.Write(neu.Ziele.Count);foreach(var q in neu.Ziele){sw.Write(q.X);sw.Write(q.Y);}
            }
            Begrenzen();
        }}catch{}
        return neu;
    }
    internal void Vorausladen(int kante){
        if(Stop||Vorschau||opt.Modus!=5||liste.Count<2||opt.Regisseur.Voraus<=1)return;
        int n=(opt.Regisseur.Voraus-1)*Math.Min(6,opt.Maximum);
        for(int i=0;i<Math.Min(liste.Count,n*3)&&!Stop&&n>0;i++){
            string f=liste[(position+i)%liste.Count];
            if(defekt.Contains(f)||genutzt.Contains(f))continue;
            try{Kandidat(f,kante);}catch{}n--;
        }
    }
    Foto Kandidat(string pfad,int kante){
        var vorhanden=puffer.FirstOrDefault(b=>b.Name==pfad&&Math.Max(b.Bild.PixelWidth,b.Bild.PixelHeight)>=Math.Min(kante,b.Original));
        if(vorhanden!=null)return vorhanden;
        var f=LesenMitCache(pfad,kante);if(f==null)return null;
        f.Hochformat=opt.Regisseur.Hochformat;f.Info=Merkmale(f);f.Aufloesung=opt.Galerie.Aufloesung;
        puffer.Add(f);
        while(puffer.Count>1&&(puffer.Count>5*opt.Regisseur.Voraus||puffer.Sum(b=>(long)b.Bild.PixelWidth*b.Bild.PixelHeight)>opt.Regisseur.RAM*52428L))puffer.RemoveAt(0);
        return f;
    }
 }
}
