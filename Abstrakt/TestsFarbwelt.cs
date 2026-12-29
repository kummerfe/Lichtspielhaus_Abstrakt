using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;

namespace Lichtspielhaus {
 internal static partial class Test {
    static void Farbschalter(string name,bool wert){
        var box=Kinder<CheckBox>((StackPanel)e.W.FindName("Werkzeuge")).First(x=>(string)x.Content==name);
        box.IsChecked=wert;box.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));e.W.UpdateLayout();
    }
    static void Farbmenue(){
        Farbschalter("Varianten wechseln",true);Farbschalter("Variante wechselt bei Fotowechsel",true);
        Check(!Kinder<CheckBox>((StackPanel)e.W.FindName("Werkzeuge")).Any(x=>(string)x.Content=="Tageszeit einbeziehen"),"Kein Tageszeitschalter");
        Klick("Stark");
        Check(e.P.Szene.MusterUhr&&e.P.Szene.Farbwelt.Intensitaet==2&&e.P.Szene.Farbwelt.MusterBeimBild,"Mustersteuerung");
        FotoAusgabe("NachklangLebt");
        Klick("Farbwelt");FotoAusgabe("Farbwelt");
        Farbschalter("Palette einfrieren",true);
        Check(e.P.Szene.Farbwelt.Fixiert.Length==31,"Palette im Editor eingefroren");
        Farbschalter("Palette einfrieren",false);
        Check(e.P.Szene.Farbwelt.Fixiert=="","Palette im Editor gelöst");
        Klick("Zurück zu Nachklang");
    }
    static void Farbwelten(Ansicht v){
        var pfadAlt=Path.Combine(ziel,"Muster-012.xml");
        File.WriteAllText(pfadAlt,"<Projekt Version=\"0.1.2\"><Szenen><Szene><Stil>2</Stil><Lebt>true</Lebt><Musterzeit>21</Musterzeit></Szene></Szenen></Projekt>");
        string warn;
        var alt=Projekt.Lesen(pfadAlt,out warn);
        Check(warn==""&&alt.Szene.MusterUhr&&alt.Szene.Musterzeit==21&&alt.Szene.Farbwelt.Intensitaet==0,"Früherer Mustertakt");
        var p=new Projekt();p.Szenen.Add(new Szene());p.Normal();var s=p.Szene;
        Check(!s.MusterUhr&&s.Farbwelt.Tempo==100,"Neue Szene");
        s.Lebt=true;s.Stil=2;s.Muster=3;s.Farbwelt.MusterBeimBild=true;
        s.Farbwelt.Intensitaet=1;s.Farbwelt.Tempo=64;
        s.Farbwelt.Quelle=6;s.Farbwelt.Harmonie=3;s.Farbwelt.Kontrast=78;
        s.Farbwelt.Fixiert="#FDF2EA #306087 #20132F #FCBD85";
        var kopie=p.Kopie();kopie.Szene.Farbwelt.Fixiert="";
        Check(!s.MusterUhr&&s.Farbwelt.Fixiert!="","Eigenständige Kopie");
        var pfadNeu=Path.Combine(ziel,"Farben.xml");p.Speichern(pfadNeu);
        var xml=File.ReadAllText(pfadNeu);
        Check(!xml.Contains("Tageszeit"),"Projekt ohne Tageszeit");
        File.WriteAllText(pfadNeu,xml.Replace("</Farbwelt>","<Tageszeit>true</Tageszeit></Farbwelt>"));
        var neu=Projekt.Lesen(pfadNeu,out warn);
        Check(warn==""&&neu.Szene.Farbwelt.Fixiert==s.Farbwelt.Fixiert&&neu.Szene.Lebt&&!neu.Szene.MusterUhr,"Farbwelt im Projekt");
        var profil=Profilbruecke.Erstellen(p,"Blau");
        var profilAlt=Path.Combine(ziel,"Farben-013.xml");
        Profilablage094.Export(profilAlt,profil);
        xml=File.ReadAllText(profilAlt);
        Check(!xml.Contains("Tageszeit"),"Profil ohne Tageszeit");
        File.WriteAllText(profilAlt,xml.Replace("</Farbwelt>","<Tageszeit>true</Tageszeit></Farbwelt>"));
        profil=Profilablage094.Import(profilAlt).Single();
        s.Farbwelt.Kontrast=117;
        var paket=Path.Combine(ziel,"Farben.zip");
        Profilablage094.Zip(paket,new[]{profil});
        profil=Profilablage094.Import(paket).Single();
        Profilbruecke.Anwenden(neu,profil);
        Check(neu.Szene.Farbwelt.Kontrast==78&&neu.Szene.Farbwelt.Fixiert==s.Farbwelt.Fixiert&&
            neu.Szene.Farbwelt.Tempo==64&&neu.Szene.Farbwelt.MusterBeimBild&&!neu.Szene.MusterUhr,"Farbwelt im Profil");
        s.Farbwelt.Fixiert="falsch";s.Farbwelt.Harmonie=160;s.Farbwelt.Kontrast=-3;s.Normal();
        Check(s.Farbwelt.Fixiert==""&&s.Farbwelt.Harmonie==5&&s.Farbwelt.Kontrast==25,"Ungültige Farben");
        var sz=v.Kopie();sz.S.Stil=2;sz.S.Palette=0;sz.S.Muster=2;sz.S.Musterzeit=7;
        sz.S.Farbwelt=new Farbwelt{Periodisch=true};sz.S.Lebt=false;
        var tafel=new Tafel(sz,512,288,false,12);
        tafel.Measure(new Size(512,288));tafel.Arrange(new Rect(0,0,512,288));
        var still=Pixel(tafel,512,288);tafel.Zeit(5);
        Check(still.SequenceEqual(Pixel(tafel,512,288)),"Takt ohne Bewegung");
        tafel.Zeit(9);
        Check(!still.SequenceEqual(Pixel(tafel,512,288)),"Taktwechsel ohne Bewegung");
        var weiter=sz.Kopie();weiter.S.Farbwelt.MusterBeimBild=true;weiter.S.Farbwelt.Quelle=6;
        weiter.S.Farbwelt.Eigene="#FFF3F4 #AA0011 #000000 #FF8080";
        var neuTafel=new Tafel(weiter,512,288,false,12);neuTafel.MusterVon(tafel,9);
        Check(neuTafel.MusterNummer==1&&neuTafel.Motiv==3,"Fotowechsel ohne Neustart der Musteruhr");
        Check(neuTafel.AktuelleFarben.Equals(tafel.AktuelleFarben),"Farbwechsel beginnt ohne Sprung");
        neuTafel.Zeit(.6);var halb=neuTafel.AktuelleFarben;
        neuTafel.Zeit(2);
        Check(!halb.Equals(tafel.AktuelleFarben)&&!halb.Equals(neuTafel.AktuelleFarben)&&neuTafel.AktuelleFarben.Speichern()==weiter.S.Farbwelt.Eigene,"Sanfter Farbwechsel");
        var bilder=new Ansicht(new Szene{Stil=2},v.Fotos.Take(2).ToArray(),
            new[]{new Inhalt{R=240,G=48,B=10},new Inhalt{R=10,G=48,B=240}});
        var rahmen=new[]{new Rect(0,0,60,30),new Rect(60,0,20,30)};
        for(int i=0;i<7;i++){
            bilder.S.Farbwelt.Quelle=i;var f=Farbsatz.Bestimmen(bilder,rahmen);
            Check(f.Papier.A==255&&f.Tinte.A==255&&f.Ton.A==255&&f.Akzent.A==255,"Vier Farben aus Quelle "+i);
            if(i==2)Check(f.Ton.R==f.Ton.B,"Gleicher Anteil beider Fotos");
            if(i==4)Check(f.Ton.R>f.Ton.B,"Größere Fläche zählt stärker");
            if(i==6)Check(f.Speichern()==bilder.S.Farbwelt.Eigene,"Eigene Farbwahl");
        }
        var palette=Enumerable.Range(0,6).Select(i=>{
            bilder.S.Farbwelt.Harmonie=i;return Farbsatz.Bestimmen(bilder,rahmen).Speichern();
        }).ToArray();
        Check(palette.Distinct().Count()==6,"Sechs Harmonien");
        bilder.S.Farbwelt.Quelle=3;bilder.S.Farbwelt.Fixiert=palette[0];
        var fix=new Tafel(bilder,512,288,false,3);
        Check(fix.AktuelleFarben.Speichern()==palette[0],"Eingefrorene Farben");
        bilder.S.Farbwelt.Fixiert="";bilder.S.Farbwelt.Harmonie=0;
        bilder.S.Farbwelt.Quelle=0;bilder.S.Lebt=true;bilder.S.MusterUhr=false;
        foreach(int i in Enumerable.Range(1,6)){
            bilder.S.Muster=i;
            var a=new Tafel(bilder,512,288,false,3);
            a.Measure(new Size(512,288));a.Arrange(new Rect(0,0,512,288));
            a.Zeit(1);var erst=Pixel(a,512,288);
            a.Zeit(3);var dann=Pixel(a,512,288);
            a.Zeit(1);var zurueck=Pixel(a,512,288);
            Check(erst.SequenceEqual(zurueck)&&!erst.SequenceEqual(dann),"Reproduzierbare Animation "+i);
            var schneller=bilder.Kopie();schneller.S.Farbwelt.Tempo=300;
            var b=new Tafel(schneller,512,288,false,3);
            b.Measure(new Size(512,288));b.Arrange(new Rect(0,0,512,288));b.Zeit(1);
            Check(Pixel(b,512,288).SequenceEqual(dann),"Tempo "+i);
        }
        var tafelbild=new DrawingVisual();
        using(var dc=tafelbild.RenderOpen()){
            dc.DrawRectangle(Brushes.DarkSlateGray,null,new Rect(0,0,984,496));
            for(int i=0;i<6;i++){
                var welt=new Farbwelt{Quelle=3,Harmonie=i};
                var farben=Farbsatz.Farben(Color.FromRgb(72,144,157),Color.FromRgb(255,154,90),0,welt);
                Nachklang.Zeichnen(dc,new Rect(8+i%3*326,8+i/3*244,316,234),v.Infos[0],i+1,19,farben,2,.56);
            }
        }
        var bmp=new RenderTargetBitmap(984,496,96,96,PixelFormats.Pbgra32);bmp.Render(tafelbild);
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));
        using(var stream=File.Create(Path.Combine(ziel,"Muster.png")))encoder.Save(stream);
        Console.WriteLine("OK  Sechs animierte Muster, unabhängiger Takt, sieben Farbquellen, Harmonie, Speicherung und Überblendung");
    }
 }
}
