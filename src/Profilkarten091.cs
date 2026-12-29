using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Lichtspielhaus {
 // Editorial descriptions and ratings. The effects and weights below always
 // come from the playback configuration, also for imported and edited styles.
 internal sealed class Profilportraet {
    internal readonly string Beschreibung,Eignung;
    internal readonly int Bewegung,Vielfalt,Leistung;
    Profilportraet(string text,string fuer,int bewegung,int vielfalt,int leistung){
        Beschreibung=text;Eignung=fuer;Bewegung=bewegung;Vielfalt=vielfalt;Leistung=leistung;
    }
    static readonly Dictionary<string,Profilportraet> texte=new Dictionary<string,Profilportraet>{
        {"Living Collage",new Profilportraet("Drei bis sieben Fotos teilen sich den Bildschirm. Die Kanten wandern, während einzelne Motive wechseln und sich zum Vollbild öffnen.","Für Familienalben und bunte Bildserien.",3,4,2)},
        {"Windows Classic",new Profilportraet("Ein Foto nimmt den ganzen Bildschirm ein und zieht sich in eine Collage zurück. Uhrzeit und Datum begleiten den Wechsel.","Für den klassischen Bildschirmschoner am Schreibtisch.",2,3,1)},
        {"Cinematic",new Profilportraet("Eine langsame Kamerafahrt führt vom Einzelbild in eine kleine Collage. Lange Übergänge geben jedem Motiv Zeit.","Für Panoramen und ruhige Reisebilder.",2,3,2)},
        {"Gallery",new Profilportraet("Jedes Foto steht für sich. Die ganze Aufnahme bleibt sichtbar, bis das nächste Bild sanft eingeblendet wird.","Für Hochformate und sorgfältig komponierte Aufnahmen.",1,1,1)},
        {"Dynamic",new Profilportraet("Eine lebhafte Collage mit bis zu neun Fotos verändert alle drei Sekunden ihre Besetzung. Zoom und Schwenk sind besonders kräftig.","Für Sport, Feste und schnelle Bildfolgen.",5,5,3)},
        {"Ambient",new Profilportraet("Zwei bis vier Fotos liegen ohne Zwischenraum nebeneinander. Die Kanten bewegen sich nur wenig und die Collage bleibt im Bild.","Für eine dezente Präsentation im Wohnraum.",1,2,2)},
        {"Living Collage Pro",new Profilportraet("Fotos, Layouts und Vollbilder wechseln in getrennten Zeitfenstern. So kann ein Foto beim Umbau der Collage im Blick bleiben.","Für lange Vorführungen mit wechselnden Bildformaten.",3,4,3)},
        {"Cinematic Pro",new Profilportraet("Die Kamera folgt dem Bildmotiv. Unterschiedliche Fahrten und Übergänge verbinden neu angeordnete Collagen mit einzelnen Vollbildern.","Für Porträts und große Motive mit vielen Details.",3,5,3)},
        {"Infinity Mosaic",new Profilportraet("Die Kamera zieht sich aus einer kleinen Bildgruppe zurück, gibt ein großes Mosaik frei und taucht wieder in ein einzelnes Foto ein.","Für große Sammlungen mit vielen unterschiedlichen Farben.",4,3,5)},
        {"Living Architecture",new Profilportraet("Bildflächen teilen und öffnen sich im Rhythmus von Split & Reveal. Dazwischen zieht die Kamera über eine Fotowand.","Für Architektur, Fassaden und grafische Motive.",4,3,3)},
        {"Cinematic Memories",new Profilportraet("Sechs Szenenarten verbinden Collagen, Fotowände und Mosaike mit kleinen Geschichten. Ein sanfter Lichtschein rahmt die Bilder.","Für ein ganzes Fotoarchiv mit vielen Geschichten.",4,5,5)},
        {"Depth of Life",new Profilportraet("Räumliche Fahrten geben Vordergrund und Hintergrund eigene Bewegungen. Die Tiefenanalyse im Vollbild benötigt das optionale MiDaS-Modell.","Für Landschaften mit einem klaren Vordergrund.",3,3,5)},
        {"Hollywood",new Profilportraet("Einzelne Bilder entfalten sich aus Collagen. Lichtblitze, dunklere Ränder und das breite Kinoformat begleiten die Szenenwechsel.","Für dramatische Landschaften und Nachtaufnahmen.",4,4,4)},
        {"Luxury Lounge",new Profilportraet("Lange Vollbildmomente wechseln mit Fahrten über die Fotowand. Die Szenen gleiten mit einer weichen Überblendung ineinander.","Für Empfangsbereiche und ruhige Abende.",2,2,3)},
        {"Art Museum",new Profilportraet("Helle Rahmen trennen die Aufnahmen. Das fließende Raster öffnet sich zur Fotowand und führt schließlich zum Einzelbild.","Für Kunst, Design und kuratierte Fotoserien.",3,4,3)},
        {"Dreamscape",new Profilportraet("Schwebende Bildinseln wechseln mit Fotowänden und räumlichen Fahrten. Lichtkreise und Fokuswechsel lassen die Übergänge weich wirken.","Für Naturbilder, Abendlicht und verträumte Motive.",3,4,4)},
        {"Time Machine",new Profilportraet("Entfaltete Bilder und eine chronologische Fotogeschichte wechseln sich ab. Die Kamera folgt den vorhandenen Aufnahmedaten.","Für Jahresrückblicke und Familienchroniken mit Aufnahmedatum.",2,3,3)},
        {"Pure Photography",new Profilportraet("Das Foto bleibt vollständig im Blick. Zurückhaltende Fahrten und weiche Überblendungen lassen die Bildkomposition wirken.","Für Ausstellungen und Bildserien ohne Beschnitt.",1,1,2)},
        {"Infinity Gallery",new Profilportraet("Die Kamera wandert über eine fortlaufende Fotowand und wechselt die Richtung. Die einzelnen Bilder bleiben Teil der Wand.","Für große Bildbestände und breite Bildschirme.",3,3,3)},
        {"Floating Memories",new Profilportraet("Überlappende Fotos gleiten im freien Flug auf verschiedenen Tiefenebenen über ein weichgezeichnetes Hintergrundbild.","Für Urlaubserinnerungen und lebhafte Familienalben.",5,4,4)},
        {"Fine Art",new Profilportraet("Zwei bis vier vollständig sichtbare Fotos mit breiten Passepartouts stehen auf hellem Grund. Die Kamera bewegt sich behutsam.","Für Schwarz-Weiß-Fotografie und Kunstreproduktionen.",1,3,2)},
        {"Luxury Ambient",new Profilportraet("Eine langsam wandernde Fotowand verbindet leichte Schatten mit einem farbigen Lichtschein. Kein Einzelbild unterbricht die Fahrt.","Für stimmungsvolles Licht und lange, ruhige Vorführungen.",2,2,3)},
        {"Color Journey",new Profilportraet("Die Farbfolge verbindet Collagen und Fotowände. Abgerundete Rahmen stehen auf einem Hintergrund aus den Farbtönen der Fotos.","Für Blumen, Natur und intensive Farbkontraste.",3,4,3)},
        {"Photo Exhibition",new Profilportraet("Fotos im Sofortbildrahmen wechseln durch sieben Layouts. Ein bewegter Farbverlauf setzt die einzelnen Motive voneinander ab.","Für Reportagen und Erinnerungen an gemeinsame Erlebnisse.",3,4,3)},
        {"Cinematic Gallery",new Profilportraet("Bewegte Collagen gehen in räumliche Fotowände über. Ein Bild entfaltet sich zum Vollbild, bevor die Parallaxe wieder Tiefe ins Spiel bringt.","Für große, abwechslungsreiche Fotosammlungen.",3,5,3)}
    };
    internal static Profilportraet Fuer(Stil s){
        Profilportraet fest;
        if(String.IsNullOrWhiteSpace(s.Beschreibung)&&texte.TryGetValue(s.Name??"",out fest))return fest;
        bool kino=s.Kino09.Aktiv,wand=s.Modus==5&&s.Galerie.Art>0;
        var modus=kino?"Cinematic Memories":new[]{"Einzelbilder und Collagen","Einzelbilder","Collagen","Living Collage","Living Collage Pro","Cinematic Pro"}[s.Modus];
        string info=String.IsNullOrWhiteSpace(s.Beschreibung)?modus+(wand&&!kino?" mit Fotowand.":"."):s.Beschreibung;
        int vielfalt=kino?s.Kino09.Anteile.Count(x=>x>0):s.Modus==1?1:s.Modus<4?3:4;
        int last=kino?(s.Kino09.Anteile[2]>0||s.Kino09.Tiefenwirkung?5:3):wand?4:s.Modus>=4?3:s.Modus==1?1:2;
        return new Profilportraet(info,"",Math.Min(5,1+s.Tempo+(wand||kino?1:0)),Math.Min(5,Math.Max(1,vielfalt)),last);
    }
    internal static IEnumerable<KeyValuePair<string,string>> Effekte(Stil s){
        var liste=new List<KeyValuePair<string,string>>();
        Action<string,string> zeile=(name,wert)=>liste.Add(new KeyValuePair<string,string>(name,wert));
        var k=s.Kino09;var g=s.Galerie;var d=s.Regisseur;
        if(k.Aktiv){
            for(int i=0;i<k.Anteile.Length;i++)if(k.Anteile[i]>0)
                zeile(Kinoprogramm.Szenen[i],k.Reihenfolge?"Nr. "+(liste.Count+1):Prozent(k.Anteile[i],k.Anteile.Sum()));
            if(k.Anteile[0]>0)zeile("Layout",Kinoprogramm.Layouts[k.Layout]);
            if(k.Anteile[2]>0)zeile("Mosaik",Kinoprogramm.Formen[k.Mosaikform]);
            if(k.Anteile[4]>0&&k.Tiefenwirkung)zeile("Tiefenstärke im Vollbild",k.Tiefenstaerke+" %");
            if(k.Anteile[5]>0)zeile("Fotogeschichte",Kinoprogramm.Geschichten[k.Geschichte]);
            for(int i=0;i<k.Atmosphaere.Length;i++)if(k.Atmosphaere[i]>0)zeile(Kinoprogramm.Filmeffekte[i],k.Atmosphaere[i]+" %");
            zeile("Übergang",Kinoprogramm.Uebergaenge[k.Uebergang]);
        }else if(s.Modus==5&&g.Art==2&&d.Aktiv){
            var namen=new[]{"Bewegte Collagen","Infinity Photo Wall","Entfaltete Vollbilder","Parallaxe"};
            var teile=d.Reihe.Where(i=>(d.Maske&(1<<i))!=0&&(i!=2||s.Vollbilder)).ToArray();
            int gesamt=teile.Sum(i=>d.Sekunden[i]);
            foreach(int i in teile)zeile(namen[i],Prozent(d.Sekunden[i],gesamt));
            if(teile.Length==0)zeile("Bewegte Collagen","100 %");
        }else{
            bool wand=s.Modus==5&&g.Art!=0;
            if(wand){
                zeile("Infinity Photo Wall",Galerie.Routen[g.Route]);
                zeile("Parallaxe",g.Staerke+" %");
            }
            if(!wand||g.Art==2){
                zeile("Bildfolge",new[]{"Einzelbilder und Collagen","Nur Einzelbilder","Nur Collagen","Living Collage","Living Collage Pro","Cinematic Pro"}[s.Modus]);
                if(s.Modus!=1)zeile("Fotos je Collage",s.Minimum==s.Maximum?s.Maximum.ToString():s.Minimum+"–"+s.Maximum);
            }
            if(s.Modus<4)zeile("Intervall",s.Sekunden+" s");
            if(s.Modus<3)zeile("Übergang",new[]{"Automatisch","Überblenden","Kachel für Kachel","Foto entfalten"}[s.Wechsel]);
            if(s.Modus>=3&&s.Vollbilder)zeile("Entfaltete Vollbilder","Ein");
            if(s.Modus==5&&g.Rahmen>0)zeile("Rahmen",Galerie.Rahmenarten[g.Rahmen]);
        }
        return liste;
    }
    static string Prozent(int teil,int summe){
        double p=100.0*teil/summe;
        return p<.1?"< 0,1 %":p.ToString("0.#",CultureInfo.GetCultureInfo("de-DE"))+" %";
    }
 }

#if !ABSTRAKT
 internal partial class Einstellungen {
    string AktiveBeschreibung(){
        var s=eigene==null?null:eigene.FirstOrDefault(x=>x.Name==Aktiv);
        return s==null?"":s.Beschreibung;
    }
    Stil AktuelleKarte(){
        return vorlagen.Concat(eigene).FirstOrDefault(s=>s.Name==Aktiv)??Werte().Kopie<Stil>("Individuell");
    }
    void ProfilkarteZeigen(Stil s){KartenOeffnen(s,false);}
    void KartenOeffnen(Stil s,bool vergleichen){
        if(s==null)return;
        var profile=vorlagen.Concat(eigene).ToList();
        if(!profile.Contains(s)){
            var original=profile.FirstOrDefault(x=>x.Name==s.Name);
            if(original!=null)s=original;else profile.Insert(0,s);
        }
        var dialog=new Profilvergleich(fenster,profile,s,vergleichen,eigene.Contains,delegate(Stil stil,string text){
            Protokoll();stil.Beschreibung=Stil.Kurztext(text);Protokoll();
            Nachricht("Beschreibung geändert. Mit „Speichern“ übernimmst du sie dauerhaft.");
        });
        if(dialog.ShowDialog()==true&&dialog.Wahl!=null)Combo("Profil").SelectedItem=dialog.Wahl.Name;
        if(kompakt)KurzLaden092();
    }
    Button Kartenknopf(Panel ziel,string id,string text,string tipp,Action aktion){
        var b=new Button{Name=id,Content=text,ToolTip=tipp,FontSize=13,Padding=new Thickness(7,4,7,4),
            Margin=new Thickness(4,0,0,0),VerticalAlignment=VerticalAlignment.Center};
        b.Click+=delegate{aktion();};fenster.RegisterName(id,b);ziel.Children.Add(b);return b;
    }
    void ProfilkartenStart(){
        var oben=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,
            VerticalAlignment=VerticalAlignment.Center};
        ((Grid)F<TextBlock>("Bereich").Parent).Children.Add(oben);
        Kartenknopf(oben,"Profilkarte","Profilkarte","Beschreibung, Effekte und Vorschau zum aktuellen Profil anzeigen.",
            ()=>ProfilkarteZeigen(AktuelleKarte()));
        Kartenknopf(oben,"Profilgalerie","Profilgalerie","Zwei Profile nebeneinander abspielen und vergleichen.",
            ()=>KartenOeffnen(AktuelleKarte(),true));

        var seite=F<StackPanel>("Seite2");
        var feld=new TextBox{Name="Profilbeschreibung",Height=50,MaxLength=Stil.BeschreibungLimit,TextWrapping=TextWrapping.Wrap,
            VerticalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalContentAlignment=VerticalAlignment.Top,AcceptsReturn=true,
            ToolTip="Bis zu 500 Zeichen für die Profilkarte. Zum Ändern eines vorhandenen Texts öffne dessen Karte."};
        AutomationProperties.SetName(feld,"Beschreibung des neuen Profils");
        fenster.RegisterName(feld.Name,feld);
        int at=seite.Children.IndexOf((UIElement)Eing("NeuerName").Parent)+1;
        seite.Children.Insert(at,new TextBlock{Text="Beschreibung für das neue Profil (optional)",Style=(Style)fenster.FindResource("mini")});
        seite.Children.Insert(at+1,feld);
        var reihe=(StackPanel)F<Button>("Laden").Parent;
        var karte=Kartenknopf(reihe,"EigeneKarte","Karte …","Profil ansehen und die Beschreibung ändern.",delegate{
            int i=Liste.SelectedIndex;if(i>=0&&i<eigene.Count)ProfilkarteZeigen(eigene[i]);
        });
        foreach(Button b in reihe.Children.OfType<Button>())b.Padding=new Thickness(7,5,7,5);
        karte.IsEnabled=Liste.SelectedIndex>=0;
        Liste.SelectionChanged+=delegate{karte.IsEnabled=Liste.SelectedIndex>=0;};

        var auswahl=Combo("Profil");
        var stil=new Style(typeof(ComboBoxItem),auswahl.ItemContainerStyle??(Style)fenster.FindResource(typeof(ComboBoxItem)));
        stil.Setters.Add(new EventSetter(Mouse.MouseEnterEvent,new MouseEventHandler(delegate(object sender,MouseEventArgs e){
            var eintrag=(ComboBoxItem)sender;
            var s=vorlagen.Concat(eigene).FirstOrDefault(x=>x.Name==eintrag.Content as string);
            eintrag.ToolTip=s==null?(object)"Deine aktuellen Einstellungen.":new TextBlock{
                Text=Profilportraet.Fuer(s).Beschreibung,MaxWidth=320,TextWrapping=TextWrapping.Wrap};
        })));
        auswahl.ItemContainerStyle=stil;
    }
 }

 // The gallery keeps only the two visible players alive. Both use a copy of
 // the selected style with Windows sample photos, no index or on-disk cache.
 internal sealed class Profilvergleich:Window {
    readonly List<Stil> profile;
    readonly Func<Stil,bool> istEigen;
    readonly Action<Stil,string> aendern;
    readonly Buehne[] spieler=new Buehne[2];
    readonly DispatcherTimer[] start=new DispatcherTimer[2];
    readonly TextBlock[] beschreibung=new TextBlock[2];
    readonly TextBlock hilfe;
    internal Stil Wahl;
    internal Profilvergleich(Window haupt,List<Stil> auswahl,Stil stil,bool galerie,Func<Stil,bool> eigen,Action<Stil,string> speichern){
        Owner=haupt;profile=auswahl;istEigen=eigen;aendern=speichern;
        Title=galerie?"Lichtspielhaus · Profilgalerie":"Lichtspielhaus · Profilkarte";
        Resources.MergedDictionaries.Add(haupt.Resources);
        WindowStartupLocation=WindowStartupLocation.CenterOwner;FontFamily=haupt.FontFamily;FontSize=14;Icon=haupt.Icon;
        SetResourceReference(BackgroundProperty,"LSBase");SetResourceReference(ForegroundProperty,"LSInk");
        UseLayoutRounding=true;
        var flaeche=SystemParameters.WorkArea;
        Width=Math.Min(galerie?1010:550,flaeche.Width-10);Height=Math.Min(850,flaeche.Height-16);
        MinWidth=Math.Min(Width,galerie?760:420);MinHeight=Math.Min(Height,400);
        var rahmen=new DockPanel{Margin=new Thickness(13,10,13,12)};Content=rahmen;
        rahmen.SetResourceReference(Panel.BackgroundProperty,"LSBase");
        var kopf=new DockPanel{Margin=new Thickness(6,0,6,6)};
        var ende=Knopf("Schließen","Schließt die Vorschau. Die aktuelle Profilauswahl bleibt erhalten.",Close);
        ende.IsCancel=true;DockPanel.SetDock(ende,Dock.Right);kopf.Children.Add(ende);
        var info=Knopf("ⓘ   F1","Hilfe zu Profilen und Vorschauen ein- oder ausblenden.",Hilfe);
        DockPanel.SetDock(info,Dock.Right);kopf.Children.Add(info);
        kopf.Children.Add(Text(galerie?"Profilgalerie":"Profilkarte",20,"LSInk",true));
        DockPanel.SetDock(kopf,Dock.Top);rahmen.Children.Add(kopf);
        hilfe=Text("",13,"LSNote");hilfe.Visibility=Visibility.Collapsed;
        hilfe.SetResourceReference(TextBlock.BackgroundProperty,"LSInfo");hilfe.Padding=new Thickness(10);
        DockPanel.SetDock(hilfe,Dock.Top);rahmen.Children.Add(hilfe);
        var hinweis=Text("Vorschau mit Windows-Beispielbildern und verkürzten Zeiten. Erst „Aktivieren“ wechselt das Profil.",12,"LSDetail");
        hinweis.Margin=new Thickness(6,4,6,0);DockPanel.SetDock(hinweis,Dock.Bottom);rahmen.Children.Add(hinweis);
        var karten=new Grid();
        rahmen.Children.Add(new ScrollViewer{Content=karten,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        for(int i=0;i<(galerie?2:1);i++){
            karten.ColumnDefinitions.Add(new ColumnDefinition());
            var rechts=profile.FirstOrDefault(x=>x.Name==(stil.Name=="Cinematic Gallery"?"Cinematic Memories":"Cinematic Gallery"));
            var karte=Karte(i,i==0?stil:rechts??profile.First(x=>x!=stil),galerie);
            Grid.SetColumn(karte,i);karten.Children.Add(karte);
        }
        PreviewKeyDown+=delegate(object x,KeyEventArgs e){if(e.Key==Key.F1){e.Handled=true;Hilfe();}};
        Closed+=delegate{for(int i=0;i<2;i++)Stop(i);};
    }
    void Hilfe(){
        if(hilfe.Visibility==Visibility.Visible){hilfe.Visibility=Visibility.Collapsed;return;}
        var feld=Keyboard.FocusedElement as FrameworkElement;
        string kontext=feld==null?"":feld.ToolTip as string;
        if(kontext!=null&&kontext.StartsWith("Hilfe ",StringComparison.Ordinal))kontext="";
        hilfe.Text=(String.IsNullOrEmpty(kontext)?"":kontext+"\n")+
            "Wähle oben in jeder Karte ein Profil aus. Du kannst jede Vorschau einzeln anhalten und fortsetzen. "+
            "Die Punkte sind Einschätzungen von gering bis hoch. Prozentwerte zeigen die geplanten Zeitanteile der Szenen oder die Stärke eines Effekts. "+
            "Tiefenanalyse gibt es nur im Vollbild. Mit „Speichern“ im Hauptfenster behältst du Änderungen an eigenen Profilen.";
        hilfe.Visibility=Visibility.Visible;
    }
    static TextBlock Text(string text,double groesse,string farbe,bool fett=false){
        var t=new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,FontSize=groesse,
            FontWeight=fett?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,2,0,2)};
        t.SetResourceReference(TextBlock.ForegroundProperty,farbe);return t;
    }
    static Button Knopf(string text,string tipp,Action klick){
        var b=new Button{Content=text,ToolTip=tipp,FontSize=13,Margin=new Thickness(6,2,0,2),Padding=new Thickness(9,6,9,6)};
        b.Click+=delegate{klick();};return b;
    }
    void Stop(int i){
        if(start[i]!=null){start[i].Stop();start[i]=null;}
        if(spieler[i]!=null){spieler[i].Stop();spieler[i]=null;}
    }
    Border Karte(int i,Stil stil,bool galerie){
        var feld=new StackPanel();
        var rand=new Border{Margin=new Thickness(5),Padding=new Thickness(14),CornerRadius=new CornerRadius(10),Child=feld,VerticalAlignment=VerticalAlignment.Top};
        rand.SetResourceReference(Border.BackgroundProperty,"LSSurface");
        var kopf=new DockPanel{Margin=new Thickness(0,0,0,8)};
        var auswahl=new ComboBox{FontSize=16,FontWeight=FontWeights.SemiBold,ItemsSource=profile.Select(s=>s.Name).ToArray(),
            SelectedIndex=profile.IndexOf(stil),ToolTip="Wählt nur die Vorschau in dieser Karte. Das Hauptfenster bleibt unverändert."};
        AutomationProperties.SetName(auswahl,galerie?(i==0?"Linkes Vergleichsprofil":"Rechtes Vergleichsprofil"):"Vorschauprofil");
        var hinweis=Knopf("ⓘ","Hilfe zur Profilauswahl ein- oder ausblenden.",Hilfe);
        DockPanel.SetDock(hinweis,Dock.Right);kopf.Children.Add(hinweis);kopf.Children.Add(auswahl);feld.Children.Add(kopf);
        var inhalt=new StackPanel();feld.Children.Add(inhalt);
        Action laden=delegate{
            Stop(i);inhalt.Children.Clear();
            if(auswahl.SelectedIndex>=0)Fuellen(inhalt,i,profile[auswahl.SelectedIndex],galerie);
        };
        auswahl.SelectionChanged+=delegate{laden();};laden();return rand;
    }
    void Fuellen(StackPanel feld,int i,Stil stil,bool galerie){
        var daten=Profilportraet.Fuer(stil);
        var kino=new Viewbox{Visibility=Visibility.Collapsed,MaxHeight=245,Stretch=Stretch.Uniform};
        feld.Children.Add(kino);
        var zeile=new DockPanel{Margin=new Thickness(0,6,0,8),LastChildFill=false};feld.Children.Add(zeile);
        var verwenden=Knopf("Aktivieren","Übernimmt das Profil ins Hauptfenster. Dauerhaft wird die Auswahl mit „Speichern“.",delegate{Wahl=stil;DialogResult=true;});
        verwenden.Background=new SolidColorBrush(Color.FromRgb(0,109,100));verwenden.Foreground=Brushes.White;
        if(stil.Name!="Individuell"){DockPanel.SetDock(verwenden,Dock.Right);zeile.Children.Add(verwenden);}
        Button spiel=null;
        Action starten=delegate{
            if(start[i]!=null){start[i].Stop();start[i]=null;}
            if(spieler[i]==null){
                var opt=stil.Kopie<Optionen>(stil.Name);opt.Pruefen();
                opt.Film.Cache=false;opt.Film.Gesichter=false;opt.Film.Historie=false;opt.Bildrate=24;
                spieler[i]=new Buehne(opt,1791,true){Width=448,Height=252};
                kino.Child=spieler[i];kino.Visibility=Visibility.Visible;
            }else spieler[i].Pause();
            spiel.Content=spieler[i].Pausiert?"▶   Fortsetzen":"Ⅱ   Pause";
        };
        spiel=Knopf("▶   Vorschau abspielen","Spielt die Karte mit Beispielen ab oder hält sie an.",starten);
        spiel.Margin=new Thickness(0,2,0,2);zeile.Children.Add(spiel);
        if(galerie&&SystemParameters.ClientAreaAnimation){
            // Debounce arrow-key navigation through the available profiles.
            start[i]=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(180)};
            start[i].Tick+=delegate{starten();};start[i].Start();
        }
        // Keep comparable ratings aligned even if the descriptions differ in length.
        var werte=new StackPanel();
        var band=new Border{Margin=new Thickness(0,2,0,8),Padding=new Thickness(10,6,10,6),CornerRadius=new CornerRadius(6),Child=werte,
            ToolTip="Geschätzte Werte von 1 (gering) bis 5 (hoch). Die tatsächliche Leistung hängt unter anderem von der Bildgröße und der Grafikkarte ab."};
        band.SetResourceReference(Border.BackgroundProperty,"LSInfo");feld.Children.Add(band);
        Punkte(werte,"Bewegungsintensität",daten.Bewegung);Punkte(werte,"Abwechslungsreichtum",daten.Vielfalt);Punkte(werte,"Leistungsbedarf",daten.Leistung);
        var text=Text(daten.Beschreibung,14,"LSInk");text.Tag=stil;
        beschreibung[i]=text;feld.Children.Add(text);
        if(daten.Eignung!="")feld.Children.Add(Text(daten.Eignung,13,"LSDetail"));
        if(istEigen(stil))Editor(feld,stil);
        var titel=Text("Enthaltene Effekte",15,"LSInk",true);titel.Margin=new Thickness(0,12,0,3);feld.Children.Add(titel);
        foreach(var paar in Profilportraet.Effekte(stil))Zeile(feld,paar.Key,paar.Value);
    }
    static DockPanel Zeile(Panel feld,string links,string rechts){
        var zeile=new DockPanel();var wert=Text(rechts,13,"LSAccent",true);
        wert.MaxWidth=160;wert.Margin=new Thickness(7,1,0,1);wert.TextAlignment=TextAlignment.Right;
        DockPanel.SetDock(wert,Dock.Right);zeile.Children.Add(wert);
        zeile.Children.Add(Text(links,13,"LSInk"));feld.Children.Add(zeile);return zeile;
    }
    static void Punkte(Panel feld,string name,int n){
        var zeile=Zeile(feld,name,new string('●',n)+new string('○',5-n));
        AutomationProperties.SetName(zeile,name+" "+n+" von 5");
        zeile.ToolTip=name+" · "+n+" von 5 (Einschätzung)";
    }
    void Editor(Panel feld,Stil stil){
        var edit=new StackPanel{Visibility=Visibility.Collapsed};
        var inhalt=new TextBox{MaxLength=Stil.BeschreibungLimit,Height=80,AcceptsReturn=true,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
            TextWrapping=TextWrapping.Wrap,VerticalContentAlignment=VerticalAlignment.Top,ToolTip="Gib bis zu 500 Zeichen ein. Ein leeres Feld verwendet wieder die automatische Beschreibung."};
        AutomationProperties.SetName(inhalt,"Profilbeschreibung ändern");
        var knoepfe=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
        var bearbeiten=Knopf("Beschreibung ändern …","Bearbeitet nur den Text dieses eigenen Profils.",delegate{
            inhalt.Text=stil.Beschreibung;edit.Visibility=Visibility.Visible;inhalt.Focus();inhalt.SelectAll();
        });
        bearbeiten.HorizontalAlignment=HorizontalAlignment.Right;feld.Children.Add(bearbeiten);
        knoepfe.Children.Add(Knopf("Abbrechen","Verwirft die Eingabe.",delegate{edit.Visibility=Visibility.Collapsed;}));
        knoepfe.Children.Add(Knopf("Übernehmen","Ändert die Beschreibung. Klicke anschließend im Hauptfenster auf „Speichern“.",delegate{
            aendern(stil,inhalt.Text);edit.Visibility=Visibility.Collapsed;
            foreach(var text in beschreibung)if(text!=null&&text.Tag==stil)text.Text=Profilportraet.Fuer(stil).Beschreibung;
        }));
        edit.Children.Add(inhalt);edit.Children.Add(knoepfe);feld.Children.Add(edit);
    }
 }
#endif
}
