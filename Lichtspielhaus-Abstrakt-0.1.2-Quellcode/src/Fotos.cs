using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Xml.Serialization;

namespace Lichtspielhaus {
 internal class Foto {
    internal static void LangePfade(){
        AppContext.SetSwitch("Switch.System.IO.UseLegacyPathHandling",false);
        AppContext.SetSwitch("Switch.System.IO.BlockLongPaths",false);
    }
    internal static string DateiPfad(string p){
        if(p.Length<240||p.StartsWith(@"\\?\"))return p;
        if(p.StartsWith(@"\\"))return @"\\?\UNC\"+p.Substring(2);
        return p.Length>=3&&p[1]==':'&&p[2]=='\\'?@"\\?\"+p:p;
    }
    internal static string NormalPfad(string p){
        if(p.StartsWith(@"\\?\UNC\",StringComparison.OrdinalIgnoreCase))return @"\\"+p.Substring(8);
        return p.StartsWith(@"\\?\")?p.Substring(4):p;
    }
    public string Name;
    internal int Nummer,Gesamt;
    internal bool Hochformat;
    internal string Datum="",Kamera="",Objektiv="",Ort="";
    internal DateTime Aufnahme;
    internal string Brennweite="",Blende="",Iso="",Belichtungszeit="";
    internal int OriginalBreite,OriginalHoehe;
    internal Tiefenbild09 Tiefe;
    internal Color? Mosaikfarbe;
    static string Rohwert(BitmapMetadata m,params string[] namen){
        foreach(var n in namen)try{
            object f=m.GetQuery(n);string s=f as string;
            if(f is byte[])s=System.Text.Encoding.UTF8.GetString((byte[])f);
            if(!String.IsNullOrWhiteSpace(s))return s.Trim(' ','\0');
        }catch{}
        return "";
    }
    void Daten(BitmapFrame frame){
        try{
            var m=frame.Metadata as BitmapMetadata;if(m==null)return;
            try{Kamera=m.CameraModel??"";}catch{}
            Objektiv=Rohwert(m,"/app1/ifd/exif/{ushort=42036}","/ifd/exif/{ushort=42036}","/xmp/aux:Lens");
            Ort=Rohwert(m,"/xmp/photoshop:City","/app13/irb/8bimiptc/iptc/City","/ifd/iptc/City");
            DateTime d;
            string aufnahme="";try{aufnahme=m.DateTaken;}catch{}
            if(DateTime.TryParse(aufnahme,out d)||DateTime.TryParseExact(Rohwert(m,"/app1/ifd/exif/{ushort=36867}","/ifd/exif/{ushort=36867}"),"yyyy:MM:dd HH:mm:ss",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out d)){
                Aufnahme=d;Datum=d.ToString("dd.MM.yyyy");
            }
            double mm=ExifZahl(m,37386),blende=ExifZahl(m,33437),iso=ExifZahl(m,34855),zeit=ExifZahl(m,33434);
            if(mm>0)Brennweite=mm.ToString("0.#")+" mm";
            if(blende>0)Blende="f/"+blende.ToString("0.#");
            if(iso>0)Iso=iso.ToString("0");
            if(zeit>0)Belichtungszeit=(zeit<1?"1/"+(1/zeit).ToString("0.#"):zeit.ToString("0.##"))+" s";
        }catch{}
    }
    static double ExifZahl(BitmapMetadata m,int tag){
        foreach(string basis in new[]{"/app1/ifd/exif/","/ifd/exif/"})try{
            object wert=m.GetQuery(basis+"{ushort="+tag+"}");
            if(wert is ulong){ulong q=(ulong)wert;uint nenner=(uint)(q>>32);if(nenner>0)return (uint)q/(double)nenner;}
            else if(wert!=null)return Convert.ToDouble(wert);
        }catch{}
        return 0;
    }
    internal int Original;internal bool Aufloesung;
    internal Inhalt Info;
    public BitmapSource Bild;
    public double Ratio {get{return (double)Bild.PixelWidth/Bild.PixelHeight;}}
    static int Orientierung(BitmapFrame frame) {
        try {
            var meta=frame.Metadata as BitmapMetadata;
            if(meta!=null)foreach(string query in new[]{"/app1/ifd/{ushort=274}","/ifd/{ushort=274}"}) {
                try {object v=meta.GetQuery(query);if(v!=null)return Convert.ToInt32(v);}catch{}
            }
        }catch{}
        return 1;
    }
    internal static BitmapSource Drehen(BitmapSource src,int o) {
        if(o<2||o>8)return src;
        var t=new TransformGroup();
        if(o==2||o==4||o==5||o==7)t.Children.Add(new ScaleTransform(-1,1));
        double a=(o==3||o==4)?180:(o==5||o==8)?270:(o==6||o==7)?90:0;
        if(a!=0)t.Children.Add(new RotateTransform(a));
        var b=new TransformedBitmap(src,t);b.Freeze();return b;
    }
    public static Foto Laden(string path,int kante,bool icc=true){
        try {
            using(var stream=new FileStream(DateiPfad(path),FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
                var frame=BitmapDecoder.Create(stream,BitmapCreateOptions.DelayCreation|BitmapCreateOptions.IgnoreColorProfile,BitmapCacheOption.None).Frames[0];
                int x=frame.PixelWidth,y=frame.PixelHeight;
                if(x<1||y<1||(long)x*y>180000000)return null;
                int o=Orientierung(frame);var foto=new Foto{Name=path,Original=Math.Max(x,y),OriginalBreite=o>=5?y:x,OriginalHoehe=o>=5?x:y};foto.Daten(frame);
                stream.Position=0;
                var b=new BitmapImage();
                b.BeginInit();if(!icc)b.CreateOptions=BitmapCreateOptions.IgnoreColorProfile;b.CacheOption=BitmapCacheOption.OnLoad;b.StreamSource=stream;
                if(Math.Max(x,y)>kante){if(x>=y)b.DecodePixelWidth=kante;else b.DecodePixelHeight=kante;}
                b.EndInit();b.Freeze();
                foto.Bild=Drehen(b,o);return foto;
            }
        } catch {return icc?Laden(path,kante,false):null;}
    }
 }
 internal partial class Quelle {
    static readonly HashSet<string> Formate=new HashSet<string>(".jpg .jpeg .jpe .jfif .png .bmp .tif .tiff .heic .heif .webp .avif .gif".Split(' '),StringComparer.OrdinalIgnoreCase);
    readonly Optionen opt;
    public volatile bool Stop;
    public readonly Random Zufall;
    readonly List<string> liste=new List<string>();
    int pos, index;
    string zuletzt;
    bool eingelesen;
    public Quelle(Optionen o,int seed){opt=o;Zufall=new Random(seed);}
    // Walk independent roots in parallel. Delayed drives can join an ongoing slideshow.
    readonly List<System.Threading.Tasks.Task<List<string>>> offen=new List<System.Threading.Tasks.Task<List<string>>>();
    List<string> Lesen(string wurzel){
        var gefunden=new List<string>();
        var todo=new Queue<string>();todo.Enqueue(wurzel);
        while(todo.Count>0 && !Stop) {
            var d=todo.Dequeue();
            if(opt.Modus==5&&opt.Ignoriert.Any(p=>Innerhalb(d,p)))continue;
            try{
                foreach(var eintrag in new DirectoryInfo(Foto.DateiPfad(d)).EnumerateFileSystemInfos()){
                    if(Stop)return gefunden;
                    if(eintrag is DirectoryInfo){
                        if(opt.Unterordner && (eintrag.Attributes&(FileAttributes.ReparsePoint|FileAttributes.System|FileAttributes.Hidden))==0)
                            todo.Enqueue(Foto.NormalPfad(eintrag.FullName));
                    }else if(Formate.Contains(eintrag.Extension)){
                        if(opt.Modus==5&&Innerhalb(Foto.NormalPfad(eintrag.FullName),CacheOrdner))continue;
                        if(opt.Ordner.Count==0 && eintrag.Name.Equals("img105.jpg",StringComparison.OrdinalIgnoreCase))continue;
                        gefunden.Add(Foto.NormalPfad(eintrag.FullName));
                    }
                }
            }catch{}
        }
        return gefunden;
    }
    void Einlesen(){
        var wurzeln=opt.Ordner.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if(wurzeln.Count==0){
            var web=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"Web");
            string natur=Path.Combine(web,"Wallpaper","ThemeC");
            wurzeln.Add(Directory.Exists(natur)?natur:Path.Combine(web,"Screen"));
            if(opt.Maximum>4 && opt.Modus!=1){
                foreach(string thema in new[]{"ThemeA","ThemeB","ThemeD"}){
                    var ordner=Path.Combine(web,"Wallpaper",thema);
                    if(Directory.Exists(ordner))wurzeln.Add(ordner);
                }
            }
        }
        if(IndexLesen()){
            Mischen();eingelesen=true;scanAb=DateTime.MinValue;return;
        }
        if(wurzeln.Count==1)liste.AddRange(Lesen(wurzeln[0]));
        else{
            foreach(string wurzel in wurzeln)offen.Add(System.Threading.Tasks.Task.Run(()=>Lesen(wurzel)));
            var warten=System.Diagnostics.Stopwatch.StartNew();
            while(!Stop&&offen.Count>0){
                Nachladen();
                if(offen.Count==0 || (liste.Count>0&&warten.ElapsedMilliseconds>=450))break;
                System.Threading.Tasks.Task.WaitAny(offen.ToArray(),75);
            }
        }
        if(offen.Count==0)IndexSchreiben();
        liste.Sort(StringComparer.OrdinalIgnoreCase);
        Mischen();eingelesen=true;
    }
    void Nachladen(){
        if(offen.Count==0)return;
        var fertig=offen.Where(t=>t.IsCompleted).ToArray();
        if(fertig.Length==0)return;
        var bekannt=new HashSet<string>(liste,StringComparer.OrdinalIgnoreCase);
        foreach(var job in fertig){
            offen.Remove(job);
            if(!job.IsFaulted && !job.IsCanceled)
                foreach(string datei in job.Result)if(bekannt.Add(datei))liste.Add(datei);
        }
        if(offen.Count==0)IndexSchreiben();
    }
    void Mischen(){
        pos=0;
        if(!opt.Mischen)return;
        for(int i=liste.Count-1;i>0;i--){
            int j=Zufall.Next(i+1);var temp=liste[i];liste[i]=liste[j];liste[j]=temp;
        }
        if(liste.Count>1&&liste[0]==zuletzt)liste.Reverse();
    }
    Foto einzel, naechstes;
    public List<Foto> Szene(int kante,double format=1.7777778){
        if(!eingelesen) Einlesen();else Nachladen();Gefunden=liste.Count;
        if(opt.Modus==3)return Leben(kante,format);
        var fotos=new List<Foto>();
        bool solo=opt.Modus==1||(opt.Modus==0&&index%2==0);
        int n=solo?1:(index<=1?Math.Max(opt.Minimum,Math.Min(3,opt.Maximum)):Zufall.Next(opt.Minimum,opt.Maximum+1));
        n=Math.Min(n,liste.Count); index++;
        bool verbunden=opt.Modus==0&&(opt.Wechsel==3 || (opt.Wechsel==0 && opt.Bewegung));
        if(verbunden && solo && naechstes!=null && n>0){
            // Reuse the chosen tile at full size if a larger decode is available.
            einzel=naechstes;naechstes=null;
            if(Math.Max(einzel.Bild.PixelWidth,einzel.Bild.PixelHeight)<kante)
                einzel=Foto.Laden(einzel.Name,kante)??einzel;
            fotos.Add(einzel);zuletzt=einzel.Name;return fotos;
        }
        var gesehen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        bool behalten=verbunden&&!solo&&einzel!=null&&n>1;
        if(behalten){fotos.Add(einzel);gesehen.Add(einzel.Name);}
        // At most one extra pass over the deck when a scene crosses the shuffle boundary.
        int max=liste.Count+Math.Min(n,liste.Count)+6;
        while(fotos.Count<n && !Stop && max-->0 && liste.Count>0){
            if(pos>=liste.Count)Mischen();
            string pfad=liste[pos++];
            if(!gesehen.Add(pfad))continue;
            var foto=Foto.Laden(pfad,n==1?kante:(int)(kante*(n>6?0.48:n>3?0.63:0.80)));
            if(foto==null){liste.RemoveAt(--pos);n=Math.Min(n,liste.Count);continue;}
            fotos.Add(foto);zuletzt=pfad;
        }
        einzel=fotos.Count==1?fotos[0]:null;
        naechstes=null;
        if(behalten&&fotos.Count>1 && (opt.Wechsel==3 || index%6!=0)){
            // A different tile comes forward. Break the pattern every third cycle in Auto.
            naechstes=fotos.Skip(1).OrderBy(f=>Math.Abs(Math.Log(f.Ratio/format))+Zufall.NextDouble()*.22).First();
        }
        return fotos;
    }
 }
 internal static class Mosaik {
    // Split the frame into strips. Prefer arrangements that keep the largest fraction of each photo.
    static IEnumerable<int[]> Folgen(int n){
        if(n==0){yield return new int[0];yield break;}
        for(int i=1;i<=Math.Min(3,n);i++)foreach(int[] tail in Folgen(n-i))
            yield return new[]{i}.Concat(tail).ToArray();
    }
    public static Rect[] Plan(List<Foto> fotos,double w,double h,Random rng,double spalt,bool hauptbild=false){
        int n=fotos.Count;
        if(n==1)return new[]{new Rect(0,0,w,h)};
        double best=Double.PositiveInfinity;Rect[] result=null;
        // Compare arrangements across different assignments of the actual images.
        var reihe=Enumerable.Range(0,n).ToArray();
        for(int variante=0;variante<Math.Min(8,2*n);variante++){
        if(variante==1)reihe=reihe.OrderBy(i=>fotos[i].Ratio).ToArray();
        else if(variante>1)for(int j=n-1;j>0;j--){
            int k=rng.Next(j+1),temp=reihe[j];reihe[j]=reihe[k];reihe[k]=temp;
        }
        foreach(bool quer in new[]{false,true}){
            double breite=quer?h:w,hoehe=quer?w:h;
            var rat=reihe.Select(i=>quer?1.0/fotos[i].Ratio:fotos[i].Ratio).Select(v=>Math.Max(.38,Math.Min(2.65,v))).ToArray();
            foreach(var folge in Folgen(n)){
                if(folge.Length>4)continue;
                var gew=new List<double>();int p=0;
                foreach(int m in folge){
                    double ideal=1.0/rat.Skip(p).Take(m).Sum(v=>1.0/v);
                    gew.Add(Math.Pow(ideal,.72)*Math.Pow(m,.28)*(hauptbild&&m==1&&reihe[p]==0?1.10:1));
                    p+=m;
                }
                double sum=gew.Sum(),x=0,score=rng.NextDouble()*.16;
                var r=new Rect[n];p=0;
                for(int s=0;s<folge.Length;s++){
                    int m=folge[s];double b=breite*gew[s]/sum,y=0;
                    double norm=rat.Skip(p).Take(m).Sum(v=>Math.Pow(v,-.68));
                    for(int t=0;t<m;t++,p++){
                        double a=hoehe*Math.Pow(rat[p],-.68)/norm;
                        double verlust=Math.Abs(Math.Log(b/a/rat[p]));
                        score+=(verlust+.38*verlust*verlust)/n;
                        double anteil=b*a/(w*h);
                        if(hauptbild&&reihe[p]==0)score+=Math.Max(0,Math.Min(.52,1.82/n)-anteil)*1.25;
                        if(anteil<.48/n)score+=(.48/n-anteil)*8;
                        r[reihe[p]]=quer?new Rect(y,x,a,b):new Rect(x,y,b,a);y+=a;
                    }
                    x+=b;
                }
                if(score<best){best=score;result=r;}
            }
        }
        }
        for(int i=0;i<n;i++){
            var r=result[i];double g=Math.Min(spalt,Math.Min(r.Width,r.Height)/4)*.5;
            double x=Math.Round(r.X)+(r.X>.01?g:0), y=Math.Round(r.Y)+(r.Y>.01?g:0);
            double b=Math.Round(r.Right)-(r.Right<w-.01?g:0),a=Math.Round(r.Bottom)-(r.Bottom<h-.01?g:0);
            result[i]=new Rect(x,y,Math.Max(1,b-x),Math.Max(1,a-y));
        }
        return result;
    }
 }
}
