using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lichtspielhaus {
 internal static partial class Pruefung {
    static void Kompakt092(string temp){
        string path=Path.Combine(temp,"Test092.xml");
        var opt=Optionen.Lesen(path);
        opt.Film.Gesichter=false;
        opt.Favoriten.Add("Tiefe");
        opt.Regisseur.Reihe=new[]{3,1,2,0};
        opt.Schrift=new Beschriftung();opt.Schrift.Zweite.Inhalt="Bestehender Text";
        var e=new Einstellungen(opt,path);
        var w=e.fenster;
        w.WindowStartupLocation=WindowStartupLocation.Manual;w.Left=w.Top=-19000;w.ShowActivated=false;w.ShowInTaskbar=false;
        Func<string,FrameworkElement> el=n=>(FrameworkElement)w.FindName(n);
        Func<string,ComboBox> cb=n=>(ComboBox)el(n);
        Action<string> klick=n=>{((Button)el(n)).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));w.UpdateLayout();};
        Action<string> haken=n=>{var b=(CheckBox)el(n);b.IsChecked=!b.IsChecked;b.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));};
        Action<string> foto=t=>{
            var f=(FrameworkElement)w.Content;f.UpdateLayout();
            var pos=el("Speichern").TranslatePoint(new Point(el("Speichern").ActualWidth,0),f);
            Console.WriteLine(t+" "+f.ActualWidth+" x "+f.ActualHeight+" Speichern rechts "+pos.X);
            Check(pos.X>f.ActualWidth*.91&&pos.X<=f.ActualWidth,"Speichern im Fenster");
            var bild=new System.Windows.Media.Imaging.RenderTargetBitmap((int)f.ActualWidth,(int)f.ActualHeight,96,96,System.Windows.Media.PixelFormats.Pbgra32);
            bild.Render(f);var png=new System.Windows.Media.Imaging.PngBitmapEncoder();png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bild));
            using(var str=File.Create(Path.Combine(temp,t+".png")))png.Save(str);
        };
        Action<int> warten=ms=>{var sw=Stopwatch.StartNew();Warte(()=>sw.ElapsedMilliseconds>=ms);};
        try{
            e.Ansicht092(true);w.Show();w.UpdateLayout();
            Warte(()=>e.buehne.Anzahl>0);warten(900);
            Func<string,string> farbe=k=>w.Resources["LS"+k].ToString();
            Check(e.Werte().Dunkel&&el("Dunkel").IsVisible&&farbe("Base")=="#FF13202B"&&farbe("Surface")=="#FF202F3C"&&farbe("Accent")=="#FF7DE0CC","Früheres Dunkelblau und Türkis beim Erststart");
            foto("Uebersicht");
            var szene=e.buehne;
            haken("Dunkel");w.UpdateLayout();
            Check(!e.Werte().Dunkel&&farbe("Base")=="#FFF4F6F8"&&farbe("Surface")=="#FFFFFFFF"&&szene==e.buehne,"Hell ohne Neustart der Vorschau");
            foto("Hell");
            klick("Speichern");Check(Optionen.Lesen(path).Dunkel&&!e.Werte().Dunkel&&!File.ReadAllText(path).Contains("<Dunkel>"),"Hell gilt nur in dieser Sitzung");
            Check(e.Finden091("Oberflächenfarbe").Any(t=>t.Ziel.Id=="Dunkel"),"Suche nach Oberflächenfarbe");
            Check(el("Kompakt092").IsVisible&&!el("Tab0").IsVisible&&el("Suche").IsVisible&&el("Speichern").IsVisible&&el("Testen").IsVisible,"Startseite");
            Check(cb("Stil092").Items.Count==5&&cb("Stil092").SelectedItem as string=="Cinematic Gallery","Fünf Favoriten");
            Check(e.Werte().Regisseur.Reihe.SequenceEqual(opt.Regisseur.Reihe)&&e.Werte().Favoriten.SequenceEqual(opt.Favoriten),"Bestehende Einstellungen");
            klick("Info092");Check(e.offen091!=null&&e.hilfe091.IsVisible,"Profilhilfe");klick("Info092");Check(e.offen091==null,"Profilhilfe schließen");
            var erste=e.buehne;
            klick("Erweitert092");warten(240);foto("Erweitert");
            Check(el("Dunkel").IsVisible&&!e.Werte().Dunkel&&farbe("Base")=="#FFF4F6F8","Hell bleibt in Erweitert erhalten");
            Check(!e.kompakt&&el("Tab0").IsVisible&&el("ZurStartseite").IsVisible,"Wechsel zu Erweitert");
            klick("ZurStartseite");warten(300);Check(e.buehne==erste&&e.buehne.Anzahl>0,"Vorschau teilen");
            var suche=(TextBox)el("Suche");suche.Text="Uhr verschieben";foto("SucheKlein");
            Check(e.suche091.IsVisible&&e.ergebnis091.Any(t=>t.Ziel.Id=="Position"),"Suchergebnis Uhr");
            e.OeffneTreffer091(e.ergebnis091.First(x=>x.Ziel.Id=="Position"),false);
            Check(!e.kompakt&&el("Position").IsVisible,"Sprung zum Ankerpunkt");
            klick("ZurStartseite");
            haken("Uhr092");haken("Datum092");((TextBox)el("Text092")).Text="Winter in Wien";
            var schrift=e.Werte().Schrift;
            Check(schrift.Uhr.An&&schrift.Datum.An&&schrift.Titel.An&&schrift.Text=="Winter in Wien"&&schrift.Zweite.Inhalt=="Bestehender Text","Text bearbeiten");
            klick("Anpassen092");Check(el("EigenerText").IsVisible&&((TextBox)el("EigenerText")).Text==schrift.Text,"Schrift bearbeiten");
            cb("Position").SelectedIndex=7;haken("Dunkel");
            klick("ZurStartseite");warten(240);foto("Dunkel");
            haken("Datum092");haken("Titel092");Check(e.Werte().Schrift.Uhr.An&&!e.Werte().Schrift.Datum.An&&!e.Werte().Schrift.Titel.An,"Schalter getrennt");
            haken("Titel092");
            foreach(string name in new[]{"Gallery","Infinity Gallery","Living Collage","Cinematic Memories","Cinematic Gallery"}){
                cb("Stil092").SelectedItem=name;
                Check(e.Werte().Name==name&&e.Werte().Schrift.Text=="Winter in Wien","Profilwechsel "+name);
            }
            cb("Tempo092").SelectedItem="Dezent";Check(e.Werte().Tempo==1&&e.Werte().Bewegung,"Bewegung ändern");
            var eingabe=(TextBox)el("Pfad");
            eingabe.Text="Kein Ordner";klick("Hinzufuegen");Check(e.Werte().Ordner.Count==0,"Fehleingabe");
            var ordner=Directory.CreateDirectory(Path.Combine(temp,"Bilder")).FullName;
            eingabe.Text=ordner;klick("Hinzufuegen");Warte(()=>e.Werte().Ordner.Contains(ordner));
            Check(el("Entfernen").IsVisible,"Ordner wählen");foto("Ordner");
            var list=(ListBox)el("Ordner");
            var row=(ListBoxItem)list.ItemContainerGenerator.ContainerFromIndex(0);
            Check(row.IsVisible&&row.ActualHeight>=16&&row.ActualWidth<=list.ActualWidth&&list.ActualHeight>=row.ActualHeight,"Langer Ordnerpfad passt ins Fenster");
            Dialog094(w,()=>klick("Speichern"),d=>Klick094(d,"Anlegen094"));var geladen=Optionen.Lesen(path);
            Check(geladen.Dunkel&&farbe("Base")=="#FF13202B","Dunkel über Erweitert eingestellt und gespeichert");
            Console.WriteLine("OK: Farben 0.7, Umschalten, Vorschau, Suche, Speichern und erneutes Laden");
            Check(geladen.Ordner.SequenceEqual(new[]{ordner})&&geladen.Schrift.Text=="Winter in Wien"&&geladen.Schrift.Titel.Y==100&&geladen.Schrift.Titel.X==0&&geladen.Schrift.Uhr.An&&!geladen.Schrift.Datum.An&&geladen.Favoriten.Contains("Tiefe"),"Speichern und wieder öffnen");
            klick("Entfernen");Check(!el("Entfernen").IsVisible&&e.Werte().Ordner.Count==0&&Directory.Exists(ordner),"Nur Eintrag entfernen");
            klick("Erweitert092");klick("ZurStartseite");
            cb("Stil092").SelectedItem="Cinematic Gallery";warten(600);Warte(()=>e.buehne.Anzahl>0);warten(950);foto("Text");
            if(!Tiefenbild09.Verfuegbar)Check(!Tiefenbild09.Vorbereiten(Kacheln09(1)[0]),"Ohne Modell");
            Console.WriteLine("OK: Kompakt, Wechsel, Suche, fünf Stile, Tempo, Text/Wiedergabe, Ordner, Speichern, Modell vorhanden="+Tiefenbild09.Verfuegbar);
        }finally{w.Close();}
        string alt=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Test091.xml");
        if(File.Exists(alt)){
            var eAlt=new Einstellungen(Optionen.Lesen(alt),path);
            var f=eAlt.fenster;f.WindowStartupLocation=WindowStartupLocation.Manual;f.Left=f.Top=-19000;f.ShowActivated=false;f.ShowInTaskbar=false;
            try{
                eAlt.Ansicht092(true);f.Show();f.UpdateLayout();
                Check((string)((ComboBox)f.FindName("Stil092")).SelectedItem=="Eigener Stil","Altes Profil");
                ((Button)f.FindName("Speichern")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                var neu=Optionen.Lesen(path);
                Check(neu.Dunkel==Optionen.Lesen(alt).Dunkel&&neu.Eigene.Single().Beschreibung=="Bergpanorama im Abendlicht"&&neu.Favoriten.Contains("Tiefe")&&neu.Zoom==80&&neu.Einfach&&neu.Name=="Eigener Stil","Import und erneutes Speichern aus 0.9.1");
                Console.WriteLine("OK: 0.9.1 Testkonfiguration geladen und als 0.9.4 gespeichert");
            }finally{f.Close();}
        }
    }
 }
}
