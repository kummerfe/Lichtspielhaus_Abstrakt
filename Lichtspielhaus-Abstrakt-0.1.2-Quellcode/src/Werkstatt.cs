using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Xml;
using System.Xml.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Automation;
using System.Windows.Threading;
using Microsoft.Win32;
using Forms=System.Windows.Forms;
using R=System.Drawing.Rectangle;

namespace Lichtspielhaus {
 internal sealed partial class Buehne {
    internal void Optik(Galerie g){
        // Appearance only. The loader keeps its own selection and NAS settings.
        var v=opt.Galerie;
        v.Staerke=g.Staerke;v.Weich=g.Weich;v.Rahmen=g.Rahmen;v.Breite=g.Breite;v.Radius=g.Radius;
        v.Schatten=g.Schatten;v.Deckkraft=g.Deckkraft;v.Farbe=g.Farbe;v.Untergrund=g.Untergrund;
    }
 }
 internal partial class Einstellungen{
    Beschriftung texte=new Beschriftung();
    int teil;
    Schirme schirme=new Schirme();
    readonly int startwert=Environment.TickCount;
    Optionen ursprung;
    bool vorherAnsicht,block,schirmBlock;
    bool monitorVorschau;
    Dictionary<int,R> bildschirme;
    readonly MonitorNummern monitorNummern=new MonitorNummern();
    readonly int[] grenzen={32,64,128,256,512,1024,2048,4096,8192};
    TextBox Eing(string n){return F<TextBox>(n);}
    int Nr(string n){return Math.Max(0,Combo(n).SelectedIndex);}
    void Setz(string n,bool b){F<CheckBox>(n).IsChecked=b;}
    void ZahlSetzen(string n,int z){F<Slider>(n).Value=z;}
    void Listen(string n,string[] items){Combo(n).ItemsSource=items;Combo(n).SelectedIndex=0;}
    void AktionAn(string n,Action action){F<Button>(n).Click+=delegate{action();};}
    static Visibility Sicht(bool ok){return ok?Visibility.Visible:Visibility.Collapsed;}
    void Individuell(){
        if(vorherAnsicht){vorherAnsicht=false;F<Button>("Vergleich").Content="Vorher";Aenderung();}
        setze=true;Combo("Profil").SelectedIndex=0;setze=false;
    }
    void Nummern(){
        foreach(string n in new[]{"Waagrecht","Senkrecht","Alpha","Grad","Tiefe","Zyklus","Rund","Kraft","Schatten","Dicke"})
            F<TextBlock>("Nr"+n).Text=Wert(n)+(n=="Grad"||n=="Dicke"||n=="Rund"?" px":n=="Zyklus"?" s":" %");
        F<Button>("TinteWahl").Background=new SolidColorBrush(Galerie.Ton(Eing("Tinte").Text));
    }
    void Hinweise(){
        Nummern();
        bool wand=Nr("Wand")>0;
        Combo("Route").IsEnabled=wand;PultZahlen();
        F<Slider>("Rund").IsEnabled=Nr("Rahmen")==3;
        bool rgb=Nr("Grund")==2||Nr("Grund")==5||Nr("Grund")==6;
        Eing("Grundton").IsEnabled=F<Button>("GrundWahl").IsEnabled=rgb;
        if(Kino&&wand){
            F<TextBlock>("Tipp").Text="Unter „Regie“ bestimmst du die Reihenfolge und die Dauer. Du kannst Uhr, Datum und Text in der Vorschau mit der Maus verschieben.";
            F<TextBlock>("AblaufInfo").Text="Die Galerie folgt dem Zyklus unter „Fotowand“. Für die einzelnen Zeitfenster wähle dort „Klassische Collage“.";
            foreach(string k in new[]{"FormVon","FormBis","VollVon","VollBis","HaltVon","HaltBis"})Combo(k).IsEnabled=false;
        }else foreach(string k in new[]{"FormVon","FormBis"})Combo(k).IsEnabled=true;
    }
    void FarbeDialog(string name){
        var box=Eing(name);var c=Galerie.Ton(box.Text);
        using(var d=new Forms.ColorDialog{FullOpen=true,Color=System.Drawing.Color.FromArgb(c.R,c.G,c.B)}){
            if(d.ShowDialog(new Besitzer(fenster))==Forms.DialogResult.OK)box.Text=String.Format("#{0:X2}{1:X2}{2:X2}",d.Color.R,d.Color.G,d.Color.B);
        }
    }
    static bool Hex(string s){return s.Length==7&&s[0]=='#'&&s.Skip(1).All(Uri.IsHexDigit);}
    void SchriftAnzeigen(){
        block=true;
        var z=texte.Teil(teil);
        Setz("Anzeigen",z.An);Setz("Textschatten",z.Schatten);Setz("Schild",z.Schild);
        Eing("EigenerText").Visibility=Sicht(teil>=2);Eing("EigenerText").Text=teil>=3?z.Inhalt:texte.Text;
        Combo("Format").Visibility=Sicht(teil<2);
        Combo("Format").ItemsSource=Enumerable.Range(0,5).Select(i=>{
            var b=texte.Kopie();b.Teil(teil).Format=i;
            return SchriftEbene.Inhalt(b,teil,DateTime.Now);
        }).ToArray();
        Combo("Format").SelectedIndex=z.Format;
        Combo("Familie").SelectedItem=z.Familie;
        if(Combo("Familie").SelectedIndex<0)Combo("Familie").SelectedItem="Segoe UI";
        Combo("Familie").FontFamily=SchriftEbene.Familie(z.Familie);
        Combo("Schnitt").SelectedIndex=z.Stil;
        Eing("Tinte").Text=z.Farbe;
        ZahlSetzen("Grad",z.Groesse);ZahlSetzen("Alpha",z.Deckkraft);ZahlSetzen("Waagrecht",z.X);ZahlSetzen("Senkrecht",z.Y);
        Combo("Position").SelectedIndex=z.X%50==0&&z.Y%50==0?1+z.X/50+3*(z.Y/50):0;
        Setz("Uhr",texte.Uhr.An&&texte.Datum.An);
        UhrenZeigen094();Nummern();block=false;TypZeigen();
    }
    void SchriftNeu(object sender,EventArgs args){
        if(setze||block)return;
        block=true;
        var z=texte.Teil(teil);
        z.An=Haken("Anzeigen");z.Schild=Haken("Schild");z.Schatten=Haken("Textschatten");
        z.Familie=(string)Combo("Familie").SelectedItem??"Segoe UI";
        Combo("Familie").FontFamily=SchriftEbene.Familie(z.Familie);
        z.Format=Nr("Format");z.Stil=Nr("Schnitt");z.Groesse=Wert("Grad");z.Deckkraft=Wert("Alpha");
        z.X=Wert("Waagrecht");z.Y=Wert("Senkrecht");
        if(sender==Combo("Position")&&Nr("Position")>0){
            int p=Nr("Position")-1;z.X=p%3*50;z.Y=p/3*50;
            ZahlSetzen("Waagrecht",z.X);ZahlSetzen("Senkrecht",z.Y);
        }else if(sender==F<Slider>("Waagrecht")||sender==F<Slider>("Senkrecht"))Combo("Position").SelectedIndex=0;
        if(teil==2)texte.Text=Eing("EigenerText").Text;else if(teil>2)z.Inhalt=Eing("EigenerText").Text;
        if(sender==Eing("EigenerText")&&!String.IsNullOrWhiteSpace(Eing("EigenerText").Text))Setz("Anzeigen",z.An=true);
        if(Hex(Eing("Tinte").Text))z.Farbe=Eing("Tinte").Text;
        Setz("Uhr",texte.Uhr.An&&texte.Datum.An);Nummern();block=false;
        TextLive();
    }
    void TextLive(){
        if(!kompakt||eigene.Any(s=>s.Name==Aktiv)){
            Individuell();if(kompakt)KurzLaden092();
        }
        F<TextBlock>("Fuss").Text=VorschauHinweis092();
        if(monitorVorschau)MonitorTextVorschau();
        else if(buehne!=null)buehne.Beschriften(texte.Kopie());
    }
    internal void Verschieben(double x,double y){
        block=true;ZahlSetzen("Waagrecht",(int)Math.Round(x));ZahlSetzen("Senkrecht",(int)Math.Round(y));
        block=false;SchriftNeu(F<Slider>("Waagrecht"),EventArgs.Empty);
    }
    void Ziehen(){
        var v=F<Grid>("Vorschau");bool ziehen=false;Point start=new Point();double x=0,y=0,b=0,h=0;
        Func<Point,int> test=p=>{
            if(buehne==null||buehne.schrift==null||vorherAnsicht||monitorVorschau)return -1;
            for(int i=4;i>=0;i--)if(buehne.schrift.Boxen[i].Contains(p))return i;
            return -1;
        };
        v.MouseLeftButtonDown+=delegate(object s,MouseButtonEventArgs e){
            var p=e.GetPosition(v);int i=test(p);if(i<0)return;
            F<RadioButton>("Tab8").IsChecked=true;F<RadioButton>("Teil"+i).IsChecked=true;
            var feld=SchriftEbene.Bereich(v.ActualWidth,v.ActualHeight);var r=buehne.schrift.Boxen[i];
            b=Math.Max(1,feld.Width-r.Width);h=Math.Max(1,feld.Height-r.Height);
            x=texte.Teil(i).X;y=texte.Teil(i).Y;start=p;ziehen=v.CaptureMouse();e.Handled=true;
        };
        v.MouseMove+=delegate(object s,MouseEventArgs e){
            var p=e.GetPosition(v);v.Cursor=ziehen||test(p)>=0?Cursors.SizeAll:Cursors.Arrow;
            if(ziehen)Verschieben(x+100*(p.X-start.X)/b,y+100*(p.Y-start.Y)/h);
        };
        v.MouseLeftButtonUp+=delegate{ziehen=false;v.ReleaseMouseCapture();};
        v.LostMouseCapture+=delegate{ziehen=false;};
    }
    void SchriftStart(){
        UhrenStart094();
        Listen("Familie",SchriftEbene.Schriften);
        F<TextBlock>("AnzahlFonts").Text=SchriftEbene.Favoriten.Count(SchriftEbene.Lokal.ContainsKey)+" Favoriten · "+SchriftEbene.Schriften.Length+" Schriften";
        var sets=new[]{new[]{"Century Gothic","Gill Sans MT","Century Gothic"},new[]{"Bodoni MT","Garamond","Baskerville Old Face"},new[]{"Bahnschrift","Constantia","Lucida Calligraphy"}};
        for(int i=0;i<sets.Length;i++){
            int set=i;string id="Schrift"+i;
            var familie=sets[i].Select((f,j)=>SchriftEbene.Lokal.ContainsKey(f)?f:set==1?"Georgia":set==2&&j==2?"Segoe Script":"Segoe UI").ToArray();
            F<Button>(id).FontFamily=SchriftEbene.Familie(familie[2]);
            F<Button>(id).ToolTip=String.Join("  ·  ",familie);
            AktionAn(id,delegate{
                for(int j=0;j<3;j++){var z=texte.Teil(j);z.Familie=familie[j];z.Stil=set==0&&j==0?1:0;}
                SchriftAnzeigen();TextLive();
            });
        }
        var style=new Style(typeof(ComboBoxItem),fenster.TryFindResource(typeof(ComboBoxItem)) as Style);
        style.Setters.Add(new Setter(Control.FontFamilyProperty,new System.Windows.Data.Binding(".")));
        style.Setters.Add(new Setter(Control.FontSizeProperty,17.0));
        Combo("Familie").ItemContainerStyle=style;
        Listen("Schnitt",new[]{"Normal","Fein","Halbfett","Fett","Kursiv"});
        Listen("Position",new[]{"Frei positioniert","Oben links","Oben Mitte","Oben rechts","Mitte links","Zentriert","Mitte rechts","Unten links","Unten Mitte","Unten rechts"});
        for(int i=0;i<5;i++){int j=i;F<RadioButton>("Teil"+i).Checked+=delegate{teil=j;SchriftAnzeigen();};}
        foreach(string c in new[]{"Familie","Format","Schnitt","Position"})Combo(c).SelectionChanged+=SchriftNeu;
        foreach(string c in new[]{"Anzeigen","Schild","Textschatten"})F<CheckBox>(c).Click+=SchriftNeu;
        foreach(string c in new[]{"Grad","Alpha","Waagrecht","Senkrecht"})F<Slider>(c).ValueChanged+=SchriftNeu;
        Eing("Tinte").TextChanged+=SchriftNeu;Eing("EigenerText").TextChanged+=SchriftNeu;
        Eing("Tinte").LostFocus+=delegate{Eing("Tinte").Text=texte.Teil(teil).Farbe;};
        AktionAn("TextAn",delegate{F<RadioButton>("Tab8").IsChecked=true;});
        F<CheckBox>("Uhr").Click+=delegate{texte.Uhr.An=texte.Datum.An=Haken("Uhr");SchriftAnzeigen();TextLive();};
        AktionAn("TinteWahl",delegate{FarbeDialog("Tinte");});
        AktionAn("Mitte",delegate{Combo("Position").SelectedIndex=5;});
        Ziehen();
    }
    Galerie GalerieWerte(){
        var g=new Galerie{Art=Nr("Wand"),Route=Nr("Route"),Sekunden=Wert("Zyklus"),Staerke=Wert("Tiefe"),Weich=Haken("Unscharf"),
          Rahmen=Nr("Rahmen"),Untergrund=Nr("Grund"),Breite=Wert("Dicke"),Radius=Wert("Rund"),Schatten=Wert("Schatten"),
          Deckkraft=Wert("Kraft"),Farbe=Eing("Grundton").Text,Farbwahl=Nr("Palette"),Pause=Nr("Verlauf"),Doppel=Haken("Dubletten"),
          Qualitaet=Haken("Gut"),Aufloesung=Haken("Pixel"),Vollwahl=Haken("Beste"),Ausgleich=Haken("Balance")};
        g.Pruefen();return g;
    }
    void GalerieZeigen(Stil s){
        var g=s.Galerie;
        Combo("Wand").SelectedIndex=g.Art;Combo("Route").SelectedIndex=g.Route;
        ZahlSetzen("Zyklus",g.Sekunden);ZahlSetzen("Tiefe",g.Staerke);Setz("Unscharf",g.Weich);
        Combo("Rahmen").SelectedIndex=g.Rahmen;Combo("Grund").SelectedIndex=g.Untergrund;
        ZahlSetzen("Dicke",g.Breite);ZahlSetzen("Rund",g.Radius);ZahlSetzen("Schatten",g.Schatten);ZahlSetzen("Kraft",g.Deckkraft);
        Eing("Grundton").Text=g.Farbe;Combo("Palette").SelectedIndex=g.Farbwahl;Combo("Verlauf").SelectedIndex=g.Pause;
        Setz("Dubletten",g.Doppel);Setz("Gut",g.Qualitaet);Setz("Pixel",g.Aufloesung);Setz("Beste",g.Vollwahl);Setz("Balance",g.Ausgleich);
        Setz("Kopien",s.Film.Cache);Setz("SucheNeu",s.Film.Nachladen);
        texte=Beschriftung.Aus(s);SchriftAnzeigen();
    }
    void Deko(object sender,EventArgs args){
        if(setze||block)return;
        Individuell();Hinweise();
        if(buehne!=null)buehne.Optik(GalerieWerte());
    }
    void GalerieStart(){
        Listen("Wand",new[]{"Klassische Collage","Infinity Photo Wall","Cinematic Gallery"});
        Listen("Route",Galerie.Routen);Listen("Rahmen",Galerie.Rahmenarten);Listen("Grund",Galerie.Gruende);
        Listen("Palette",Galerie.Farben);Listen("Verlauf",new[]{"Gesamte Sammlung einmal durchlaufen","25 Fotos","50 Fotos","100 Fotos","250 Fotos","500 Fotos"});
        foreach(string c in new[]{"Wand","Route","Verlauf"})Combo(c).SelectionChanged+=StilGeaendert;
        foreach(string c in new[]{"Rahmen","Grund"})Combo(c).SelectionChanged+=Deko;
        Combo("Palette").SelectionChanged+=delegate{if(!setze){Setz("Farbe",Nr("Palette")!=0);StilGeaendert(null,EventArgs.Empty);}};
        F<CheckBox>("Farbe").Click+=delegate{if(!Haken("Farbe"))Combo("Palette").SelectedIndex=0;else if(Nr("Palette")==0)Combo("Palette").SelectedIndex=1;};
        F<Slider>("Zyklus").ValueChanged+=StilGeaendert;
        F<CheckBox>("Unscharf").Click+=Deko;
        foreach(string c in new[]{"Dicke","Kraft","Schatten","Rund","Tiefe"})F<Slider>(c).ValueChanged+=Deko;
        foreach(string c in new[]{"Dubletten","Gut","Pixel","Beste","Balance"})F<CheckBox>(c).Click+=StilGeaendert;
        Eing("Grundton").TextChanged+=Deko;AktionAn("GrundWahl",delegate{FarbeDialog("Grundton");});
        var container=F<System.Windows.Controls.Primitives.UniformGrid>("Demos");
        for(int i=0;i<3;i++){
            int route=new[]{1,3,5}[i];
            var flaeche=new Canvas{Width=108,Height=46,ClipToBounds=true,Background=Farbe("#132D38")};
            var wand=new Canvas{Width=182,Height=86};flaeche.Children.Add(wand);
            var farben=new[]{"#DE985D","#88CFC7","#426E81","#E0C499","#407C76","#97AFBB"};
            for(int a=0;a<5;a++)for(int j=0;j<3;j++){
                var k=new Border{Width=34,Height=26,Background=Farbe(farben[(a+j*3)%6]),CornerRadius=new CornerRadius(2)};
                Canvas.SetLeft(k,36*a);Canvas.SetTop(k,j*28);wand.Children.Add(k);
            }
            Func<double,double,DoubleAnimation> film=(a,b)=>new DoubleAnimation(a,b,TimeSpan.FromSeconds(4.5)){AutoReverse=true,RepeatBehavior=RepeatBehavior.Forever,AccelerationRatio=.35,DecelerationRatio=.35};
            if(route==5){
                var zoom=new ScaleTransform(1,1,60,23);wand.RenderTransform=zoom;
                zoom.BeginAnimation(ScaleTransform.ScaleXProperty,film(1,1.9));zoom.BeginAnimation(ScaleTransform.ScaleYProperty,film(1,1.9));
            }else{
                var schub=new TranslateTransform();wand.RenderTransform=schub;
                schub.BeginAnimation(TranslateTransform.XProperty,film(-57,0));
                if(route==3)schub.BeginAnimation(TranslateTransform.YProperty,film(-36,0));
            }
            var st=new StackPanel();st.Children.Add(flaeche);
            st.Children.Add(new TextBlock{Text=Galerie.Routen[route],HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,5,0,0),FontSize=12});
            var btn=new Button{Name="RouteDemo"+route,Content=st,Padding=new Thickness(3),Margin=new Thickness(2),ToolTip="Fotowand mit dieser Route aktivieren"};
            btn.Click+=delegate{Combo("Wand").SelectedIndex=1;Combo("Route").SelectedIndex=route;};container.Children.Add(btn);
        }
    }
    Speicherplan SpeicherWerte(){return new Speicherplan{Index=Haken("Index"),Merkmale=Haken("Daten"),Grenze=grenzen[Nr("Grenze")]};}
    void SpeicherStand(Speicherplan p){
        Setz("Index",p.Index);Setz("Daten",p.Merkmale);
        int n=Array.IndexOf(grenzen,p.Grenze);Combo("Grenze").SelectedIndex=n<0?3:n;
    }
    async void Messen(bool loeschen){
        if(loeschen&&MessageBox.Show(fenster,"Den lokalen Index, Bildmerkmale und Vorschaukopien entfernen? Deine Originale und Profile bleiben erhalten.","Zwischenspeicher leeren",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        var meldung=F<TextBlock>("Belegung");meldung.Text="Größe wird ermittelt …";
        long bytes=await System.Threading.Tasks.Task.Run(()=>Quelle.Groesse(Path.GetDirectoryName(Optionen.Datei),loeschen));
        await meldung.Dispatcher.InvokeAsync(new Action(delegate{meldung.Text=bytes<0?"Speicher konnte nicht vollständig gelesen oder geleert werden.":"Belegt   "+(bytes/1048576.0).ToString("N2")+" MB";}));
    }
    void SpeicherStart(Optionen o){
        Listen("Grenze",grenzen.Select(g=>g+" MB").ToArray());SpeicherStand(o.Speicher);
        AktionAn("Messen",delegate{Messen(false);});AktionAn("LeerenCache",delegate{Messen(true);});
        foreach(string c in new[]{"Index","Daten"})F<CheckBox>(c).Click+=delegate{Aenderung();};
        Combo("Grenze").SelectionChanged+=delegate{if(!setze)Aenderung();};
        F<CheckBox>("SucheNeu").Click+=delegate{Setz("Nachladen",Haken("SucheNeu"));StilGeaendert(null,EventArgs.Empty);};
        F<CheckBox>("Kopien").Click+=delegate{Setz("Cache",Haken("Kopien"));StilGeaendert(null,EventArgs.Empty);};
        F<CheckBox>("Nachladen").Click+=delegate{Setz("SucheNeu",Haken("Nachladen"));};
        F<CheckBox>("Cache").Click+=delegate{Setz("Kopien",Haken("Cache"));};
    }
    void MonitorZeigen(){
        schirmBlock=true;
        Combo("Monitorart").SelectedIndex=schirme.Art;Setz("Getrennt",schirme.Trennen);
        int nr=Nr("Bildschirm")+1;
        var a=schirme.Liste.FirstOrDefault(e=>e.Nummer==nr);
        Listen("Eigenstil",new[]{"Wie im Hauptfenster"}.Concat(vorlagen.Concat(eigene).Select(p=>p.Name)).ToArray());
        if(a!=null&&!String.IsNullOrEmpty(a.Profil))Combo("Eigenstil").SelectedItem=a.Profil;
        Eing("QuelleMonitor").Text=a==null?"":a.Pfad;
        Eing("QuelleMonitor").IsEnabled=Combo("Eigenstil").IsEnabled=schirme.Art==4;
        var daten=a??new Anzeige();Setz("SchirmLeer",daten.Ausblenden);Setz("SchirmText",daten.EigenerText);
        Eing("SchirmZeile1").Text=daten.Uhr;Eing("SchirmZeile2").Text=daten.Titel;
        ZahlSetzen("SchirmX",daten.X);ZahlSetzen("SchirmY",daten.Y);PultZahlen();
        MonitorTextFelder();
        F<CheckBox>("Getrennt").IsEnabled=schirme.Art!=1&&schirme.Art!=2;
        schirmBlock=false;
    }
    void MonitorTextFelder(){
        F<CheckBox>("SchirmText").IsEnabled=!Haken("SchirmLeer");
        foreach(string feld in new[]{"SchirmZeile1","SchirmZeile2","SchirmX","SchirmY"})
            F<Control>(feld).IsEnabled=Haken("SchirmText")&&!Haken("SchirmLeer");
    }
    void MonitorVorschauForm(Buehne bild,Grid host){
        var anzeige=F<TextBlock>("VorschauMonitor");
        anzeige.Visibility=Sicht(monitorVorschau);
        if(!monitorVorschau)return;

        int nr=Nr("Bildschirm")+1;
        R flaeche;
        bool verbunden=bildschirme.TryGetValue(nr,out flaeche);
        string beschreibung=nr==1?"1 · Hauptbildschirm":"Bildschirm "+nr;
        anzeige.Text=beschreibung+(verbunden?" · "+flaeche.Width+" × "+flaeche.Height:" · offline");
        if(!verbunden||host.ActualWidth<=0||host.ActualHeight<=0)return;

        double format=flaeche.Width/(double)flaeche.Height;
        bild.Width=Math.Min(host.ActualWidth,host.ActualHeight*format);
        bild.Height=bild.Width/format;
        bild.HorizontalAlignment=HorizontalAlignment.Center;bild.VerticalAlignment=VerticalAlignment.Center;
    }
    void MonitorTextVorschau(){
        if(!monitorVorschau||buehne==null)return;
        var optionen=vorherAnsicht?ursprung:Werte();
        buehne.Beschriften(Schirmplan.Aus(optionen,Nr("Bildschirm")+1,null).Schrift);
    }
    bool MonitorVergleichBeenden(){
        if(!vorherAnsicht)return false;
        vorherAnsicht=false;F<Button>("Vergleich").Content="Vorher";
        return true;
    }
    void MonitorNeu(object sender,EventArgs args){
        if(schirmBlock||setze)return;
        int nr=Nr("Bildschirm")+1;
        var a=schirme.Liste.FirstOrDefault(e=>e.Nummer==nr);
        if(a==null){a=new Anzeige{Nummer=nr};schirme.Liste.Add(a);}
        a.EigenerText=Haken("SchirmText");a.Ausblenden=Haken("SchirmLeer");a.X=Wert("SchirmX");a.Y=Wert("SchirmY");
        a.Uhr=Eing("SchirmZeile1").Text;a.Titel=Eing("SchirmZeile2").Text;PultZahlen();MonitorTextFelder();
        a.Profil=Nr("Eigenstil")>0?(string)Combo("Eigenstil").SelectedItem:"";a.Pfad=Eing("QuelleMonitor").Text.Trim().Trim('"');
        bool vergleichBeendet=MonitorVergleichBeenden();
        MonitorTextVorschau();
        if(vergleichBeendet||sender==Combo("Eigenstil")||sender==Eing("QuelleMonitor"))Aenderung();
    }
    void MonitorAuswahl(){
        schirmBlock=true;
        var auswahl=Combo("Bildschirm");
        var flaechen=monitorFlaechen();
        bildschirme=Enumerable.Range(0,flaechen.Length).ToDictionary(i=>Schirmplan.Nummer(i,flaechen.Length),i=>flaechen[i]);
        int index=Nr("Bildschirm"),aktiv=bildschirme.Count;
        int n=Math.Max(aktiv,schirme.Liste.Select(e=>Math.Min(e.Nummer,32)).DefaultIfEmpty().Max());
        auswahl.ItemsSource=Enumerable.Range(1,Math.Max(2,n)).Select(i=>
            i==1?"1  ·  Hauptbildschirm":i+"  ·  Bildschirm "+i+(i>aktiv?"  (offline)":"")).ToArray();
        auswahl.SelectedIndex=Math.Min(index,auswahl.Items.Count-1);
        schirmBlock=false;
    }
    void MonitorStart(Optionen o){
        schirme=o.Monitore.Kopie();
        Listen("Monitorart",Schirmplan.Arten);
        MonitorAuswahl();
        MonitorZeigen();
        Combo("Monitorart").SelectionChanged+=delegate{
            if(schirmBlock)return;
            schirme.Art=Nr("Monitorart");MonitorZeigen();MonitorVergleichBeenden();MonitorTextVorschau();Aenderung();
        };
        Combo("Bildschirm").SelectionChanged+=delegate{
            if(schirmBlock)return;
            MonitorZeigen();
            if(monitorVorschau)Vorschau();
        };
        AktionAn("MonitoreIdentifizieren",delegate{
            var vorher=bildschirme;
            MonitorAuswahl();MonitorZeigen();
            if(!vorher.OrderBy(x=>x.Key).SequenceEqual(bildschirme.OrderBy(x=>x.Key)))Vorschau();
            monitorNummern.Anzeigen(fenster,bildschirme);
        });
        fenster.IsVisibleChanged+=delegate{if(!fenster.IsVisible)monitorNummern.Schliessen();};
        fenster.Closed+=delegate{monitorNummern.Schliessen();};
        F<CheckBox>("Getrennt").Click+=delegate{schirme.Trennen=Haken("Getrennt");};
        Combo("Eigenstil").SelectionChanged+=MonitorNeu;Eing("QuelleMonitor").TextChanged+=MonitorNeu;
        F<CheckBox>("SchirmText").Click+=MonitorNeu;F<CheckBox>("SchirmLeer").Click+=MonitorNeu;
        Eing("SchirmZeile1").TextChanged+=MonitorNeu;Eing("SchirmZeile2").TextChanged+=MonitorNeu;
        F<Slider>("SchirmX").ValueChanged+=MonitorNeu;F<Slider>("SchirmY").ValueChanged+=MonitorNeu;
    }
    void NeuZurueck(int j,Optionen alt){
        var g=alt.Galerie;
        if(j==8){texte=new Beschriftung();SchriftAnzeigen();TextLive();return;}
        if(j==9){g.Art=0;g.Route=0;g.Sekunden=60;g.Staerke=0;g.Weich=true;}
        if(j==10){g.Rahmen=g.Untergrund=0;g.Breite=9;g.Radius=10;g.Schatten=48;g.Deckkraft=100;g.Farbe="#19232D";}
        if(j==11){g.Farbwahl=1;g.Pause=0;g.Ausgleich=false;g.Doppel=g.Aufloesung=g.Vollwahl=g.Qualitaet=true;alt.Film.Farbe=true;}
        if(j==12){SpeicherStand(new Speicherplan());alt.Film.Cache=false;alt.Film.Nachladen=true;}
        if(j>=15){
            var n=new Drehbuch();var d=alt.Regisseur;
            if(j==15){d.Reihe=n.Reihe;d.Maske=15;d.Sekunden=n.Sekunden;d.Aktiv=true;d.Mischen=false;}
            if(j==16){d.Effekte=n.Effekte;d.Tempo=n.Tempo;d.Hoehe=n.Hoehe;d.Kurve=n.Kurve;d.Anzahl=n.Anzahl;d.Anlauf=n.Anlauf;d.Winkel=n.Winkel;}
            if(j==17){d.Grenze=false;d.Beschnitt=35;d.RAM=n.RAM;d.Voraus=n.Voraus;d.Horizont=d.Hochformat=d.Panorama=d.Adaptiv=d.ICC=true;}
            if(j==18){var z=texte.Teil(teil);z.Glas=z.Kontrast=z.Verlauf=z.Automatisch=false;z.Zeilen=115;z.Kontur=z.Leuchten=z.Laufweite=z.Winkel=z.Animation=0;z.Endfarbe="#E1B87D";texte.Fotodatum=false;TypZeigen();TextLive();return;}
            if(j==19){FilmZeigen09(new Kinoprogramm());Aenderung();return;}
        }
        if(j==14){
            schirme=new Schirme();MonitorAuswahl();MonitorZeigen();MonitorVergleichBeenden();Vorschau();return;
        }
        Anzeigen(alt);StilGeaendert(null,EventArgs.Empty);
    }
    void Bereich(int i){
        F<TextBlock>("Bereich").Text=AutomationProperties.GetName(F<RadioButton>("Tab"+i));
        if(i==12)Messen(false);
        bool monitorTab=i==14;
        if(monitorTab){MonitorAuswahl();MonitorZeigen();}
        if(monitorVorschau!=monitorTab){monitorVorschau=monitorTab;Vorschau();}
    }
    sealed class Stand094 {internal string Xml,Quelle,Vergleich;}
    readonly List<Stand094> rueck=new List<Stand094>(),vor=new List<Stand094>();
    Stand094 aktuell;
    readonly XmlSerializer xml=new XmlSerializer(typeof(Optionen));
    Stand094 Zustand(){
        using(var s=new StringWriter()){
            xml.Serialize(s,Werte());
            return new Stand094{Xml=s.ToString(),Quelle=quelle094,Vergleich=vergleich094};
        }
    }
    void Protokoll(){
        if(setze||block||PlanLeer||KinoLeer||fenster==null)return;
        var wert=Zustand();
        if(aktuell==null||aktuell.Xml!=wert.Xml||aktuell.Quelle!=wert.Quelle||aktuell.Vergleich!=wert.Vergleich){
            if(aktuell!=null&&F<TextBlock>("Fuss").Text.StartsWith("Einstellungen gespeichert."))F<TextBlock>("Fuss").Text=VorschauHinweis092();
            if(aktuell!=null&&F<TextBlock>("ProfilInfo").Text=="Änderungen gespeichert.")Nachricht("Mit „Speichern“ übernimmst du alle Änderungen dauerhaft.");
            if(aktuell!=null){rueck.Add(aktuell);if(rueck.Count>50)rueck.RemoveAt(0);vor.Clear();}
            aktuell=wert;
        }
        F<Button>("ZurueckSchritt").IsEnabled=rueck.Count>0;
        F<Button>("Wieder").IsEnabled=vor.Count>0;
    }
    void Komplett(Optionen o){
        o.Pruefen();
        setze=true;
        ordner.Items.Clear();foreach(var path in o.Ordner)ordner.Items.Add(path);
        F<ListBox>("Ausnahmen").Items.Clear();foreach(var path in o.Ignoriert)F<ListBox>("Ausnahmen").Items.Add(path);
        anteile.Clear();foreach(var q in o.Regeln)anteile[q.Pfad]=Galerie.Max(q.Anteil,1,100);
        Setz("Unterordner",o.Unterordner);Setz("Messung",o.Messung);
        Setz("Einfach",o.Einfach);SpeicherStand(o.Speicher);
        eigene=o.Eigene.Select(p=>p.Kopie<Stil>(p.Name)).ToList();
        schirme=o.Monitore.Kopie();MonitorAuswahl();MonitorZeigen();
        Anzeigen(o);Auswahl(o.Name,o.Name);Thema();FavoritenLaden091(o);Suchen();Aenderung();
    }
    void Schritt(bool zurueck){
        Protokoll();var quelle=zurueck?rueck:vor;var ziel=zurueck?vor:rueck;
        if(quelle.Count==0)return;
        ziel.Add(aktuell);aktuell=quelle.Last();quelle.RemoveAt(quelle.Count-1);
        using(var s=new StringReader(aktuell.Xml))Komplett((Optionen)xml.Deserialize(s));
        quelle094=aktuell.Quelle;vergleich094=aktuell.Vergleich;
        aktuell=Zustand();Protokoll();if(kompakt)KurzLaden092();
    }
    void Konfiguration(bool laden){
        var status=F<TextBlock>("Transfer");
        try{
            if(!laden){
                if(!PlanOK())return;
                var dlg=new SaveFileDialog{Title="Konfiguration mit Ordnern und Text exportieren",FileName="Lichtspielhaus-0.9.4.xml",Filter="Konfiguration (*.xml)|*.xml"};
                if(dlg.ShowDialog(fenster)==true){Exportziel094(dlg.FileName);Werte().Speichern(dlg.FileName);status.Text="Konfiguration exportiert.";}
            }else{
                var dlg=new OpenFileDialog{Title="Konfiguration mit Ordnerpfaden laden",Filter="Konfiguration (*.xml)|*.xml"};
                if(dlg.ShowDialog(fenster)!=true)return;
                using(var r=XmlReader.Create(dlg.FileName,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=4194304})){
                    var pruefung=(Optionen)xml.Deserialize(r);
                    if(pruefung.Ordner.Count>0&&MessageBox.Show(fenster,"Die Vorschau öffnet die enthaltenen Fotoordner, eventuell auch Netzwerkpfade. Diese Konfiguration laden?","Import",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
                }
                var geladen=Profilablage094.Vorbereiten(Optionen.Lesen(dlg.FileName));
                if(geladen.Lesefehler)throw new InvalidDataException("Diese Konfiguration ist nicht lesbar.");
                if(eigene.Count>0&&MessageBox.Show(fenster,"Diese Konfiguration ersetzt auch deine Liste mit "+eigene.Count+" eigenen Profilen. Für einzelne Profile oder eine ZIP-Sicherung nutze „Profile › Importieren“. Die gesamte Konfiguration laden?","Konfiguration ersetzen",MessageBoxButton.YesNo,MessageBoxImage.Question,MessageBoxResult.No)!=MessageBoxResult.Yes)return;
                Protokoll();Komplett(geladen);Profilbasis094();status.Text="Geladen. Mit Speichern dauerhaft übernehmen.";
            }
        }catch(Exception e){status.Text="Konfiguration konnte nicht übernommen werden. "+e.Message;}
    }
    void VerlaufStart(){
        ursprung=Werte();Protokoll();
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(460)};
        timer.Tick+=delegate{if(fenster.IsVisible&&Mouse.LeftButton!=MouseButtonState.Pressed)Protokoll();};
        fenster.Closed+=delegate{timer.Stop();};timer.Start();
    }
    void Werkstatt(Optionen o){
        setze=true;PultStart();SchriftStart();GalerieStart();SpeicherStart(o);MonitorStart(o);FilmStart09();
        Setz("Einfach",o.Einfach);
        Eing("Suche").TextChanged+=delegate{Suchen();};
        F<CheckBox>("Einfach").Click+=delegate{if(Haken("Einfach")&&!Basis091(Reiter))F<RadioButton>("Tab0").IsChecked=true;Suchen();};
        AktionAn("Sichern",delegate{Konfiguration(false);});
        AktionAn("Lesen",delegate{Konfiguration(true);});
        AktionAn("Vergleich",delegate{
            vorherAnsicht=!vorherAnsicht;F<Button>("Vergleich").Content=vorherAnsicht?"Jetzt":"Vorher";Vorschau();
        });
        AktionAn("ZurueckSchritt",delegate{Schritt(true);});
        AktionAn("Wieder",delegate{Schritt(false);});
        fenster.Loaded+=delegate{Suchen();};
        setze=false;
    }
 }
}
