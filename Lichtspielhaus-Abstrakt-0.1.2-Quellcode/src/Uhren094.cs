using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Lichtspielhaus {
 internal partial class Einstellungen {
    static string[] Uhrmodelle094 {get{return new[]{"Digital","Élégance","Minimal","Station"};}}
    readonly Zifferblattprobe094 probe094=new Zifferblattprobe094();
    void UhrenStart094(){
        Listen("Uhrdesign094",Uhrmodelle094);Listen("UhrKurz094",Uhrmodelle094);
        Listen("Gleiten094",new[]{"Gleitend","Tickend"});
        F<Grid>("Zifferblatt094").Children.Add(probe094);
        Combo("UhrKurz094").SelectionChanged+=delegate{
            if(kompakt&&!aktualisiere092&&!block&&!setze)Uhrwahl094(Nr("UhrKurz094"));
        };
        Combo("Uhrdesign094").SelectionChanged+=delegate{
            if(!block&&!setze)Uhrwahl094(Nr("Uhrdesign094"));
        };
        F<Slider>("Durchmesser094").ValueChanged+=UhrNeu094;
        F<CheckBox>("Sekundenzeiger094").Click+=UhrNeu094;
        F<CheckBox>("Uhrdatum094").Click+=UhrNeu094;
        Combo("Gleiten094").SelectionChanged+=UhrNeu094;
        F<CheckBox>("Textschatten").Click+=delegate{probe094.InvalidateVisual();};
    }
    void Uhrwahl094(int art){
        texte.Uhrdesign=art;texte.Uhr.An=true;
        SchriftAnzeigen();TextLive();
        if(kompakt)KurzLaden092();
    }
    void UhrNeu094(object sender,EventArgs args){
        if(block||setze)return;
        texte.Durchmesser=Wert("Durchmesser094");
        texte.Sekundenzeiger=Haken("Sekundenzeiger094");
        texte.Gleitend=Nr("Gleiten094")==0;
        texte.Datum.An=Haken("Uhrdatum094");
        Setz("Uhr",texte.Uhr.An&&texte.Datum.An);
        UhrDetails094();TextLive();
    }
    void UhrDetails094(){
        Combo("Gleiten094").IsEnabled=texte.Sekundenzeiger;
        F<TextBlock>("NrUhrmass094").Text=texte.Durchmesser+" %";
        probe094.Modell(texte);
    }
    void UhrenZeigen094(){
        bool analog=teil==0&&texte.Uhrdesign!=0;
        bool datum=teil==1&&texte.Analog;
        F<Grid>("Uhrwahl094").Visibility=Sicht(teil==0);
        Combo("Uhrdesign094").SelectedIndex=Combo("UhrKurz094").SelectedIndex=texte.Uhrdesign;
        Combo("Format").Visibility=Sicht(teil<2&&!analog);
        foreach(string name in new[]{"Analogfeld094","Uhrmass094","Uhrdatum094"})
            F<FrameworkElement>(name).Visibility=Sicht(analog);
        foreach(string name in new[]{"Schriftwahl094","Schriftgrad094","Farbwahl094","Schild","Schriftsets094"})
            F<FrameworkElement>(name).Visibility=Sicht(!analog);
        F<StackPanel>("Anker094").Visibility=Sicht(!datum);
        F<TextBlock>("Uhrhinweis094").Text=analog?
            "Ziehe die Uhr in der Fotovorschau an ihren Platz. Der Durchmesser bezieht sich auf die Bildschirmhöhe. Das Datum bewegt sich mit der Uhr.":
            datum?"Das Datum steht unter der Analoguhr. Ziehe beide gemeinsam in der Vorschau an ihren Platz.":
            "Ziehe Uhr, Datum und Text in der Vorschau an ihre Position. Oben in der Schriftliste stehen die Favoriten.";
        ZahlSetzen("Durchmesser094",texte.Durchmesser);
        Setz("Sekundenzeiger094",texte.Sekundenzeiger);Setz("Uhrdatum094",texte.Datum.An);
        Combo("Gleiten094").SelectedIndex=texte.Gleitend?0:1;
        UhrDetails094();
    }
 }

 // Show the hands at a legible size even if the actual overlay is only 5 % high.
 internal sealed class Zifferblattprobe094:FrameworkElement {
    Beschriftung b;
    long letzter=-1;
    internal Zifferblattprobe094(){
        IsVisibleChanged+=delegate{
            CompositionTarget.Rendering-=Bild;
            if(IsVisible)CompositionTarget.Rendering+=Bild;
        };
        Unloaded+=delegate{CompositionTarget.Rendering-=Bild;};
    }
    internal void Modell(Beschriftung neu){b=neu;letzter=-1;InvalidateVisual();}
    void Bild(object sender,EventArgs e){
        if(b==null)return;
        long jetzt=DateTime.Now.Ticks/(b.Sekundenzeiger&&b.Gleitend?TimeSpan.TicksPerSecond/30:TimeSpan.TicksPerSecond);
        if(jetzt==letzter)return;
        letzter=jetzt;InvalidateVisual();
    }
    protected override void OnRender(DrawingContext dc){
        if(b==null)return;
        double d=Math.Min(ActualWidth,ActualHeight);
        dc.PushTransform(new TranslateTransform((ActualWidth-d)/2,(ActualHeight-d)/2));
        Analog094.Draw(dc,b.Uhrdesign,d,DateTime.Now,b.Sekundenzeiger,b.Gleitend,b.Uhr.Schatten);
        dc.Pop();
    }
 }
}
