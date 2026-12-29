using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;

namespace Lichtspielhaus {
 internal static partial class Test {
    static Point Mitte(Rect r){return new Point(r.X+r.Width*.5,r.Y+r.Height*.5);}
    static void Kontext(Point pt,string titel){
        e.Kontext(pt,e.Treffer(pt));e.W.UpdateLayout();
        var panel=(StackPanel)e.W.FindName("Werkzeuge");
        Check(Kinder<TextBlock>(panel).Any(t=>t.Text==titel),"Kontext "+titel);
    }
    static byte[] Pixel(Visual v,int w,int h){
        if(v is FrameworkElement)((FrameworkElement)v).Arrange(new Rect(0,0,w,h));
        var b=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        b.Render(v);
        var p=new byte[w*h*4];b.CopyPixels(p,w*4,0);return p;
    }
    static byte[] Uhrbild(Auflage u,int ms){
        var v=new DrawingVisual();
        using(var dc=v.RenderOpen())u.Zeichnen(dc,new DateTime(2026,1,1,10,9,36).AddMilliseconds(ms));
        return Pixel(v,512,288);
    }
    static void Geometrie(Ansicht v){
        foreach(var format in new[]{.42,.75,1,1.77,2.38,4.0}){
            double w=720*format,h=720;
            var voll=new Rect(0,0,w,h);
            for(int i=0;i<4;i++)for(int n=1;n<=10;n++){
                var s=new Szene{Stil=i,Anzahl=n,Rahmen=10,Abstand=24};
                var plan=new Aufteilung(w,h,n,s);
                Check(plan.Fotos.Length==n&&plan.Tafel.IsEmpty==(i<2),"Anzahl und Uhrkachel");
                for(int j=0;j<n;j++){
                    var r=plan.Fotos[j];
                    Check(r.Width>0&&r.Height>0&&Rect.Inflate(voll,.001,.001).Contains(r),"Foto außerhalb");
                    var innen=Rect.Inflate(r,-.01,-.01);
                    Check(!innen.IntersectsWith(plan.Tafel)&&!plan.Fotos.Take(j).Any(a=>innen.IntersectsWith(a)),"Überschneidung");
                    Check(Rect.Inflate(Tafel.AusschnittBild(v.Fotos[0],r,new Ausschnitt(),false),.001,.001).Contains(r),"Ausschnitt");
                }
            }
        }
        foreach(int k in Enumerable.Range(0,7)){
            var s=new Szene{Anzahl=10,Dynamisch=true,Vorlage=new Stil{Plan=new Ablauf{Wahl=3,Fest=k}}};
            var plan=new Aufteilung(1280,720,10,s,v.Originale);
            foreach(double t in new[]{0.0,2.1,12.0}){
                plan.Zeit(t);
                Check(plan.Fotos.All(r=>r.Width>0&&r.Height>0&&new Rect(-.1,-.1,1280.2,720.2).Contains(r)),"Zehn dynamische Felder "+k);
            }
        }
    }
    static void Filme(Ansicht v){
        v=v.Kopie();v.S.Stil=0;v.S.Dynamisch=false;v.S.Bewegung=true;
        for(int i=0;i<10;i++)v.S.Bilder[i].Kamera=i<7?i+1:0;
        var tafel=new Tafel(v,512,288,true,12);
        var anfang=tafel.Rahmen.Select((r,i)=>tafel.Bildort(i,r)).ToArray();
        tafel.Zeit(5);
        for(int i=0;i<10;i++)Check((anfang[i]!=tafel.Bildort(i,tafel.Rahmen[i]))==(i<7),"Kamerafahrt "+i);
        var farben=new List<byte[]>();
        for(int effekt=0;effekt<=18;effekt++){
            var sz=v.Kopie();sz.S.Wechsel=effekt;sz.S.Effektzeit=20;sz.S.Stil=3;
            var neu=new Tafel(sz,512,288,true,12);
            neu.WechselVon(tafel,12,effekt,-1);
            neu.Zeit(.92);
            neu.Measure(new Size(512,288));neu.Arrange(new Rect(0,0,512,288));
            var p=Pixel(neu,512,288);
            Check(p.Any(c=>c!=0),"Übergang "+effekt);
            if(!farben.Any(q=>p.SequenceEqual(q)))farben.Add(p);
            neu.Zeit(3);Pixel(neu,512,288);
        }
        Check(farben.Count>=14,"Optisch unterschiedliche Übergänge");
        foreach(int stil in new[]{2,3}){
            var bilder=new List<byte[]>();
            for(int i=1;i<=6;i++){
                var sz=v.Kopie();sz.S.Stil=stil;sz.S.Lebt=true;sz.S.Muster=i;sz.S.Musterzeit=3;
                var t=new Tafel(sz,512,288,false,12);
                t.Measure(new Size(512,288));t.Arrange(new Rect(0,0,512,288));
                var p=Pixel(t,512,288);
                Check(!bilder.Any(x=>x.SequenceEqual(p)),"Muster "+i);
                bilder.Add(p);t.Zeit(1);
                Check(!p.SequenceEqual(Pixel(t,512,288)),"Bewegte Variante "+stil+" · "+i);
                t.Zeit(4.5);
                Check(!p.SequenceEqual(Pixel(t,512,288)),"Zeitgesteuerter Wechsel "+stil+" · "+i);
            }
        }
        var uhr=new Auflage{S=new Szene{Uhr=4,Sekunde=true,Gleitend=false,UhrGroesse=30}};
        uhr.Measure(new Size(512,288));uhr.Arrange(new Rect(0,0,512,288));
        var a=Uhrbild(uhr,0);
        Check(a.SequenceEqual(Uhrbild(uhr,760))&&!a.SequenceEqual(Uhrbild(uhr,1000)),"Sekundensprung");
        uhr.S.Gleitend=true;Check(!a.SequenceEqual(Uhrbild(uhr,500)),"Gleitender Zeiger");
        uhr.S.Sekunde=false;Check(Uhrbild(uhr,0).SequenceEqual(Uhrbild(uhr,700)),"Zeiger aus");
        Console.WriteLine("OK  7 Fahrten, "+farben.Count+" verschiedene Übergangsbilder, 6 Muster in beiden Stimmungen, 3 Zeigermodi");
    }
    static async Task Bildschirme(Projekt basis,Sammlung quelle){
        var screens=new[]{new System.Drawing.Rectangle(-22960,-23400,960,540),new System.Drawing.Rectangle(-22000,-23400,960,540)};
        for(int modus=0;modus<3;modus++){
            var p=basis.Kopie();p.Monitor=modus;p.Mischen=false;p.Szene.Anzahl=1;p.Szene.Dynamisch=false;
            var saal=new Saal();int fertig=0;
            saal.Start(p,quelle,()=>fertig++,screens);
            Func<Buehne[]> alle=()=>Application.Current.Windows.OfType<Window>().Select(w=>w.Content).OfType<Buehne>().ToArray();
            await Warte(()=>alle().Length==(modus==2?1:2)&&alle().All(b=>b.Bild!=null));
            var z=alle();
            if(modus==2)Check(Math.Abs(z[0].W/z[0].H-1920.0/540)<.01,"Panorama");
            else Check((z[0].Bild.S.Bilder[0].Pfad==z[1].Bild.S.Bilder[0].Pfad)==(modus==1),"Monitor "+modus);
            saal.Ende();Check(fertig==1&&alle().Length==0,"Fenster schließen");
        }
        Console.WriteLine("OK  Zwei simulierte Monitore unabhängig, synchron und als Panorama");
    }
    static async Task Neues(string[] fotos){
        string warn;
        var datei=Path.Combine(ziel,"Alt.xml");
        File.WriteAllText(datei,"<Projekt><Szenen><Szene><Anzahl>3</Anzahl><Bilder><Ausschnitt><Pfad>Eins.jpg</Pfad></Ausschnitt><Ausschnitt/><Ausschnitt><Zoom>3.1</Zoom></Ausschnitt></Bilder></Szene></Szenen></Projekt>");
        var p=Projekt.Lesen(datei,out warn);
        Check(warn==""&&p.Szene.Bilder.Length==10&&p.Szene.Bilder[2].Zoom==3.1&&p.Szene.Bilder[0].Pfad=="Eins.jpg","Projekt 0.1.1");
        var vorher=File.ReadAllBytes(datei);p.Speichern(datei);p.Speichern(datei);
        Check(vorher.SequenceEqual(File.ReadAllBytes(datei+".0.1.1.bak")),"Dauerhafte Sicherung der alten Projektdatei");
        if(fotos.Length<10){Console.WriteLine("Für die neuen Prüfungen werden zehn Fotos benötigt.");return;}
        p.Quellen=fotos.Take(10).ToList();p.Mischen=false;
        p.Szene.Bilder[2].Zoom=1;
        p.Szene.Uhr=2;p.Szene.Anzahl=1;
        e=new Editor(p,Path.Combine(ziel,"Neu.xml"));
        e.W.WindowStartupLocation=WindowStartupLocation.Manual;e.W.Left=e.W.Top=-24000;e.W.ShowActivated=false;e.W.ShowInTaskbar=false;
        e.W.Show();await Warte(()=>e.aktuell!=null&&((Grid)e.W.FindName("Editor")).IsVisible,24000);
        Klick("Gestaltung anpassen");Klick("4–10 Fotos");Klick("10");await Warte(()=>e.aktuell.Fotos.Length==10,30000);
        Klick("Zurück zur Anpassung");Klick("Nachklang Mosaic");await Task.Delay(150);Ausblenden();
        var v=e.aktuell;
        Check(v.S.Bilder.Select(a=>a.Pfad).Distinct().Count()==10&&v.Infos.All(i=>i!=null),"10 Bilder und Analyse");
        Check(v.S.Bilder.Select(a=>a.Pfad).SequenceEqual(v.Originale.Select(f=>f.Name)),"Fotozuordnung");
        FotoAusgabe("Mosaic");
        for(int i=0;i<10;i++)Kontext(Mitte(e.stage.Jetzt.Rahmen[i]),"Foto "+(i+1));
        FotoAusgabe("Foto");
        Kontext(Mitte(e.stage.Oben.Uhr),"Uhr & Text");Klick("Tickend");
        Check(v.S.Sekunde&&!v.S.Gleitend,"Tickend ausgewählt");
        var tile=e.stage.Jetzt.Schmuck;
        await Task.Delay(100);
        Check(Rect.Inflate(tile,.01,.01).Contains(e.stage.Oben.Uhr),"Eigene Uhrkachel");
        Kontext(new Point(tile.Left+2,tile.Bottom-3),"Nachklang");
        Klick("Neue Variante");Check(v.S.Variante!=0,"Variante geändert");
        var option=Kinder<CheckBox>((StackPanel)e.W.FindName("Werkzeuge")).First(x=>(string)x.Content=="Nachklang lebt");
        option.IsChecked=true;option.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
        Check(e.stage.Jetzt.Lebt,"Nachklang lebt");Farbmenue();
        Klick("Zurück zur Anpassung");Klick("Museum");Kontext(new Point(3,3),"Rahmen & Abstand");Klick("Mint");
        Check(v.S.Rahmenfarbe=="#86E4D2","Rahmenfarbe");
        Klick("Zurück zur Anpassung");Klick("Uhr & Text");
        var box=Kinder<TextBox>((StackPanel)e.W.FindName("Werkzeuge")).First();box.Text="Abendrot";
        await Task.Delay(130);Kontext(Mitte(e.stage.Oben.Text),"Text");Klick("Gold");Check(v.S.Textfarbe=="#F6BD78","Textfarbe");
        Klick("Zurück zur Anpassung");Klick("Bewegung");FotoAusgabe("Bewegung");Klick("Zurück zur Anpassung");
        Geometrie(v);Filme(v);Farbwelten(v);
        await Animationstests(v);
        Klick("Nachklang Classic");
        v.S.Text="";v.S.Muster=2;v.S.Dynamisch=true;v.S.Minimum=1;v.S.Anzahl=1;
        await e.Aktiviere(true);
        await Task.Delay(130);tile=e.stage.Jetzt.Schmuck;
        Kontext(new Point(tile.Left+4,tile.Top+3),"Nachklang");
        Ausblenden();FotoAusgabe("Classic");
        v.S.Anzahl=10;v.S.Minimum=2;
        var zahlen=new HashSet<int>();
        for(int i=0;i<8;i++){
            var a=await e.bilder.Folge(v.S,false,null,600,CancellationToken.None);
            zahlen.Add(a.Fotos.Length);
            Check(a.Fotos.Length>=2&&a.Fotos.Length<=10&&a.Originale.Select(f=>f.Name).Distinct().Count()==a.Fotos.Length,"Dynamische Anzahl");
        }
        Check(zahlen.Count>1,"Anzahl variiert");
        Klick("Zurück zur Anpassung");Klick("Vorlagen");Klick("Living Collage");await Warte(()=>e.stage.Bild.S.Profil=="Living Collage",20000);await Task.Delay(250);FotoAusgabe("Profil");
        Check(p.Szenen.Count==1&&p.Szene.Profil!="Living Collage","Anprobe ohne Projektänderung");
        Klick("Als Szene übernehmen");await Warte(()=>e.aktuell.Fotos.Length==7,20000);
        Check(p.Szene.Profil=="Living Collage"&&p.Szene.Dynamisch,"Profil in der Vorschau");
        Check(e.Speichere(),"Neues Projekt speichern");
        var gespeichert=Projekt.Lesen(Path.Combine(ziel,"Neu.xml"),out warn);
        Check(warn==""&&gespeichert.Szene.Vorlage!=null&&gespeichert.Szene.Profil=="Living Collage","Profil als Teil einer Szene");
        await Bildschirme(p,e.bilder.Quelle);
        e.W.Close();
        Console.WriteLine("OK  Altes Projekt, zehn Felder, Vorschauklicks, Profile in der Vorschau, Hoch- und Querformat, dynamische Collage");
    }
 }
}
