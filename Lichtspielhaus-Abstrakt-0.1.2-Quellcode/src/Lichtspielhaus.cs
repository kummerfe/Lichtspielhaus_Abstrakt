using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Threading;
using Forms=System.Windows.Forms;
[assembly:AssemblyTitle("Lichtspielhaus")]
[assembly:AssemblyDescription("Lichtspielhaus 0.9.4 – A New Team")]
[assembly:AssemblyProduct("Lichtspielhaus")]
[assembly:AssemblyVersion("0.9.4.0")]
namespace Lichtspielhaus {
 internal partial class Einstellungen{
    internal Window fenster;
    internal Buehne buehne;
    readonly Func<System.Drawing.Rectangle[]> monitorFlaechen;
    readonly DispatcherTimer verzoegerung=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(280)};
    T F<T>(string n) where T:class{return (T)fenster.FindName(n);}
    ListBox ordner {get{return F<ListBox>("Ordner");}}
    ComboBox Combo(string n){return F<ComboBox>(n);}
    void Aenderung(){
        if(setze)return;
        F<TextBlock>("Demo").Visibility=ordner.Items.Count==0?Visibility.Visible:Visibility.Collapsed;
        Aktivieren();
        F<Button>("Weiter").IsEnabled=false;
        if(PlanLeer||KinoLeer){verzoegerung.Stop();return;}
        verzoegerung.Stop();verzoegerung.Start();
    }
    void Vorschau(){
        verzoegerung.Stop();
        if(buehne!=null)buehne.Stop();
        var host=F<Grid>("Vorschau");host.Children.Clear();
        var optionen=vorherAnsicht?ursprung:Werte();
        if(monitorVorschau||vorherAnsicht)optionen=Schirmplan.Aus(optionen,monitorVorschau?Nr("Bildschirm")+1:1,null);
        buehne=new Buehne(optionen,startwert,true){BeschriftungSofort=monitorVorschau};
        MonitorVorschauForm(buehne,host);
        aktuelles.Text="…";buehne.LayoutAnzeigen=delegate(string n){aktuelles.Text=n;};
        host.Children.Add(buehne);F<Button>("Weiter").IsEnabled=true;
    }
    internal Einstellungen(Optionen o,string speicherDatei=null,Func<System.Drawing.Rectangle[]> bildschirme=null){
        profilpfad094=speicherDatei??Optionen.Datei;
        monitorFlaechen=bildschirme??Schirmplan.Flaechen;
        using(var s=Inhalt092.Lesen("Fenster.xaml"))fenster=(Window)XamlReader.Load(s);
        fenster.Width=Math.Min(fenster.Width,SystemParameters.WorkArea.Width-8);
        fenster.Height=Math.Min(fenster.Height,SystemParameters.WorkArea.Height-8);
        Einrichten(o);
        foreach(var p in o.Ordner)ordner.Items.Add(p);
        OrdnerEinrichten();Extras();ProfilkartenStart();KomfortStart091(o,speicherDatei);Startseite092();
        F<Button>("Weiter").Click+=delegate{if(buehne!=null)buehne.Weiter();};
        F<Button>("Abbruch").Click+=delegate{fenster.Close();};
        F<Button>("Speichern").Click+=delegate{Uebernehmen(delegate{
            if(!PlanOK())return;
            try{
                if(!Speichern094())return;
                F<TextBlock>("Fuss").Text=VerlaufSichern091()?"Einstellungen gespeichert.":"Einstellungen gespeichert. Der Suchverlauf konnte nicht gesichert werden.";
            }
            catch(Exception e){MessageBox.Show(fenster,"Die Einstellungen konnten nicht gespeichert werden.\n"+e.Message,"Lichtspielhaus");}
        });};
        F<Button>("Testen").Click+=delegate{Uebernehmen(delegate{
            if(!PlanOK())return;
            verzoegerung.Stop();if(buehne!=null)buehne.Stop();
            fenster.Hide();new Vollbild(Werte(),delegate{fenster.Show();fenster.Activate();Vorschau();});
        });};
        verzoegerung.Tick+=delegate{Vorschau();};
        fenster.Closed+=delegate{verzoegerung.Stop();if(buehne!=null)buehne.Stop();};
        Profilbasis094();Aenderung();Vorschau();VerlaufStart();
    }
    class Besitzer:Forms.IWin32Window {
        public IntPtr Handle{get;private set;}
        public Besitzer(Window w){Handle=new WindowInteropHelper(w).Handle;}
    }
 }
 internal class Vollbild {
    [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int w,int h,uint flags);
    readonly List<Window> fenster=new List<Window>();
    readonly Action fertig;
    readonly DispatcherTimer pruefen=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};
    readonly Stopwatch zeit=Stopwatch.StartNew();
    System.Drawing.Point maus;
    bool beendet;
    internal Buehne Messbuehne {get{return fenster.Select(f=>f.Content).OfType<Buehne>().LastOrDefault();}}
    public Vollbild(Optionen o,Action schluss):this(o,schluss,null){}
    internal Vollbild(Optionen o,Action schluss,System.Drawing.Rectangle[] testFlaechen){
        fertig=schluss;int seed=Environment.TickCount;
        var flaechen=testFlaechen??Schirmplan.Flaechen();
        var original=flaechen;
        flaechen=Schirmplan.Aufbau(flaechen,o.Monitore.Art);
        var gruppe=o.Monitore.Trennen&&flaechen.Length>1?new Abgleich():null;
        Buehne quelle=null;
        bool test=testFlaechen!=null;
        var zOrder=new IntPtr(test?-2:-1);
        foreach(var r in flaechen){
            bool fokus=!test && fenster.Count==flaechen.Length-1;
            int nr=Schirmplan.Nummer(fenster.Count,flaechen.Length);
            FrameworkElement anzeige;
            if(quelle!=null&&o.Monitore.Art==1)anzeige=quelle.Spiegel(Schirmplan.Aufschrift(o,nr,o));
            else{
                var cfg=Schirmplan.Aus(o,nr,gruppe);
                quelle=new Buehne(cfg,seed++,false,nr-1);anzeige=quelle;
                if(original.Length>1&&flaechen.Length==1){
                    for(int i=0;i<original.Length;i++){
                        var s=original[i];int nummer=Schirmplan.Nummer(i,original.Length);
                        Rect ort=new Rect((s.X-r.X)/(double)r.Width,(s.Y-r.Y)/(double)r.Height,s.Width/(double)r.Width,s.Height/(double)r.Height);
                        if(nummer==1)cfg.Hauptschirm=ort;
                        quelle.Orte.Add(new Buehne.Ort{Platz=ort,Stil=Schirmplan.Aufschrift(o,nummer,o)});
                    }
                    cfg.Reise=o.Monitore.Art;
                    if(cfg.Reise>=5){
                        cfg.Modus=5;cfg.Galerie.Art=2;cfg.Regisseur.Aktiv=true;cfg.Vollbilder=true;
                        cfg.Regisseur.Maske|=cfg.Reise==5?2:4;
                    }
                }
            }
            var w=new Window{WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,Topmost=!test,ShowInTaskbar=false,
                ShowActivated=fokus,WindowStartupLocation=WindowStartupLocation.Manual,Background=Brushes.Black,
                Cursor=Cursors.None,ForceCursor=true,Title="Lichtspielhaus",Content=anzeige};
            w.SourceInitialized+=delegate{SetWindowPos(new WindowInteropHelper(w).Handle,zOrder,r.X,r.Y,r.Width,r.Height,0x10);};
            w.PreviewKeyDown+=delegate{Ende();};w.PreviewMouseDown+=delegate{Ende();};w.PreviewMouseWheel+=delegate{Ende();};
            w.PreviewTouchDown+=delegate{Ende();};
            w.Closed+=delegate{if(!beendet){fenster.Remove(w);Ende();}};
            fenster.Add(w);w.Show();
            HwndSource.FromHwnd(new WindowInteropHelper(w).Handle).AddHook(Taste);
            SetWindowPos(new WindowInteropHelper(w).Handle,zOrder,r.X,r.Y,r.Width,r.Height,0x10);
            if(fokus)w.Activate();
        }
        if(test)return;
        maus=Forms.Cursor.Position;
        pruefen.Tick+=delegate{
            var neu=Forms.Cursor.Position;
            if(zeit.ElapsedMilliseconds<450)maus=neu;
            if(Math.Abs(neu.X-maus.X)+Math.Abs(neu.Y-maus.Y)>7||
               (zeit.ElapsedMilliseconds>1200&&!fenster.Any(w=>w.IsActive)))Ende();
        };
        pruefen.Start();
    }
    IntPtr Taste(IntPtr hwnd,int msg,IntPtr wp,IntPtr lp,ref bool handled){
        if(msg==0x100||msg==0x104){
            handled=true;
            Application.Current.Dispatcher.BeginInvoke(new Action(Ende));
        }
        return IntPtr.Zero;
    }
    internal void Ende(){
        if(beendet)return;beendet=true;pruefen.Stop();
        foreach(var w in fenster){if(w.Content is Buehne)((Buehne)w.Content).Stop();w.Close();}
        fenster.Clear();fertig();
    }
 }
 internal class WindowsVorschau {
    [StructLayout(LayoutKind.Sequential)]struct Rechteck{public int x,y,b,h;}
    [DllImport("user32.dll")]static extern bool GetClientRect(IntPtr h,out Rechteck r);
    [DllImport("user32.dll")]static extern bool IsWindow(IntPtr h);
    HwndSource host;
    DispatcherTimer test=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(450)};
    internal Buehne bild;
    internal bool Start(IntPtr parent,Optionen opt,Action ende){
        Rechteck r;
        if(parent==IntPtr.Zero||!IsWindow(parent)||!GetClientRect(parent,out r)||r.b<1||r.h<1)return false;
        var p=new HwndSourceParameters("Lichtspielhaus",r.b,r.h){ParentWindow=parent,WindowStyle=0x50000000,PositionX=0,PositionY=0};
        host=new HwndSource(p);bild=new Buehne(opt,Environment.TickCount,true);host.RootVisual=bild;
        test.Tick+=delegate{
            if(!IsWindow(parent)||host.IsDisposed||!IsWindow(host.Handle)){
                test.Stop();bild.Stop();if(!host.IsDisposed)host.Dispose();ende();
            }
        };test.Start();return true;
    }
 }
 internal static class Programm {
    internal static string Befehl(string[] args,out IntPtr parent){
        parent=IntPtr.Zero;if(args.Length==0)return "c";
        string[] cmd=args[0].TrimStart('/','-').ToLowerInvariant().Split(':',' ');
        string wert=cmd.Length>1?cmd[1]:args.Length>1?args[1]:"";long id;
        if(long.TryParse(wert,out id))parent=new IntPtr(id);
        return cmd[0];
    }
    [STAThread] public static void Main(string[] args){ Foto.LangePfade();
        IntPtr parent;string cmd=Befehl(args,out parent);
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        string warnung;
        var opt=Profilablage094.Laden(Optionen.Datei,out warnung);
        app.DispatcherUnhandledException+=delegate(object sender,DispatcherUnhandledExceptionEventArgs e){
            e.Handled=true;
            if(cmd=="c")MessageBox.Show(e.Exception.Message,"Lichtspielhaus");
            app.Shutdown(1);
        };
        app.Startup+=delegate{
            if(cmd=="s"){opt.Echt=true;new Vollbild(opt,delegate{app.Shutdown();});return;}
            if(cmd=="p"){
                if(!new WindowsVorschau().Start(parent,opt,delegate{app.Shutdown();}))app.Shutdown();
                return;
            }
            if(cmd!="c"){app.Shutdown();return;}
            var einstellungen=new Einstellungen(opt);
            einstellungen.Ansicht092(true);
            var dlg=einstellungen.fenster;
            dlg.Closed+=delegate{app.Shutdown();};dlg.Show();
            if(!String.IsNullOrEmpty(warnung))MessageBox.Show(dlg,warnung,"Lichtspielhaus · Profile",MessageBoxButton.OK,MessageBoxImage.Warning);
        };
        app.Run();
    }
 }
}
