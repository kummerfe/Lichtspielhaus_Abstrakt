using System;
using System.Linq;
using System.Windows;

namespace Lichtspielhaus {
 public class QuelleRegel {
    public string Pfad="";
    public int Anteil=1;
 }
 public class Filmstil {
    public bool Gesichter=true,Motive=true,Trennen=true,Historie=true,Farbe=true,Nachladen=true,Cache=false;
    public bool Automatik=true,Zufall=true;
    public int Fahrten=127,Effekte=63;
    public int[] Zeiten={25,30,34,32,40,36};
    internal static readonly string[] Kameras={"Slow Zoom","Reveal","Panoramic","Diagonal","Orbital","Drift","Smart Focus"};
    internal static readonly string[] Namen={"Soft Expand","Push & Flow","Ripple Flow","Focus Shift","Continuous Zoom","Sliding Mosaic"};
    internal Filmstil Kopie(){var f=(Filmstil)MemberwiseClone();f.Zeiten=(int[])Zeiten.Clone();return f;}
    internal void Pruefen(){
        Fahrten&=127;Effekte&=63;
        if(Fahrten==0)Fahrten=127;if(Effekte==0)Effekte=63;
        if(Zeiten==null||Zeiten.Length!=6)Zeiten=new Filmstil().Zeiten;
        for(int i=0;i<6;i++)Zeiten[i]=Math.Max(5,Math.Min(80,Zeiten[i]));
    }
    internal int Effekt(int zuletzt,Random zufall){
        var liste=Enumerable.Range(0,6).Where(i=>(Effekte&(1<<i))!=0).ToList();
        if(!Zufall){foreach(int i in liste)if(i>zuletzt)return i;return liste[0];}
        if(liste.Count>1)liste.Remove(zuletzt);
        return liste[zufall.Next(liste.Count)];
    }
    internal int Fahrt(Foto f,Random rng){
        var k=Enumerable.Range(0,7).Where(i=>(Fahrten&(1<<i))!=0).ToList();
        if(Automatik){
            if(Gesichter&&f.Info!=null&&f.Info.Anzahl>0&&k.Contains(6))return 6;
            if(f.Ratio>1.85&&k.Contains(2)&&rng.Next(4)!=0)return 2;
            if(f.Ratio<.85&&k.Contains(1)&&rng.Next(2)==0)return 1;
            if(Motive&&k.Contains(6)&&rng.Next(4)==0)return 6;
        }
        return k[rng.Next(k.Count)];
    }
 }
 internal sealed partial class Fahrt {
    internal int Typ=-1;
    internal double Beginn;
    internal Filmstil Stil;internal Drehbuch D;
    internal Fahrt(Optionen o,Random rng,Foto f,double t):this(o,rng){
        if(o.Modus==5){Stil=o.Film;D=o.Regisseur;Typ=Stil.Fahrt(f,rng);Beginn=t;}
    }
    static double Grenze(double x,double unten,double oben){return Math.Max(unten,Math.Min(oben,x));}
    static double Achse(double rand,double breite,double motiv,double zentrum,double versatz,double a,double b,bool sichern){
        double lo=Math.Min(0,breite-motiv),hi=Math.Max(0,breite-motiv);
        if(sichern){
            double min=Math.Max(lo,-a*motiv),max=Math.Min(hi,breite-b*motiv);
            if(max>=min){lo=min;hi=max;}
        }
        double ziel=breite*.5-motiv*zentrum;
        double mitte=(lo+hi)*.5,spiel=(hi-lo)*.5;
        if(spiel<.0000001)return rand+mitte;
        double ausrichtung=Grenze((ziel-mitte)/spiel,-.86,.86);
        return rand+mitte+spiel*ausrichtung+Math.Min(spiel*(1-Math.Abs(ausrichtung)),breite*.098)*versatz;
    }
    internal Rect Kino(Foto f,Rect r,double t,bool ganz){
        double b=r.Width,a=r.Height,ratio=f.Ratio;
        if(b<.001||a<.001)return r;
        double zeit=t-Beginn,v=phase+zeit*geschwindigkeit,z=zeit*zoomTempo;
        double sx=Math.Cos(v),sy=richtung*Math.Sin(v),hub=Math.Sin(zoomPhase+z);
        switch(Typ){
            case 0:hub=-Math.Cos(.72*z);sx*=.31;sy*=.31;break;
            case 1:hub=Math.Cos(.78*z);sx*=.42;sy*=.37;break;
            case 2:sx=Math.Sin(v*.86);sy=.16*richtung*Math.Cos(v*.86);hub*=.62;break;
            case 3:sx=Math.Sin(v);sy=richtung*Math.Sin(v+.39);break;
            case 4:sx=.81*Math.Cos(v);sy=richtung*.92*Math.Sin(v);break;
            case 5:
                double u=v+.43*Math.Sin(.87*v)+.19*Math.Cos(.47*v);
                sx=Math.Cos(u);sy=richtung*Math.Sin(u+.37*Math.Cos(.75*u));hub=Math.Sin(z+zoomPhase+.42*Math.Sin(z*.68));break;
            case 6:sx=.42*Math.Cos(.8*v);sy=.38*richtung*Math.Sin(.8*v);hub=-Math.Cos(.9*z);break;
        }
        double pan=geschwindigkeit==0?0:Math.Min(1,staerke*.78);
        double speed=zoomTempo==0?0:staerke;
        double ideal=a*ratio,d=b-ideal,u0=.024*Math.Min(b,ideal),gr=Math.Sqrt(d*d+u0*u0);
        double basis=(b+ideal+(ganz?-gr:gr))*.5;
        var info=f.Info;
        bool gesicht=Stil.Gesichter&&info!=null&&info.Anzahl>0;
        var schutz=gesicht?info.Rahmen:new Rect(0,0,1,1);
        double cx=.5,cy=.5;
        if(gesicht){cx=schutz.X+schutz.Width*.5;cy=schutz.Y+schutz.Height*.5;}
        else if(info!=null&&Stil.Motive){
            double anteil=Typ==6?.93:.63;
            cx+=anteil*(info.X-.5);cy+=anteil*(info.Y-.5);
        }
        if(D!=null&&pan>0){
            if(!gesicht&&info!=null&&D.Horizont)cy+=.38*(info.Horizont-.5);
            double gold=.118*D.Effekt(2);
            cx+=gold*(cx>.5?1:-1);cy+=gold*(cy>.5?1:-1);
            if(info!=null&&Stil.Motive&&D.Effekte[3]>0){
                var ziele=gesicht?info.Personen:info.Ziele;
                if(ziele.Count>1){
                    double lauf=Math.Abs(v)*.52;int i=(int)lauf%ziele.Count;
                    var ort=ziele[i]+(ziele[(i+1)%ziele.Count]-ziele[i])*Blick.Weich(lauf-Math.Floor(lauf));
                    cx+=(ort.X-cx)*D.Effekt(3);cy+=(ort.Y-cy)*D.Effekt(3);
                }
            }
            double druck=D.Effekt(5);
            sx=(sx+.65*druck*Math.Cos(v*.59))/(1+.42*druck);
            sy=(sy+.68*druck*Math.Sin(v*.71))/(1+.42*druck);
            sx=Grenze(sx,-1,1);sy=Grenze(sy,-1,1);
        }
        double amp=(Typ==6?.078:Typ==1?.069:.054)*speed;
        double faktor=ganz?1-.055*pan-amp*(1-hub):1+.07*pan+amp*(1+hub);
        if(gesicht&&!ganz){
            double max=Math.Min(b/schutz.Width,a*ratio/schutz.Height);
            basis=Math.Min(basis,max/(1+.07*pan+2*amp+.015));
        }
        double w=basis*faktor;
        if(D!=null&&!ganz){
            if(speed>0){
                double detail=.28*D.Effekt(1)*Math.Exp(-Math.Max(0,zeit)*.145);
                double dolly=.073*D.Effekt(0)*(1-Math.Cos(.72*z));
                w*=1+speed*(detail+dolly);
            }
            double limit=D.Grenze?Math.Min(b,ideal)/(1-D.Beschnitt*.01):double.PositiveInfinity;
            if(gesicht)limit=Math.Min(limit,Math.Min(b/schutz.Width,a*ratio/schutz.Height));
            if(!Double.IsInfinity(limit)){
                double faktorMax=1-.034*pan-(1-hub)*.022*speed;
                w=Math.Min(w,limit*faktorMax);
            }
        }
        double h=w/ratio;
        double x=Achse(r.X,b,w,cx,pan*sx,schutz.Left,schutz.Right,gesicht);
        double y=Achse(r.Y,a,h,cy,pan*sy,schutz.Top,schutz.Bottom,gesicht);
        return new Rect(x,y,w,h);
    }
 }
}
