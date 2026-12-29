using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace Lichtspielhaus {
 internal static partial class Test {
    // Ein Zeitversatz deckt lange Laufzeiten ab, ohne die Windows-Uhr zu verstellen.
    static void Dauertest(string[] fotos){
        var bilder=fotos.Take(4).Select(f=>Foto.Laden(f,480)).Where(f=>f!=null).ToArray();
        Check(bilder.Length==4,"Vier Bilder für den Belastungstest");
        foreach(var f in bilder)f.Info=Analyse.Pruefen(f,false);
        int frames=0;
        foreach(int stil in new[]{2,3})for(int i=1;i<=6;i++){
            var s=new Szene{Stil=stil,Anzahl=4,Muster=i,Lebt=true,Musterzeit=1};
            s.Farbwelt=new Farbwelt{Periodisch=true,Quelle=i-1,Intensitaet=(i-1)%3,Tempo=300};
            var v=new Ansicht(s,bilder.Select(f=>f.Bild).ToArray(),bilder.Select(f=>f.Info).ToArray(),bilder);
            var t=new Tafel(v,1280,720,true,4);
            t.Measure(new Size(1280,720));t.Arrange(new Rect(0,0,1280,720));
            for(int j=0;j<600;j++){
                t.Zeit(48*3600+j/30.0);t.Arrange(new Rect(0,0,1280,720));frames++;
                if(j%100==0)Check(Pixel(t,1280,720).Any(x=>x!=0),"Bild nach Zeitsprung");
            }
        }
        Console.WriteLine("OK  "+frames+" Layout-Updates mit 48 Stunden simulierter Laufzeit, sechs Muster in Classic und Mosaic");
    }
    static async Task ZeitTests(string[] fotos){
        var p=new Projekt{Mischen=false,Quellen=fotos.Take(6).ToList()};
        var a=new Szene{Name="Eins",Dauer=12,Fotozeit=4,Anzahl=2,Wechsel=1,Szenenwechsel=4,Szeneneffektzeit=13};
        a.Bilder[0].Uebergang=2;a.Bilder[0].Zehntel=17;
        var b=new Szene{Name="Zwei",Unbegrenzt=true,Dauer=3599999,Fotozeit=0};
        p.Szenen.Add(a);p.Szenen.Add(b);p.Normal();
        var t=new Zeitplan(p,false);
        t.Eintritt(0);Check(t.Termin==4&&!t.SzeneFaellig&&t.Index==0,"Erster Fototakt");
        t.Foto(4,0);Check(t.Termin==8&&t.Ende==12,"Unabhängige Szenenuhr");
        t.Foto(8,0);Check(t.Termin==12&&t.SzeneFaellig,"Gleichzeitige Termine");
        t.Eintritt(12);Check(t.Index==1&&double.IsInfinity(t.Termin)&&!t.Letzte,"Unbegrenzt ohne Fotowechsel");
        b.Fotozeit=21;t.Foto(12,0);Check(t.Termin==33&&!t.SzeneFaellig,"Unbegrenzt mit Fotowechsel");
        p.Wiederholen=false;Check(t.Letzte,"Letzte Szene");
        p.Wiederholen=true;t.Eintritt(33);Check(t.Index==0,"Endlosschleife");
        var datei=Path.Combine(ziel,"Szenenzeit.xml");p.Speichern(datei);
        string warn;var alt=Projekt.Lesen(datei,out warn);
        Check(warn==""&&alt.Szenen[1].Unbegrenzt&&alt.Szenen[1].Dauer==3599999&&alt.Szene.Fotozeit==4,"Zeit als XML");
        var profil=Profilbruecke.Erstellen(p,"Zeitprofil");
        var neu=new Projekt();neu.Szenen.Add(new Szene());neu.Normal();Profilbruecke.Anwenden(neu,profil);
        Check(neu.Szene.Bilder[0].Zehntel==17&&neu.Szene.Szenenwechsel==4&&neu.Szene.Fotozeit==4,"Zeit im Profil");
        a.Dauer=2;a.Fotozeit=1;b.Unbegrenzt=false;b.Dauer=1;b.Fotozeit=0;p.Wiederholen=false;
        var bilder=new Bilder(Sammlung.Lesen(p,CancellationToken.None),false);
        var erste=await bilder.Folge(a,true,null,450,CancellationToken.None);
        var folge=await bilder.Folge(a,false,erste,450,CancellationToken.None);
        Check(folge.S.Bilder[0].Uebergang==2&&folge.S.Bilder[0].Zehntel==17,"Feldwechsel beim Fototausch");
        var vorher=new Tafel(erste,384,216,false,0);
        foreach(int art in new[]{1,2,3,4})foreach(int stil in new[]{0,2,3}){
            var v=erste.Kopie();v.S.Uhr=art;v.S.Stil=stil;v.S.UhrAutomatisch=true;
            var buehne=new Buehne(1.6);
            buehne.Anzeige(v,true,false,12);
            var u=buehne.Oben;
            u.Measure(new Size(buehne.W,buehne.H));u.Arrange(new Rect(0,0,buehne.W,buehne.H));
            Pixel(u,(int)buehne.W,(int)buehne.H);
            var start=u.Uhr;
            Check(!u.UhrWechsel(59.99,buehne.Jetzt)&&u.Uhr==start,"Uhr bis zum Wechsel fest");
            Check(u.UhrWechsel(60,buehne.Jetzt)&&u.UhrWechsel(60.75,buehne.Jetzt),"Uhr blendet über");
            Check(!u.UhrWechsel(61.5,buehne.Jetzt),"Überblendung beendet");
            Pixel(u,(int)buehne.W,(int)buehne.H);
            Check(u.Uhr!=start&&u.Bereich(true).Contains(u.Uhr),"Uhr mit Datum im vorgesehenen Bereich");
            v.S.UhrAutomatisch=false;u.UhrStart();
            Check(!u.UhrWechsel(120,buehne.Jetzt),"Uhrwechsel ausgeschaltet");
            buehne.Stop();
        }
        Console.WriteLine("OK  Digitale und analoge Uhr mit Datum, 60 Sekunden und 1,5 Sekunden Überblendung");
        for(int i=0;i<5;i++){
            folge.S.Bilder[0].Uebergang=i;
            var tafel=new Tafel(folge,384,216,false,0);
            Check(tafel.WechselVon(vorher,8,2,-1)==1,"Fotoübergang");
            tafel.Measure(new Size(384,216));tafel.Arrange(new Rect(0,0,384,216));
            tafel.Zeit(1);Check(Pixel(tafel,384,216).Any(x=>x!=0)&&tafel.Laeuft==(i>0),"Dauer des Platzes "+i);
            tafel.Zeit(2);Check(!tafel.Laeuft,"Seitenwechsel abgeschlossen");
        }
        Check(new Tafel(folge,384,216,false,0).WechselVon(vorher,8,2,-1,true)==4,"Getrennter Szenenübergang");
        var links=new Buehne(1.6);var rechts=new Buehne(.8);
        var spiel=new Spiel(bilder,new List<Buehne>{links,rechts},450);
        var gesehen=new List<int>();bool fertig=false;
        spiel.Ausgabe=(ansicht,i)=>{gesehen.Add(i);Check(links.Bild==rechts.Bild,"Synchroner Fototakt");};
        spiel.Fertig=()=>fertig=true;
        spiel.Start(p,erste,false);await Warte(()=>fertig,8000);
        Check(gesehen.SequenceEqual(new[]{0,0,1})&&!spiel.Aktiv&&links.Bild.S.Name=="Zwei","Ende ohne Wiederholung");
        links.Stop();rechts.Stop();
        Console.WriteLine("OK  Szenen- und Fototakt, Zeitgrenzen, Endlosschleife, Standbild, Einzelübergänge, XML und Profil");
    }
 }
}
