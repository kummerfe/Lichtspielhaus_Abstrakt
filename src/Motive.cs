using System;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Media.FaceAnalysis;
using Windows.Graphics.Imaging;
using Windows.Foundation;
using Windows.Storage.Streams;
using Rect=System.Windows.Rect;

namespace Lichtspielhaus {
 internal sealed class Inhalt {
    internal double Wert,Horizont=.5;
    internal readonly System.Collections.Generic.List<System.Windows.Point> Ziele=new System.Collections.Generic.List<System.Windows.Point>();
    internal readonly System.Collections.Generic.List<System.Windows.Point> Personen=new System.Collections.Generic.List<System.Windows.Point>();
    internal double X=.5,Y=.5,R,G,B;
    internal int Anzahl;
    internal Rect Rahmen=Rect.Empty;
    internal ulong Hash;
    internal BitmapSource Weich;
    internal bool Geprueft;
    internal void Hinzu(Rect gesicht){
        double w=gesicht.Width,h=gesicht.Height;
        gesicht.Inflate(.18*w,.28*h);gesicht.Intersect(new Rect(0,0,1,1));
        if(!gesicht.IsEmpty&&gesicht.Width>0&&gesicht.Height>0){Rahmen.Union(gesicht);Anzahl++;Personen.Add(new System.Windows.Point(gesicht.X+gesicht.Width*.5,gesicht.Y+gesicht.Height*.5));}
    }
    internal double Abstand(Inhalt q){
        return Math.Abs(R-q.R)+Math.Abs(G-q.G)+Math.Abs(B-q.B);
    }
    internal bool Aehnlich(Inhalt q){
        if(q==null||Abstand(q)>94)return false;
        int n=0;for(ulong d=Hash^q.Hash;d!=0;d&=d-1)n++;
        return n<8;
    }
 }
 internal static class Analyse {
    [ThreadStatic] static FaceDetector detektor;
    internal static volatile int WindowsStatus;
    static T Ende<T>(IAsyncOperation<T> operation){
        var watch=System.Diagnostics.Stopwatch.StartNew();
        while(operation.Status==AsyncStatus.Started){
            if(watch.ElapsedMilliseconds>4500){operation.Cancel();throw new TimeoutException();}
            Thread.Sleep(3);
        }
        try{return operation.GetResults();}finally{operation.Close();}
    }
    internal static BitmapSource Mini(BitmapSource b,int max){
        double k=Math.Min(1,max/(double)Math.Max(b.PixelWidth,b.PixelHeight));
        if(k>=1)return b;
        var klein=new TransformedBitmap(b,new ScaleTransform(k,k));klein.Freeze();return klein;
    }
    static void Erkennen(BitmapSource bild,Inhalt info){
        if(!FaceDetector.IsSupported){WindowsStatus=-1;return;}
        if(detektor==null)detektor=Ende(FaceDetector.CreateAsync());
        var grau=new FormatConvertedBitmap(Mini(bild,880),PixelFormats.Gray8,null,0);
        int w=grau.PixelWidth,h=grau.PixelHeight;
        if(w<32||h<32)return;
        byte[] daten=new byte[w*h];grau.CopyPixels(daten,w,0);
        using(var b=new SoftwareBitmap(BitmapPixelFormat.Gray8,w,h))
        using(var writer=new DataWriter()){
            writer.WriteBytes(daten);b.CopyFromBuffer(writer.DetachBuffer());
            foreach(var face in Ende(detektor.DetectFacesAsync(b))){
                var r=face.FaceBox;
                info.Hinzu(new Rect((double)r.X/w,(double)r.Y/h,(double)r.Width/w,(double)r.Height/h));
            }
            info.Geprueft=true;WindowsStatus=1;
        }
    }
    internal static void Ergaenzen(Foto foto,Inhalt info,bool gesichter){
        try{
            var mini=new FormatConvertedBitmap(Mini(foto.Bild,19),PixelFormats.Bgr32,null,0);
            int w=mini.PixelWidth,h=mini.PixelHeight;
            var daten=new byte[w*h*4];mini.CopyPixels(daten,w*4,0);
            info.Weich=BitmapSource.Create(w,h,96,96,PixelFormats.Bgr32,null,daten,w*4);info.Weich.Freeze();
        }catch{}
        if(gesichter)try{Erkennen(foto.Bild,info);}catch{detektor=null;WindowsStatus=-1;}
    }
    static void Merkmale(BitmapSource bild,Inhalt info){
        var farbe=new FormatConvertedBitmap(Mini(bild,76),PixelFormats.Bgr32,null,0);
        int w=farbe.PixelWidth,h=farbe.PixelHeight;
        byte[] p=new byte[w*h*4],l=new byte[w*h];
        farbe.CopyPixels(p,w*4,0);
        for(int i=0;i<l.Length;i++){
            int b=p[i*4],g=p[i*4+1],r=p[i*4+2];
            info.R+=r;info.G+=g;info.B+=b;
            l[i]=(byte)((77*r+150*g+29*b)/256);
        }
        info.R/=l.Length;info.G/=l.Length;info.B/=l.Length;
        for(int j=0;j<8;j++)for(int i=0;i<8;i++){
            int reihe=Math.Min(h-1,(2*j+1)*h/16)*w;
            if(l[reihe+i*w/9]>l[reihe+(i+1)*w/9])info.Hash|=1UL<<(8*j+i);
        }
        var flaechen=new double[12];var zeilen=new double[h];
        double schaerfe=0,belichtung=0;
        double gewicht=1,sx=.5,sy=.5;
        for(int y=1;y<h-1;y++)for(int x=1;x<w-1;x++){
            int i=y*w+x;
            double dx=(x+.5)/w,dy=(y+.5)/h;
            double k=Math.Abs(l[i-1]-l[i+1])+Math.Abs(l[i-w]-l[i+w]);
            schaerfe+=Math.Abs(4*l[i]-l[i-1]-l[i+1]-l[i-w]-l[i+w]);
            belichtung+=l[i]<12||l[i]>245?0:1;
            double c=Math.Abs(p[i*4]-info.B)+Math.Abs(p[i*4+1]-info.G)+Math.Abs(p[i*4+2]-info.R);
            double wert=(k+.21*c)*(k+.21*c)*(.32+9*dx*(1-dx)*dy*(1-dy));
            flaechen[4*(y*3/h)+x*4/w]+=Math.Min(12000,wert);
            zeilen[y]+=Math.Min(42,Math.Abs(l[i-w]-l[i+w]))-.3*Math.Abs(l[i-1]-l[i+1]);
            gewicht+=wert;sx+=wert*dx;sy+=wert*dy;
        }
        double spitze=w*6.0;
        for(int y=1;y<h-1;y++)if(y>h*.17&&y<h*.83&&zeilen[y]>spitze){spitze=zeilen[y];info.Horizont=(y+.5)/h;}
        for(int j=0;j<3;j++){
            int k=0;for(int i=1;i<12;i++)if(flaechen[i]>flaechen[k])k=i;
            if(flaechen[k]<1)break;
            info.Ziele.Add(new System.Windows.Point((k%4+.5)/4,(k/4+.5)/3));flaechen[k]=0;
        }
        info.Wert=.53*Math.Min(1,schaerfe/(l.Length*43))+.47*belichtung/l.Length;
        info.X=sx/gewicht;info.Y=sy/gewicht;
        for(int pass=0;pass<4;pass++){
            var q=new byte[p.Length];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                int rr=0,gg=0,bb=0;
                for(int d=-2;d<=2;d++){
                    int i=(pass%2==0?y*w+Math.Max(0,Math.Min(w-1,x+d)):Math.Max(0,Math.Min(h-1,y+d))*w+x)*4;
                    bb+=p[i];gg+=p[i+1];rr+=p[i+2];
                }
                int j=(y*w+x)*4;q[j]=(byte)(bb/5);q[j+1]=(byte)(gg/5);q[j+2]=(byte)(rr/5);
            }
            p=q;
        }
        info.Weich=BitmapSource.Create(w,h,96,96,PixelFormats.Bgr32,null,p,w*4);info.Weich.Freeze();
    }
    internal static Inhalt Pruefen(Foto foto,bool gesichter){
        var info=new Inhalt();
        try{Merkmale(foto.Bild,info);}catch{}
        if(gesichter)try{Erkennen(foto.Bild,info);}catch{detektor=null;WindowsStatus=-1;}
        return info;
    }
 }
}
