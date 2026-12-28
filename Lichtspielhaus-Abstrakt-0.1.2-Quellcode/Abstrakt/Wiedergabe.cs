using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Input;
using System.Windows.Interop;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Diagnostics;
using Forms=System.Windows.Forms;

namespace Lichtspielhaus {
 // Vorschau, Generalprobe, eingebettete Windows-Vorschau und Vollbild teilen denselben Ablauf.
 internal sealed class Spiel {
    readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Background);
    readonly int kante;
    readonly Bilder bilder;
    readonly List<Buehne> ziele;
    CancellationTokenSource lauf=new CancellationTokenSource();
    Task<Ansicht> naechste;
    int index,vorbereitet,probe,gezeigt;
    double sek;
    Projekt plan;
    public Action<Ansicht,int> Ausgabe;
    public Action Fertig;
    public bool Aktiv {get;private set;}
    public Spiel(Bilder b,List<Buehne> l,int size){
        bilder=b;ziele=l;kante=size;
        timer.Tick+=delegate{Weiter();};
    }
    public void Stop(){
        Aktiv=false;timer.Stop();lauf.Cancel();naechste=null;
    }
    public void Start(Projekt p,Ansicht a,bool test){
        Stop();lauf=new CancellationTokenSource();plan=p.Kopie();Aktiv=true;
        index=p.Aktiv;probe=test?6:0;gezeigt=0;
        Zeige(a,false);
    }
    void Zeige(Ansicht v,bool weich){
        sek=probe>0?20.0/6:v.S.Dauer;
        foreach(var b in ziele)b.Anzeige(v,true,weich,sek);
        if(Ausgabe!=null)Ausgabe(v,index);
        timer.Interval=TimeSpan.FromSeconds(sek); timer.Start();
        vorbereitet=(index+1)%plan.Szenen.Count;
        var sz=plan.Szenen[vorbereitet];
        gezeigt++;
        if(probe!=1)naechste=bilder.Folge(sz,gezeigt<plan.Szenen.Count,v,kante,lauf.Token);
    }
    async void Weiter(){
        timer.Stop();var token=lauf.Token;
        if(!Aktiv)return;
        if(probe>0&&--probe==0){Stop();if(Fertig!=null)Fertig();return;}
        try{
            var b=await naechste;
            if(token.IsCancellationRequested)return;
            index=vorbereitet;Zeige(b,true);
        }catch(OperationCanceledException){}
    }
 }
 internal class Saal {
    [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int x,int y,int w,int h,uint flags);
    readonly List<Window> fenster=new List<Window>();
    readonly List<Buehne> ziele=new List<Buehne>();
    readonly DispatcherTimer pruefen=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(100)};
    readonly Stopwatch zeit=Stopwatch.StartNew();
    readonly CancellationTokenSource lauf=new CancellationTokenSource();
    System.Drawing.Point maus;
    bool ende;
    readonly List<Spiel> spiele=new List<Spiel>();
    Action zurueck;
    public static double Format{get{var r=Forms.Screen.PrimaryScreen.Bounds;return r.Width/(double)Math.Max(1,r.Height);}}
    public static int Kante{get{return Math.Max(1440,Math.Min(4096,Forms.Screen.AllScreens.Max(s=>Math.Max(s.Bounds.Width,s.Bounds.Height))));}}
    public static async Task Starten(Projekt p,Sammlung q,Buehne ziel,int max,CancellationToken cancel,Action<Spiel> ready,List<Buehne> alle=null,Abgleich gruppe=null,int nr=1){
        if(q==null)q=await Task.Run(()=>Sammlung.Lesen(p,cancel),cancel);
        cancel.ThrowIfCancellationRequested();
        var bilder=new Bilder(q,p.Mischen,gruppe,nr);
        var erste=await bilder.Folge(p.Szene,true,null,max,cancel);
        cancel.ThrowIfCancellationRequested();
        if(erste.Fotos.Length==0){
            foreach(var item in alle??new List<Buehne>{ziel}){
                if(p.Quellen.Count==0){
                    var t=new TextBlock{Text="Lichtspielhaus abstrakt",FontFamily=new FontFamily("Segoe UI"),FontSize=40,Foreground=Brushes.White,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center};
                    item.Feld.Children.Insert(0,t);
                }
                item.Oben.S=new Szene{Uhr=1,UhrX=.5,UhrY=.8};item.Uhrzeit();item.Oben.InvalidateVisual();
            }return;
        }
        var spiel=new Spiel(bilder,alle??new List<Buehne>{ziel},max);ready(spiel);spiel.Start(p,erste,false);
    }
    public async void Start(Projekt p,Sammlung quelle,Action fertig,System.Drawing.Rectangle[] simuliert=null){
        zurueck=fertig;
        bool test=simuliert!=null;
        var displays=Schirmplan.Aufbau(simuliert??Schirmplan.Flaechen(),p.Monitor);
        foreach(var r in displays){
            var stage=new Buehne(r.Width/(double)r.Height);ziele.Add(stage);
            var w=new Window{WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,Topmost=!test,ShowInTaskbar=false,ShowActivated=!test,
                WindowStartupLocation=WindowStartupLocation.Manual,Background=Brushes.Black,Cursor=Cursors.None,ForceCursor=true,Content=stage,Title="Lichtspielhaus abstrakt"};
            w.Left=r.X;w.Top=r.Y;w.Width=r.Width;w.Height=r.Height;
            var order=new IntPtr(test?-2:-1);
            w.SourceInitialized+=delegate{SetWindowPos(new WindowInteropHelper(w).Handle,order,r.X,r.Y,r.Width,r.Height,0x10);};
            w.PreviewKeyDown+=delegate{Ende();};w.PreviewMouseDown+=delegate{Ende();};w.PreviewMouseWheel+=delegate{Ende();};w.PreviewTouchDown+=delegate{Ende();};
            w.Closed+=delegate{if(!ende){fenster.Remove(w);Ende();}};
            fenster.Add(w);w.Show();SetWindowPos(new WindowInteropHelper(w).Handle,order,r.X,r.Y,r.Width,r.Height,0x10);
        }
        if(!test){
            fenster.Last().Activate();maus=Forms.Cursor.Position;
            pruefen.Tick+=delegate{
                var neu=Forms.Cursor.Position;
                if(zeit.ElapsedMilliseconds<550)maus=neu;
                if(Math.Abs(neu.X-maus.X)+Math.Abs(neu.Y-maus.Y)>8||(zeit.ElapsedMilliseconds>1800&&!fenster.Any(w=>w.IsActive)))Ende();
            };pruefen.Start();
        }
        try{
            int max=test?640:Kante;
            if(p.Monitor!=0||ziele.Count<2){
                await Starten(p,quelle,ziele[0],max,lauf.Token,spiele.Add,ziele);
            }else{
                var token=lauf.Token;
                if(quelle==null)quelle=await Task.Run(()=>Sammlung.Lesen(p,token),token);
                token.ThrowIfCancellationRequested();
                var gruppe=new Abgleich();
                // Schirmplan führt den Hauptmonitor zuletzt. Dort gelten die manuellen Startbilder.
                await Starten(p,quelle,ziele.Last(),max,token,spiele.Add,null,gruppe,1);
                var neben=p.Kopie();
                foreach(var sz in neben.Szenen)foreach(var a in sz.Bilder)a.Pfad="";
                for(int i=0;i<ziele.Count-1;i++){
                    token.ThrowIfCancellationRequested();
                    await Starten(neben,quelle,ziele[i],max,token,spiele.Add,null,gruppe,Schirmplan.Nummer(i,ziele.Count));
                }
            }
        }
        catch(OperationCanceledException){}catch{Ende();}
    }
    public void Ende(){
        if(ende)return;ende=true;pruefen.Stop();lauf.Cancel();foreach(var spiel in spiele)spiel.Stop();spiele.Clear();
        foreach(var z in ziele)z.Stop();foreach(var w in fenster)w.Close();fenster.Clear();zurueck();
    }
 }
 internal class Mini {
    [StructLayout(LayoutKind.Sequential)]struct Rechteck{public int x,y,b,h;}
    [DllImport("user32.dll")]static extern bool GetClientRect(IntPtr h,out Rechteck r);
    [DllImport("user32.dll")]static extern bool IsWindow(IntPtr h);
    readonly DispatcherTimer watch=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(400)};
    HwndSource host;
    public async void Start(IntPtr parent,Projekt p,Action ende){
        Rechteck r;
        if(parent==IntPtr.Zero||!IsWindow(parent)||!GetClientRect(parent,out r)||r.b<1||r.h<1){ende();return;}
        var pms=new HwndSourceParameters("Lichtspielhaus abstrakt",r.b,r.h){ParentWindow=parent,WindowStyle=0x50000000,PositionX=0,PositionY=0};
        host=new HwndSource(pms);
        var bild=new Buehne(r.b/(double)r.h);host.RootVisual=bild;
        Spiel spiel=null;var ct=new CancellationTokenSource();
        watch.Tick+=delegate{
            if(!IsWindow(parent)||host.IsDisposed||!IsWindow(host.Handle)){
                watch.Stop();ct.Cancel();if(spiel!=null)spiel.Stop();bild.Stop();
                if(!host.IsDisposed)host.Dispose();ende();
            }
        };
        watch.Start();
        try{await Saal.Starten(p,null,bild,420,ct.Token,s=>spiel=s);}catch(OperationCanceledException){}
    }
 }
 internal static class Programm {
    public static string Befehl(string[] args,out IntPtr parent){
        parent=IntPtr.Zero;if(args.Length==0)return "c";
        string[] cmd=args[0].TrimStart('/','-').ToLowerInvariant().Split(':',' ');
        string wert=cmd.Length>1?cmd[1]:args.Length>1?args[1]:"";long id;
        if(long.TryParse(wert,out id))parent=new IntPtr(id);
        return cmd[0];
    }
    [STAThread] public static int Main(string[] args){
        Foto.LangePfade();IntPtr parent;string cmd=Befehl(args,out parent);
        var app=new Application{ShutdownMode=ShutdownMode.OnExplicitShutdown};
        app.DispatcherUnhandledException+=delegate(object sender,DispatcherUnhandledExceptionEventArgs e){
            e.Handled=true;
            if(cmd=="c")MessageBox.Show("Lichtspielhaus konnte nicht fortfahren.\n"+e.Exception.Message,"Lichtspielhaus abstrakt",MessageBoxButton.OK,MessageBoxImage.Warning);
            app.Shutdown(1);
        };
        app.Startup+=delegate{
            string warn;
            var p=Projekt.Lesen(Projekt.Pfad,out warn);
            if(cmd=="s"){new Saal().Start(p,null,delegate{app.Shutdown();});return;}
            if(cmd=="p"){new Mini().Start(parent,p,delegate{app.Shutdown();});return;}
            if(cmd!="c"){app.Shutdown();return;}
            var e=new Editor(p,Projekt.Pfad);
            e.W.Closed+=delegate{app.Shutdown();};e.W.Show();
            if(warn!="")MessageBox.Show(e.W,warn,e.W.Title);
        };
        return app.Run();
    }
 }
}
