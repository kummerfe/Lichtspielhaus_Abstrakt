using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace Lichtspielhaus {
 // A single strip model drives thumbnails, scoring and animation. Unused rows
 // collapse at a shared edge, so the intermediate partitions stay rectangular.
 internal sealed class Form {
    internal static readonly string[] Namen={"Classic","Hero","Panorama","Filmstreifen","Mosaik","Editorial","Floating Grid"};
    internal static readonly string[] Texte={
        "Aufteilung der Living Collage aus Version 1.3.",
        "Ein großes Foto und kleinere Motive daneben.",
        "Breite, horizontale Bildflächen.",
        "Schmale, vertikale Streifen über die ganze Höhe.",
        "Unterschiedlich große, versetzte Kacheln.",
        "Ein Titelmotiv zwischen zwei Bildspalten.",
        "Ein gleichmäßiges Raster mit wandernden Trennlinien."};
    internal readonly int Art,N;
    internal readonly bool Quer;
    internal readonly int[] Index=Enumerable.Repeat(-1,81).ToArray();
    internal readonly int[] Zelle;
    internal readonly Rect[] Felder;
    readonly double[] breit=new double[9],hoch=new double[81];
    readonly double[] x=new double[10],y=new double[90];
    double staerke;readonly double phase;
    internal void Staerke(int wert){staerke=wert*.00235*(Art==6?1.37:Art==3?.6:1);}
    readonly bool spiegel,kippen;
    readonly int[] gruppen;
    static int[] Gruppen(int art,int n){
        if(n==1)return new[]{1};
        // Platz für zehn Fotos und bei Mosaic eine eigene Uhrkachel.
        if(n==11)return new[]{3,3,3,2};
        if(n==10){
            if(art==0)return new[]{3,2,2,3};
            if(art==3)return new[]{2,2,2,2,2};
            if(art==4)return new[]{2,3,3,2};
        }
        switch(art){
            case 0:
                return new[]{new[]{1,1},new[]{1,2},new[]{2,2},new[]{2,1,2},new[]{2,2,2},
                    new[]{2,3,2},new[]{3,3,2},new[]{3,3,3}}[n-2];
            case 1:
                if(n<=4)return new[]{1,n-1};
                return new[]{1,n/2,(n-1)/2};
            case 2:
                if(n<=3)return Enumerable.Repeat(1,n).ToArray();
                return new[]{1,(n-1)/2,n/2};
            case 3:return Enumerable.Repeat(1,n).ToArray();
            case 4:
                return new[]{new[]{1,1},new[]{2,1},new[]{1,2,1},new[]{2,2,1},new[]{3,1,2},
                    new[]{2,3,2},new[]{2,3,1,2},new[]{2,3,2,2}}[n-2];
            case 5: return n==2?new[]{1,1}:new[]{n/2,1,(n-1)/2};
            default:
                int k=n<5?2:3;
                return Enumerable.Range(0,k).Select(i=>n/k+(i<n%k?1:0)).ToArray();
        }
    }
    internal Form(int art,int n,bool hochkant,double versatz,int bewegung){
        Zelle=new int[Math.Max(n,9)];Felder=new Rect[Zelle.Length];
        N=n;Art=art;gruppen=Gruppen(art,n);
        Quer=art==2 || (hochkant&&art!=3);
        phase=versatz;
        spiegel=art!=2&&Math.Cos(phase)<0;kippen=art!=2&&Math.Sin(phase)<0;
        staerke=bewegung*.00235*(art==6?1.37:art==3?.6:1);
        int p=0;
        for(int i=0;i<gruppen.Length;i++){
            int m=gruppen[i];double a=1;
            switch(art){
                case 0:a=Math.Pow(m,-.55);break;
                case 1:a=i==0?(gruppen.Length==2?1.78:2.48):1;break;
                case 2:a=i==0?(n==2?1.2:n==3?1.26:1.55):1;break;
                case 4:a=new[]{.86,1.27,1.05,.82}[i];break;
                case 5:a=i==1?(n==2?1.93:1.62):1;break;
            }
            breit[i]=a;
            for(int j=0;j<m;j++){
                int key=9*i+j;
                Index[key]=p;Zelle[p++]=key;
                hoch[key]=art==4?new[]{.73,1.34,.98}[(i+j)%3]:
                    art==5?((i/2+j)%2==0?1.22:.86):1;
            }
        }
        Berechnen(0);
    }
    internal void Anpassen(List<Foto> fotos){
        if(Art!=0)return;
        for(int i=0;i<gruppen.Length;i++){
            double sum=0;
            for(int j=0;j<gruppen[i];j++){
                int k=i*9+j;double r=fotos[Index[k]].Ratio;
                hoch[k]=Math.Pow(Math.Max(.48,Math.Min(2.2,Quer?1/r:r)),-.52);
                sum+=hoch[k];
            }
            breit[i]=Math.Pow(gruppen[i],-.55)*Math.Pow(gruppen[i]/sum,.42);
        }
    }
    double Welle(int id,double t){
        if(staerke==0)return 1;
        double a=phase+id*2.39996323;
        return 1+staerke*(Math.Sin(a+t*(.25+.021*(id%5)))+.32*Math.Sin(1.7*a+.193*t));
    }
    void Grenzen(double[] werte,int start,double[] ziel,int z,int m,double t){
        ziel[z]=0;
        for(int i=0;i<m;i++)ziel[z+i+1]=ziel[z+i]+werte[start+i]*Welle(z+i,t);
        double total=ziel[z+m];
        for(int i=1;i<m;i++)ziel[z+i]/=total;
        for(int i=Math.Max(1,m);i<=9;i++)ziel[z+i]=1;
    }
    internal void Berechnen(double t){
        Grenzen(breit,0,x,0,gruppen.Length,t);
        for(int i=0;i<9;i++)Grenzen(hoch,i*9,y,i*10,i<gruppen.Length?gruppen[i]:0,t);
        for(int i=0;i<N;i++)Felder[i]=Feld(Zelle[i]);
    }
    internal Rect Feld(int key){
        int i=key/9,j=i*10+key%9;
        double a=spiegel?1-x[i+1]:x[i],b=kippen?1-y[j+1]:y[j];
        double w=x[i+1]-x[i],h=y[j+1]-y[j];
        return Quer?new Rect(b,a,h,w):new Rect(a,b,w,h);
    }
    internal bool Passend(Form f){return f.Quer==Quer&&f.spiegel==spiegel&&f.kippen==kippen;}
    // Minimum-cost assignment over small sets of images. Compare the effective
    // crop in viewport coordinates, preferring to retain slots on close ties.
    internal double Zuordnung(List<Foto> bilder,double format,Form alt,int[] reihe){
        int k=1<<N;var kosten=new double[k];var vorgaenger=new int[k];
        double[,] preis=new double[N,N];
        for(int i=0;i<N;i++){
            Rect r=Felder[i];double ziel=r.Width/r.Height*format;
            for(int j=0;j<N;j++){
                double verlust=Math.Abs(Math.Log(bilder[j].Ratio/ziel));
                var info=bilder[j].Info;
                if(bilder[j].Hochformat&&bilder[j].Ratio<.87&&ziel>1.16)verlust+=.57;
                if(bilder[j].Aufloesung&&bilder[j].Original>0)
                    verlust+=1.4*Math.Max(0,Math.Max(r.Width,r.Height)-bilder[j].Original/2500.0);
                if(info!=null&&info.Anzahl>0){
                    var g=info.Rahmen;double m=bilder[j].Ratio/ziel;
                    verlust+=4*Math.Max(0,Math.Max(g.Width*m,g.Height/m)-.93);
                }
                double p=(.48/N+.52*r.Width*r.Height)*(verlust+.24*verlust*verlust);
                if(alt!=null&&j<alt.N){
                    Rect q=alt.Felder[j];
                    p+=.12/N*(Math.Abs(r.X-q.X)+Math.Abs(r.Y-q.Y));
                    if(Passend(alt)&&Zelle[i]!=alt.Zelle[j])p+=.21/N;
                }
                preis[i,j]=p;
            }
        }
        for(int z=1;z<k;z++){
            int i=-1;for(int u=z;u!=0;u&=u-1)i++;
            double best=Double.PositiveInfinity;
            for(int j=0;j<N;j++)if((z&(1<<j))!=0){
                double ges=kosten[z^(1<<j)]+preis[i,j];
                if(ges<best){best=ges;vorgaenger[z]=j;}
            }
            kosten[z]=best;
        }
        int rest=k-1;
        for(int i=N-1;i>=0;i--){reihe[i]=vorgaenger[rest];rest^=1<<reihe[i];}
        return kosten[k-1];
    }
    internal static Form Wahlen(Ablauf a,List<Foto> fotos,double format,Form alt,double phase,int grenzen,Random rng,out int[] reihe){
        var liste=Enumerable.Range(0,7).Where(i=>(a.Layouts&(1<<i))!=0).ToList();
        if(liste.Count==0)liste.Add(0);
        int vorher=alt==null?-1:alt.Art;
        if(a.Wahl==3)liste=new List<int>{a.Fest};
        else if(a.Wahl==2)liste=new List<int>{liste.FirstOrDefault(i=>i>vorher || i==liste[0]&&liste.Last()<=vorher)};
        else{
            if(a.Sperre&&liste.Count>1)liste.Remove(vorher);
            if(a.Wahl==0)liste=new List<int>{liste[rng.Next(liste.Count)]};
        }
        Form beste=null;double preis=Double.PositiveInfinity;reihe=null;
        foreach(int art in liste){
            var f=new Form(art,fotos.Count,format<1,phase,grenzen);
            var folge=new int[f.N];
            double wert=f.Zuordnung(fotos,format,alt,folge);
            if(a.Wahl==1&&liste.Count>1)wert+=rng.NextDouble()*.068;
            if(wert<preis){beste=f;preis=wert;reihe=folge;}
        }
        return beste;
    }
 }
}
