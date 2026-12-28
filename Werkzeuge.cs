using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Lichtspielhaus {
 internal partial class Editor {
    void Seite(int n){
        if(kleinmodus)Minimal();Halt();seite=n;F<ScrollViewer>("Scroller").ScrollToHome();Tools();
    }
    void Titel(string text){
        var head=new DockPanel();
        if(seite!=0){
            var back=Knopf("","\uE72B",()=>Seite(0),"Frei","Zurück zur Gestaltung");DockPanel.SetDock(back,Dock.Left);Add(head,back,0,0,7);
        }
        Add(head,T(text,22,"Ink",true));Add(Ecke,head,0,0,0,6);Linie();
    }
    void Linie(){var l=new Border{Height=1};l.SetResourceReference(Border.BackgroundProperty,"Rand");Add(Ecke,l,0,10,0,10);}
    void Label(string t){Add(Ecke,T(t,16,"Ink",true),0,6,0,9);}
    void Notiz(string t){Add(Ecke,T(t,13,"Text"),0,6,0,9);}
    void Option(string text,bool wert,Action<bool> aktion){
        var c=new CheckBox{Content=text,IsChecked=wert};c.Click+=delegate{Halt();Merken();aktion(c.IsChecked==true);NeuZeichnen();};
        Ecke.Children.Add(c);
    }
    Button Zeile(string text,string icon,Action klick){
        var b=Knopf(text,icon,klick,"Frei");b.HorizontalContentAlignment=HorizontalAlignment.Left;b.Padding=new Thickness(3,10,5,10);
        var g=new Grid();var inner=(StackPanel)b.Content;b.Content=null;g.Children.Add(inner);
        var t=T("\uE76C",13,"Text");t.FontFamily=new FontFamily("Segoe MDL2 Assets");t.HorizontalAlignment=HorizontalAlignment.Right;g.Children.Add(t);
        b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.Content=g;Add(Ecke,b);return b;
    }
    void Regler(string name,double wert,int min,int max,string suffix,Action<int> aktion){
        var l=new DockPanel();
        var val=T(wert.ToString("0")+suffix,14,"Mint",true);DockPanel.SetDock(val,Dock.Right);l.Children.Add(val);l.Children.Add(T(name));
        Add(Ecke,l,0,7,0,5);
        var r=new Slider{Minimum=min,Maximum=max,TickFrequency=1,IsSnapToTickEnabled=true,Value=wert,IsMoveToPointEnabled=true,ToolTip=name};
        r.SetResourceReference(Control.ForegroundProperty,"Mint");
        bool drin=false;
        r.PreviewMouseDown+=delegate{Halt();Merken();drin=true;};
        r.LostMouseCapture+=delegate{drin=false;};
        r.ValueChanged+=delegate{Halt();if(!drin)Merken();int n=(int)Math.Round(r.Value);val.Text=n+suffix;aktion(n);NeuZeichnen();};
        Add(Ecke,r,0,0,0,6);
    }
    void Auswahl(string[] namen,int wert,Action<int> klick){
        var g=new UniformGrid{Rows=1};
        for(int i=0;i<namen.Length;i++){
            int n=i;var b=Knopf(namen[i],"",()=>{Halt();Merken();klick(n);NeuZeichnen();Tools();},n==wert?"Spezial":"");
            b.FontSize=13;b.Padding=new Thickness(1,7,1,7);Add(g,b,1,0,1);
        }Add(Ecke,g,0,0,0,9);
    }
    void Layouts(){
        Label("Aufteilung");
        var g=new UniformGrid{Rows=1};
        for(int j=1;j<=3;j++){
            int n=j;
            var b=Knopf("","",()=>Layoutzahl(n),P.Szene.Anzahl==j?"Spezial":"");
            var inner=new StackPanel();
            var icon=new Canvas{Width=39,Height=24,HorizontalAlignment=HorizontalAlignment.Center};
            foreach(var r in Tafel.Layout(39,24,j,0,0)){
                var feld=new Border{Width=r.Width-2,Height=r.Height-2,CornerRadius=new CornerRadius(1.7)};
                feld.SetResourceReference(Border.BackgroundProperty,j==P.Szene.Anzahl?"Mint":"Text");
                Canvas.SetLeft(feld,r.X+1);Canvas.SetTop(feld,r.Y+1);icon.Children.Add(feld);
            }
            Add(inner,icon,0,1,0,5);
            var tt=T(new[]{"Einzelbild","Duo","Trio"}[n-1],13,j==P.Szene.Anzahl?"Mint":"Ink",true);tt.HorizontalAlignment=HorizontalAlignment.Center;
            Add(inner,tt);b.Content=inner;b.Padding=new Thickness(2,8,2,8);
            System.Windows.Automation.AutomationProperties.SetName(b,tt.Text);
            if(n==P.Szene.Anzahl)b.SetResourceReference(Control.BorderBrushProperty,"Mint");
            Add(g,b,j==1?0:4,0,j==3?0:4);
        }
        Add(Ecke,g,0,1,0,10);
    }
    public async void Layoutzahl(int n){
        if(n==P.Szene.Anzahl||block)return;
        Halt();Merken();P.Szene.Anzahl=n;
        if(bilder.Quelle.Fotos.Count<n)Info("Für diese Aufteilung werden "+n+" verschiedene Fotos benötigt.");
        await Aktiviere(true);Tools();
    }
    static string[] stile={"Pur","Museum","Nachklang"};
    void Stil(Szene s,int n){
        bool panelUhr=s.Stil==2&&s.UhrX>.68;
        s.Stil=n;
        if(n==2){
            bool quer=stage.W>=stage.H;
            s.UhrX=quer?.88:.50;s.UhrY=quer?.34:.95;
            if(quer&&s.UhrGroesse==17)s.UhrGroesse=27;
            if(s.Uhr==1)s.Uhr=2;
        }else if(panelUhr){s.UhrX=.055;s.UhrY=.875;if(s.UhrGroesse==27)s.UhrGroesse=17;}
    }
    void Stile(){
        Label("Stimmung");
        for(int i=0;i<3;i++){
            int n=i;bool an=P.Szene.Stil==n;
            var b=Knopf("","",()=>{stiltest=-1;Halt();Merken();Stil(P.Szene,n);NeuZeichnen();Tools();},an?"Spezial":"Frei","Mit der Maus ausprobieren, mit Klick übernehmen");
            b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.Padding=new Thickness(8,6,8,6);
            var k=new DockPanel();
            if(an){var t=T("\uE73E",16,"Mint");t.FontFamily=new FontFamily("Segoe MDL2 Assets");DockPanel.SetDock(t,Dock.Right);k.Children.Add(t);}
            if(aktuell!=null&&aktuell.Fotos.Length>0){
                var bild=new Image{Width=i==2?35:52,Height=32,Stretch=Stretch.UniformToFill,Source=aktuell.Fotos[0]};
                RenderOptions.SetBitmapScalingMode(bild,BitmapScalingMode.HighQuality);
                var bord=new Border{Width=58,Height=37,Child=bild,Background=i==1?Brushes.FloralWhite:i==2?new SolidColorBrush(Color.FromRgb(181,156,132)):Brushes.Transparent};
                if(i==2)bild.HorizontalAlignment=HorizontalAlignment.Left;
                Add(k,bord,0,0,12);
            }
            Add(k,T(stile[n],15,an?"Mint":"Ink",an));b.Content=k;System.Windows.Automation.AutomationProperties.SetName(b,stile[n]);
            b.MouseEnter+=delegate{
                if(aktuell==null||block||an||(spiel!=null&&spiel.Aktiv))return;
                stiltest=n;var test=aktuell.Kopie();Stil(test.S,n);stage.Anzeige(test,false,false,0);Info("Anprobe  ·  "+stile[n],1200);
            };
            b.MouseLeave+=delegate{if(stiltest==n){stiltest=-1;NeuZeichnen();F<Border>("Hinweis").Visibility=Visibility.Collapsed;}};
            Add(Ecke,b,0,1,0,1);
        }
        if(P.Szene.Stil==1)Regler("Rahmenbreite",P.Szene.Rahmen,0,10," %",n=>P.Szene.Rahmen=n);
        if(P.Szene.Stil==2)Notiz("Die Farbflächen folgen dem ersten Bild. Ziehe die Uhr an die gewünschte Stelle.");
    }
    TextBox suchfeld;
    void Tools(){
        if(weg||bilder==null)return;
        Ecke.Children.Clear();var s=P.Szene;
        if(seite==0){
            Titel("Gestaltung");Layouts();Stile();Linie();
            Option("Sanfte Kamerafahrt",s.Bewegung,v=>P.Szene.Bewegung=v);
            Option("Ganzes Foto einpassen",s.Ganz,v=>P.Szene.Ganz=v);
            Linie();
            Zeile("Uhr & Text","\uE823",()=>Seite(1));
            Zeile("Szenen  ·  "+P.Szenen.Count,"\uE8B6",()=>{Seite(2);szeneLeiste=true;start=0;Streifen();});
            Zeile("Meine Fotos","\uEB9F",()=>{Seite(4);szeneLeiste=false;start=0;Streifen();});
            Add(Ecke,Knopf("Neu mischen","\uE8B1",()=>{bilder.Neustart();Weiter();},"","Die Rahmen neu befüllen"),0,9);
        }else if(seite==1){
            Titel("Uhr & Text");Label("Uhr");
            string[] arten={"Aus","Digital","Elegance","Minimal","Station"};
            for(int i=0;i<arten.Length;i++){
                int n=i;var b=Knopf(arten[i],n==s.Uhr?"\uE73E":"",()=>{Halt();Merken();P.Szene.Uhr=n;NeuZeichnen();Tools();},n==s.Uhr?"Spezial":"Frei");
                b.HorizontalContentAlignment=HorizontalAlignment.Left;
                if(n>1){
                    var panel=(StackPanel)b.Content;var g=new DrawingGroup();using(var dc=g.Open())Analog094.Draw(dc,n-1,64,new DateTime(2026,1,1,10,9,36),true,true,true);
                    panel.Children.Insert(0,new Image{Source=new DrawingImage(g),Width=30,Height=30,Margin=new Thickness(0,0,10,0)});
                }Add(Ecke,b,0,1);
            }
            if(s.Uhr>0){
                Regler("Größe",s.UhrGroesse,7,32," %",n=>P.Szene.UhrGroesse=n);
                Option("Datum anzeigen",s.Datum,v=>P.Szene.Datum=v);
                if(s.Uhr>1)Option("Gleitender Sekundenzeiger",s.Sekunde,v=>P.Szene.Sekunde=v);
            }
            Linie();Label("Eigener Text");
            var box=new TextBox{Text=s.Text,MaxLength=150,MinHeight=43,TextWrapping=TextWrapping.Wrap,ToolTip="Text eingeben und in der Vorschau verschieben"};
            bool textEdit=false;box.TextChanged+=delegate{if(!textEdit){Merken();textEdit=true;}P.Szene.Text=box.Text;NeuZeichnen();};box.LostKeyboardFocus+=delegate{textEdit=false;};
            Add(Ecke,box);
            Regler("Schriftgröße",s.TextGroesse,2,12," %",n=>P.Szene.TextGroesse=n);
            Notiz("Uhr und Text kannst du direkt im Bild verschieben.");
        }else if(seite==2){
            Titel("Szenen");
            Label(s.Name);
            Add(Ecke,Knopf("Neue Szene","\uE710",()=>Kopie(true),"Spezial"),0,1,0,6);
            Add(Ecke,Knopf("Umbenennen","\uE70F",Umbenennen),0,1,0,6);
            var positions=new UniformGrid{Rows=1};
            var frueher=Knopf("Früher","\uE76B",()=>Sortiere(-1));frueher.IsEnabled=P.Aktiv>0;
            var spaeter=Knopf("Später","\uE76C",()=>Sortiere(1));spaeter.IsEnabled=P.Aktiv<P.Szenen.Count-1;
            Add(positions,frueher,0,0,3);Add(positions,spaeter,3);Add(Ecke,positions,0,0,0,5);
            var del=Knopf("Szene entfernen","\uE74D",EntferneSzene);del.IsEnabled=P.Szenen.Count>1;Add(Ecke,del);
            Linie();Zeit();
            Notiz("Ziehe die Szenen unten in die gewünschte Reihenfolge. Die Wiedergabe wechselt bei jedem Durchlauf die Fotos.");
            Zeile("Fotostreifen einblenden","\uEB9F",()=>{szeneLeiste=false;start=0;Seite(0);Streifen();});
        }else if(seite==3){
            Titel("Erweitert");Zeit();
            Option("Zufällige Reihenfolge",P.Mischen,v=>{P.Mischen=v;bilder.Zufall=v;bilder.Neustart();});
            Linie();Add(Ecke,Knopf("In Windows auswählen","\uE7F4",Aktivieren,"Spezial"));Linie();Label("Projekt");
            Add(Ecke,Knopf("Kopie speichern","\uE74E",Export),0,1,0,6);
            Add(Ecke,Knopf("Projekt öffnen","\uE8E5",Oeffnen));
            Notiz("Die Projektdatei enthält Quellen, Ausschnitte und Szenen. Deine Fotos bleiben am ursprünglichen Speicherort.");
            Linie();Zeile("Fotos verwalten","\uE8B7",()=>Seite(4));
            Notiz("Mausrad zum Zoomen, Ziehen zum Verschieben, Doppelklick zum Zurücksetzen. Mit Umschalt und Ziehen tauschst du zwei Rahmen.");
            Notiz("F11 startet das Vollbild. Mit Esc kehrst du zurück. Strg+Z macht eine Änderung rückgängig.");
        }else{
            Titel("Meine Fotos");
            Label("Fotostreifen filtern");
            suchfeld=new TextBox{Text=filter,ToolTip="Teil des Dateinamens eingeben",MaxLength=150};
            suchfeld.TextChanged+=delegate{filter=suchfeld.Text;szeneLeiste=false;start=0;Streifen();};
            Add(Ecke,suchfeld);Notiz("Suche nach Dateinamen. Die Wiedergabe behält alle gewählten Fotos.");
            Linie();
            Add(Ecke,Knopf("Ordner hinzufügen","\uE8B7",Ordner,"Spezial"),0,1,0,5);
            Add(Ecke,Knopf("Fotos hinzufügen","\uE710",Dateien));
            var sub=new CheckBox{Content="Unterordner einbeziehen",IsChecked=P.Unterordner};sub.Click+=delegate{Merken();F<CheckBox>("Rekursiv").IsChecked=P.Unterordner=sub.IsChecked==true;NeuLesen();};
            Ecke.Children.Add(sub);
            Add(Ecke,Knopf("Aktualisieren","\uE72C",NeuLesen));Linie();
            Label("Quellen  ·  "+P.Quellen.Count);
            var liste=new ListBox{Height=157,DisplayMemberPath="",ItemsSource=P.Quellen.Select(x=>new ListBoxItem{Content=System.IO.Path.GetFileName(x)==""?x:System.IO.Path.GetFileName(x),ToolTip=x}).ToList()};
            liste.SetResourceReference(Control.BackgroundProperty,"Eingabe");liste.SetResourceReference(Control.ForegroundProperty,"Ink");liste.SetResourceReference(Control.BorderBrushProperty,"Rand");
            Add(Ecke,liste);
            var del=Knopf("Quelle entfernen","\uE74D",()=>{if(liste.SelectedIndex>=0){Merken();P.Quellen.RemoveAt(liste.SelectedIndex);NeuLesen();}});del.IsEnabled=false;
            liste.SelectionChanged+=delegate{del.IsEnabled=liste.SelectedIndex>=0;};Add(Ecke,del,0,6);
            if(P.Aus.Count>0)Add(Ecke,Knopf("Alle wieder zeigen ("+P.Aus.Count+")","",()=>{Merken();P.Aus.Clear();NeuLesen();}),0,6);
            Notiz("Rechtsklick auf ein Vorschaubild blendet es aus dem Projekt aus. Originale bleiben unverändert.");
            if(bilder.Quelle.Fehler>0||bilder.Fehler>0)Notiz("Nicht erreichbare Quellen: "+bilder.Quelle.Fehler+"   ·   Nicht lesbar: "+bilder.Fehler);
        }
    }
    void Zeit(){
        Label("Wiedergabe");
        Regler("Anzeigedauer",P.Szene.Dauer,4,120," s",n=>P.Szene.Dauer=n);
        Label("Überblendung");
        Auswahl(new[]{"Aus","Kurz","Sanft"},P.Szene.Wechsel,n=>P.Szene.Wechsel=n);
    }
    string NameDialog(string titel,string vorgabe,bool umbenennen){
        var panel=new StackPanel{Margin=new Thickness(25)};
        var dlg=new Window{Width=470,Title=titel,Content=panel,Owner=W,WindowStartupLocation=WindowStartupLocation.CenterOwner,ResizeMode=ResizeMode.NoResize,
            SizeToContent=SizeToContent.Height,Background=W.Background,Foreground=W.Foreground,FontFamily=W.FontFamily,Icon=W.Icon,ShowInTaskbar=false};
        foreach(object key in W.Resources.Keys)dlg.Resources[key]=W.Resources[key];
        Add(panel,T(titel,24,"Ink",true));Add(panel,T("Die Gestaltung bleibt erhalten. Die Fotos wechseln weiter.",15,"Text"),0,12,0,20);
        Add(panel,T("Name der Szene",14,"Ink",true),0,0,0,7);
        var input=new TextBox{Text=vorgabe,MaxLength=45};Add(panel,input);
        var msg=T("",13,"Text");Add(panel,msg,0,5);
        var row=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};Add(panel,row,0,16);
        var no=Knopf("Abbrechen","",()=>dlg.DialogResult=false);no.IsCancel=true;Add(row,no);
        var yes=Knopf("Übernehmen","\uE73E",()=>dlg.DialogResult=true,"Haupt");yes.IsDefault=true;Add(row,yes,10);
        Action pruefe=delegate{string t=input.Text.Trim();yes.IsEnabled=t.Length>0&&!P.Szenen.Any(x=>(!umbenennen||x!=P.Szene)&&string.Equals(x.Name,t,StringComparison.CurrentCultureIgnoreCase));msg.Text=yes.IsEnabled?"":"Bitte einen freien Namen wählen.";};
        input.TextChanged+=delegate{pruefe();};pruefe();
        dlg.Loaded+=delegate{input.SelectAll();input.Focus();};
        return dlg.ShowDialog()==true?input.Text.Trim():null;
    }
    async void Kopie(bool frei){
        if(aktuell==null)return;Halt();
        string n=NameDialog(frei?"Neue Szene":"Genau so!  ·  Szene übernehmen",P.Vorschlag(frei?"Szene":stile[P.Szene.Stil]),false);if(n==null)return;
        Merken();var s=P.Szene.Kopie();s.Name=n;
        if(!frei&&P.Szenen.Count==1&&P.Szene.Name=="Meine Galerie")P.Szenen[0]=s;
        else {P.Szenen.Add(s);P.Aktiv=P.Szenen.Count-1;}
        voriges.Clear();start=(P.Aktiv/4)*4;szeneLeiste=true;Seite(2);
        if(frei)await Aktiviere(false);else NeuZeichnen();
        Streifen();if(!frei)Speichere();
    }
    void Sortiere(int delta){
        Halt();Merken();P.Verschiebe(P.Aktiv,P.Aktiv+delta);start=P.Aktiv/ProSeite*ProSeite;
        Tools();Streifen();
    }
    void Umbenennen(){var n=NameDialog("Szene umbenennen",P.Szene.Name,true);if(n==null)return;Merken();P.Szene.Name=n;Tools();Streifen();}
    async void EntferneSzene(){
        Halt();if(P.Szenen.Count<=1)return;Merken();P.Szenen.RemoveAt(P.Aktiv);P.Normal();voriges.Clear();await Aktiviere(true);Tools();Streifen();
    }
 }
}
