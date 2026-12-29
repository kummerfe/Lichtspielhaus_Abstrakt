using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;

namespace Lichtspielhaus {
 public partial class Szene {
    // 0 hält die gespeicherte Aufteilung der bisherigen Versionen bei.
    public int Animation;
    public bool Originalablauf;
 }

 internal static class Collagen {
    internal static readonly string[] Namen={
        "Living Collage","Living Collage Pro","Cinematic Pro","Living Architecture","Ambient",
        "Dreamscape","Dynamic","Floating Memories","Photo Exhibition","Cinematic Gallery"
    };
    static readonly Stil[] vorlagen=Stil.Vorlagen().ToArray();
    internal static string Name(Szene s){
        return s.Animation>0&&s.Animation<=Namen.Length?Namen[s.Animation-1]:"";
    }
    internal static Optionen Einstellung(Szene s){
        string name=Name(s);
        var original=vorlagen.First(v=>v.Name==name);
        var o=original.Kopie<Optionen>(name);
        // Die Anzahl und die Uhr bleiben unabhängig von der gewählten Regie.
        o.Maximum=s.Anzahl;
        o.Minimum=s.Dynamisch?Math.Min(s.Anzahl,Math.Max(2,s.Minimum)):s.Anzahl;
        o.Regisseur.Anzahl=s.Anzahl;
        o.Einpassen=s.Ganz?1:0;
        o.Bewegung=s.Bewegung;
        o.Film.Gesichter=s.Gesichter;o.Film.Motive=s.Motive;
        // Für eine unveränderte Kamera gelten die Werte der jeweiligen Vorlage.
        if(s.Tempo!=2)o.Tempo=s.Tempo;
        if(s.Zoom!=100)o.Zoom=s.Zoom;
        if(s.Schwenk!=100)o.Schwenk=s.Schwenk;
        if(s.Abstand!=2)o.Abstand=s.Abstand;
        if(s.Stil==1)o.Abstand=Math.Max(o.Abstand,s.Rahmen*5);
        o.Film.Cache=false;o.Film.Historie=false;o.Film.Nachladen=false;
        o.Regisseur.RAM=192;o.Regisseur.Voraus=2;
        return o;
    }
    internal static Rect Ausschnitt(Rect ort,Rect r,Ausschnitt a){
        if(a.Zoom==1&&a.X==.5&&a.Y==.5)return ort;
        double w=ort.Width*a.Zoom,h=ort.Height*a.Zoom;
        double dx=(ort.X+ort.Width*.5-r.X-r.Width*.5)*.24;
        double dy=(ort.Y+ort.Height*.5-r.Y-r.Height*.5)*.24;
        return new Rect(r.X+(w<=r.Width?(r.Width-w)*.5:Tafel.K((r.Width-w)*a.X+dx,r.Width-w,0)),
            r.Y+(h<=r.Height?(r.Height-h)*.5:Tafel.K((r.Height-h)*a.Y+dy,r.Height-h,0)),w,h);
    }
 }

 // Blick und Foto bleiben über die Layoutwechsel gekoppelt. Eigene Ausschnitte
 // und Kameras gelten auch für ein im Originalablauf zum Vollbild geöffnetes Foto.
 internal sealed partial class Regie {
    internal void Kamera(Szene s){
        var blicke=Film09!=null?Film09.Collagenblicke:Pro!=null?Pro.Fotos:neu;
        foreach(var b in blicke){
            var a=s.Bilder.FirstOrDefault(x=>x.Pfad==b.Foto.Name);
            if(a==null)continue;
            int typ=a.Kamera<0?(s.Bewegung?s.Kamera:-1):a.Kamera;
            if(a.Kamera==0||!s.Bewegung&&a.Kamera<0){
                b.Ausschnitt=a.Kopie();b.Ausschnitt.Kamera=0;continue;
            }
            b.Ausschnitt=a;
            if(typ>0){
                b.Bewegung.Typ=typ-1;b.Bewegung.Stil=opt.Film;
            }
        }
    }
 }
 internal sealed partial class Filmregie09 {
    internal IEnumerable<Blick> Collagenblicke{get{return aktuell.Fotos.Concat(new[]{aktuell.Leitbild});}}
 }

 // Ein Ergebnis wird einmal geladen und an alle synchronen Bildschirme
 // übergeben. Weder der Renderer noch der Ladeauftrag gehören in Projekt-XML.
 internal sealed class CollagenSchritt {
    internal Auftrag Daten;
    internal static Auftrag Kopie(Auftrag job){
        return new Auftrag{Art=job.Art,Phase=job.Phase,Index=job.Index,Ziel=job.Ziel,
            Fotos=job.Fotos.ToList(),Rand=job.Rand.ToList()};
    }
 }
 internal partial class Bilder {
    internal Quelle Collagenquelle(Optionen s,int seed,List<Foto> sichtbar,Foto kachel){
        var o=s.Kopie<Optionen>(s.Name);o.Gruppe=abgleich;
        var q=new Quelle(o,seed){Monitor=monitor};
        q.Collagenstart(Quelle,Zufall,sichtbar,kachel);
        return q;
    }
 }
 internal partial class Quelle {
    internal void Collagenstart(Sammlung sammlung,bool mischen,List<Foto> sichtbar,Foto kachel){
        bool gesichter=opt.Film.Gesichter;
        AuswahlStart(sammlung,mischen);
        opt.Film.Gesichter=gesichter&&Analyse.WindowsStatus>=0;
        // Nie selbst Ordner durchsuchen. Ausschließlich bereits geprüfte Pfade
        // verwenden, auch wenn zwischenzeitlich eine Quelle unerreichbar wird.
        eingelesen=true;tisch=sichtbar;schritt=1;pos=position;
        if(kachel!=null)liste.RemoveAll(f=>String.Equals(f,kachel.Name,StringComparison.OrdinalIgnoreCase));
        foreach(var foto in sichtbar)Benutzt(foto);
    }
    internal void Wechselkachel(List<Foto> fotos,Foto alt,bool tauschen){
        // Das Randfoto darf erst dann zurück in die Auswahl, wenn es mit
        // einem der neuen Fotos getauscht wurde. Keine Doppelbelegung.
        if(fotos.Count==0)return;
        var kachel=alt;
        if(tauschen){
            int i=fotos.Count-1;
            int platz=liste.IndexOf(fotos[i].Name);
            if(platz>=0){
                kachel=fotos[i];fotos[i]=alt;
                liste[platz]=alt.Name;
                if(opt.Modus==3)tisch=fotos.ToList();
            }
        }
        fotos.Add(kachel);
    }
    internal List<Foto> Collagenfolge(Auftrag job,int kante,double format,CancellationToken token){
        token.ThrowIfCancellationRequested();
        using(token.Register(()=>Stop=true)){
            var fotos=job==null?Szene(kante,format):Holen(job,kante);
            foreach(var f in fotos){
                token.ThrowIfCancellationRequested();
                if(f.Info==null)f.Info=Analyse.Pruefen(f,opt.Film.Gesichter);
                if(f.Gesamt==0){f.Gesamt=liste.Count;f.Nummer=Math.Max(1,liste.IndexOf(f.Name)+1);}
            }
            return fotos.ToList();
        }
    }
 }

 // Originalregie aus 0.9.4. Derselbe Zeichencode treibt Karten, Anprobe,
 // Wiedergabe und die Windows-Vorschau. Das Foto-Laden bleibt asynchron.
 internal sealed class Collagenlauf {
    readonly Optionen opt;
    readonly Regie regie;
    readonly Rect ort;
    readonly Rect detail;
    Blick kachel;
    readonly int seed;
    readonly bool original;
    Quelle quelle;
    double beginn,naechste;
    int schritte;
    internal double Intervall {get{return original?Math.Max(.05,naechste-beginn):0;}}
    internal bool Passt(Ansicht v,Rect r,Rect extra){
        return original&&v.S.Originalablauf&&v.Schritt!=null&&ort==r&&detail==extra&&opt.Name==Collagen.Name(v.S);
    }
    internal Collagenlauf(Ansicht v,Rect r,Rect extra=default(Rect)){
        ort=r;detail=extra;opt=Collagen.Einstellung(v.S);original=v.S.Originalablauf;
        if(detail.Width>0){
            opt.Maximum=Math.Max(1,opt.Maximum-1);opt.Minimum=Math.Max(1,opt.Minimum-1);
            opt.Regisseur.Anzahl=opt.Maximum;
        }
        seed=unchecked((v.Originale[0].Name??"").GetHashCode()+v.S.Animation*193);
        regie=new Regie(opt,seed,Math.Max(1,(int)Math.Round(r.Width)),Math.Max(1,(int)Math.Round(r.Height)),false);
        Nehmen(v);
    }
    void Kino(List<Foto> fotos,int art,double t){
        var szene=new Filmszene09{Art=art,Leitbild=fotos[0],Gesamt=fotos.Count};
        szene.Bilder.AddRange(fotos);
        regie.Film09.Beginnen(szene,t);
        naechste=regie.Film09.Wann;
        regie.Zeit(t);
    }
    void AuftragUebernehmen(Studio pro,Auftrag auftrag,List<Foto> bilder){
        var job=CollagenSchritt.Kopie(auftrag);
        // Die zweite Bühne kann wegen ihres Seitenverhältnisses eine andere
        // Zuordnung haben. Den betroffenen Platz anhand des Dateinamens finden.
        if(job.Art!=Aktion.Layout&&job.Fotos.Count==pro.Fotos.Length&&bilder.Count==pro.Fotos.Length){
            var reihe=pro.Fotos.Select(b=>job.Fotos.FindIndex(f=>f.Name==b.Foto.Name)).ToArray();
            if(reihe.All(i=>i>=0)){
                if(job.Index>=0)job.Index=Array.IndexOf(reihe,job.Index);
                var sortiert=reihe.Select(i=>bilder[i]).ToList();
                bilder.Clear();bilder.AddRange(sortiert);
            }else job.Art=Aktion.Layout;
        }
        pro.Naechste=job;
    }
    internal void Nehmen(Ansicht v){
        var fotos=v.Originale.ToList();
        bool erster=regie.Szenen==0;
        beginn=erster?0:naechste;
        if(detail.Width>0){
            int i=fotos.Count-1;
            var foto=fotos[i];fotos.RemoveAt(i);
            var a=v.S.Bilder[i];
            var fahrt=new Fahrt(opt,new Random(seed^foto.Name.GetHashCode()),foto,beginn);
            int typ=a.Kamera<0?v.S.Kamera:a.Kamera;
            if(typ>0){fahrt.Typ=typ-1;fahrt.Stil=opt.Film;}
            kachel=new Blick(foto,detail,opt,fahrt){Ausschnitt=a.Kopie()};
            if(!v.S.Bewegung&&a.Kamera<0)kachel.Ausschnitt.Kamera=0;
        }
        if(regie.Film09!=null){
            int art=regie.Film09.Naechste();
            Kino(fotos,art,beginn);
        }else{
            if(regie.Pro!=null&&!erster)AuftragUebernehmen(regie.Pro,v.Schritt.Daten,fotos);
            regie.Beginnen(fotos,opt.Intervall(false),beginn);
            naechste=regie.Pro!=null?regie.Pro.Wann:beginn+opt.Intervall(false);
            if(!original&&regie.Pro!=null)naechste=1.6;
        }
        regie.Kamera(v.S);
        if(!original)regie.Zeit(.56);
    }
    internal async Task<Ansicht> Folge(Ansicht v,Bilder bilder,int kante,CancellationToken token){
        if(regie.Film09!=null||opt.Maximum==1){
            // Die Filmregie wählt ihre Abschnitte selbst. Die Galerieauswahl
            // respektiert dabei das Limit der Szene, auch bei Fotowänden.
            // Bei einem Platz kann die klassische Collage nichts nachfüllen.
            var weiter=await bilder.Folge(v.S,false,v,kante,token);
            weiter.Schritt=new CollagenSchritt{Daten=regie.Pro==null?null:CollagenSchritt.Kopie(regie.Pro.Naechste)};
            return weiter;
        }
        var job=regie.Pro==null?null:CollagenSchritt.Kopie(regie.Pro.Naechste);
        double format=ort.Width/ort.Height;
        Foto extra=kachel==null?null:kachel.Foto;
        bool tauschen=job==null?regie.Szenen%3==0:job.Art==Aktion.Layout||regie.Pro.Anzahl==1;
        var fotos=await Task.Run(delegate{
            if(quelle==null)quelle=bilder.Collagenquelle(opt,seed,v.Originale.Take(v.Originale.Length-(extra==null?0:1)).ToList(),extra);
            var neu=quelle.Collagenfolge(job,kante,format,token);
            if(extra!=null)quelle.Wechselkachel(neu,extra,tauschen);
            return neu;
        },token);
        token.ThrowIfCancellationRequested();
        if(fotos.Count==0)return v.Kopie();
        var s=v.S.Kopie();
        for(int i=0;i<fotos.Count;i++){
            int n=Array.FindIndex(v.Originale,f=>f.Name==fotos[i].Name);
            s.Bilder[i]=n<0?v.S.Bilder[i].NeuesFoto(fotos[i].Name):v.S.Bilder[n].Kopie();
        }
        return new Ansicht(s,fotos.Select(f=>f.Bild).ToArray(),fotos.Select(f=>f.Info).ToArray(),fotos.ToArray()){
            Schritt=new CollagenSchritt{Daten=job}
        };
    }
    double uhr;
    internal void Zeit(double t){
        double u=beginn+t+(original?0:.56);
        uhr=u;
        // Im Szenentakt bleiben die Fotos bis zum nächsten Fotowechsel
        // dieselben. Die Regie darf ihre Form und den Fokus weiter bewegen.
        var pro=regie.Pro;
        if(!original&&u>=naechste&&pro!=null&&pro.Anzahl>1){
            var fotos=pro.Fotos.Select(b=>b.Foto).ToList();
            var job=new Auftrag{Art=Aktion.Layout,Fotos=fotos,Ziel=fotos.Count};
            if(opt.Galerie.Art==1)job.Phase=1;
            else if(opt.Galerie.Art==2){
                int phase=schritte%4;
                if(phase==0)job.Phase=1;
                if(phase==1){job.Art=Aktion.Auf;job.Phase=2;job.Index=schritte/4%fotos.Count;}
                if(phase==2){job.Art=Aktion.Zu;job.Phase=2;job.Index=pro.Haupt;}
                if(phase==3)job.Phase=3;
            }else if(opt.Vollbilder&&schritte%3==1){job.Art=Aktion.Auf;job.Index=schritte/3%fotos.Count;}
            else if(pro.Gross&&pro.Schritt!=Aktion.Zu){job.Art=Aktion.Zu;job.Index=pro.Haupt;}
            pro.Naechste=job;regie.Beginnen(fotos,opt.Intervall(false),u);
            naechste=u+Math.Max(2,pro.Dauer+(job.Art==Aktion.Auf?2:1.2));
            schritte++;
        }
        regie.Zeit(u);
    }
    internal void Zeichnen(DrawingContext d){
        d.PushClip(new RectangleGeometry(ort));
        d.PushTransform(new MatrixTransform(ort.Width/regie.Width,0,0,ort.Height/regie.Height,ort.X,ort.Y));
        regie.Zeichnen(d);
        d.Pop();d.Pop();
        if(kachel!=null)Regie.Bild(d,kachel.Foto,detail,kachel.Sichtbar(Math.Max(beginn,uhr)));
    }
 }
 internal partial class Tafel {
    Collagenlauf collage;
    bool fortsetzung;
    internal double OriginalIntervall{get{return collage==null?0:collage.Intervall;}}
    internal Task<Ansicht> OriginalFolge(Bilder bilder,int kante,CancellationToken token){
        return collage.Folge(Inhalt,bilder,kante,token);
    }
    void CollageStart(Tafel alt){
        var r=plan.bildraum;
        Rect extra=default(Rect);
        if(Inhalt.S.Stil==3){
            // Ein eigener Streifen schützt die Uhr auch während Vollbild- und
            // Fotowandfahrten. Die zusätzliche Kachel zählt zum Fotolimit.
            bool quer=r.Width>=r.Height;
            double g=Math.Min(Math.Min(r.Width,r.Height)*.12,Math.Max(2,Math.Min(r.Width,r.Height)*Inhalt.S.Abstand/720));
            double anteil=Inhalt.S.Anzahl<=3?.36:.268;
            double w=r.Width,h=r.Height;
            if(quer){
                r.Width=w*(1-anteil)-g;
                plan.Tafel=new Rect(w*(1-anteil),0,w*anteil,h);
            }else{
                r.Height=h*(1-anteil)-g;
                plan.Tafel=new Rect(0,h*(1-anteil),w,h*anteil);
            }
            if(Inhalt.Fotos.Length>1){
                extra=plan.Tafel;
                if(quer){
                    extra.Height=(h-g)*.52;
                    plan.Tafel=new Rect(extra.X,extra.Bottom+g,extra.Width,h-extra.Bottom-g);
                }else{
                    extra.Width=(w-g)*.52;
                    plan.Tafel=new Rect(extra.Right+g,extra.Y,w-extra.Right-g,extra.Height);
                }
                var haupt=new Aufteilung(r.Width,r.Height,Inhalt.Fotos.Length-1,new Szene{Abstand=Inhalt.S.Abstand});
                Array.Copy(haupt.Fotos,plan.Fotos,haupt.Fotos.Length);
                plan.Fotos[plan.Fotos.Length-1]=extra;
            }
            else plan.Fotos[0]=r;
        }
        if(alt!=null&&alt.collage!=null&&alt.collage.Passt(Inhalt,r,extra)){
            fortsetzung=true;collage=alt.collage;collage.Nehmen(Inhalt);
        }else collage=new Collagenlauf(Inhalt,r,extra);
    }
 }
}
