using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Lichtspielhaus {
 internal sealed partial class Filmregie09 {
    sealed class Zelle09 {
        internal Blick Bild;
        internal Rect Ort;
        internal Geometry Maske;
    }
    static StreamGeometry Vieleck(Point[] punkte){
        var g=new StreamGeometry();using(var c=g.Open()){c.BeginFigure(punkte[0],true,true);c.PolyLineTo(punkte.Skip(1).ToArray(),true,false);}
        g.Freeze();return g;
    }
    static byte[] Farben(BitmapSource b,int k,out int w,out int h){
        var m=new FormatConvertedBitmap(Analyse.Mini(b,k),PixelFormats.Bgr32,null,0);
        w=m.PixelWidth;h=m.PixelHeight;var p=new byte[w*h*4];m.CopyPixels(p,w*4,0);return p;
    }
    internal static BitmapSource[] LumaMasken(Foto foto){
        int w,h;var p=Farben(foto.Bild,144,out w,out h);
        var bilder=new BitmapSource[17];var lum=new double[w*h];
        for(int i=0;i<lum.Length;i++)lum[i]=(.2126*p[4*i+2]+.7152*p[4*i+1]+.0722*p[4*i])/255;
        for(int s=0;s<bilder.Length;s++){
            var alpha=new byte[p.Length];double q=-.33+1.66*s/(bilder.Length-1);
            for(int i=0;i<lum.Length;i++)alpha[4*i+3]=(byte)(255*Sanft((q-.67*(1-lum[i]))/.55));
            bilder[s]=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,alpha,w*4);bilder[s].Freeze();
        }
        return bilder;
    }
    internal static Color Mittel(Foto f){
        var bekannt=f.Mosaikfarbe;if(bekannt.HasValue)return bekannt.Value;
        int w,h;var p=Farben(f.Bild,7,out w,out h);int r=0,g=0,b=0;
        for(int i=0;i<p.Length;i+=4){r+=p[i+2];g+=p[i+1];b+=p[i];}
        return (f.Mosaikfarbe=Color.FromRgb((byte)(r/(w*h)),(byte)(g/(w*h)),(byte)(b/(w*h)))).Value;
    }
    void Unterteilen(Rect[] zellen,Rect r,int anfang,int n){
        if(n==1){zellen[anfang]=r;return;}
        int links=Math.Max(1,Math.Min(n-1,(int)Math.Round(n*(.36+.28*zufall.NextDouble()))));
        double p=links/(double)n;
        if(r.Width>r.Height){
            double w=r.Width*p;
            Unterteilen(zellen,new Rect(r.X,r.Y,w,r.Height),anfang,links);
            Unterteilen(zellen,new Rect(r.X+w,r.Y,r.Width-w,r.Height),anfang+links,n-links);
        }else{
            double h=r.Height*p;
            Unterteilen(zellen,new Rect(r.X,r.Y,r.Width,h),anfang,links);
            Unterteilen(zellen,new Rect(r.X,r.Y+h,r.Width,r.Height-h),anfang+links,n-links);
        }
    }
    Zelle09[] Zellen(Blick[] bilder,Foto motiv,int form,bool wand){
        int n=bilder.Length;
        int spalten=Math.Max(1,(int)Math.Ceiling(Math.Sqrt(n*flaeche.Width/flaeche.Height)));
        int reihen=(int)Math.Ceiling(n/(double)spalten);
        double w=flaeche.Width/spalten,h=flaeche.Height/reihen;
        var zellen=new Zelle09[n];
        Rect[] organisch=form==4?new Rect[n]:null;
        if(organisch!=null)Unterteilen(organisch,flaeche,0,n);
        int mw,mh;var muster=Farben(motiv.Bild,48,out mw,out mh);
        var palette=wand?null:bilder.Select(b=>Mittel(b.Foto)).ToArray();
        var uebrig=Enumerable.Range(0,n).ToList();
        for(int i=0;i<n;i++){
            int reihe=i/spalten,spalte=i%spalten;
            double letzteBreite=reihe==reihen-1?flaeche.Width/(n-reihe*spalten):w;
            Rect r=new Rect(spalte*letzteBreite,reihe*h,letzteBreite+.35,h+.35);Geometry maske=null;
            if(form==1||form==2){
                double q=Math.Sqrt((i+.5)/n),winkel=i*2.39996323;
                if(form==1){double ring=Math.Max(1,Math.Floor(q*reihen*.6));q=ring/Math.Max(1,reihen*.6);}
                double x=flaeche.Width*(.5+.49*q*Math.Cos(winkel)),y=flaeche.Height*(.5+.49*q*Math.Sin(winkel));
                r=new Rect(x-w*.53,y-h*.53,w*1.06,h*1.06);maske=new EllipseGeometry(r);maske.Freeze();
            }else if(form==3){
                r.Offset((reihe%2==0?-.22:.22)*w,0);r.Inflate(w*.12,h*.13);
                maske=Vieleck(new[]{new Point(r.Left,r.Y+r.Height*.5),new Point(r.X+r.Width*.25,r.Top),new Point(r.X+r.Width*.75,r.Top),
                    new Point(r.Right,r.Y+r.Height*.5),new Point(r.X+r.Width*.75,r.Bottom),new Point(r.X+r.Width*.25,r.Bottom)});
            }else if(organisch!=null)r=organisch[i];
            if(maske==null){maske=new RectangleGeometry(r);maske.Freeze();}
            int pick=0;
            if(palette!=null){
                int x=Math.Max(0,Math.Min(mw-1,(int)((r.X+r.Width*.5)*mw/flaeche.Width))),y=Math.Max(0,Math.Min(mh-1,(int)((r.Y+r.Height*.5)*mh/flaeche.Height)));
                int at=4*(x+y*mw);double best=double.MaxValue;
                for(int j=0;j<uebrig.Count;j++){
                    var c=palette[uebrig[j]];double d=Math.Abs(c.R-muster[at+2])+Math.Abs(c.G-muster[at+1])+Math.Abs(c.B-muster[at]);
                    if(d<best){best=d;pick=j;}
                }
            }
            zellen[i]=new Zelle09{Bild=bilder[uebrig[pick]],Ort=r,Maske=maske};uebrig.RemoveAt(pick);
        }
        return zellen;
    }
    Rect Mosaikausschnitt(Schnitt s,double t,double z,bool wand){
        double zoom=wand?1.18+.10*Math.Sin(t*.22):z<8?6.6-4.45*Sanft(z/8):1+1.15*(1-Sanft((z-8)/8));
        double zielzoom=wand?1:Math.Max(flaeche.Width/s.Fokus.Ort.Width,flaeche.Height/s.Fokus.Ort.Height);
        double zielanteil=wand?0:Sanft((z-32)/8)*Sanft((50-z)/4);
        if(!wand&&z>=32)zoom=Math.Pow(zielzoom,zielanteil);
        double mitteX=flaeche.Width*(.5+.16*Math.Sin(t*.14)*Klammer(zoom-1));
        double mitteY=flaeche.Height*(.5+.15*Math.Cos(t*.11)*Klammer(zoom-1));
        if(!wand){
            mitteX+=(s.Fokus.Ort.X+s.Fokus.Ort.Width*.5-mitteX)*zielanteil;
            mitteY+=(s.Fokus.Ort.Y+s.Fokus.Ort.Height*.5-mitteY)*zielanteil;
        }
        return new Rect(mitteX-flaeche.Width/(2*zoom),mitteY-flaeche.Height/(2*zoom),flaeche.Width/zoom,flaeche.Height/zoom);
    }
    void Fotoflaeche(DrawingContext dc,Schnitt s,double t,double z){
        bool wand=s.Daten.Art==1;
        Bild(dc,s.Leitbild,flaeche,t);
        double startdeckung=wand?1:Sanft(z/8);
        var sichtbar=Mosaikausschnitt(s,t,z,wand);
        double zoom=flaeche.Width/sichtbar.Width;
        if(startdeckung<1)for(int i=0;i<s.Ursprung.Length;i++)Bild(dc,s.Fotos[i],s.Ursprung[i],t);
        dc.PushOpacity(startdeckung);
        dc.PushTransform(new MatrixTransform(zoom,0,0,zoom,-sichtbar.X*zoom,-sichtbar.Y*zoom));
        foreach(var k in s.Mosaik)if(k.Ort.IntersectsWith(sichtbar))Bild(dc,k.Bild,k.Ort,t,k.Maske);
        dc.Pop();dc.Pop();
        if(wand)return;
        double gesamt=Sanft((z-17)/7)*Sanft((34-z)/4)*.36;
        double voll=Sanft((z-35)/5)*Sanft((50-z)/4);
        if(gesamt>0){dc.PushOpacity(gesamt);Bild(dc,s.Leitbild,flaeche,t);dc.Pop();}
        if(voll>0){dc.PushOpacity(voll);Bild(dc,s.Leitbild,flaeche,t);dc.Pop();}
    }
    internal static int Auswaehlen(Foto alt,Foto neu,Kinoprogramm film,int variante){
        if(film.Uebergang!=8)return film.Uebergang;
        if(!film.IntelligenteUebergaenge||alt==null||alt.Info==null||neu.Info==null)return variante%8;
        var a=alt.Info;var b=neu.Info;
        if(a.Anzahl>0&&b.Anzahl>0||a.Aehnlich(b))return 0;
        double l1=.2126*a.R+.7152*a.G+.0722*a.B,l2=.2126*b.R+.7152*b.G+.0722*b.B;
        if(Math.Abs(l1-l2)>62)return 1;
        if(a.Horizont!=.5&&b.Horizont!=.5&&Math.Abs(a.Horizont-b.Horizont)<.19)return 7;
        if(a.Abstand(b)<44)return 1;
        if(a.Ziele.Count>0&&b.Ziele.Count>0)return 5;
        return variante%8;
    }
    void Ueberblenden(DrawingContext dc,Schnitt alt,Schnitt neu,double t,double p){
        Szene(dc,alt,t);
        Einblenden(dc,flaeche,neu.Uebergang,p,alt.Leitbild.Foto.Info,neu.Leitbild.Foto.Info,neu.Daten.Luma,
            ()=>Szene(dc,neu,t),()=>neu.Leitbild.Sichtbar(t,flaeche));
    }
    // Beide Oberflächen verwenden dieselben Übergänge. Das Layout bleibt beim jeweiligen Spieler.
    internal static void Einblenden(DrawingContext dc,Rect flaeche,int effekt,double p,Inhalt vorher,Inhalt danach,
        BitmapSource[] masken,Action zeichnen,Func<Rect> ausschnitt){
        dc.PushOpacity(p);
        if(effekt==0||effekt==6){
            var a=vorher;var b=danach;
            var x=a!=null&&a.Anzahl>0?a.Personen[0].X:a==null?.5:a.X;
            var y=b!=null&&b.Anzahl>0?b.Personen[0].X:b==null?.5:b.X;
            var ax=a!=null&&a.Anzahl>0?a.Personen[0].Y:a==null?.5:a.Y;
            var by=b!=null&&b.Anzahl>0?b.Personen[0].Y:b==null?.5:b.Y;
            double zoom=1+(effekt==6?.36:.14)*(1-p);
            var mat=new Matrix(zoom,0,0,zoom,-(zoom-1)*flaeche.Width*.5,-(zoom-1)*flaeche.Height*.5);
            if(effekt==0){mat.OffsetX+=(x-y)*(1-p)*flaeche.Width*.23;mat.OffsetY+=(ax-by)*(1-p)*flaeche.Height*.23;}
            dc.PushTransform(new MatrixTransform(mat));zeichnen();dc.Pop();
        }else if(effekt==1&&masken!=null){
            var b=new ImageBrush(masken[Math.Min(masken.Length-1,(int)Math.Round(p*(masken.Length-1)))]){Stretch=Stretch.Fill};
            dc.PushOpacityMask(b);zeichnen();dc.Pop();
        }else if(effekt==1||effekt==7||effekt==5){
            double winkel=effekt==5?.7:effekt==7?.96:.2;
            var maske=new LinearGradientBrush{StartPoint=new Point(0,.15),EndPoint=new Point(winkel,effekt==7?.84:.40)};
            var a=vorher;var b=danach;
            double delta=effekt==7&&a!=null&&b!=null?.27*(a.Horizont-b.Horizont):0;
            double rand=effekt==5?.13:.26,grenze=-rand+(1+rand*2)*p+delta*Math.Sin(Math.PI*p);
            maske.GradientStops.Add(new GradientStop(Colors.White,grenze-rand));
            maske.GradientStops.Add(new GradientStop(Colors.Transparent,grenze+rand));
            dc.PushOpacityMask(maske);zeichnen();dc.Pop();
            if(effekt==5){double x=flaeche.Width*p;dc.PushOpacity(.23*Math.Sin(p*Math.PI));
                dc.DrawRectangle(new LinearGradientBrush(Colors.Transparent,Color.FromArgb(180,204,238,251),18),null,new Rect(Math.Max(0,x-flaeche.Width*.16),0,flaeche.Width*.18,flaeche.Height));dc.Pop();}
        }else if(effekt==3){
            zeichnen();
            var weich=danach==null?null:danach.Weich;
            if(weich!=null){dc.PushOpacity(.6*Math.Sin(Math.PI*p));dc.DrawImage(weich,ausschnitt());dc.Pop();}
        }else zeichnen();
        dc.Pop();
        if(effekt==2||effekt==4){
            var farbe=effekt==2?Color.FromArgb(147,247,143,82):Color.FromArgb(190,255,124,39);
            Glut(dc,new Point(flaeche.Width*(1.12-.99*p),flaeche.Height*.36),flaeche.Width*.63,farbe,Math.Sin(p*Math.PI));
        }
    }
    static void Glut(DrawingContext dc,Point ort,double radius,Color farbe,double deckung){
        if(radius<=0||deckung<=0)return;
        var pinsel=new RadialGradientBrush(farbe,Color.FromArgb(0,farbe.R,farbe.G,farbe.B));
        dc.PushOpacity(Klammer(deckung));dc.DrawEllipse(pinsel,null,ort,radius,radius);dc.Pop();
    }
    void Licht(DrawingContext dc,double t,Foto f){
        var e=film.Atmosphaere;
        if(e[0]>0||e[8]>0){
            var rand=new Random((int)(t*15));double kraft=.0016*(e[0]+e[8]*.55);
            dc.PushOpacity(Klammer(kraft));
            for(int i=0;i<(film.Sparmodus?70:160);i++)dc.DrawEllipse(i%2==0?Brushes.White:Brushes.Black,null,new Point(rand.NextDouble()*flaeche.Width,rand.NextDouble()*flaeche.Height),Math.Max(.5,flaeche.Height*.0011),Math.Max(.45,flaeche.Height*.0007));
            dc.Pop();
        }
        var m=f==null?null:f.Info;
        if(e[1]>0&&m!=null&&m.Weich!=null){
            var b=new ImageBrush(m.Weich){Opacity=.0023*e[1],Stretch=Stretch.UniformToFill};dc.DrawRectangle(b,null,flaeche);
        }
        if(e[2]>0){
            var b=new RadialGradientBrush(Colors.Transparent,Color.FromArgb((byte)(e[2]*1.65),1,3,7)){RadiusX=.69,RadiusY=.68};dc.DrawRectangle(b,null,flaeche);
        }
        if(e[3]>0)for(int i=0;i<5;i++)Glut(dc,new Point(flaeche.Width*(.5+.5*Math.Sin(t*.13+i*3)),flaeche.Height*(.5+.5*Math.Cos(t*.09+i))),flaeche.Height*(.026+i*.008),Color.FromArgb(100,250,195,142),.007*e[3]);
        if(e[4]>0){dc.PushOpacity(.0034*e[4]);for(int i=0;i<15;i++)dc.DrawEllipse(Brushes.Cornsilk,null,
            new Point(flaeche.Width*(.5+.48*Math.Sin(i*2.7+t*.048)),flaeche.Height*(.5+.48*Math.Cos(i*4.1+t*.035))),1.2,1.2);dc.Pop();}
        if(e[5]>0){double x=.5+.4*Math.Cos(t*.17);for(int i=0;i<4;i++)Glut(dc,new Point(flaeche.Width*(x+(i-1)*.09),flaeche.Height*(.21+i*.13)),flaeche.Height*(.086-i*.015),Color.FromArgb(112,245,219,179),.006*e[5]);}
        if(e[6]>0&&m!=null)Glut(dc,new Point(flaeche.Width*.88,flaeche.Height*.90),flaeche.Height*.73,Color.FromArgb(118,(byte)m.R,(byte)m.G,(byte)m.B),.008*e[6]);
        if(e[7]>0){double h=flaeche.Height*.13*.01*e[7]*(.83+.14*Math.Sin(t*.44));dc.DrawRectangle(Brushes.Black,null,new Rect(0,0,flaeche.Width,h));dc.DrawRectangle(Brushes.Black,null,new Rect(0,flaeche.Height-h,flaeche.Width,h));}
        if(e[8]>0){dc.PushOpacity(.0008*e[8]*(.7+.3*Math.Sin(t*38)));dc.DrawRectangle(Brushes.SaddleBrown,null,flaeche);dc.Pop();}
    }
 }
}
