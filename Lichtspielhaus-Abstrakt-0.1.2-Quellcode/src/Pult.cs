using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Lichtspielhaus {
 internal partial class Einstellungen {
    Drehbuch dreh=new Drehbuch();
    bool pultSperre;
    int empfehlung;
    readonly string[] regler={"Viele","ReiseTempo","Wolbung","Anlauf","Winkel07","Hoehe07","Zuschnitt","Ram07","Vor07"};
    readonly string[] typRegler={"TypKontur","TypLicht","TypLauf","TypHoehe","TypWinkel"};
    void AktualisiereRegie(){
        bool vorher=pultSperre;pultSperre=true;
        var zeiten=F<Grid>("Zeitleiste");zeiten.Children.Clear();zeiten.ColumnDefinitions.Clear();
        int gesamt=0;
        var farben=new[]{"#39BCA6","#599DDD","#EBA856","#B090DC"};
        for(int i=0;i<4;i++){
            int id=dreh.Reihe[i];bool an=(dreh.Maske&(1<<id))!=0;
            F<CheckBox>("Ein"+i).Content=Drehbuch.Teile[id];Setz("Ein"+i,an);
            F<Slider>("Zeit"+i).Value=dreh.Sekunden[id];
            F<TextBlock>("Griff"+i).Foreground=Farbe(farben[id]);
            F<TextBlock>("Lauf"+i).Text=dreh.Sekunden[id]+" s";
            F<Slider>("Zeit"+i).IsEnabled=an;
            F<Button>("Rauf"+i).IsEnabled=i>0;F<Button>("Runter"+i).IsEnabled=i<3;
            if(!an)continue;
            gesamt+=dreh.Sekunden[id];
            zeiten.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(dreh.Sekunden[id],GridUnitType.Star)});
            var b=new Border{Background=Farbe(farben[id]),Margin=new Thickness(0,0,1,0),CornerRadius=new CornerRadius(2),ToolTip=Drehbuch.Teile[id]};
            b.Tag=id;b.Cursor=Cursors.Hand;b.ToolTip=Drehbuch.Teile[id]+" in der Vorschau abspielen";
            b.MouseLeftButtonUp+=delegate{Vorspielen(id);};
            Grid.SetColumn(b,zeiten.ColumnDefinitions.Count-1);zeiten.Children.Add(b);
        }
        F<TextBlock>("RegieSumme").Text="Ein Durchlauf   ·   "+gesamt+" Sekunden";
        SterneAktualisieren091();
        pultSperre=vorher;
    }
    void Vorspielen(int abschnitt){
        verzoegerung.Stop();if(buehne!=null)buehne.Stop();
        var o=Werte();o.Kino09.Aktiv=false;o.Modus=5;o.Galerie.Art=2;o.Regisseur.Aktiv=true;o.Regisseur.Maske=1<<abschnitt;o.Vollbilder=true;
        if(abschnitt==1)o.Regisseur.Sekunden[1]=Math.Min(26,o.Regisseur.Sekunden[1]);
        var host=F<Grid>("Vorschau");host.Children.Clear();buehne=new Buehne(o,startwert,true);host.Children.Add(buehne);
        aktuelles.Text=Drehbuch.Teile[abschnitt]+" · Test";F<Button>("Weiter").IsEnabled=true;
    }
    void RegieWechsel(bool aktivieren){
        if(pultSperre||setze)return;
        if(aktivieren){
            setze=true;Setz("RegieAktiv",true);dreh.Aktiv=true;Combo("Modus").SelectedIndex=5;Combo("Wand").SelectedIndex=2;
            if((dreh.Maske&4)!=0)Setz("Vollbilder",true);setze=false;
        }
        AktualisiereRegie();Individuell();Aenderung();
    }
    internal void Sortieren(int von,int bis){
        if(von<0||von>3||bis<0||bis>3||von==bis)return;
        var reihe=dreh.Reihe.ToList();int item=reihe[von];reihe.RemoveAt(von);reihe.Insert(bis,item);dreh.Reihe=reihe.ToArray();
        RegieWechsel(true);
    }
    void PultZeigen(Drehbuch d){
        pultSperre=true;dreh=d.Kopie();Setz("RegieAktiv",dreh.Aktiv);Setz("RegieMix",dreh.Mischen);
        Setz("Kappung",d.Grenze);Setz("Breitbild",d.Panorama);Setz("Hochkant",d.Hochformat);Setz("Horizont",d.Horizont);
        Setz("Icc07",d.ICC);Setz("AutoFps",d.Adaptiv);
        var werte=new[]{d.Anzahl,d.Tempo,d.Kurve,d.Anlauf,d.Winkel,d.Hoehe,d.Beschnitt,d.RAM,d.Voraus};
        for(int i=0;i<regler.Length;i++)ZahlSetzen(regler[i],werte[i]);
        for(int i=0;i<8;i++)ZahlSetzen("Fx"+i,d.Effekte[i]);
        AktualisiereRegie();PultZahlen();pultSperre=false;
    }
    void PultZahlen(){
        foreach(string name in regler.Concat(Enumerable.Range(0,8).Select(i=>"Fx"+i)).Concat(typRegler).Concat(new[]{"SchirmX","SchirmY"})){
            F<TextBlock>("Nr"+name).Text=Wert(name)+(name=="TypWinkel"?"°":name=="Ram07"?" MB":name=="Vor07"?" Szenen":name=="Viele"||name=="TypLicht"?"":" %");
        }
        F<Slider>("Zyklus").IsEnabled=Nr("Wand")>0&&!(dreh.Aktiv&&Nr("Wand")==2);
    }
    void PultNeu(object sender,EventArgs args){
        if(setze||pultSperre)return;
        if(sender==F<Slider>("Zuschnitt"))Setz("Kappung",true);
        dreh.Anzahl=Wert("Viele");dreh.Tempo=Wert("ReiseTempo");dreh.Kurve=Wert("Wolbung");dreh.Anlauf=Wert("Anlauf");
        dreh.Winkel=Wert("Winkel07");dreh.Hoehe=Wert("Hoehe07");dreh.Beschnitt=Wert("Zuschnitt");
        dreh.RAM=Wert("Ram07");dreh.Voraus=Wert("Vor07");dreh.Grenze=Haken("Kappung");dreh.ICC=Haken("Icc07");
        dreh.Horizont=Haken("Horizont");dreh.Hochformat=Haken("Hochkant");dreh.Panorama=Haken("Breitbild");dreh.Adaptiv=Haken("AutoFps");
        for(int i=0;i<8;i++)dreh.Effekte[i]=Wert("Fx"+i);
        PultZahlen();Individuell();Aenderung();
    }
    void TypZeigen(){
        if(texte==null)return;
        pultSperre=true;
        Combo("TypTeil").SelectedIndex=teil;
        var z=texte.Teil(teil);
        Setz("TypDatum",texte.Fotodatum);Setz("TypVerlauf",z.Verlauf);Setz("TypAuto",z.Kontrast);Setz("TypGlas",z.Glas);
        Eing("TypFarbe").Text=z.Endfarbe;ZahlSetzen("TypKontur",z.Kontur);ZahlSetzen("TypLicht",z.Leuchten);
        Combo("TypAnimation").SelectedIndex=z.Animation;Setz("TypPosition",z.Automatisch);
        ZahlSetzen("TypLauf",z.Laufweite);ZahlSetzen("TypHoehe",z.Zeilen);ZahlSetzen("TypWinkel",z.Winkel);
        PultZahlen();pultSperre=false;
    }
    void TypNeu(object sender,EventArgs e){
        if(pultSperre||setze||block)return;
        var z=texte.Teil(teil);texte.Fotodatum=Haken("TypDatum");z.Verlauf=Haken("TypVerlauf");z.Kontrast=Haken("TypAuto");z.Glas=Haken("TypGlas");
        z.Animation=Nr("TypAnimation");z.Automatisch=Haken("TypPosition");
        z.Kontur=Wert("TypKontur");z.Leuchten=Wert("TypLicht");z.Laufweite=Wert("TypLauf");z.Zeilen=Wert("TypHoehe");z.Winkel=Wert("TypWinkel");
        if(Hex(Eing("TypFarbe").Text))z.Endfarbe=Eing("TypFarbe").Text;
        PultZahlen();TextLive();
    }
    void PultStart(){
        Listen("TypTeil",new[]{"Uhrzeit","Datum","Text 1","Text 2","Text 3"});
        Listen("TypAnimation",SchriftEbene.Animationen);
        Combo("TypAnimation").SelectionChanged+=TypNeu;F<CheckBox>("TypPosition").Click+=TypNeu;
        Listen("TypToken",new[]{"Platzhalter einfügen …"}.Concat(SchriftEbene.Variablen.Select(n=>"{"+n+"}")).ToArray());
        Combo("TypTeil").SelectionChanged+=delegate{if(!pultSperre&&!setze)F<RadioButton>("Teil"+Nr("TypTeil")).IsChecked=true;};
        Combo("TypToken").SelectionChanged+=delegate{
            if(pultSperre||setze||Nr("TypToken")==0)return;
            if(teil<2)F<RadioButton>("Teil2").IsChecked=true;
            var text=Eing("EigenerText");string token=Combo("TypToken").SelectedItem.ToString();
            if(text.Text.Length+token.Length<1000)text.Text+=String.IsNullOrEmpty(text.Text)?token:" "+token;
            Combo("TypToken").SelectedIndex=0;
        };
        foreach(string n in new[]{"TypDatum","TypVerlauf","TypAuto","TypGlas"})F<CheckBox>(n).Click+=TypNeu;
        foreach(string n in typRegler)F<Slider>(n).ValueChanged+=TypNeu;
        Eing("TypFarbe").TextChanged+=TypNeu;AktionAn("TypWahl",()=>FarbeDialog("TypFarbe"));
        AktionAn("TypZurueck",()=>F<RadioButton>("Tab8").IsChecked=true);
        for(int i=0;i<4;i++){
            int j=i;var grip=F<TextBlock>("Griff"+j);var row=F<Border>("Takt"+j);
            grip.MouseMove+=delegate(object x,MouseEventArgs ev){if(ev.LeftButton==MouseButtonState.Pressed)DragDrop.DoDragDrop(grip,new DataObject("Lichtspielhaus.Ansicht",j),DragDropEffects.Move);};
            row.Drop+=delegate(object x,DragEventArgs ev){if(ev.Data.GetDataPresent("Lichtspielhaus.Ansicht")&&ev.Data.GetData("Lichtspielhaus.Ansicht") is int)Sortieren((int)ev.Data.GetData("Lichtspielhaus.Ansicht"),j);};
            AktionAn("Rauf"+i,()=>Sortieren(j,j-1));AktionAn("Runter"+i,()=>Sortieren(j,j+1));
            F<CheckBox>("Ein"+i).Click+=delegate{
                int bit=1<<dreh.Reihe[j];if(Haken("Ein"+j))dreh.Maske|=bit;else if(dreh.Maske!=bit)dreh.Maske&=~bit;
                RegieWechsel(true);
            };
            F<Slider>("Zeit"+i).ValueChanged+=delegate{if(!pultSperre&&!setze){dreh.Sekunden[dreh.Reihe[j]]=Wert("Zeit"+j);RegieWechsel(true);}};
        }
        F<CheckBox>("RegieAktiv").Click+=delegate{dreh.Aktiv=Haken("RegieAktiv");RegieWechsel(dreh.Aktiv);};
        F<CheckBox>("RegieMix").Click+=delegate{dreh.Mischen=Haken("RegieMix");RegieWechsel(true);};
        AktionAn("VonVorn",delegate{RegieWechsel(true);Vorschau();});
        AktionAn("Halt07",delegate{if(buehne!=null)buehne.Pause();});
        AktionAn("RegieSpeichern",delegate{F<RadioButton>("Tab2").IsChecked=true;Eing("NeuerName").Focus();});
        foreach(string n in regler.Concat(Enumerable.Range(0,8).Select(i=>"Fx"+i)))F<Slider>(n).ValueChanged+=PultNeu;
        foreach(string n in new[]{"Kappung","Breitbild","Hochkant","Horizont","Icc07","AutoFps"})F<CheckBox>(n).Click+=PultNeu;
        foreach(int n in new[]{0,10,20,35}){
            int wert=n;AktionAn("Kappe"+n,delegate{Setz("Kappung",true);ZahlSetzen("Zuschnitt",wert);PultNeu(null,EventArgs.Empty);});
        }
        AktionAn("ZumPfad",()=>F<RadioButton>("Tab9").IsChecked=true);
        AktionAn("ReiseTest",()=>Vorspielen(1));
        F<Button>("Uebernehmen07").IsEnabled=false;
        var ausgabe=F<TextBlock>("Messwert07");
        ausgabe.Text="Grafikstufe "+(RenderCapability.Tier>>16)+" von 2. Der Test misst die Vorschau. Das Speicherziel gilt für dekodierte Fotos pro Wiedergabe.";
        AktionAn("Uebernehmen07",delegate{if(empfehlung!=0)Combo("Bildrate").SelectedIndex=Array.IndexOf(hz,empfehlung);});
        var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(300)};
        var messung=new List<double>();Buehne pruefung=null;DateTime beginn=DateTime.MinValue;
        AktionAn("Messen07",delegate{
            Combo("Bildrate").SelectedIndex=0;Vorschau();pruefung=buehne;messung.Clear();beginn=DateTime.UtcNow;
            F<Button>("Uebernehmen07").IsEnabled=false;ausgabe.Text="Vorschau wird gemessen …";
        });
        timer.Tick+=delegate{
            if(buehne==null||!fenster.IsVisible)return;
            if(Reiter==15){
                int phase=buehne.Phase;
                foreach(Border teilbalken in F<Grid>("Zeitleiste").Children){
                    bool laeuft=phase==(int)teilbalken.Tag;
                    teilbalken.Opacity=phase<0||laeuft?1:.56;
                    if(!laeuft){teilbalken.Child=null;continue;}
                    var marker=teilbalken.Child as Border;
                    if(marker==null)teilbalken.Child=marker=new Border{Width=3,HorizontalAlignment=HorizontalAlignment.Left,Background=Brushes.White,IsHitTestVisible=false};
                    marker.Margin=new Thickness(Math.Max(0,teilbalken.ActualWidth-3)*buehne.Fortschritt,0,0,0);
                }
                F<Button>("Halt07").Content=buehne.Pausiert?"Weiter":"Pause";
                F<TextBlock>("RegieStand").Text=aktuelles.Text.EndsWith(" · Test")?"Einzelvorschau   ·   Mit „Neu starten“ spielst du wieder das gesamte Programm.":!Kino||Nr("Wand")!=2||!dreh.Aktiv?"Mit „Neu starten“ aktivierst du die Regie für Cinematic Gallery.":
                    (phase<0?"Vorschau":Drehbuch.Teile[phase])+"   ·   Vorschau mit verkürzten Zeiten. Im Vollbild gelten die eingestellten Sekunden.";
            }
            if(pruefung==null)return;
            if(buehne!=pruefung||buehne.Pausiert){ausgabe.Text="Einstellungen geändert. Bitte den Test neu starten.";pruefung=null;return;}
            double t=(DateTime.UtcNow-beginn).TotalSeconds;
            if(t>2&&buehne.Frequenz>0)messung.Add(buehne.Frequenz);
            ausgabe.Text="Messung läuft   ·   "+Math.Max(0,Math.Ceiling(10-t))+" s";
            if(t>=10){
                pruefung=null;
                if(messung.Count<4){ausgabe.Text="Zu wenige Messwerte. Bitte mit Fotos erneut starten.";return;}
                double rate=messung.OrderBy(v=>v).Skip(messung.Count/4).First();
                empfehlung=hz.Where(v=>v>0&&v<=rate*1.1).DefaultIfEmpty(30).Max();
                F<Button>("Uebernehmen07").IsEnabled=true;
                ausgabe.Text=rate.ToString("0.#")+" FPS im unteren Viertel   ·   "+(Environment.WorkingSet/1048576)+" MB RAM   ·   "+buehne.Ladezeit.ToString("0")+" ms Ladezeit. Empfehlung für die Vorschau "+empfehlung+" FPS.";
            }
        };
        fenster.Closed+=delegate{timer.Stop();};timer.Start();
    }
 }
}
