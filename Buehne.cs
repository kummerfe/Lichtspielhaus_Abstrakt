using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Globalization;
using System.Linq;

namespace Lichtspielhaus {
 internal class Tafel : FrameworkElement {
    public Ansicht Inhalt;
    public Rect[] Rahmen;
    public BitmapSource Gast;
    public int Ziel=-1;
    public bool Bewegt;
    public Color Grundton;
    public double Dauer;
    public static double K(double x,double a,double b){return Math.Max(a,Math.Min(b,x));}
    static Color Mix(Color a,Color b,double t){
        return Color.FromRgb((byte)(a.R+(b.R-a.R)*t),(byte)(a.G+(b.G-a.G)*t),(byte)(a.B+(b.B-a.B)*t));
    }
    static Color Ton(BitmapSource img){
        if(img==null)return Colors.SlateGray;
        try{
            var b=new TransformedBitmap(img,new ScaleTransform(18.0/img.PixelWidth,18.0/img.PixelHeight));
            var bmp=new FormatConvertedBitmap(b,PixelFormats.Bgr32,null,0);
            byte[] data=new byte[bmp.PixelWidth*bmp.PixelHeight*4];bmp.CopyPixels(data,bmp.PixelWidth*4,0);
            double red=0,green=0,blue=0,weight=0;
            for(int i=0;i<data.Length;i+=4){
                double w=.2+(Math.Max(data[i],Math.Max(data[i+1],data[i+2]))-Math.Min(data[i],Math.Min(data[i+1],data[i+2])))/120.0;
                blue+=data[i]*w;green+=data[i+1]*w;red+=data[i+2]*w;weight+=w;
            }
            return Color.FromRgb((byte)(red/weight),(byte)(green/weight),(byte)(blue/weight));
        }catch{return Colors.SlateGray;}
    }
    public static Rect[] Layout(double w,double h,int n,int stil,double rahmen){
        if(n==0)return new Rect[0];
        double m=stil==1?Math.Min(w,h)*rahmen*.0175:0,g=stil==1?m*.54:0;
        double v=w-2*m,u=h-2*m;
        if(stil==2){if(w>=h)v*=.64;else u*=.65;g=Math.Max(2,Math.Min(w,h)*.006);}
        if(n==1)return new[]{new Rect(m,m,v,u)};
        bool hoch=v<u*.98;
        if(n==2){
            if(hoch)return new[]{new Rect(m,m,v,(u-g)/2),new Rect(m,m+(u+g)/2,v,(u-g)/2)};
            return new[]{new Rect(m,m,(v-g)/2,u),new Rect(m+(v+g)/2,m,(v-g)/2,u)};
        }
        if(hoch){double a=(u-g)*.60;return new[]{new Rect(m,m,v,a),new Rect(m,m+a+g,(v-g)/2,u-a-g),new Rect(m+(v+g)/2,m+a+g,(v-g)/2,u-a-g)};}
        double l=(v-g)*.63;
        return new[]{new Rect(m,m,l,u),new Rect(m+l+g,m,v-l-g,(u-g)/2),new Rect(m+l+g,m+(u+g)/2,v-l-g,(u-g)/2)};
    }
    public static Rect AusschnittBild(BitmapSource b,Rect r,Ausschnitt a,bool ganz){
        double x=r.Width/b.PixelWidth,y=r.Height/b.PixelHeight,z=(ganz?Math.Min(x,y):Math.Max(x,y))*a.Zoom;
        double w=b.PixelWidth*z,h=b.PixelHeight*z;
        return new Rect(r.X+(r.Width-w)*(w<=r.Width?.5:a.X),r.Y+(r.Height-h)*(h<=r.Height?.5:a.Y),w,h);
    }
    public Tafel(Ansicht v,double w,double h,bool bewegt,double dauer){
        Inhalt=v;Width=w;Height=h;Bewegt=bewegt;Dauer=dauer;
        Rahmen=Layout(w,h,v.Fotos.Length,v.S.Stil,v.S.Rahmen);
        if(v.S.Stil==2)Grundton=Ton(v.Fotos.FirstOrDefault());
        RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.Linear);
    }
    void Farbe(DrawingContext d){
        bool breit=Width>=Height;
        double x=breit?Width*.64:0,y=breit?0:Height*.65,w=Width-x,h=Height-y;
        Color ton=Grundton;
        Func<double,Brush> f=t=>new SolidColorBrush(t>0?Mix(ton,Colors.FloralWhite,t):Mix(ton,Color.FromRgb(14,18,24),-t));
        d.DrawRectangle(f(.82),null,new Rect(0,0,Width,Height));
        d.PushClip(new RectangleGeometry(new Rect(x,y,w,h)));
        d.PushTransform(new MatrixTransform(w/467,0,0,h/713,x,y));
        var fine=new Pen(f(.22),1.0);
        d.DrawEllipse(f(.21),null,new Point(467,0),154,154);
        for(int i=0;i<5;i++)d.DrawEllipse(null,fine,new Point(467,0),166+i*8,166+i*8);
        d.DrawGeometry(f(.25),null,Geometry.Parse("M0,590 C157,641 279,505 467,496 L467,713 H0Z"));
        d.DrawGeometry(f(-.07),null,Geometry.Parse("M0,531 C166,531 278,710 467,557 L467,713 H0Z"));
        d.DrawGeometry(f(-.60),null,Geometry.Parse("M0,626 C170,727 310,556 467,603 L467,713 H0Z"));
        var kurve=Geometry.Parse("M0,577 C124,607 262,470 467,620");
        for(int i=0;i<9;i++){d.PushTransform(new TranslateTransform(0,i*5));d.DrawGeometry(null,new Pen(f(.62),1.3),kurve);d.Pop();}
        d.Pop();d.Pop();
    }
    protected override void OnRender(DrawingContext d){
        var s=Inhalt.S;
        if(s.Stil==2)Farbe(d);else d.DrawRectangle(s.Stil==1?Brushes.FloralWhite:Brushes.Black,null,new Rect(0,0,Width,Height));
        for(int i=0;i<Rahmen.Length;i++){
            Rect r=Rahmen[i];var b=Gast!=null&&i==Ziel?Gast:Inhalt.Fotos[i];
            var a=Gast!=null&&i==Ziel?new Ausschnitt():s.Bilder[i];
            d.PushClip(new RectangleGeometry(r));
            var dest=AusschnittBild(b,r,a,s.Ganz);
            bool anim=Bewegt&&s.Bewegung&&!s.Ganz&&Gast==null;
            if(anim){
                var originX=r.X+r.Width*(.35+i*.13);var originY=r.Y+r.Height*.46;
                var zoom=new ScaleTransform(1,1,originX,originY);
                var ani=new DoubleAnimation(1.0,1.055,new Duration(TimeSpan.FromSeconds(Math.Max(2,Dauer+1.5)))){DecelerationRatio=.24};
                zoom.BeginAnimation(ScaleTransform.ScaleXProperty,ani);zoom.BeginAnimation(ScaleTransform.ScaleYProperty,ani);
                d.PushTransform(zoom);
            }
            d.DrawImage(b,dest);
            if(anim)d.Pop();
            if(i==Ziel){r.Inflate(-3,-3);d.DrawRectangle(null,new Pen(Brushes.Aquamarine,6),r);}
            d.Pop();
        }
    }
 }
 internal class Auflage:FrameworkElement {
    public Szene S;public Rect Uhr=Rect.Empty,Text=Rect.Empty;
    static readonly CultureInfo De=CultureInfo.GetCultureInfo("de-AT");
    static FormattedText Schrift(string t,double size,bool dunkel,bool titel,bool duenn){
        return new FormattedText(t,De,FlowDirection.LeftToRight,
        new Typeface(new FontFamily(titel?"Georgia":"Segoe UI"),FontStyles.Normal,duenn?FontWeights.Light:FontWeights.Normal,FontStretches.Normal),
        size,dunkel?new SolidColorBrush(Color.FromRgb(24,30,36)):Brushes.White,1);
    }
    static void Malen(DrawingContext d,FormattedText t,Point p,bool dunkel){
        if(!dunkel){
            var schatten=t.BuildGeometry(new Point(p.X,p.Y+1.6));
            d.DrawGeometry(new SolidColorBrush(Color.FromArgb(110,0,0,0)),new Pen(new SolidColorBrush(Color.FromArgb(56,0,0,0)),2),schatten);
        }
        d.DrawText(t,p);
    }

    protected override void OnRender(DrawingContext d){
        Uhr=Text=Rect.Empty;if(S==null)return;
        var now=DateTime.Now;
        double w=ActualWidth,h=ActualHeight,unit=Math.Min(h,w),pad=unit*.022;
        if(S.Uhr>0){
            bool analog=S.Uhr>1;
            double dia=unit*S.UhrGroesse/100;
            var u=Schrift(now.ToString("HH:mm"),dia*.81,false,false,true);
            var dat=Schrift(now.ToString("dddd, d. MMMM",De),Math.Max(unit*.023,dia*.172),false,false,false);
            double wh=analog?dia:u.Width,hh=analog?dia:u.Height*.88;
            double bw=Math.Min(w-2*pad,Math.Max(wh,S.Datum?dat.Width:0)),bh=hh+(S.Datum?dat.Height+unit*.011:0);
            double x=pad+S.UhrX*(w-bw-2*pad),y=pad+S.UhrY*(h-bh-2*pad);
            Uhr=new Rect(x,y,bw,bh);
            bool hell=S.Stil==2&&(w>=h?x>=w*.64:y>=h*.65);
            if(analog){
                d.PushTransform(new TranslateTransform(x+(bw-dia)*.5,y));
                Analog094.Draw(d,S.Uhr-1,dia,now,S.Sekunde,true,true);d.Pop();
            }else{
                u=Schrift(now.ToString("HH:mm"),dia*.81,hell,false,true);
                Malen(d,u,new Point(x+(bw-u.Width)*.5,y-dia*.1),hell);
            }
            if(S.Datum){
                dat=Schrift(now.ToString("dddd, d. MMMM",De),Math.Max(unit*.023,dia*.172),hell,false,false);
                Malen(d,dat,new Point(x+(bw-dat.Width)*.5,y+bh-dat.Height),hell);
            }
        }
        if(!String.IsNullOrWhiteSpace(S.Text)){
            var t=Schrift(S.Text,unit*S.TextGroesse/100,false,true,false);
            t.MaxTextWidth=w-2*pad;t.MaxTextHeight=h*.65;t.Trimming=TextTrimming.CharacterEllipsis;
            double ww=Math.Min(w-pad*2,t.Width);
            var p=new Point(pad+S.TextX*(w-ww-2*pad),pad+S.TextY*(h-t.Height-2*pad));
            Text=new Rect(p,new Size(ww,t.Height));
            bool hell=S.Stil==2&&(w>=h?p.X>=w*.64:p.Y>=h*.65);
            if(hell)t.SetForegroundBrush(new SolidColorBrush(Color.FromRgb(25,34,41)));
            Malen(d,t,p,hell);
        }
    }
 }
 internal class Buehne:Viewbox {
    public readonly Grid Feld;
    public readonly Auflage Oben;
    public Tafel Jetzt;
    public Ansicht Bild {get{return Jetzt==null?null:Jetzt.Inhalt;}}
    readonly DispatcherTimer tick=new DispatcherTimer(DispatcherPriority.Background);
    public double W,H;
    public Buehne(double ratio){
        Stretch=Stretch.Uniform;
        H=ratio<1?1280/ratio:720; W=H*ratio;
        Feld=new Grid{Width=W,Height=H,ClipToBounds=true,Background=Brushes.Black};
        Oben=new Auflage{IsHitTestVisible=false};Feld.Children.Add(Oben);Child=Feld;
        tick.Tick+=delegate{Oben.InvalidateVisual();};
        Loaded+=delegate{Uhrzeit();}; Unloaded+=delegate{tick.Stop();};
    }
    public void Uhrzeit(){
        tick.Stop();if(!IsLoaded||Oben.S==null||Oben.S.Uhr==0)return;
        tick.Interval=TimeSpan.FromMilliseconds(Oben.S.Uhr>1&&Oben.S.Sekunde?40:500);tick.Start();
    }
    public void Anzeige(Ansicht v,bool anim,bool weich,double sec){
        var old=Jetzt;
        Jetzt=new Tafel(v,W,H,anim,sec);Oben.S=v.S;Oben.InvalidateVisual();Uhrzeit();
        Feld.Children.Clear();
        if(old!=null&&weich&&v.S.Wechsel>0){
            Feld.Children.Add(old);
            var a=new DoubleAnimation(0,1,TimeSpan.FromSeconds(v.S.Wechsel==2?1.55:.82)){AccelerationRatio=.28,DecelerationRatio=.28};
            var neu=Jetzt;
            a.Completed+=delegate{
                Feld.Children.Remove(old);
                neu.BeginAnimation(OpacityProperty,null);
            };
            neu.BeginAnimation(OpacityProperty,a);
        }
        Feld.Children.Add(Jetzt);Feld.Children.Add(Oben);
    }
    public void Stop(){tick.Stop();Feld.Children.Clear();Jetzt=null;Oben.S=null;}
    public int Hit(Point pt){return Jetzt==null?-1:Array.FindIndex(Jetzt.Rahmen,r=>r.Contains(pt));}
 }
}
