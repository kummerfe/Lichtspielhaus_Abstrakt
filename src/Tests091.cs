using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace Lichtspielhaus {
 internal static partial class Pruefung {
    static IEnumerable<T> Kinder091<T>(DependencyObject v) where T:DependencyObject{
        for(int i=0;i<VisualTreeHelper.GetChildrenCount(v);i++){
            var kind=VisualTreeHelper.GetChild(v,i);
            if(kind is T)yield return (T)kind;
            foreach(var k in Kinder091<T>(kind))yield return k;
        }
    }
    static void Komfort091(string temp){
        string datei=Path.Combine(temp,"Test091.xml");
        var opt=Stil.Vorlagen().Last().Kopie<Optionen>("Cinematic Gallery");opt.Film.Gesichter=false;
        var e=new Einstellungen(opt,datei);var w=e.fenster;
        w.WindowStartupLocation=WindowStartupLocation.Manual;w.Left=w.Top=-19000;w.ShowActivated=false;w.ShowInTaskbar=false;
        Action<Button> klick=b=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Action<string> taste=n=>klick((Button)w.FindName(n));
        Action<int> tab=i=>{((RadioButton)w.FindName("Tab"+i)).IsChecked=true;w.UpdateLayout();};
        Action<string> foto=t=>FotoSpeichern((FrameworkElement)w.Content,Path.Combine(temp,t+".png"));
        var suche=(TextBox)w.FindName("Suche");
        try{
            w.Show();w.UpdateLayout();
            Console.WriteLine("Ziele "+e.ziele091.Count+" / Sterne "+e.ziele091.Values.Count(z=>z.Stern!=null));
            var fehlt=e.ziele091.Keys.Where(k=>!Hilfetexte091.Texte.ContainsKey(k)&&!k.StartsWith("RouteDemo")).ToArray();
            Console.WriteLine("Ohne Text: "+String.Join(", ",fehlt));
            Warte(()=>e.buehne.Szenen>0);
            // Exercise the same ComboBoxItem template as the popup, without placing
            // a native drop-down on the user's display during an offscreen test.
            var modus=(ComboBox)w.FindName("Modus");
            var beispiel=new ComboBoxItem{Style=modus.ItemContainerStyle,Content=modus.Items[2],DataContext=modus.Items[2]};
            var probe=new ListBox{Width=350,Height=50,ItemsSource=new[]{beispiel}};
            var flaeche=(Grid)w.FindName("Arbeitsplatz091");flaeche.Children.Add(probe);
            w.UpdateLayout();
            var symbol=Kinder091<Button>(beispiel).Single();
            klick(symbol);w.UpdateLayout();
            Check(e.offen091==e.ziele091["Modus"]&&modus.SelectedIndex==5&&
                Kinder091<TextBlock>(e.hilfe091).Any(t=>t.Text=="Nur Collagen"),"Info direkt am Auswahlwert ohne Aktivierung");
            klick(symbol);flaeche.Children.Remove(probe);
            Check(e.offen091==null,"Auswahlhilfe schließen");
            var f1=new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(w),0,Key.F1){RoutedEvent=Keyboard.PreviewKeyDownEvent};
            w.RaiseEvent(f1);Check(f1.Handled&&e.offen091==e.ziele091["Tab0"],"Kontext mit F1");
            var esc=new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(w),0,Key.Escape){RoutedEvent=Keyboard.PreviewKeyDownEvent};
            w.RaiseEvent(esc);Check(esc.Handled&&e.offen091==null,"Escape schließt die Hilfe");
            var pause=Stopwatch.StartNew();Warte(()=>pause.ElapsedMilliseconds>1300);
            foto("Start");
            var watch=Stopwatch.StartNew();
            foreach(var begriff in new[]{"Zoom","Geschwindigkeit","Wiederholung","Doppelte Bilder","Schrift","Unscharf","3D","Ruckeln","Netzwerk","Gesicht","Zuschneiden","Uhr verschieben","Paralaxe","Dolly Zom","clock position","Deep Zoom","Dolly Zomm","Luma Fade","Bokeh","slow zoom","Continuous Zoom"}){
                var treffer=e.Finden091(begriff);
                Console.WriteLine(begriff+" -> "+String.Join(", ",treffer.Take(9).Select(t=>t.Titel)));
            }
            Console.WriteLine("Suchzeit der 21 Abfragen "+watch.ElapsedMilliseconds+" ms");
            for(int j=0;j<21;j++){
                tab(j);foto("Tab"+j);
                foreach(var ziel in e.ziele091.Values.Where(x=>x.Seite==j&&x.Feld.IsVisible)){
                    var b=ziel.Feld;
                    if(b.ActualWidth<16||b.ActualHeight<10||ziel.Info.ActualWidth<16)
                        Console.WriteLine("Platz "+ziel.Id+" "+b.ActualWidth+" x "+b.ActualHeight+" i="+ziel.Info.ActualWidth);
                }
            }
            tab(1);suche.Text="Zoom";foto("Suche");
            e.OeffneTreffer091(e.ergebnis091.First(x=>x.Ziel.Id=="Zoom"),false);
            Check(e.ziele091["Zoom"].Feld.IsVisible&&e.offen091==null,"Direktsprung");
            Warte(()=>e.buehne.Szenen>0);
            pause.Restart();Warte(()=>pause.ElapsedMilliseconds>1300);
            var tiefe=e.ziele091["Tiefe"];
            e.Springen091(tiefe,true,null);foto("Parallaxe");
            Check(e.offen091==tiefe,"Parallaxe-Hilfe");klick(tiefe.Info);Check(e.offen091==null,"Hilfe schließen");
            klick(tiefe.Stern);tab(20);foto("Favoriten");
            Check(e.Werte().Favoriten.SequenceEqual(new[]{"Tiefe"}),"Favorit");
            taste("ZurueckSchritt");Check(e.Werte().Favoriten.Count==0,"Favorit rückgängig");
            taste("Wieder");Check(e.Werte().Favoriten.Count==1,"Favorit wiederherstellen");
            tab(15);
            klick(e.ziele091["Zeit0"].Stern);e.Sortieren(0,2);
            Check((string)e.ziele091["Zeit2"].Stern.Content=="\uE735","Favorit folgt der Regiesortierung");
            klick(e.ziele091["Zeit2"].Stern);e.Sortieren(2,0);
            var einfach=(CheckBox)w.FindName("Einfach");einfach.IsChecked=true;einfach.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
            ((ComboBox)w.FindName("Modus")).SelectedIndex=0;
            suche.Text="Dolly Zoom";e.OeffneTreffer091(e.ergebnis091.First(x=>x.Ziel.Id=="Fx0"),false);
            foto("Abhaengigkeit");
            Check(e.offen091==e.ziele091["Fx0"]&&e.Werte().Modus==0,"Kein impliziter Moduswechsel");
            klick(Kinder091<Button>(e.hilfe091).Single(b=>b.Name=="Aktivieren091"));w.UpdateLayout();
            Check(e.Werte().Modus==5&&e.ziele091["Fx0"].Feld.IsVisible&&e.Werte().Einfach,"Freischalten im einfachen Modus");
            var tempo=(ComboBox)w.FindName("Tempo");tempo.SelectedIndex=0;
            e.Springen091(e.ziele091["Zoom"],false,null);w.UpdateLayout();
            var gesperrt=e.ziele091["Zoom"];
            Check(!gesperrt.Feld.IsEnabled&&gesperrt.Info.IsEnabled,"Hilfe trotz gesperrtem Regler");
            klick(Kinder091<Button>(e.hilfe091).Single(b=>b.Name=="Aktivieren091"));
            Check(gesperrt.Feld.IsEnabled&&e.offen091==null,"Bewegung einschalten");
            e.Springen091(e.ziele091["Kino:Film Grain"],true,null);w.UpdateLayout();foto("Kinohilfe");
            var zielposition=e.ziele091["Kino:Film Grain"].Feld.TranslatePoint(new Point(),(StackPanel)w.FindName("Seite19"));
            Check(zielposition.Y>0&&zielposition.Y<559,"Film Grain in den sichtbaren Bereich scrollen");
            tab(2);
            ((TextBox)w.FindName("NeuerName")).Text="Eigener Stil";((TextBox)w.FindName("Profilbeschreibung")).Text="Bergpanorama im Abendlicht";
            taste("Merken");Check(e.Finden091("Bergpanorama").Any(t=>t.Profil!=null&&t.Profil.Name=="Eigener Stil"),"Eigene Beschreibungen durchsuchbar");
            taste("Ersetzen");taste("Speichern");
            var neu=Optionen.Lesen(datei);
            Check(neu.Favoriten.Single()=="Tiefe"&&neu.Eigene.Single().Beschreibung=="Bergpanorama im Abendlicht","XML Favorit und Beschreibung");
            Check(File.ReadAllLines(Path.Combine(temp,"Suchverlauf.txt")).First()=="Dolly Zoom","Suchverlauf gespeichert");
            var pfad=Path.Combine(temp,"Stil091.xml");Einstellungen.Exportieren(pfad,neu);
            Check(Einstellungen.Importieren(pfad).Beschreibung==neu.Eigene.Single().Beschreibung&&!File.ReadAllText(pfad).Contains("Favoriten"),"Stil mit Beschreibung ohne Favoriten");
            Check(e.ziele091.Count>220&&fehlt.Length==0,"Individuelle Hilfetexte");
            Check(e.Finden091("Doppelte Bilder").Any(t=>t.Ziel.Id=="Dubletten"),"Duplikate");
            Check(e.Finden091("Uhr verschieben").Any(t=>t.Ziel.Id=="Senkrecht"),"Uhr verschieben");
            Check(e.Finden091("Dolly Zomm").Any(t=>t.Ziel.Id=="Fx0"),"Tippfehler");
            Check(e.Finden091("Deep Zoom").Any(t=>t.Option=="Deep Zoom"&&t.Ziel.Id=="Route"),"Kameraroute");
            Check(Stil.Vorlagen().Select(v=>Profilportraet.Fuer(v).Beschreibung).Distinct().Count()==25,"Profilbeschreibungen");
            var vorlagen=Stil.Vorlagen();var stand=e.Werte().Name;
            var dialog=new Profilvergleich(w,vorlagen,vorlagen.Last(),true,s=>false,(s,text)=>{}){
                WindowStartupLocation=WindowStartupLocation.Manual,Left=-18000,Top=-18000,ShowInTaskbar=false,ShowActivated=false
            };
            try{
                dialog.Show();dialog.UpdateLayout();
                if(!SystemParameters.ClientAreaAnimation)
                    foreach(var start in Kinder091<Button>(dialog).Where(b=>Convert.ToString(b.Content).Contains("Vorschau abspielen")).ToList())klick(start);
                Warte(()=>Kinder091<Buehne>(dialog).Count(b=>b.Anzahl>0)==2);
                pause.Restart();Warte(()=>pause.ElapsedMilliseconds>2450);
                FotoSpeichern((FrameworkElement)dialog.Content,Path.Combine(temp,"Profilgalerie.png"));
                Check(e.Werte().Name==stand&&dialog.Wahl==null,"Vergleich ohne Profilwechsel");
            }finally{dialog.Close();}
            Console.WriteLine("OK: Hilfe, Suche, Scrollen, Abhängigkeiten, Favoriten, Verlauf und eigene Profile");
        }finally{w.Close();}
    }
 }
}
