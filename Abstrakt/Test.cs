using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Markup;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Diagnostics;
using System.Collections.Generic;
namespace Lichtspielhaus {
 internal static partial class Test {
    static Editor e;
    static string ziel,pfad;
    static int checks;
    static void Check(bool ok,string s){if(!ok)throw new Exception(s);checks++;}
    static async Task Warte(Func<bool> ok,int timeout=12000){
        var sw=Stopwatch.StartNew();
        while(!ok()){if(sw.ElapsedMilliseconds>timeout)throw new Exception("Zeitlimit");await Task.Delay(35);}
    }
    static void FotoAusgabe(string n){
        var v=(FrameworkElement)e.W.Content;v.UpdateLayout();
        var img=new RenderTargetBitmap((int)v.ActualWidth+48,(int)v.ActualHeight+33,96,96,PixelFormats.Pbgra32);
        var dv=new DrawingVisual();
        using(var dc=dv.RenderOpen()){
            dc.DrawRectangle(e.W.Background,null,new Rect(0,0,img.PixelWidth,img.PixelHeight));
            dc.DrawRectangle(new VisualBrush(v){ViewboxUnits=BrushMappingMode.Absolute,Viewbox=new Rect(v.Margin.Left,v.Margin.Top,v.ActualWidth,v.ActualHeight)},null,new Rect(24,15,v.ActualWidth,v.ActualHeight));
        }img.Render(dv);
        var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(img));
        using(var f=File.Create(Path.Combine(ziel,n+".png")))enc.Save(f);
    }
    static IEnumerable<T> Kinder<T>(DependencyObject b) where T:DependencyObject{
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(b);i++){
            var c=VisualTreeHelper.GetChild(b,i);if(c is T)yield return (T)c;
            foreach(var d in Kinder<T>(c))yield return d;
        }
    }
    static void Klick(string name){
        Console.WriteLine("Klick: "+name);var b=Kinder<Button>(e.W).First(x=>x.IsVisible&&System.Windows.Automation.AutomationProperties.GetName(x)==name);
        Check(b.IsEnabled,"Schalter inaktiv: "+name);
        b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));e.W.UpdateLayout();
    }
    static void Ausblenden(){((Border)e.W.FindName("Hinweis")).Visibility=Visibility.Collapsed;}
    static void Originale(string ordner){
        Directory.CreateDirectory(ordner);
        for(int i=0;i<10;i++){
            int w=i==1?300:640,h=i==1?500:360;
            var dv=new DrawingVisual();
            using(var d=dv.RenderOpen()){
                d.DrawRectangle(new LinearGradientBrush(Color.FromRgb((byte)(i*25),135,160),Colors.DarkSlateBlue,i*10),null,new Rect(0,0,w,h));
                d.DrawEllipse(Brushes.Peru,null,new Point(w*.65,h*.35),60,60);
            }
            var b=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);b.Render(dv);var en=new PngBitmapEncoder();en.Frames.Add(BitmapFrame.Create(b));
            using(var f=File.Create(Path.Combine(ordner,i+".png")))en.Save(f);
        }
    }
    static void NameTest(string klick,string vorgabe,string name){
        Exception problem=null;bool offen=false;
        var job=e.W.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(delegate{
            var dlg=e.W.OwnedWindows.Cast<Window>().FirstOrDefault();if(dlg==null)return;
            offen=true;
            try{
                dlg.UpdateLayout();
                var input=Kinder<TextBox>(dlg).First();
                Check(input.Text==vorgabe,"Namensvorschlag");
                var okay=Kinder<Button>(dlg).First(b=>b.IsDefault);
                input.Text=" ";Check(!okay.IsEnabled,"Leerzeichen");
                input.Text=name;Check(okay.IsEnabled,"Name");
                okay.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }catch(Exception ex){problem=ex;}finally{if(dlg.IsVisible)dlg.Close();}
        }));
        Klick(klick);job.Abort();if(problem!=null)throw problem;Check(offen,"Dialog");
    }
    static void Vorversion(){
        // Diese Uhrposition wird nur in Projekten ohne Versionsangabe verschoben.
        var datei=Path.Combine(ziel,"Projekt-012.xml");
        File.WriteAllText(datei,"<Projekt Version=\"0.1.2\"><Szenen><Szene><Stil>2</Stil><UhrX>0.88</UhrX><UhrY>0.34</UhrY>"+
            "<Bilder><Ausschnitt><Pfad>Küste.jpg</Pfad><Zoom>2.5</Zoom></Ausschnitt></Bilder></Szene></Szenen></Projekt>");
        var vorher=File.ReadAllBytes(datei);
        string warn;
        var p=Projekt.Lesen(datei,out warn);
        Check(warn==""&&p.Version=="0.1.2"&&p.Szene.UhrX==.88&&p.Szene.UhrY==.34,"Uhrposition aus 0.1.2");
        p.Speichern(datei);
        Check(vorher.SequenceEqual(File.ReadAllBytes(datei+".bak"))&&!File.Exists(datei+".0.1.1.bak"),"Sicherung von 0.1.2");
        p=Projekt.Lesen(datei,out warn);
        Check(warn==""&&p.Version==Edition.Nummer&&p.Szene.UhrX==.88&&p.Szene.UhrY==.34,"Versionswechsel");
        Check(p.Szene.Bilder[0].Pfad=="Küste.jpg"&&p.Szene.Bilder[0].Zoom==2.5,"Bildausschnitt aus 0.1.2");
        p.Speichern(datei);
        Check(vorher.SequenceEqual(File.ReadAllBytes(datei+".0.1.2.bak")),"Dauerhafte Sicherung von 0.1.2");
        Console.WriteLine("OK  Wechsel von 0.1.2 auf "+Edition.Bezeichnung+" mit Sicherung");
    }
    static async Task Start(string[] args){
        ziel=Directory.CreateDirectory(Path.Combine(Environment.CurrentDirectory,"bin","Test-"+Guid.NewGuid().ToString("N").Substring(0,7))).FullName;
        Console.WriteLine(ziel);pfad=Path.Combine(ziel,"Projekt.xml");
        string ordner=Path.Combine(ziel,"Testbilder");
        Vorversion();
        Profiltests.Pruefen(ziel);
        Originale(ordner);var p=new Projekt();p.Normal();
        e=new Editor(p,pfad);
        e.W.WindowStartupLocation=WindowStartupLocation.Manual;e.W.Left=e.W.Top=-24000;e.W.ShowActivated=false;e.W.ShowInTaskbar=false;
        e.W.Show();await Task.Delay(500);FotoAusgabe("Start");
        var kombinationen=new HashSet<string>();
        for(int i=0;i<30;i++){
            var start=new Begruessung(false,i);
            start.Measure(new Size(500,250));start.Arrange(new Rect(0,0,500,250));
            var pixels=Pixel(start,500,250);
            kombinationen.Add(Convert.ToBase64String(System.Security.Cryptography.SHA256.Create().ComputeHash(pixels)));
        }
        Check(kombinationen.Count==30,"30 Begrüßungsvarianten");
        var version=(TextBlock)e.W.FindName("Version");
        Check(e.W.Title==Edition.Titel&&version.Text==Edition.Bezeichnung,"Titel und Versionsname");
        string sub=Directory.CreateDirectory(Path.Combine(ordner,"Unterordner")).FullName;
        File.Copy(Path.Combine(ordner,"2.png"),Path.Combine(sub,"bild.png"));
        File.WriteAllText(Path.Combine(sub,"kein Foto.txt"),"Test");
        var gem=new Projekt{Quellen=new List<string>{ordner,Path.Combine(ordner,"1.png"),sub}};
        Check(Sammlung.Lesen(gem,CancellationToken.None).Fotos.Count==11,"Mehrfachauswahl");
        gem.Quellen.RemoveAt(2);gem.Unterordner=false;
        Check(Sammlung.Lesen(gem,CancellationToken.None).Fotos.Count==10,"Unterordner");
        gem.Aus.Add(Path.Combine(ordner,"0.png"));Check(Sammlung.Lesen(gem,CancellationToken.None).Fotos.Count==9,"Ausschluss");
        gem.Quellen.Add(Path.Combine(sub,"fehlt"));Check(Sammlung.Lesen(gem,CancellationToken.None).Fehler==1,"Offline");
        string[] fotos;
        bool lang=args.Length==1&&args[0]=="--lang"||args.Length>1&&args[1]=="lang";
        if(args.Length>0&&args[0]!="--lang"){
            string root=Path.GetFullPath(args[0]);
            fotos=Directory.GetFiles(root,"*",SearchOption.AllDirectories).Where(Sammlung.Bild).OrderBy(f=>f,StringComparer.OrdinalIgnoreCase).ToArray();
            p.Quellen.Add(root);
        }else{fotos=Directory.GetFiles(ordner);p.Quellen.Add(ordner);}
        p.Szenen.Add(new Szene());p.Szene.Stil=1;p.Szene.Uhr=0;p.Szene.Anzahl=3;
        if(fotos.Length<6)throw new ArgumentException("Für den Galerietest bitte mindestens sechs Fotos bereitstellen.");
        int[] index=Enumerable.Range(0,6).Select(i=>(int)((long)i*fotos.Length/6)).ToArray();
        // Optional können für reproduzierbare Ansichten sechs Bildnummern angegeben werden.
        if(args.Length>2){
            index=args[2].Split(',').Select(s=>int.Parse(s)).ToArray();
            if(index.Length!=6||index.Any(i=>i<0||i>=fotos.Length))throw new ArgumentException("Sechs gültige Bildnummern erwartet (ab 0).");
        }
        for(int i=0;i<3;i++)p.Szene.Bilder[i].Pfad=fotos[index[i]];
        await e.Einlesen();await Task.Delay(1300);
        Console.WriteLine("Fotos: "+e.bilder.Quelle.Fotos.Count);
        Check(e.aktuell.Fotos.Length==3,"Trio");
        Ausblenden();FotoAusgabe("Gallery");
        Klick("Hell");await Task.Delay(150);FotoAusgabe("Hell");Klick("Dunkel");
        double breit=e.W.Width;e.W.Width=960;e.W.Height=646;await Task.Delay(150);FotoAusgabe("Kompakt");
        var oben=(StackPanel)e.W.FindName("Oben");
        Check(version.IsVisible&&version.TranslatePoint(new Point(version.ActualWidth,0),e.W).X<=oben.TranslatePoint(new Point(),e.W).X,"Platz für die Version im kompakten Fenster");
        e.W.Width=breit;e.W.Height=914;await Task.Delay(200);
        Klick("Gestaltung anpassen");Klick("Duo");await Warte(()=>e.aktuell.Fotos.Length==2);
        Klick("Einzelbild");await Warte(()=>e.aktuell.Fotos.Length==1);
        await e.Setze(fotos[index[3]],0);
        Klick("Nachklang Classic");Klick("Uhr & Text");Klick("Elegance");
        await Task.Delay(220);FotoAusgabe("Nachklang");
        Klick("Zurück zur Anpassung");Klick("Pur");Klick("Uhr & Text");Klick("Digital");Klick("Zurück zur Anpassung");
        await e.Setze(fotos[index[4]],0);e.P.Szene.UhrX=.055;e.P.Szene.UhrY=.875;
        Klick("Große Vorschau (Strg+M)");await Task.Delay(200);FotoAusgabe("Gross");Klick("Gestalten");
        Klick("Meine Fotos");await Task.Delay(140);FotoAusgabe("Fotos");
        var feld=Kinder<TextBox>((StackPanel)e.W.FindName("Werkzeuge")).First();feld.Text=Path.GetFileName(fotos[index[0]]);
        Check(((UniformGrid)e.W.FindName("Streifen")).Children.Count>=1,"Dateifilter");feld.Text="";
        Klick("Zurück zur Gestaltung");
        Klick("Erweitert");await Task.Delay(80);FotoAusgabe("Erweitert");Klick("Zurück zur Gestaltung");
        Klick("Gestaltung anpassen");Klick("Trio");await Warte(()=>e.aktuell.Fotos.Length==3);var name=e.P.Szene.Bilder[1].Pfad;
        e.Tausche(1,0);Check(name==e.P.Szene.Bilder[0].Pfad,"Tausch");
        e.P.Szene.Bilder[0].Zoom=2.2;
        var kopie=e.P.Szene.Kopie();kopie.Name="Zweite Szene";kopie.Anzahl=1;kopie.Bilder[0]=new Ausschnitt{Pfad=fotos[index[5]]};kopie.Text="Abendrot";kopie.TextGroesse=10;kopie.TextX=.05;kopie.TextY=.9;kopie.Uhr=0;
        e.P.Szenen.Add(kopie);e.P.Verschiebe(0,1);Check(e.P.Aktiv==1&&e.P.Szene!=kopie,"Sortieren");
        e.P.Aktiv=0;await e.Aktiviere(true);Klick("Szenen");await Task.Delay(350);FotoAusgabe("Szenen");
        Check(e.W.Title==Edition.Titel+"  •  Ungespeichert","Titel bei Änderungen");
        Check(e.Speichere(),"Speichern");string warn;
        Check(e.W.Title==Edition.Titel,"Titel nach dem Speichern");
        var nochmals=Projekt.Lesen(pfad,out warn);
        Check(nochmals.Szenen.Count==2&&nochmals.Szenen[1].Bilder[0].Zoom==2.2&&nochmals.Szene.Text=="Abendrot","XML");
        Check(e.Speichere()&&File.Exists(pfad+".bak"),"Sicherung");
        for(int i=0;i<3;i++)foreach(double ratio in new[]{.56,1,1.77,2.38})for(int count=1;count<4;count++){
            var d=new Rect(0,0,ratio*720,720);var rahmen=Tafel.Layout(d.Width,d.Height,count,i,4);
            foreach(var r in rahmen){
                Check(Rect.Inflate(d,.001,.001).Contains(r),"Rahmen außerhalb");
                var an=Tafel.AusschnittBild(e.aktuell.Fotos[0],r,new Ausschnitt{Zoom=1.5},false);
                Check(Rect.Inflate(an,.001,.001).Contains(r),"Rand im Ausschnitt");
            }
        }
        Console.WriteLine("OK: Import, Layout, Ansichten, XML, Sicherung");
        Klick("Generalprobe");await Task.Delay(3760);Check(e.stage.Bild.S.Name==e.P.Szenen[1].Name,"Szenenwechsel");
        Klick("Probe beenden");await Task.Delay(150);
        await e.Setze(fotos[index[0]],0);Check(e.aktuell.S.Bilder[0].Pfad==fotos[index[0]],"Austausch nach Wiedergabe");
        if(lang){
            Klick("Generalprobe");
            await Warte(()=>Object.ReferenceEquals(e.stage.Bild,e.aktuell),28000);
            Check(e.stage.Bild.S==e.P.Szene,"Rückkehr nach der Generalprobe");
            Console.WriteLine("OK: Generalprobe über alle sechs Ansichten");
        }
        var saal=new Saal();bool fertig=false;
        saal.Start(e.P.Kopie(),e.bilder.Quelle,()=>fertig=true,new[]{new System.Drawing.Rectangle(-21000,-21000,1200,680),new System.Drawing.Rectangle(-22000,-22000,540,960)});
        await Warte(()=>Application.Current.Windows.OfType<Window>().Count(x=>x.Content is Buehne&&((Buehne)x.Content).Bild!=null)==2);
        saal.Ende();Check(fertig,"Vollbild beenden");
        bool ende=false;var host=new HwndSource(new HwndSourceParameters("Test",320,180){PositionX=-17000,PositionY=-17000,WindowStyle=0});
        new Mini().Start(host.Handle,e.P.Kopie(),()=>ende=true);
        await Task.Delay(600);host.Dispose();await Warte(()=>ende);
        Check(e.Speichere(),"Speichern");e.W.Close();
        var frisch=new Projekt();frisch.Normal();e=new Editor(frisch,Path.Combine(ziel,"Schnell.xml"));
        e.W.WindowStartupLocation=WindowStartupLocation.Manual;e.W.Left=e.W.Top=-24000;e.W.ShowActivated=false;e.W.ShowInTaskbar=false;
        e.W.Show();await Task.Delay(150);
        e.Hinzufuegen(new[]{Path.Combine(ordner,"0.png")});
        await Warte(()=>e.bilder!=null&&e.bilder.Quelle.Fotos.Count==1);
        e.W.UpdateLayout();
        Check(e.P.Szenen.Count==0&&e.aktuell==null,"Import ohne Szene");
        Check(e.Speichere()&&Projekt.Lesen(Path.Combine(ziel,"Schnell.xml"),out warn).Szenen.Count==0,"Leeres Projekt gespeichert");
        Check(Kinder<Button>(e.W).Where(b=>new[]{"Generalprobe","Abspielen"}.Contains(System.Windows.Automation.AutomationProperties.GetName(b))).All(b=>!b.IsEnabled),"Wiedergabe gesperrt");
        Klick("Überrasche mich");await Warte(()=>e.stage.Bild!=null);
        var erste=e.stage.Bild.S.Profil;
        Klick("Noch einmal");await Warte(()=>e.stage.Bild!=null&&e.stage.Bild.S.Profil!=erste);
        Check(e.P.Szenen.Count==0&&e.aktuell==null,"Unverbindliche Anprobe");
        await Task.Delay(1300);Ausblenden();FotoAusgabe("Vorlagen");Klick("Als Szene übernehmen");
        Check(e.P.Szenen.Count==1&&e.aktuell.S==e.P.Szene,"Erste Szene");
        await e.ExternSetze(Path.Combine(ordner,"1.png"),0);
        Check(e.bilder.Quelle.Fotos.Count==2&&e.P.Szene.Bilder[0].Pfad.EndsWith("1.png"),"Datei direkt im Rahmen");
        string kaputt=Path.Combine(sub,"defekt.png");File.WriteAllText(kaputt,"kaputt");
        Check(Foto.Laden(kaputt,120)==null,"Unlesbare Datei");
        Klick("Szenen");NameTest("Umbenennen",e.P.Szene.Name,"Meine Küste");
        Check(e.P.Szenen.Count==1&&e.P.Szene.Name=="Meine Küste","Keine doppelte Startszene");
        NameTest("Neue Szene","Szene_01","Wellen");
        await Warte(()=>e.P.Szenen.Count==2&&e.aktuell.S.Name=="Wellen");await Task.Delay(140);
        Klick("Früher");Check(e.P.Aktiv==0&&e.P.Szene.Name=="Wellen","Szene früher");
        Klick("Später");Check(e.P.Aktiv==1&&e.P.Szene.Name=="Wellen","Szene später");
        Klick("Szene entfernen");await Warte(()=>e.P.Szenen.Count==1);
        await Task.Delay(140);Klick("Rückgängig (Strg+Z)");await Warte(()=>e.P.Szenen.Count==2);
        await Task.Delay(140);Klick("Wiederholen (Strg+Y)");await Warte(()=>e.P.Szenen.Count==1);
        Check(e.Speichere(),"Erste Szene speichern");e.W.Close();
        await Neues(fotos);
        if(lang)Dauertest(fotos);
        await ZeitTests(fotos);
        await SzenenTests(fotos);
        await ZufallsTests(fotos);
        var falsch=Path.Combine(ziel,"defekt.xml");File.WriteAllText(falsch,"<leer");
        File.Copy(pfad,falsch+".bak");
        Check(Projekt.Lesen(falsch,out warn).Szenen.Count==2&&warn!="","Rücksicherung");
        IntPtr parent;
        Check(Programm.Befehl(new[]{"/p:78"},out parent)=="p"&&parent.ToInt64()==78,"Vorschauargument");
        Check(Programm.Befehl(new[]{"/S"},out parent)=="s","Startargument");
        Check(Programm.Befehl(new[]{"/c:13"},out parent)=="c","Konfigurationsargument");
        Console.WriteLine("OK: Vorlagen, direkter Import, Namen, Reihenfolge, Wiederherstellen, ungültige Dateien");
        Console.WriteLine("OK: Probe, zwei Vollbildfenster, Windows-Vorschau. "+checks+" Prüfungen.");
    }
    [STAThread] public static int Main(string[] args){
        Foto.LangePfade();
        if(args.Length==1&&args[0]=="--bestand"){
            // Reiner Lesetest, ohne Starten oder Speichern des Editors.
            string warn;
            var p=Projekt.Lesen(Projekt.Pfad,out warn);
            var lib=new Profilbruecke(Projekt.Pfad,Optionen.Datei);
            if(p.Szene==null)p.Szenen.Add(new Szene());
            foreach(var v in lib.Klassik.Concat(lib.Eigene))Profilbruecke.Anwenden(p.Kopie(),v);
            Console.WriteLine("Projekt vorhanden: {0}, Szenen: {1}, persönliche Profile 0.9.4: {2}, eigene Profile: {3}",
                File.Exists(Projekt.Pfad),p.Szenen.Count,lib.Klassik.Count,lib.Eigene.Count);
            if(!String.IsNullOrEmpty(warn)||!String.IsNullOrEmpty(lib.Warnung)){
                Console.WriteLine(warn+" "+lib.Warnung);return 1;
            }
            return 0;
        }
        if(args.Length==2&&args[0]=="--lesetest"){
            var p=new Projekt();p.Quellen.Add(args[1]);
            var files=Sammlung.Lesen(p,CancellationToken.None);
            var sw=Stopwatch.StartNew();int n=0,fehler=0,hoch=0,quer=0,quadrat=0;
            Parallel.ForEach(files.Fotos,new ParallelOptions{MaxDegreeOfParallelism=4},f=>{
                var foto=Foto.Laden(f,480);
                if(foto==null)Interlocked.Increment(ref fehler);
                else if(foto.Bild.PixelHeight>foto.Bild.PixelWidth)Interlocked.Increment(ref hoch);
                else if(foto.Bild.PixelWidth>foto.Bild.PixelHeight)Interlocked.Increment(ref quer);
                else Interlocked.Increment(ref quadrat);
                int pos=Interlocked.Increment(ref n);
                if(pos%500==0)Console.WriteLine("{0} / {1}",pos,files.Fotos.Count);
            });
            Console.WriteLine("Dateien {0}, Lesefehler {1}, Ordnerfehler {2}, Quer {3}, Hoch {4}, Quadrat {5}, Zeit {6:N1} s",n,fehler,files.Fehler,quer,hoch,quadrat,sw.Elapsed.TotalSeconds);
            return n>0&&fehler==0&&files.Fehler==0?0:1;
        }
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        app.DispatcherUnhandledException+=(o,a)=>{Console.WriteLine(a.Exception.ToString());a.Handled=true;Environment.Exit(2);};
        app.Startup+=async delegate{try{await Start(args);app.Shutdown();}catch(Exception ex){Console.WriteLine(ex.ToString());Environment.Exit(1);}};
        return app.Run();
    }
 }
}
