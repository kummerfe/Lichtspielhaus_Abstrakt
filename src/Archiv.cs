using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Windows.Media.Imaging;

namespace Lichtspielhaus {
 internal partial class Quelle {
    internal static bool Innerhalb(string pfad,string ordner){
        if(String.IsNullOrWhiteSpace(ordner))return false;
        string o=ordner.TrimEnd('\\');
        return pfad.Equals(o,StringComparison.OrdinalIgnoreCase)||pfad.StartsWith(o+"\\",StringComparison.OrdinalIgnoreCase);
    }
    internal static string Kennung(string text){
        using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(text.ToUpperInvariant())),0,16).Replace("-","");
    }
    string Basis {get{return opt.Testpfad??Path.GetDirectoryName(Optionen.Datei);}}
    string CacheOrdner {get{return Path.Combine(Basis,"Miniaturen");}}
    string Verlauf {get{return Path.Combine(Basis,"Verlauf-"+Kennung(String.Join("|",opt.Ordner.OrderBy(x=>x))+"|"+opt.Unterordner)+"-"+Monitor+".txt");}}
    internal int Monitor;
    internal volatile int Gefunden;
    internal bool Vorschau;
    static readonly object schreiben=new object();
    readonly HashSet<string> genutzt=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    readonly HashSet<string> defekt=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    readonly List<Inhalt> zuletztInfo=new List<Inhalt>();
    readonly Dictionary<string,string> ids=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
    HashSet<string> gesehen;
    DateTime scanAb=DateTime.UtcNow.AddSeconds(60);
    Task<List<string>> suche;
    int position;
    internal void Neustart(){eingelesen=false;defekt.Clear();liste.Clear();offen.Clear();position=0;scanAb=DateTime.UtcNow.AddSeconds(60);}
    internal void NeuSuchen(){scanAb=DateTime.MinValue;}
    void Synchronisieren(){
        if((opt.Film.Nachladen||suche!=null||scanAb==DateTime.MinValue)&&opt.Ordner.Count>0){
            if(suche!=null&&suche.IsCompleted){
                if(!suche.IsFaulted&&suche.Result.Count>0){
                    var neu=suche.Result;neu.Sort(StringComparer.OrdinalIgnoreCase);
                    if(opt.Mischen){
                        for(int i=neu.Count-1;i>0;i--){int j=Zufall.Next(i+1);string p=neu[i];neu[i]=neu[j];neu[j]=p;}
                    }
                    liste.Clear();liste.AddRange(neu);position=0;defekt.Clear();IndexSchreiben();
                }
                suche=null;scanAb=DateTime.UtcNow.AddSeconds(60);
            }
            if(suche==null&&DateTime.UtcNow>=scanAb)
                suche=Task.Run(()=>opt.Ordner.SelectMany(Lesen).Distinct(StringComparer.OrdinalIgnoreCase).ToList());
        }
        Gefunden=liste.Count;
        if(gesehen==null){
            gesehen=new HashSet<string>();
            if(opt.Echt&&opt.Film.Historie)try{lock(schreiben)if(File.Exists(Verlauf))foreach(var id in File.ReadLines(Verlauf))Gemerkt(id);}catch{}
        }
    }
    string Id(string path){
        lock(ids){
            string id;
            if(!ids.TryGetValue(path,out id))ids[path]=id=Kennung(path);
            return id;
        }
    }
    internal void Gezeigt(List<Foto> fotos){
        if(opt.Modus!=5||!opt.Echt||!opt.Film.Historie||gesehen==null)return;
        foreach(var f in fotos)Gemerkt(Id(f.Name));
        string pfad=Verlauf;var werte=chronik.ToArray();
        // Keep only hashes, never any picture or face data, in the playback log.
        lock(schreiben){
            try{
                Directory.CreateDirectory(Basis);
                string tmp=pfad+".tmp";
                File.WriteAllLines(tmp,werte);
                if(File.Exists(pfad))File.Replace(tmp,pfad,null);else File.Move(tmp,pfad);
            }catch{}
        }
    }
    Foto LesenMitCache(string path,int kante){
        if(opt.Schrift!=null&&opt.Schrift.Fotodaten||!opt.Film.Cache||!Vorschau||opt.Testpfad==null&&!opt.Echt&&!CacheFreigabe)return Foto.Laden(path,kante,opt.Regisseur.ICC);
        try{
            var datei=new FileInfo(Foto.DateiPfad(path));
            string key=Kennung(path+"|"+datei.Length+"|"+datei.LastWriteTimeUtc.Ticks);
            string p=Path.Combine(CacheOrdner,key+".jpg");
            var vorhanden=File.Exists(p)?Foto.Laden(p,kante):null;
            if(vorhanden!=null){vorhanden.Name=path;return vorhanden;}
            var f=Foto.Laden(path,880,opt.Regisseur.ICC);
            if(f==null)return null;
            lock(schreiben){
                Directory.CreateDirectory(CacheOrdner);
                if(!File.Exists(p)){
                    var jpeg=new JpegBitmapEncoder{QualityLevel=86};
                    jpeg.Frames.Add(BitmapFrame.Create(f.Bild));
                    using(var s=File.Open(p,FileMode.CreateNew,FileAccess.Write,FileShare.None))jpeg.Save(s);
                    Begrenzen();
                }
            }
            return f;
        }catch{return Foto.Laden(path,kante,opt.Regisseur.ICC);}
    }
    internal bool CacheFreigabe;
    string Wurzel(string p){
        string best="";
        foreach(string o in opt.Ordner)if(o.Length>best.Length&&Innerhalb(p,o))best=o;
        return best;
    }
    internal string Wunsch(){
        if(opt.Ordner.Count<2||!opt.Mischen||opt.Regeln.Count==0&&!opt.Galerie.Ausgleich)return "";
        var gewichte=opt.Ordner.Select(o=>opt.Regeln.FirstOrDefault(q=>String.Equals(q.Pfad,o,StringComparison.OrdinalIgnoreCase))).Select(q=>q==null?1:Math.Min(100,Math.Max(1,q.Anteil))).ToArray();
        if(opt.Galerie.Ausgleich){
            var anzahl=liste.GroupBy(Wurzel,StringComparer.OrdinalIgnoreCase).ToDictionary(g=>g.Key,g=>g.Count(),StringComparer.OrdinalIgnoreCase);
            for(int i=0;i<gewichte.Length;i++){
                int n;anzahl.TryGetValue(opt.Ordner[i],out n);
                gewichte[i]=(int)Math.Max(1,gewichte[i]*Math.Sqrt(Math.Min(n,100000)));
            }
        }
        int los=Zufall.Next(gewichte.Sum());
        for(int i=0;i<opt.Ordner.Count;i++){los-=gewichte[i];if(los<0)return opt.Ordner[i];}
        return "";
    }
    Foto KinoBild(int kante,List<Foto> da,HashSet<string> belegt){
        string bevorzugt=Wunsch();
        for(int runde=0;runde<2&&!Stop;runde++){
            Foto best=null;int bestPos=0;double score=Double.PositiveInfinity;int gelesen=0;
            for(int prioritaet=0;prioritaet<(bevorzugt==""?1:2)&&best==null;prioritaet++){
                for(int i=0;i<liste.Count&&!Stop;i++){
                    int j=(position+i)%liste.Count;string pfad=liste[j];
                    if(belegt.Contains(pfad)||defekt.Contains(pfad)||genutzt.Contains(pfad))continue;
                    if(gesehen.Count>0&&gesehen.Contains(Id(pfad)))continue;
                    if(prioritaet==0&&bevorzugt!=""&&Wurzel(pfad)!=bevorzugt)continue;
                    var f=Kandidat(pfad,kante);
                    if(f==null){defekt.Add(pfad);Gefunden=liste.Count-defekt.Count;continue;}
                    var info=f.Info;
                    double diff=0;
                    if(opt.Mischen){
                        if(opt.Film.Trennen&&(zuletztInfo.Any(q=>info.Aehnlich(q))||da.Any(b=>info.Aehnlich(b.Info))))diff+=3.8+(1-info.Wert)*.66;
                        if(opt.Film.Farbe)diff+=Farbwert(info,da);
                        if(opt.Galerie.Doppel&&(letzteSignaturen.Any(inhalt=>Kopie(inhalt,info))||da.Any(b=>Kopie(b.Info,info))))diff+=12;
                        if(opt.Galerie.Qualitaet)diff+=(1-info.Wert)*.33;
                        if(opt.Galerie.Aufloesung&&f.Original<650)diff+=.14;
                        if(opt.Gruppe!=null&&opt.Gruppe.Belegt(Monitor,pfad))diff+=20;
                    }
                    if(diff<score){score=diff;best=f;bestPos=j;}
                    if(++gelesen>=(diff>=10?9:3)||diff<.19||!opt.Mischen)break;
                }
            }
            if(best!=null){
                best.Nummer=bestPos+1;best.Gesamt=liste.Count;
                position=(bestPos+1)%liste.Count;Benutzt(best);
                if(opt.Gruppe!=null)opt.Gruppe.Wahl(Monitor,best.Name);
                zuletztInfo.Add(best.Info);if(zuletztInfo.Count>5)zuletztInfo.RemoveAt(0);
                return best;
            }
            if(genutzt.Count==0&&gesehen.Count==0)break;
            genutzt.Clear();reihenfolge.Clear();gesehen.Clear();chronik.Clear();foreach(var f in da)Benutzt(f);
            Mischen();position=0;
        }
        return null;
    }
 }
}
