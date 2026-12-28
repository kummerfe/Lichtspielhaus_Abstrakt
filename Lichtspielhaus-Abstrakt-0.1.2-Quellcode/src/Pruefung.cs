using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Lichtspielhaus {
 internal static partial class Pruefung {
    [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr parent,uint cmd);
    [DllImport("user32.dll")]static extern bool PostMessage(IntPtr h,int msg,IntPtr wp,IntPtr lp);
    static void Check(bool test,string name){if(!test)throw new Exception(name);}
    static void Warte(Func<bool> fertig){
        var sw=Stopwatch.StartNew();
        while(!fertig()){
            if(sw.ElapsedMilliseconds>5500)throw new Exception("Pfadprüfung hat das Zeitlimit überschritten.");
            Dispatcher.CurrentDispatcher.Invoke(DispatcherPriority.Background,new Action(delegate{}));
            System.Threading.Thread.Sleep(10);
        }
    }
    static void Pfade(string temp){
        Check(Einstellungen.Normal("  \""+temp+"\\\"  ")==temp,"Explorer-Pfad");
        Check(Einstellungen.Normal(@"\\NAS\Foto Archiv\Frühling\")==@"\\NAS\Foto Archiv\Frühling","Freigabe");
        Check(Einstellungen.Normal(@"Z:\Bilder\..\Fotos")==@"Z:\Fotos","Laufwerk");
        Check(Einstellungen.Normal(@"C:\")==@"C:\","Stammordner");
        Check(Einstellungen.Normal(@"%SystemRoot%\Web")==Path.Combine(Environment.GetEnvironmentVariable("SystemRoot"),"Web"),"Variable");
        foreach(string falsch in new[]{"","relativ",@"\\server",@"C:\A?B",@"\\.\COM1","https://example.com","C:Datei"}){
            bool fehler=false;try{Einstellungen.Normal(falsch);}catch(FormatException){fehler=true;}
            Check(fehler,"Ungültige Eingabe "+falsch);
        }
        var e=new Einstellungen(new Optionen());var w=e.fenster;
        var box=(TextBox)w.FindName("Pfad");
        Func<string,Button> button=k=>(Button)w.FindName(k);
        Action<string> klick=k=>{Check(button(k).IsEnabled,"Schalter "+k);button(k).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));};
        Action<string> add=s=>{box.Text=s;klick("Hinzufuegen");Warte(()=>button("Speichern").IsEnabled);};
        string sub=Directory.CreateDirectory(Path.Combine(temp,"Foto Test ä")).FullName;
        add("\""+sub+"\"");Check(e.Werte().Ordner.Single()==sub,"Direkte Eingabe");
        add(sub+"\\");Check(e.Werte().Ordner.Count==1,"Duplikat");
        klick("Aendern");Check(box.Text==sub,"Bearbeiten");add(temp);Check(e.Werte().Ordner.Single()==temp,"Ersetzen");
        add(Path.Combine(temp,"defekt.jpg"));Check(e.Werte().Ordner.Count==1&&box.Text.Length>0,"Datei ablehnen");
        add(Path.Combine(temp,"offline"));Check(e.Werte().Ordner.Count==1&&button("Hinzufuegen").Content.ToString()=="Trotzdem","Offline-Hinweis");
        klick("Hinzufuegen");Check(e.Werte().Ordner.Count==2,"Offline-Ordner");
        klick("Entfernen");Check(e.Werte().Ordner.Single()==temp,"Eintrag entfernen");
        string pfad=Path.Combine(temp,"Pfade.xml");e.Werte().Speichern(pfad);
        Check(Optionen.Lesen(pfad).Ordner.Single()==temp,"Pfade speichern");
        w.Close();Console.WriteLine("OK: Pfade, Bearbeiten, Duplikate, Offline-Fall, XML");
    }
    // Inspect the same WPF image rectangles that are submitted to the compositor.
    static void Bilder(Drawing zeichen,Dictionary<ImageSource,Rect> bilder){
        var bild=zeichen as ImageDrawing;
        if(bild!=null){bilder[bild.ImageSource]=bild.Rect;return;}
        var gruppe=zeichen as DrawingGroup;
        if(gruppe!=null)foreach(var kind in gruppe.Children)Bilder(kind,bilder);
    }
    static Dictionary<ImageSource,Rect> Frame(Regie r,double t){
        r.Zeit(t);
        var gruppe=new DrawingGroup();
        using(var dc=gruppe.Open())r.Zeichnen(dc);
        var ergebnis=new Dictionary<ImageSource,Rect>();Bilder(gruppe,ergebnis);return ergebnis;
    }
    static double Weg(Rect a,Rect b){
        return Math.Abs(a.X-b.X)+Math.Abs(a.Y-b.Y)+Math.Abs(a.Width-b.Width)+Math.Abs(a.Height-b.Height);
    }
    static double Schwenk(Rect a,Rect b){
        return Math.Abs(a.X-b.X+(a.Width-b.Width)*.5)+Math.Abs(a.Y-b.Y+(a.Height-b.Height)*.5);
    }
    static void Durchgehend(List<Foto> liste){
        int vergleiche=0;
        foreach(int fit in new[]{0,1})foreach(int tempo in new[]{1,2,3})
        foreach(bool quer in new[]{false,true})foreach(int anzahl in new[]{2,3,4,5,6}){
            var o=new Optionen{Tempo=tempo,Bewegung=true,Einpassen=fit,Wechsel=3};
            var regie=new Regie(o,185+anzahl,quer?1920:1080,quer?1080:1920,false);
            var kollage=liste.Take(anzahl).ToList();
            var klein=new List<Foto>{kollage[0]};
            var gross=new List<Foto>{kollage.Last()};
            regie.Beginnen(klein,10,0);
            foreach(bool schrumpft in new[]{true,false}){
                double beginn=schrumpft?10:20;
                var haupt=schrumpft?klein[0].Bild:gross[0].Bild;
                var vor=Frame(regie,beginn);
                regie.Beginnen(schrumpft?kollage:gross,10,beginn);
                var vorher=Frame(regie,beginn);
                Check(regie.Verbunden && vorher.Count==anzahl,"Übergang und Kachelzahl");
                foreach(var alt in vor)Check(Weg(alt.Value,vorher[alt.Key])<.00001,"Sprung zum Beginn");
                var erster=vorher;
                for(int n=1;n<regie.Dauer*60;n++){
                    var jetzt=Frame(regie,beginn+n/60.0);
                    Check(jetzt.Count==anzahl,"Kachel verschwunden");
                    foreach(var paar in jetzt){
                        var a=vorher[paar.Key];var b=paar.Value;
                        Check(Weg(a,b)>.000001,"Stillstand beim Entfalten oder Zurückwechseln");
                        if(paar.Key!=haupt)Check(Schwenk(a,b)>.000001,"Nachbar schwenkt nicht");
                        vergleiche++;
                    }
                    vorher=jetzt;
                }
                foreach(var paar in vorher){
                    Rect a=erster[paar.Key],b=paar.Value;
                    Check(Math.Abs(a.Width-b.Width)>.000001,"Kein Zoom");
                }
                var davor=Frame(regie,beginn+regie.Dauer-.000001);
                var danach=Frame(regie,beginn+regie.Dauer+.000001);
                foreach(var paar in danach)Check(Weg(davor[paar.Key],paar.Value)<.002,"Sprung am Ende");
            }
            // A slow photo source must not freeze the current view at its planned end.
            var lang=Frame(regie,621);var spaeter=Frame(regie,621.017);
            Check(Schwenk(lang[gross[0].Bild],spaeter[gross[0].Bild])>.000001,"Stillstand bei Ladeverzögerung");
        }
        Console.WriteLine("OK: "+vergleiche+" Vergleiche bei 60 Bildern/s, beide Richtungen, keine Stillstände");
    }
    static void Animationen(List<Foto> liste){
        Durchgehend(liste);
        var rng=new Random(132);
        foreach(int fit in new[]{0,1})foreach(int tempo in new[]{0,1,2,3}){
            var opt=new Optionen{Tempo=tempo,Bewegung=tempo!=0,Einpassen=fit,Wechsel=3};
            var regie=new Regie(opt,2,960,540,false);
            regie.Beginnen(new List<Foto>{liste[0]},5,0);regie.Zeit(5);
            regie.Beginnen(liste,5,5);Check(regie.Verbunden,"Öffnen");regie.Zeit(10);
            regie.Beginnen(new List<Foto>{liste[3]},5,10);Check(regie.Verbunden,"Schließen");
            foreach(var f in liste){
                var fenster=new Rect(5,4,284,341);var b=new Blick(f,fenster,opt,rng);
                for(int i=0;i<=30;i++){
                    Rect r=b.Sichtbar(i*1.013);
                    Check(Math.Abs(r.Width/r.Height-f.Ratio)<.00001,"Verzerrung");
                    if(fit==0)Check(Rect.Inflate(r,.001,.001).Contains(fenster),"Unausgefüllter Rand");
                    else Check(Rect.Inflate(fenster,.001,.001).Contains(r),"Foto angeschnitten");
                    if(tempo==0)Check(b.Sichtbar(0)==r,"Zoom aus");
                }
            }
        }
        Console.WriteLine("OK: 1488 Bildausschnitte, Zoom und Übergänge in beiden Richtungen");
    }
    static void FotoSpeichern(FrameworkElement v,string file){
        v.UpdateLayout();
        var bmp=new RenderTargetBitmap((int)v.ActualWidth,(int)v.ActualHeight,96,96,PixelFormats.Pbgra32);
        var visual=new DrawingVisual();using(var dc=visual.RenderOpen()){dc.DrawRectangle(new VisualBrush(v),null,new Rect(0,0,v.ActualWidth,v.ActualHeight));}bmp.Render(visual);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));
        using(var stream=File.Create(file))enc.Save(stream);
    }
    static void Daten(string temp) {
        IntPtr h;
        Check(Programm.Befehl(new[]{"/p:1234"},out h)=="p" && h.ToInt64()==1234,"/p:hwnd");
        Check(Programm.Befehl(new[]{"-P","123"},out h)=="p" && h.ToInt64()==123,"/p hwnd");
        Check(Programm.Befehl(new[]{"/C:123"},out h)=="c"&&Programm.Befehl(new[]{"/S"},out h)=="s","Parameter");
        var o=new Optionen{Ordner=new List<string>{temp},Uhr=true,Mischen=false,Maximum=6};
        string path=Path.Combine(temp,"Test.xml");o.Speichern(path);o.Speichern(path);
        var kopie=Optionen.Lesen(path);
        Check(kopie.Uhr&&kopie.Ordner.Single()==temp&&!kopie.Mischen&&kopie.Maximum==6,"Einstellungen");
        File.WriteAllText(path,File.ReadAllText(path).Replace("<Tempo>2</Tempo>",""));
        var alt=Optionen.Lesen(path);
        Check(alt.Tempo==2 && !alt.Mischen && alt.Uhr && alt.Ordner.Single()==temp,"Optionen aus Version 1.0");
        var sub=Directory.CreateDirectory(Path.Combine(temp,"ÄÖÜ")).FullName;
        File.WriteAllText(Path.Combine(temp,"defekt.jpg"),"Keine Bilddatei");
        Check(new Quelle(o,5).Szene(250).Count==0,"Defektes Foto");
        Random rng=new Random(13);
        var list=new List<Foto>();
        for(int i=1;i<=6;i++){
            int b=i*100,a=250;
            var bmp=BitmapSource.Create(b,a,96,96,PixelFormats.Bgr32,null,new byte[b*a*4],b*4);
            var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(bmp));
            string f=Path.Combine(sub,i+".png");
            using(var s=File.Create(f))enc.Save(s);
            var bild=Foto.Laden(f,600);Check(bild!=null,"PNG");
            for(int j=1;j<=8;j++)Check(Foto.Drehen(bild.Bild,j).PixelWidth==(j<=4?b:a),"EXIF");
            list.Add(bild);
            for(int k=0;k<40;k++){
                double w=rng.Next(150,5121),ht=rng.Next(150,3841);
                var rects=Mosaik.Plan(list,w,ht,rng,0);
                Check(rects.Length==i && Math.Abs(rects.Sum(r=>r.Width*r.Height)-w*ht)<1,"Lücken");
                foreach(var r in rects){
                    Check(r.Width>0&&r.Height>0&&r.X>=0&&r.Y>=0&&r.Right<=w&&r.Bottom<=ht,"Position");
                    foreach(var q in rects.Where(x=>x!=r)){
                        var a1=Rect.Intersect(q,r);Check(a1.IsEmpty||a1.Width*a1.Height==0,"Überlappung");
                    }
                }
            }
        }
        Animationen(list);
        var mix=new Optionen{Ordner=new List<string>{Path.Combine(temp,"fehlt"),temp,sub},Modus=1,Mischen=false};
        var doppelt=new Quelle(mix,25);
        var durchgang=Enumerable.Range(0,7).Select(i=>doppelt.Szene(100).Single().Name).ToList();
        Check(durchgang.Distinct().Count()==6&&durchgang[0]==durchgang[6],"Fehlende und überlappende Ordner");
        Console.WriteLine("OK: Einstellungen 1.0, fehlender Ordner und überlappende Pfade");
        var quelle=new Quelle(o,4);
        var vorher=new List<Foto>();
        for(int i=0;i<30;i++){
            var sz=quelle.Szene(250);
            Check((i%2==0?sz.Count==1:sz.Count>=2)&&sz.Count==sz.Select(f=>f.Name).Distinct().Count(),"Reihenfolge");
            if(i%2==1)Check(sz[0].Name==vorher.Single().Name,"Hauptbild");
            if(i%2==0&&i%6!=0)Check(vorher.Skip(1).Any(x=>x.Name==sz.Single().Name),"Kachel vergrößern");
            vorher=sz;
        }
        o.Unterordner=false;Check(new Quelle(o,1).Szene(100).Count==0,"Unterordner");
        Console.WriteLine("OK: Parameter, XML, beschädigte Dateien, Unterordner, Rotation, 240 Layouts, 30 Szenen");
    }
    [STAThread] public static int Main(string[] args){ Foto.LangePfade();
        try{
            var temp=Directory.CreateDirectory(Path.Combine(Environment.CurrentDirectory,"Lichtspielhaus-Test-"+Guid.NewGuid().ToString("N"))).FullName;
            Console.WriteLine(temp);
            if(args.Length>0&&args[0]=="team"){
                var ui=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};Neu094(temp);ui.Shutdown();return 0;
            }
            if(args.Length>0&&args[0]=="kompakt"){
                var ui=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};Kompakt092(temp);ui.Shutdown();return 0;
            }
            if(args.Length>0&&args[0]=="komfort"){
                var ui=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};Komfort091(temp);ui.Shutdown();return 0;
            }
            if(args.Length>0&&args[0]=="kino09"){
                Kino09Pruefen(temp,File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"model-small.onnx")));
                var ui=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};KinoFenster09(temp);ui.Shutdown();return 0;
            }
            if(args.Length>0&&args[0]=="monitore"){
                var ui=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
                Haus08(temp);Haus085(temp);ui.Shutdown();return 0;
            }
            Daten(temp);
            if(args.Length>0&&args[0]=="bericht"){var ux=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};Report07(temp);ux.Shutdown();return 0;}
            if(args.Length>0&&args[0]=="kurz"){var ui=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};Fenster06(temp);ui.Shutdown();return 0;}
            Haus07(temp);NeueSzenen(temp);Haus06(temp);StudioPruefen(temp);Auswahl151(temp);KinoPruefen(temp);
            var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
            Neu094(temp);Haus08(temp);
            Haus085(temp);
            Kino09Pruefen(temp,false);KinoFenster09(temp);
            Komfort091(Directory.CreateDirectory(Path.Combine(temp,"Komfort")).FullName);
            Kompakt092(Directory.CreateDirectory(Path.Combine(temp,"Kompakt")).FullName);
            Fenster06(temp);Pfade(temp);Profile(temp);Layoutwahl(temp);Menue15(temp);
            var o=new Optionen{Sekunden=3,Uhr=true,Mischen=false};
            var e=new Einstellungen(o);
            var w=e.fenster;w.WindowStartupLocation=WindowStartupLocation.Manual;w.Left=-19000;w.Top=-19000;w.ShowActivated=false;w.ShowInTaskbar=false;
            w.Show();
            Check(e.Werte().Uhr && e.Werte().Sekunden==3,"UI");
            var parent=new HwndSource(new HwndSourceParameters("Test",320,180){PositionX=-18000,PositionY=-18000,WindowStyle=unchecked((int)0x80000000)});
            var mini=new WindowsVorschau();bool entfernt=false;
            Check(mini.Start(parent.Handle,o,delegate{entfernt=true;}),"Vorschau");
            var nativ=new HwndSource(new HwndSourceParameters("Test2",300,170){PositionX=-16000,PositionY=-16000,WindowStyle=unchecked((int)0x80000000)});
            var proc=Process.Start(new ProcessStartInfo(Path.GetFullPath("Lichtspielhaus.scr"),"/p "+nativ.Handle.ToInt64()){UseShellExecute=false,CreateNoWindow=true});
            bool fertig=false;
            new Vollbild(o,delegate{fertig=true;},new[]{new System.Drawing.Rectangle(-14000,-14000,1920,1080),new System.Drawing.Rectangle(-9000,-9000,720,1280)});
            var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(150)};
            var sw=Stopwatch.StartNew();int schritt=0;double angefordert=0,umgestellt=0;
            timer.Tick+=delegate{
                double s=sw.Elapsed.TotalSeconds;
                if(s>45)throw new Exception("Timeout "+schritt+" / "+e.buehne.Szenen+" / "+mini.bild.Szenen);
                if(s>1.8&&schritt==0){
                    FotoSpeichern((FrameworkElement)w.Content,Path.Combine(temp,"Fenster.png"));
                    Console.WriteLine("UI: "+w.ActualWidth+" x "+w.ActualHeight+" / "+e.buehne.ActualWidth+" x "+e.buehne.ActualHeight);
                    Check(e.buehne.Anzahl==1,"Erstes Foto");schritt++;
                    Check(!proc.HasExited && GetWindow(nativ.Handle,5)!=IntPtr.Zero,"Native SCR-Vorschau");
                }
                if(s>5.2&&schritt==1){
                    FotoSpeichern((FrameworkElement)w.Content,Path.Combine(temp,"Collage.png"));
                    Console.WriteLine("Collage: "+e.buehne.Anzahl+" / "+mini.bild.Anzahl+" / "+mini.bild.ActualWidth+" x "+mini.bild.ActualHeight);
                    Check(e.buehne.Anzahl==3&&mini.bild.Anzahl==3,"Collage und Windows-Vorschau");
                    var wins=app.Windows.Cast<Window>().Where(x=>x!=w).ToArray();
                    Check(wins.Length==2&&wins.All(x=>((Buehne)x.Content).Anzahl==3),"Vollbild");
                    foreach(var vollfenster in wins)Console.WriteLine("Vollbild-Test: "+vollfenster.ActualWidth+" x "+vollfenster.ActualHeight);
                    PostMessage(new WindowInteropHelper(wins[0]).Handle,0x100,new IntPtr(27),new IntPtr(1));
                    parent.Dispose();nativ.Dispose();schritt++;
                }
                if(s>8.3&&schritt==2){
                    Check(entfernt&&e.buehne.Szenen>=3&&e.buehne.Anzahl==1,"Vorschau beenden und zweite Überblendung");
                    Console.WriteLine("SCR beendet: "+proc.HasExited+" / Escape: "+fertig);
                    Check(proc.HasExited&&proc.ExitCode==0,"SCR-Ende");
                    Check(fertig && app.Windows.Count==1,"Escape beendet beide Fenster");
                    Console.WriteLine("OK: Optionen, Bildwechsel, eingebettete Vorschau und Schließen");
                    ((Button)w.FindName("Weiter")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    angefordert=s;schritt++;
                }
                if(schritt==3){
                    // A queued request waits for the current transition and disk I/O.
                    Check(s-angefordert<3.0,"Nächste Szene");
                    if(e.buehne.Szenen<4)return;
                    Check(e.buehne.Szenen==4&&e.buehne.Anzahl>=2,"Nächste Szene");
                    ((ComboBox)w.FindName("Profil")).SelectedIndex=1;umgestellt=s;schritt++;
                }
                if(s>umgestellt+2.2&&schritt==4&&e.buehne.Szenen>0){
                    Check(e.buehne.Anzahl==3&&e.Werte().Modus==3,"Living Collage in der Vorschau");
                    for(int i=0;i<3;i++){
                        ((RadioButton)w.FindName("Tab"+i)).IsChecked=true;
                        FotoSpeichern((FrameworkElement)w.Content,Path.Combine(temp,new[]{"Einstellungen","Bewegung","Profile"}[i]+".png"));
                        Check(((StackPanel)w.FindName("Seite"+i)).IsVisible,"Profilreiter");
                    }
                    ((ComboBox)w.FindName("Profil")).SelectedItem="Living Collage Pro";
                    umgestellt=s;schritt++;
                }
                if(s>umgestellt+2.2&&schritt==5&&e.buehne.Szenen>0){
                    Check(e.buehne.Anzahl==4&&e.Werte().Modus==4,"Living Collage Pro in der Vorschau");
                    for(int i=0;i<5;i++){
                        ((RadioButton)w.FindName("Tab"+i)).IsChecked=true;
                        FotoSpeichern((FrameworkElement)w.Content,Path.Combine(temp,new[]{"Einstellungen","Bewegung","Profile","Layouts","Ablauf"}[i]+".png"));
                        var seite=(StackPanel)w.FindName("Seite"+i);
                        Check(seite.IsVisible&&seite.ActualHeight>=seite.DesiredSize.Height-1,"Ansicht "+i);
                    }
                    Console.WriteLine("OK: Alte Vorschau, Living Collage Pro und alle fünf Reiter");
                    ((Button)w.FindName("Weiter")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    schritt++;
                }
                if(schritt==6&&e.buehne.Szenen>=2){
                    ((ComboBox)w.FindName("Profil")).SelectedItem="Cinematic Pro";umgestellt=s;schritt++;
                }
                if(schritt==7&&s>umgestellt+2.7&&e.buehne.Szenen>0){
                    Check(e.Werte().Modus==5&&e.buehne.Anzahl==4,"Cinematic Pro Vorschau");
                    var namen=new[]{"Darstellung","Bewegung","Profile","Layouts","Ablauf","Kamera","Uebergaenge","Sammlung"};
                    var dunkel=(CheckBox)w.FindName("Dunkel");
                    for(int i=0;i<8;i++){
                        if(i==5){dunkel.IsChecked=true;dunkel.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}
                        ((RadioButton)w.FindName("Tab"+i)).IsChecked=true;
                        FotoSpeichern((FrameworkElement)w.Content,Path.Combine(temp,namen[i]+".png"));
                        var seite=(StackPanel)w.FindName("Seite"+i);
                        Check(seite.IsVisible,"Reiter sichtbar "+i);
                        var element=seite.Children[seite.Children.Count-1] as FrameworkElement;
                        Check(element.TranslatePoint(new Point(0,element.ActualHeight),seite).Y<=seite.ActualHeight+1,"Reiter zu hoch "+i);
                    }
                    var vorher=e.buehne;((Slider)w.FindName("Zoom")).Value=91;
                    Check(e.buehne.Vorfuehren(true,2,e.Werte())&&e.buehne.Vorfuehren(false,3,e.Werte()),"Vorschau der Effekte");
                    Check(vorher==e.buehne&&e.Werte().Zoom==91,"Live-Änderung");
                    Console.WriteLine("OK: Cinematic Pro, 8 Reiter, dunkel, Live-Regler, Kamera- und Übergangsvorschau");
                    timer.Stop();w.Close();app.Shutdown();
                }
            };timer.Start();app.Run();
            return 0;
        }catch(Exception e){Console.WriteLine(e);return 1;}
    }
 }
}
