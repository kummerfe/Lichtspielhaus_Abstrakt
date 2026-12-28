using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.AI.MachineLearning;

namespace Lichtspielhaus {
 internal sealed class Tiefenbild09 {
    static readonly object sitzungSperre=new object();
    static LearningModelSession sitzung;
    static string eingang,ausgang;
    static readonly string modelldatei=new[]{Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"model-small.onnx"),
            Path.Combine(Path.GetDirectoryName(Optionen.Datei),"model-small.onnx")}.FirstOrDefault(File.Exists);
    internal static bool Verfuegbar {get{return modelldatei!=null;}}
    internal static volatile string Status=Verfuegbar?"MiDaS bereit zur lokalen Auswertung":"Ohne optionales MiDaS-Modell läuft die normale Kamerafahrt.";
    readonly BitmapSource[] masken;
    const int Kante=256;
    static readonly float[] mittel={.485f,.456f,.406f}, streuung={.229f,.224f,.225f};
    internal Tiefenbild09(BitmapSource[] ebenen){masken=ebenen;}

    static void Oeffnen(){
        if(sitzung!=null)return;
        var datei=modelldatei;
        if(datei==null)throw new FileNotFoundException();
        using(var model=LearningModel.LoadFromFilePath(datei)){
            eingang=model.InputFeatures.Single().Name;ausgang=model.OutputFeatures.Single().Name;
            sitzung=new LearningModelSession(model,new LearningModelDevice(LearningModelDeviceKind.Cpu));
        }
    }
    static byte[] Pixel(BitmapSource bild,int w,int h){
        var skaliert=new TransformedBitmap(bild,new ScaleTransform(w/(double)bild.PixelWidth,h/(double)bild.PixelHeight));
        var format=new FormatConvertedBitmap(skaliert,PixelFormats.Bgra32,null,0);
        var p=new byte[format.PixelWidth*format.PixelHeight*4];format.CopyPixels(p,format.PixelWidth*4,0);
        if(format.PixelWidth==w&&format.PixelHeight==h)return p;
        var daten=new byte[w*h*4];
        for(int y=0;y<h;y++)for(int x=0;x<w;x++)Array.Copy(p,4*(x*format.PixelWidth/w+y*format.PixelHeight/h*format.PixelWidth),daten,4*(x+y*w),4);
        return daten;
    }
    internal static bool Vorbereiten(Foto foto){
        if(foto.Tiefe!=null)return true;
        if(!Verfuegbar)return false;
        if(foto.Original>0&&foto.Original<420||foto.Ratio<.36||foto.Ratio>3.1){Status="Für dieses Foto wird die normale Kamerafahrt verwendet";return false;}
        try{
            int n=Kante*Kante;
            var klein=Pixel(foto.Bild,Kante,Kante);
            var tensor=new float[n*3];
            for(int c=0;c<3;c++)for(int i=0;i<n;i++)tensor[c*n+i]=(klein[4*i+2-c]/255f-mittel[c])/streuung[c];
            float[] tiefen;
            lock(sitzungSperre){
                Oeffnen();
                var bindung=new LearningModelBinding(sitzung);
                using(var eingabe=TensorFloat.CreateFromArray(new long[]{1,3,Kante,Kante},tensor)){
                    bindung.Bind(eingang,eingabe);
                    var antwort=sitzung.Evaluate(bindung,Guid.NewGuid().ToString("N"));
                    using(var ausgabe=(TensorFloat)antwort.Outputs[ausgang])tiefen=ausgabe.GetAsVectorView().ToArray();
                }
            }
            if(tiefen.Length!=n||tiefen.Any(x=>Single.IsInfinity(x)||Single.IsNaN(x)))return false;
            var sortiert=tiefen.OrderBy(x=>x).ToArray();float min=sortiert[n/20],max=sortiert[n*19/20];
            if(max-min<Math.Max(.0001f,Math.Abs(max)*.045f)){Status="Zu wenig Tiefenunterschied · normale Kamerafahrt";return false;}
            int w=Math.Min(640,Math.Max(1,(int)(640*Math.Min(1,foto.Ratio)))),h=Math.Max(1,(int)(w/foto.Ratio));
            var farben=Pixel(foto.Bild,w,h);var ebenen=new BitmapSource[5];
            var masken=Enumerable.Range(0,5).Select(i=>new byte[farben.Length]).ToArray();
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                int j=4*(x+y*w);
                double dx=x*(Kante-1.0)/Math.Max(1,w-1),dy=y*(Kante-1.0)/Math.Max(1,h-1);
                int ax=(int)dx,ay=(int)dy,bx=Math.Min(Kante-1,ax+1),by=Math.Min(Kante-1,ay+1);
                double a=tiefen[ax+ay*Kante]*(1-dx+ax)+tiefen[bx+ay*Kante]*(dx-ax);
                double b=tiefen[ax+by*Kante]*(1-dx+ax)+tiefen[bx+by*Kante]*(dx-ax);
                double d=4*Math.Max(0,Math.Min(1,((a*(1-dy+ay)+b*(dy-ay))-min)/(max-min)));
                for(int ebene=Math.Max(0,(int)d);ebene<=Math.Min(4,(int)d+1);ebene++){
                    var m=masken[ebene];m[j]=farben[j];m[j+1]=farben[j+1];m[j+2]=farben[j+2];m[j+3]=(byte)(255*Math.Max(0,1-Math.Abs(d-ebene)));
                }
            }
            for(int i=0;i<5;i++){ebenen[i]=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,masken[i],w*4);ebenen[i].Freeze();}
            foto.Tiefe=new Tiefenbild09(ebenen);Status="MiDaS · lokale Tiefenschätzung aktiv";return true;
        }catch(FileNotFoundException){Status="MiDaS-Modell fehlt · normale Kamerafahrt";}
        catch(Exception){Status="Tiefenschätzung für dieses Foto nicht verfügbar · normale Kamerafahrt";}
        return false;
    }
    internal void Zeichnen(DrawingContext dc,Rect bild,Rect bereich,double zeit,int staerke,int fahrt){
        dc.PushClip(new RectangleGeometry(bereich));
        double kraft=staerke*.00020;
        for(int i=0;i<masken.Length;i++){
            double q=(i-2)/2.0;
            double x=fahrt==1?0:Math.Sin(zeit*.4)*bild.Width*kraft*q;
            double y=fahrt==0?0:Math.Cos(zeit*.31)*bild.Height*kraft*q;
            double hub=fahrt<2?0:(1-Math.Cos(zeit*.34))*bild.Width*kraft*.24*q;
            var versetzt=bild;versetzt.Inflate(hub,hub*bild.Height/bild.Width);versetzt.Offset(x,y);
            dc.PushOpacity(.78);dc.DrawImage(masken[i],versetzt);dc.Pop();
        }
        dc.Pop();
    }
 }
}
