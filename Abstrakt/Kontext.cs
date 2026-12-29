using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Lichtspielhaus {
 internal partial class Editor {
    static readonly string[] Kameras=new[]{"Automatisch"}.Concat(Filmstil.Kameras).ToArray();
    static readonly string[] Uebergaenge=new[]{"Schnitt","Kurz überblenden","Sanft überblenden"}
        .Concat(Filmstil.Namen).Concat(new[]{"Film · Abwechslung"}).Concat(Kinoprogramm.Uebergaenge.Take(8)).Concat(new[]{"Kino · Automatisch"}).ToArray();
    void Liste(string name,string[] auswahl,int index,Action<int> aktion){
        Label(name);
        Button b=null;
        b=Knopf(auswahl[index],"\uE70D",()=>{
            Halt();
            var menu=new ContextMenu{PlacementTarget=b,Placement=PlacementMode.Bottom,MinWidth=b.ActualWidth,MaxHeight=Math.Min(500,SystemParameters.WorkArea.Height*.72)};
            for(int i=0;i<auswahl.Length;i++){
                int n=i;
                var item=new MenuItem{Header=auswahl[i],IsChecked=i==index,Padding=new Thickness(9,4,10,4)};
                item.Click+=delegate{Merken();aktion(n);NeuZeichnen();Tools();};
                menu.Items.Add(item);
            }
            menu.IsOpen=true;
        },"",name);
        b.HorizontalContentAlignment=HorizontalAlignment.Left;
        Add(Ecke,b,0,0,0,9);
    }
    void Farben(bool rahmen){
        var s=P.Szene;
        var wert=rahmen?s.Rahmenfarbe:s.Textfarbe;
        Action<string> setzen=farbe=>{
            Halt();Merken();if(rahmen)P.Szene.Rahmenfarbe=farbe;else P.Szene.Textfarbe=farbe;
            NeuZeichnen();Tools();
        };
        Label(rahmen?"Rahmenfarbe":"Textfarbe");
        var reihe=new UniformGrid{Rows=1};
        var farben=new[]{"#FFFAF0","#FFFFFF","#19232D","#000000","#86E4D2","#F6BD78"};
        var namen=new[]{"Elfenbein","Weiß","Nachtblau","Schwarz","Mint","Gold"};
        for(int i=0;i<farben.Length;i++){
            string f=farben[i];bool aktiv=string.Equals(wert,f,StringComparison.OrdinalIgnoreCase);
            var b=Knopf("","",()=>setzen(f),aktiv?"Spezial":"",namen[i]);b.Padding=new Thickness(2);
            b.Content=new Border{Width=22,Height=22,CornerRadius=new CornerRadius(11),Background=new SolidColorBrush(Galerie.Ton(f))};
            if(aktiv)b.SetResourceReference(Control.BorderBrushProperty,"Mint");
            Add(reihe,b,1,0,1);
        }
        Add(Ecke,reihe,0,0,0,6);
        var unten=new UniformGrid{Rows=1};
        if(!rahmen)Add(unten,Knopf("Automatisch","",()=>setzen(""),wert==""?"Spezial":""),0,0,3);
        Add(unten,Knopf("Farbe …","\uE790",()=>{
            using(var dlg=new System.Windows.Forms.ColorDialog{FullOpen=true,Color=System.Drawing.ColorTranslator.FromHtml(wert==""?"#FFFFFF":wert)}){
                if(dlg.ShowDialog(new Besitzer(W))==System.Windows.Forms.DialogResult.OK)setzen("#"+(dlg.Color.ToArgb()&0xffffff).ToString("X6"));
            }
        }),rahmen?0:3);
        Add(Ecke,unten,0,0,0,8);
    }
    void Collage(Szene s){
        Titel("Aufteilung");Label(s.Dynamisch?"Höchstens so viele Fotos":"Anzahl der Fotos");
        var g=new UniformGrid{Columns=5};
        for(int i=1;i<=Szene.Limit;i++){
            int n=i;var b=Knopf(n.ToString(),"",()=>Layoutzahl(n),s.Anzahl==n?"Spezial":"");
            b.Padding=new Thickness(3,8,3,8);
            Add(g,b,2,2,2,2);
        }
        Add(Ecke,g,0,0,0,6);
        if(s.Anzahl>1){
            Option("Dynamische Collage",s.Dynamisch,v=>{P.Szene.Dynamisch=v;Tools();});
            if(s.Dynamisch){
                Regler("Mindestens",s.Minimum,1,s.Anzahl,"",n=>P.Szene.Minimum=n);
                Notiz("Beim Bildwechsel variiert die Anzahl. Die Trennlinien bewegen sich während der Wiedergabe.");
            }
        }
        Option("Ganzes Foto einpassen",s.Ganz,v=>P.Szene.Ganz=v);
        Zeile("Animationen","\uE8B6",()=>Seite(12));
        Linie();Zeile("Rahmen & Abstand","\uE8A7",()=>Seite(9));
        if(s.Stil>=2)Zeile("Nachklang","\uE790",()=>Seite(10));
        Add(Ecke,Knopf("Neu mischen","\uE8B1",()=>{bilder.Neustart();Weiter();}),0,10);
        if(bilder.Quelle.Fotos.Count<s.Anzahl)Notiz("In deiner Sammlung sind weniger Fotos als Plätze. Jeder Platz erhält ein anderes Bild.");
    }
    void Bewegung(Szene s){
        Titel("Bewegung");
        Option("Kamerafahrt",s.Bewegung,v=>{P.Szene.Bewegung=v;Tools();});
        if(s.Bewegung){
            Liste("Kamera",Kameras,s.Kamera,n=>{
                var z=P.Szene;z.Kamera=n;
                if(n==0&&z.Vorlage!=null){z.Vorlage.Film.Fahrten=127;z.Vorlage.Film.Automatik=true;}
            });
            Label("Tempo");
            Auswahl(new[]{"Ruhig","Normal","Zügig"},s.Tempo-1,n=>P.Szene.Tempo=n+1);
            Regler("Zoom",s.Zoom,0,200," %",n=>P.Szene.Zoom=n);
            Regler("Schwenk",s.Schwenk,0,200," %",n=>P.Szene.Schwenk=n);
            Option("Motiv berücksichtigen",s.Motive,v=>P.Szene.Motive=v);
            Option("Gesichter schützen",s.Gesichter,Erkennung);
            if(s.Gesichter&&Analyse.WindowsStatus<0)Notiz("Windows hat die Gesichtserkennung nicht bereitgestellt. Die Motivanalyse bleibt verfügbar.");
        }
        if(s.Bilder.Any(x=>x.Kamera!=-1)){
            Notiz("Einzelne Bilder haben eine eigene Bewegung.");
            Add(Ecke,Knopf("Für alle übernehmen","",()=>{Halt();Merken();foreach(var z in P.Szene.Bilder)z.Kamera=-1;Tools();}));
        }
        Linie();Uebergang(s);
        Add(Ecke,Knopf("In der Vorschau testen","\uE768",Probe,"Spezial"),0,8);
    }
    async void Erkennung(bool an){
        P.Szene.Gesichter=an;
        await Aktiviere(true);Tools();
    }
    void Uebergang(Szene s){
        Liste("Fotoübergang",Uebergaenge,s.Wechsel,n=>{
            var z=P.Szene;z.Wechsel=n;z.Effektzeit=0;
            if(n==9&&z.Vorlage!=null)z.Vorlage.Film.Effekte=63;
        });
        if(s.Wechsel==0)return;
        if(s.Effektzeit==0){
            Add(Ecke,Knopf("Dauer anpassen","",()=>{Halt();Merken();P.Szene.Effektzeit=15;Tools();},"Frei","Dauer des Übergangs festlegen"));
        }else{
            Regler("Übergangsdauer",s.Effektzeit,1,80," s",n=>P.Szene.Effektzeit=n,.1);
            Add(Ecke,Knopf("Standarddauer","",()=>{Halt();Merken();P.Szene.Effektzeit=0;Tools();},"Frei"));
        }
    }
    void FotoWerkzeug(Szene s){
        zuletzt=Math.Max(0,Math.Min(zuletzt,aktuell.Fotos.Length-1));
        Titel("Foto "+(zuletzt+1));
        var z=s.Bilder[zuletzt];Notiz(System.IO.Path.GetFileName(z.Pfad));
        Regler("Zoom",z.Zoom*100,100,600," %",n=>P.Szene.Bilder[zuletzt].Zoom=n*.01);
        Regler("Horizontal",z.X*100,0,100," %",n=>P.Szene.Bilder[zuletzt].X=n*.01);
        Regler("Vertikal",z.Y*100,0,100," %",n=>P.Szene.Bilder[zuletzt].Y=n*.01);
        Add(Ecke,Knopf("Zurücksetzen","\uE72C",()=>{Halt();Merken();var crop=P.Szene.Bilder[zuletzt];crop.Zoom=1;crop.X=crop.Y=.5;NeuZeichnen();Tools();}),0,6);
        Notiz("Mit dem Mausrad zoomen und den Ausschnitt im Bild verschieben. Mit Umschalt und Ziehen tauschst du Fotos.");
        Linie();
        Liste("Bewegung in diesem Feld",new[]{"Wie Szene","Still"}.Concat(Filmstil.Kameras).ToArray(),z.Kamera+1,n=>P.Szene.Bilder[zuletzt].Kamera=n-1);
        if(s.Animation!=0)Notiz("Diese Animation steuert die Bildfelder gemeinsam. Einzelübergänge gelten bei „Ohne Animation“.");
        Liste("Fotoübergang in diesem Feld",new[]{"Wie Szene","Schnitt","Überblenden","Schieben","Aufziehen","Zoom"},z.Uebergang+1,
            n=>{var a=P.Szene.Bilder[zuletzt];a.Uebergang=n-1;a.Zehntel=n>1?15:0;});
        if(z.Uebergang>0)Regler("Dauer",z.Zehntel,1,80," s",n=>P.Szene.Bilder[zuletzt].Zehntel=n,.1);
        Zeile("Bewegung der Szene","\uE768",()=>Seite(7));
        Zeile("Rahmen & Abstand","\uE8A7",()=>Seite(9));
    }
    void RahmenWerkzeug(Szene s){
        Titel("Rahmen & Abstand");
        if(s.Stil==1){
            Regler("Rahmenbreite",s.Rahmen,0,10,"",n=>P.Szene.Rahmen=n);
            Farben(true);
        }else{
            Add(Ecke,Knopf("Museum wählen","\uE8A7",()=>{Halt();Merken();Stil(P.Szene,1);NeuZeichnen();Tools();}));
            Notiz("Die Stimmung Museum gibt deinen Fotos einen gemeinsamen Rahmen.");
        }
        Regler("Zusätzlicher Abstand",s.Abstand,0,24,"",n=>P.Szene.Abstand=n);
    }
    void NachklangWerkzeug(Szene s){
        Titel("Nachklang");
        Auswahl(new[]{"Classic","Mosaic"},s.Stil-2,n=>Stil(P.Szene,n+2));
        Liste("Muster",Nachklang.Muster,s.Muster,n=>P.Szene.Muster=n);
        Add(Ecke,Knopf("Neue Variante","\uE8B1",()=>{Halt();Merken();P.Szene.Variante=Guid.NewGuid().GetHashCode();NeuZeichnen();},"Spezial"));
        Zeile("Farbwelt","\uE790",()=>Seite(14));
        Linie();
        Option("Nachklang lebt",s.Lebt,v=>{P.Szene.Lebt=v;Tools();});
        if(s.Lebt){
            Label("Intensität");
            Auswahl(new[]{"Sehr dezent","Mittel","Stark"},s.Farbwelt.Intensitaet,n=>P.Szene.Farbwelt.Intensitaet=n);
            Regler("Geschwindigkeit",s.Farbwelt.Tempo,10,300," %",n=>P.Szene.Farbwelt.Tempo=n);
        }
        Option("Tageszeit einbeziehen",s.Farbwelt.Tageszeit,v=>{P.Szene.Farbwelt.Tageszeit=v;Tools();});
        if(s.Farbwelt.Tageszeit)Notiz("Die Ortszeit steuert Licht und Sonnenstand. Eingefrorene Farben bleiben erhalten.");
        Linie();
        Option("Varianten wechseln",s.MusterUhr,v=>{P.Szene.MusterUhr=v;Tools();});
        if(s.MusterUhr)Zeitfelder("Musterwechsel",s.Musterzeit,n=>{P.Szene.Musterzeit=n;NeuZeichnen();});
        Option("Muster beim Fotowechsel",s.Farbwelt.MusterBeimBild,v=>{P.Szene.Farbwelt.MusterBeimBild=v;Tools();});
        if(s.Farbwelt.MusterBeimBild)Notiz("Bei jedem Fotowechsel folgt das nächste der sechs Muster. Die gewählte Variante ist der Einstieg.");
        else if(s.Muster==0)Notiz("„Automatisch“ orientiert sich an Bildschwerpunkt, Horizont und erkannten Gesichtern.");
        Zeile("Uhr & Text","\uE823",()=>Seite(1));
    }
    void SchriftWerkzeug(Szene s){
        Label("Eigener Text");
        var box=new TextBox{Text=s.Text,MaxLength=1000,MinHeight=43,MaxHeight=128,AcceptsReturn=true,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,TextWrapping=TextWrapping.Wrap,ToolTip="Text eingeben und in der Vorschau verschieben"};
        bool textEdit=false;box.TextChanged+=delegate{Halt();if(!textEdit){Merken();textEdit=true;}P.Szene.Text=box.Text;NeuZeichnen();};box.LostKeyboardFocus+=delegate{textEdit=false;};
        Add(Ecke,box);
        Regler("Schriftgröße",s.TextGroesse,2,12," %",n=>P.Szene.TextGroesse=n);
        var familie=SchriftEbene.Familie(s.Schriftart).Source;
        var liste=new[]{familie}.Concat(SchriftEbene.Schriften).Distinct().ToArray();
        Liste("Schriftart",liste,0,n=>P.Szene.Schriftart=liste[n]);
        Farben(false);
        Notiz("Ziehe deinen Text an die gewünschte Stelle. Platzhalter wie {Datum} oder {Ordnername} werden bei der Wiedergabe ersetzt.");
    }
 }
}
