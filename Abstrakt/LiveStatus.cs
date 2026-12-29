using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace Lichtspielhaus {
 internal partial class Editor {
    readonly DispatcherTimer liveTakt=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(250)};
    void StatusOptionen(){
        Linie();Label("Vorschau");
        Option("Live-Status",P.Statuszeile,v=>{P.Statuszeile=v;Tools();});
        if(!P.Statuszeile)return;
        Option("Fortschritt",P.Fortschritt,v=>P.Fortschritt=v);
        Option("Technische Details",P.Technik,v=>P.Technik=v);
    }
    static string Uhrwert(double sek){
        if(double.IsInfinity(sek))return "∞";
        long n=(long)Math.Max(0,sek);
        return (n>=3600?(n/3600).ToString("00")+":":"")+(n/60%60).ToString("00")+":"+(n%60).ToString("00");
    }
    static string Bis(double rest){return Uhrwert(Math.Ceiling(rest));}
    void ZeigeStand(string name,string text){
        var t=F<TextBlock>(name);
        if(t.Text!=text){t.Text=text;t.ToolTip=text;}
    }
    void Live(){
        var v=stage.Bild;
        bool an=P.Statuszeile&&anprobeProfil==null&&v!=null&&!kleinmodus&&!weg;
        F<StackPanel>("Live").Visibility=an?Visibility.Visible:Visibility.Collapsed;
        if(!an){liveTakt.Stop();return;}
        var s=v.S;
        bool lauf=spiel!=null&&spiel.Aktiv;
        var takt=lauf?spiel.Zeiten:null;
        double seit=lauf?spiel.Laufzeit:0;
        double dauer=lauf?takt.Ende-takt.Beginn:s.Unbegrenzt?double.PositiveInfinity:s.Dauer;
        int nr=lauf?spielIndex:P.Aktiv;
        string layout=v.Fotos.Length==1?"Einzelbild":v.Fotos.Length==2?"Duo":v.Fotos.Length==3?"Trio":v.Fotos.Length+" Fotos";
        string animation=s.Animation>0?Collagen.Name(s):s.Dynamisch?"Dynamisch":"";
        string kamera=stage.Jetzt.Kameraname;
        if(kamera=="")kamera=s.Bilder.Take(v.Fotos.Length).Any(a=>a.Kamera!=-1)?"Je Foto":s.Bewegung?Kameras[s.Kamera]:"Still";
        bool zurSzene=lauf?takt.SzeneFaellig:s.Fotozeit==0||s.Fotozeit>=dauer;
        int effekt=zurSzene&&P.Szenen.Count>1&&s.Szenenwechsel>=0?s.Szenenwechsel:s.Wechsel;
        if(lauf&&zurSzene&&P.Szenen.Count>1&&!takt.Letzte){
            var ziel=P.Szenen[takt.Naechste];
            effekt=ziel.Szenenwechsel>=0?ziel.Szenenwechsel:ziel.Wechsel;
        }
        string uebergang=lauf&&zurSzene&&takt.Letzte?"Ende":Uebergaenge[effekt];
        if(s.Animation>0&&s.Originalablauf&&!zurSzene)uebergang="Originalablauf";
        string bild=String.Join("   ·   ",new[]{animation,stile[s.Stil],layout,kamera,uebergang}.Where(t=>t!=""));
        ZeigeStand("LiveBild",bild);
        double foto=lauf?takt.Fototermin-spiel.Jetzt:s.Fotozeit>0?s.Fotozeit:double.PositiveInfinity;
        double rest=dauer-seit;
        if(!(lauf&&takt.Letzte||!lauf&&!P.Wiederholen&&nr==P.Szenen.Count-1))foto=Math.Min(foto,rest);
        else if(foto>=rest)foto=double.PositiveInfinity;
        string zeile=(vorfuehren?"Probe ":"Szene ")+(nr+1)+"/"+P.Szenen.Count+"    "+Uhrwert(seit)+"   ·   Rest "+Bis(rest);
        if(!double.IsInfinity(foto))zeile+="   ·   Fotos in "+Bis(foto);
        if(s.Stil>=2){
            double muster=s.MusterUhr?s.Musterzeit-stage.Musterlauf%s.Musterzeit:double.PositiveInfinity;
            if(s.Farbwelt.MusterBeimBild)muster=Math.Min(muster,foto);
            if(!double.IsInfinity(muster))zeile+="   ·   Muster in "+Bis(muster);
        }
        if(lauf&&takt.Lostermin<takt.Ende)zeile+="   ·   Variante in "+Bis(takt.Lostermin-spiel.Jetzt);
        else if(!lauf&&Lotterie.Aktiv(s))zeile+="   ·   Variante in "+Bis(s.Zufallszeit);
        ZeigeStand("LiveZeit",zeile);
        F<TextBlock>("LiveTechnik").Visibility=P.Technik?Visibility.Visible:Visibility.Collapsed;
        if(P.Technik&&v.Fotos.Length>0)ZeigeStand("LiveTechnik",v.Fotos[0].PixelWidth+" × "+v.Fotos[0].PixelHeight+" px (Vorschau)   ·   "+Schirmplan.Arten[P.Monitor]+"   ·   "+bilder.Quelle.Fotos.Count+" Dateien");
        bool balken=P.Fortschritt&&!double.IsInfinity(dauer);
        F<Grid>("LiveBalken").Visibility=balken?Visibility.Visible:Visibility.Collapsed;
        if(balken)((ScaleTransform)F<Rectangle>("LiveFortschritt").RenderTransform).ScaleX=Tafel.K(seit/dauer,0,1);
        if(lauf||s.Stil>=2&&s.MusterUhr){if(!liveTakt.IsEnabled)liveTakt.Start();}else liveTakt.Stop();
    }
 }
}
