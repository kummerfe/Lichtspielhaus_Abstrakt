using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Lichtspielhaus {
 internal partial class Editor {
    bool alleAnimationen;
    int anprobe;
    static readonly string[] beschreibung={
        "Wandernde Kanten und einzelne Bildwechsel",
        "Neue Aufteilungen und wechselnde Hauptmotive",
        "Kamerafahrten und filmische Übergänge",
        "Bildflächen teilen und entfalten sich",
        "Langsam bewegte, ruhige Bildflächen",
        "Schwebende Bildinseln und weiches Licht",
        "Lebhafte Bewegungen und schnelle Schnitte",
        "Freier Flug über räumlich gestaffelte Fotos",
        "Sofortbilder vor einem Farbverlauf",
        "Von der Collage zur räumlichen Fotowand"
    };
    static Ansicht Kartenmotiv(Ansicht v,int nr){
        // Die Karten rechnen mit denselben Layouts wie die große Vorschau.
        int n=Math.Min(v.Fotos.Length,new[]{3,5,6,6,4,6,5,7,5,6}[nr-1]);
        var s=v.S.Kopie();s.Animation=nr;s.Anzahl=n;s.Originalablauf=false;
        s.Minimum=Math.Min(n,s.Minimum);
        return new Ansicht(s,v.Fotos.Take(n).ToArray(),v.Infos.Take(n).ToArray(),v.Originale.Take(n).ToArray());
    }
    static ImageSource Vorschaukarte(Ansicht basis,int nr){
        var v=Kartenmotiv(basis,nr);
        var r=new Rect(0,0,320,156);
        var lauf=new Collagenlauf(v,r);
        lauf.Zeit(1.15);
        lauf.Zeit(nr==8||nr==10?6.7:nr==9?4.7:3.3);
        var bild=new DrawingGroup();
        using(var dc=bild.Open())lauf.Zeichnen(dc);
        bild.Freeze();
        return new DrawingImage(bild);
    }
    async Task<Ansicht> Kartenfotos(Ansicht v,Panel ziel){
        var s=v.S.Kopie();
        var fotos=v.Originale.Take(7).ToList();
        if(fotos.Count<7){
            var bestand=bilder;
            var bereits=new HashSet<string>(fotos.Select(f=>f.Name),StringComparer.OrdinalIgnoreCase);
            foreach(string path in bestand.Quelle.Fotos.Where(f=>!bereits.Contains(f)).Take(12)){
                if(weg||seite!=12||ziel.Parent==null||bestand!=bilder)return null;
                var foto=await bestand.LadeFoto(path,320,CancellationToken.None);
                if(foto==null)continue;
                s.Bilder[fotos.Count]=new Ausschnitt{Pfad=path};fotos.Add(foto);
                if(fotos.Count==7)break;
            }
        }
        if(weg||seite!=12||ziel.Parent==null||fotos.Count==0)return null;
        return new Ansicht(s,fotos.Select(f=>f.Bild).ToArray(),fotos.Select(f=>f.Info).ToArray(),fotos.ToArray());
    }
    async void UebernehmeAnimation(int nr){
        if(block||aktuell==null)return;
        anprobe++;Halt();
        if(P.Szene.Animation==nr){NeuZeichnen();return;}
        Merken();
        var s=P.Szene;s.Animation=nr;
        if(nr==0)s.Originalablauf=false;
        if(nr>0&&s.Anzahl==1&&bilder.Quelle.Fotos.Count>1){
            s.Anzahl=Math.Min(3,bilder.Quelle.Fotos.Count);
            await Aktiviere(true);
            if(weg||P.Szene!=s)return;
        }else NeuZeichnen();
        Tools();if(szeneLeiste)Streifen();
        if(nr>0)Info(Collagen.Name(s)+"   ·   Mit der Leertaste abspielen");
    }
    async void Animationswahl(Szene s){
        anprobe++;
        Titel("Animationen");
        var aus=Knopf("Ohne Animation",s.Animation==0?"\uE73E":"",()=>UebernehmeAnimation(0),s.Animation==0?"Spezial":"Frei","Die gewählte Aufteilung bleibt erhalten");
        Add(Ecke,aus,0,0,0,6);
        var karten=new UniformGrid{Columns=2};
        Add(Ecke,karten,-3,0,-3);
        int anzahl=alleAnimationen?Collagen.Namen.Length:6;
        var bilderKlein=new Image[anzahl];
        Ansicht basis=null;
        for(int i=0;i<anzahl;i++){
            int nr=i+1;bool aktiv=s.Animation==nr;
            var b=Knopf("","",()=>UebernehmeAnimation(nr),aktiv?"Spezial":"",beschreibung[i]);
            b.Padding=new Thickness(4);b.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            System.Windows.Automation.AutomationProperties.SetName(b,Collagen.Namen[i]);
            if(aktiv)b.SetResourceReference(Control.BorderBrushProperty,"Mint");
            var stil=new StackPanel();
            var img=bilderKlein[i]=new Image{Height=kompakt?44:54,Stretch=Stretch.UniformToFill,ClipToBounds=true};
            RenderOptions.SetBitmapScalingMode(img,BitmapScalingMode.HighQuality);
            Add(stil,img);
            var name=T(Collagen.Namen[i],12,aktiv?"Mint":"Ink",true);
            name.TextWrapping=TextWrapping.NoWrap;
            Add(stil,new Viewbox{StretchDirection=StretchDirection.DownOnly,Height=17,Child=name},0,3);
            b.Content=stil;
            int nummer=-1;
            b.MouseEnter+=async delegate{
                if(aktuell==null||block||(spiel!=null&&spiel.Aktiv))return;
                nummer=++anprobe;
                int id=nummer;
                await Task.Delay(140);
                if(weg||seite!=12||id!=anprobe||!b.IsMouseOver||basis==null||block||spiel!=null&&spiel.Aktiv)return;
                var v=aktuell.Fotos.Length>1?aktuell.Kopie():Kartenmotiv(basis,nr);
                v.S.Animation=nr;v.S.Originalablauf=false;
                stage.Anzeige(v,true,false,0);Live();
                Info("Anprobe   ·   "+Collagen.Namen[nr-1],1150);
            };
            b.MouseLeave+=delegate{
                if(nummer!=anprobe)return;
                anprobe++;
                if(weg||block||spiel!=null&&spiel.Aktiv)return;
                NeuZeichnen();F<Border>("Hinweis").Visibility=Visibility.Collapsed;
            };
            Add(karten,b,3,3,3,3);
        }
        var mehr=Knopf(alleAnimationen?"Weniger anzeigen":"Alle anzeigen",alleAnimationen?"\uE70E":"\uE70D",()=>{alleAnimationen=!alleAnimationen;Tools();},"Frei");
        Add(Ecke,mehr,0,2);
        if(s.Animation>anzahl)Notiz("Ausgewählt   ·   "+Collagen.Name(s));
        if(s.Animation>0){
            Linie();
            Option("Originalablauf aus 0.9.4",s.Originalablauf,v=>{P.Szene.Originalablauf=v;Tools();});
            Notiz(s.Originalablauf?"Die Animation steuert Foto- und Formwechsel innerhalb der Szenendauer.":"Das Fotointervall der Szene bestimmt den Bildwechsel.");
        }
        Zeile("Aufteilung","\uE8A7",()=>Seite(6));
        Notiz("Für die Anprobe den Mauszeiger über eine Karte bewegen. Ein Klick übernimmt die Animation. Stimmung und Uhr bleiben erhalten.");
        if(aktuell==null)return;
        basis=await Kartenfotos(aktuell,karten);
        if(basis==null)return;
        for(int i=0;i<anzahl;i++){
            if(weg||seite!=12||karten.Parent==null)return;
            bilderKlein[i].Source=Vorschaukarte(basis,i+1);
            if(i%2==1)await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.Background);
        }
    }
 }
}
