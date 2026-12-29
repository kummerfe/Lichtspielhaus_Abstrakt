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
        if(kleinmodus)Minimal();
        if(seite==5&&n!=5)AnprobeEnde();
        if(seite!=5&&n==5){profilgruppe=0;profilwahl=null;}
        Halt();seite=n;F<ScrollViewer>("Scroller").ScrollToHome();Tools();
    }
    void Titel(string text){
        var head=new DockPanel();
        if(seite!=0){
            bool detail=seite==1||seite>=6&&seite!=13&&seite!=15;
            var back=Knopf("","\uE72B",()=>Seite(seite==13?5:detail?15:0),"Frei",seite==13?"Zurück zu Vorlagen":detail?"Zurück zur Anpassung":"Zurück zur Gestaltung");DockPanel.SetDock(back,Dock.Left);Add(head,back,0,0,7);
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
    void Regler(string name,double wert,int min,int max,string suffix,Action<int> aktion,double faktor=1){
        var l=new DockPanel();
        Func<double,string> anzeige=x=>(x*faktor).ToString(faktor==1?"0":"0.0",System.Globalization.CultureInfo.GetCultureInfo("de-AT"))+suffix;
        var val=T(anzeige(wert),14,"Mint",true);DockPanel.SetDock(val,Dock.Right);l.Children.Add(val);l.Children.Add(T(name));
        Add(Ecke,l,0,7,0,5);
        var r=new Slider{Minimum=min,Maximum=max,TickFrequency=1,IsSnapToTickEnabled=true,Value=wert,IsMoveToPointEnabled=true,ToolTip=name};
        r.SetResourceReference(Control.ForegroundProperty,"Mint");
        bool drin=false;
        r.PreviewMouseDown+=delegate{Halt();Merken();drin=true;};
        r.LostMouseCapture+=delegate{drin=false;};
        r.ValueChanged+=delegate{Halt();if(!drin)Merken();int n=(int)Math.Round(r.Value);val.Text=anzeige(n);aktion(n);NeuZeichnen();};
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
        var label=Knopf("Aufteilung","\uE8A7",()=>Seite(6),"Frei","Anzahl und dynamische Collage einstellen");
        label.Padding=new Thickness(1,3,3,3);label.HorizontalContentAlignment=HorizontalAlignment.Left;
        Add(Ecke,label);
        var g=new UniformGrid{Rows=1};var s=P.Szene;
        for(int j=1;j<=4;j++){
            int n=j==4?Math.Max(4,s.Anzahl):j;
            bool an=n==s.Anzahl;
            var b=Knopf("","",()=>{if(n>=4)Seite(6);else Layoutzahl(n);},an?"Spezial":"","Anzahl der Fotos wählen");
            var inner=new StackPanel();
            var icon=new Canvas{Width=39,Height=24,HorizontalAlignment=HorizontalAlignment.Center};
            foreach(var r in Tafel.Layout(39,24,n,0,0)){
                var feld=new Border{Width=Math.Max(1,r.Width-2),Height=Math.Max(1,r.Height-2),CornerRadius=new CornerRadius(1.3)};
                feld.SetResourceReference(Border.BackgroundProperty,an?"Mint":"Text");
                Canvas.SetLeft(feld,r.X+1);Canvas.SetTop(feld,r.Y+1);icon.Children.Add(feld);
            }
            Add(inner,icon,0,1,0,4);
            var tt=T(j<4?new[]{"Einzelbild","Duo","Trio"}[n-1]:an?(s.Dynamisch?s.Minimum+"–":"")+n:"4–10",12,an?"Mint":"Ink",true);
            tt.HorizontalAlignment=HorizontalAlignment.Center;
            Add(inner,tt);b.Content=inner;b.Padding=new Thickness(0,7,0,7);
            System.Windows.Automation.AutomationProperties.SetName(b,j==4?"4–10 Fotos":tt.Text);
            if(an)b.SetResourceReference(Control.BorderBrushProperty,"Mint");
            Add(g,b,j==1?0:2,0,j==4?0:2);
        }
        Add(Ecke,g,0,1,0,8);
    }
    public async void Layoutzahl(int n){
        if(block||n<1||n>Szene.Limit)return;
        Halt();
        if(n==P.Szene.Anzahl&&!(seite==15&&P.Szene.Dynamisch))return;
        Merken();var s=P.Szene;s.Anzahl=n;s.Minimum=Math.Min(n,s.Minimum);
        if(n==1||seite==15)s.Dynamisch=false;
        if(bilder.Quelle.Fotos.Count<n)Info("Für diese Aufteilung werden "+n+" verschiedene Fotos benötigt.");
        await Aktiviere(true);Tools();if(szeneLeiste)Streifen();
    }
    static readonly string[] stile={"Pur","Museum","Nachklang Classic","Nachklang Mosaic"};
    void Stil(Szene s,int n){
        bool panelUhr=s.Stil>=2;
        s.Stil=n;
        if(n>=2&&!panelUhr){
            s.UhrX=.50;s.UhrY=.39;
            if(s.UhrGroesse==17)s.UhrGroesse=27;
            if(s.Uhr==1)s.Uhr=2;
        }else if(n<2&&panelUhr){s.UhrX=.055;s.UhrY=.875;if(s.UhrGroesse==27)s.UhrGroesse=17;}
    }
    void Stile(){
        var farben=aktuell!=null&&aktuell.Fotos.Length>0?VorschauFarben():new Farbsatz();
        Label("Stimmung");
        for(int i=0;i<stile.Length;i++){
            int n=i;bool an=P.Szene.Stil==n;
            var b=Knopf("","",()=>{
                stiltest=-1;Halt();
                if(P.Szene.Stil==n){if(n!=0)Seite(n==1?9:10);else NeuZeichnen();return;}
                Merken();Stil(P.Szene,n);NeuZeichnen();Tools();
            },an?"Spezial":"Frei",an&&n>0?"Einstellungen öffnen":"Mit der Maus ausprobieren, mit Klick übernehmen");
            b.HorizontalContentAlignment=HorizontalAlignment.Stretch;b.Padding=new Thickness(6,4,6,4);
            var k=new DockPanel();
            if(an){var t=T("\uE73E",15,"Mint");t.FontFamily=new FontFamily("Segoe MDL2 Assets");DockPanel.SetDock(t,Dock.Right);k.Children.Add(t);}
            if(aktuell!=null&&aktuell.Fotos.Length>0){
                var mini=new DrawingGroup();
                using(var dc=mini.Open()){
                    var r=new Rect(0,0,54,32);
                    dc.DrawRectangle(Brushes.FloralWhite,null,r);
                    if(n==1)r.Inflate(-4,-4);else if(n>=2)r.Width=32;
                    var foto=aktuell.Fotos[0];dc.PushClip(new RectangleGeometry(r));
                    dc.DrawImage(foto,Tafel.AusschnittBild(foto,r,new Ausschnitt(),false));dc.Pop();
                    if(n>=2)Nachklang.Zeichnen(dc,new Rect(32,0,22,n==2?32:17),aktuell.Infos[0],P.Szene.Muster,P.Szene.Variante,farben,0,0);
                    if(n==3){
                        var klein=new Rect(33,18,21,14);
                        var b2=aktuell.Fotos[aktuell.Fotos.Length>1?1:0];
                        dc.PushClip(new RectangleGeometry(klein));
                        dc.DrawImage(b2,Tafel.AusschnittBild(b2,klein,new Ausschnitt(),false));dc.Pop();
                    }
                }
                mini.Freeze();
                Add(k,new Image{Source=new DrawingImage(mini),Width=54,Height=32},0,0,10);
            }
            Add(k,T(stile[n],14,an?"Mint":"Ink",an));b.Content=k;System.Windows.Automation.AutomationProperties.SetName(b,stile[n]);
            b.MouseEnter+=delegate{
                if(aktuell==null||block||an||(spiel!=null&&spiel.Aktiv))return;
                stiltest=n;var test=aktuell.Kopie();Stil(test.S,n);stage.Anzeige(test,false,false,0);Info("Anprobe  ·  "+stile[n],1200);
            };
            b.MouseLeave+=delegate{if(stiltest==n){stiltest=-1;NeuZeichnen();F<Border>("Hinweis").Visibility=Visibility.Collapsed;}};
            Add(Ecke,b,0,1,0,1);
        }
    }
    TextBox suchfeld;
    void Tools(){
        if(weg||bilder==null)return;
        Ecke.Children.Clear();var s=P.Szene;
        if(aktuell==null){
            if(seite==3){
                Titel("Erweitert");
                Add(Ecke,Knopf("Kopie speichern","\uE74E",Export),0,1,0,6);
                Add(Ecke,Knopf("Projekt öffnen","\uE8E5",Oeffnen));
                return;
            }
            if(seite==5&&HatFotos){ProfileZeigen();return;}
            if(seite!=4){
                seite=0;Titel("Fotos hinzufügen");
                Add(Ecke,Knopf("Fotos hinzufügen","\uEB9F",Dateien,"Haupt"));
                Add(Ecke,Knopf("Ordner hinzufügen","\uE8B7",Ordner),0,6);
                var unter=new CheckBox{Content="Unterordner einbeziehen",IsChecked=P.Unterordner};
                unter.Click+=delegate{Merken();P.Unterordner=unter.IsChecked==true;if(P.Quellen.Count>0)NeuLesen();};
                Add(Ecke,unter,0,6);
                Linie();Add(Ecke,Knopf("Projekt öffnen","\uE8E5",Oeffnen,"Frei"));
                if(HatFotos)Zeile("Vorlagen","\uE77B",()=>Seite(5));
                if(P.Quellen.Count>0)Zeile("Meine Fotos","\uEB9F",Suche);
                return;
            }
        }
        if((seite==10||seite==14)&&s.Stil<2||(seite==8||seite==12||seite==13||seite==14)&&(aktuell==null||aktuell.Fotos.Length==0))seite=0;
        if(seite==0){
            Titel("Gestaltung");
            Zeile("Vorlagen","\uE77B",()=>Seite(5));
            Zeile("Gestaltung anpassen","\uE713",()=>Seite(15));
            Zeile("Szenen  ·  "+P.Szenen.Count,"\uE8B6",SzenenOeffnen);
            Zeile("Meine Fotos","\uEB9F",Suche);
            return;
        }
        if(seite==15){
            Titel("Gestaltung anpassen");
            Zeile("Vorlagen","\uE77B",()=>Seite(5));
            if(!string.IsNullOrEmpty(s.Profil)){var name=T(s.Profil,13,"Mint");name.TextWrapping=TextWrapping.NoWrap;name.TextTrimming=TextTrimming.CharacterEllipsis;Add(Ecke,name,28,0,0,4);}
            Layouts();Zeile("Animationen","\uE8B6",()=>Seite(12));Stile();Linie();
            Zeile("Bewegung","\uE768",()=>Seite(7));
            Zeile("Uhr & Text","\uE823",()=>Seite(1));
            Zeile("Szenen  ·  "+P.Szenen.Count,"\uE8B6",SzenenOeffnen);
            Zeile("Meine Fotos","\uEB9F",()=>{Seite(4);szeneLeiste=false;start=0;Streifen();});
            Notiz("Klicke in der Vorschau auf ein Foto, die Uhr oder eine Fläche, um sie zu gestalten.");
        }else if(seite==5)ProfileZeigen();
        else if(seite==6)Collage(s);
        else if(seite==7)Bewegung(s);
        else if(seite==8&&aktuell!=null&&aktuell.Fotos.Length>0)FotoWerkzeug(s);
        else if(seite==9)RahmenWerkzeug(s);
        else if(seite==10&&s.Stil>=2)NachklangWerkzeug(s);
        else if(seite==11){Titel("Text");SchriftWerkzeug(s);}
        else if(seite==14&&s.Stil>=2)Farbwerkzeug(s);
        else if(seite==12)Animationswahl(s);
        else if(seite==13)Zufallswahl();
        else if(seite==1){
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
                Zentrierknopf();
                Regler("Größe",s.UhrGroesse,7,32," %",n=>P.Szene.UhrGroesse=n);
                Option("Datum anzeigen",s.Datum,v=>P.Szene.Datum=v);
                Option("Uhrposition automatisch wechseln",s.UhrAutomatisch,v=>{P.Szene.UhrAutomatisch=v;Tools();});
                if(s.UhrAutomatisch)Notiz("Bei der Wiedergabe wechseln Uhr und Datum alle 60 Sekunden gemeinsam den Platz.");
                if(s.Uhr>1){
                    Label("Sekundenzeiger");
                    Auswahl(new[]{"Aus","Tickend","Gleitend"},!s.Sekunde?0:s.Gleitend?2:1,n=>{P.Szene.Sekunde=n!=0;P.Szene.Gleitend=n==2;});
                }
            }
            Linie();SchriftWerkzeug(s);
        }else if(seite==2){
            SzenenWerkzeug();
        }else if(seite==3){
            Titel("Erweitert");
            Liste("Bildschirme",Schirmplan.Arten.Take(3).ToArray(),P.Monitor,n=>P.Monitor=n);
            Option("Gesichter schützen",s.Gesichter,Erkennung);
            Notiz("Die Bildanalyse läuft lokal auf diesem PC.");
            Zeit();
            StatusOptionen();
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
            var sub=new CheckBox{Content="Unterordner einbeziehen",IsChecked=P.Unterordner};sub.Click+=delegate{Merken();P.Unterordner=sub.IsChecked==true;NeuLesen();};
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
        if(anprobeProfil!=null&&frei)AnprobeEnde();
        if(aktuell==null){if(frei&&HatFotos)NeueSzene();return;}
        if(!frei&&!vorfuehren&&spiel!=null&&spiel.Aktiv&&stage.Bild!=null&&Lotterie.Aktiv(stage.Bild.S)){
            Liebling(true);return;
        }
        Halt();
        string n=NameDialog(frei?"Neue Szene":"Genau so!  ·  Szene übernehmen",P.Vorschlag(frei?"Szene":stile[P.Szene.Stil]),false);if(n==null)return;
        Merken();var s=P.Szene.Kopie();s.Name=n;
        P.Szenen.Add(s);P.Aktiv=P.Szenen.Count-1;
        voriges.Clear();NurAktive();SzenenOeffnen();
        if(frei)await Aktiviere(false);else NeuZeichnen();
        Streifen();if(!frei)Speichere();
    }
    void Umbenennen(){var n=NameDialog("Szene umbenennen",P.Szene.Name,true);if(n==null)return;Merken();P.Szene.Name=n;Tools();Streifen();}
 }
}
