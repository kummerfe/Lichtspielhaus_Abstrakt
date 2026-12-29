using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Lichtspielhaus {
 // A photo carries its motion across layouts. Both phases follow absolute seconds,
 // with slowly changing speeds, so no scene boundary has to reset the movement.
 internal sealed partial class Fahrt {
    internal readonly bool organisch;
    internal readonly double staerke,phase,geschwindigkeit,zoomPhase,zoomTempo,richtung;
    internal Fahrt(Optionen opt,Random random){
        organisch=opt.Modus==4;
        staerke=!opt.Bewegung||opt.Tempo==0?0:opt.Tempo==1?.56:opt.Tempo==3?1.46:1;
        phase=random.NextDouble()*2*Math.PI;
        geschwindigkeit=(.205+.091*random.NextDouble())*(random.Next(2)==0?1:-1)*opt.Schwenk*.01;
        richtung=random.Next(2)==0?1:-1;
        zoomPhase=random.NextDouble()*2*Math.PI;
        zoomTempo=(.21+.101*random.NextDouble())*opt.Zoom*.01;
    }
 }
 internal sealed class Blick {
    internal readonly Foto Foto;
    internal readonly Rect Feld;
    internal Fahrt Bewegung;
    internal bool Ganz {get{return ganz;}}
    Fahrt zuvor;double seit;bool vorherGanz;
    internal void Anpassen(Optionen opt,Random rng,double zeit,int muster=-1){
        zuvor=Bewegung;seit=zeit;vorherGanz=ganz;ganz=opt.Einpassen==1;
        Bewegung=new Fahrt(opt,rng,Foto,zeit);
        if(muster>=0)Bewegung.Typ=muster;
    }
    bool ganz;
    readonly double basis,hub,grenze,k;
    internal Blick(Foto foto,Rect feld,Optionen opt,Random random)
        :this(foto,feld,opt,new Fahrt(opt,random)){}
    internal Blick(Foto foto,Rect feld,Optionen opt,Fahrt bewegung){
        Foto=foto;Feld=feld;Bewegung=bewegung;
        ganz=opt.Einpassen==1;
        k=bewegung.geschwindigkeit==0?0:bewegung.staerke;
        double z=bewegung.zoomTempo==0?0:bewegung.staerke;
        hub=(ganz?.028:.041)*z;
        grenze=ganz?1-.027*k:1+.036*k;
        basis=ganz?grenze-hub:grenze+hub;
    }
    internal static double Weich(double t){
        if(t<=0)return 0;if(t>=1)return 1;
        return t*t*(3-2*t);
    }
    internal static Rect Mix(Rect a,Rect b,double x){
        if(x<=0)return a;if(x>=1)return b;
        return new Rect(a.X+(b.X-a.X)*x,a.Y+(b.Y-a.Y)*x,
            a.Width+(b.Width-a.Width)*x,a.Height+(b.Height-a.Height)*x);
    }
    internal Rect Sichtbar(double t){return Sichtbar(t,Feld);}
#if ABSTRAKT
    internal Ausschnitt Ausschnitt;
    internal Rect Sichtbar(double t,Rect r){
        if(Ausschnitt==null)return Kamerabild(t,r);
        if(Ausschnitt.Kamera==0)return Tafel.AusschnittBild(Foto.Bild,r,Ausschnitt,ganz);
        return Collagen.Ausschnitt(Kamerabild(t,r),r,Ausschnitt);
    }
    Rect Kamerabild(double t,Rect r){
#else
    internal Rect Sichtbar(double t,Rect r){
#endif
        if(Bewegung.Typ>=0){var neu=Bewegung.Kino(Foto,r,t,ganz);
            if(zuvor!=null&&t-seit<.75)return Mix(zuvor.Kino(Foto,r,t,vorherGanz),neu,Weich((t-seit)/.75));
            zuvor=null;return neu;
        }
        double b=r.Width,a=r.Height,ratio=Foto.Ratio;
        // A smooth maximum avoids a sudden scale reversal when a moving frame
        // crosses the aspect ratio of the source. Never stretch a photograph.
        double ideal=a*ratio;
        double d=b-ideal,u=.028*Math.Min(b,ideal),gr=Math.Sqrt(d*d+u*u);
        double breite=(b+ideal+(ganz?-gr:gr))*.5,hoehe=breite/ratio;
        double wegX=Math.Min(.050*b*k,Math.Abs(breite*grenze-b)*.425);
        double wegY=Math.Min(.043*a*k,Math.Abs(hoehe*grenze-a)*.425);
        double v=Bewegung.phase+t*Bewegung.geschwindigkeit;
        double z=Bewegung.zoomPhase+t*Bewegung.zoomTempo;
        if(Bewegung.organisch){
            v+=.43*Math.Sin(.72*v+1.6)+.25*Math.Cos(.41*v);
            z+=.36*Math.Sin(.67*z-.9)+.22*Math.Sin(.4*z);
        }
        double winkel=v+.38*Math.Sin(.68*v)+.19*Math.Sin(1.34*v);
        double zoom=basis+hub*Math.Sin(z+.37*Math.Sin(.82*z)+.12*Math.Sin(1.76*z));
        double x=r.X+b*.5+wegX*Math.Cos(winkel),y=r.Y+a*.5+wegY*Bewegung.richtung*Math.Sin(winkel);
        double w=breite*zoom,h=hoehe*zoom;
        return new Rect(x-w*.5,y-h*.5,w,h);
    }
 }
 internal sealed partial class Regie:FrameworkElement {
    internal readonly Studio Pro;
    internal readonly Filmregie09 Film09;
    readonly Optionen opt;
    readonly Random rng;
    readonly Rect flaeche;
    readonly double spalt;
    readonly bool klein;
    Blick[] alt,neu;
    internal Foto Erstes{get{return Film09!=null?Film09.Motiv(zeit):neu==null||neu.Length==0?null:neu[0].Foto;}}
    Blick von,nach;
    Raster vorherRaster,raster;
    double zeit,start,dauer,versatz;
    int nummer;
    internal bool Verbunden{get{return Pro!=null?Pro.Gross:von!=null;}}
    internal int Anzahl{get{return Film09!=null?Film09.Anzahl(zeit):Pro!=null?Pro.Anzahl:neu==null?0:neu.Length;}}
    internal int Szenen{get{return Film09!=null?Film09.Szenen:Pro!=null?Pro.Szenen:nummer;}}
    internal double Dauer{get{return Film09!=null?2.6:Pro!=null?Pro.Dauer:dauer;}}
    internal Regie(Optionen optionen,int seed,int w,int h,bool vorschau){
        opt=optionen;rng=new Random(seed);klein=vorschau;
        Width=w;Height=h;flaeche=new Rect(0,0,w,h);ClipToBounds=true;
        spalt=opt.Abstand*Math.Max(.3,Math.Min(w,h)/1080.0);
        if(opt.Kino09.Aktiv)Film09=new Filmregie09(opt,seed,w,h,klein);
        else if(opt.Modus>=4)Pro=new Studio(opt,seed,w,h,spalt,klein);
        RenderOptions.SetBitmapScalingMode(this,opt.Bewegung||opt.Modus>=3?BitmapScalingMode.Linear:BitmapScalingMode.HighQuality);
        RenderOptions.SetEdgeMode(this,EdgeMode.Aliased);
    }
    static bool Gleich(Blick b,Foto f){return String.Equals(b.Foto.Name,f.Name,StringComparison.OrdinalIgnoreCase);}
    public void Beginnen(List<Foto> fotos,double intervall,double jetzt){
        if(Pro!=null){zeit=jetzt;Pro.Nehmen(fotos,jetzt);InvalidateVisual();return;}
        alt=neu;nummer++;start=zeit=jetzt;von=null;nach=null;
        bool lebt=opt.Modus==3;
        bool verbinden=alt!=null && (lebt || (opt.Modus==0 && (opt.Wechsel==3 || (opt.Wechsel==0&&opt.Bewegung))));
        bool teilt=verbinden&&alt.Length==1&&fotos.Count>1&&Gleich(alt[0],fotos[0]);
        Rect[] plan;
        if(lebt){
            vorherRaster=raster;
            if(alt==null||alt.Length==1)versatz=rng.NextDouble()*Math.PI*2;
            raster=new Raster(flaeche.Width,flaeche.Height,spalt,versatz,opt.Grenzen);
            raster.Planen(fotos);plan=raster.Felder(zeit);
        }else plan=Mosaik.Plan(fotos,flaeche.Width,flaeche.Height,rng,spalt,teilt);
        neu=new Blick[fotos.Count];
        for(int i=0;i<fotos.Count;i++){
            Foto f=fotos[i];
            var vorher=alt==null?null:alt.FirstOrDefault(b=>Gleich(b,f));
            neu[i]=new Blick(f,plan[i],opt,vorher==null?new Fahrt(opt,rng):vorher.Bewegung);
        }
        if(teilt){von=alt[0];nach=neu[0];}
        else if(verbinden&&neu.Length==1&&alt.Length>1){
            von=alt.FirstOrDefault(b=>Gleich(b,fotos[0]));if(von!=null)nach=neu[0];
        }
        dauer=alt==null?.5:opt.Dauer;
        InvalidateVisual();
    }
    public void Zeit(double jetzt){
        if(Film09!=null){if(jetzt>zeit){zeit=jetzt;InvalidateVisual();}return;}
        if(Pro!=null){if(jetzt>zeit){zeit=jetzt;InvalidateVisual();}return;}
        if(neu==null||jetzt<=zeit)return;
        if(!opt.Bewegung&&zeit-start>=dauer&&(opt.Modus!=3||opt.Grenzen==0))return;
        zeit=jetzt;
        if(zeit-start>=dauer){alt=null;von=null;nach=null;vorherRaster=null;}
        InvalidateVisual();
    }
    internal static void Bild(DrawingContext dc,Foto foto,Rect rand,Rect bild){
        dc.PushClip(new RectangleGeometry(rand));
        dc.DrawRectangle(Brushes.Black,null,rand);
        dc.DrawImage(foto.Bild,bild);
        dc.Pop();
    }
    void Alle(DrawingContext dc,Blick[] folge,Blick ausnahme=null){
        dc.DrawRectangle(Brushes.Black,null,flaeche);
        foreach(var b in folge)if(b!=ausnahme)Bild(dc,b.Foto,b.Feld,b.Sichtbar(zeit));
    }
    void Lebendig(DrawingContext dc,double p){
        // Keep all shared slot edges in sync. Animate each actual crop at live time.
        double f=Blick.Weich(p);
        var neuPlan=raster.Felder(zeit);
        var altPlan=vorherRaster==null?null:vorherRaster.Felder(zeit);
        dc.DrawRectangle(Brushes.Black,null,flaeche);
        if(Verbunden){
            bool schrumpft=neu.Length>1;
            var gruppe=schrumpft?neu:alt;
            var schnitt=schrumpft?neuPlan:altPlan;
            Rect kachel=flaeche;
            for(int i=0;i<gruppe.Length;i++){
                var r=raster.MitAbstand(schnitt[i]);
                if(gruppe[i]==(schrumpft?nach:von)){kachel=r;continue;}
                Bild(dc,gruppe[i].Foto,r,gruppe[i].Sichtbar(zeit,r));
            }
            var feld=schrumpft?Blick.Mix(flaeche,kachel,f):Blick.Mix(kachel,flaeche,f);
            var groesser=von.Foto.Bild.PixelWidth>nach.Foto.Bild.PixelWidth?von:nach;
            Bild(dc,groesser.Foto,feld,groesser.Sichtbar(zeit,feld));return;
        }
        if(nummer==1&&p<1)dc.PushOpacity(f);
        int n=Math.Max(alt==null?0:alt.Length,neu.Length);
        for(int i=0;i<n;i++){
            Rect r=raster.MitAbstand(altPlan==null?neuPlan[i]:Blick.Mix(altPlan[i],neuPlan[i],f));
            if(r.Width<.01||r.Height<.01)continue;
            var a=alt!=null&&i<alt.Length?alt[i]:null;
            var b=i<neu.Length?neu[i]:null;
            var sichtbar=b??a;
            if(a!=null&&b!=null&&!Gleich(a,b.Foto)){
                Bild(dc,a.Foto,r,a.Sichtbar(zeit,r));
                dc.PushOpacity(f);
                Bild(dc,b.Foto,r,b.Sichtbar(zeit,r));dc.Pop();
            }else Bild(dc,sichtbar.Foto,r,sichtbar.Sichtbar(zeit,r));
        }
        if(nummer==1&&p<1)dc.Pop();
    }
    internal void Zeichnen(DrawingContext dc){
        if(Film09!=null){Film09.Zeichnen(dc,zeit);return;}
        if(Pro!=null){Pro.Zeichnen(dc,zeit);return;}
        if(neu==null)return;
        double p=(zeit-start)/dauer;
        if(opt.Modus==3){Lebendig(dc,p);return;}
        if(p>=1){Alle(dc,neu);return;}
        if(Verbunden){
            if(neu.Length>1)Alle(dc,neu,nach);else Alle(dc,alt,von);
            double f=Blick.Weich(p);
            var feld=Blick.Mix(von.Feld,nach.Feld,f);
            var ausschnitt=Blick.Mix(von.Sichtbar(zeit),nach.Sichtbar(zeit),f);
            var gross=von.Foto.Bild.PixelWidth>nach.Foto.Bild.PixelWidth?von.Foto:nach.Foto;
            Bild(dc,gross,feld,ausschnitt);return;
        }
        if(alt==null)dc.DrawRectangle(Brushes.Black,null,flaeche);
        else Alle(dc,alt);
        bool folge=opt.Wechsel==2||((opt.Wechsel==0||opt.Wechsel==3)&&nummer%3!=0);
        if(alt==null || !folge || neu.Length==1){
            dc.PushOpacity(Blick.Weich(p));Alle(dc,neu);dc.Pop();
        }else{
            for(int i=0;i<neu.Length;i++){
                var k=neu[i];var r=k.Feld;
                double ort=(r.X+r.Width*.5)/flaeche.Width*.72+(r.Y+r.Height*.5)/flaeche.Height*.28;
                if(nummer%2==1)ort=1-ort;
                double deckung=Blick.Weich((p-.43*ort)/.57);
                if(deckung<=0)continue;
                dc.PushOpacity(deckung);
                if(spalt>0)dc.DrawRectangle(Brushes.Black,null,Rect.Inflate(r,spalt*.50,spalt*.50));
                Bild(dc,k.Foto,r,k.Sichtbar(zeit));dc.Pop();
            }
        }
    }
    protected override void OnRender(DrawingContext dc){Zeichnen(dc);}
 }
}
