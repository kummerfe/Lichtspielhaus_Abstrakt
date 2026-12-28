using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Lichtspielhaus {
 internal sealed partial class Filmregie09 {
    sealed class Schnitt {
        internal Filmszene09 Daten;
        internal Blick[] Fotos;
        internal Blick Leitbild;
        internal Rect[] Ursprung,Ziel;
        internal Zelle09[] Mosaik;
        internal Zelle09 Fokus;
        internal int Layout,Uebergang;
        internal double Start,Dauer;
    }
    readonly Kinoprogramm film;
    readonly Optionen bewegung;
    readonly Filmplan09 plan;
    readonly Rect flaeche;
    readonly bool klein;
    readonly Random zufall;
    readonly Dictionary<string,Sichtzeit09> sichtzeiten=new Dictionary<string,Sichtzeit09>(StringComparer.OrdinalIgnoreCase);
    Schnitt aktuell,vorher;
    double zuletztGemessen;
    int vorgemerkt=-1;
    internal int Szenen {get;private set;}
    internal int Art {get{return aktuell==null?-1:aktuell.Daten.Art;}}
    internal int Naechste(){
        if(vorgemerkt>=0){int art=vorgemerkt;vorgemerkt=-1;return art;}
        int naechste=plan.Naechste(DauerFuer);
        if(Szenen==0&&naechste==2){vorgemerkt=2;return -1;}
        return naechste;
    }
    internal string Name{get{return aktuell==null?"":Kinoprogramm.Szenen[Art]+(Art==5&&aktuell.Daten.Titel!=""?" · "+aktuell.Daten.Titel:"");}}
    internal Foto Motiv(double t){
        if(aktuell==null)return null;
        return Art==5?aktuell.Fotos[GeschichtenIndex(aktuell,zeit(aktuell,t))].Foto:aktuell.Leitbild.Foto;
    }
    internal double Wann{get{return aktuell.Start+aktuell.Dauer;}}
    internal double Fortschritt(double t){return aktuell==null?0:Klammer((t-aktuell.Start)/aktuell.Dauer);}
    internal bool Vollbild(double t){return aktuell!=null&&(Art==3&&(aktuell.Fotos.Length==1||zeit(aktuell,t)>=7)||Art==4||Art==5||Art==2&&zeit(aktuell,t)>=40);}
    internal int Anzahl(double t){
        if(aktuell==null)return 0;
        if(Vollbild(t))return 1;
        if(Art==0)return Math.Min(aktuell.Fotos.Length,(int)Math.Round(3+(aktuell.Fotos.Length-3)*Layoutanteil(aktuell,t)));
        if(Art==2){double z=zeit(aktuell,t);return Math.Min(aktuell.Fotos.Length,z<8?(int)(5+45*z/8):z<16?(int)(50+(aktuell.Fotos.Length-50)*(z-8)/8):aktuell.Fotos.Length);}
        return aktuell.Fotos.Length;
    }
    internal Filmregie09(Optionen o,int seed,int w,int h,bool vorschau){
        film=o.Kino09;bewegung=o.Kopie<Optionen>(o.Name);bewegung.Bewegung=true;
        bewegung.Tempo=Math.Max(1,bewegung.Tempo);bewegung.Zoom=Math.Max(20,bewegung.Zoom);bewegung.Schwenk=Math.Max(20,bewegung.Schwenk);
        plan=new Filmplan09(film);flaeche=new Rect(0,0,w,h);zufall=new Random(seed);klein=vorschau;
    }
    static double Klammer(double x){return Math.Max(0,Math.Min(1,x));}
    static double Sanft(double x){return Blick.Weich(Klammer(x));}
    double DauerFuer(int art){return art==2?50:art==5?film.Minuten*60:art==1?31:art==0?31-.16*film.LayoutTakt:18;}
    double zeit(Schnitt s,double t){return Math.Max(0,t-s.Start)*(klein?2.45:1);}
    Blick BlickFuer(Foto f){
        var bekannt=aktuell==null?null:aktuell.Fotos.FirstOrDefault(b=>String.Equals(f.Name,b.Foto.Name,StringComparison.OrdinalIgnoreCase));
        return new Blick(f,flaeche,bewegung,bekannt==null?new Fahrt(bewegung,zufall):bekannt.Bewegung);
    }
    internal void Beginnen(Filmszene09 daten,double t){
        var s=new Schnitt{Daten=daten,Start=t,Fotos=daten.Bilder.Select(BlickFuer).ToArray()};
        var leit=s.Fotos.FirstOrDefault(b=>b.Foto.Name==daten.Leitbild.Name);
        s.Leitbild=leit==null?BlickFuer(daten.Leitbild):new Blick(daten.Leitbild,flaeche,bewegung,leit.Bewegung);
        s.Layout=film.Layout==8?zufall.Next(8):film.Layout;
        double dauer=daten.Intro?3:DauerFuer(daten.Art);
        s.Dauer=klein?Math.Max(2,dauer/2.45):dauer;
        s.Ursprung=Mosaik.Plan(daten.Bilder.Take(5).ToList(),flaeche.Width,flaeche.Height,zufall,0);
        if(daten.Art==0){
            s.Ursprung=Mosaik.Plan(daten.Bilder.Take(3).ToList(),flaeche.Width,flaeche.Height,zufall,0);
            s.Ziel=Mosaik.Plan(daten.Bilder,flaeche.Width,flaeche.Height,zufall,0);
        }else if(daten.Art==2||daten.Art==1){
            int form=daten.Art==1?0:film.Mosaikform==5?Szenen/2%5:film.Mosaikform;
            s.Mosaik=Zellen(s.Fotos,s.Leitbild.Foto,form,daten.Art==1);
            s.Fokus=s.Mosaik.FirstOrDefault(x=>x.Bild.Foto.Name==s.Leitbild.Foto.Name)??s.Mosaik[0];
        }
        s.Uebergang=Auswaehlen(aktuell==null?null:Motiv(t),daten.Leitbild,film,Szenen);
        vorher=aktuell;aktuell=s;Szenen++;zuletztGemessen=t;
    }
    internal void Messen(double t){
        if(aktuell==null)return;
        double delta=t-zuletztGemessen;if(delta<.40)return;
        zuletztGemessen=t;
        if(Vollbild(t)){Eintragen(Motiv(t),delta,1,true);return;}
        int anzahl=Math.Max(1,Anzahl(t));
        IEnumerable<Blick> bilder=aktuell.Fotos.Take(anzahl);
        if(Art==2&&zeit(aktuell,t)>=5&&aktuell.Mosaik!=null){
            var fenster=Mosaikausschnitt(aktuell,t,zeit(aktuell,t),false);
            bilder=aktuell.Mosaik.Where(z=>z.Ort.IntersectsWith(fenster)).Select(z=>z.Bild);
        }
        foreach(var b in bilder)Eintragen(b.Foto,delta,1.0/anzahl,false);
    }
    void Eintragen(Foto f,double delta,double anteil,bool voll){
        Sichtzeit09 e;if(!sichtzeiten.TryGetValue(f.Name,out e))sichtzeiten.Add(f.Name,e=new Sichtzeit09{Foto=f});
        e.Sekunden+=delta;e.Gewicht+=delta*anteil;e.Vollbild|=voll;e.Collage|=!voll;
    }
    internal List<Sichtzeit09> Verlauf(double t){Messen(t);var daten=sichtzeiten.Values.ToList();sichtzeiten.Clear();return daten;}
    internal void Zeichnen(DrawingContext dc,double t){
        if(aktuell==null)return;
        double u=Sanft((t-aktuell.Start)/2.6);
        if(vorher!=null&&u<1)Ueberblenden(dc,vorher,aktuell,t,u);
        else{vorher=null;Szene(dc,aktuell,t);}
        Licht(dc,t,Motiv(t));
    }
    void Szene(DrawingContext dc,Schnitt s,double t){
        double z=zeit(s,t);
        switch(s.Daten.Art){
            case 0:LebendeFlaechen(dc,s,t);break;
            case 1:case 2:Fotoflaeche(dc,s,t,z);break;
            case 3:
                double f=Sanft((z-2)/5);
                if(f<1){Bild(dc,s.Leitbild,flaeche,t);for(int i=1;i<s.Ursprung.Length;i++)Bild(dc,s.Fotos[i],s.Ursprung[i],t);}
                Bild(dc,s.Leitbild,Blick.Mix(s.Ursprung[0],flaeche,f),t);break;
            case 5:Geschichte(dc,s,t,z);break;
            default:
                var r=s.Leitbild.Sichtbar(t,flaeche);
                if(s.Daten.Art==4){r.Inflate(flaeche.Width*.042,flaeche.Height*.042);r.Offset(Math.Sin(t*.32)*flaeche.Width*.027,Math.Cos(t*.25)*flaeche.Height*.021);}
                Bild(dc,s.Leitbild,flaeche,t,null,r);
                if(s.Daten.Art==4&&s.Leitbild.Foto.Tiefe!=null)s.Leitbild.Foto.Tiefe.Zeichnen(dc,r,flaeche,t,film.Tiefenstaerke,film.Tiefenfahrt);
                break;
        }
    }
    void Bild(DrawingContext dc,Blick b,Rect r,double t,Geometry maske=null,Rect ausschnitt=default(Rect)){
        if(r.Width<.1||r.Height<.1)return;
        if(bewegung.Galerie.Rahmen==1&&r.Width<flaeche.Width*.91&&r.Height<flaeche.Height*.93){
            double rand=Math.Min(r.Width,r.Height)*.032;
            dc.DrawGeometry(Brushes.FloralWhite,null,maske??new RectangleGeometry(r));
            r.Inflate(-rand,-rand);maske=null;
        }
        dc.PushClip(maske??new RectangleGeometry(r));
        dc.DrawImage(b.Foto.Bild,ausschnitt.Width>0?ausschnitt:b.Sichtbar(t,r));dc.Pop();
    }
    double Layoutanteil(Schnitt s,double t){
        double u=Math.Min(1,zeit(s,t)/(7.5-.048*film.LayoutTempo));
        return Sanft(u);
    }
    void LebendeFlaechen(DrawingContext dc,Schnitt s,double t){
        Bild(dc,s.Leitbild,flaeche,t);
        double u=Layoutanteil(s,t),st=.01*film.LayoutKraft;
        for(int i=0;i<s.Fotos.Length;i++){
            bool neu=i>=s.Ursprung.Length;
            int quelle=i%s.Ursprung.Length;
            Rect a=s.Ursprung[quelle],b=s.Ziel[i];
            double q=u,deckung=neu?u:1,welle=Math.Sin(t*.72+i*1.41),breite=b.Width,hoehe=b.Height;
            if(neu){var mitte=new Point(a.X+a.Width*.52,a.Y+a.Height*.51);a=new Rect(mitte,new Size(0,0));}
            switch(s.Layout){
                case 0:b.Inflate(welle*breite*.043*st,-welle*hoehe*.035*st);break;
                case 1:b.Inflate(welle*breite*.11*st,welle*hoehe*.11*st);break;
                case 2:if(neu){q=Sanft((u-.24)/.76);deckung=q;}break;
                case 3:b.Offset((flaeche.Width*.5-b.X-b.Width*.5)*welle*.12*st,(flaeche.Height*.5-b.Y-b.Height*.5)*welle*.12*st);break;
                case 4:q=Sanft((u-.48*i/Math.Max(1,s.Fotos.Length-1))/.52);if(neu)deckung=q;break;
                case 5:if(neu){a=new Rect(a.X,a.Y,b.Width*.75,.01);deckung=Sanft(u*1.4);}break;
                case 6:{double r=t*.41+i*2*Math.PI/s.Fotos.Length, e=.16*st;
                    b.Offset(Math.Sin(r)*flaeche.Width*e,Math.Cos(r)*flaeche.Height*e*.38);
                    b.Inflate(b.Width*Math.Cos(r)*e,b.Height*Math.Cos(r)*e);break;}
                case 7:b.Offset(welle*flaeche.Width*.032*st,Math.Cos(t*.66+i)*flaeche.Height*.068*st);b.Inflate(-breite*.04*st,-hoehe*.04*st);break;
            }
            dc.PushOpacity(deckung);Bild(dc,s.Fotos[i],Blick.Mix(a,b,q),t);dc.Pop();
        }
    }
    int GeschichtenIndex(Schnitt s,double z){return Math.Min(s.Fotos.Length-1,(int)(Klammer(z/(s.Dauer*(klein?2.45:1)))*s.Fotos.Length));}
    void Geschichte(DrawingContext dc,Schnitt s,double t,double z){
        double pos=Math.Min(s.Fotos.Length-.0001,z/(s.Dauer*(klein?2.45:1))*s.Fotos.Length);
        int index=(int)pos;
        Bild(dc,s.Fotos[Math.Max(0,index-1)],flaeche,t);
        if(index>0){dc.PushOpacity(Sanft((pos-index)*4));Bild(dc,s.Fotos[index],flaeche,t);dc.Pop();}
        if(film.Titel&&s.Daten.Titel.Length>0&&z<13){
            double alpha=Sanft(z/2)*Sanft((13-z)/3);
            var ft=new FormattedText(s.Daten.Titel,CultureInfo.GetCultureInfo("de-AT"),FlowDirection.LeftToRight,
                new Typeface("Palatino Linotype"),Math.Max(13,flaeche.Height*.048),Brushes.White,1){MaxTextWidth=flaeche.Width*.9,TextAlignment=TextAlignment.Center};
            dc.PushOpacity(alpha);dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(153,15,19,24)),null,new Rect(0,flaeche.Height*.70,flaeche.Width,ft.Height+flaeche.Height*.1));
            dc.DrawText(ft,new Point(flaeche.Width*.05,flaeche.Height*.74));dc.Pop();
        }
    }
 }
}
