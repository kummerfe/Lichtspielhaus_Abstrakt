using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lichtspielhaus {
 internal partial class Einstellungen {
    bool setze;
    readonly List<Stil> vorlagen=Stil.Vorlagen();
    List<Stil> eigene;
    static readonly int[] hz={0,30,60,90,120,144};
    ListBox Liste {get{return F<ListBox>("Eigene");}}
    string Aktiv {get{return Combo("Profil").SelectedIndex>0?(string)Combo("Profil").SelectedItem:"";}}
    int Wert(string name){return (int)Math.Round(F<Slider>(name).Value);}
    bool Haken(string name){return F<CheckBox>(name).IsChecked==true;}
    internal Optionen Werte(){
        int tempo=Combo("Tempo").SelectedIndex;
        return new Optionen{
            Regisseur=dreh.Kopie(),Galerie=GalerieWerte(),Schrift=texte.Kopie(),Speicher=SpeicherWerte(),Einfach=Haken("Einfach"),Monitore=schirme.Kopie(),Kino09=FilmWerte09(),
            Plan=AblaufWerte(),Film=FilmWerte(),Dunkel=Haken("Dunkel"),Messung=Haken("Messung"),
            Regeln=OrdnerRegeln(),Ignoriert=F<ListBox>("Ausnahmen").Items.Cast<string>().ToList(),
            Ordner=ordner.Items.Cast<string>().ToList(),Unterordner=Haken("Unterordner"),
            Name=Aktiv,Beschreibung=AktiveBeschreibung(),Favoriten=favoriten091.ToList(),Eigene=eigene.Select(p=>p.Kopie<Stil>(p.Name)).ToList(),
            Mischen=Haken("Mischen"),Uhr=Haken("Uhr"),Vollbilder=Haken("Vollbilder"),
            Modus=Combo("Modus").SelectedIndex,Einpassen=Combo("Einpassen").SelectedIndex,
            Minimum=2+Combo("Minimum").SelectedIndex,Maximum=2+Combo("Maximum").SelectedIndex,
            Wechsel=Combo("Wechsel").SelectedIndex,Sekunden=Stil.Zeiten[Combo("Sekunden").SelectedIndex],
            Abstand=Stil.Abstaende[Combo("Abstand").SelectedIndex],Bildrate=hz[Combo("Bildrate").SelectedIndex],
            Tempo=tempo,Bewegung=tempo>0,Zoom=Wert("Zoom"),Schwenk=Wert("Schwenk"),
            DauerZehntel=Wert("Dauer"),Grenzen=Wert("Grenzen")
        };
    }
    void Anzeigen(Stil s){
        setze=true;
        Combo("Modus").SelectedIndex=s.Modus;
        Combo("Minimum").SelectedIndex=s.Minimum-2;Combo("Maximum").SelectedIndex=s.Maximum-2;
        Combo("Wechsel").SelectedIndex=s.Modus>=3?0:s.Wechsel;
        PlanZeigen(s.Plan);FilmZeigen(s.Film);GalerieZeigen(s);PultZeigen(s.Regisseur);FilmZeigen09(s.Kino09);
        Combo("Einpassen").SelectedIndex=s.Einpassen;
        Combo("Sekunden").SelectedIndex=Array.IndexOf(Stil.Zeiten,s.Sekunden);
        Combo("Abstand").SelectedIndex=Array.IndexOf(Stil.Abstaende,s.Abstand);
        Combo("Bildrate").SelectedIndex=Array.IndexOf(hz,s.Bildrate);
        Combo("Tempo").SelectedIndex=s.Bewegung?s.Tempo:0;
        F<Slider>("Zoom").Value=s.Zoom;F<Slider>("Schwenk").Value=s.Schwenk;
        F<Slider>("Dauer").Value=s.DauerZehntel;F<Slider>("Grenzen").Value=s.Grenzen;
        F<CheckBox>("Vollbilder").IsChecked=s.Vollbilder;
        F<CheckBox>("Mischen").IsChecked=s.Mischen;F<CheckBox>("Uhr").IsChecked=texte.Uhr.An&&texte.Datum.An;
        setze=false;
    }
    void Aktivieren(){
        int modus=Combo("Modus").SelectedIndex;
        bool lebt=modus>=3, bewegt=Combo("Tempo").SelectedIndex!=0;
        Combo("Minimum").IsEnabled=Combo("Maximum").IsEnabled=Combo("Abstand").IsEnabled=modus!=1;
        Combo("Wechsel").IsEnabled=!lebt;F<CheckBox>("Vollbilder").IsEnabled=lebt;
        F<Slider>("Zoom").IsEnabled=F<Slider>("Schwenk").IsEnabled=bewegt;
        F<Slider>("Grenzen").IsEnabled=lebt;
        foreach(string name in new[]{"Zoom","Schwenk","Grenzen"})
            F<TextBlock>("Wert"+name).Text=Wert(name)+" %";
        double dauer=Wert("Dauer")*.1;
        F<TextBlock>("WertDauer").Text=dauer.ToString("F1",CultureInfo.GetCultureInfo("de-AT"))+" s";
        string info=lebt?"Lichtspielhaus wechselt einzelne Fotos und verschiebt die Bildkanten. Für eine feste Anzahl wähle zweimal denselben Wert.":
            modus==1?"Jedes Foto bekommt die ganze Fläche. Die Vorschau wechselt spätestens nach wenigen Sekunden.":
            modus==2?"Die Collage passt sich der Anzahl der verfügbaren Fotos an. Für bewegliche Trennlinien wähle Living Collage.":
            "Mit dem Übergang „Foto entfalten“ wächst eine Kachel zum Vollbild und kehrt in die Collage zurück.";
        F<TextBlock>("Tipp").Text=modus==5?"Unter „Kamera“ und „Übergänge“ kannst du die Effekte einzeln abspielen. Die Fotoauswahl findest du unter „Sammlung“.":modus==4?"Unter „Layouts“ wählst du die Anordnungen. Im „Ablauf“ legst du die Zeiten für Fotos, Layouts und Vollbilder fest.":info;
        F<TextBlock>("TempoTipp").Text=modus<4&&Stil.Zeiten[Combo("Sekunden").SelectedIndex]<dauer+.4?
            "Bei langen Übergängen verlängert sich das Intervall automatisch um die benötigte Zeit.":
            !bewegt?"Zoom und Schwenk sind ausgeschaltet. Die Trennlinien in Living Collage lassen sich unabhängig davon bewegen.":
            "100 % entspricht dem normalen Tempo. Mit 0 % schaltest du den jeweiligen Effekt aus. Die Bildrate hängt von Monitor und Grafikkarte ab.";
        PlanStatus();FilmStatus();Hinweise();
    }
    void StilGeaendert(object quelle,EventArgs args){
        if(setze)return;
        setze=true;
        if(quelle==Combo("Modus")&&!Kino&&kino09.Aktiv){kino09.Aktiv=false;FilmZeigen09(kino09);}
        if(quelle==F<CheckBox>("Vollbilder")&&Nr("Wand")==2&&dreh.Aktiv){
            if(Haken("Vollbilder"))dreh.Maske|=4;
            else{dreh.Maske&=~4;if(dreh.Maske==0)dreh.Maske=1;}
            AktualisiereRegie();
        }
        if(Combo("Minimum").SelectedIndex>Combo("Maximum").SelectedIndex){
            if(quelle==Combo("Minimum"))Combo("Maximum").SelectedIndex=Combo("Minimum").SelectedIndex;
            else Combo("Minimum").SelectedIndex=Combo("Maximum").SelectedIndex;
        }
        if(Combo("Modus").SelectedIndex>=3)Combo("Wechsel").SelectedIndex=0;
        Zeitgrenzen(quelle);
        Combo("Profil").SelectedIndex=0;
        setze=false;
        if(!Direkt(quelle))Aenderung();
    }
    void Auswahl(string aktiv,string markiert){
        setze=true;
        var combo=Combo("Profil");
        combo.ItemsSource=new[]{"Individuell"}.Concat(vorlagen.Concat(eigene).Select(p=>p.Name)).ToArray();
        combo.SelectedItem=aktiv;
        if(combo.SelectedIndex<0)combo.SelectedIndex=0;
        Liste.ItemsSource=eigene.Select(p=>p.Name).ToArray();
        Liste.SelectedItem=markiert;
        F<TextBlock>("Keine").Visibility=eigene.Count==0?Visibility.Visible:Visibility.Collapsed;
        setze=false;
        Tasten();
    }
    void Tasten(){
        foreach(var b in new[]{"Laden","Loeschen","Ersetzen","Umbenennen094","Einzel094"})F<Button>(b).IsEnabled=Liste.SelectedIndex>=0;
        F<Button>("Zip094").IsEnabled=eigene.Count>0;
    }
    void Nachricht(string text){F<TextBlock>("ProfilInfo").Text=text;}
    void Merken(){
        if(!PlanOK())return;
        var feld=F<TextBox>("NeuerName");
        string n=feld.Text.Trim();
        if(n.Length==0||Belegt094(n)){
            feld.Text=Profilablage094.Vorschlag(n.Length==0?quelle094:n,eigene);
            feld.Focus();feld.SelectAll();
            Nachricht(n.Length==0?"Übernimm den Vorschlag oder gib einen eigenen Namen ein.":"Name bereits vergeben. Der vorgeschlagene Name ist noch frei.");return;
        }
        string fehler=Profilablage094.Namensfehler(n);
        if(fehler!=null){Nachricht(fehler);return;}
        Protokoll();
        var neu=Werte().Kopie<Stil>(n);neu.Beschreibung=Eing("Profilbeschreibung").Text.Trim();
        eigene.Add(neu);Eing("Profilbeschreibung").Clear();Auswahl(n,n);Profilbasis094();
        Liste.ScrollIntoView(n);feld.Clear();
        Nachricht("Profil angelegt. Klicke auf „Speichern“, um es zu behalten.");
    }
    void Einrichten(Optionen o){
        o.Pruefen();
        eigene=o.Eigene.Select(s=>s.Kopie<Stil>(s.Name)).ToList();
        Combo("Modus").ItemsSource=new[]{"Einzelbilder und Collagen im Wechsel","Nur Einzelbilder","Nur Collagen","Living Collage","Living Collage Pro","Cinematic Pro"};
        PlanEinrichten();FilmEinrichten(o);Werkstatt(o);
        Combo("Tempo").ItemsSource=new[]{"Aus","Dezent","Normal","Lebhaft"};
        Combo("Wechsel").ItemsSource=new[]{"Automatisch","Überblenden","Kachel für Kachel","Foto entfalten"};
        Combo("Abstand").ItemsSource=Stil.Abstaende.Select(x=>x==0?"Ohne":x+" px").ToArray();
        Combo("Sekunden").ItemsSource=Stil.Zeiten.Select(x=>x%60==0?x/60+" Min.":x+" Sek.").ToArray();
        Combo("Minimum").ItemsSource=Enumerable.Range(2,8).ToArray();
        Combo("Maximum").ItemsSource=Enumerable.Range(2,8).ToArray();
        Combo("Bildrate").ItemsSource=new[]{"Automatisch","Bis 30 FPS","Bis 60 FPS","Bis 90 FPS","Bis 120 FPS","Bis 144 FPS"};
        Combo("Einpassen").ItemsSource=new[]{"Fläche ausfüllen und Ränder beschneiden","Ganzes Foto mit schwarzen Rändern"};
        F<CheckBox>("Unterordner").IsChecked=o.Unterordner;
        F<CheckBox>("Unterordner").Click+=delegate{Aenderung();};
        Anzeigen(o);Auswahl(o.Name,o.Name);
        for(int i=0;i<Seitenzahl;i++){
            int index=i;
            F<RadioButton>("Tab"+i).Checked+=delegate{
                for(int j=0;j<Seitenzahl;j++)F<StackPanel>("Seite"+j).Visibility=j==index?Visibility.Visible:Visibility.Collapsed;
                Umstieg(index);KinoSicht(index);Bereich(index);Bereich091(index);
            };
        }
        foreach(string c in new[]{"Modus","Minimum","Maximum","Tempo","Wechsel","Abstand","Sekunden","Bildrate","Einpassen"})
            Combo(c).SelectionChanged+=StilGeaendert;
        foreach(string s in new[]{"Dauer","Schwenk","Zoom","Grenzen"})F<Slider>(s).ValueChanged+=StilGeaendert;
        foreach(string b in new[]{"Vollbilder","Mischen"})F<CheckBox>(b).Click+=StilGeaendert;
        Combo("Profil").SelectionChanged+=delegate{
            if(setze||Aktiv=="")return;
            var gewaehlt=vorlagen.Concat(eigene).First(p=>p.Name==Aktiv);
            var neu=gewaehlt.Kopie<Stil>(gewaehlt.Name);
            if(gewaehlt.Schrift==null&&gewaehlt.Name!="Windows Classic"&&texte!=null&&
                (texte.Titel.An||texte.Zweite.An||texte.Dritte.An||texte.Uhr.An||texte.Datum.An||texte.Text!=""))neu.Schrift=texte.Kopie();
            Anzeigen(neu);
            Liste.SelectedItem=Aktiv;
            Profilbasis094();
            Aenderung();
        };
        Liste.SelectionChanged+=delegate{Tasten();};
        F<TextBox>("NeuerName").PreviewKeyDown+=delegate(object sender,KeyEventArgs e){
            if(e.Key==Key.Enter){e.Handled=true;Merken();}
        };
        F<Button>("Merken").Click+=delegate{Merken();};
        F<Button>("Laden").Click+=delegate{if(Liste.SelectedIndex>=0)Combo("Profil").SelectedItem=Liste.SelectedItem;};
        F<Button>("Ersetzen").Click+=delegate{
            if(!PlanOK())return;
            int i=Liste.SelectedIndex;if(i<0)return;
            Protokoll();
            string n=eigene[i].Name;
            string beschreibung=eigene[i].Beschreibung;
            eigene[i]=Werte().Kopie<Stil>(n);eigene[i].Beschreibung=beschreibung;Auswahl(n,n);Profilbasis094();
            Nachricht("Profil aktualisiert. Mit „Speichern“ übernimmst du die Änderungen.");
        };
        F<Button>("Loeschen").Click+=delegate{
            int i=Liste.SelectedIndex;if(i<0)return;
            Protokoll();
            string n=eigene[i].Name;
            eigene.RemoveAt(i);Verweise094(n,"");
            Nachricht("„"+n+"“ entfernt. Mit „Zurück“ wiederherstellen oder mit „Speichern“ bestätigen.");
        };
    }
 }
}
