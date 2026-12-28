using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Lichtspielhaus {
 public sealed class Drehbuch {
    public bool Aktiv, Mischen, Horizont=true, Hochformat=true, Panorama=true, Adaptiv=true, ICC=true;
    public int[] Reihe={0,1,2,3}, Sekunden={24,18,12,6}, Effekte={45,52,55,66,55,30,40,0};
    public int Maske=15, Anzahl=20, Tempo=50, Anlauf=45, Kurve=38, Winkel=30, Hoehe=35, Beschnitt=35, RAM=768, Voraus=2;
    public bool Grenze;
    internal static readonly string[] Teile={"Collage","Fotowand","Entfalten","Parallaxe"};
    internal static readonly string[] Namen={"Dolly Zoom","Slow Reveal","Golden Ratio","Focus Journey","Seamless Dive","Floating Camera","Cinematic Orbit","Infinite Tunnel"};
    internal Drehbuch Kopie(){
        var x=(Drehbuch)MemberwiseClone();x.Reihe=(int[])Reihe.Clone();x.Sekunden=(int[])Sekunden.Clone();x.Effekte=(int[])Effekte.Clone();return x;
    }
    internal void Pruefen(){
        if(Reihe==null||Reihe.Length!=4||!Reihe.OrderBy(i=>i).SequenceEqual(new[]{0,1,2,3}))Reihe=new[]{0,1,2,3};
        if(Sekunden==null||Sekunden.Length!=4)Sekunden=new Drehbuch().Sekunden;
        if(Effekte==null||Effekte.Length!=8)Effekte=new Drehbuch().Effekte;
        for(int i=0;i<4;i++)Sekunden[i]=Galerie.Max(Sekunden[i],5,300);
        for(int i=0;i<8;i++)Effekte[i]=Galerie.Max(Effekte[i],0,100);
        Maske&=15;if(Maske==0)Maske=1;
        Anzahl=Galerie.Max(Anzahl,5,25);Tempo=Galerie.Max(Tempo,1,100);Anlauf=Galerie.Max(Anlauf,0,100);
        Kurve=Galerie.Max(Kurve,0,100);Winkel=Galerie.Max(Winkel,0,100);Hoehe=Galerie.Max(Hoehe,0,100);
        Beschnitt=Galerie.Max(Beschnitt,0,85);RAM=Galerie.Max(RAM,128,4096);Voraus=Galerie.Max(Voraus,1,4);
    }
    internal double Effekt(int i){return .01*Effekte[i];}
 }
 internal sealed partial class Studio {
    readonly Queue<int> schnitte=new Queue<int>();
    internal int Abschnitt=-1;
    double endeCollage, rueckfahrt, abschnittStart;
    Blick ersatz;
    internal int WandAnzahl{get{return wandBilder==null?0:wandBilder.Length;}}
    internal double Fortschritt(double t){return Abschnitt<0?0:Math.Min(1,Math.Max(0,(t-abschnittStart)/Zeitfenster(Abschnitt)));}
    internal bool EigeneRegie {get{return opt.Regisseur.Aktiv&&opt.Galerie.Art==2;}}
    internal double Anteil(double t){
        if(!Gross)return 0;double p=Dauer==0?1:Sanft((t-start)/Dauer);return Schritt==Aktion.Zu?1-p:p;
    }
    int AbschnittHolen(){
        if(schnitte.Count==0){
            var d=opt.Regisseur;
            IEnumerable<int> reihe=d.Reihe.Where(i=>(d.Maske&(1<<i))!=0&&(i!=2||opt.Vollbilder));
            if(d.Mischen)reihe=reihe.OrderBy(x=>rng.Next()).ToArray();
            foreach(int n in reihe)schnitte.Enqueue(n);
            if(schnitte.Count==0)schnitte.Enqueue(0);
        }
        return schnitte.Dequeue();
    }
    double Zeitfenster(int i){return opt.Regisseur.Sekunden[i]*(klein?.44:1);}
    void Zeitplan(double t){
        if(Schritt==Aktion.Auf||Schritt==Aktion.Layout||Schritt==Aktion.Start)abschnittStart=t;
        if(Schritt==Aktion.Start){
            int erste=AbschnittHolen();
            if(erste!=0){var rest=schnitte.ToArray();schnitte.Clear();schnitte.Enqueue(erste);foreach(int i in rest)schnitte.Enqueue(i);}
            Abschnitt=0;endeCollage=t+(erste==0?Zeitfenster(0):Dauer);
        }else if(Schritt==Aktion.Layout){
            Abschnitt=Naechste.Phase;
            if(Abschnitt==0){endeCollage=t+Zeitfenster(0);Dauer=Math.Min(Dauer,Zeitfenster(0)*.4);fotoBei=t+FotoTakt();}
            else Dauer=Zeitfenster(Abschnitt);
        }else if(Schritt==Aktion.Auf){
            Abschnitt=2;rueckfahrt=Dauer=Math.Min(Dauer,Zeitfenster(2)*.34);
        }else if(Schritt==Aktion.Zu){Dauer=rueckfahrt;}
    }
    void BestelleAbschnitt(Auftrag job,double t){
        double ab=t+Dauer+.005;
        if(Schritt==Aktion.Auf){
            job.Art=Aktion.Zu;job.Phase=2;job.Index=Haupt;Wann=t+Zeitfenster(2)-rueckfahrt;
        }else if(Abschnitt==0&&Math.Max(ab,fotoBei)+opt.Dauer<endeCollage){
            job.Art=Aktion.Foto;job.Index=Zufall(-1);Wann=Math.Max(ab,fotoBei);
        }else{
            int neu=AbschnittHolen();job.Phase=neu;
            Wann=Abschnitt==0?Math.Max(endeCollage,ab):ab;
            if(neu==2){job.Art=Aktion.Auf;job.Index=Titelbild();}
            else{
                job.Art=Aktion.Layout;job.Ziel=neu==1?opt.Maximum:neu==3?Math.Min(opt.Maximum,Math.Max(5,opt.Minimum)):rng.Next(opt.Minimum,opt.Maximum+1);
            }
        }
    }
    void Fokusfahrt(DrawingContext dc,double t,Rect kern,double anteil){
        int n=Haupt;
        for(int i=0;i<Anzahl;i++){
            Rect r=Fuge(InPixel(Raster.Felder[i]));
            if(i==n&&ersatz!=null){dc.PushOpacity(anteil);Bild(dc,ersatz,r,t);dc.Pop();}
            if(i!=n)Bild(dc,Fotos[i],r,t);
        }
        var ziel=InPixel(opt.Hauptschirm);
        var ort=Blick.Mix(Fuge(kern),ziel,anteil);
        ort.Offset(0,Math.Sin(Math.PI*anteil)*hoehe*-.045);
        Bild(dc,Fotos[n],ort,t);
    }
    void Tauchen(DrawingContext dc,double t,double p,double kraft){
        Alt.Berechnen(t);
        for(int n=0;n<2;n++){
            double faktor=n==0?1+kraft*1.1*p:1+kraft*.34*(1-p);
            dc.PushTransform(new ScaleTransform(faktor,faktor,breite*.5,hoehe*.5));
            if(n==1)dc.PushOpacity(p);
            var bilder=n==0?Vorher:Fotos;var g=n==0?Alt:Raster;
            for(int i=0;i<bilder.Length;i++)Bild(dc,bilder[i],Fuge(InPixel(g.Felder[i])),t);
            if(n==1)dc.Pop();dc.Pop();
        }
    }
 }
}
