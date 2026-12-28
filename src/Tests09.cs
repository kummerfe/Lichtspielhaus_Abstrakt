using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Lichtspielhaus {
 internal static partial class Pruefung {
    static List<Foto> Kacheln09(int n){
        var bilder=new List<Foto>();
        for(int i=0;i<n;i++){
            int w=78+(i%11)*4,h=54+(i%9)*3;var p=new byte[w*h*4];
            for(int y=0;y<h;y++)for(int x=0;x<w;x++){
                int j=4*(x+y*w);p[j]=(byte)(45+(i*19+x*3)%188);p[j+1]=(byte)(48+(i*91+y*3)%173);p[j+2]=(byte)(37+(i*17+(x+y)*3)%191);
            }
            var bild=BitmapSource.Create(w,h,96,96,PixelFormats.Bgr32,null,p,w*4);bild.Freeze();
            bilder.Add(new Foto{Name="Testbild-"+i+".png",Bild=bild,Gesamt=n,OriginalBreite=w,OriginalHoehe=h,
                Aufnahme=new DateTime(2021+i%3,1+i%12,1+i%28),Ort=i%2==0?"Wien":"Graz",Info=new Inhalt{R=90,G=116,B=161,Wert=.6}});
        }
        return bilder;
    }
    static byte[] Frame09(Filmregie09 regie,double zeit){
        const int w=320,h=180;var v=new DrawingVisual();using(var dc=v.RenderOpen())regie.Zeichnen(dc,zeit);
        var bmp=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);bmp.Render(v);
        var p=new byte[w*h*4];bmp.CopyPixels(p,w*4,0);
        Check(Enumerable.Range(0,w*h).Count(i=>p[i*4]+p[i*4+1]+p[i*4+2]>12)>w*h*.95,"Cinematic Memories ohne leeres oder schwarzes Zwischenbild bei "+zeit);
        return p;
    }
    static void Kino09Pruefen(string temp,bool tiefe){
        var o=Stil.Vorlagen().Single(p=>p.Name=="Cinematic Memories").Kopie<Optionen>("Cinematic Memories");
        Check(Stil.Vorlagen().Count(p=>p.Kino09.Aktiv)==10&&o.Kino09.Anteile.SequenceEqual(new[]{30,20,15,15,10,10}),"Zehn Profile und voreingestellte Regie");
        var basis=o.Kino09.Kopie();var plan=new Filmplan09(basis);double[] zeit=new double[6],dauer={23,31,50,18,18,120};
        for(int i=0;i<2000;i++){int j=plan.Naechste(x=>dauer[x]);zeit[j]+=dauer[j];}
        Check(Enumerable.Range(0,6).All(i=>Math.Abs(100*zeit[i]/zeit.Sum()-basis.Anteile[i])<.6),"Gewichtete Spielzeit der Regie");
        var fotos=Kacheln09(240);
        string sammlung=Directory.CreateDirectory(Path.Combine(temp,"Mosaikbilder")).FullName;
        int dateinummer=0;
        foreach(var bild in fotos.Take(60)){
            var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bild.Bild));
            using(var datei=File.Create(Path.Combine(sammlung,(dateinummer++)+".png")))png.Save(datei);
        }
        var ladeoptionen=o.Kopie<Optionen>("Mosaiktest");ladeoptionen.Ordner.Add(sammlung);ladeoptionen.Testpfad=Path.Combine(temp,"Mosaikcache");
        ladeoptionen.Film.Cache=true;ladeoptionen.Film.Gesichter=false;ladeoptionen.Kino09.Miniaturen=50;
        var quelle=new Quelle(ladeoptionen,22);
        var geladen=quelle.FilmLaden(2,700,null,false,false);
        Check(geladen.Bilder.Count==50&&geladen.Bilder.Select(x=>x.Name).Distinct().Count()==50&&geladen.Bilder.All(x=>x.Mosaikfarbe.HasValue),"Vorbereitete, eindeutige Mosaikminiaturen");
        Check(Directory.GetFiles(Path.Combine(ladeoptionen.Testpfad,"Miniaturen"),"Mosaik-*.jpg").Length==50,"Lokaler Mosaikcache");
        for(int form=0;form<5;form++){
            o.Kino09.Mosaikform=form;
            var regie=new Filmregie09(o,25,320,180,false);
            var s=new Filmszene09{Art=2,Leitbild=fotos[121]};s.Bilder.AddRange(fotos);regie.Beginnen(s,0);
            foreach(double t in new[]{.02,4,8,16,24,32,38,40,47,50}){
                var a=Frame09(regie,t);var b=Frame09(regie,t+.14);
                Check(!a.SequenceEqual(b),"Sichtbare Bewegung im Mosaik, Form "+form+" bei "+t);
            }
        }
        for(int effekt=0;effekt<8;effekt++){
            o.Kino09.Layout=effekt;o.Kino09.Uebergang=effekt;
            var regie=new Filmregie09(o,28,320,180,false);
            var a=new Filmszene09{Art=0,Leitbild=fotos[0]};a.Bilder.AddRange(fotos.Take(7));regie.Beginnen(a,0);
            Check(regie.Anzahl(0)==3&&regie.Anzahl(16)==7,"Living Layouts mit drei bis sieben Fotos");
            Frame09(regie,0);Frame09(regie,5);Frame09(regie,10);
            var b=new Filmszene09{Art=3,Leitbild=fotos[9]};b.Bilder.AddRange(fotos.Skip(9).Take(5));b.Luma=Filmregie09.LumaMasken(b.Leitbild);
            regie.Beginnen(b,17);
            foreach(double t in new[]{17.05,17.4,18.1,19.5,23,27})Frame09(regie,t);
        }
        string titel;
        var ort=Geschichten09.Waehlen(fotos,1,new DateTime(2026,1,1),out titel);
        Check(ort.Count==120&&ort.All(x=>x.Ort==ort[0].Ort)&&titel.Contains(ort[0].Ort),"Ortsgeschichte anhand vorhandener Metadaten");
        var chronik=Geschichten09.Waehlen(fotos,8,new DateTime(2026,1,1),out titel);
        Check(chronik.SequenceEqual(chronik.OrderBy(f=>f.Aufnahme)),"Chronologische Zeitreise");
        string pfad=Path.Combine(temp,"wiedergabe09.tsv");
        var v=new Spielverlauf09(pfad);
        v.Merken(new[]{new Sichtzeit09{Foto=fotos[0],Sekunden=5,Gewicht=.7,Collage=true},new Sichtzeit09{Foto=fotos[1],Sekunden=30,Gewicht=30,Vollbild=true}},"kombination",Quelle.Kennung);
        v=new Spielverlauf09(pfad);
        long jetzt=DateTime.UtcNow.Ticks;string id=Quelle.Kennung(fotos[0].Name),id2=Quelle.Kennung(fotos[1].Name);
        Check(v.Sperrt(id,1,false,jetzt)&&v.Sperrt(id2,3,true,jetzt)&&!v.Sperrt(id,3,true,jetzt)&&v.Wert(id2,true,jetzt,true)>v.Wert(id,true,jetzt,false),"Persistente, gewichtete Foto- und Vollbildhistorie");
        Check(v.Kombination("kombination")&&v.InRunde(id)&&!File.ReadAllText(pfad).Contains(fotos[0].Name),"Kombinationen und Rotation ohne Klartextpfade");
        var metadata=fotos[0];metadata.Brennweite="85 mm";metadata.Iso="100";metadata.Blende="f/4";metadata.Belichtungszeit="1/125 s";
        var worte=SchriftEbene.Ersetzen("{Jahreszahl} {Kalenderwoche} {Jahreszeit} {Brennweite} {Blende} {ISO} {Belichtungszeit} {Bildauflösung} {AlterDesFotos} {AnzahlFotos}",metadata,new DateTime(2026,1,1));
        Check(!worte.Contains("{")&&worte.Contains("85 mm")&&worte.Contains("Winter")&&worte.Contains("240"),"Dynamische Metadaten-Platzhalter");
        if(tiefe){
            string windows=Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            var dateien=Directory.EnumerateFiles(Path.Combine(windows,"Web"),"*.jpg",SearchOption.AllDirectories).Take(12);
            bool bereit=false;
            foreach(var datei in dateien){var foto=Foto.Laden(datei,960);if(foto!=null&&Tiefenbild09.Vorbereiten(foto)){bereit=true;break;}}
            Check(bereit,"Lokale MiDaS-Tiefenschätzung: "+Tiefenbild09.Status);
        }
        o.Schrift=new Beschriftung();o.Schrift.Titel.Animation=6;o.Schrift.Titel.Automatisch=true;
        o.Kino09.Atmosphaere[2]=48;o.Kino09.Wiederholung=3;
        string xml=Path.Combine(temp,"Kino09.xml");o.Speichern(xml);var gespeichert=Optionen.Lesen(xml);
        Check(gespeichert.Kino09.Atmosphaere[2]==48&&gespeichert.Kino09.Wiederholung==3&&gespeichert.Schrift.Titel.Animation==6,"XML-Rundlauf der neuen Einstellungen");
        Console.WriteLine("OK: 5 Mosaikformen, 8 Layouts und Übergänge, Bewegung, Geschichten, Historie, Typografie, XML"+(tiefe?", MiDaS lokal":""));
    }
    static void KinoFenster09(string temp){
        var opt=Stil.Vorlagen().Single(p=>p.Name=="Cinematic Memories").Kopie<Optionen>("Cinematic Memories");opt.Film.Gesichter=false;
        var einstellungen=new Einstellungen(opt);var w=einstellungen.fenster;
        w.WindowStartupLocation=WindowStartupLocation.Manual;w.Left=w.Top=-19000;w.ShowActivated=false;w.ShowInTaskbar=false;
        w.Show();
        try{
            ((RadioButton)w.FindName("Tab15")).IsChecked=true;
            Check(((StackPanel)w.FindName("KinoRegie09")).IsVisible,"Cinematic-Memories-Regie sichtbar");
            ((Button)w.FindName("ZuKino09")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(((StackPanel)w.FindName("Seite19")).IsVisible,"Einstellungen vom Programm aus erreichbar");
            Warte(()=>einstellungen.buehne.Szenen>0);
            Check(einstellungen.buehne.Anzahl>0,"Live-Vorschau erreicht das neue Programm");
            FotoSpeichern((FrameworkElement)w.Content,Path.Combine(temp,"Cinematic09.png"));
        }finally{w.Close();}
        Console.WriteLine("OK: Cinematic Memories im Einstellungsfenster und in der Live-Vorschau");
    }
 }
}
