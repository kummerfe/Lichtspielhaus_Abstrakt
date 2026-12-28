using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;

namespace Lichtspielhaus {
 internal enum Aktion { Start, Foto, Layout, Auf, Zu }
 internal class Auftrag {
    internal Aktion Art;
    internal List<Foto> Fotos;
    internal int Ziel, Index=-1,Phase;
    internal List<Foto> Rand=new List<Foto>();
 }
 internal partial class Quelle {
    // Store only paths of recently removed pictures. Visible pictures are a
    // separate, hard exclusion, even across a shuffle or a history reset.
    readonly List<string> pausiert=new List<string>();
    string[] davor=new string[0];
    void Abgaenge(List<Foto> aktuell){
        var jetzt=new HashSet<string>(aktuell.Select(f=>f.Name),StringComparer.OrdinalIgnoreCase);
        foreach(string name in davor)if(!jetzt.Contains(name)){
            pausiert.RemoveAll(p=>String.Equals(p,name,StringComparison.OrdinalIgnoreCase));
            pausiert.Add(name);
        }
        pausiert.RemoveAll(jetzt.Contains);
        int limit=opt.Modus==5?Galerie.Pausen[opt.Galerie.Pause]:24;
        if(limit==0)limit=24;
        if(pausiert.Count>limit)pausiert.RemoveRange(0,pausiert.Count-limit);
        davor=aktuell.Select(f=>f.Name).ToArray();
    }
    Foto Nachfolger(int kante,List<Foto> ziel,List<Foto> aktuell){
        var gesperrt=new HashSet<string>(aktuell.Select(f=>f.Name),StringComparer.OrdinalIgnoreCase);
        gesperrt.UnionWith(ziel.Select(f=>f.Name));
        // Release the oldest exits first if the library cannot fill this tile.
        int n=opt.Mischen?Math.Min(pausiert.Count,Math.Max(0,liste.Count-gesperrt.Count-1)):0;
        int ab=pausiert.Count-n;
        for(int i=ab;i<pausiert.Count;i++)gesperrt.Add(pausiert[i]);
        while(!Stop){
            var foto=Frisch(kante,ziel,gesperrt);
            if(foto!=null||ab==pausiert.Count)return foto;
            gesperrt.Remove(pausiert[ab++]);
        }
        return null;
    }
    List<Foto> NeueCollage(Auftrag job,int kante){
        // The studio orders possible carryovers by how recently they arrived.
        var neu=new List<Foto>();
        if(opt.Plan.Uebernahme==1&&job.Fotos.Count>0)neu.Add(job.Fotos[0]);
        while(!Stop&&neu.Count<job.Ziel){
            var f=Nachfolger(kante,neu,job.Fotos);
            if(f==null)break;
            neu.Add(f);
        }
        foreach(var f in job.Fotos){
            if(neu.Count>=job.Ziel)break;
            if(!neu.Contains(f))neu.Add(f);
        }
        return neu;
    }
    // All disk and network work is done on the loader, before an action is due.
    internal int Kachel(int kante,int n){
        int ziel=Math.Max(320,(int)(kante*(n>6?.53:n>4?.67:.82)));
        if(opt.Modus!=5)return ziel;
        return Math.Min(ziel,Math.Max(320,(int)Math.Sqrt(opt.Regisseur.RAM*1048576.0*.56/(4*(opt.Maximum*2+Math.Max(0,opt.Regisseur.Anzahl-2*opt.Maximum))))));
    }
    internal List<Foto> Holen(Auftrag job,int kante){
        if(!eingelesen)Einlesen();else Nachladen();
        if(opt.Modus==5)Synchronisieren();else Gefunden=liste.Count;
        bool mehr=opt.Plan.Uebernahme!=2;
        if(mehr)Abgaenge(job.Fotos);
        var serie=new List<Foto>(job.Fotos);
        int klein=Kachel(kante,job.Ziel);
        switch(job.Art){
            case Aktion.Start:case Aktion.Layout:
                if(mehr&&job.Art==Aktion.Layout){serie=NeueCollage(job,klein);break;}
                if(serie.Count>job.Ziel)serie.RemoveRange(job.Ziel,serie.Count-job.Ziel);
                Auffuellen(serie,job.Ziel,liste.Count==1?kante:klein);
                break;
            case Aktion.Foto:
                if(serie.Count<2&&liste.Count>1)Auffuellen(serie,job.Ziel,klein);
                else if(job.Index>=0){
                    var neu=mehr?Nachfolger(klein,serie,serie):Frisch(klein,serie);
                    if(neu!=null)serie[job.Index]=neu;
                }
                break;
            case Aktion.Zu:
                // The lead image continues uninterrupted. Load new neighbours
                // only while the photograph completely covers the old grid.
                if(opt.Reise!=6&&job.Phase==2&&mehr&&job.Index>=0&&job.Index<serie.Count){
                    var neueUmgebung=new List<Foto>{serie[job.Index]};
                    for(int i=0;i<serie.Count&&!Stop;i++)if(i!=job.Index){
                        var neu=Nachfolger(klein,neueUmgebung,job.Fotos);
                        if(neu==null)break;
                        neueUmgebung.Add(neu);serie[i]=neu;
                    }
                }
                break;
            case Aktion.Auf:
                var f=serie[job.Index];
                if(Math.Max(f.Bild.PixelHeight,f.Bild.PixelWidth)<kante)
                    serie[job.Index]=Foto.Laden(f.Name,kante,opt.Regisseur.ICC)??f;
                if(opt.Reise==6){
                    var neuHinten=Nachfolger(klein,serie,serie);if(neuHinten!=null)job.Rand.Add(neuHinten);
                }
                serie[job.Index].Info=f.Info;serie[job.Index].Nummer=f.Nummer;serie[job.Index].Gesamt=f.Gesamt;
                break;
        }
        if(job.Phase==1&&serie.Count>0){
            var block=new HashSet<string>(job.Fotos.Concat(serie).Select(f=>f.Name),StringComparer.OrdinalIgnoreCase);
            int blockAnfang=block.Count;
            while(job.Rand.Count<Math.Max(0,opt.Regisseur.Anzahl-blockAnfang)&&liste.Count>block.Count&&!Stop){
                var b=Frisch(Math.Min(800,klein),job.Rand,block);
                if(b==null)break;job.Rand.Add(b);block.Add(b.Name);
            }
        }
        return serie;
    }
 }
 internal sealed partial class Studio {
    readonly Optionen opt;
    readonly Ablauf a;
    readonly Random rng;
    readonly double breite,hoehe,spalt,phase;
    readonly bool klein;
    readonly Rect bildschirm;
    internal Form Raster,Alt;
    internal Blick[] Fotos,Vorher;
    internal Auftrag Naechste;
    internal Aktion Schritt;
    internal int Szenen;
    internal int Anzahl {get{return Fotos==null?0:Fotos.Length;}}
    internal int Haupt=-1;
    internal bool Gross {get{return Haupt>=0;}}
    internal double Wann,Dauer;
    int letzteKachel=-1;
    string letzterStar;
    // Keep ages across layout changes and full-resolution reloads.
    readonly Dictionary<string,int> abSzene=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
    readonly HashSet<string> mitgenommen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    void Alter(){
        var jetzt=new HashSet<string>(Fotos.Select(b=>b.Foto.Name),StringComparer.OrdinalIgnoreCase);
        if(Schritt==Aktion.Layout){
            mitgenommen.Clear();
            foreach(string name in jetzt)if(abSzene.ContainsKey(name))mitgenommen.Add(name);
        }
        foreach(string weg in abSzene.Keys.Where(n=>!jetzt.Contains(n)).ToArray()){
            abSzene.Remove(weg);mitgenommen.Remove(weg);
        }
        foreach(string n in jetzt)if(!abSzene.ContainsKey(n))abSzene.Add(n,Szenen);
    }
    bool schieben,wechsel;
    double start,fotoBei,formBei,vollBei,endeBei;
    internal Studio(Optionen o,int seed,int w,int h,double abstand,bool mini){
        opt=o;a=o.Plan;rng=new Random(seed);breite=w;hoehe=h;spalt=abstand;klein=mini;
        bildschirm=new Rect(0,0,w,h);phase=rng.NextDouble()*Math.PI*2;
        Naechste=new Auftrag{Art=Aktion.Start,Fotos=new List<Foto>(),Ziel=Math.Max(o.Minimum,Math.Min(o.Modus==5&&o.Galerie.Art>0?5:4,o.Maximum))};
    }
    double Zeit(int von,int bis,double vorschau){
        double s=von+(bis-von)*rng.NextDouble();
        return klein?Math.Min(s,vorschau):s;
    }
    double FotoTakt(){return Zeit(a.FotoVon,a.FotoBis,3.8);}
    double FormTakt(){return Zeit(a.FormVon,a.FormBis,8.2);}
    double VollTakt(){return opt.Vollbilder?Zeit(a.VollVon,a.VollBis,13.2):double.PositiveInfinity;}
    int Zufall(int sperre){
        int n=Anzahl;
        var erlaubt=Enumerable.Range(0,n).Where(i=>i!=sperre).ToList();
        if(a.Uebernahme!=2&&erlaubt.Count>1){
            int seit=erlaubt.Min(i=>abSzene[Fotos[i].Foto.Name]);
            erlaubt.RemoveAll(i=>abSzene[Fotos[i].Foto.Name]!=seit);
        }
        if(erlaubt.Count>1)erlaubt.Remove(letzteKachel);
        return erlaubt.Count==0?-1:erlaubt[rng.Next(erlaubt.Count)];
    }
    int Titelbild(){
        IEnumerable<int> auswahl=Enumerable.Range(0,Anzahl);
        if(opt.Reise==6&&!opt.Hauptschirm.IsEmpty){
            Raster.Berechnen(start);
            var seite=auswahl.Where(i=>{Rect r=Raster.Felder[i];return !opt.Hauptschirm.Contains(new Point(r.X+r.Width*.5,r.Y+r.Height*.5));}).ToList();
            if(seite.Count>0)auswahl=seite;
        }
        return auswahl.OrderBy(i=>(Fotos[i].Foto.Name==letzterStar?8:0)+
            Math.Abs(Math.Log(Fotos[i].Foto.Ratio*hoehe/breite))+.75*rng.NextDouble()-Vollbonus(Fotos[i].Foto)).First();
    }
    void Bestellen(double jetzt){
        var job=new Auftrag{Fotos=Fotos.Select(b=>b.Foto).ToList(),Ziel=Anzahl};
        if(opt.Modus==5&&opt.Galerie.Art!=0&&Anzahl>1){Regieplan(job,jetzt);return;}
        double frei=jetzt+Dauer+.12;
        if(Gross){
            if(endeBei<=Math.Max(frei,fotoBei)+opt.Dauer+.2){
                job.Art=Aktion.Zu;Wann=endeBei;
            }else{
                job.Art=Aktion.Foto;Wann=fotoBei;job.Index=Zufall(Haupt);
            }
        }else if(Anzahl>1&&vollBei<=formBei&&vollBei<=fotoBei){
            job.Art=Aktion.Auf;Wann=vollBei;job.Index=Titelbild();
        }else if(formBei<=fotoBei&&Anzahl>1){
            job.Art=Aktion.Layout;Wann=formBei;
            int n=rng.Next(opt.Minimum,opt.Maximum+1);
            if(n==Anzahl&&opt.Maximum>opt.Minimum)n=n==opt.Maximum?opt.Minimum:n+1;
            job.Ziel=n;
            if(a.Uebernahme!=2)job.Fotos=job.Fotos
                .OrderBy(f=>mitgenommen.Contains(f.Name))
                .ThenBy(f=>f.Name==letzterStar)
                .ThenByDescending(f=>abSzene[f.Name])
                .ThenBy(f=>rng.Next()).ToList();
        }else{
            job.Art=Aktion.Foto;Wann=fotoBei;job.Index=Zufall(-1);
            if(Anzahl<2)job.Ziel=Math.Max(3,opt.Minimum)>opt.Maximum?opt.Maximum:Math.Max(3,opt.Minimum);
        }
        Wann=Math.Max(frei,Wann);
        Naechste=job;
    }
    Blick Motiv(Foto f){
        var b=Vorher==null?null:Vorher.FirstOrDefault(x=>String.Equals(x.Foto.Name,f.Name,StringComparison.OrdinalIgnoreCase));
        if(b!=null&&b.Foto==f)return b;
        return new Blick(f,bildschirm,opt,b==null?new Fahrt(opt,rng,f,start):b.Bewegung);
    }
    internal void Nehmen(List<Foto> neu,double jetzt){
        if(neu.Count==0)return;
        if(Schritt==Aktion.Zu)Haupt=-1;
        start=jetzt;Szenen++;Schritt=Naechste.Art;Dauer=opt.Dauer;
        Alt=Raster;Vorher=Fotos;
        if(Schritt==Aktion.Foto&&Anzahl!=neu.Count)Schritt=Aktion.Layout;
        if(Schritt==Aktion.Start||Schritt==Aktion.Layout){
            int[] reihe;
            var auswahl=a;
            if(opt.Modus==5&&opt.Regisseur.Panorama&&a.Wahl<=1&&(a.Layouts&4)!=0&&neu.Any(x=>x.Ratio>2.32)&&neu.Count>2&&!(a.Sperre&&Alt!=null&&Alt.Art==2)){
                auswahl=a.Kopie();auswahl.Fest=2;auswahl.Wahl=3;
            }
            Raster=Form.Wahlen(auswahl,neu,breite/hoehe,Alt,phase,opt.Grenzen,rng,out reihe);
            var folge=reihe.Select(i=>neu[i]).ToList();
            Raster.Anpassen(folge);
            Fotos=folge.Select(Motiv).ToArray();
            Dauer=Schritt==Aktion.Start?.55:(a.Fliessend?a.Formzeit*.1:0);
            formBei=jetzt+FormTakt();
            if(Schritt==Aktion.Start){fotoBei=jetzt+FotoTakt();vollBei=jetzt+VollTakt();}
            letzteKachel=-1;
        }else{
            Fotos=neu.Select(Motiv).ToArray();
            if(Schritt==Aktion.Foto){
                letzteKachel=Naechste.Index;fotoBei=jetzt+FotoTakt();
                if(letzteKachel<0||Vorher[letzteKachel]==Fotos[letzteKachel])Dauer=0;
            }else if(Schritt==Aktion.Auf){
                ersatz=Naechste.Rand.Count>0?Motiv(Naechste.Rand[0]):null;
                Haupt=Naechste.Index;letzterStar=Fotos[Haupt].Foto.Name;
                schieben=a.Effekt==1||(a.Effekt==2&&wechsel);wechsel=!wechsel;
                if(opt.Modus==5){effekt=opt.Film.Effekt(effekt,rng);Dauer=opt.Film.Zeiten[effekt]*.1;schieben=effekt==1;}
                endeBei=jetzt+Dauer+Zeit(a.HaltVon,a.HaltBis,4.6);
            }else{
                if(opt.Modus==5&&effekt>=0)Dauer=opt.Film.Zeiten[effekt]*.1;
                vollBei=jetzt+Dauer+VollTakt();
                if(fotoBei<jetzt+Dauer)fotoBei=jetzt+Dauer+.45;
            }
        }
        if(opt.Modus==5&&opt.Galerie.Art!=0)Einflug(jetzt);
        if(a.Uebernahme!=2)Alter();
        if(Schritt==Aktion.Zu){
            int h=Haupt;Haupt=-1;Bestellen(jetzt);Haupt=h;
        }else Bestellen(jetzt);
    }
    static double Sanft(double t){
        if(t<=0)return 0;if(t>=1)return 1;
        return t*t*t*(10+t*(-15+6*t));
    }
    Rect InPixel(Rect r){
        return new Rect(r.X*breite,r.Y*hoehe,r.Width*breite,r.Height*hoehe);
    }
    Rect Fuge(Rect r){
        if(spalt<=0)return r;
        double u=1+spalt/breite,v=1+spalt/hoehe;
        return new Rect(r.X*u,r.Y*v,Math.Max(0,r.Width*u-spalt),Math.Max(0,r.Height*v-spalt));
    }
    void Bild(DrawingContext dc,Blick b,Rect r,double t){
        if(r.Width<.04||r.Height<.04)return;
        if(b.Bewegung.Typ>=0)Kinobild(dc,b,r,t,0,0);
        else Regie.Bild(dc,b.Foto,r,b.Sichtbar(t,r));
    }
    void Wechsel(DrawingContext dc,Blick vorher,Blick nachher,Rect r,double t,double p){
        if(vorher==nachher||vorher==null||p>=1){Bild(dc,nachher,r,t);return;}
        if(opt.Modus==5&&Schritt==Aktion.Foto&&(opt.Film.Effekte&16)!=0&&nachher!=null){
            Kinobild(dc,vorher,r,t,0,.24*p);dc.PushOpacity(p);Kinobild(dc,nachher,r,t,0,.12*(1-p));dc.Pop();return;
        }
        Bild(dc,vorher,r,t);
        if(nachher!=null&&p>0){dc.PushOpacity(p);Bild(dc,nachher,r,t);dc.Pop();}
    }
    void Formwechsel(DrawingContext dc,double t,double p){
        Alt.Berechnen(t);
        if(Alt.Passend(Raster)){
            for(int key=0;key<81;key++){
                int i=Alt.Index[key],j=Raster.Index[key];
                if(i<0&&j<0)continue;
                Rect ziel=Fuge(InPixel(Blick.Mix(Alt.Feld(key),Raster.Feld(key),p)));
                Wechsel(dc,i<0?null:Vorher[i],j<0?null:Fotos[j],ziel,t,p);
            }
        }else{
            // Different split directions meet at one moving seam. Each panel
            // keeps its camera and aspect ratio as its available width changes.
            bool rechts=Raster.Art==2;
            double altbreite=1-p;
            Seite(dc,Alt,Vorher,t,rechts?p:0,altbreite);
            Seite(dc,Raster,Fotos,t,rechts?0:altbreite,p);
        }
    }
    void Seite(DrawingContext dc,Form form,Blick[] fotos,double t,double links,double breiteRel){
        if(breiteRel<.000001)return;
        for(int i=0;i<fotos.Length;i++){
            var r=form.Felder[i];
            r=new Rect(links+r.X*breiteRel,r.Y,r.Width*breiteRel,r.Height);
            Bild(dc,fotos[i],Fuge(InPixel(r)),t);
        }
    }
    // A continuous piecewise-linear map of each shared edge pushes adjacent
    // tiles out of the way, without stretching their pictures.
    static double Schub(double x,double l,double r,double max,double f){
        if(x<=l)return (1-f)*x;
        if(x>=r)return x+(max-x)*f;
        return (1-f)*x+f*(x-l)/(r-l)*max;
    }
    Rect Drucken(Rect r,Rect kern,double f){
        double x=Schub(r.Left,kern.Left,kern.Right,breite,f);
        double y=Schub(r.Top,kern.Top,kern.Bottom,hoehe,f);
        return new Rect(x,y,Math.Max(0,Schub(r.Right,kern.Left,kern.Right,breite,f)-x),
            Math.Max(0,Schub(r.Bottom,kern.Top,kern.Bottom,hoehe,f)-y));
    }
    internal Rect Zentral(double t){
        Raster.Berechnen(t);return Fuge(InPixel(Raster.Felder[Haupt]));
    }
    internal void Zeichnen(DrawingContext dc,double t){
        if(Fotos==null)return;
        double p=Dauer==0?1:Sanft((t-start)/Dauer);
        Raster.Berechnen(t);
        Hintergrund(dc,t,p);
        if(Schritt==Aktion.Layout&&p<1){
            if(wand)Flug(dc,t,(t-start)/Dauer);
            else if(opt.Modus==5&&!staffel&&opt.Regisseur.Effekte[4]>0&&opt.Bewegung)Tauchen(dc,t,p,opt.Regisseur.Effekt(4));
            else Formwechsel(dc,t,p);return;
        }
        if(Schritt==Aktion.Start&&p<1)dc.PushOpacity(p);
        double anteil=!Gross?0:Schritt==Aktion.Auf?p:Schritt==Aktion.Zu?1-p:1;
        Rect kern=Gross?InPixel(Raster.Felder[Haupt]):bildschirm;
        if(opt.Reise==6&&!opt.Hauptschirm.IsEmpty&&Gross&&Anzahl>1){Fokusfahrt(dc,t,kern,anteil);return;}
        if(opt.Modus==5&&Gross&&effekt>=2){KinoUebergang(dc,t,kern,anteil);return;}
        if(anteil<1)for(int i=0;i<Anzahl;i++){
            if(i==Haupt)continue;
            var r=InPixel(Raster.Felder[i]);
            if(anteil>0&&schieben)r=Drucken(r,kern,anteil);
            r=Fuge(r);
            if(Schritt==Aktion.Foto&&i==letzteKachel&&p<1)Wechsel(dc,Vorher[i],Fotos[i],r,t,p);
            else Bild(dc,Fotos[i],r,t);
        }
        if(Gross)Bild(dc,Fotos[Haupt],Blick.Mix(Fuge(kern),bildschirm,anteil),t);
        if(Schritt==Aktion.Start&&p<1)dc.Pop();
    }
 }
}
