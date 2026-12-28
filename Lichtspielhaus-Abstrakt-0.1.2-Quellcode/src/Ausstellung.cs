using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Lichtspielhaus {
 internal sealed partial class Studio{
    bool wand,staffel;
    int kurs,dx,dy,letzteRoute=-1;
    double collageBis;
    Blick[] rand=new Blick[0];
    internal bool Wandfahrt{get{return wand;}}
    double Zyklus{get{return klein?Math.Min(25,opt.Galerie.Sekunden):opt.Galerie.Sekunden;}}
    double Vollbonus(Foto f){
        if(opt.Modus!=5||!opt.Galerie.Vollwahl||f.Info==null)return 0;
        return .72*f.Info.Wert+Math.Min(.84,f.Original/4200.0)+(f.Info.Anzahl>0?.16:0);
    }
    void Einflug(double jetzt){
        var g=opt.Galerie;
        wand=Schritt==Aktion.Layout&&Naechste.Phase==1;
        staffel=Schritt==Aktion.Layout&&Naechste.Phase==3;
        if(wand){
            Dauer=Zyklus*.30;
            kurs=g.Route;
            if(kurs==0){do{kurs=rng.Next(1,6);}while(kurs==letzteRoute);}
            letzteRoute=kurs;
            dx=kurs==2?0:rng.Next(2)==0?1:-1;
            dy=kurs==1||kurs==5?0:rng.Next(2)==0?1:-1;
            rand=Naechste.Rand.Select(Motiv).ToArray();
        }else rand=new Blick[0];
        if(staffel)Dauer=Zyklus*.10;
        if(Schritt==Aktion.Start||staffel||Schritt==Aktion.Layout&&!wand)
            collageBis=jetzt+(staffel?Dauer:0)+Zyklus*.40;
        if(Schritt==Aktion.Auf&&klein)Dauer=Math.Min(Dauer,1.6);
        if(Schritt==Aktion.Zu&&klein)Dauer=Math.Min(Dauer,1.6);
        if(EigeneRegie)Zeitplan(jetzt);
        if(wand)RaumStart();else wandBilder=null;
    }
    void Regieplan(Auftrag job,double t){
        double ab=t+Dauer;
        bool mix=opt.Galerie.Art==2;
        if(EigeneRegie)BestelleAbschnitt(job,t);
        else
        if(Schritt==Aktion.Auf){
            job.Art=Aktion.Zu;job.Phase=2;job.Index=Haupt;
            Wann=ab+Math.Max(1.0,Zyklus*.20-2*Dauer);
        }else if(wand&&opt.Vollbilder){
            job.Art=Aktion.Auf;job.Index=Titelbild();Wann=ab+.04;
        }else if(mix&&(wand||Schritt==Aktion.Zu)){
            job.Art=Aktion.Layout;job.Phase=3;job.Ziel=Math.Min(opt.Maximum,Math.Max(5,opt.Minimum));Wann=ab+.04;
        }else if(mix&&Math.Max(ab+.15,fotoBei)+opt.Dauer<collageBis){
            job.Art=Aktion.Foto;job.Index=Zufall(-1);Wann=Math.Max(ab+.15,fotoBei);
        }else{
            job.Art=Aktion.Layout;job.Phase=1;
            job.Ziel=mix?opt.Maximum:(Anzahl==opt.Maximum?opt.Minimum:opt.Maximum);
            Wann=mix?Math.Max(ab+.04,collageBis):ab+.035;
        }
        if(job.Art==Aktion.Layout&&a.Uebernahme!=2)
            job.Fotos=job.Fotos.OrderBy(f=>mitgenommen.Contains(f.Name)).ThenBy(f=>f.Name==letzterStar)
                .ThenByDescending(f=>abSzene[f.Name]).ThenBy(f=>rng.Next()).ToList();
        Naechste=job;
    }
    // Move a viewport over adjacent panels. Each panel keeps its own live layout
    // and each image evaluates its individual camera using the same clock.
    void Flug(DrawingContext dc,double t,double u){
        u=Math.Max(0,Math.Min(1,u));double p=Blick.Weich(u);
        if(wandBilder!=null&&wandBilder.Length>1){Raumfahrt(dc,t,u);return;}
        double hub=Math.Sin(Math.PI*u);hub*=hub;
        double skala=1-(kurs==5?.46:kurs==4?.31:.22)*hub;
        double x=dx*p,y=dy*p;
        if(kurs==4){x+=.14*hub*Math.Sin(2*Math.PI*u);y-=.16*hub*Math.Cos(2*Math.PI*u);}
        double bw=breite*skala,bh=hoehe*skala;
        Alt.Berechnen(t);

        for(int j=-2;j<=2;j++)for(int i=-2;i<=2;i++){
            var seite=new Rect((breite-bw)*.5+(i-x)*bw,(hoehe-bh)*.5+(j-y)*bh,bw,bh);
            bool her=i==0&&j==0,hin=i==dx&&j==dy;

            if(!seite.IntersectsWith(bildschirm))continue;
            dc.PushTransform(new MatrixTransform(skala,0,0,skala,seite.X,seite.Y));
            if(her||hin){
                var f=her?Alt:Raster;var gruppe=her?Vorher:Fotos;
                for(int n=0;n<gruppe.Length;n++){
                    Rect r=Fuge(InPixel(f.Felder[n]));
                    if(r.Right< -seite.X/skala||r.Left>(breite-seite.X)/skala||r.Bottom< -seite.Y/skala||r.Top>(hoehe-seite.Y)/skala)continue;
                    Bild(dc,gruppe[n],r,t);
                }
            }else{
                var a=rand.Length>0?rand:Fotos;
                int id=dx==0?(i+1)/2+2*Math.Abs(j):dy==0?(j+1)/2+2*Math.Abs(i):
                    ((i*dx+2)+3*(j*dy+2))%7;
                var b=a[Math.Abs(id)%a.Length];
                var region=bildschirm;region.Inflate(-spalt*.5,-spalt*.5);
                Kinobild(dc,b,region,t,.22*hub,0);
            }
            dc.Pop();
        }
    }
    static SolidColorBrush Farbe(Color c){var b=new SolidColorBrush(c);b.Freeze();return b;}
    static Color Mischung(Color a,Color b,double p){
        return Color.FromRgb((byte)(a.R+(b.R-a.R)*p),(byte)(a.G+(b.G-a.G)*p),(byte)(a.B+(b.B-a.B)*p));
    }
    static Color Mittel(Blick[] alle){
        if(alle==null||alle.Length==0)return Color.FromRgb(22,28,35);
        double r=0,g=0,b=0;int n=0;
        foreach(var f in alle)if(f.Foto.Info!=null){var v=f.Foto.Info;r+=v.R;g+=v.G;b+=v.B;n++;}
        return n==0?Colors.Black:Color.FromRgb((byte)(r/n),(byte)(g/n),(byte)(b/n));
    }
    void Weichbild(DrawingContext dc,Blick[] gruppe,double st){
        if(gruppe==null||gruppe.Length==0)return;var f=gruppe[0].Foto;
        if(f.Info==null||f.Info.Weich==null)return;
        double w=Math.Max(breite,f.Ratio*hoehe);double h=w/f.Ratio;
        dc.PushOpacity(st*.68);dc.DrawImage(f.Info.Weich,new Rect((breite-w)/2,(hoehe-h)/2,w,h));dc.Pop();
    }
    void Hintergrund(DrawingContext dc,double t,double p){
        var g=opt.Galerie;
        if(opt.Modus!=5||g.Untergrund==0){dc.DrawRectangle(Brushes.Black,null,bildschirm);return;}
        var grund=Galerie.Ton(g.Farbe);Brush pinsel=Farbe(grund);
        Color mittel=Mischung(Mittel(Vorher),Mittel(Fotos),p);
        switch(g.Untergrund){
            case 1:pinsel=Brushes.White;break;
            case 3:pinsel=Farbe(mittel);break;
            case 5:pinsel=new LinearGradientBrush(Mischung(grund,mittel,.85),Mischung(Colors.Black,grund,.53),35+60*Math.Sin(t*.12));break;
            case 6:pinsel=new RadialGradientBrush(Mischung(mittel,Colors.White,.18),grund){RadiusX=.76,RadiusY=.8};break;
        }
        dc.DrawRectangle(pinsel,null,bildschirm);
        if(g.Untergrund==4){Weichbild(dc,Vorher,1-p);Weichbild(dc,Fotos,p);}
    }
    void Kinobild(DrawingContext dc,Blick b,Rect feld,double t,double weich,double extra){
        if(feld.Width<.1||feld.Height<.1)return;
        var g=opt.Galerie;double m=Math.Min(breite,hoehe);
        var r=feld;
        double offen=Math.Min(1,Math.Max(0,(1-Math.Min(feld.Width/breite,feld.Height/hoehe))*4));
        double tiefe=(.5+.5*Math.Sin(b.Bewegung.phase*4.157))*2-1;
        double kurve=staffel?Math.Pow(Math.Sin(Math.PI*Math.Min(1,Math.Max(0,(t-start)/Math.Max(.1,Dauer)))),2):0;
        double par=g.Staerke*.01*offen*(g.Art==2?.21+.79*kurve:1);
        double k=m/1080,rand=Math.Min(g.Breite*k*offen,Math.Min(feld.Width,feld.Height)*.16);
        bool gedreht=g.Rahmen==7&&offen>0;
        if(g.Art!=0&&opt.Bewegung&&opt.Regisseur.Effekte[0]>0){
            double v=offen*opt.Regisseur.Effekt(0)*.023*(1-Math.Cos((t-b.Bewegung.Beginn)*.72*b.Bewegung.zoomTempo));
            r.Inflate(-r.Width*v,-r.Height*v);
        }
        if(par>0){
            double v=par*(.062-.026*tiefe)*Math.Min(r.Width,r.Height);
            r.Inflate(-v,-v);
            double bewegung=opt.Bewegung?1:0;
            r.Offset(m*.033*par*tiefe*Math.Sin(t*.22)*bewegung,m*.027*par*tiefe*Math.Cos(t*.17)*bewegung);
            if(g.Weich&&tiefe<0)weich=Math.Min(1,weich+par*(-tiefe)*.42);
        }
        if(gedreht){
            double plus=Math.Min(r.Width,r.Height)*.024*offen;
            r.Inflate(plus,plus);
            dc.PushTransform(new RotateTransform((4.8*tiefe+Math.Sin(t*.24+b.Bewegung.phase)*(opt.Bewegung?.85:0))*offen,r.X+r.Width*.5,r.Y+r.Height*.5));
        }
        int art=g.Rahmen;
        if(art==0&&par==0){InhaltZeichnen(dc,b,r,t,weich,extra);return;}
        double radius=art==3?Math.Min(Math.Min(r.Width,r.Height)*.38,g.Radius*k*offen):0;
        if(art!=0&&art!=7){double luft=Math.Min(Math.Min(r.Width,r.Height)*.08,rand*.45);r.Inflate(-luft,-luft);}
        if((art>=3||par>0)&&g.Schatten>0){
            for(int j=4;j>0;j--){
                double v=k*j*2.7*offen;var sch=r;sch.Inflate(v,v);sch.Offset(0,1.1*v);
                dc.DrawRoundedRectangle(Farbe(Color.FromArgb((byte)(g.Schatten*.38*offen),0,0,0)),null,sch,radius+v,radius+v);
            }
        }
        if(art==1||art==2||art>=5){
            dc.PushOpacity(g.Deckkraft*.01);
            dc.DrawRectangle(art==2?Brushes.Black:art==5?Brushes.FloralWhite:Brushes.White,null,r);dc.Pop();
            double d=Math.Min(rand*(art==5?1.5:1),Math.Min(r.Width,r.Height)*.18);
            r.Inflate(-d,-d);if(art==6)r.Height-=Math.Min(d*1.72,r.Height*.3);
        }
        if(radius>0)dc.PushClip(new RectangleGeometry(r,radius,radius));
        InhaltZeichnen(dc,b,r,t,weich,extra);
        if(radius>0)dc.Pop();
        if(gedreht)dc.Pop();
    }
 }
}
