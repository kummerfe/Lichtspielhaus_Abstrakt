using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace Lichtspielhaus {
 internal partial class Quelle {
    // All operations happen on the same background worker as the original file deck.
    List<Foto> tisch=new List<Foto>();
    int schritt,zuletztGetauscht=-1;
    Foto Frisch(int kante,List<Foto> da,HashSet<string> sperre=null){
        var belegt=new HashSet<string>(da.Select(f=>f.Name),StringComparer.OrdinalIgnoreCase);
        if(sperre!=null)belegt.UnionWith(sperre);
        if(belegt.Count>=liste.Count&&liste.All(belegt.Contains))return null;
        if(opt.Modus==5)return KinoBild(kante,da,belegt);
        int budget=liste.Count-pos+liste.Count;
        while(!Stop&&liste.Count>0&&budget-->0){
            if(pos>=liste.Count)Mischen();
            string pfad=liste[pos++];
            if(belegt.Contains(pfad))continue;
            var bild=Foto.Laden(pfad,kante);
            if(bild!=null){zuletzt=pfad;return bild;}
            liste.RemoveAt(--pos);
        }
        return null;
    }
    int AndereZahl(int min,int max,int vorher){
        if(min==max)return min;
        int n=Zufall.Next(min,max);
        return n>=vorher?n+1:n;
    }
    List<Foto> Leben(int kante,double format){
        var da=new List<Foto>(tisch);
        int max=Math.Min(opt.Maximum,liste.Count),min=Math.Min(opt.Minimum,max);
        if(max==0)return new List<Foto>();
        int klein=Math.Max(300,(int)(kante*(max>=7?.50:max>=5?.64:.80)));
        if(max==1){
            if(da.Count==0){var f=Frisch(kante,da);if(f!=null)da.Add(f);}
        }else if(da.Count<2){
            int ziel=da.Count==0?Math.Max(min,Math.Min(3,max)):Zufall.Next(min,max+1);
            Auffuellen(da,ziel,klein);schritt=1;zuletztGetauscht=-1;
        }else if(schritt==4 && opt.Vollbilder){
            // Pick a different lead photo. Re-read only this tile at display resolution.
            var f=da.Skip(1).OrderBy(x=>Math.Abs(Math.Log(x.Ratio/format))+.45*Zufall.NextDouble()).First();
            if(Math.Max(f.Bild.PixelHeight,f.Bild.PixelWidth)<kante)f=Foto.Laden(f.Name,kante)??f;
            da=new List<Foto>{f};zuletzt=f.Name;schritt=0;
        }else{
            bool wechsel=schritt%2==1 || min==max;
            if(wechsel && liste.Count>da.Count){
                // Exactly one replacement. Don't replace the same position twice in a row.
                int w=Zufall.Next(da.Count);
                if(w==zuletztGetauscht)w=(w+1)%da.Count;
                var foto=Frisch(klein,da);
                if(foto!=null){da[w]=foto;zuletztGetauscht=w;}
            }else if(min<max){
                int ziel=AndereZahl(min,max,da.Count);
                if(ziel<da.Count)da.RemoveRange(ziel,da.Count-ziel);
                else Auffuellen(da,ziel,klein);
            }
            schritt=schritt==4?1:schritt+1;
        }
        tisch=da;return da;
    }
    void Auffuellen(List<Foto> da,int zahl,int kante){
        while(!Stop && da.Count<zahl){
            var foto=Frisch(kante,da);if(foto==null)break;
            da.Add(foto);
        }
    }
 }

 // Three continuous strips with nested shared cuts. An unused slot collapses
 // to zero. Interpolating corresponding cuts preserves coverage at every frame.
 internal sealed class Raster {
    static readonly int[,] Platz={{0,3,7},{4,5,6},{1,2,8}};
    readonly double breite,hoehe,spalt,phase,staerke;
    readonly bool drehen,spiegeln,kippen;
    readonly double[] spalten=new double[3],zeilen=new double[9];
    readonly double[] x=new double[4],y=new double[4];
#if ABSTRAKT
    // Die zehnte Kachel teilt die letzte Zelle. Auch bei einer kleineren
    // Besetzung bleibt ihre zusammengeklappte Kante für den Übergang erhalten.
    readonly Rect[] feld=new Rect[10];
    double teilung;
#else
    readonly Rect[] feld=new Rect[9];
#endif
    internal Raster(double w,double h,double abstand,double versatz,int bewegung){
        drehen=w<h;breite=drehen?h:w;hoehe=drehen?w:h;
        spalt=abstand;phase=versatz;staerke=bewegung*.00235;
        spiegeln=Math.Cos(phase)<0;kippen=Math.Sin(phase)<0;
    }
    internal void Planen(List<Foto> fotos){
        int n=fotos.Count;
#if ABSTRAKT
        teilung=n==10?Math.Max(.34,Math.Min(.66,1/(1+Math.Pow(fotos[8].Ratio/fotos[9].Ratio,drehen?-.5:.5)))):1;
#endif
        for(int s=0;s<3;s++){
            int m=0;double sum=0;
            for(int j=0;j<3;j++){
                int i=Platz[s,j];double anteil=0;
                if(i<n){
                    double ratio=drehen?1.0/fotos[i].Ratio:fotos[i].Ratio;
                    anteil=Math.Pow(Math.Max(.48,Math.Min(2.2,ratio)),-.52);
#if ABSTRAKT
                    if(i==8&&n==10)anteil*=1.8;
#endif
                    m++;sum+=anteil;
                }
                zeilen[s*3+j]=anteil;
            }
            // Even collapsed columns have a consistent partition on their vertical axis.
            if(m==0){spalten[s]=0;zeilen[s*3]=1;}
            else spalten[s]=Math.Pow(m,-.55)*Math.Pow(m/sum,.42);
        }
    }
    double Bewegung(int index,double zeit){
        if(staerke==0)return 1;
        double a=phase+index*2.39996323;
        return 1+staerke*(Math.Sin(a+zeit*(.29+.021*(index%5)))+.32*Math.Sin(1.7*a+.193*zeit));
    }
    void Kanten(double[] werte,int offset,double[] kanten,int id,double t){
        kanten[0]=0;
        for(int j=0;j<3;j++)kanten[j+1]=kanten[j]+werte[offset+j]*Bewegung(id+j,t);
        double total=kanten[3];
        kanten[1]/=total;kanten[2]/=total;kanten[3]=1;
    }
    internal Rect[] Felder(double t){
        Kanten(spalten,0,x,0,t);
        for(int s=0;s<3;s++){
            Kanten(zeilen,s*3,y,s*3+3,t);
            for(int j=0;j<3;j++){
                double links=(spiegeln?1-x[s+1]:x[s])*breite,oben=(kippen?1-y[j+1]:y[j])*hoehe;
                double b=(x[s+1]-x[s])*breite,h=(y[j+1]-y[j])*hoehe;
                feld[Platz[s,j]]=drehen?new Rect(oben,links,h,b):new Rect(links,oben,b,h);
            }
        }
#if ABSTRAKT
        Rect r=feld[8];
        double p=teilung==1?1:Math.Max(.26,Math.Min(.74,teilung*Bewegung(12,t)));
        double schnitt=kippen?1-p:p;
        if(drehen){
            double x0=r.X+r.Width*schnitt;
            feld[8]=new Rect(kippen?x0:r.X,r.Y,r.Width*p,r.Height);
            feld[9]=new Rect(kippen?r.X:x0,r.Y,r.Width*(1-p),r.Height);
        }else{
            double y0=r.Y+r.Height*schnitt;
            feld[8]=new Rect(r.X,kippen?y0:r.Y,r.Width,r.Height*p);
            feld[9]=new Rect(r.X,kippen?r.Y:y0,r.Width,r.Height*(1-p));
        }
#endif
        return feld;
    }
    internal Rect MitAbstand(Rect r){
        if(spalt<=0)return r;
        double u=1+spalt/(drehen?hoehe:breite),v=1+spalt/(drehen?breite:hoehe);
        return new Rect(r.X*u,r.Y*v,Math.Max(0,r.Width*u-spalt),Math.Max(0,r.Height*v-spalt));
    }
 }
}
