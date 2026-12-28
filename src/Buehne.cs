using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

using System.Windows.Media.Effects;
using System.Windows.Threading;

namespace Lichtspielhaus {
 internal sealed partial class Buehne:Grid {
    readonly Optionen opt;
    readonly Quelle quelle;
    readonly Random rng;
    readonly DispatcherTimer timer=new DispatcherTimer();
    Regie regie;
    TextBlock hinweis;
    internal SchriftEbene schrift;
    internal bool BeschriftungSofort;
    internal double Ladezeit;
    List<Foto> bereit;
    Filmszene09 filmBereit;
    bool filmLaedt;
    double start;
    bool ende;
    int w,h;
    readonly bool klein;

    readonly System.Diagnostics.Stopwatch laufzeit=new System.Diagnostics.Stopwatch();
    double wechselBei,naechstesBild;
    internal int Szenen {get{return regie==null?0:regie.Szenen;}}
    internal int Anzahl {get{return regie==null?0:regie.Pro!=null&&regie.Pro.WandAnzahl>0?regie.Pro.WandAnzahl:regie.Anzahl;}}
    internal double Fortschritt{get{return Phase<0?0:regie.Pro.Fortschritt(laufzeit.Elapsed.TotalSeconds);}}
    internal Action<string> LayoutAnzeigen;
    double letzteStatistik,neuLaden=double.PositiveInfinity;
    int aufrufe;internal double Frequenz;
    internal int Gesamt{get{return quelle.Gefunden;}}
    internal int Gesichter{get{return regie==null||regie.Pro==null?0:regie.Pro.Gesichter;}}
    internal string Kamera{get{return regie==null?"":regie.Film09!=null?regie.Film09.Name:regie.Pro==null?"":regie.Pro.Muster;}}
    internal bool Live(Optionen o){
        if(ende||regie==null||regie.Pro==null||Szenen==0||opt.Modus!=5||o.Modus!=5)return false;
        regie.Pro.Live(o,laufzeit.Elapsed.TotalSeconds);return true;
    }
    internal void Beschriften(Beschriftung text){
        opt.Schrift=text;
        if(schrift!=null)schrift.Aktualisieren(text);
    }
    internal bool Testfahrt(int index){
        if(ende||regie==null||regie.Pro==null||Szenen==0||opt.Modus!=5)return false;
        regie.Pro.Beispiel(index,laufzeit.Elapsed.TotalSeconds);return true;
    }
    public Buehne(Optionen o,int seed,bool vorschau,int monitor=0){
        opt=o; klein=vorschau; quelle=new Quelle(o,seed){Monitor=monitor,Vorschau=vorschau,CacheFreigabe=vorschau&&o.Film.Cache};rng=new Random(seed^1739);
        Background=Brushes.Black;ClipToBounds=true;

        hinweis=new TextBlock{Foreground=Brushes.LightGray,HorizontalAlignment=HorizontalAlignment.Center,
            VerticalAlignment=VerticalAlignment.Center,TextAlignment=TextAlignment.Center,TextWrapping=TextWrapping.Wrap,
            Text="Fotos werden geladen …",FontSize=klein?12:19,Margin=new Thickness(10)};
        Children.Add(hinweis);
        timer.Interval=TimeSpan.FromMilliseconds(55);
        timer.Tick+=Tick;
        Loaded+=Start;Unloaded+=delegate{Stop();};
    }
    void Start(object s,RoutedEventArgs e){
        if(ende||timer.IsEnabled)return;
        w=Math.Max(20,(int)Math.Round(ActualWidth));h=Math.Max(20,(int)Math.Round(ActualHeight));
        regie=new Regie(opt,rng.Next(),w,h,klein);Children.Insert(0,regie);
        CompositionTarget.Rendering+=Animieren;
        schrift=new SchriftEbene(Beschriftung.Aus(opt));
        schrift.Visibility=BeschriftungSofort?Visibility.Visible:Visibility.Hidden;
        if(BeschriftungSofort)hinweis.Visibility=Visibility.Collapsed;
        if(Orte.Count==0){Children.Add(schrift);schriften.Add(schrift);}
        else foreach(var ort in Orte){
            var r=ort.Platz;
            var text=new SchriftEbene(ort.Stil){HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top,ClipToBounds=true,
                Width=r.Width*w,Height=r.Height*h,Margin=new Thickness(r.X*w,r.Y*h,0,0)};
            schriften.Add(text);Children.Add(text);
        }
        laufzeit.Start();timer.Start();Vorbereiten();
    }
    internal sealed class Ort{
        internal Beschriftung Stil;internal Rect Platz;
    }
    internal List<Ort> Orte=new List<Ort>();
    internal List<SchriftEbene> schriften=new List<SchriftEbene>();
    internal FrameworkElement Spiegel(Beschriftung b){
        var g=new Grid{ClipToBounds=true};
        var ansicht=new System.Windows.Shapes.Rectangle();
        var text=new SchriftEbene(b);schriften.Add(text);g.Children.Add(ansicht);g.Children.Add(text);
        Action zeigen=()=>ansicht.Fill=new VisualBrush(regie){Stretch=Stretch.Uniform};
        if(regie==null)Loaded+=delegate{zeigen();};else zeigen();
        return g;
    }
    void Uhr(){
        Foto f=null;bool gross=false;
        if(regie!=null&&regie.Pro!=null&&regie.Pro.Anzahl>0){
            var pro=regie.Pro;double q=pro.Anteil(laufzeit.Elapsed.TotalSeconds);gross=q>.98;
            f=pro.Fotos[pro.Gross&&q>.12?pro.Haupt:0].Foto;
        }else if(regie!=null){f=regie.Erstes;gross=regie.Film09!=null&&regie.Film09.Vollbild(laufzeit.Elapsed.TotalSeconds);}
        foreach(var ebene in schriften){ebene.Bezug(f,gross);ebene.Takt(Pausiert||Szenen==0);}
    }
    public void Stop(){
        if(ende)return;
        if(opt.Echt&&regie!=null&&regie.Film09!=null)quelle.FilmGezeigt(regie.Film09.Verlauf(laufzeit.Elapsed.TotalSeconds),regie.Film09.Art==0);
        ende=true;DemoEnde();quelle.Stop=true;timer.Stop();bereit=null;
        filmBereit=null;
        CompositionTarget.Rendering-=Animieren;
        Children.Clear();regie=null;
    }
    void Vorbereiten(List<Foto> sichtbar=null){
        var job=regie.Pro==null?null:regie.Pro.Naechste;
        int kante=Math.Max(320,Math.Min(7680,(int)(Math.Max(w,h)*VisualTreeHelper.GetDpi(this).DpiScaleX*1.14)));
        if(opt.Modus==5)kante=Math.Min(kante,(int)Math.Sqrt(opt.Regisseur.RAM*1048576.0*.24/4));
        if(regie.Film09!=null){FilmVorbereiten(kante);return;}
        var disp=Dispatcher;
        ThreadPool.QueueUserWorkItem(delegate{
            var uhr=System.Diagnostics.Stopwatch.StartNew();
            List<Foto> next;
            try{lock(quelle){if(sichtbar!=null)quelle.Gezeigt(sichtbar);next=job==null?quelle.Szene(kante,(double)w/h):quelle.Holen(job,kante);}}
            catch{next=job==null?new List<Foto>():job.Fotos;}
            if(quelle.Stop||disp.HasShutdownStarted)return;
            disp.BeginInvoke(new Action(delegate{
                if(ende)return;
                Ladezeit=uhr.Elapsed.TotalMilliseconds;
                if(next.Count==0){
                    if(Szenen==0){
                        hinweis.Text=opt.Ordner.Count==0?"Bitte einen Fotoordner auswählen.":"Keine lesbaren Fotos gefunden.\nBitte den Fotoordner prüfen.";
                        hinweis.FontSize=Math.Max(8,Math.Min(h*.048,22));
                    }
                    if(Szenen==0&&opt.Modus==5&&opt.Film.Nachladen&&opt.Ordner.Count>0)neuLaden=laufzeit.Elapsed.TotalSeconds+60;
                    else if(Szenen==0&&!BeschriftungSofort)timer.Stop();
                    return;
                }
                bereit=next;
                if(Szenen==0)Zeige();
            }));
            if(job!=null&&job.Art!=Aktion.Start&&!quelle.Stop)lock(quelle)try{quelle.Vorausladen(quelle.Kachel(kante,opt.Maximum));}catch{}
        });
    }
    void FilmVorbereiten(int kante,List<Sichtzeit09> verlauf=null,bool collage=false){
        if(filmLaedt)return;
        filmLaedt=true;
        var regisseur=regie.Film09;
        int art=regisseur.Naechste();var vorher=regie.Erstes;
        bool sparsam=opt.Kino09.Sparmodus||opt.Regisseur.Adaptiv&&fpsLimit<=45;
        var disp=Dispatcher;
        ThreadPool.QueueUserWorkItem(delegate{
            var uhr=System.Diagnostics.Stopwatch.StartNew();Filmszene09 dieNaechste=null;
            try{lock(quelle){quelle.FilmGezeigt(verlauf,collage);dieNaechste=quelle.FilmLaden(art,sparsam?Math.Min(kante,2560):kante,vorher,klein,sparsam);}}catch(Exception e){System.Diagnostics.Trace.WriteLine(e);}
            if(quelle.Stop||disp.HasShutdownStarted)return;
            disp.BeginInvoke(new Action(delegate{
                if(ende)return;
                filmLaedt=false;Ladezeit=uhr.Elapsed.TotalMilliseconds;
                if(dieNaechste==null||dieNaechste.Bilder.Count==0){
                    if(Szenen==0)hinweis.Text="Keine lesbaren Fotos gefunden.\nBitte den Fotoordner prüfen.";
                    neuLaden=laufzeit.Elapsed.TotalSeconds+(Szenen==0?20:5);return;
                }
                filmBereit=dieNaechste;
                if(Szenen==0)FilmZeigen();
            }));
        });
    }
    void FilmZeigen(){
        var film=regie.Film09;var daten=filmBereit;filmBereit=null;
        start=laufzeit.Elapsed.TotalSeconds;
        var verlauf=film.Verlauf(start);bool collage=film.Art==0;
        film.Beginnen(daten,start);regie.Zeit(start);
        hinweis.Visibility=Visibility.Collapsed;schrift.Visibility=Visibility.Visible;
        if(LayoutAnzeigen!=null)LayoutAnzeigen(film.Name);
        Uhr();wechselBei=film.Wann;
        int kante=Math.Max(320,Math.Min(7680,(int)(Math.Max(w,h)*VisualTreeHelper.GetDpi(this).DpiScaleX*1.14)));
        kante=Math.Min(kante,(int)Math.Sqrt(opt.Regisseur.RAM*1048576.0*.24/4));
        FilmVorbereiten(kante,verlauf,collage);
    }
    void Tick(object sender,EventArgs args){
        Uhr();
        double zeit=laufzeit.Elapsed.TotalSeconds;
        if(regie.Film09!=null&&!Pausiert)regie.Film09.Messen(zeit);
        if(zeit>=neuLaden){
            neuLaden=double.PositiveInfinity;quelle.Neustart();Vorbereiten();
        }
        if(!Pausiert&&zeit>=wechselBei){if(filmBereit!=null)FilmZeigen();else if(bereit!=null)Zeige();}
    }
    int fpsLimit=144,lastarm,stabil;
    internal int Phase{get{return regie==null||regie.Pro==null?-1:regie.Pro.Abschnitt;}}
    internal bool Pausiert;
    internal void Pause(){Pausiert=!Pausiert;if(Pausiert)laufzeit.Stop();else laufzeit.Start();}
    void Animieren(object sender,EventArgs e){
        if(ende||Szenen==0||Pausiert)return;
        double jetzt=laufzeit.Elapsed.TotalSeconds;
        int rate=opt.Bildrate;
        if(opt.Kino09.Aktiv&&opt.Kino09.Sparmodus)rate=rate==0?30:Math.Min(30,rate);
        if(opt.Regisseur.Adaptiv&&fpsLimit<144)rate=rate==0?fpsLimit:Math.Min(fpsLimit,rate);
        if(rate>0){
            if(jetzt+.001<naechstesBild)return;
            double takt=1.0/rate;
            naechstesBild=Math.Max(naechstesBild+takt,jetzt+takt*.5);
        }
        regie.Zeit(jetzt);
        foreach(var ebene in schriften)ebene.Animation(jetzt);
        aufrufe++;if(jetzt-letzteStatistik>=1){
            Frequenz=aufrufe/(jetzt-letzteStatistik);letzteStatistik=jetzt;aufrufe=0;
            if(opt.Regisseur.Adaptiv){
                if(Frequenz<(rate==0?85:rate*.73)){lastarm++;stabil=0;}else{stabil++;lastarm=0;}
                if(lastarm>=3){fpsLimit=Frequenz>=100?120:Frequenz>=78?90:Frequenz>=48?60:30;lastarm=0;}
                if(stabil>=10){fpsLimit=144;stabil=0;}
            }
        }
    }
    internal void Weiter(){
        if(ende||regie==null)return;
        wechselBei=start+regie.Dauer+.075;
        if(laufzeit.Elapsed.TotalSeconds>=neuLaden){
            neuLaden=double.PositiveInfinity;quelle.Neustart();Vorbereiten();
        }
        if(laufzeit.Elapsed.TotalSeconds>=wechselBei){if(filmBereit!=null)FilmZeigen();else if(bereit!=null)Zeige();}
    }
    void Zeige(){
        var bilder=bereit;bereit=null;
        hinweis.Visibility=Visibility.Collapsed;
        schrift.Visibility=Visibility.Visible;
        double intervall=opt.Intervall(klein);

        start=laufzeit.Elapsed.TotalSeconds;regie.Beginnen(bilder,intervall,start);
        if(regie.Pro!=null&&LayoutAnzeigen!=null)LayoutAnzeigen(Form.Namen[regie.Pro.Raster.Art]);
        Uhr();wechselBei=regie.Pro==null?start+intervall:regie.Pro.Wann;
        bool sichtbar=regie.Pro!=null&&(!regie.Pro.Gross||regie.Pro.Schritt==Aktion.Zu);
        Vorbereiten(sichtbar&&opt.Echt?bilder:null);
    }
 }
}
