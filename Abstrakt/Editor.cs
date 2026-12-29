using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Markup;
using System.Threading;
using System.Threading.Tasks;
using System.Reflection;
using System.Diagnostics;
using Forms=System.Windows.Forms;
using Microsoft.Win32;

namespace Lichtspielhaus {
 internal partial class Editor {
    public Window W;
    public Projekt P;
    readonly string pfad;
    public Buehne stage;
    int kante=1440;
    public Bilder bilder;
    Spiel spiel;
    CancellationTokenSource scan=new CancellationTokenSource(),lesen=new CancellationTokenSource(),klein=new CancellationTokenSource();
    bool weg,dirty,kleinmodus,vorfuehren,szeneLeiste,block,kompakt,schnell;
    int seite,start,stiltest=-1;
    public Ansicht aktuell;
    readonly List<Projekt> alt=new List<Projekt>(),neu=new List<Projekt>();
    readonly Stack<Ansicht> voriges=new Stack<Ansicht>();
    Button undo,redo,play,probe,save;
    readonly DispatcherTimer meld=new DispatcherTimer{Interval=TimeSpan.FromSeconds(3)};
    T F<T>(string n)where T:FrameworkElement{return (T)W.FindName(n);}
    StackPanel Ecke{get{return F<StackPanel>("Werkzeuge");}}
    public Editor(Projekt p,string path){
        pfad=path;P=p;P.Normal();
        using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("Fenster.xaml"))W=(Window)XamlReader.Load(s);
        F<TextBlock>("Version").Text=Edition.Bezeichnung;
        var work=SystemParameters.WorkArea;
        W.MinWidth=Math.Min(940,work.Width);W.MinHeight=Math.Min(620,work.Height);
        W.Height=Math.Min(W.Height,work.Height*.94);W.Width=Math.Min(work.Width*.96,Math.Max(1120,Math.Min(1820,Math.Round((W.Height-330)*Saal.Format+403))));
        stage=new Buehne(Saal.Format);F<Grid>("Buehnenplatz").Children.Add(stage);
        liveTakt.Tick+=delegate{Live();};
        W.Closed+=delegate{liveTakt.Stop();};
        Thema();Kopf();Starthilfe();Bedienung();Bindung();
        meld.Tick+=delegate{meld.Stop();F<Border>("Hinweis").Visibility=Visibility.Collapsed;};
        W.Loaded+=async delegate{Groesse();await Einlesen();};
        W.SizeChanged+=delegate{Groesse();};
        W.Closing+=delegate(object o,System.ComponentModel.CancelEventArgs a){
            if(!dirty)return;
            var res=MessageBox.Show(W,"Änderungen vor dem Schließen speichern?",W.Title,MessageBoxButton.YesNoCancel,MessageBoxImage.Question);
            if(res==MessageBoxResult.Cancel||(res==MessageBoxResult.Yes&&!Speichere()))a.Cancel=true;
        };
        W.Closed+=delegate{weg=true;scan.Cancel();klein.Cancel();lesen.Cancel();meld.Stop();if(spiel!=null)spiel.Stop();stage.Stop();};
    }
    void Groesse(){
        if(W.ActualWidth<100)return;
        bool k=W.ActualWidth<1160||W.ActualHeight<760;
        F<Border>("Panel").Width=W.ActualWidth<1150?288:315;
        F<Border>("Panel").Margin=new Thickness(k?12:22,0,0,0);
        F<UniformGrid>("Streifen").Height=k?57:74;
        F<TextBlock>("Version").Visibility=W.ActualWidth<940?Visibility.Collapsed:Visibility.Visible;
        if(k!=kompakt){kompakt=k;Kopf();Bedienung();if(bilder!=null&&aktuell!=null)Streifen();}
    }
    void Thema(){
        var values=P.Hell?new[]{"F4F6F8","FFFFFF","EFF3F5","182937","506574","CFD9DE","006D64","DDF2ED"}:
           new[]{"13202B","202F3C","182733","F2F7FC","BBCCD6","374F5C","86E4D2","173F43"};
        int n=0;foreach(string key in new[]{"Basis","Box","Eingabe","Ink","Text","Rand","Mint","Markiert"})
            W.Resources[key]=new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+values[n++]));
    }
    TextBlock T(string s,double size=14,string farbe="Ink",bool fett=false){
        var t=new TextBlock{Text=s,FontSize=size,FontWeight=fett?FontWeights.SemiBold:FontWeights.Normal,
            TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center};
        t.SetResourceReference(TextBlock.ForegroundProperty,farbe);return t;
    }
    Button Knopf(string titel,string symbol,Action klick,string stil="",string tipp=""){
        var b=new Button{HorizontalContentAlignment=HorizontalAlignment.Center,MinHeight=36};
        if(stil!="")b.Style=(Style)W.FindResource(stil);
        var box=new StackPanel{Orientation=Orientation.Horizontal};
        if(symbol=="\uE8B7"||symbol=="\uE8B6"||symbol=="\uE8A7"){
            var path=symbol=="\uE8B7"?"M2,8 V6 Q2,4 4,4 H9 L12,7 H20 Q22,7 22,9 V18 Q22,20 20,20 H4 Q2,20 2,18 Z M2,10 H22":
                symbol=="\uE8B6"?"M2,7 L12,2 22,7 12,12 Z M2,12 L12,17 22,12 M2,17 L12,22 22,17":"M2,5 H22 V19 H2 Z M14,5 V19";
            var shape=new System.Windows.Shapes.Path{Data=Geometry.Parse(path),StrokeThickness=1.75,StrokeLineJoin=PenLineJoin.Round,StrokeEndLineCap=PenLineCap.Round};
            shape.SetBinding(System.Windows.Shapes.Shape.StrokeProperty,new System.Windows.Data.Binding("Foreground"){Source=b});
            var pad=new Canvas{Width=24,Height=24};pad.Children.Add(shape);
            box.Children.Add(new Viewbox{Child=pad,Width=20,Height=20,Margin=new Thickness(0,0,titel==""?0:8,0)});
        }else if(symbol!="")box.Children.Add(new TextBlock{Text=symbol,FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=17,
            FontWeight=FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,titel==""?0:8,0)});
        if(titel!="")box.Children.Add(new TextBlock{Text=titel,VerticalAlignment=VerticalAlignment.Center});
        b.Content=box;b.Click+=delegate{klick();};
        if(tipp!="")b.ToolTip=tipp;
        System.Windows.Automation.AutomationProperties.SetName(b,titel!=""?titel:tipp);
        return b;
    }
    static void Add(Panel p,FrameworkElement e,int left=0,int top=0,int right=0,int bottom=0){
        e.Margin=new Thickness(left,top,right,bottom);p.Children.Add(e);
    }
    void Farbwechsel(){bool vorher=dirty;P.Hell=!P.Hell;Thema();Kopf();if(!vorher&&!block&&P.Quellen.Count>0){try{P.Speichern(pfad);}catch{Dirty();}}}
    void Kopf(){
        var h=F<StackPanel>("Oben");h.Children.Clear();
        bool an=F<Grid>("Editor").Visibility==Visibility.Visible;
        if(an&&!schnell){
            undo=Knopf("","\uE7A7",()=>Undo(false),"Frei","Rückgängig (Strg+Z)");
            redo=Knopf("","\uE7A6",()=>Undo(true),"Frei","Wiederholen (Strg+Y)");
            Add(h,undo);Add(h,redo);
            Add(h,Knopf(kompakt?"":"Erweitert","\uE713",()=>Seite(3),"Frei","Wiedergabe und Einstellungen"),4,0,9);
        }
        Add(h,Knopf(P.Hell?"Dunkel":"Hell",P.Hell?"\uE708":"\uE706",Farbwechsel,"","Farbschema umschalten"));
        save=Knopf("Speichern","\uE74E",()=>Speichere(),"Haupt","Aktuelles Projekt speichern (Strg+S)");
        if(an&&!schnell)Add(h,save,12);
        Status();
    }
    void Starthilfe(){
        var t=F<StackPanel>("StartAktionen");t.Children.Clear();
        Add(t,Knopf("Ordner hinzufügen","\uE8B7",Ordner,"Haupt"));
        Add(t,Knopf("Fotos hinzufügen","\uEB9F",Dateien),12);
        Add(t,Knopf("Projekt öffnen","\uE8E5",Oeffnen,"Frei"),8);
        var c=F<CheckBox>("Rekursiv");c.IsChecked=P.Unterordner;
        c.Click+=delegate{Merken();P.Unterordner=c.IsChecked==true;if(P.Quellen.Count>0)NeuLesen();};
        F<TextBlock>("StartText").Text="Ziehe Fotos oder ganze Fotoordner hierher.";
    }
    void Bedienung(){
        var a=F<StackPanel>("Aktionen");var b=F<StackPanel>("Transport");var c=F<StackPanel>("Rechts");
        a.Children.Clear();b.Children.Clear();c.Children.Clear();
        probe=Knopf(kompakt?"":"Generalprobe","\uE768",Probe,"","Sechs Ansichten in rund 20 Sekunden testen");
        Add(a,probe);
        Add(a,Knopf(kompakt?"":"Genau so!","\uE722",()=>Kopie(false),"Spezial","Genau so! Aktuelle Gestaltung als eigene Szene speichern"),8);
        Add(b,Knopf("","\uE892",Zurueck,"Frei","Vorheriges Bild"));
        play=Knopf("","\uE768",Wiedergabe,"Spezial","Wiedergabe starten oder pausieren (Leertaste)");Add(b,play);
        Add(b,Knopf("","\uE893",Weiter,"Frei","Nächste Bilder"));
        if(schnell){
            b.Children.Clear();
            if(!kompakt)Add(a,T(bilder.Quelle.Fotos.Count+(bilder.Quelle.Fotos.Count==1?" Bild":" Bilder"),15,"Text"),14);
            Add(c,Knopf("Weiter gestalten","\uE790",Gestalten,"Spezial"));
            Add(c,Knopf("Als Bildschirmschoner verwenden","\uE73E",Aktivieren,"Haupt"),10);
            PlayStatus();return;
        }
        if(kleinmodus)Add(c,Knopf("Gestalten","\uE790",Minimal,"Frei","Werkzeuge einblenden"));
        else Add(c,Knopf("","\uE8A7",Minimal,"Frei","Große Vorschau (Strg+M)"));
        Add(c,Knopf(kompakt?"":"Vollbild","\uE740",Voll,"Frei","Vollbild testen (F11)"));PlayStatus();
    }
    void PlayStatus(){
        bool laeuft=spiel!=null&&spiel.Aktiv;
        ((TextBlock)((StackPanel)play.Content).Children[0]).Text=laeuft?"\uE769":"\uE768";
        string aktion=vorfuehren?"Probe beenden":"Generalprobe";
        if(!kompakt)((TextBlock)((StackPanel)probe.Content).Children[1]).Text=aktion;
        System.Windows.Automation.AutomationProperties.SetName(probe,aktion);
        System.Windows.Automation.AutomationProperties.SetName(play,laeuft?"Pausieren":"Abspielen");
    }
    void Status(){
        if(undo!=null){undo.IsEnabled=alt.Count>0;redo.IsEnabled=neu.Count>0;}
        W.Title=Edition.Titel+(dirty?"  •  Ungespeichert":"");
    }
    void Dirty(){dirty=true;Status();}
    void Merken(){
        if(block)return;
        alt.Add(AuswahlKopie());if(alt.Count>35)alt.RemoveAt(0);neu.Clear();Dirty();
    }
    async void Undo(bool vor){
        var von=vor?neu:alt;var zu=vor?alt:neu;
        if(von.Count==0)return;
        Halt(false);voriges.Clear();zu.Add(AuswahlKopie());var ziel=von.Last();von.RemoveAt(von.Count-1);
        bool neuLaden=P.Unterordner!=ziel.Unterordner||!P.Quellen.SequenceEqual(ziel.Quellen)||!P.Aus.SequenceEqual(ziel.Aus);
        ziel.Hell=P.Hell;P=ziel;AuswahlLaden(ziel);F<CheckBox>("Rekursiv").IsChecked=P.Unterordner;Dirty();
        if(neuLaden||bilder==null)await Einlesen();else{bilder.Zufall=P.Mischen;bilder.Neustart();await Aktiviere(true);Tools();Streifen();}
    }
    void Info(string text,int ms=3200){
        meld.Stop();F<TextBlock>("Meldung").Text=text;F<Border>("Hinweis").Visibility=Visibility.Visible;
        meld.Interval=TimeSpan.FromMilliseconds(ms);meld.Start();
    }
    void Fehler(string text){MessageBox.Show(W,text,"Lichtspielhaus abstrakt",MessageBoxButton.OK,MessageBoxImage.Information);}
    public bool Speichere(){
        try{
            P.Speichern(pfad);dirty=false;Status();Info("Gespeichert   ·   "+P.Szenen.Count+(P.Szenen.Count==1?" Szene":" Szenen"));return true;
        }catch(Exception e){Fehler("Speichern fehlgeschlagen.\n"+e.Message);return false;}
    }
    void Export(){
        var dlg=new SaveFileDialog{FileName="Lichtspielhaus",DefaultExt=".xml",Filter="Lichtspielhaus-Projekt|*.xml"};
        if(dlg.ShowDialog(W)==true)try{P.Speichern(dlg.FileName);Info("Projektkopie gespeichert. Die Fotos bleiben an ihrem Speicherort.");}catch(Exception e){Fehler(e.Message);}
    }
    void Oeffnen(){
        var dlg=new OpenFileDialog{Filter="Lichtspielhaus-Projekt|*.xml"};
        if(dlg.ShowDialog(W)!=true)return;
        string warn;var p=Projekt.Lesen(dlg.FileName,out warn);if(warn!=""){Fehler(warn);return;}
        if(dirty&&MessageBox.Show(W,"Projekt wechseln und die ungespeicherten Änderungen verwerfen?",W.Title,MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
        Halt(false);schnell=false;P=p;letzteAutomatik=null;alt.Clear();neu.Clear();Dirty();Thema();F<CheckBox>("Rekursiv").IsChecked=P.Unterordner;NeuLesen();
    }
    void Dateien(){
        var dlg=new OpenFileDialog{Title="Fotos hinzufügen",Multiselect=true,Filter="Fotos|*.jpg;*.jpeg;*.jpe;*.jfif;*.tiff;*.tif;*.png;*.gif;*.bmp;*.heic;*.heif;*.webp;*.avif"};
        if(dlg.ShowDialog(W)==true)Hinzufuegen(dlg.FileNames);
    }
    void Ordner(){
        using(var dlg=new Forms.FolderBrowserDialog{Description="Fotoordner hinzufügen",ShowNewFolderButton=false}){
            if(dlg.ShowDialog(new Besitzer(W))==Forms.DialogResult.OK)Hinzufuegen(new[]{dlg.SelectedPath});
        }
    }
    class Besitzer:Forms.IWin32Window{
        public IntPtr Handle{get;private set;}
        public Besitzer(Window w){Handle=new System.Windows.Interop.WindowInteropHelper(w).Handle;}
    }
    public void Hinzufuegen(string[] pfade){
        var neuQ=pfade.Where(q=>Sammlung.Bild(q)||Directory.Exists(q)).Distinct(StringComparer.OrdinalIgnoreCase)
            .Where(q=>!P.Quellen.Contains(q,StringComparer.OrdinalIgnoreCase)||P.Aus.Contains(q,StringComparer.OrdinalIgnoreCase)).ToList();
        if(neuQ.Count==0){string text="Diese Auswahl ist bereits enthalten oder enthält keine unterstützten Fotos.";
            if(aktuell==null)F<TextBlock>("StartText").Text=text;else Info(text);return;}
        if(aktuell==null&&P.Quellen.Count==0)schnell=true;
        Merken();foreach(var q in neuQ){if(!P.Quellen.Contains(q,StringComparer.OrdinalIgnoreCase))P.Quellen.Add(q);P.Aus.RemoveAll(x=>string.Equals(x,q,StringComparison.OrdinalIgnoreCase));}
        start=0;szeneLeiste=false;NeuLesen();
    }
    async void NeuLesen(){await Einlesen();}
    public async Task Einlesen(){
        Halt(false);scan.Cancel();scan=new CancellationTokenSource();var token=scan.Token;
        klein.Cancel();lesen.Cancel();voriges.Clear();
        block=true;
        F<TextBlock>("StartText").Text="Fotos werden eingelesen …";
        if(aktuell!=null)Info("Fotos werden eingelesen …");
        F<Grid>("Editor").IsEnabled=false;
        var p=P.Kopie();
        try{
            var q=await Task.Run(()=>Sammlung.Lesen(p,token),token);token.ThrowIfCancellationRequested();
            bilder=new Bilder(q,P.Mischen);aktuell=null;spiel=null;stage.Stop();
            if(q.Fotos.Count>0)await Aktiviere(true);
            token.ThrowIfCancellationRequested();block=false;F<Grid>("Editor").IsEnabled=true;
            bool da=aktuell!=null&&aktuell.Fotos.Length>0;
            F<Border>("Start").Visibility=da?Visibility.Collapsed:Visibility.Visible;
            F<Grid>("Editor").Visibility=da?Visibility.Visible:Visibility.Collapsed;
            Kopf();
            if(!da){
                schnell=false;kleinmodus=false;F<Border>("Panel").Visibility=F<Border>("LeisteUnten").Visibility=Visibility.Visible;Bedienung();
                F<TextBlock>("StartText").Text=P.Quellen.Count==0?"Ziehe Fotos oder ganze Fotoordner hierher.":"Keine lesbaren Fotos gefunden. Wähle andere Fotos oder prüfe die Ordner.";
                var h=F<StackPanel>("StartAktionen");
                if(h.Children.Count>3)h.Children.RemoveAt(3);
                if(P.Quellen.Count>0)Add(h,Knopf("Quellen löschen","",()=>{Merken();P.Quellen.Clear();P.Aus.Clear();NeuLesen();},"Frei","Nur Verweise entfernen"));
                return;
            }
            if(schnell){kleinmodus=true;F<Border>("Panel").Visibility=F<Border>("LeisteUnten").Visibility=Visibility.Collapsed;Bedienung();Spielen(false);}
            Tools();Streifen();Info(q.Fotos.Count.ToString("N0",System.Globalization.CultureInfo.GetCultureInfo("de-AT"))+(q.Fotos.Count==1?" Bild":" Bilder")+(q.Fehler>0?"   ·   "+q.Fehler+" Quellen nicht erreichbar":"   ·   Bereit"));
        }catch(OperationCanceledException){}
    }
    public async Task Aktiviere(bool original){
        if(bilder==null)return;
        lesen.Cancel();lesen=new CancellationTokenSource();var token=lesen.Token;
        try{
            var a=await bilder.Folge(P.Szene,original,aktuell,kante,token);
            token.ThrowIfCancellationRequested();
            if(weg)return;
            // Während des Ladens können Kameraeinstellungen am aktuellen Platz geändert werden.
            for(int i=0;i<a.Fotos.Length;i++){
                var jetzt=P.Szene.Bilder[i];
                if(jetzt.Pfad==a.S.Bilder[i].Pfad)a.S.Bilder[i]=jetzt;
            }
            aktuell=a;P.Szene.Bilder=a.S.Bilder;aktuell.S=P.Szene;
            stage.Anzeige(a,false,!original,P.Szene.Dauer);Live();
        }catch(OperationCanceledException){}
    }
    void NeuZeichnen(){
        if(aktuell==null)return;aktuell.S=P.Szene;stage.Anzeige(aktuell,false,false,P.Szene.Dauer);Live();
    }
    void Halt(bool behalte=true){
        if(spiel==null||!spiel.Aktiv)return;
        bool los=!vorfuehren&&stage.Bild!=null&&Lotterie.Aktiv(stage.Bild.S);
        spiel.Stop();vorfuehren=false;PlayStatus();
        if(los){
            letzteAutomatik=stage.Bild.S.Kopie();
            NeuZeichnen();if(seite==13)Tools();return;
        }
        if(behalte&&stage.Bild!=null){
            aktuell=stage.Bild.Kopie();P.Aktiv=spielIndex;P.Szene.Bilder=aktuell.S.Bilder;aktuell.S=P.Szene;
            NeuZeichnen();Tools();if(szeneLeiste)Streifen();
        }else NeuZeichnen();
    }
    int spielIndex;
    void Spielen(bool test){
        if(aktuell==null||block)return;
        lesen.Cancel();lesen=new CancellationTokenSource();spielIndex=P.Aktiv;
        spiel=new Spiel(bilder,new List<Buehne>{stage},kante);
        spiel.Ausgabe=(a,i)=>{spielIndex=i;Live();if(test)Info("Generalprobe   ·   "+P.Szenen[i].Name,1250);};
        spiel.Fertig=delegate{
            vorfuehren=false;
            if(!test&&stage.Bild!=null&&Lotterie.Aktiv(stage.Bild.S)){
                letzteAutomatik=stage.Bild.S.Kopie();if(seite==13)Tools();
            }
            NeuZeichnen();PlayStatus();Info(test?"Generalprobe beendet":"Letzte Szene erreicht");
        };
        vorfuehren=test;spiel.Start(P,aktuell.Kopie(),test);PlayStatus();
    }
    void Probe(){if(vorfuehren){Halt(false);return;}Halt();Spielen(true);}
    void Wiedergabe(){if(spiel!=null&&spiel.Aktiv)Halt();else Spielen(false);}
    async void Weiter(){
        if(block||aktuell==null)return;Halt();Merken();if(voriges.Count>5)voriges.Clear();voriges.Push(aktuell.Kopie());
        await Aktiviere(false);if(seite==0||seite==8||seite==14)Tools();if(szeneLeiste)Streifen();
    }
    void Zurueck(){
        if(aktuell==null)return;Halt();
        if(voriges.Count==0){Info("Noch kein vorheriges Bild.");return;}
        Merken();aktuell=voriges.Pop();P.Szenen[P.Aktiv]=aktuell.S;NeuZeichnen();Tools();
    }
    void Voll(){
        if(aktuell==null||block)return;Halt();
        new Saal().Start(P.Kopie(),bilder.Quelle,delegate{W.Activate();});
    }
    void Aktivieren(){
        Halt();if(!Speichere())return;Einrichten.Aktivieren(W);if(schnell)Gestalten();
    }
    void Gestalten(){
        Halt();schnell=false;kleinmodus=true;Minimal();Kopf();Tools();Streifen();
    }
    void Minimal(){
        if(schnell){Gestalten();return;}
        kleinmodus=!kleinmodus;F<Border>("Panel").Visibility=F<Border>("LeisteUnten").Visibility=kleinmodus?Visibility.Collapsed:Visibility.Visible;
        Bedienung();Live();
    }
 }
}
