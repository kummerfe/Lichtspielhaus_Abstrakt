using System;
using System.Windows;
using System.Windows.Media;
using System.Linq;

namespace Lichtspielhaus {
 internal sealed partial class Studio {
    internal int effekt=-1;
    internal string Effektname{get{return effekt<0?"":Filmstil.Namen[effekt];}}
    void InhaltZeichnen(DrawingContext dc,Blick b,Rect feld,double t,double weich,double extra){
        if(feld.Width<.04||feld.Height<.04)return;
        var bild=b.Sichtbar(t,feld);var info=b.Foto.Info;
        if(extra>0&&!opt.Regisseur.Grenze&&(info==null||info.Anzahl==0)&&bild.Width>=feld.Width&&bild.Height>=feld.Height){
            double x=feld.X+feld.Width*.5,y=feld.Y+feld.Height*.5;
            bild=new Rect(x+(bild.X-x)*(1+extra),y+(bild.Y-y)*(1+extra),bild.Width*(1+extra),bild.Height*(1+extra));
        }
        dc.PushClip(new RectangleGeometry(feld));
        dc.DrawRectangle(Brushes.Black,null,feld);
        if(info!=null&&info.Weich!=null&&(info.Anzahl>0||opt.Regisseur.Grenze)&&(bild.Width<feld.Width||bild.Height<feld.Height)&&!b.Ganz){
            double w=Math.Max(feld.Width,feld.Height*b.Foto.Ratio),h=w/b.Foto.Ratio;
            dc.PushOpacity(.62);
            dc.DrawImage(info.Weich,new Rect(feld.X+(feld.Width-w)*.5,feld.Y+(feld.Height-h)*.5,w,h));dc.Pop();
        }
        dc.DrawImage(b.Foto.Bild,bild);
        if(weich>0&&info!=null&&info.Weich!=null){
            dc.PushOpacity(weich);dc.DrawImage(info.Weich,bild);dc.Pop();
            dc.PushOpacity(.38*weich);dc.DrawRectangle(Brushes.Black,null,feld);dc.Pop();
        }
        dc.Pop();
    }
    void KinoUebergang(DrawingContext dc,double t,Rect kern,double p){
        double bogen=Math.Sin(Math.PI*p);
        double cx=kern.X+kern.Width*.5,cy=kern.Y+kern.Height*.5;
        if(p<1)for(int i=0;i<Anzahl;i++){
            if(i==Haupt)continue;
            var r=InPixel(Raster.Felder[i]);
            double dx=(r.X+.5*r.Width-cx)/breite,dy=(r.Y+.5*r.Height-cy)/hoehe;
            double dist=Math.Sqrt(dx*dx+dy*dy);
            double grad=0,zoom=0;
            switch(effekt){
                case 2:
                    double welle=Sanft((p-.33*dist)/.76);
                    zoom=.19*Math.Pow(Math.Sin(Math.PI*welle),2);
                    grad=Math.Min(.38,zoom*2);
                    r=Drucken(r,kern,welle*.38);break;
                case 3:grad=Math.Min(1,p*2.35);break;
                case 4:zoom=.32*p;break;
                case 5:
                    var flaeche=Fuge(r);
                    Kinobild(dc,Fotos[i],flaeche,t,bogen*.8,0);
                    double weg=Sanft((p-.12*(i%3))/.76);
                    if(Math.Abs(dx)>Math.Abs(dy))r.Offset(Math.Sign(dx)*weg*breite*.48,0);
                    else r.Offset(0,Math.Sign(dy)*weg*hoehe*.48);
                    break;
            }
            Kinobild(dc,Fotos[i],Fuge(r),t,grad,zoom);
        }
        var ziel=Blick.Mix(Fuge(kern),bildschirm,p);
        if(effekt==4){
            double sprung=1-Math.Pow(1-p,1.42);
            ziel=Blick.Mix(Fuge(kern),bildschirm,sprung);
        }
        Kinobild(dc,Fotos[Haupt],ziel,t,0,effekt==4?.165*bogen:0);
    }
    internal void Live(Optionen neu,double uhr){
        if(Fotos==null||opt.Modus!=5)return;
        opt.Film=neu.Film.Kopie();opt.Zoom=neu.Zoom;opt.Schwenk=neu.Schwenk;
        opt.Bewegung=neu.Bewegung;opt.Tempo=neu.Tempo;opt.Einpassen=neu.Einpassen;opt.DauerZehntel=neu.DauerZehntel;
        opt.Bildrate=neu.Bildrate;opt.Grenzen=neu.Grenzen;
        Raster.Staerke(neu.Grenzen);
        foreach(var b in Fotos)b.Anpassen(opt,rng,uhr);
    }
    internal void Beispiel(int kamera,double zeit){
        if(Fotos==null)return;
        foreach(var b in Fotos)b.Anpassen(opt,rng,zeit,kamera);
    }
    internal int Gesichter{get{return Fotos==null?0:Fotos.Sum(b=>b.Foto.Info==null?0:b.Foto.Info.Anzahl);}}
    internal string Muster{get{return Fotos==null?"":String.Join(" · ",Fotos.Select(x=>x.Bewegung.Typ<0?"":Filmstil.Kameras[x.Bewegung.Typ]).Distinct());}}
 }
}
