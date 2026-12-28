using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Lichtspielhaus {
 internal static partial class Pruefung {
    static T Feld094<T>(Window w,string id) where T:FrameworkElement {
        return Kinder091<T>(w).First(el=>el.Name==id);
    }
    static void Klick094(Window w,string id){
        var b=Feld094<Button>(w,id);Check(b.IsEnabled,id);
        b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    }
    // Exercise the real modal dialog, including cancellation and name validation.
    static void Dialog094(Window owner,Action start,Action<Window> handeln){
        Exception fehler=null;
        bool gezeigt=false;
        var op=owner.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle,new Action(delegate{
            var dlg=owner.OwnedWindows.OfType<Profilfenster094>().SingleOrDefault();
            if(dlg==null)return;
            gezeigt=true;
            try{dlg.UpdateLayout();handeln(dlg);}
            catch(Exception e){fehler=e;}
            finally{if(dlg.IsVisible)dlg.Close();}
        }));
        start();op.Abort();
        if(fehler!=null)throw new Exception("Profildialog",fehler);
        Check(gezeigt,"Dialog wurde erwartet");
    }
    static byte[] Zeiger094(int art,DateTime t,bool sichtbar,bool gleitend){
        var bild=new DrawingVisual();
        using(var dc=bild.RenderOpen())Analog094.Draw(dc,art,240,t,sichtbar,gleitend,true);
        var bmp=new RenderTargetBitmap(240,240,96,96,PixelFormats.Pbgra32);
        bmp.Render(bild);byte[] daten=new byte[240*240*4];bmp.CopyPixels(daten,960,0);
        return daten;
    }
    static void Uhrenpruefung094(){
        var t=new DateTime(2026,12,27,10,9,38);
        var b=new Beschriftung();b.Uhr.An=true;b.Datum.An=true;
        for(int art=1;art<=3;art++){
            b.Uhrdesign=art;
            var start=Zeiger094(art,t,true,true);
            Check(!start.SequenceEqual(Zeiger094(art,t.AddMilliseconds(450),true,true)),"Gleitender Zeiger "+art);
            Check(start.SequenceEqual(Zeiger094(art,t.AddMilliseconds(450),true,false)),"Tick innerhalb der Sekunde "+art);
            Check(!start.SequenceEqual(Zeiger094(art,t.AddSeconds(1),true,false)),"Nächster Tick "+art);
            Check(!start.SequenceEqual(Zeiger094(art,t,false,true)),"Zeiger abschaltbar "+art);
            foreach(int h in new[]{1080,2160,4320})foreach(double ratio in new[]{16.0/9,9.0/16})
            foreach(int groesse in new[]{5,50})foreach(int xy in new[]{0,50,100}){
                b.Durchmesser=groesse;b.Uhr.X=b.Uhr.Y=xy;
                var box=new Rect[5];var bild=new DrawingVisual();
                using(var dc=bild.RenderOpen())SchriftEbene.Malen(dc,b,h*ratio,h,t,box);
                Check(!box[0].IsEmpty&&box[0].Width>=h*groesse*.01-.01&&box[1].IsEmpty&&
                    new Rect(0,0,h*ratio,h).Contains(box[0]),"Uhr und Datum im Bild");
            }
        }
        Console.WriteLine("OK: Gerenderte Zeiger aller drei Modelle, analoge Uhr mit Datum bis 7680 × 4320 simuliert");
    }
    static void Neu094(string temp){
        Uhrenpruefung094();
        TestsAblage094.Run(temp);
        string ort=Directory.CreateDirectory(Path.Combine(temp,"Test094")).FullName;
        string path=Path.Combine(ort,"Optionen.xml"),warnung;
        File.WriteAllText(path,"<Optionen><Dunkel>false</Dunkel><Name>Cinematic</Name><Zoom>60</Zoom></Optionen>");
        var opt=Profilablage094.Laden(path,out warnung);
        var e=new Einstellungen(opt,path);
        var w=e.fenster;
        w.WindowStartupLocation=WindowStartupLocation.Manual;w.Left=w.Top=-19000;w.ShowActivated=false;w.ShowInTaskbar=false;
        Func<string,ComboBox> c=n=>(ComboBox)w.FindName(n);
        Action<string> klick=n=>{var b=(Button)w.FindName(n);Check(b.IsEnabled,n);b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));w.UpdateLayout();};
        Action<CheckBox> um=cb=>{cb.IsChecked=cb.IsChecked!=true;cb.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));};
        Action<string> haken=n=>um((CheckBox)w.FindName(n));
        Action<string> tab=n=>{((RadioButton)w.FindName(n)).IsChecked=true;w.UpdateLayout();};
        Action<string> foto=n=>FotoSpeichern((FrameworkElement)w.Content,Path.Combine(temp,n+".png"));
        Action speichern=()=>klick("Speichern");
        Action<Action<Window>> dialog=aktion=>Dialog094(w,speichern,aktion);
        Func<Window,TextBox> name=d=>Feld094<TextBox>(d,"Name094");
        try{
            e.Ansicht092(true);w.Show();w.UpdateLayout();
            Check(e.Werte().Dunkel,"Alte helle Konfiguration startet dunkel");
            haken("Dunkel");speichern();
            Check(!e.Werte().Dunkel&&!File.ReadAllText(path).Contains("<Dunkel")&&e.Werte().Eigene.Count==0,"Nur Oberfläche geändert");
            haken("Dunkel");
            c("Stil092").SelectedItem="Gallery";c("Stil092").SelectedItem="Cinematic";
            c("UhrKurz094").SelectedIndex=3;haken("Datum092");
            var stil=e.Werte().Schrift;
            Check(stil.Analog&&stil.Uhrdesign==3&&stil.Datum.An&&stil.Sekundenzeiger&&stil.Gleitend,"Schnellwahl Station");
            Warte(()=>e.buehne.Anzahl>0&&e.buehne.schrift!=null&&!e.buehne.schrift.Boxen[0].IsEmpty);
            var zeit=System.Diagnostics.Stopwatch.StartNew();
            Warte(()=>zeit.ElapsedMilliseconds>1050);
            foto("Uebersicht094");
            dialog(d=>{
                Check(name(d).Text=="Cinematic_01","Vorlage und Name");
                FotoSpeichern((FrameworkElement)d.Content,Path.Combine(temp,"Speichern094.png"));
                name(d).Text="cinematic";d.UpdateLayout();
                Check(!Feld094<Button>(d,"Anlegen094").IsEnabled,"Vorlage geschützt");
                Klick094(d,"Vorschlag094");Check(name(d).Text=="cinematic_01","Vorschlag nach Konflikt");
                name(d).Text="COM1";Check(!Feld094<Button>(d,"Anlegen094").IsEnabled,"Ungültiger Name");
                d.DialogResult=false;
            });
            Check(e.Werte().Eigene.Count==0&&Optionen.Lesen(path).Eigene.Count==0,"Abbruch ohne Schreibzugriff");
            dialog(d=>Klick094(d,"Anlegen094"));
            Check(e.Werte().Name=="Cinematic_01"&&e.Werte().Eigene.Single().Schrift.Analog,"Variante angelegt");
            klick("Anpassen092");
            Check(c("Uhrdesign094").IsVisible&&c("Uhrdesign094").SelectedIndex==3&&!c("Familie").IsVisible,"Analogeinstellungen");
            var szene=e.buehne;
            for(int i=1;i<=3;i++){
                c("Uhrdesign094").SelectedIndex=i;
                ((Slider)w.FindName("Durchmesser094")).Value=i==1?50:i==2?5:28;
                ((Slider)w.FindName("Alpha")).Value=i==2?10:100;
                e.Verschieben(i*10,8);
                w.UpdateLayout();
                Check(e.buehne==szene&&e.Werte().Schrift.Uhr.X==i*10&&e.Werte().Schrift.Uhr.Y==8,"Live-Position "+i);
                Check(!szene.schrift.Boxen[0].IsEmpty&&szene.schrift.Boxen[1].IsEmpty,"Gemeinsamer Anker");
                Check(e.Werte().Schrift.Durchmesser==(i==1?50:i==2?5:28)&&e.Werte().Schrift.Uhr.Deckkraft==(i==2?10:100),"Grenzwerte");
                foto("Uhr094-"+i);
            }
            haken("Sekundenzeiger094");Check(!c("Gleiten094").IsEnabled&&!e.Werte().Schrift.Sekundenzeiger,"Sekunden aus");
            haken("Sekundenzeiger094");c("Gleiten094").SelectedIndex=1;haken("Textschatten");
            haken("Uhrdatum094");Check(!e.Werte().Schrift.Datum.An,"Datum aus");haken("Uhrdatum094");
            dialog(d=>{
                Check(Feld094<CheckBox>(d,"Kopie094").IsChecked==false,"Aktualisieren vorausgewählt");
                FotoSpeichern((FrameworkElement)d.Content,Path.Combine(temp,"Aktualisieren094.png"));
                Klick094(d,"Anlegen094");
            });
            string ordner=Profilablage094.Ordner(path);
            var vorher=Einstellungen.Importieren(Directory.GetFiles(Path.Combine(ordner,"Sicherungen"),"*.xml").Single());
            var jetzt=Einstellungen.Importieren(Directory.GetFiles(ordner,"*.xml").Single());
            Check(vorher.Schrift.Gleitend&&vorher.Schrift.Uhr.Schatten&&!jetzt.Schrift.Gleitend&&!jetzt.Schrift.Uhr.Schatten&&jetzt.Schrift.Durchmesser==28,"Backup enthält vorigen Uhrenstand");
            c("Uhrdesign094").SelectedIndex=1;
            dialog(d=>{
                um(Feld094<CheckBox>(d,"Kopie094"));d.UpdateLayout();
                Check(name(d).Text=="Cinematic_02","Kopie fortlaufend");
                name(d).Text="Abend am See";Klick094(d,"Anlegen094");
            });
            Check(e.Werte().Eigene.Count==2&&e.Werte().Name=="Abend am See","Kopie mit eigenem Namen");
            klick("ZurStartseite");klick("Verwalten094");
            Check(((ListBox)w.FindName("Eigene")).IsVisible,"Profile erreichbar");
            Dialog094(w,()=>klick("Umbenennen094"),d=>{name(d).Text="Sommerabend";Klick094(d,"Anlegen094");});
            speichern();
            Check(File.Exists(Path.Combine(ordner,"Sommerabend.xml"))&&!File.Exists(Path.Combine(ordner,"Abend am See.xml")),"Umbenennen");
            foto("Profile094");
            string zip=Path.Combine(ort,"Profile.zip");
            Profilablage094.Zip(zip,new[]{e.Werte().Eigene[0],new Stil{Name="Cinematic_02"}});
            e.Import094(zip);
            Check(e.Werte().Eigene.Count==4&&e.Werte().Eigene[2].Name=="Cinematic_03"&&e.Werte().Eigene[3].Name=="Cinematic_02","ZIP bewahrt freie Originalnamen");
            klick("Loeschen");speichern();
            c("Profil").SelectedItem="Cinematic";Check(e.Werte().Zoom==60&&e.Werte().Name=="Cinematic","Originalprofil");
            ((Slider)w.FindName("Zoom")).Value=82;
            dialog(d=>{Check(name(d).Text=="Cinematic_03","Frei gewordene Nummer nach Zoomänderung");d.DialogResult=false;});
            c("Profil").SelectedItem="Cinematic";Check(e.Werte().Zoom==60,"Vorlage nach Abbruch unverändert");
            c("Profil").SelectedItem="Sommerabend";tab("Tab8");c("Uhrdesign094").SelectedIndex=0;
            Check(c("Familie").IsVisible&&!e.Werte().Schrift.Analog,"Digitaluhr");
            klick("ZurueckSchritt");klick("Wieder");
            Check(!e.Werte().Schrift.Analog,"Digital nach Wiederholen");
            dialog(d=>{um(Feld094<CheckBox>(d,"Kopie094"));d.UpdateLayout();Check(name(d).Text=="Sommerabend_01","Quelle nach Rückgängig");d.DialogResult=false;});
            var neu=Profilablage094.Laden(path,out warnung);
            Check(neu.Eigene.Count==3&&neu.Name=="Sommerabend"&&neu.Schrift.Uhrdesign==1&&neu.Dunkel,"Neustart");
            Console.WriteLine("OK: 0.9.4 Speicherdialog, Abbruch, Konflikte, Varianten, Bearbeitung, Backup, ZIP, Uhren und Dunkelstart");
        }finally{w.Close();}
    }
 }
}
