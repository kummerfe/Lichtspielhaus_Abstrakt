using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Lichtspielhaus {
 internal partial class Einstellungen {
    const int Seitenzahl=21;
    Kinoprogramm kino09=new Kinoprogramm();
    readonly List<Action> filmFelder09=new List<Action>();
    bool zeigeFilm09;
    DispatcherTimer benchmark09;
    Button testen091,vollbild091;

    void FilmAenderung09(){
        if(zeigeFilm09||setze)return;
        if(kino09.Aktiv&&Combo("Modus").SelectedIndex!=5){setze=true;Combo("Modus").SelectedIndex=5;setze=false;}
        Individuell();RegieSicht09();Aenderung();
    }
    static TextBlock Filmlabel09(string text,bool titel=false){
        return new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,FontSize=titel?16:13,
            FontWeight=titel?FontWeights.SemiBold:FontWeights.Normal,Margin=titel?new Thickness(0,14,0,4):new Thickness(0,4,0,1)};
    }
    void FilmSchalter09(Panel p,string name,Func<bool> holen,Action<bool> setzen){
        var feld=new CheckBox{Content=name,Margin=new Thickness(0,6,0,3)};p.Children.Add(feld);
        filmFelder09.Add(()=>feld.IsChecked=holen());
        feld.Click+=delegate{if(!zeigeFilm09){setzen(feld.IsChecked==true);FilmAenderung09();}};
    }
    void FilmListe09(Panel p,string name,string[] liste,Func<int> holen,Action<int> setzen){
        p.Children.Add(Filmlabel09(name));var feld=new ComboBox{ItemsSource=liste};AutomationProperties.SetName(feld,name);p.Children.Add(feld);
        filmFelder09.Add(()=>feld.SelectedIndex=holen());
        feld.SelectionChanged+=delegate{if(!zeigeFilm09&&feld.SelectedIndex>=0){setzen(feld.SelectedIndex);FilmAenderung09();}};
    }
    void FilmRegler09(Panel p,string name,int min,int max,int schritt,string einheit,Func<int> holen,Action<int> setzen){
        var titel=new DockPanel{Margin=new Thickness(0,4,0,0)};var zahl=Filmlabel09("");
        DockPanel.SetDock(zahl,Dock.Right);titel.Children.Add(zahl);titel.Children.Add(Filmlabel09(name));p.Children.Add(titel);
        var feld=new Slider{Minimum=min,Maximum=max,TickFrequency=schritt,IsSnapToTickEnabled=true};AutomationProperties.SetName(feld,name);p.Children.Add(feld);
        filmFelder09.Add(delegate{feld.Value=holen();zahl.Text=holen()+einheit;});
        feld.ValueChanged+=delegate{if(zeigeFilm09)return;int v=(int)feld.Value;setzen(v);zahl.Text=v+einheit;FilmAenderung09();};
    }
    void FilmText09(Panel p,string name,int max,Func<string> holen,Action<string> setzen){
        p.Children.Add(Filmlabel09(name));var feld=new TextBox{Height=34,MaxLength=max,VerticalContentAlignment=VerticalAlignment.Center};
        AutomationProperties.SetName(feld,name);p.Children.Add(feld);
        filmFelder09.Add(()=>feld.Text=holen());
        feld.TextChanged+=delegate{if(!zeigeFilm09){setzen(feld.Text);FilmAenderung09();}};
    }
    void RegieSicht09(){
        F<StackPanel>("BisherigeRegie").Visibility=Sicht(!kino09.Aktiv);
        F<StackPanel>("KinoRegie09").Visibility=Sicht(kino09.Aktiv);
        var a=kino09.Anteile;
        int sum=a.Sum();
        F<TextBlock>("Mix09").Text=sum>0?"Anteile an der Spielzeit · "+String.Join(" / ",a.Select(i=>(100.0*i/sum).ToString("0")+" %")):"Mindestens einen Anteil erhöhen. Bis dahin läuft eine Collage.";
    }
    void FilmZeigen09(Kinoprogramm film){
        kino09=film.Kopie();zeigeFilm09=true;
        foreach(var feld in filmFelder09)feld();
        zeigeFilm09=false;RegieSicht09();
    }
    Kinoprogramm FilmWerte09(){var f=kino09.Kopie();f.Pruefen();return f;}
    void FilmStart09(){
        var regie=F<StackPanel>("KinoRegieFelder09");
        for(int i=0;i<6;i++){
            int j=i;FilmRegler09(regie,Kinoprogramm.Szenen[j],0,100,1,"",()=>kino09.Anteile[j],v=>kino09.Anteile[j]=v);
        }
        FilmSchalter09(regie,"Szenen in der angezeigten Reihenfolge spielen",()=>kino09.Reihenfolge,v=>kino09.Reihenfolge=v);
        var panel=F<StackPanel>("KinoFelder09");
        FilmSchalter09(panel,"Cinematic Memories aktivieren",()=>kino09.Aktiv,v=>kino09.Aktiv=v);
        panel.Children.Add(Filmlabel09("Infinity Mosaic",true));
        FilmListe09(panel,"Mosaikform",Kinoprogramm.Formen,()=>kino09.Mosaikform,v=>kino09.Mosaikform=v);
        FilmRegler09(panel,"Miniaturen",50,360,1,"",()=>kino09.Miniaturen,v=>kino09.Miniaturen=v);
        panel.Children.Add(Filmlabel09("Living Layouts",true));
        FilmListe09(panel,"Layout-Animation",Kinoprogramm.Layouts,()=>kino09.Layout,v=>kino09.Layout=v);
        FilmRegler09(panel,"Geschwindigkeit",0,100,1," %",()=>kino09.LayoutTempo,v=>kino09.LayoutTempo=v);
        FilmRegler09(panel,"Intensität",0,100,1," %",()=>kino09.LayoutKraft,v=>kino09.LayoutKraft=v);
        FilmRegler09(panel,"Häufigkeit",0,100,1," %",()=>kino09.LayoutTakt,v=>kino09.LayoutTakt=v);
        panel.Children.Add(Filmlabel09("Cinematic Depth · experimentell",true));
        FilmSchalter09(panel,"Lokale Tiefenschätzung für räumliche Fahrten",()=>kino09.Tiefenwirkung,v=>kino09.Tiefenwirkung=v);
        FilmRegler09(panel,"Tiefenwirkung",0,100,1," %",()=>kino09.Tiefenstaerke,v=>kino09.Tiefenstaerke=v);
        FilmListe09(panel,"Tiefenfahrt",new[]{"Horizontal","Vertikal","Annäherung","Perspektive"},()=>kino09.Tiefenfahrt,v=>kino09.Tiefenfahrt=v);
        var tiefe=Filmlabel09(Tiefenbild09.Status);panel.Children.Add(tiefe);
        var status=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
        status.Tick+=delegate{if(Reiter==19)tiefe.Text=Tiefenbild09.Status;};status.Start();
        fenster.Closed+=delegate{status.Stop();if(benchmark09!=null)benchmark09.Stop();};
        panel.Children.Add(Filmlabel09("Smart Transitions",true));
        FilmListe09(panel,"Übergang",Kinoprogramm.Uebergaenge,()=>kino09.Uebergang,v=>kino09.Uebergang=v);
        FilmSchalter09(panel,"Automatik anhand des Bildinhalts",()=>kino09.IntelligenteUebergaenge,v=>kino09.IntelligenteUebergaenge=v);
        panel.Children.Add(Filmlabel09("Smart Photo Selection",true));
        FilmListe09(panel,"Wiederholung begrenzen",new[]{"Aus","30 Minuten ohne dasselbe Foto","24 Stunden ohne dasselbe Foto","7 Tage ohne dasselbe Vollbild"},()=>kino09.Wiederholung,v=>kino09.Wiederholung=v);
        FilmSchalter09(panel,"Selten gezeigte Fotos bevorzugen",()=>kino09.Seltene,v=>kino09.Seltene=v);
        FilmSchalter09(panel,"Gleichmäßig aus Unterordnern wählen",()=>kino09.Unterordner,v=>kino09.Unterordner=v);
        FilmSchalter09(panel,"Frühere Collagenkombinationen möglichst meiden",()=>kino09.Kombinationen,v=>kino09.Kombinationen=v);
        FilmSchalter09(panel,"Sammlungsrotation über Programmstarts fortsetzen",()=>kino09.Rotation,v=>kino09.Rotation=v);
        panel.Children.Add(Filmlabel09("Photo Stories",true));
        FilmListe09(panel,"Thema",Kinoprogramm.Geschichten,()=>kino09.Geschichte,v=>kino09.Geschichte=v);
        FilmText09(panel,"Aufnahmeort für Reisegeschichten",120,()=>kino09.GeschichtenOrt,v=>kino09.GeschichtenOrt=v);
        FilmText09(panel,"Jahr für Jahresgeschichten",4,()=>kino09.GeschichtenJahr,v=>kino09.GeschichtenJahr=v);
        FilmRegler09(panel,"Dauer",1,10,1," Min.",()=>kino09.Minuten,v=>kino09.Minuten=v);
        FilmSchalter09(panel,"Titel mit Thema und Zeitraum einblenden",()=>kino09.Titel,v=>kino09.Titel=v);
        panel.Children.Add(Filmlabel09("Ambient Cinema",true));
        for(int i=0;i<Kinoprogramm.Filmeffekte.Length;i++){
            int j=i;FilmRegler09(panel,Kinoprogramm.Filmeffekte[j],0,100,1," %",()=>kino09.Atmosphaere[j],v=>kino09.Atmosphaere[j]=v);
        }
        panel.Children.Add(Filmlabel09("Leistung",true));
        FilmRegler09(panel,"Texturbudget für Cinematic Memories",24,768,1," MB",()=>kino09.TexturMB,v=>kino09.TexturMB=v);
        FilmSchalter09(panel,"Energiesparmodus mit bis zu 30 FPS",()=>kino09.Sparmodus,v=>kino09.Sparmodus=v);
        var ergebnis=Filmlabel09("");var testen=testen091=new Button{Content="Vorschau-Benchmark",Margin=new Thickness(0,8,8,0)};
        var vollbild=vollbild091=new Button{Content="Vollbild-Benchmark",Margin=new Thickness(0,8,0,0)};
        var messung=new StackPanel{Orientation=Orientation.Horizontal};messung.Children.Add(testen);messung.Children.Add(vollbild);
        panel.Children.Add(messung);panel.Children.Add(ergebnis);
        testen.Click+=delegate{Leistung09(ergebnis,false);};vollbild.Click+=delegate{Leistung09(ergebnis,true);};
        AktionAn("ZuKino09",()=>F<RadioButton>("Tab19").IsChecked=true);
        AktionAn("VonKinoZuRegie",()=>Springen091(ziele091["Kino:"+Kinoprogramm.Szenen[0]],false,null));
    }
    void Leistung09(TextBlock ergebnis,bool voll){
        if(benchmark09!=null&&benchmark09.IsEnabled||!PlanOK())return;
        var fps=new List<double>();var ladezeiten=new List<double>();double ram=0;
        bool fertig=false;Vollbild vollbild=null;
        var uhr=Stopwatch.StartNew();
        Action<bool> freigeben=an=>{foreach(var knopf in new[]{testen091,vollbild091})knopf.IsEnabled=an;};freigeben(false);
        benchmark09=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
        if(voll){
            verzoegerung.Stop();if(buehne!=null)buehne.Stop();fenster.Hide();
            vollbild=new Vollbild(Werte(),delegate{
                benchmark09.Stop();freigeben(true);
                if(!fertig)ergebnis.Text="Vollbild-Benchmark beendet.";
                fenster.Show();fenster.Activate();Vorschau();
            });
        }
        benchmark09.Tick+=delegate{
            var gemessen=voll?vollbild.Messbuehne:buehne;
            if(gemessen!=null&&gemessen.Szenen>0){
                fps.Add(gemessen.Frequenz);ladezeiten.Add(gemessen.Ladezeit);
                using(var p=Process.GetCurrentProcess())ram=Math.Max(ram,p.WorkingSet64/1048576.0);
            }
            ergebnis.Text="Vorschau wird gemessen · "+Math.Min(12,(int)uhr.Elapsed.TotalSeconds)+" von 12 s";
            if(uhr.Elapsed.TotalSeconds<12)return;
            fertig=true;benchmark09.Stop();freigeben(true);
            var werte=fps.Where(i=>i>0).OrderBy(i=>i).ToArray();
            if(werte.Length==0||gemessen==null)ergebnis.Text="Für die Messung muss die Wiedergabe Fotos zeigen.";
            else{
                var dpi=VisualTreeHelper.GetDpi(gemessen);
                ergebnis.Text=String.Format("{0} {1:0} × {2:0} px · WPF-Stufe {3}\n{4:0.0} FPS im Mittel · niedrigster Messwert {5:0.0} FPS\nRAM-Spitze {6:0} MB · mittlere Ladezeit {7:0} ms",
                    voll?"Vollbild":"Vorschau",gemessen.ActualWidth*dpi.DpiScaleX,gemessen.ActualHeight*dpi.DpiScaleY,RenderCapability.Tier>>16,werte.Average(),werte.Min(),ram,ladezeiten.Average());
            }
            if(vollbild!=null)vollbild.Ende();
        };benchmark09.Start();
    }
 }
}
