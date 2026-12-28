using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Lichtspielhaus {
 internal sealed partial class Studio {
    Blick[] wandBilder;
    Rect[] positionen;
    int reisen;
    bool tunnel;
    void RaumStart(){
        var d=opt.Regisseur;
        reisen++;
        tunnel=d.Effekte[7]>0&&(d.Effekte[6]==0||reisen%2==0);
        var gruppe=Vorher.Concat(Fotos).Concat(rand).GroupBy(x=>x.Foto.Name,StringComparer.OrdinalIgnoreCase)
            .Select(g=>g.First()).ToList();
        int n=Math.Min(d.Anzahl,gruppe.Count);
        if(n<2){wandBilder=null;return;}
        int zeilen=Math.Max(1,Math.Min(n,(int)Math.Round(Math.Sqrt(n*1.65*hoehe/breite))));
        var felder=new List<Rect>();
        int rest=n;
        for(int j=0;j<zeilen;j++){
            int spalten=(int)Math.Ceiling(rest/(double)(zeilen-j));double x=0;
            double h=hoehe/zeilen;
            for(int i=0;i<spalten;i++){
                double delta=i+1==spalten&&spalten%2!=0?0:((i+j+reisen)%2==0?.15:-.15);
                double w=(1+delta)*breite/spalten;
                felder.Add(new Rect(x+w*.5-breite*.5,h*(j+.5)-hoehe*.5,w,h));x+=w;
            }
            rest-=spalten;
        }
        wandBilder=new Blick[n];positionen=felder.ToArray();
        for(int i=0;i<n;i++){
            var r=felder[i];var wahl=d.Hochformat?gruppe.OrderBy(b=>Math.Abs(Math.Log(b.Foto.Ratio*r.Height/r.Width))).First():gruppe[0];
            wandBilder[i]=wahl;gruppe.Remove(wahl);
        }
    }
    void Wandebene(DrawingContext dc,Form form,Blick[] bilder,double t){
        form.Berechnen(t);
        for(int i=0;i<bilder.Length;i++)Bild(dc,bilder[i],Fuge(InPixel(form.Felder[i])),t);
    }
    // Project the vertical edges of the cylindrical wall onto the viewing plane.
    // Thin affine strips share edges and sample a single, continuously moving crop.
    void Projektion(DrawingContext dc,Blick b,double t,double x,double y,double z,double w,double h,double yaw,double focus,double alpha){
        double sin=Math.Sin(yaw),cos=Math.Cos(yaw);
        double links=x-w*cos*.5,rechts=x+w*cos*.5;
        double z1=z-w*sin*.5,z2=z+w*sin*.5;
        double f1=focus/Math.Max(.12*focus,focus+z1),f2=focus/Math.Max(.12*focus,focus+z2);
        double l=breite*.5+links*f1,r=breite*.5+rechts*f2;
        if(r<=0||l>=breite||r<=l+.2||alpha<.003)return;
        if(Math.Max((y+h*.5)*f1,(y+h*.5)*f2)<-hoehe*.5||Math.Min((y-h*.5)*f1,(y-h*.5)*f2)>hoehe*.5)return;
        int n=Math.Min(klein?4:9,1+(int)(Math.Abs(f2-f1)*h/3));
        Rect feld=new Rect(0,0,w,h),bild=b.Sichtbar(t,feld);
        dc.PushOpacity(alpha);
        for(int i=0;i<n;i++){
            double a=i/(double)n,c=(i+1)/(double)n;
            double f=focus/Math.Max(.12*focus,focus+z1+(z2-z1)*a);
            double g=focus/Math.Max(.12*focus,focus+z1+(z2-z1)*c);
            double px=breite*.5+(links+(rechts-links)*a)*f,ende=breite*.5+(links+(rechts-links)*c)*g;
            if(ende<=px)continue;
            double bx=(ende-px)*n/w,by=y*(g-f)*n/w,fy=(f+g)*.5;
            dc.PushTransform(new MatrixTransform(bx,by,0,fy,px-bx*w*a,hoehe*.5+y*f-by*w*a-fy*h*.5));
            dc.PushClip(new RectangleGeometry(new Rect(w*a,0,w/n+(i+1<n?.65:0),h)));
            if(bild.Width<w||bild.Height<h){
                dc.DrawRectangle(Brushes.Black,null,feld);
                if(b.Foto.Info!=null&&b.Foto.Info.Weich!=null){dc.PushOpacity(.52);dc.DrawImage(b.Foto.Info.Weich,feld);dc.Pop();}
            }
            dc.DrawImage(b.Foto.Bild,bild);
            dc.Pop();dc.Pop();
        }
        dc.Pop();
    }
    void Raumfahrt(DrawingContext dc,double t,double u){
        var d=opt.Regisseur;double p=u+(Sanft(u)-u)*.01*d.Anlauf;
        double alpha=Sanft(u/.185)*Sanft((1-u)/.185);
        if(alpha<1)Wandebene(dc,u<.5?Alt:Raster,u<.5?Vorher:Fotos,t);
        if(alpha==0)return;
        dc.PushOpacity(alpha);
        var mittel=Mittel(wandBilder);
        dc.DrawRectangle(Farbe(Mischung(mittel,Colors.Black,.76)),null,bildschirm);
        Weichbild(dc,wandBilder,.27);
        double zentrum=(p-.5)*2,s=Math.Sin(Math.PI*p);
        double geschw=.35+.013*d.Tempo;
        double wellen=p*Math.PI*(1.15+.018*d.Tempo);
        double xx=-dx*zentrum*.36,yy=-dy*zentrum*.35;
        if(kurs==4){xx+=.13*Math.Sin(wellen);yy+=.14*Math.Cos(1.33*wellen);}
        if(kurs==6){xx=-dx*.26*Math.Sin(p*Math.PI);yy=dy*.29*Math.Cos(p*Math.PI*.65);}
        if(opt.Reise==5){
            double reise=(reisen%2==1?-1:1)*.52*zentrum;
            if(!opt.Hauptschirm.IsEmpty&&opt.Hauptschirm.Width>opt.Hauptschirm.Height){yy=reise;xx*=.16;}
            else{xx=reise;yy*=.17;}
        }
        double scale=.94+(kurs==5?1.82:.86)*(1-s)+.042*Math.Sin(1.7*wellen);
        double focus=breite*1.13;
        double orbit=tunnel?0:d.Effekt(6)*Math.Sin(wellen)*.48;
        double yaw=orbit+d.Winkel*.003*Math.Cos(wellen);
        double kurve=d.Kurve*.011;
        double offsetY=(yy*geschw+d.Hoehe*.00086*Math.Sin(wellen))*hoehe;
        double offsetX=xx*geschw*breite;
        for(int i=0;i<wandBilder.Length;i++){
            var r=positionen[i];double a=r.X/breite*kurve;
            double x=kurve<.0001?r.X:breite*Math.Sin(a)/kurve;
            double z=kurve<.0001?0:breite*(Math.Cos(a)-1)/kurve;
            double px=(x*Math.Cos(yaw)-z*Math.Sin(yaw))*scale+offsetX;
            double pz=(x*Math.Sin(yaw)+z*Math.Cos(yaw))*scale;
            double py=r.Y*scale+offsetY;
            double w=r.Width*scale,h=r.Height*scale,turn=yaw-a,op=1;
            if(tunnel){
                double k=d.Effekt(7)*Sanft(s*2.6);
                double tiefen=(i/(double)wandBilder.Length+p)%1,rad=i*2.399963+wellen*.32;
                px=px*(1-k)+k*Math.Cos(rad)*.334*breite;
                py=py*(1-k)+k*Math.Sin(rad)*.39*hoehe;
                pz=pz*(1-k)+k*(1.65-2.37*tiefen)*focus;
                turn=turn*(1-k)+.76*k*Math.Cos(rad);
                w=w*(1-k)+k*breite*.235;h=h*(1-k)+k*hoehe*.237;
                op=1-k+k*Sanft(tiefen*10)*Sanft((1-tiefen)*8);
            }
            double sp=Math.Min(Math.Min(w,h)*.08,Math.Max(1,spalt));
            Projektion(dc,wandBilder[i],t,px,py,pz,w-sp,h-sp,turn,focus,op);
        }
        dc.Pop();
    }
 }
}
