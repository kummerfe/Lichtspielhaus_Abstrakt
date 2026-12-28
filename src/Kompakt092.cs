using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lichtspielhaus {
 internal partial class Einstellungen {
    internal bool kompakt;
    bool aktualisiere092;
    readonly string[] auswahl092={"Cinematic Gallery","Living Collage","Infinity Gallery","Gallery","Cinematic Memories"};
    Size kurz092=new Size(1044,766),lang092=new Size(1450,894);

    // Both views share the same preview, folder editor, history, commands and search index.
    void Startseite092(){
        AktionAn("ZurStartseite",delegate{if(PlanOK())Ansicht092(true);});
        AktionAn("Erweitert092",delegate{Ansicht092(false);});
        AktionAn("Anpassen092",delegate{
            Ansicht092(false);
            F<RadioButton>("Tab8").IsChecked=true;
            F<RadioButton>("Teil"+(texte.Analog?0:texte.Titel.An?2:texte.Datum.An&&!texte.Uhr.An?1:0)).IsChecked=true;
            Combo(teil==0?"Uhrdesign094":"Familie").Focus();
        });
        AktionAn("Info092",delegate{HilfeUmschalten091(ziele091["Profil"],Aktiv==""?null:Aktiv);});
        AktionAn("Alle092",delegate{
            var cb=Combo("Stil092");aktualisiere092=true;
            cb.ItemsSource=vorlagen.Concat(eigene).Select(p=>p.Name).ToArray();
            cb.SelectedItem=Aktiv;aktualisiere092=false;cb.Focus();cb.IsDropDownOpen=true;
        });
        var profil=Combo("Stil092");
        profil.DropDownClosed+=delegate{if(kompakt)KurzLaden092();};
        profil.SelectionChanged+=delegate{
            if(aktualisiere092||!kompakt||profil.SelectedIndex<0)return;
            var name=(string)profil.SelectedItem;
            if(name=="Individuell"){KurzLaden092();return;}
            Combo("Profil").SelectedItem=name;
            KurzText092();
        };
        Combo("Tempo092").SelectionChanged+=delegate{
            if(aktualisiere092||!kompakt||Combo("Tempo092").SelectedIndex<0)return;
            int tempo=Combo("Tempo").Items.IndexOf(Combo("Tempo092").SelectedItem);
            if(tempo<0||tempo==Nr("Tempo"))return;
            Combo("Tempo").SelectedIndex=tempo;
            KurzLaden092();
        };
        foreach(string id in new[]{"Uhr092","Datum092","Titel092"}){
            F<CheckBox>(id).Click+=delegate{
                KurzSchrift092();
                if(id=="Titel092"&&Haken(id))Eing("Text092").Focus();
            };
        }
        Eing("Text092").TextChanged+=delegate{
            string s=Eing("Text092").Text;
            F<TextBlock>("TextTipp092").Visibility=Sicht(s.Length==0);
            if(!kompakt||aktualisiere092)return;
            Setz("Titel092",!String.IsNullOrWhiteSpace(s));KurzSchrift092();
        };
        ordner.SelectionChanged+=delegate{OrdnerTasten092();};
    }
    string VorschauHinweis092(){
        return ordner.Items.Count==0?"Vorschau mit Beispielfotos":"Die Vorschau läuft beschleunigt.";
    }
    void OrdnerHinweis092(){
        var status=F<TextBlock>("Status");
        status.Visibility=Sicht(!kompakt||!(status.Text=="Pfad einfügen und mit Enter bestätigen."||status.Text=="Ordner übernommen. Mit „Speichern“ dauerhaft sichern."||status.Text=="Ordner aus der Liste entfernt."));
    }
    void OrdnerTasten092(){
        foreach(string id in new[]{"Aendern","Entfernen"})
            F<Button>(id).Visibility=Sicht(!kompakt||ordner.SelectedIndex>=0);
    }
    void KurzSchrift092(){
        F<TextBlock>("Fuss").Text=VorschauHinweis092();
        texte.Titel.An=Haken("Titel092");texte.Uhr.An=Haken("Uhr092");texte.Datum.An=Haken("Datum092");
        texte.Text=Eing("Text092").Text;
        SchriftAnzeigen();
        if(buehne!=null)buehne.Beschriften(texte.Kopie());
        if(eigene.Any(s=>s.Name==Aktiv)){Individuell();KurzLaden092();}
    }
    void KurzText092(){
        bool vorher=aktualisiere092;aktualisiere092=true;
        var stil=AktuelleKarte();
        var info=F<TextBlock>("Beschreibung092");
        string text=Profilportraet.Fuer(stil).Beschreibung;
        switch(Aktiv){
            case "Cinematic Gallery":text="Collagen gehen in eine Fotowand über. Einzelne Fotos öffnen sich zum Vollbild.";break;
            case "Living Collage":text="Bis zu sieben Fotos teilen sich die Fläche. Ihre Kanten verschieben sich beim Wechsel.";break;
            case "Infinity Gallery":text="Die Kamera gleitet über eine endlose Wand aus bewegten Fotos.";break;
            case "Gallery":text="Ein Foto nach dem anderen. Die ganze Aufnahme bleibt sichtbar und die Bilder blenden sanft über.";break;
            case "Cinematic Memories":text="Collagen, Fotowände und Mosaike wechseln sich mit kleinen Fotogeschichten ab.";break;
            case "":text=quelle094==""?"Deine eigene Zusammenstellung. Mit „Speichern“ legst du ein Profil an.":"Auf Basis von „"+quelle094+"“. Mit „Speichern“ behältst du deine Änderungen.";break;
        }
        if(stil.Kino09.Aktiv&&stil.Kino09.Tiefenwirkung&&!Tiefenbild09.Verfuegbar)
            text="Ohne das optionale MiDaS-Modell siehst du die normale Kamerafahrt.";
        info.Text=text;info.ToolTip=new TextBlock{MaxWidth=320,TextWrapping=TextWrapping.Wrap,Text=text};
        var tempo=Combo("Tempo092");
        tempo.ItemsSource=Combo("Tempo").Items.Cast<string>().Skip(Nr("Tempo")==0?0:1).ToArray();
        tempo.SelectedItem=Combo("Tempo").SelectedItem;
        Setz("Uhr092",texte.Uhr.An);Setz("Datum092",texte.Datum.An);Setz("Titel092",texte.Titel.An);
        Combo("UhrKurz094").SelectedIndex=texte.Uhrdesign;
        if(Eing("Text092").Text!=texte.Text)Eing("Text092").Text=texte.Text;
        aktualisiere092=vorher;
    }
    void KurzLaden092(){
        aktualisiere092=true;
        var profil=Combo("Stil092");
        string name=Aktiv==""?"Individuell":Aktiv;
        profil.ItemsSource=auswahl092.Concat(eigene.Select(p=>p.Name)).Concat(new[]{name}).Distinct().ToArray();
        profil.SelectedItem=name;
        KurzText092();aktualisiere092=false;
    }
    Ziel091 KurzZiel092(){
        string id=Combo("UhrKurz094").IsKeyboardFocusWithin?"Uhrdesign094":
            F<Button>("Verwalten094").IsKeyboardFocusWithin?"Tab2":
            Eing("Text092").IsKeyboardFocusWithin||F<CheckBox>("Titel092").IsKeyboardFocusWithin?"EigenerText":
            F<CheckBox>("Uhr092").IsKeyboardFocusWithin?"Teil0":F<CheckBox>("Datum092").IsKeyboardFocusWithin?"Teil1":
            Combo("Tempo092").IsKeyboardFocusWithin?"Tempo":"Profil";
        return ziele091[id];
    }
    void Groesse092(bool kurz){
        if(fenster.WindowState!=WindowState.Normal)return;
        var arbeit=SystemParameters.WorkArea;
        var ziel=kurz?kurz092:lang092;
        double b=Math.Min(ziel.Width,arbeit.Width-8),h=Math.Min(ziel.Height,arbeit.Height-8);
        if(fenster.IsVisible&&fenster.WindowStartupLocation!=WindowStartupLocation.Manual){
            var alt=new Size(fenster.Width,fenster.Height);
            if(kurz)lang092=alt;else kurz092=alt;
            // Keep the new window centred on the same display, including negative desktop coordinates.
            var quelle=PresentationSource.FromVisual(fenster);
            if(quelle!=null){
                var r=System.Windows.Forms.Screen.FromHandle(new System.Windows.Interop.WindowInteropHelper(fenster).Handle).WorkingArea;
                var m=quelle.CompositionTarget.TransformFromDevice;
                arbeit=new Rect(m.Transform(new Point(r.Left,r.Top)),m.Transform(new Point(r.Right,r.Bottom)));
                b=Math.Min(ziel.Width,arbeit.Width-8);h=Math.Min(ziel.Height,arbeit.Height-8);
            }
            fenster.Left=Math.Max(arbeit.Left,Math.Min(arbeit.Right-b,fenster.Left+(alt.Width-b)*.5));
            fenster.Top=Math.Max(arbeit.Top,Math.Min(arbeit.Bottom-h,fenster.Top+(alt.Height-h)*.5));
        }
        fenster.Width=b;fenster.Height=h;
    }
    internal void Ansicht092(bool kurz){
        if(kompakt==kurz)return;
        Suchende091();HilfeZu091();
        bool vorher=kurz&&MonitorVergleichBeenden();
        if(kurz&&Reiter!=0)F<RadioButton>("Tab0").IsChecked=true;
        kompakt=kurz;
        var raster=F<Grid>("Rahmen092");
        raster.Width=kurz?1020:1426;raster.Height=kurz?716:844;
        raster.RowDefinitions[0].Height=new GridLength(kurz?76:82);
        raster.RowDefinitions[1].Height=new GridLength(kurz?568:690);
        platz091.ColumnDefinitions[0].Width=new GridLength(kurz?0:210);
        platz091.ColumnDefinitions[1].Width=new GridLength(kurz?0:18);
        F<Grid>("Mitte092").RowDefinitions[1].Height=new GridLength(kurz?16:42);
        foreach(string id in new[]{"Navigation092","Werkzeuge092","Detail092","Messwerte092","ZurStartseite","Standard","HilfeTaste"})
            F<FrameworkElement>(id).Visibility=Sicht(!kurz);
        F<TextBlock>("Edition094").Visibility=F<Border>("Kompakt092").Visibility=F<StackPanel>("Oben092").Visibility=Sicht(kurz);
        // Move the existing switch so both layouts share one value, undo history and shortcut.
        var farbwahl=ziele091["Dunkel"].Zeile;
        ((Panel)farbwahl.Parent).Children.Remove(farbwahl);
        var kopf=F<StackPanel>(kurz?"Oben092":"Werkzeuge092");
        kopf.Children.Insert(kurz?0:kopf.Children.IndexOf(ziele091["Messung"].Zeile),farbwahl);
        var suchfeld=F<StackPanel>("Suche092");
        ((Panel)suchfeld.Parent).Children.Remove(suchfeld);
        Panel ziel=kurz?(Panel)F<Grid>("Suchplatz092"):(DockPanel)F<Border>("Navigation092").Child;
        ziel.Children.Insert(0,suchfeld);
        F<TextBlock>("Suchhilfe").Text=kurz?"Einstellung suchen …      Strg+F":"Suchen …     Strg+F";
        var test=ziele091["Testen"].Zeile;
        ((Panel)test.Parent).Children.Remove(test);
        F<Grid>(kurz?"Unten092":"Kopf092").Children.Add(test);
        test.HorizontalAlignment=kurz?HorizontalAlignment.Left:HorizontalAlignment.Right;
        var fuss=F<TextBlock>("Fuss");
        fuss.Margin=new Thickness(kurz?177:0,0,0,0);fuss.MaxWidth=kurz?484:648;
        foreach(var z in ziele091.Values.Where(z=>z.Pfad=="Fotoordner"||z.Id=="Suche"||z.Id=="Dunkel"||z.Id=="Abbruch"||z.Id=="Speichern"||z.Id=="Testen"||z.Id=="Standard")){
            z.Info.Visibility=Sicht(!kurz);
            if(z.Stern!=null)z.Stern.Visibility=Sicht(!kurz);
        }
        OrdnerHinweis092();OrdnerTasten092();
        if(kurz)KurzLaden092();
        Groesse092(kurz);
        if(vorher)Vorschau();
        if(fenster.IsVisible){
            fenster.UpdateLayout();
            if(kurz)Combo("Stil092").Focus();else F<RadioButton>("Tab"+Reiter).Focus();
        }
    }
 }
}
