using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;
internal static class Symbol {
    static Brush Farbe(string hex){return (Brush)new BrushConverter().ConvertFromString("#"+hex);}
    [STAThread] public static void Main(){
        var v=new DrawingVisual();
        using(var d=v.RenderOpen()){
            d.DrawRoundedRectangle(Farbe("006D64"),null,new Rect(0,0,42,42),10,10);
            d.DrawRoundedRectangle(Brushes.White,null,new Rect(8,9,14,24),2,2);
            d.DrawRoundedRectangle(Farbe("86E4D2"),null,new Rect(24,9,10,10),2,2);
            d.DrawRoundedRectangle(Farbe("FFD99D"),null,new Rect(24,21,10,12),2,2);
        }
        var png=new List<byte[]>();var groessen=new[]{16,24,32,48,64,128,256};
        foreach(int n in groessen){
            var b=new RenderTargetBitmap(n,n,n*96.0/42,n*96.0/42,PixelFormats.Pbgra32);
            b.Render(v);
            var e=new PngBitmapEncoder();e.Frames.Add(BitmapFrame.Create(b));
            using(var f=new MemoryStream()){e.Save(f);png.Add(f.ToArray());}
        }
        using(var w=new BinaryWriter(File.Create(@"bin\Lichtspielhaus.ico"))){
            w.Write((ushort)0);w.Write((ushort)1);w.Write((ushort)png.Count);
            int offset=6+16*png.Count;
            for(int i=0;i<png.Count;i++){
                w.Write((byte)groessen[i]);w.Write((byte)groessen[i]);w.Write((ushort)0);w.Write((ushort)1);w.Write((ushort)32);
                w.Write(png[i].Length);w.Write(offset);offset+=png[i].Length;
            }foreach(var b in png)w.Write(b);
        }
    }
}
