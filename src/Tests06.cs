using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Diagnostics;

namespace Lichtspielhaus{
 internal static partial class Pruefung{
    static void Haus06(string temp){
        var b=new Beschriftung();b.Titel.An=b.Datum.An=b.Uhr.An=true;b.Text="Über den Dächern\nGrüße aus Wien · Österreich";
        int n=0;
        var dg=new DrawingGroup();var box=new Rect[3];
        foreach(var font in SchriftEbene.Favoriten.Where(SchriftEbene.Lokal.ContainsKey)){
            foreach(bool hoch in new[]{true,false}){
                int w=hoch?720:3840,h=hoch?1280:2160;
                foreach(int stelle in Enumerable.Range(0,9)){
                    foreach(int j in Enumerable.Range(0,3)){
                        var a=b.Teil(j);a.X=stelle%3*50;a.Y=stelle/3*50;a.Groesse=stelle%2==0?220:30;
                        a.Familie=font;a.Format=stelle%5;a.Stil=(stelle+j)%5;
                    }
                    using(var dc=dg.Open())SchriftEbene.Malen(dc,b,w,h,new DateTime(2026,12,14,20,10,57),box);
                    foreach(var x in box){Check(!x.IsEmpty&&new Rect(0,0,w,h).Contains(x),"Schriftrand "+font);n++;}
                }
            }
        }
        Console.WriteLine("OK: "+n+" Textpositionen, "+SchriftEbene.Favoriten.Count(SchriftEbene.Lokal.ContainsKey)+" kuratierte Schriften aus "+SchriftEbene.Schriften.Length);
        Console.WriteLine(String.Join(" / ",SchriftEbene.Favoriten.Where(SchriftEbene.Lokal.ContainsKey)));
        var a1=Testoptionen(temp);
        a1.Speicher.Index=a1.Speicher.Merkmale=true;a1.Echt=true;a1.Film.Cache=false;
        a1.Testpfad=Path.Combine(temp,"Test06");
        var quelle=new Quelle(a1,6);
        var job=new Auftrag{Ziel=5,Art=Aktion.Start,Fotos=new List<Foto>()};
        var erste=quelle.Holen(job,400);quelle.Gezeigt(erste);
        Check(erste.Count==5&&Directory.GetFiles(Path.Combine(a1.Testpfad,"Index")).Length==1,"Index");
        Check(Directory.GetFiles(Path.Combine(a1.Testpfad,"Analyse")).Length>=5,"Merkmale");
        var weitere=new Quelle(a1,6).Holen(job,400);
        Check(weitere.Count==5&&!erste.Select(f=>f.Name).Intersect(weitere.Select(f=>f.Name)).Any(),"Wiederholung");
        Check(Quelle.Groesse(a1.Testpfad,false)>0&&Quelle.Groesse(a1.Testpfad,true)==0&&Quelle.Groesse(a1.Testpfad,false)==0,"Cache leeren");
        Check(Directory.GetFiles(a1.Testpfad,"Verlauf*.txt").Length==1,"Verlauf bleibt");
        var bilder=Directory.GetFiles(a1.Ordner[0],"*.png").Take(12).Select(p=>Foto.Laden(p,330)).ToList();
        foreach(var f in bilder)f.Info=Analyse.Pruefen(f,false);
        int schritte=0,flug=0;
        foreach(var stil in Stil.Vorlagen().Skip(8).Where(s=>!s.Kino09.Aktiv)){
            foreach(int route in Enumerable.Range(0,6)){
                var o=stil.Kopie<Optionen>(stil.Name);o.Galerie.Route=route;
                o.Galerie.Rahmen=(route+schritte)%8;o.Galerie.Untergrund=(route+schritte)%7;
                int seed=39+route;var r=new Regie(o,seed,route%2==0?1280:720,route%2==0?720:1280,false);
                var studio=r.Pro;
                var seen=new HashSet<int>();
                for(int act=0;act<16;act++){
                    double t=studio.Wann;var wunsch=studio.Naechste;
                    var fotos=bilder.Skip(act%3).Take(wunsch.Ziel).ToList();
                    if(wunsch.Art!=Aktion.Layout&&wunsch.Art!=Aktion.Start)fotos=wunsch.Fotos;
                    if(wunsch.Phase==1){wunsch.Rand=bilder.Skip(9).Take(3).ToList();flug++;}
                    seen.Add(wunsch.Phase);
                    r.Beginnen(fotos,5,t);
                    Check(studio.Wann>=t+studio.Dauer-.001&&studio.Wann<t+100,"Ablauf "+stil.Name);
                    foreach(double anteil in new[]{.001,.25,.5,.75,.999}){
                        var frame=Frame(r,t+anteil*studio.Dauer);
                        Check(frame.Count>0&&frame.Values.All(q=>q.Width>0&&q.Height>0&&!(Double.IsInfinity(q.Width)||Double.IsNaN(q.Height))),"Galerie leeres Bild");
                        schritte++;
                    }
                }
                if(o.Galerie.Art>0)Check(seen.Contains(1),"Fehlende Kamerafahrt");
                if(o.Galerie.Art==2)Check(seen.Contains(3),"Parallax fehlt");
            }
        }
        Check(Schirmplan.Aufbau(new[]{new System.Drawing.Rectangle(-1600,0,1600,900),new System.Drawing.Rectangle(0,0,1920,1080)},2)[0].Width==3520,"Monitorgrenzen");
        var plan=new Optionen{Monitore=new Schirme{Art=3}};
        Check(Schirmplan.Aus(plan,1,null).Modus==1&&Schirmplan.Aus(plan,2,null).Modus==5,"Satelliten");
        Console.WriteLine("OK: Bildindex, Merkmale, Verlauf, Cache, Bildschirmplan. "+schritte+" Galerie-Zeitpunkte, "+flug+" Fahrten");
    }
    static void Fenster06(string temp){
        var o=Stil.Vorlagen().Last().Kopie<Optionen>("Cinematic Gallery");o.Dunkel=true;
        var e=new Einstellungen(o);var w=e.fenster;
        w.WindowStartupLocation=WindowStartupLocation.Manual;w.Left=-19000;w.Top=-19000;w.ShowActivated=false;w.ShowInTaskbar=false;
        w.Show();
        Action<string> klick=n=>((Button)w.FindName(n)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Action<string> haken=n=>{var cb=(CheckBox)w.FindName(n);cb.IsChecked=!cb.IsChecked;cb.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));};
        Action<string> zeige=n=>((RadioButton)w.FindName(n)).IsChecked=true;
        Func<string,ComboBox> c=n=>(ComboBox)w.FindName(n);
        Warte(()=>e.buehne.Anzahl==5);
        var vorher=e.buehne;
        zeige("Tab8");
        foreach(int set in new[]{0,1,2}){klick("Schrift"+set);var b=e.Werte().Schrift;
            Check(SchriftEbene.Lokal.ContainsKey(b.Titel.Familie)&&SchriftEbene.Lokal.ContainsKey(b.Uhr.Familie)&&SchriftEbene.Lokal.ContainsKey(b.Datum.Familie),"Schriftset");}
        haken("Anzeigen");
        c("Familie").SelectedItem=SchriftEbene.Lokal.ContainsKey("Century Gothic")?"Century Gothic":"Georgia";
        c("Position").SelectedIndex=3;e.Verschieben(96,4);
        ((Slider)w.FindName("Grad")).Value=88;
        zeige("Teil1");haken("Anzeigen");e.Verschieben(96,15);c("Format").SelectedIndex=1;
        c("Familie").SelectedItem=SchriftEbene.Lokal.ContainsKey("Garamond")?"Garamond":"Georgia";
        ((Slider)w.FindName("Grad")).Value=37;
        zeige("Teil2");((TextBox)w.FindName("EigenerText")).Text="Ein Abend in Wien";
        c("Familie").SelectedItem=SchriftEbene.Lokal.ContainsKey("Baskerville Old Face")?"Baskerville Old Face":"Georgia";
        c("Schnitt").SelectedIndex=0;
        e.Verschieben(4,91);((Slider)w.FindName("Grad")).Value=66;
        var schrift=e.Werte().Schrift;
        Check(e.buehne==vorher&&schrift.Titel.An&&schrift.Uhr.An&&schrift.Datum.An&&schrift.Uhr.Y==4&&schrift.Datum.Y==15&&schrift.Titel.X==4,"Teiltexte oder Vorschau");
        string path=Path.Combine(temp,"Galerie06.xml");e.Werte().Speichern(path);var wieder=Optionen.Lesen(path);
        Check(wieder.Schrift.Text==schrift.Text&&wieder.Schrift.Titel.Familie==schrift.Titel.Familie&&wieder.Galerie.Art==2,"Speichern der Beschriftung");
        var sw=Stopwatch.StartNew();
        Warte(()=>sw.ElapsedMilliseconds>680);
        foreach(int i in new[]{8,9,10,11,12,13,14}){
            zeige("Tab"+i);w.UpdateLayout();
            FotoSpeichern((FrameworkElement)w.Content,Path.Combine(temp,new[]{"Schrift","Fotowand","Rahmen","Auswahl","Speicher","Einstellungen06","Monitore"}[i-8]+".png"));
            var p=(StackPanel)w.FindName("Seite"+i);var last=(FrameworkElement)p.Children[p.Children.Count-1];
            Check(p.IsVisible&&last.TranslatePoint(new Point(0,last.ActualHeight),p).Y<=p.ActualHeight+1,"Neue Seite zu groß "+i);
        }
        zeige("Tab8");klick("ZurueckSchritt");Check(e.Werte().Schrift.Text!="Ein Abend in Wien","Rückgängig");
        klick("Wieder");Check(e.Werte().Schrift.Text=="Ein Abend in Wien","Wiederholen");
        Fenster07(temp,e);
        c("Monitorart").SelectedIndex=4;c("Bildschirm").SelectedIndex=1;
        c("Eigenstil").SelectedItem="Fine Art";
        Check(e.Werte().Monitore.Liste.Any(v=>v.Nummer==2&&v.Profil=="Fine Art"),"Monitorprofil");
        haken("Einfach");((TextBox)w.FindName("Suche")).Text="Sperre";
        Check(((RadioButton)w.FindName("Tab11")).Visibility==Visibility.Visible,"Suche");
        w.Close();
        Console.WriteLine("OK: Uhr, Datum, Freitext, direkte Position, XML, alle sieben neuen Seiten, Rückgängig/Vor, Monitor und Suche");
        foreach(int art in new[]{0,1,2,3,4,5,6}){
            var cfg=Stil.Vorlagen().Last().Kopie<Optionen>("Test");
            cfg.Monitore.Art=art;cfg.Film.Gesichter=false;
            if(art==4)cfg.Monitore.Liste.Add(new Anzeige{Nummer=2,Profil="Windows Classic"});
            var voll=new Vollbild(cfg,delegate{},new[]{new System.Drawing.Rectangle(-18100,-9000,640,360),new System.Drawing.Rectangle(-17460,-9000,360,640)});
            var alle=Application.Current.Windows.Cast<Window>().Where(f=>f.Title=="Lichtspielhaus").ToArray();
            var teile=alle.Select(x=>x.Content).OfType<Buehne>().ToArray();
            Check(alle.Length==(art==2||art>=5?1:2)&&teile.Length==(art==1||art==2||art>=5?1:2),"Bildschirmzahl "+art);
            Warte(()=>teile.All(p=>p.Szenen>0));
            if(art==3||art==4)Check(teile.Any(p=>p.Anzahl==1)&&teile.Any(p=>p.Anzahl==5),"Aufteilung Monitor "+art);
            voll.Ende();
        }
        Console.WriteLine("OK: Sieben Bildschirmmodi mit jeweils zwei simulierten Bildschirmflächen.");
    }
 }
}
