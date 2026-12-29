using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Lichtspielhaus {
 internal partial class Editor {
    internal static readonly string[] Farbquellen={
        "Hauptfoto","Hauptfoto · dominant","Alle · Mittelwert","Alle · dominant",
        "Alle · nach Fläche","Alle · leuchtend","Eigene Palette"
    };
    internal static readonly string[] Harmonien={
        "Natürlich","Komplementär","Komplementärer Akzent","Analog","Triadisch","Monochrom"
    };
    static readonly string[] Farbnamen={"Hintergrund","Grundton","Schatten","Akzent"};
    void EigeneFarbe(int i){
        Halt();
        var welt=P.Szene.Farbwelt;
        string[] palette=welt.Eigene.Split(' ');
        using(var dlg=new System.Windows.Forms.ColorDialog{FullOpen=true,Color=System.Drawing.ColorTranslator.FromHtml(palette[i])}){
            if(dlg.ShowDialog(new Besitzer(W))!=System.Windows.Forms.DialogResult.OK)return;
            Merken();
            palette[i]="#"+(dlg.Color.ToArgb()&0xffffff).ToString("X6");
            welt.Eigene=String.Join(" ",palette);NeuZeichnen();Tools();
        }
    }
    Farbsatz VorschauFarben(){
        var s=aktuell.S;
        var farben=Farbsatz.Bestimmen(aktuell,stage.Jetzt==null?null:stage.Jetzt.Rahmen);
        if(s.Farbwelt.Tageszeit&&String.IsNullOrEmpty(s.Farbwelt.Fixiert))farben=farben.Tageszeit(DateTime.Now.TimeOfDay.TotalHours,s.Palette==3);
        return farben;
    }
    void Farbwerkzeug(Szene s){
        var kopf=new DockPanel();
        Add(kopf,Knopf("","\uE72B",()=>Seite(10),"Frei","Zurück zu Nachklang"),0,0,7);
        Add(kopf,T("Farbwelt",22,"Ink",true));Add(Ecke,kopf,0,0,0,6);Linie();
        var welt=s.Farbwelt;
        bool fixiert=!String.IsNullOrEmpty(welt.Fixiert);
        var reihe=new UniformGrid{Rows=1};
        var muster=new Border[4];
        for(int i=0;i<4;i++){
            muster[i]=new Border{Height=30,CornerRadius=new CornerRadius(4)};
            Add(reihe,muster[i],1,0,1);
        }
        Action zeigen=()=>{
            if(stage.Jetzt==null||aktuell==null)return;
            var farben=VorschauFarben();
            var alle=new[]{farben.Papier,farben.Ton,farben.Tinte,farben.Akzent};
            for(int i=0;i<4;i++){
                muster[i].Background=new SolidColorBrush(alle[i]);
                muster[i].ToolTip=Farbnamen[i]+"   "+Farbsatz.Hex(alle[i]);
            }
        };
        zeigen();Add(Ecke,reihe,0,6,0,8);
        Option("Palette einfrieren",fixiert,v=>{
            P.Szene.Farbwelt.Fixiert=v&&stage.Jetzt!=null?stage.Jetzt.AktuelleFarben.Speichern():"";
            Tools();
        });
        if(fixiert){
            Notiz("Diese Farben gelten auch für neue Fotos und zu anderen Tageszeiten. Löse die Sperre, um die Farben wieder zu bearbeiten.");
            return;
        }
        Linie();
        Liste("Farbquelle",Farbquellen,welt.Quelle,n=>P.Szene.Farbwelt.Quelle=n);
        if(welt.Quelle==6){
            var raster=new UniformGrid{Rows=1};
            var palette=welt.Eigene.Split(' ');
            for(int i=0;i<4;i++){
                int n=i;
                var b=Knopf("","",()=>EigeneFarbe(n),"",Farbnamen[i]+"   "+palette[i]);
                b.Padding=new Thickness(3);
                b.Content=new Border{Width=33,Height=23,CornerRadius=new CornerRadius(4),Background=new SolidColorBrush(Galerie.Ton(palette[i]))};
                Add(raster,b,1,0,1);
            }
            Add(Ecke,raster);
            Notiz("Wähle die Farben für Hintergrund, Grundton, Schatten und Akzent. Die obere Reihe zeigt das Ergebnis mit deinen Einstellungen.");
        }
        if(welt.Quelle==4)Notiz("Größere Bildfelder beeinflussen die Palette stärker. Maßgeblich ist die Aufteilung beim Einblenden.");
        if(welt.Quelle==3)Notiz("Die häufigsten Farbtöne aller Fotos bestimmen Grundton und Akzent.");
        Liste("Stimmung",new[]{"Original","Warm","Kühl","Schwarzweiß"},s.Palette,n=>P.Szene.Palette=n);
        if(s.Palette!=3)Liste("Harmonie",Harmonien,welt.Harmonie,n=>P.Szene.Farbwelt.Harmonie=n);
        Regler("Kontrast",welt.Kontrast,25,175," %",n=>{P.Szene.Farbwelt.Kontrast=n;zeigen();});
        Option("Sanfter Farbwechsel",welt.Weich,v=>P.Szene.Farbwelt.Weich=v);
    }
 }
}
