// Aus 0.9.4 übernommen. Der Bildleser benötigt hier keine EXIF-Texte.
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
    public BitmapSource Bild;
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
                int o=Orientierung(frame);var foto=new Foto{Name=path};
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
}
