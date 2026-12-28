using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Collections.Generic;
using System.Threading;

namespace Lichtspielhaus {
 internal static partial class Pruefung {
    static Optionen Testoptionen(string temp){
        var o=Stil.Vorlagen().First(p=>p.Name=="Cinematic Pro").Kopie<Optionen>("Cinematic Pro");
        o.Ordner.Add(Path.Combine(temp,"Serie"));o.Testpfad=Path.Combine(temp,"Daten15");o.Film.Gesichter=false;
        return o;
    }
    static void Auswahl151(string temp){
        string basis=Path.Combine(temp,"Serie");
        int wechsel=0;
        foreach(int anzahl in new[]{1,3,7,10,12}){
            string dir=Directory.CreateDirectory(Path.Combine(temp,"Vorrat"+anzahl)).FullName;
            for(int i=0;i<anzahl;i++)File.Copy(Path.Combine(basis,i.ToString("D2")+".png"),Path.Combine(dir,i+".png"));
            File.WriteAllText(Path.Combine(dir,"nichtlesbar.jpg"),"");
            foreach(int modus in new[]{4,5})foreach(int behalten in new[]{0,1,2})foreach(bool mischen in new[]{true,false}){
                var o=Testoptionen(temp);o.Modus=modus;o.Mischen=mischen;o.Ordner[0]=dir;
                o.Plan.Uebernahme=behalten;o.Vollbilder=false;
                o.Plan.FotoVon=o.Plan.FotoBis=600;o.Plan.FormVon=o.Plan.FormBis=7;
                var q=new Quelle(o,81);var s=new Studio(o,25,1280,720,1,false);
                var alt=new HashSet<string>();var letzterRest=new HashSet<string>();
                int[] zahlen={5,4,7,7,3,5,4,4,4,6,9,3,6};
                for(int i=0;i<zahlen.Length;i++){
                    var job=s.Naechste;
                    if(i>0)job.Art=Aktion.Layout;
                    job.Ziel=zahlen[i];
                    var fotos=q.Holen(job,320);
                    var aktuell=new HashSet<string>(fotos.Select(b=>b.Name));
                    Check(aktuell.Count==Math.Min(anzahl,job.Ziel)&&aktuell.Count==fotos.Count,"Kachelzahl oder doppelter Pfad");
                    s.Nehmen(fotos,s.Wann);
                    if(i>0){
                        var rest=new HashSet<string>(alt.Intersect(aktuell));
                        int muss=Math.Max(0,alt.Count+aktuell.Count-anzahl);
                        int erwartet=behalten==2?Math.Min(alt.Count,aktuell.Count):Math.Max(behalten,muss);
                        Check(rest.Count==erwartet,"Übernahmen "+modus+"/"+behalten+"/"+anzahl+"/"+i);
                        if(behalten==1&&muss<=1&&letzterRest.Count<alt.Count)
                            Check(!rest.Overlaps(letzterRest),"Gleiches Foto dreimal behalten");
                        letzterRest=rest;wechsel++;
                    }
                    alt=aktuell;
                }
            }
        }
        foreach(int modus in new[]{4,5}){
            var o=Testoptionen(temp);o.Modus=modus;o.Vollbilder=false;
            o.Plan.FotoVon=o.Plan.FotoBis=5;o.Plan.FormVon=o.Plan.FormBis=600;
            var q=new Quelle(o,37);var s=new Studio(o,7,1280,720,1,false);
            var sichtbar=new HashSet<string>();
            for(int i=0;i<=4;i++){
                var job=s.Naechste;
                var fotos=q.Holen(job,320);s.Nehmen(fotos,s.Wann);
                if(i==0)sichtbar.UnionWith(fotos.Select(f=>f.Name));
                Check(fotos.Count(f=>sichtbar.Contains(f.Name))==4-i,"Älteste Kachel zuerst");
            }
        }
        Console.WriteLine("OK: "+wechsel+" Layoutwechsel mit kleinen Ordnern, defekter Datei, drei Auswahlarten und beiden Pro-Modi. Älteste Fotos zuerst.");
    }
    static void Menue15(string temp){
        var o=Testoptionen(temp);var e=new Einstellungen(o);
        var w=e.fenster;
        Action<string> klick=n=>((Button)w.FindName(n)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Action<string> um=n=>{var b=(CheckBox)w.FindName(n);b.IsChecked=b.IsChecked!=true;b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));};
        var wechsel=(ComboBox)w.FindName("Uebernahme");
        Check(wechsel.SelectedIndex==0,"Standard für Übernahmen");
        wechsel.SelectedIndex=1;
        Check(e.Werte().Plan.Uebernahme==1,"Ein Foto behalten");
        um("Fahrt2");um("Effekt3");um("Dunkel");
        Check(e.Werte().Film.Fahrten==123&&e.Werte().Film.Effekte==55&&!e.Werte().Dunkel,"Einzelauswahl");
        ((ComboBox)w.FindName("Gewicht")).SelectedIndex=6;
        ((TextBox)w.FindName("NeuerName")).Text="Reisen 1.5";klick("Merken");
        var p=Path.Combine(temp,"Stil.xml");var s=e.Werte();
        Einstellungen.Exportieren(p,s);
        var profil=Einstellungen.Importieren(p);
        Check(profil.Plan.Uebernahme==1&&profil.Name=="Reisen 1.5"&&profil.Film.Effekte==55&&!File.ReadAllText(p).Contains(temp),"Export ohne Pfade");
        s.Speichern(p);var neu=Optionen.Lesen(p);
        Check(neu.Plan.Uebernahme==1&&neu.Eigene.Single().Plan.Uebernahme==1&&neu.Modus==5&&neu.Film.Fahrten==123&&neu.Regeln[0].Anteil==7&&neu.Eigene.Single().Film.Effekte==55&&neu.Dunkel,"XML 1.5");
        ((RadioButton)w.FindName("Tab6")).IsChecked=true;klick("Standard");Check(e.Werte().Film.Effekte==63&&e.Werte().Film.Fahrten==123,"Reiter zurücksetzen");
        ((RadioButton)w.FindName("Tab4")).IsChecked=true;klick("Standard");Check(e.Werte().Plan.Uebernahme==0,"Ablauf zurücksetzen");
        w.Close();
        Console.WriteLine("OK: 1.5 Profil, Export ohne Pfade, Import, Einzelauswahl und Zurücksetzen");
    }
    static void KinoPruefen(string temp){
        var o=Testoptionen(temp);var ordner=o.Ordner[0];o.Mischen=false;o.Echt=true;
        var q=new Quelle(o,41);
        var f=q.Holen(new Auftrag{Art=Aktion.Start,Fotos=new List<Foto>(),Ziel=4},240);
        Check(f.Count==4&&f.All(x=>x.Info!=null),"Analyse");
        q.Gezeigt(f);
        var neu=new Quelle(o,41).Holen(new Auftrag{Art=Aktion.Start,Fotos=new List<Foto>(),Ziel=4},240);
        Check(!neu.Any(x=>f.Any(b=>b.Name==x.Name)),"Keine Wiederholung nach Neustart");
        Check(!File.ReadAllText(Directory.GetFiles(o.Testpfad,"Verlauf*.txt")[0]).Contains(temp),"Nur Hashwerte");
        o.Echt=false;o.Film.Cache=true;var test=new Quelle(o,10){Vorschau=true};
        var job=new Auftrag{Art=Aktion.Start,Fotos=new List<Foto>(),Ziel=4};
        test.Holen(job,320);
        Check(Directory.GetFiles(Path.Combine(o.Testpfad,"Miniaturen")).Length>=4,"Miniaturcache");
        var extra=Directory.CreateDirectory(Path.Combine(ordner,"Mehr")).FullName;
        File.Copy(f[0].Name,Path.Combine(extra,"Mehr.png"));
        test.NeuSuchen();test.Holen(job,320);
        for(int i=0;i<60&&test.Gefunden<13;i++){Thread.Sleep(30);test.Holen(job,320);}
        Check(test.Gefunden==13,"Nachladen");
        o.Ignoriert.Add(extra);var gefiltert=new Quelle(o,1);gefiltert.Holen(job,200);
        Check(gefiltert.Gefunden==12,"Ordnerausschluss");
        o.Ordner.Add(extra);o.Mischen=true;o.Regeln.Add(new QuelleRegel{Pfad=extra,Anteil=3});
        int treffer=Enumerable.Range(0,2000).Count(i=>gefiltert.Wunsch()==extra);
        Check(treffer>1370&&treffer<1630,"Gewicht");
        Check(Foto.NormalPfad(Foto.DateiPfad(@"\\server\Bilder\"+new string('a',263)))==@"\\server\Bilder\"+new string('a',263),"Langer UNC-Pfad");
        var muster=new Inhalt();muster.Hinzu(new Rect(.01,.06,.17,.22));muster.Hinzu(new Rect(.73,.38,.22,.35));
        f[0].Info=muster;o.Film.Gesichter=true;
        int n=0;
        for(int j=0;j<7;j++){
            var weg=new Fahrt(o,new Random(125),f[0],0){Typ=j};
            foreach(var r in new[]{new Rect(0,0,500,1300),new Rect(1,2,4000,800)}){
                for(int i=0;i<500;i++){
                    var b=weg.Kino(f[0],r,i*.09,false);var g=muster.Rahmen;
                    Check(Rect.Inflate(r,.001,.001).Contains(new Rect(b.X+g.X*b.Width,b.Y+g.Y*b.Height,g.Width*b.Width,g.Height*b.Height)),"Gruppenausschnitt");
                }
            }
        }
        for(int typ=0;typ<6;typ++)foreach(bool hoch in new[]{false,true}){
            o.Film.Effekte=1<<typ;
            var r=new Regie(o,17,hoch?1080:3840,hoch?1920:2160,false);
            var s=r.Pro;r.Beginnen(f,5,0);
            foreach(var art in new[]{Aktion.Auf,Aktion.Zu}){
                double t=art==Aktion.Auf?5:12;
                var vor=Frame(r,t);s.Naechste.Art=art;s.Naechste.Index=0;r.Beginnen(s.Naechste.Fotos,5,t);
                Check(s.effekt==typ&&Math.Abs(r.Dauer-o.Film.Zeiten[typ]*.1)<.001,"Effektdauer");
                var letzte=Frame(r,t);
                foreach(var p in vor)Check(letzte.ContainsKey(p.Key)&&Weg(p.Value,letzte[p.Key])<.00001,"Sprung zum Effektbeginn "+typ+" "+art);
                for(int i=1;i<=r.Dauer*60+2;i++){
                    var jetzt=Frame(r,t+i/60.0);
                    Check(jetzt.Count>0,"Leeres Bild");
                    foreach(var b in jetzt)if(letzte.ContainsKey(b.Key)){
                        Check(Weg(b.Value,letzte[b.Key])>1e-8,"Stillstand bei "+Filmstil.Namen[typ]);n++;
                    }
                    letzte=jetzt;
                }
            }
        }
        Console.WriteLine("OK: 7 Kameras, 6 Effekte, "+n+" Bildvergleiche, Gruppenschutz, Verlauf, Cache, Nachladen und Gewichtung");
    }
 }
}

