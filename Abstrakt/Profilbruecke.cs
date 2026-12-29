using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using Microsoft.Win32;

namespace Lichtspielhaus {
 // 0.9.4 ignoriert diesen XML-Abschnitt. Nur Gestaltungswerte, keine Fotos,
 // Quellen oder weiteren Profile. Auch bei einer Kopie bleibt das XML flach.
 public sealed class Profilzusatz {
    public bool ImmerAnders;
    public int Sperren,Zufallszeit=30;
    public Farbwelt Farbwelt;
    public int Animation;
    public bool Originalablauf;
    public bool Unbegrenzt;
    public int Fotozeit, Szenenwechsel=-1, Szeneneffektzeit;
    public int[] Feldwechsel, Feldzeit;
    public int Anzahl, Minimum, Dauer, Abstand, Stil, Rahmen, Wechsel, Effektzeit, Kamera, Tempo;
    public int Muster, Palette, Musterzeit, Variante;
    public bool Dynamisch, Lebt, Datum;
    public string Rahmenfarbe, Textfarbe;
    public double UhrX, UhrY, UhrGroesse, TextX, TextY, TextGroesse;
    public int[] Feldkamera;
    internal Profilzusatz Kopie(){
        var k=(Profilzusatz)MemberwiseClone();
        if(Farbwelt!=null)k.Farbwelt=Farbwelt.Kopie();
        if(Feldkamera!=null)k.Feldkamera=Feldkamera.Take(Szene.Limit).ToArray();
        if(Feldwechsel!=null)k.Feldwechsel=Feldwechsel.Take(Szene.Limit).ToArray();
        if(Feldzeit!=null)k.Feldzeit=Feldzeit.Take(Szene.Limit).ToArray();
        return k;
    }
    internal static Profilzusatz Aus(Szene s){
        return new Profilzusatz{
            ImmerAnders=s.ImmerAnders,Sperren=s.Sperren,Zufallszeit=s.Zufallszeit,
            Farbwelt=s.Farbwelt.Kopie(),
            Animation=s.Animation,Originalablauf=s.Originalablauf,
            Unbegrenzt=s.Unbegrenzt,Fotozeit=s.Fotozeit,Szenenwechsel=s.Szenenwechsel,Szeneneffektzeit=s.Szeneneffektzeit,
            Feldwechsel=s.Bilder.Select(a=>a.Uebergang).ToArray(),Feldzeit=s.Bilder.Select(a=>a.Zehntel).ToArray(),
            Anzahl=s.Anzahl,Minimum=s.Minimum,Dynamisch=s.Dynamisch,Dauer=s.Dauer,Abstand=s.Abstand,
            Stil=s.Stil,Rahmen=s.Rahmen,Rahmenfarbe=s.Rahmenfarbe,Wechsel=s.Wechsel,Effektzeit=s.Effektzeit,
            Kamera=s.Kamera,Tempo=s.Tempo,Muster=s.Muster,Palette=s.Palette,Musterzeit=s.Musterzeit,
            Variante=s.Variante,Lebt=s.Lebt,Datum=s.Datum,UhrX=s.UhrX,UhrY=s.UhrY,UhrGroesse=s.UhrGroesse,
            TextX=s.TextX,TextY=s.TextY,TextGroesse=s.TextGroesse,Textfarbe=s.Textfarbe,
            Feldkamera=s.Bilder.Select(a=>a.Kamera).ToArray()
        };
    }
    internal void Anwenden(Szene s){
        s.ImmerAnders=ImmerAnders;s.Sperren=Sperren;s.Zufallszeit=Zufallszeit;
        s.Farbwelt=Farbwelt==null?new Farbwelt():Farbwelt.Kopie();
        s.Animation=Animation;s.Originalablauf=Originalablauf;
        s.Unbegrenzt=Unbegrenzt;s.Fotozeit=Fotozeit;s.Szenenwechsel=Szenenwechsel;s.Szeneneffektzeit=Szeneneffektzeit;
        for(int i=0;i<s.Bilder.Length;i++){
            s.Bilder[i].Uebergang=Feldwechsel!=null&&i<Feldwechsel.Length?Feldwechsel[i]:-1;
            s.Bilder[i].Zehntel=Feldzeit!=null&&i<Feldzeit.Length?Feldzeit[i]:0;
        }
        s.Anzahl=Anzahl;s.Minimum=Minimum;s.Dynamisch=Dynamisch;s.Dauer=Dauer;s.Abstand=Abstand;
        s.Stil=Stil;s.Rahmen=Rahmen;s.Rahmenfarbe=Rahmenfarbe;s.Wechsel=Wechsel;s.Effektzeit=Effektzeit;
        s.Kamera=Kamera;s.Tempo=Tempo;s.Muster=Muster;s.Palette=Palette;s.Musterzeit=Musterzeit;
        s.Variante=Variante;s.Lebt=Lebt;s.Datum=Datum;s.UhrX=UhrX;s.UhrY=UhrY;s.UhrGroesse=UhrGroesse;
        s.TextX=TextX;s.TextY=TextY;s.TextGroesse=TextGroesse;s.Textfarbe=Textfarbe;
        if(Feldkamera!=null)for(int i=0;i<Math.Min(s.Bilder.Length,Feldkamera.Length);i++)s.Bilder[i].Kamera=Feldkamera[i];
    }
 }

 internal sealed class Profilbruecke {
    readonly string index, original, projekt;
    readonly Optionen ablage;
    internal readonly List<Stil> Vorlagen=Stil.Vorlagen(), Klassik;
    internal List<Stil> Eigene {get{return ablage.Eigene;}}
    internal IEnumerable<Stil> Alle {get{return Eigene.Concat(Klassik).Concat(Vorlagen);}}
    internal readonly string Warnung;
    static readonly StringComparer Vergleich=StringComparer.OrdinalIgnoreCase;
    internal Profilbruecke(string projektdatei,string klassikdatei){
        projekt=Path.GetFullPath(projektdatei);original=Path.GetFullPath(klassikdatei);
        index=Path.Combine(Path.GetDirectoryName(projekt),"Profilindex.xml");
        if(Vergleich.Equals(Profilablage094.Ordner(index),Profilablage094.Ordner(original)))
            throw new IOException("Die Profilordner beider Versionen müssen getrennt bleiben.");
        string a,b;
        var klassik=Profilablage094.Laden(original,out a);
        Klassik=klassik.Eigene;
        ablage=Profilablage094.Laden(index,out b);
        if(a!=null||b!=null)Warnung="Einzelne Profile oder Einstellungen sind nicht lesbar. Die Originale bleiben erhalten.";
    }
    internal void Exportziel(string datei){
        string ziel=Path.GetFullPath(datei);
        if(Vergleich.Equals(ziel,projekt)||Vergleich.Equals(ziel,projekt+".bak")||Vergleich.Equals(ziel,projekt+".0.1.1.bak")||Vergleich.Equals(ziel,projekt+".0.1.2.bak")||
            new[]{index,original}.Any(p=>Vergleich.Equals(ziel,p)||ziel.StartsWith(Profilablage094.Ordner(p)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)))
            throw new IOException("Bitte exportiere in eine separate Datei außerhalb der Profilordner.");
    }
    // Die Ablage aus 0.9.4 prüft den letzten eingelesenen Stand und schreibt
    // XML-Dateien, Index und Sicherungen gemeinsam. Nie ins Original schreiben.
    void Sichern(List<Stil> liste){
        var vorher=ablage.Eigene;ablage.Eigene=liste;
        try{Profilablage094.Speichern(index,ablage);}
        catch{ablage.Eigene=vorher;throw;}
    }
    internal string Namensfehler(string name){
        string fehler=Profilablage094.Namensfehler(name);
        if(fehler!=null)return fehler;
        if(Vergleich.Equals(name,"Individuell")||Klassik.Concat(Vorlagen).Any(v=>Vergleich.Equals(name,v.Name)))
            return "Dieser Name gehört bereits zu einem Profil aus 0.9.4.";
        return null;
    }
    internal void Speichern(Stil stil,bool ersetzen){
        var fehler=Namensfehler(stil.Name);
        if(fehler!=null)throw new InvalidDataException(fehler);
        var liste=Eigene.ToList();
        int i=liste.FindIndex(v=>Vergleich.Equals(stil.Name,v.Name));
        if(i<0)liste.Add(stil);
        else if(ersetzen){stil.Name=liste[i].Name;liste[i]=stil;}
        else throw new IOException("Dieses Profil gibt es bereits.");
        Sichern(liste);
    }
    internal List<Stil> Import(string datei){
        var liste=Profilablage094.Import(datei);
        var belegt=new HashSet<string>(Alle.Select(s=>s.Name),Vergleich){"Individuell"};
        // Auch Namen reservieren, die im Archiv erst später vorkommen.
        var reserviert=Alle.Concat(liste).ToList();
        foreach(var stil in liste){
            if(belegt.Add(stil.Name))continue;
            stil.Name=Profilablage094.Vorschlag(stil.Name,reserviert);
            belegt.Add(stil.Name);
        }
        Sichern(Eigene.Concat(liste).ToList());
        return liste;
    }
    static int Einzelwahl(int maske,int anzahl){
        for(int i=0;i<anzahl;i++)if(maske==(1<<i))return i+1;
        return 0;
    }
    static void Bewegung(Szene s,Stil v){
        s.Ganz=v.Einpassen==1;s.Bewegung=v.Bewegung;s.Tempo=Math.Max(1,v.Tempo);
        s.Gesichter=v.Film.Gesichter;s.Motive=v.Film.Motive;
        s.Zoom=v.Zoom;s.Schwenk=v.Schwenk;s.Kamera=Einzelwahl(v.Film.Fahrten,7);
        s.Effektzeit=v.DauerZehntel;
        if(v.Kino09.Aktiv){
            s.Wechsel=v.Kino09.Uebergang==9?2:10+v.Kino09.Uebergang;
            s.Effektzeit=26;
        }else if(v.Modus==5){
            int effekt=Einzelwahl(v.Film.Effekte,6);
            s.Wechsel=effekt==0?9:effekt+2;
            s.Effektzeit=effekt==0?0:v.Film.Zeiten[effekt-1];
        }else s.Wechsel=new[]{9,v.DauerZehntel<12?1:2,8,3}[v.Wechsel];
    }
    static void Aufschrift(Szene s,Stil v){
        // Vorlagen ohne eigene Beschriftung behalten wie bisher die aktive Uhr.
        if(v.Schrift==null&&!v.Uhr)return;
        var b=Beschriftung.Aus(v);
        s.Uhr=b.Uhr.An?b.Uhrdesign+1:0;s.Datum=b.Datum.An;
        s.Sekunde=b.Sekundenzeiger;s.Gleitend=b.Gleitend;
        s.UhrX=b.Uhr.X*.01;s.UhrY=b.Uhr.Y*.01;
        s.UhrGroesse=b.Analog?b.Durchmesser:b.Uhr.Groesse/(10.8*.81);
        if(v.Schrift==null)return;
        var zeile=b.Titel.An?b.Titel:b.Zweite.An?b.Zweite:b.Dritte.An?b.Dritte:b.Titel;
        s.Text=!zeile.An?"":zeile==b.Titel?b.Text:zeile.Inhalt;
        s.TextX=zeile.X*.01;s.TextY=zeile.Y*.01;s.TextGroesse=zeile.Groesse/10.8;
        s.Schriftart=zeile.Familie;s.Textfarbe=zeile.Kontrast?"":zeile.Farbe;
    }
    internal static void Anwenden(Projekt p,Stil stil){
        var s=p.Szene;
        var v=stil.Kopie<Stil>(stil.Name);v.Pruefen();
        s.Profil=v.Name;p.Mischen=v.Mischen;
        bool solo=v.Modus==1||v.Kino09.Aktiv&&v.Kino09.Anteile.Take(3).Sum()==0;
        s.Anzahl=solo?1:v.Maximum;
        s.Minimum=solo||v.Modus==0||v.Modus>=3&&v.Vollbilder?1:v.Minimum;
        s.Dynamisch=s.Anzahl>s.Minimum;
        s.Dauer=v.Sekunden;s.Abstand=v.Abstand;
        s.Stil=v.Galerie.Rahmen>0?1:0;
        s.Rahmen=(int)Math.Round(v.Galerie.Breite/4.8);
        s.Rahmenfarbe=v.Galerie.Rahmen==2?"#000000":v.Galerie.Untergrund==2?v.Galerie.Farbe:"#FFFAF0";
        Bewegung(s,v);Aufschrift(s,v);
        s.Animation=Array.IndexOf(Collagen.Namen,v.Name)+1;
        s.Originalablauf=s.Animation>0;
        s.Unbegrenzt=false;s.Fotozeit=0;s.Szenenwechsel=-1;s.Szeneneffektzeit=0;
        s.ImmerAnders=false;s.Sperren=0;s.Zufallszeit=30;
        foreach(var a in s.Bilder){a.Kamera=-1;a.Uebergang=-1;a.Zehntel=0;}
        if(v.Abstrakt!=null)v.Abstrakt.Anwenden(s);
        v.Abstrakt=null;s.Vorlage=v;
        s.Normal();
    }
    internal static Stil Erstellen(Projekt p,string name){
        var s=p.Szene;
        // Auch ohne eingelesene Vorlage die bisherige Bildauswahl und
        // Layoutautomatik der abstrakt-Vorschau beim Speichern beibehalten.
        var v=s.Vorlage==null?new Stil{Name=name,Grenzen=48,Plan=new Ablauf{Layouts=1},
            Galerie=new Galerie{Farbwahl=0,Doppel=false,Qualitaet=false,Aufloesung=false}}:s.Vorlage.Kopie<Stil>(name);
        v.Abstrakt=Profilzusatz.Aus(s);v.Mischen=p.Mischen;
        v.Modus=s.Wechsel>=3||s.Kamera>0?5:s.Anzahl==1?1:s.Dynamisch?3:2;
        v.Vollbilder=s.Anzahl==1||s.Dynamisch&&s.Minimum==1;
        v.Maximum=s.Anzahl;v.Minimum=s.Dynamisch?s.Minimum:s.Anzahl;
        v.Galerie.Rahmen=s.Stil==1?5:0;v.Galerie.Breite=(int)Math.Round(s.Rahmen*4.8);
        if(s.Stil==1){v.Galerie.Untergrund=2;v.Galerie.Farbe=s.Rahmenfarbe;}
        v.Sekunden=Stil.Zeiten.OrderBy(i=>Math.Abs(i-s.Dauer)).First();
        v.Abstand=Stil.Abstaende.OrderBy(i=>Math.Abs(i-s.Abstand)).First();
        v.Bewegung=s.Bewegung;v.Tempo=s.Tempo;v.Einpassen=s.Ganz?1:0;
        v.Zoom=s.Zoom;v.Schwenk=s.Schwenk;v.Film.Gesichter=s.Gesichter;v.Film.Motive=s.Motive;
        if(s.Kamera>0)v.Film.Fahrten=1<<(s.Kamera-1);
        else if(Einzelwahl(v.Film.Fahrten,7)>0)v.Film.Fahrten=127;
        v.Wechsel=s.Wechsel==1||s.Wechsel==2?1:0;
        v.Kino09.Aktiv=s.Wechsel>=10;
        if(v.Kino09.Aktiv)v.Kino09.Uebergang=s.Wechsel-10;
        if(s.Effektzeit>0)v.DauerZehntel=s.Effektzeit;
        if(s.Wechsel>=3&&s.Wechsel<=8){
            v.Film.Effekte=1<<(s.Wechsel-3);
            if(s.Effektzeit>0)v.Film.Zeiten[s.Wechsel-3]=s.Effektzeit;
        }else if(s.Wechsel==9&&Einzelwahl(v.Film.Effekte,6)>0)v.Film.Effekte=63;
        var b=Beschriftung.Aus(v);v.Schrift=b;
        v.Uhr=b.Uhr.An=s.Uhr>0;b.Uhrdesign=Math.Max(0,s.Uhr-1);b.Datum.An=v.Uhr&&s.Datum;
        b.Sekundenzeiger=s.Sekunde;b.Gleitend=s.Gleitend;
        b.Durchmesser=(int)Math.Round(s.UhrGroesse);b.Uhr.Groesse=(int)Math.Round(s.UhrGroesse*10.8*.81);
        b.Uhr.X=(int)Math.Round(s.UhrX*100);b.Uhr.Y=(int)Math.Round(s.UhrY*100);
        b.Titel.An=!String.IsNullOrWhiteSpace(s.Text);b.Text=s.Text;
        b.Titel.X=(int)Math.Round(s.TextX*100);b.Titel.Y=(int)Math.Round(s.TextY*100);
        b.Titel.Familie=s.Schriftart;b.Titel.Groesse=(int)Math.Round(s.TextGroesse*10.8);
        b.Titel.Kontrast=String.IsNullOrEmpty(s.Textfarbe);b.Titel.Farbe=b.Titel.Kontrast?"#FFFFFF":s.Textfarbe;
        b.Zweite.An=b.Dritte.An=false;
        v.Pruefen();return v;
    }
 }

 internal partial class Editor {
    Profilbruecke profile;
    int profilgruppe=-1;
    string profilwahl;
    void ProfileZeigen(){
        Titel("Profil");
        try{
            if(profile==null){
                string klassik=String.Equals(Path.GetFullPath(pfad),Projekt.Pfad,StringComparison.OrdinalIgnoreCase)?
                    Optionen.Datei:Path.Combine(Path.GetDirectoryName(Path.GetFullPath(pfad)),"Klassik","Optionen.xml");
                profile=new Profilbruecke(pfad,klassik);
            }
        }catch(Exception e){Notiz("Die Profile konnten nicht geladen werden. "+e.Message);return;}
        var gruppen=new[]{profile.Eigene,profile.Klassik,profile.Vorlagen};
        if(profilgruppe<0){
            profilwahl=P.Szene.Profil;
            profilgruppe=Array.FindIndex(gruppen,g=>g.Any(v=>v.Name==profilwahl));
            if(profilgruppe<0)profilgruppe=Array.FindIndex(gruppen,g=>g.Count>0);
        }
        var reiter=new UniformGrid{Rows=1};
        string[] namen={"Eigene","0.9.4","Vorlagen"};
        for(int i=0;i<gruppen.Length;i++){
            int n=i;
            var knopf=Knopf(namen[i],"",()=>{profilgruppe=n;profilwahl=P.Szene.Profil;Tools();},profilgruppe==i?"Spezial":"",
                i==0?"In abstrakt gespeicherte Profile":i==1?"Persönliche Profile aus Lichtspielhaus 0.9.4":"Mitgelieferte Profile aus 0.9.4");
            knopf.Padding=new Thickness(1,7,1,7);knopf.FontSize=13;Add(reiter,knopf,1,0,1);
        }
        Add(Ecke,reiter,0,3,0,9);
        if(profile.Warnung!=null)Notiz(profile.Warnung);
        var gruppe=gruppen[profilgruppe];
        if(gruppe.Count>0){
            var liste=new ListBox{ItemsSource=gruppe.Select(v=>v.Name).ToList(),Height=kompakt?127:176,Padding=new Thickness(3)};
            liste.SetResourceReference(Control.BackgroundProperty,"Eingabe");
            liste.SetResourceReference(Control.ForegroundProperty,"Ink");
            liste.SetResourceReference(Control.BorderBrushProperty,"Rand");
            ScrollViewer.SetHorizontalScrollBarVisibility(liste,ScrollBarVisibility.Disabled);
            System.Windows.Automation.AutomationProperties.SetName(liste,"Profile");
            liste.ItemContainerStyle=(Style)W.FindResource("Profilzeile");
            Add(Ecke,liste);
            var details=T("",13,"Text");Add(Ecke,details,0,7,0,10);
            var anwenden=Knopf("Profil anwenden","\uE73E",()=>{if(liste.SelectedIndex>=0)ProfilAnwenden(gruppe[liste.SelectedIndex]);},"Haupt");
            liste.SelectionChanged+=delegate{
                anwenden.IsEnabled=liste.SelectedIndex>=0;
                if(!anwenden.IsEnabled)return;
                var v=gruppe[liste.SelectedIndex];profilwahl=v.Name;
                var probeprojekt=new Projekt();probeprojekt.Normal();Profilbruecke.Anwenden(probeprojekt,v);
                var s=probeprojekt.Szene;
                details.Text=(s.Anzahl==1?"Ein Foto":(s.Dynamisch?s.Minimum+"–":"")+s.Anzahl+" Fotos")+"   ·   "+s.Dauer+" s   ·   "+stile[s.Stil];
                if(!String.IsNullOrWhiteSpace(v.Beschreibung))details.Text+="\n"+v.Beschreibung;
            };
            liste.SelectedIndex=Math.Max(0,gruppe.FindIndex(v=>v.Name==profilwahl));
            liste.ScrollIntoView(liste.SelectedItem);
            Add(Ecke,anwenden);
            if(profilgruppe==1)Notiz("Die Profile aus 0.9.4 bleiben im Originalordner unverändert.");
            if(gruppe.Any(v=>v.Abstrakt==null))Notiz("Die Vorschau übernimmt die passenden Einstellungen aus 0.9.4. Komplexe Filmabläufe werden vereinfacht.");
        }else Notiz(profilgruppe==0?"Hier erscheinen deine gespeicherten und importierten Profile.":"Keine persönlichen Profile aus 0.9.4 gefunden. Einzelne Dateien oder ZIP-Archive kannst du importieren.");
        Linie();
        Add(Ecke,Knopf("Als Profil speichern","\uE74E",ProfilSichern,"Spezial","Die aktuelle Gestaltung ohne Fotos und Ordner speichern"),0,0,0,6);
        Add(Ecke,Knopf("Importieren","\uE8B7",ProfilImport,"","XML-Profil oder ZIP mit mehreren Profilen übernehmen"));
        if(gruppe.Count>0){
            Label("Exportieren");
            var zeile=new UniformGrid{Rows=1};
            Add(zeile,Knopf("XML","",()=>ProfilExport(gruppe,false),"","Das markierte Profil als XML-Datei exportieren"),0,0,3);
            Add(zeile,Knopf("ZIP","",()=>ProfilExport(gruppe,true),"","Alle Profile dieser Liste in ein ZIP-Archiv schreiben"),3);
            Add(Ecke,zeile);
            Notiz("XML sichert die Auswahl, ZIP die ganze Liste. Eigene Texte sind enthalten, Bildpfade bleiben im Projekt.");
        }
        Add(Ecke,Knopf("Neu einlesen","\uE72C",()=>{profile=null;Tools();},"Frei"));
    }
    async void ProfilAnwenden(Stil stil){
        if(block||aktuell==null)return;
        Halt();Merken();voriges.Clear();
        Profilbruecke.Anwenden(P,stil);
        bilder.Zufall=P.Mischen;bilder.Neustart();
        await Aktiviere(true);
        if(weg||P.Szene.Profil!=stil.Name)return;
        Tools();Streifen();Info("Profil angewendet   ·   "+stil.Name);
    }
    void ProfilImport(){
        var dlg=new OpenFileDialog{Title="Profile importieren",Filter="Lichtspielhaus-Profile|*.xml;*.zip"};
        if(dlg.ShowDialog(W)!=true)return;
        try{
            var liste=profile.Import(dlg.FileName);
            profilgruppe=0;profilwahl=liste[0].Name;Tools();
            Info(liste.Count==1?"Importiert   ·   "+profilwahl:liste.Count+" Profile importiert");
        }catch(Exception ex){Fehler("Import fehlgeschlagen.\n"+ex.Message);}
    }
    void ProfilExport(List<Stil> gruppe,bool zip){
        var stil=gruppe.FirstOrDefault(v=>v.Name==profilwahl);
        if(stil==null)return;
        var dlg=new SaveFileDialog{Title=zip?"Liste exportieren":"Profil exportieren",DefaultExt=zip?".zip":".xml",
            Filter=zip?"ZIP-Archiv|*.zip":"Lichtspielhaus-Profil|*.xml",FileName=zip?"Lichtspielhaus-Profile.zip":stil.Name+".xml"};
        if(dlg.ShowDialog(W)!=true)return;
        try{
            profile.Exportziel(dlg.FileName);
            if(zip)Profilablage094.Zip(dlg.FileName,gruppe);else Profilablage094.Export(dlg.FileName,stil);
            Info(zip?"Liste als ZIP gespeichert":"Profil als XML gespeichert");
        }catch(Exception ex){Fehler("Export fehlgeschlagen.\n"+ex.Message);}
    }
    void ProfilSichern(){
        if(block||aktuell==null)return;
        Halt();
        var panel=new StackPanel{Margin=new Thickness(24)};
        var dlg=new Window{Width=460,Title="Als Profil speichern",Owner=W,Content=panel,Icon=W.Icon,FontFamily=W.FontFamily,
            ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterOwner,
            SizeToContent=SizeToContent.Height,Background=W.Background,Foreground=W.Foreground,ShowInTaskbar=false};
        foreach(object key in W.Resources.Keys)dlg.Resources[key]=W.Resources[key];
        Add(panel,T("Name des Profils",21,"Ink",true));
        Add(panel,T("Das Profil enthält die Gestaltung und Texte. Die Fotos und ihre Ausschnitte bleiben im Projekt.",14,"Text"),0,7,0,17);
        string basis=String.IsNullOrWhiteSpace(P.Szene.Profil)?P.Szene.Name:P.Szene.Profil;
        var input=new TextBox{MaxLength=40,Text=Profilablage094.Vorschlag(basis,profile.Alle)};
        Add(panel,input);
        var hinweis=T("",13,"Text");Add(panel,hinweis,0,5,0,12);
        var row=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
        Add(panel,row);
        var nein=Knopf("Abbrechen","",()=>dlg.DialogResult=false);nein.IsCancel=true;Add(row,nein);
        var ja=Knopf("Speichern","\uE74E",()=>dlg.DialogResult=true,"Haupt");ja.IsDefault=true;Add(row,ja,8);
        bool ersetzen=false;
        Action pruefen=delegate{
            string fehler=profile.Namensfehler(input.Text);
            ersetzen=profile.Eigene.Any(v=>String.Equals(v.Name,input.Text,StringComparison.OrdinalIgnoreCase));
            hinweis.Text=fehler??(ersetzen?"Dieses Profil wird aktualisiert. Die bisherige Fassung wird gesichert.":"");
            ja.IsEnabled=fehler==null;
        };
        input.TextChanged+=delegate{pruefen();};pruefen();
        dlg.Loaded+=delegate{input.SelectAll();input.Focus();};
        if(dlg.ShowDialog()!=true)return;
        if(ersetzen&&MessageBox.Show(W,"Das Profil „"+input.Text+"“ aktualisieren?",W.Title,MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;
        try{
            var stil=Profilbruecke.Erstellen(P,input.Text);
            profile.Speichern(stil,ersetzen);
            Merken();P.Szene.Profil=stil.Name;P.Szene.Vorlage=stil.Kopie<Stil>(stil.Name);P.Szene.Vorlage.Abstrakt=null;
            profilgruppe=0;profilwahl=stil.Name;Tools();
            Info("Profil gespeichert   ·   "+stil.Name);
        }catch(Exception ex){Fehler("Profil konnte nicht gespeichert werden.\n"+ex.Message);}
    }
 }
}
