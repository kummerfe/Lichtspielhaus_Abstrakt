using System;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using Forms=System.Windows.Forms;

namespace Lichtspielhaus {
 internal partial class Einstellungen {
    readonly CheckBox[] kam=new CheckBox[7],eff=new CheckBox[6];
    readonly Slider[] laenge=new Slider[6];
    readonly Dictionary<string,int> anteile=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
    bool sperreOrdner;
    bool Kino {get{return Combo("Modus").SelectedIndex==5;}}
    bool KinoLeer {get{return !kino09.Aktiv&&Kino&&(!kam.Any(k=>k.IsChecked==true)||!eff.Any(k=>k.IsChecked==true));}}
    int Reiter {get{return Enumerable.Range(0,Seitenzahl).FirstOrDefault(i=>F<RadioButton>("Tab"+i).IsChecked==true);}}
    int Maske(CheckBox[] auswahl){
        int n=0;for(int i=0;i<auswahl.Length;i++)if(auswahl[i].IsChecked==true)n|=1<<i;return n;
    }
    void KinoSicht(int index){
        bool blockiert=BrauchtKino091(index)&&!Kino;
        F<Border>("UmstiegKino").Visibility=blockiert?Visibility.Visible:Visibility.Collapsed;
        for(int i=5;i<=17;i++)if(i!=8&&(i<=12||i>=16))F<StackPanel>("Seite"+i).Visibility=i==index&&!blockiert?Visibility.Visible:Visibility.Collapsed;
        F<Button>("Standard").IsEnabled=!blockiert&&index!=2&&index!=13&&index!=20&&(index<3||index>4||ProModus);
    }
    bool KinoOK(){
        if(!KinoLeer)return true;
        F<RadioButton>(Maske(kam)==0?"Tab5":"Tab6").IsChecked=true;return false;
    }
    void FilmStatus(){
        KinoSicht(Reiter);
        F<Button>("ZuEffekten").Visibility=Kino?Visibility.Visible:Visibility.Collapsed;
        if(Kino)Combo("Effekt").Visibility=Visibility.Collapsed;
        F<TextBlock>("UebergangsText").Text=Kino?"Dauer des einzelnen Fotowechsels":"Übergangsdauer";
        string text=Maske(eff)==0?"Wähle mindestens einen Übergang aus.":!Haken("Vollbilder")?
            "Aktiviere unter „Darstellung“ die Vollbilder, damit diese Effekte automatisch laufen.":
            "Jeder Effekt hat eine eigene Dauer. Mit ▶ testest du beide Richtungen. Ohne Zufall gilt die Reihenfolge von oben nach unten.";
        F<TextBlock>("EffektInfo").Text=text;
        if(KinoLeer)F<TextBlock>("Fuss").Text=Maske(kam)==0?"Bitte eine Kamerafahrt auswählen.":"Bitte einen Übergang auswählen.";
        F<TextBlock>("Fuss").Foreground=Farbe(KinoLeer||PlanLeer?"#B74D30":Haken("Dunkel")?"#B7CBD5":"#506574");
        if(Haken("Dunkel"))F<TextBlock>("LayoutInfo").Foreground=Farbe("#ACE5D7");
        OrdnerListe();
    }
    bool Direkt(object quelle){
        if(!Kino||kino09.Aktiv||buehne==null||PlanLeer||KinoLeer||verzoegerung.IsEnabled)return false;
        bool schnell=quelle is Slider&&quelle!=F<Slider>("Formzeit")||quelle==Combo("Tempo")||quelle==Combo("Bildrate")||
            quelle==Combo("Einpassen")||quelle==F<CheckBox>("Automatik")||quelle==F<CheckBox>("Zufall")||
            quelle==F<CheckBox>("Motive")||kam.Contains(quelle)||eff.Contains(quelle);
        if(!schnell||!buehne.Live(Werte()))return false;
        Aktivieren();F<Button>("Weiter").IsEnabled=true;return true;
    }
    Filmstil FilmWerte(){
        return new Filmstil{Gesichter=Haken("Gesichter"),Motive=Haken("Motive"),Trennen=Haken("Trennen"),
            Historie=Haken("Historie"),Farbe=Haken("Farbe"),Nachladen=Haken("Nachladen"),Cache=Haken("Cache"),
            Automatik=Haken("Automatik"),Zufall=Haken("Zufall"),Fahrten=Maske(kam),Effekte=Maske(eff),
            Zeiten=laenge.Select(x=>(int)Math.Round(x.Value)).ToArray()};
    }
    void FilmZeigen(Filmstil f){
        F<CheckBox>("Automatik").IsChecked=f.Automatik;F<CheckBox>("Zufall").IsChecked=f.Zufall;
        F<CheckBox>("Gesichter").IsChecked=f.Gesichter;F<CheckBox>("Motive").IsChecked=f.Motive;
        F<CheckBox>("Trennen").IsChecked=f.Trennen;F<CheckBox>("Historie").IsChecked=f.Historie;
        F<CheckBox>("Farbe").IsChecked=f.Farbe;F<CheckBox>("Nachladen").IsChecked=f.Nachladen;
        F<CheckBox>("Cache").IsChecked=f.Cache;
        for(int i=0;i<7;i++)kam[i].IsChecked=(f.Fahrten&(1<<i))!=0;
        for(int i=0;i<6;i++){eff[i].IsChecked=(f.Effekte&(1<<i))!=0;laenge[i].Value=f.Zeiten[i];}
    }
    void Zeile(bool kamera,int i){
        var namen=kamera?Filmstil.Kameras:Filmstil.Namen;
        var zeile=new Grid{Height=kamera?38:49};
        foreach(double b in new[]{kamera?171.0:195.0,0.0,63.0})
            zeile.ColumnDefinitions.Add(new ColumnDefinition{Width=b==0?new GridLength(1,GridUnitType.Star):new GridLength(b)});
        var c=new CheckBox{Content=namen[i],VerticalAlignment=VerticalAlignment.Center};
        zeile.Children.Add(c);c.Click+=StilGeaendert;
        c.Name=(kamera?"Fahrt":"Effekt")+i;fenster.RegisterName(c.Name,c);
        if(kamera){
            kam[i]=c;
            var t=new TextBlock{VerticalAlignment=VerticalAlignment.Center,FontSize=12,
                Text=new[]{"Ruhig ans Motiv heranfahren","Vom Detail zur Übersicht","Waagrechter Schwenk","Schräg durchs Bild","Elliptische Bahn","Sanft wechselnde Richtung","Zum Motiv oder zur Gruppe"}[i]};
            t.SetResourceReference(TextBlock.ForegroundProperty,"LSDetail");Grid.SetColumn(t,1);zeile.Children.Add(t);
        }else{
            eff[i]=c;
            var t=new TextBlock{Width=48,HorizontalAlignment=HorizontalAlignment.Right,TextAlignment=TextAlignment.Right,VerticalAlignment=VerticalAlignment.Center,FontSize=13};
            var s=laenge[i]=new Slider{Minimum=5,Maximum=80,Margin=new Thickness(0,0,57,0),VerticalAlignment=VerticalAlignment.Center};
            AutomationProperties.SetName(s,"Dauer "+namen[i]);
            s.ValueChanged+=delegate{t.Text=(s.Value*.1).ToString("F1",CultureInfo.GetCultureInfo("de-AT"))+" s";};
            s.ValueChanged+=StilGeaendert;Grid.SetColumn(s,1);Grid.SetColumn(t,1);zeile.Children.Add(s);zeile.Children.Add(t);
        }
        var play=new Button{Content="▶",Padding=new Thickness(6,4,6,4),Margin=new Thickness(9,0,0,0),
            VerticalAlignment=VerticalAlignment.Center,ToolTip=namen[i]+" abspielen",FontSize=12};
        AutomationProperties.SetName(play,namen[i]+" testen");
        play.Click+=delegate{
            if(buehne!=null&&buehne.Vorfuehren(kamera,i,Werte()))return;
            F<TextBlock>("Fuss").Text="Bitte warte, bis die Vorschau Fotos zeigt.";
        };
        Grid.SetColumn(play,2);zeile.Children.Add(play);
        F<StackPanel>(kamera?"Fahrten":"Uebergaenge").Children.Add(zeile);
    }
    List<QuelleRegel> OrdnerRegeln(){
        if(anteile.Count==0)return new List<QuelleRegel>();
        return ordner.Items.Cast<string>().Select(p=>new QuelleRegel{Pfad=p,Anteil=anteile.ContainsKey(p)?anteile[p]:1}).ToList();
    }
    void Zahl(){
        var liste=OrdnerRegeln();
        F<TextBlock>("Prozent").Text=ordner.Items.Count==0?"":(liste.Count==0?100.0/ordner.Items.Count:
            (Combo("Gewicht").SelectedIndex+1)*100.0/liste.Sum(x=>x.Anteil)).ToString("0.#",CultureInfo.GetCultureInfo("de-AT"))+" %";
    }
    void OrdnerListe(){
        var cb=Combo("GewichtOrdner");var alt=(string)cb.SelectedItem;
        sperreOrdner=true;cb.ItemsSource=ordner.Items.Cast<string>().ToArray();cb.SelectedItem=alt;
        if(cb.SelectedIndex<0&&cb.Items.Count>0)cb.SelectedIndex=0;
        sperreOrdner=false;GewichtZeigen();
    }
    void GewichtZeigen(){
        if(sperreOrdner)return;sperreOrdner=true;
        var p=(string)Combo("GewichtOrdner").SelectedItem;
        Combo("Gewicht").IsEnabled=p!=null;
        Combo("Gewicht").SelectedIndex=p==null?-1:anteile.ContainsKey(p)?anteile[p]-1:0;
        sperreOrdner=false;Zahl();
    }
    void FilmEinrichten(Optionen o){
        for(int i=0;i<7;i++)Zeile(true,i);
        for(int i=0;i<6;i++)Zeile(false,i);
        foreach(var name in new[]{"Gesichter","Motive","Historie","Trennen","Farbe","Nachladen","Cache","Automatik","Zufall"})
            F<CheckBox>(name).Click+=StilGeaendert;
        F<CheckBox>("Dunkel").IsChecked=true;F<CheckBox>("Messung").IsChecked=o.Messung;
        F<Button>("KinoAn").Click+=delegate{Combo("Modus").SelectedIndex=5;};
        F<Button>("ZuEffekten").Click+=delegate{F<RadioButton>("Tab6").IsChecked=true;};
        Combo("Gewicht").ItemsSource=Enumerable.Range(1,100).ToArray();
        foreach(var q in o.Regeln)anteile[q.Pfad]=Math.Max(1,Math.Min(100,q.Anteil));
        var liste=F<ListBox>("Ausnahmen");foreach(string pfad in o.Ignoriert)liste.Items.Add(pfad);
        Combo("GewichtOrdner").SelectionChanged+=delegate{GewichtZeigen();};
        Combo("Gewicht").SelectionChanged+=delegate{
            if(sperreOrdner||Combo("Gewicht").SelectedIndex<0)return;
            var p=(string)Combo("GewichtOrdner").SelectedItem;
            if(p!=null){anteile[p]=Combo("Gewicht").SelectedIndex+1;Zahl();Aenderung();}
        };
        F<Button>("Ausnehmen").Click+=delegate{
            using(var dlg=new Forms.FolderBrowserDialog{Description="Diesen Ordner und seine Unterordner ausschließen",ShowNewFolderButton=false}){
                if(dlg.ShowDialog(new Besitzer(fenster))==Forms.DialogResult.OK&&!liste.Items.Contains(dlg.SelectedPath)){
                    liste.Items.Add(dlg.SelectedPath);Aenderung();
                }
            }
        };
        F<Button>("Zulassen").Click+=delegate{if(liste.SelectedIndex>=0){liste.Items.RemoveAt(liste.SelectedIndex);Aenderung();}};
    }
 }
}
