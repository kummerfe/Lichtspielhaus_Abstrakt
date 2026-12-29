using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Lichtspielhaus {
 internal static partial class Test {
    static byte[] Aufnahme(Tafel tafel,double sekunde){
        tafel.Zeit(sekunde);
        var groesse=new Size(tafel.Width,tafel.Height);
        tafel.Measure(groesse);tafel.Arrange(new Rect(groesse));
        return Pixel(tafel,(int)tafel.Width,(int)tafel.Height);
    }
    static void Rastertest(Ansicht v){
        foreach(var format in new[]{new Size(512,288),new Size(266,512)})foreach(double phase in new[]{0,2.7,4.3,5.1}){
            var raster=new Raster(format.Width,format.Height,0,phase,90);
            foreach(int n in new[]{1,2,7,9,10}){
                raster.Planen(v.Originale.Take(n).ToList());
                foreach(double t in new[]{0,1.3,4.2,9.3}){
                    var felder=raster.Felder(t).Take(n).ToArray();
                    Check(felder.All(r=>r.Width>0&&r.Height>0),"Positives Raster bis zehn");
                    Check(Math.Abs(felder.Sum(r=>r.Width*r.Height)-format.Width*format.Height)<.01,"Lückenloses Raster");
                    Check(!felder.Where((r,i)=>felder.Take(i).Any(q=>Rect.Inflate(q,-.001,-.001).IntersectsWith(r))).Any(),"Keine überlappenden Zellen");
                }
            }
        }
    }
    static async Task WenigeFotos(Ansicht v){
        int durchlauf=Environment.GetCommandLineArgs().Any(arg=>arg=="lang"||arg=="--lang")?15:4;
        foreach(int n in new[]{1,2})foreach(int stil in new[]{0,3}){
            var quelle=new Sammlung();
            quelle.Fotos.AddRange(v.Originale.Take(n).Select(f=>f.Name));
            quelle.Fotos.Add(Path.Combine(ziel,"FehlendesFoto.png"));
            quelle.Namen.UnionWith(quelle.Fotos);
            var bilder=new Bilder(quelle,false);
            for(int i=1;i<=10;i++){
                var s=v.S.Kopie();s.Animation=i;s.Anzahl=10;s.Minimum=3;s.Stil=stil;s.Dynamisch=true;s.Originalablauf=true;
                var a=new Ansicht(s,v.Fotos.Take(n).ToArray(),v.Infos.Take(n).ToArray(),v.Originale.Take(n).ToArray());
                var tafel=new Tafel(a,488,100,true,30);
                for(int j=0;j<durchlauf;j++){
                    double takt=tafel.OriginalIntervall;
                    Check(takt>0&&takt<=120,"Panoramatakt "+Collagen.Name(s));
                    Aufnahme(tafel,takt*.8);
                    var neu=await tafel.OriginalFolge(bilder,384,CancellationToken.None);
                    Check(neu.Fotos.Length>0&&neu.Fotos.Length<=n&&neu.Originale.Select(f=>f.Name).Distinct().Count()==neu.Fotos.Length,"Kleine Sammlung "+Collagen.Name(s));
                    tafel=new Tafel(neu,488,100,true,30,tafel);
                    if(stil==3)Check(tafel.Rahmen.All(r=>!r.IntersectsWith(tafel.Schmuck)),"Freie Uhrkachel");
                    Aufnahme(tafel,.31);
                }
            }
        }
        Console.WriteLine("OK  Panorama, 1–2 Fotos bei zehn Plätzen, fehlende Datei und "+(40*durchlauf)+" Originalwechsel");
    }
    static void Vergleich094(Ansicht v,Stil stil,int nr){
        // Den Originalrenderer mit der unveränderten 0.9.4-Vorlage aufrufen,
        // danach dieselben Fotos und Startbedingungen an abstrakt übergeben.
        var o=stil.Kopie<Optionen>(stil.Name);
        var fotos=v.Originale.Take(o.Maximum).ToList();
        int seed=unchecked(fotos[0].Name.GetHashCode()+nr*193);
        var regie=new Regie(o,seed,320,180,false);
        if(regie.Film09!=null){
            var film=new Filmszene09{Art=regie.Film09.Naechste(),Leitbild=fotos[0],Gesamt=fotos.Count};
            film.Bilder.AddRange(fotos);regie.Film09.Beginnen(film,0);
        }else regie.Beginnen(fotos,o.Intervall(false),0);
        var s=new Szene{Animation=nr,Originalablauf=true,Anzahl=o.Maximum,Dynamisch=true,Minimum=o.Minimum};
        for(int i=0;i<fotos.Count;i++)s.Bilder[i].Pfad=fotos[i].Name;
        var a=new Ansicht(s,fotos.Select(f=>f.Bild).ToArray(),fotos.Select(f=>f.Info).ToArray(),fotos.ToArray());
        var feld=new Rect(0,0,320,180);
        var lauf=new Collagenlauf(a,feld);
        foreach(double t in new[]{.9,2.1}){
            var alt=new DrawingVisual();var neu=new DrawingVisual();
            regie.Zeit(t);lauf.Zeit(t);
            using(var d=alt.RenderOpen()){
                d.PushClip(new RectangleGeometry(feld));regie.Zeichnen(d);d.Pop();
            }
            using(var d=neu.RenderOpen())lauf.Zeichnen(d);
            Check(Pixel(alt,320,180).SequenceEqual(Pixel(neu,320,180)),"Pixelvergleich mit 0.9.4 · "+stil.Name);
        }
    }
    static async Task Animationstests(Ansicht v){
        Rastertest(v);
        await WenigeFotos(v);
        var original=Stil.Vorlagen();
        var pfad=Path.Combine(ziel,"Animation.xml");
        for(int i=1;i<=Collagen.Namen.Length;i++){
            string name=Collagen.Namen[i-1];
            Vergleich094(v,original.First(x=>x.Name==name),i);
            var einzeln=v.Kopie();einzeln.S.Animation=i;einzeln.S.Originalablauf=true;einzeln.S.Anzahl=1;
            einzeln=new Ansicht(einzeln.S,new[]{v.Fotos[0]},new[]{v.Infos[0]},new[]{v.Originale[0]});
            var start=new Tafel(einzeln,320,180,true,10);
            var wechsel=await start.OriginalFolge(e.bilder,384,CancellationToken.None);
            Check(wechsel.Fotos.Length==1&&wechsel.Originale[0].Name!=v.Originale[0].Name,name+" mit nur einem Platz");
            Aufnahme(new Tafel(wechsel,320,180,true,10,start),.7);
            var duo=v.S.Kopie();duo.Stil=3;duo.Anzahl=duo.Minimum=2;duo.Dynamisch=false;
            duo.Animation=i;duo.Originalablauf=true;
            var paar=new Ansicht(duo,v.Fotos.Take(2).ToArray(),v.Infos.Take(2).ToArray(),v.Originale.Take(2).ToArray());
            var mosaik=new Tafel(paar,320,180,true,10);
            bool frischesBild=false;
            for(int j=0;j<4&&!frischesBild;j++){
                var weiter=await mosaik.OriginalFolge(e.bilder,384,CancellationToken.None);
                frischesBild=weiter.Originale.Any(f=>paar.Originale.All(alt=>alt.Name!=f.Name));
                mosaik=new Tafel(weiter,320,180,true,10,mosaik);
                Aufnahme(mosaik,.4);
            }
            Check(frischesBild,name+" wechselt auch im Zweier-Mosaic die Fotos");
            var p=new Projekt();p.Szenen.Add(new Szene());p.Normal();
            Profilbruecke.Anwenden(p,original.First(x=>x.Name==name));
            Check(p.Szene.Animation==i&&p.Szene.Originalablauf,name+" aus 0.9.4");
            p.Szene.Anzahl=10;p.Szene.Stil=3;
            var profil=Profilbruecke.Erstellen(p,"Meine Animation");
            p.Szene.Animation=0;
            Profilbruecke.Anwenden(p,profil);
            p.Speichern(pfad);string warn;
            p=Projekt.Lesen(pfad,out warn);
            Check(warn==""&&p.Szene.Animation==i&&p.Szene.Originalablauf&&p.Szene.Anzahl==10&&p.Szene.Stil==3,name+" in Profil und Projekt");
            var a=v.Kopie();a.S.Animation=i;a.S.Anzahl=10;a.S.Dynamisch=false;
            for(int stil=0;stil<4;stil++){
                a.S.Stil=stil;a.S.Originalablauf=false;
                var tafel=new Tafel(a,320,180,true,10);
                var anfang=Aufnahme(tafel,.75);Aufnahme(tafel,1.62);var ende=Aufnahme(tafel,4);
                Check(!anfang.SequenceEqual(ende)&&tafel.OriginalIntervall==0,name+" in Stimmung "+stil);
                Check(tafel.Schmuck.IsEmpty==(stil<2),name+" mit Uhr");
                foreach(double t in new[]{16,18.3,30,31,42,45.1,50,53,60,65})Aufnahme(tafel,t);
            }
            a.S.Originalablauf=true;a.S.Stil=3;a.S.Dynamisch=true;a.S.Minimum=2;
            var breit=new Tafel(a,320,180,true,10);
            var hoch=new Tafel(a,180,320,true,10);
            for(int j=0;j<7;j++){
                double takt=breit.OriginalIntervall;
                Check(takt>0&&takt<=120,name+" mit eigenem Zeitplan");
                Aufnahme(breit,takt*.8);Aufnahme(hoch,takt*.8);
                var neu=await breit.OriginalFolge(e.bilder,600,CancellationToken.None);
                Check(neu.Fotos.Length>=1&&neu.Fotos.Length<=10&&neu.Originale.Select(f=>f.Name).Distinct().Count()==neu.Fotos.Length,name+" eindeutige Fotos");
                breit=new Tafel(neu,320,180,true,10,breit);
                hoch=new Tafel(neu,180,320,true,10,hoch);
                Check(breit.Rahmen.All(r=>!r.IntersectsWith(breit.Schmuck))&&hoch.Rahmen.All(r=>!r.IntersectsWith(hoch.Schmuck)),"Uhr neben den Fotos");
                Aufnahme(breit,.3);Aufnahme(hoch,.3);
            }
        }
        Klick("Animationen");
        await Task.Delay(450);
        Func<string,bool> sichtbar=name=>Kinder<Button>(e.W).Any(b=>System.Windows.Automation.AutomationProperties.GetName(b)==name&&b.IsVisible);
        Check(Collagen.Namen.Count(sichtbar)==6,"Sechs direkte Karten");
        Ausblenden();FotoAusgabe("Animationen");
        Klick("Alle anzeigen");await Task.Delay(450);
        Check(Collagen.Namen.All(sichtbar),"Alle zehn Karten");
        int stimmung=e.P.Szene.Stil,uhr=e.P.Szene.Uhr;
        Klick("Floating Memories");await Task.Delay(450);
        Check(e.P.Szene.Animation==8&&e.P.Szene.Stil==stimmung&&e.P.Szene.Uhr==uhr,"Nur Animation ändern");
        Ausblenden();FotoAusgabe("AlleAnimationen");
        Klick("Ohne Animation");Klick("Weniger anzeigen");Klick("Zurück zur Anpassung");
        Check(e.P.Szene.Animation==0,"Animation beenden");
        Console.WriteLine("OK  Zehn Originalanimationen, Pixelvergleich 0.9.4, zehn Fotos, vier Stimmungen, Originaltakt, Quer- und Hochformat, Vorschaukarten");
    }
 }
}
