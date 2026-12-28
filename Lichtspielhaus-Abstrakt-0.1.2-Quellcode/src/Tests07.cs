using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Diagnostics;

namespace Lichtspielhaus{
 internal static partial class Pruefung{
    static IEnumerable<int[]> Reihen(int[] frei){
        if(frei.Length==0){yield return frei;yield break;}
        foreach(int i in frei)foreach(var x in Reihen(frei.Where(j=>j!=i).ToArray()))yield return new[]{i}.Concat(x).ToArray();
    }
    static void Haus07(string temp){
        string pfad=Directory.CreateDirectory(Path.Combine(temp,"Test07")).FullName;
        var fotos=new List<Foto>();
        for(int i=0;i<32;i++){
            string f=Path.Combine(pfad,"Foto"+i+".png");
            File.Copy(Path.Combine(temp,"ÄÖÜ",(1+i%6)+".png"),f);
            var bild=Foto.Laden(f,320);bild.Info=Analyse.Pruefen(bild,false);fotos.Add(bild);
        }
        var o=Stil.Vorlagen().Last().Kopie<Optionen>("Test");
        o.Ordner.Add(pfad);o.Film.Gesichter=false;
        o.Regisseur.Anzahl=25;o.Regisseur.Sekunden=new[]{5,6,7,8};o.Regisseur.Effekte[7]=85;
        int n=0;var seed=31;
        foreach(int[] reihe in Reihen(new[]{0,1,2,3}))for(int maske=1;maske<16;maske++)foreach(bool mix in new[]{false,true}){
            o.Regisseur.Reihe=reihe;o.Regisseur.Maske=maske;o.Regisseur.Mischen=mix;
            var regie=new Regie(o,seed++,1920,1080,false);var st=regie.Pro;
            var erwartet=reihe.Where(i=>(maske&(1<<i))!=0).ToArray();var ablauf=new List<int>();
            for(int i=0;i<16&&ablauf.Count<erwartet.Length*2;i++){
                var job=st.Naechste;double t=st.Wann;
                var folge=job.Art==Aktion.Start||job.Art==Aktion.Layout?fotos.Skip(i%3).Take(job.Ziel).ToList():job.Fotos;
                if(job.Phase==1)job.Rand=fotos.Skip(12).Take(13).ToList();
                regie.Beginnen(folge,5,t);
                if(job.Art==Aktion.Layout||job.Art==Aktion.Auf||job.Art==Aktion.Start&&st.Wann>4)ablauf.Add(job.Phase);
                Check(st.Wann>=t+st.Dauer-.001&&st.Wann<t+12,"Zeitplan 0.7");
            }
            Check(ablauf.Count==erwartet.Length*2,"Unvollständige Regie");
            for(int r=0;r<2;r++){
                var a=ablauf.Skip(r*erwartet.Length).Take(erwartet.Length);
                Check(mix?a.OrderBy(i=>i).SequenceEqual(erwartet.OrderBy(i=>i)):a.SequenceEqual(erwartet),"Reihenfolge "+maske);
            }n++;
        }
        o.Regisseur.Maske=2;o.Regisseur.Mischen=false;o.Regisseur.Grenze=true;
        var q=new Quelle(o,871);
        var film=new Regie(o,33,3440,1440,false);var studio=film.Pro;
        for(int i=0;i<3;i++){
            var job=studio.Naechste;double t=studio.Wann;
            var bilder=q.Holen(job,360);
            if(i>0)Check(job.Fotos.Concat(bilder).Concat(job.Rand).Select(f=>f.Name).Distinct().Count()==25,"Wand mit 25 Bildern");
            film.Beginnen(bilder,5,t);
            for(int k=0;k<60;k++)Check(Frame(film,t+k*studio.Dauer/60).Count>0,"Leere Wand");
        }
        int zuschnitt=0;
        foreach(int grenze in new[]{0,10,20,35,62}){
            o.Regisseur.Beschnitt=grenze;
            foreach(var bild in fotos){
                var b=new Blick(bild,new Rect(0,0,500,700),o,new Fahrt(o,new Random(7),bild,0));
                var feld=new Rect(0,0,573,782);
                for(int j=0;j<90;j++){
                    var a=b.Sichtbar(j/30.0,feld);var c=b.Sichtbar((j+1)/30.0,feld);
                    Check(Math.Max(a.Width/feld.Width,a.Height/feld.Height)<=1/(1-grenze*.01)+1e-7,"Beschnitt");
                    Check(Weg(a,c)>1e-9,"Stillstand bei begrenztem Beschnitt");zuschnitt++;
                }
            }
        }
        var test=fotos[0];test.Ort="Wien";test.Kamera="K";test.Objektiv="L";test.Datum="05.03.2024";test.Nummer=3;test.Gesamt=32;
        var s=SchriftEbene.Ersetzen(String.Join("|",SchriftEbene.Variablen.Take(9).Select(v=>"{"+v+"}")),test,new DateTime(2026,12,14,9,30,0));
        Check(s=="09:30|14.12.2026|Montag|05.03.2024|K|L|Wien|Test07|3 von 32","Platzhalter "+s);
        Console.WriteLine("OK: "+n+" Regievarianten, "+zuschnitt+" Beschnitt- und Bewegungsproben, 25 Bilder, Orbit und Tunnel, neun Platzhalter");
    }
    static void Report07(string temp){
        var o=Stil.Vorlagen().Last().Kopie<Optionen>("Cinematic Gallery");
        o.Dunkel=true;o.Schrift=new Beschriftung();o.Schrift.Titel.An=true;
        o.Schrift.Text="Lichtspielhaus";o.Schrift.Titel.Familie="Palatino Linotype";o.Schrift.Titel.Stil=0;
        o.Schrift.Titel.X=4;o.Schrift.Titel.Y=94;o.Schrift.Titel.Groesse=71;o.Schrift.Titel.Laufweite=6;o.Schrift.Titel.Leuchten=4;
        o.Schrift.Uhr.An=o.Schrift.Datum.An=true;o.Schrift.Uhr.X=o.Schrift.Datum.X=96;
        o.Schrift.Uhr.Y=4;o.Schrift.Datum.Y=16;o.Schrift.Uhr.Groesse=85;o.Schrift.Datum.Groesse=31;
        o.Film.Gesichter=false;
        var e=new Einstellungen(o);var w=e.fenster;
        w.WindowStartupLocation=WindowStartupLocation.Manual;w.Left=-19000;w.Top=-19000;w.ShowActivated=false;w.ShowInTaskbar=false;
        w.Show();
        Action<string> klick=n=>((Button)w.FindName(n)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Action<string> zeige=n=>((RadioButton)w.FindName(n)).IsChecked=true;
        Action<int> warten=ms=>{var sw=Stopwatch.StartNew();Warte(()=>sw.ElapsedMilliseconds>=ms);};
        Warte(()=>e.buehne.Anzahl==5);
        zeige("Tab15");warten(1600);
        FotoSpeichern((FrameworkElement)w.Content,Path.Combine(temp,"Regie.png"));
        zeige("Tab16");klick("ReiseTest");Warte(()=>e.buehne.Phase==1);warten(3850);
        FotoSpeichern((FrameworkElement)w.Content,Path.Combine(temp,"Raum.png"));
        zeige("Tab17");klick("Messen07");
        warten(3600);warten(3600);warten(3650);
        var ergebnis=((TextBlock)w.FindName("Messwert07")).Text;
        Console.WriteLine("Leistungstest: "+ergebnis);
        Check(((Button)w.FindName("Uebernehmen07")).IsEnabled,"Empfehlung fehlt");
        klick("Uebernehmen07");Check(e.Werte().Bildrate>=30,"Empfehlung übernehmen");
        w.Close();
    }
    static void Fenster07(string temp,Einstellungen e){
        var w=e.fenster;
        Action<string> klick=n=>((Button)w.FindName(n)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Action<string> zeige=n=>((RadioButton)w.FindName(n)).IsChecked=true;
        Action<string> haken=n=>{var cb=(CheckBox)w.FindName(n);cb.IsChecked=!cb.IsChecked;cb.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));};
        Action<string,int> zahl=(n,v)=>((Slider)w.FindName(n)).Value=v;
        zeige("Tab15");klick("Rauf1");Check(e.Werte().Regisseur.Reihe[0]==1,"Reihenfolge UI");
        e.Sortieren(0,1);zahl("Zeit1",18);klick("Halt07");Check(e.buehne.Pausiert,"Pause");klick("Halt07");
        zeige("Tab8");zeige("Teil3");((TextBox)w.FindName("EigenerText")).Text="{Wochentag}";
        e.Verschieben(4,77);zahl("Grad",31);zeige("Tab18");haken("TypGlas");
        ((ComboBox)w.FindName("TypTeil")).SelectedIndex=2;haken("TypVerlauf");zahl("TypLauf",7);zahl("TypLicht",4);
        Check(e.Werte().Schrift.Titel.Verlauf&&e.Werte().Schrift.Zweite.Inhalt=="{Wochentag}","Neue Textebene");
        zeige("Tab16");zahl("Viele",25);zahl("Fx7",80);zeige("Tab17");klick("Kappe20");
        string path=Path.Combine(temp,"Plan07.xml");e.Werte().Speichern(path);var o=Optionen.Lesen(path);
        Check(o.Regisseur.Grenze&&o.Regisseur.Beschnitt==20&&o.Regisseur.Anzahl==25&&o.Regisseur.Effekte[7]==80&&o.Schrift.Zweite.Glas,"Profil 07");
        klick("VonVorn");
        Warte(()=>e.buehne.Szenen>0);
        var sw=Stopwatch.StartNew();Warte(()=>sw.ElapsedMilliseconds>1050);
        foreach(int i in new[]{15,16,17,18}){
            zeige("Tab"+i);w.UpdateLayout();
            FotoSpeichern((FrameworkElement)w.Content,Path.Combine(temp,new[]{"Regie","Raum","Leistung","Typografie"}[i-15]+".png"));
            var p=(StackPanel)w.FindName("Seite"+i);var last=(FrameworkElement)p.Children[p.Children.Count-1];
            Check(p.IsVisible&&last.TranslatePoint(new Point(0,last.ActualHeight),p).Y<=p.ActualHeight+1,"Seite zu groß "+i);
        }
        zeige("Tab16");klick("ReiseTest");Warte(()=>e.buehne.Phase==1);
        Check(e.buehne.Anzahl>=5,"Fotowand-Vorschau");klick("VonVorn");
        zeige("Tab14");haken("SchirmText");zahl("SchirmX",67);
        Check(e.Werte().Monitore.Liste.Any(v=>v.EigenerText&&v.X==67),"Monitorbeschriftung");
        Console.WriteLine("OK: Regie, Pause, Profil, Beschriftung, Motivregler und vier neue Einstellungsseiten");
    }
 }
}
