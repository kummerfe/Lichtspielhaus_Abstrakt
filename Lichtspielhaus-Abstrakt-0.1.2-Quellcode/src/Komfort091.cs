using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Lichtspielhaus {
 // One target per actual control, independent of the current profile, visibility and language aliases.
 internal sealed class Ziel091 {
    internal string Id,Titel,Kurz,Details,Worte,Pfad;
    internal int Seite;
    internal Control Feld;
    internal DockPanel Zeile;
    internal Button Info,Stern;
    internal bool Menue {get{return Id.StartsWith("Tab",StringComparison.Ordinal);}}
 }
 internal partial class Einstellungen {
    internal readonly Dictionary<string,Ziel091> ziele091=new Dictionary<string,Ziel091>();
    readonly Dictionary<Control,Ziel091> felder091=new Dictionary<Control,Ziel091>();
    readonly List<string> favoriten091=new List<string>();
    Grid platz091;
    internal Border hilfe091,suche091;
    internal Ziel091 offen091;
    string option091;
    bool Einblendung091 {get{return hilfe091!=null&&(offen091!=null||suche091.Visibility==Visibility.Visible);}}
    static bool Basis091(int i){return i==0||i==2||i==7||i==8||i==9||i==10||i==13||i==14||i==15||i==19||i==20;}
    string Bereichsname091(int i){return AutomationProperties.GetName(F<RadioButton>("Tab"+i));}
    static void Theme091(FrameworkElement e,DependencyProperty p,string farbe){e.SetResourceReference(p,"LS"+farbe);}
    static TextBlock Text091(string inhalt,double groesse,string farbe,bool fett=false){
        var t=new TextBlock{Text=inhalt,FontSize=groesse,FontWeight=fett?FontWeights.SemiBold:FontWeights.Normal,
            TextWrapping=TextWrapping.Wrap,VerticalAlignment=VerticalAlignment.Center};
        Theme091(t,TextBlock.ForegroundProperty,farbe);return t;
    }
    static Button Symbol091(string zeichen,string tipp,int breite=22){
        var b=new Button{Content=zeichen,FontFamily=new FontFamily("Segoe MDL2 Assets"),FontSize=13,
            FontWeight=FontWeights.Normal,Width=breite,Height=22,VerticalAlignment=VerticalAlignment.Center,ToolTip=tipp,
            Padding=new Thickness(),Background=Brushes.Transparent,BorderThickness=new Thickness(1),BorderBrush=Brushes.Transparent};
        AutomationProperties.SetName(b,tipp);Theme091(b,Control.ForegroundProperty,"Detail");
        ToolTipService.SetInitialShowDelay(b,250);ToolTipService.SetShowDuration(b,16000);
        return b;
    }
    static Border Karte091(){
        var b=new Border{VerticalAlignment=VerticalAlignment.Top,CornerRadius=new CornerRadius(10),BorderThickness=new Thickness(1.5),
            Visibility=Visibility.Collapsed,Padding=new Thickness(17,14,17,14),MaxHeight=690};
        Theme091(b,Border.BackgroundProperty,"Surface");Theme091(b,Border.BorderBrushProperty,"Accent");
        Panel.SetZIndex(b,80);return b;
    }
    // Read the logical tree before adding tools. Preview scenes and generated list items are not settings.
    static IEnumerable<Control> Elemente091(FrameworkElement el){
        if(el.Name=="Kompakt092"||el.Name=="Oben092"||el.Name=="ZurStartseite"||el.Name=="Vorschau"||el.Name=="HilfeTaste"||el.Name=="FavoritenListe")yield break;
        if(el is Button||el is ComboBox||el is Slider||el is TextBox||el is ListBox||el is CheckBox||el is RadioButton){
            yield return (Control)el;yield break;
        }
        foreach(var kind in LogicalTreeHelper.GetChildren(el).OfType<FrameworkElement>())
            foreach(var c in Elemente091(kind))yield return c;
    }
    static bool Unter091(FrameworkElement kind,FrameworkElement oben){
        while(kind!=null){
            if(kind==oben)return true;
            kind=kind.Parent as FrameworkElement;
        }
        return false;
    }
    void Registrieren091(Control c){
        string id=c.Name;
        if(String.IsNullOrEmpty(id)){
            id=AutomationProperties.GetName(c);
            if(String.IsNullOrEmpty(id)&&c is ContentControl)id=((ContentControl)c).Content as string;
            if(Unter091(c,F<StackPanel>("KinoFelder09"))||Unter091(c,F<StackPanel>("KinoRegieFelder09")))id="Kino:"+id;
        }
        int index=-1;
        if(id.StartsWith("Tab",StringComparison.Ordinal))index=Int32.Parse(id.Substring(3));
        else for(var el=c.Parent as FrameworkElement;el!=null;el=el.Parent as FrameworkElement)
            if(el.Name.StartsWith("Seite",StringComparison.Ordinal)&&Int32.TryParse(el.Name.Substring(5),out index))break;
        string pfad=index>=0?Bereichsname091(index):Unter091(c,F<Border>("Ordnerbereich"))?"Fotoordner":
            id=="Profil"||id=="Profilkarte"||id=="Profilgalerie"?"Profile":"Hauptfenster";
        if(id=="AktivierePro")index=3;
        if(id=="KinoAn")index=5;
        string[] t;
        if(id.StartsWith("RouteDemo",StringComparison.Ordinal)){
            string art=Galerie.Routen[Int32.Parse(id.Substring(9))];
            t=new[]{art+" ausprobieren","Aktiviert die Fotowand mit der Route „"+art+"“.",
                "Die kleine Animation zeigt den Verlauf. Klicke auf die Karte, um diese Kamerafahrt für Infinity Photo Wall zu übernehmen. Unter „Kamerafahrt über die Fotowand“ stehen weitere Routen zur Auswahl.","camera route wall preview"};
        }else if(!Hilfetexte091.Texte.TryGetValue(id,out t)){
            t=new[]{id,"Einstellung in „"+pfad+"“","Öffne „"+pfad+"“, um diese Einstellung zu ändern.",pfad};
        }
        var z=new Ziel091{Id=id,Feld=c,Seite=index,Pfad=pfad,Titel=t[0],Kurz=t[1],Details=t[2],Worte=t[3]};
        ziele091.Add(id,z);felder091.Add(c,z);
        if(String.IsNullOrEmpty(AutomationProperties.GetName(c)))AutomationProperties.SetName(c,z.Titel);
        AutomationProperties.SetHelpText(c,z.Kurz);
        var parent=(Panel)c.Parent;int pos=parent.Children.IndexOf(c);
        if(c is Button&&c.Height==32)c.Padding=new Thickness(5,3,5,3);
        var zeile=z.Zeile=new DockPanel{Margin=c.Margin,VerticalAlignment=c.VerticalAlignment,HorizontalAlignment=c.HorizontalAlignment};
        Grid.SetRow(zeile,Grid.GetRow(c));Grid.SetColumn(zeile,Grid.GetColumn(c));
        Grid.SetRowSpan(zeile,Grid.GetRowSpan(c));Grid.SetColumnSpan(zeile,Grid.GetColumnSpan(c));
        DockPanel.SetDock(zeile,DockPanel.GetDock(c));DockPanel.SetDock(c,Dock.Left);
        zeile.SetBinding(UIElement.VisibilityProperty,new Binding("Visibility"){Source=c,Mode=BindingMode.OneWay});
        parent.Children.RemoveAt(pos);c.Margin=new Thickness();c.HorizontalAlignment=HorizontalAlignment.Stretch;
        var info=z.Info=Symbol091("\uE946",z.Kurz,21);
        AutomationProperties.SetName(info,"Hilfe zu "+z.Titel);
        info.Click+=delegate{HilfeUmschalten091(z,null);};
        info.ToolTipOpening+=delegate{Kurzinfo091(z);};
        c.IsEnabledChanged+=delegate{SymbolFarbe091(z);};
        ToolTipService.SetShowOnDisabled(c,true);
        c.ToolTipOpening+=delegate{if(!c.IsEnabled)Kurzinfo091(z);};
        if(c.ToolTip==null)c.ToolTip=z.Kurz;
        object vorher=c.ToolTip;
        c.IsEnabledChanged+=delegate{c.ToolTip=c.IsEnabled?vorher:z.Kurz;};
        if(!(c is Button)||id.StartsWith("Layout",StringComparison.Ordinal)){
            if(!z.Menue&&id!="Suche"){
                var stern=z.Stern=Symbol091("\uE734","Zu Favoriten hinzufügen",20);
                stern.Click+=delegate{Favorit091(z);};
                DockPanel.SetDock(stern,Dock.Right);zeile.Children.Add(stern);
            }
        }
        DockPanel.SetDock(info,Dock.Right);zeile.Children.Add(info);
        zeile.Children.Add(c);parent.Children.Insert(pos,zeile);
        felder091.Add(info,z);if(z.Stern!=null)felder091.Add(z.Stern,z);
        // Keep the keyboard targets and their space. Reveal extra tools on the active row.
        zeile.MouseEnter+=delegate{Werkzeuge092(z);};zeile.MouseLeave+=delegate{Werkzeuge092(z);};
        zeile.IsKeyboardFocusWithinChanged+=delegate{Werkzeuge092(z);};
        SymbolFarbe091(z);
        if(c is ComboBox)Auswahlhilfe091(z,(ComboBox)c);
    }
    void Kurzinfo091(Ziel091 z){
        string knopf;Action aus;
        string grund=Sperrgrund091(z.Id,z.Seite,out knopf,out aus);
        z.Info.ToolTip=grund==null?z.Kurz:grund;
        if(!z.Feld.IsEnabled)z.Feld.ToolTip=grund??z.Kurz;
    }
    static void Werkzeuge092(Ziel091 z){
        bool aktiv=z.Zeile.IsMouseOver||z.Zeile.IsKeyboardFocusWithin;
        z.Info.Opacity=aktiv||!z.Feld.IsEnabled||z.Seite>=0&&!z.Menue&&!(z.Feld is Button)?1:0;
        if(z.Stern!=null)z.Stern.Opacity=aktiv||Convert.ToString(z.Stern.Content)=="\uE735"?1:0;
    }
    static void SymbolFarbe091(Ziel091 z){
        Werkzeuge092(z);
        if(z.Feld.IsEnabled)z.Info.Background=Brushes.Transparent;
        else Theme091(z.Info,Control.BackgroundProperty,"Info");
        Theme091(z.Info,Control.ForegroundProperty,z.Feld.IsEnabled?"Detail":"Accent");
    }
    void KomfortStart091(Optionen o,string datei){
        platz091=F<Grid>("Arbeitsplatz091");
        foreach(var c in Elemente091((FrameworkElement)fenster.Content).ToArray())Registrieren091(c);
        for(int i=0;i<Seitenzahl;i++){
            // Keep the existing nested scroller on the long Cinematic Memories page.
            if(i==19)continue;
            var seite=F<StackPanel>("Seite"+i);var parent=(Grid)seite.Parent;
            int pos=parent.Children.IndexOf(seite);parent.Children.RemoveAt(pos);
            var scroll=new ScrollViewer{Content=seite,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Focusable=false};
            scroll.SetBinding(UIElement.VisibilityProperty,new Binding("Visibility"){Source=seite});
            Grid.SetRow(scroll,2);parent.Children.Insert(pos,scroll);
        }
        suche091=Karte091();hilfe091=Karte091();Grid.SetColumn(suche091,2);
        platz091.Children.Add(suche091);platz091.Children.Add(hilfe091);
        FavoritenLaden091(o);Suchstart091(datei);
        var taste=F<Button>("HilfeTaste");taste.ToolTip="Hilfe für den geöffneten Bereich anzeigen";
        taste.Click+=delegate{HilfeUmschalten091(ziele091["Tab"+Reiter],null);};
        fenster.PreviewKeyDown+=Tastatur091;
        fenster.PreviewMouseDown+=delegate(object sender,MouseButtonEventArgs e){
            if(suche091.IsVisible&&!suche091.IsMouseOver&&!ziele091["Suche"].Zeile.IsMouseOver)Suchende091();
            if(offen091!=null&&!hilfe091.IsMouseOver&&!offen091.Info.IsMouseOver&&!taste.IsMouseOver&&!(kompakt&&F<Button>("Info092").IsMouseOver))HilfeZu091();
        };
    }
    void Bereich091(int index){
        if(platz091==null)return;
        HilfeZu091();Suchende091();
        if(index==20)FavoritenZeigen091();
        // The ScrollViewer materializes its content on first layout. Make it available
        // immediately to shortcuts and the keyboard focus of the page that opened.
        if(fenster.IsVisible)fenster.UpdateLayout();
    }
    void FavoritenLaden091(Optionen o){
        favoriten091.Clear();
        if(o.Favoriten!=null)favoriten091.AddRange(o.Favoriten.Where(k=>k!=null&&ziele091.ContainsKey(k)&&ziele091[k].Stern!=null).Distinct());
        SterneAktualisieren091();
    }
    // Pin the type of scene, even after its row in the timeline moves.
    string Merkschluessel091(Ziel091 z,bool zurueck=false){
        if(z.Seite==15&&(z.Id.StartsWith("Zeit")||z.Id.StartsWith("Ein"))&&Char.IsDigit(z.Id.Last())){
            int n=z.Id.Last()-'0';
            return z.Id.Substring(0,z.Id.Length-1)+(zurueck?Array.IndexOf(dreh.Reihe,n):dreh.Reihe[n]);
        }
        return z.Id;
    }
    void SterneAktualisieren091(){
        if(platz091==null)return;
        foreach(var z in ziele091.Values)Stern091(z);
        if(Reiter==20)FavoritenZeigen091();
    }
    void Stern091(Ziel091 z){
        if(z.Stern==null)return;
        bool an=favoriten091.Contains(Merkschluessel091(z));
        z.Stern.Content=an?"\uE735":"\uE734";
        if(an)z.Stern.Foreground=Farbe(Haken("Dunkel")?"#FFCF78":"#AC6800");
        else Theme091(z.Stern,Control.ForegroundProperty,"Detail");
        string text=an?"Aus Favoriten entfernen":"Zu Favoriten hinzufügen";
        Werkzeuge092(z);z.Stern.ToolTip=text;AutomationProperties.SetName(z.Stern,Titel091(z)+" · "+text);
    }
    void Favorit091(Ziel091 z){
        if(z.Stern==null)return;
        Protokoll();
        string id=Merkschluessel091(z);
        if(!favoriten091.Remove(id))favoriten091.Add(id);
        Stern091(z);FavoritenZeigen091();Protokoll();
    }
    void FavoritenZeigen091(){
        var p=F<StackPanel>("FavoritenListe");p.Children.Clear();
        F<TextBlock>("FavoritenHinweis").Text=favoriten091.Count==0?
            "Klicke neben einer Einstellung auf den Stern. Hier findest du deine Auswahl wieder. Mit „Speichern“ behältst du sie für den nächsten Start.":
            "Klicke auf einen Eintrag, um die Einstellung zu öffnen. Der Stern entfernt sie aus dieser Liste.";
        foreach(string id in favoriten091){
            var ziel=ziele091[Merkschluessel091(ziele091[id],true)];var row=new DockPanel{Margin=new Thickness(0,0,0,6)};
            var stern=Symbol091("\uE735","Aus Favoriten entfernen",32);stern.Foreground=Farbe(Haken("Dunkel")?"#FFCF78":"#AC6800");
            stern.Click+=delegate{Favorit091(ziel);};DockPanel.SetDock(stern,Dock.Right);row.Children.Add(stern);
            var info=Symbol091("\uE946",ziel.Kurz,28);info.Click+=delegate{Springen091(ziel,true,null);};
            DockPanel.SetDock(info,Dock.Right);row.Children.Add(info);
            var zielknopf=Eintrag091(Titel091(ziel),ziel.Pfad,332);zielknopf.Click+=delegate{Springen091(ziel,false,null);};
            row.Children.Add(zielknopf);p.Children.Add(row);
        }
    }
    static Button Eintrag091(string titel,string pfad,double breite){
        var inhalt=new StackPanel{Width=breite};
        var a=Text091(titel,14,"Ink",true);var b=Text091(pfad,12,"Detail");
        foreach(var label in new[]{a,b}){label.TextWrapping=TextWrapping.NoWrap;label.TextTrimming=TextTrimming.CharacterEllipsis;inhalt.Children.Add(label);}
        var knopf=new Button{Content=inhalt,Padding=new Thickness(6,5,6,5),ToolTip=titel+" · "+pfad};
        Theme091(knopf,Control.BorderBrushProperty,"Edge");AutomationProperties.SetName(knopf,titel+" · "+pfad);
        return knopf;
    }
    string Titel091(Ziel091 z){
        if(z.Seite==15&&z.Id.Length>1&&Char.IsDigit(z.Id.Last())){
            int n=z.Id.Last()-'0';
            if(n<=3){
                string teilname=Drehbuch.Teile[dreh.Reihe[n]];
                if(z.Id.StartsWith("Ein"))return teilname+" einblenden";
                if(z.Id.StartsWith("Zeit"))return "Dauer · "+teilname;
                if(z.Id.StartsWith("Rauf"))return teilname+" nach oben";
                if(z.Id.StartsWith("Runter"))return teilname+" nach unten";
            }
        }
        return z.Titel;
    }
    internal void Springen091(Ziel091 z,bool mitHilfe,string option){
        Suchende091();HilfeZu091();
        if(kompakt)Ansicht092(false);
        if(z.Seite>=0){
            F<RadioButton>("Tab"+z.Seite).IsChecked=true;
            if(z.Seite==8&&z.Id.EndsWith("094",StringComparison.Ordinal))F<RadioButton>("Teil0").IsChecked=true;
            Navigation091();
        }
        fenster.UpdateLayout();
        string knopf;Action aus;
        string grund=Sperrgrund091(z.Id,z.Seite,out knopf,out aus);
        if(z.Zeile.IsVisible){
            var feld=z.Feld;
            if(feld.IsEnabled)feld.Focus();else z.Info.Focus();
            z.Zeile.BringIntoView(new Rect(0,-29,z.Zeile.ActualWidth,z.Zeile.ActualHeight+58));
            var licht=new SolidColorBrush(Color.FromArgb(110,25,196,161));
            z.Zeile.Background=licht;
            licht.BeginAnimation(Brush.OpacityProperty,new DoubleAnimation(1,0,TimeSpan.FromSeconds(1.4)){BeginTime=TimeSpan.FromSeconds(1.7)});
        }
        if(mitHilfe||grund!=null||!z.Zeile.IsVisible)HilfeAn091(z,option);
    }
 }
}
