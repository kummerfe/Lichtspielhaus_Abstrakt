using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Media;

namespace Lichtspielhaus {
 internal partial class Einstellungen {
    int maske,fest;
    bool ProModus{get{return Combo("Modus").SelectedIndex>=4;}}
    bool Fest{get{return Combo("Wahl").SelectedIndex==3;}}
    bool PlanLeer{get{return !kino09.Aktiv&&ProModus&&!Fest&&maske==0;}}
    static readonly string[] zeitenNamen={"Foto","Form","Voll","Halt"};
    readonly Button[] tasten=new Button[7];
    readonly TextBlock aktuelles=new TextBlock{FontSize=14,FontWeight=FontWeights.SemiBold,Foreground=Farbe("#005A54")};
    readonly TextBlock[] marken=new TextBlock[7];
    static Brush Farbe(string hex){
        var b=(SolidColorBrush)new BrushConverter().ConvertFromString(hex);
        b.Freeze();return b;
    }
    static Image Miniatur(int typ){
        var gruppe=new DrawingGroup();
        var farben=new[]{"#08675F","#80C5BB","#F0B472","#58989B","#A8D9D0","#416478","#E29559"};
        int n=new[]{3,4,3,5,7,5,6}[typ];
        var form=new Form(typ,n,false,.45,typ==6?91:0);
        form.Berechnen(2.4);
        using(var dc=gruppe.Open()){
            for(int i=0;i<n;i++){
                var r=form.Felder[i];
                var pixel=new Rect(r.X*55,r.Y*33,Math.Max(.5,r.Width*55-1.6),Math.Max(.5,r.Height*33-1.6));
                dc.DrawRoundedRectangle(Farbe(farben[i%farben.Length]),null,pixel,1.4,1.4);
            }
        }
        gruppe.Freeze();
        return new Image{Source=new DrawingImage(gruppe),Width=54,Height=32,VerticalAlignment=VerticalAlignment.Center};
    }
    void Karte(int i){
        var inhalt=new Grid{Width=176};
        inhalt.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(55)});
        inhalt.ColumnDefinitions.Add(new ColumnDefinition());
        inhalt.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(16)});
        inhalt.Children.Add(Miniatur(i));
        var text=new TextBlock{Text=Form.Namen[i],FontSize=13,Margin=new Thickness(9,0,0,0),VerticalAlignment=VerticalAlignment.Center};
        Grid.SetColumn(text,1);inhalt.Children.Add(text);
        var marke=marken[i]=new TextBlock{Text="✓",FontSize=15,FontWeight=FontWeights.Bold,VerticalAlignment=VerticalAlignment.Center,Foreground=Farbe("#036E63")};
        Grid.SetColumn(marke,2);inhalt.Children.Add(marke);
        var b=tasten[i]=new Button{Content=inhalt,Padding=new Thickness(3),Margin=new Thickness(3),
            ToolTip=Form.Texte[i],Name="Layout"+i};
        b.Click+=delegate{
            if(Fest)fest=i;
            else{maske^=1<<i;if((maske&(1<<i))!=0)fest=i;}
            StilGeaendert(b,EventArgs.Empty);
        };
        fenster.RegisterName(b.Name,b);
        F<System.Windows.Controls.Primitives.UniformGrid>("Karten").Children.Add(b);
    }
    void PlanEinrichten(){
        for(int i=0;i<7;i++)Karte(i);
        var hinweis=new StackPanel{Margin=new Thickness(14,0,0,0),VerticalAlignment=VerticalAlignment.Center};
        hinweis.Children.Add(new TextBlock{Text="In der Vorschau",FontSize=12,Foreground=Farbe("#506574")});
        hinweis.Children.Add(aktuelles);
        F<System.Windows.Controls.Primitives.UniformGrid>("Karten").Children.Add(hinweis);
        Combo("Wahl").ItemsSource=new[]{"Zufällig","Intelligent","Nacheinander","Fest"};
        Combo("Effekt").ItemsSource=new[]{"Soft Expand","Push & Flow","Beide im Wechsel"};
        Combo("Uebernahme").ItemsSource=new[]{"Möglichst alle austauschen","Ein Foto behalten","Wie in Version 1.5"};
        Combo("Uebernahme").SelectionChanged+=StilGeaendert;
        Combo("Wahl").SelectionChanged+=StilGeaendert;
        Combo("Effekt").SelectionChanged+=StilGeaendert;
        F<Button>("ZuZeiten").Click+=delegate{F<RadioButton>("Tab4").IsChecked=true;};
        F<Button>("AktivierePro").Click+=delegate{Combo("Modus").SelectedIndex=4;};
        F<Button>("AlleLayouts").Click+=delegate{maske=127;StilGeaendert(null,EventArgs.Empty);};
        F<Button>("Leeren").Click+=delegate{maske=0;StilGeaendert(null,EventArgs.Empty);};
        F<Slider>("Formzeit").ValueChanged+=StilGeaendert;
        F<CheckBox>("Sperre").Click+=StilGeaendert;
        F<CheckBox>("Fliessend").Click+=StilGeaendert;
        int[] werte=Enumerable.Range(2,599).ToArray();
        foreach(string k in zeitenNamen)foreach(string seite in new[]{"Von","Bis"}){
            var cb=Combo(k+seite);cb.ItemsSource=werte;
            cb.MaxDropDownHeight=260;
            AutomationProperties.SetName(cb,k+" "+seite+" in Sekunden");
            cb.SelectionChanged+=StilGeaendert;
        }
    }
    void PlanZeigen(Ablauf p){
        maske=p.Layouts;fest=p.Fest;
        Combo("Uebernahme").SelectedIndex=p.Uebernahme;
        Combo("Wahl").SelectedIndex=p.Wahl;Combo("Effekt").SelectedIndex=p.Effekt;
        F<CheckBox>("Sperre").IsChecked=p.Sperre;F<CheckBox>("Fliessend").IsChecked=p.Fliessend;
        F<Slider>("Formzeit").Value=p.Formzeit;
        int[] werte={p.FotoVon,p.FotoBis,p.FormVon,p.FormBis,p.VollVon,p.VollBis,p.HaltVon,p.HaltBis};
        int pos=0;
        foreach(string k in zeitenNamen)foreach(string seite in new[]{"Von","Bis"})Combo(k+seite).SelectedIndex=werte[pos++]-2;
    }
    int Sek(string k){return Combo(k).SelectedIndex+2;}
    Ablauf AblaufWerte(){
        return new Ablauf{Uebernahme=Combo("Uebernahme").SelectedIndex,Layouts=maske==0?1:maske,Wahl=Combo("Wahl").SelectedIndex,Fest=fest,Formzeit=Wert("Formzeit"),
            Effekt=Combo("Effekt").SelectedIndex,Fliessend=Haken("Fliessend"),Sperre=Haken("Sperre"),
            FotoVon=Sek("FotoVon"),FotoBis=Sek("FotoBis"),FormVon=Sek("FormVon"),FormBis=Sek("FormBis"),
            VollVon=Sek("VollVon"),VollBis=Sek("VollBis"),HaltVon=Sek("HaltVon"),HaltBis=Sek("HaltBis")};
    }
    void Zeitgrenzen(object sender){
        foreach(var k in zeitenNamen){
            var l=Combo(k+"Von");var r=Combo(k+"Bis");
            if(l.SelectedIndex>r.SelectedIndex){
                if(sender==r)l.SelectedIndex=r.SelectedIndex;
                else r.SelectedIndex=l.SelectedIndex;
            }
        }
        if(sender==Combo("Wahl")&&Fest&&maske!=0&&(maske&(1<<fest))==0)
            fest=Enumerable.Range(0,7).First(i=>(maske&(1<<i))!=0);
    }
    void Umstieg(int index){
        bool gesperrt=!ProModus&&(index==3||index==4);
        F<Border>("Umstieg").Visibility=gesperrt?Visibility.Visible:Visibility.Collapsed;
        for(int i=3;i<=4;i++)F<StackPanel>("Seite"+i).Visibility=i==index&&!gesperrt?Visibility.Visible:Visibility.Collapsed;
    }
    bool PlanOK(){
        if(!KinoOK())return false;
        if(!PlanLeer)return true;
        F<RadioButton>("Tab3").IsChecked=true;
        tasten[0].Focus();return false;
    }
    void PlanStatus(){
        bool pro=ProModus,auto=Combo("Wahl").SelectedIndex<=1;
        Umstieg(F<RadioButton>("Tab3").IsChecked==true?3:F<RadioButton>("Tab4").IsChecked==true?4:0);
        Combo("Sekunden").Visibility=Combo("Wechsel").Visibility=pro?Visibility.Collapsed:Visibility.Visible;
        F<Button>("ZuZeiten").Visibility=Combo("Effekt").Visibility=pro?Visibility.Visible:Visibility.Collapsed;
        F<StackPanel>("Mehrfach").Visibility=Fest?Visibility.Hidden:Visibility.Visible;
        int gesetzt=0;
        for(int i=0;i<7;i++){
            bool aktiv=Fest?i==fest:(maske&(1<<i))!=0;
            if(aktiv)gesetzt++;
            var b=tasten[i];
            b.Background=Farbe(aktiv?"#E8F6F2":"#F9FAFC");
            b.Foreground=Farbe(aktiv?"#134943":"#536572");
            b.BorderBrush=Farbe(aktiv?"#82BDB2":"#DCE3E9");
            marken[i].Visibility=aktiv?Visibility.Visible:Visibility.Hidden;
            AutomationProperties.SetName(b,Form.Namen[i]+(aktiv?" ausgewählt":" abgewählt"));
        }
        F<CheckBox>("Sperre").IsEnabled=auto&&gesetzt>1;
        var hinweis=F<TextBlock>("LayoutInfo");
        hinweis.Foreground=Farbe(PlanLeer?"#983C20":"#265657");
        hinweis.Text=PlanLeer?"Wähle mindestens ein Layout aus, um fortzufahren.":
            Fest?"Nur "+Form.Namen[fest]+" ist aktiv. Klicke für ein anderes festes Layout auf dessen Vorschau.":
            gesetzt==1?"Ein Layout ist aktiv. Bei variabler Fotoanzahl kann sich seine Aufteilung ändern.":
            Combo("Wahl").SelectedIndex==1?"Lichtspielhaus vergleicht die Bildformate und bevorzugt einen möglichst kleinen Beschnitt.":
            Combo("Wahl").SelectedIndex==2?"Die ausgewählten Layouts laufen zeilenweise von links nach rechts und beginnen anschließend wieder von vorn.":
            "Bei jedem Layoutwechsel wird eine der markierten Anordnungen zufällig gewählt.";
        F<TextBlock>("Fuss").Foreground=Farbe(PlanLeer?"#983C20":"#506574");
        F<TextBlock>("Fuss").Text=PlanLeer?"Bitte unter „Layouts“ eine Anordnung wählen.":VorschauHinweis092();
        foreach(string s in new[]{"VollVon","VollBis","HaltVon","HaltBis","Effekt"})Combo(s).IsEnabled=Haken("Vollbilder");
        F<Slider>("Formzeit").IsEnabled=Haken("Fliessend");
        F<TextBlock>("WertFormzeit").Text=Haken("Fliessend")?(Wert("Formzeit")*.1).ToString("F1",CultureInfo.GetCultureInfo("de-AT"))+" s":"Direkt";
        int art=Combo("Uebernahme").SelectedIndex;
        F<TextBlock>("AblaufInfo").Text=art==2?
            "Die neue Collage übernimmt so viele Fotos wie möglich. Nur zusätzliche Kacheln erhalten neue Bilder.":art==1?
            "Ein möglichst neues Foto bleibt. Die anderen wechseln, soweit genug Bilder verfügbar sind.":
            "Die nächste Collage zeigt möglichst andere Fotos. Bei kleinen Sammlungen bleiben nur die nötigen Bilder.";
    }
 }
}
