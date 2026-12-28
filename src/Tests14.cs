using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Collections.Generic;

namespace Lichtspielhaus {
 internal static partial class Pruefung {
    static Optionen ProOptionen(){return Stil.Vorlagen().Single(p=>p.Modus==4).Kopie<Optionen>("Living Collage Pro");}
    static void Layoutwahl(string temp){
        string path=Path.Combine(temp,"Test14.xml");
        File.WriteAllText(path,@"<Optionen><Modus>3</Modus><Sekunden>6</Sekunden><Maximum>7</Maximum><Minimum>3</Minimum><Zoom>113</Zoom><Name>Meine Sammlung</Name><Ordner><string>D:\Bilder</string></Ordner><Unterordner>false</Unterordner><Eigene><Stil><Modus>3</Modus><Zoom>113</Zoom><Name>Meine Sammlung</Name></Stil></Eigene></Optionen>");
        var alt=Optionen.Lesen(path);
        Check(alt.Eigene.Single().Zoom==113&&alt.Zoom==113&&alt.Name=="Meine Sammlung"&&alt.Modus==3&&alt.Ordner.Single()==@"D:\Bilder"&&!alt.Unterordner,"1.3 importieren");
        alt.Ordner[0]=temp;
        var e=new Einstellungen(alt);var w=e.fenster;
        Action<string> klick=n=>{var b=(Button)w.FindName(n);Check(b.IsEnabled,n);b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));};
        Func<string,ComboBox> c=n=>(ComboBox)w.FindName(n);
        ((RadioButton)w.FindName("Tab3")).IsChecked=true;
        Check(e.Werte().Modus==3&&((Border)w.FindName("Umstieg")).Visibility==Visibility.Visible,"Bestehende Einstellungen");
        klick("AktivierePro");
        Check(e.Werte().Modus==4&&e.Werte().Zoom==113&&e.Werte().Ordner.Single()==temp,"Aktivieren");
        c("Profil").SelectedItem="Living Collage Pro";
        var anfang=e.Werte().Plan;
        Check(anfang.Layouts==119&&anfang.Wahl==1&&anfang.Sperre&&anfang.Fliessend,"Vorauswahl");
        klick("AlleLayouts");Check(e.Werte().Plan.Layouts==127,"Alles");
        klick("Leeren");Check(!((Button)w.FindName("Weiter")).IsEnabled,"Keine Auswahl");
        klick("Layout1");klick("Layout4");Check(e.Werte().Plan.Layouts==18,"Zwei Layouts");
        c("Wahl").SelectedIndex=3;klick("Layout3");
        Check(e.Werte().Plan.Fest==3&&e.Werte().Plan.Layouts==18,"Feste Auswahl ohne Verlust");
        c("Wahl").SelectedIndex=2;
        c("FormVon").SelectedIndex=32;Check(e.Werte().Plan.FormBis==34,"Untergrenze");
        c("FormBis").SelectedIndex=29;Check(e.Werte().Plan.FormVon==31,"Obergrenze");
        c("Effekt").SelectedIndex=1;((Slider)w.FindName("Formzeit")).Value=44;
        ((TextBox)w.FindName("NeuerName")).Text="Reisen";klick("Merken");
        ((ComboBox)w.FindName("Profil")).SelectedItem="Living Collage Pro";
        Check(e.Werte().Plan.Layouts==119,"Unveränderte Vorlage");
        c("Profil").SelectedItem="Reisen";
        e.Werte().Speichern(path);w.Close();
        var kopie=Optionen.Lesen(path);var p=kopie.Eigene.Last().Plan;
        Check(kopie.Name=="Reisen"&&kopie.Ordner.Single()==temp&&!kopie.Unterordner&&p.Layouts==18&&p.Wahl==2&&p.Effekt==1&&p.Formzeit==44&&p.FormVon==31&&p.Fest==3,"Profil erneut geladen");
        Check(kopie.Eigene[0].Name=="Meine Sammlung"&&kopie.Eigene[0].Modus==3,"Altes Profil behalten");
        Console.WriteLine("OK: Optionen von 1.3, Layoutkarten, alle/keine, Zeitgrenzen, Profil und XML");
    }
    static int Plaene(){
        int tests=0;
        foreach(bool portrait in new[]{false,true})foreach(double phase in new[]{.7,3.8}){
            var formen=new List<Form>();
            for(int id=0;id<7;id++)for(int n=1;n<=9;n++)formen.Add(new Form(id,n,portrait,phase,100));
            var menge=new Rect[18];
            for(int tick=0;tick<=10;tick++){
                double f=Blick.Weich(tick*.1);
                foreach(var form in formen)form.Berechnen(tick*.363);
                foreach(var alt in formen)foreach(var neu in formen){
                    int z=0;
                    if(alt.Passend(neu)){
                        for(int k=0;k<81;k++)if(alt.Index[k]>=0||neu.Index[k]>=0)
                            menge[z++]=Blick.Mix(alt.Feld(k),neu.Feld(k),f);
                    }else{
                        for(int i=0;i<alt.N;i++){
                            Rect r=alt.Felder[i];
                            menge[z++]=new Rect(r.X*(1-f),r.Y,r.Width*(1-f),r.Height);
                        }
                        for(int i=0;i<neu.N;i++){
                            Rect r=neu.Felder[i];
                            menge[z++]=new Rect(1-f+f*r.X,r.Y,r.Width*f,r.Height);
                        }
                    }
                    double sum=0;
                    for(int i=0;i<z;i++){
                        var r=menge[i];
                        Check(r.Left>=-1e-8&&r.Top>=-1e-8&&r.Right<=1+1e-8&&r.Bottom<=1+1e-8,"Bildrand in Pro");
                        sum+=r.Width*r.Height;
                        for(int j=0;j<i;j++){
                            Rect schnitt=Rect.Intersect(r,menge[j]);
                            Check(schnitt.IsEmpty||schnitt.Width*schnitt.Height<1e-8,"Überlappung in Pro");
                        }
                    }
                    Check(Math.Abs(sum-1)<1e-8,"Lücke in Pro");tests++;
                }
            }
        }
        return tests;
    }
    static void Verfahren(List<Foto> alle){
        var bilder=alle.Take(4).ToList();
        int[] reihe;var rng=new Random(381);
        for(int z=1;z<=127;z++)for(int w=0;w<=3;w++){
            var plan=new Ablauf{Layouts=z,Wahl=w,Fest=4};Form alt=null;
            var erlaubt=Enumerable.Range(0,7).Where(i=>(z&(1<<i))!=0).ToArray();
            for(int i=0;i<10;i++){
                var f=Form.Wahlen(plan,bilder,16.0/9,alt,.8,70,rng,out reihe);
                Check(reihe.Distinct().Count()==4,"Doppelte Bildzuordnung");
                if(w==3)Check(f.Art==4,"Fest");
                else{
                    Check(erlaubt.Contains(f.Art),"Inaktives Layout");
                    if(alt!=null&&erlaubt.Length>1)Check(alt.Art!=f.Art,"Wiederholung");
                    if(w==2)Check(f.Art==erlaubt[i%erlaubt.Length],"Reihenfolge");
                }
                alt=f;
            }
        }
        var probe=alle.OrderBy(x=>x.Ratio).Take(4).ToList();
        var plan2=new Ablauf{Layouts=12,Wahl=1};
        Check(Form.Wahlen(plan2,probe,16.0/9,null,.7,0,rng,out reihe).Art==3,"Hochformat bevorzugt Streifen");
        probe=alle.OrderByDescending(x=>x.Ratio).Take(4).ToList();
        Check(Form.Wahlen(plan2,probe,16.0/9,null,.7,0,rng,out reihe).Art==2,"Querformat bevorzugt Panorama");
    }
    static int Kameras(List<Foto> alle){
        int tests=0;
        foreach(int art in Enumerable.Range(0,7))foreach(int effekt in new[]{0,1})
        foreach(int fit in new[]{0,1})foreach(bool hoch in new[]{true,false}){
            var o=ProOptionen();o.Plan.Wahl=3;o.Plan.Fest=art;o.Plan.Effekt=effekt;o.Einpassen=fit;
            var regie=new Regie(o,7332+art,hoch?1080:3840,hoch?1920:2160,false);
            var s=regie.Pro;
            regie.Beginnen(alle.Take(6).ToList(),5,0);
            int pos=(art+effekt)%6;
            var original=s.Fotos[pos];var luft=s.Raster;
            foreach(var schritt in new[]{Aktion.Auf,Aktion.Foto,Aktion.Zu}){
                double zeit=schritt==Aktion.Auf?5:schritt==Aktion.Foto?10:15;
                var start=Frame(regie,zeit);
                var job=s.Naechste;job.Art=schritt;job.Index=pos;
                if(schritt==Aktion.Foto)job.Fotos[(pos+1)%6]=alle[8];
                regie.Beginnen(job.Fotos,5,zeit);
                var last=Frame(regie,zeit);
                Check(s.Fotos[pos]==original&&s.Haupt==pos&&s.Raster==luft,"Rückkehr zur ursprünglichen Kachel");
                foreach(var paar in start)Check(last.ContainsKey(paar.Key)&&Weg(last[paar.Key],paar.Value)<.00001,"Positionssprung Pro");
                for(int j=1;j<=148;j++){
                    var now=Frame(regie,zeit+j/60.0);
                    foreach(var b in now){
                        if(last.ContainsKey(b.Key)){
                            Check(Weg(b.Value,last[b.Key])>1e-8,"Stillstand in Pro");tests++;
                        }
                        Check(Math.Abs(b.Value.Width/b.Value.Height-b.Key.Width/b.Key.Height)<.00001,"Verzerrung Pro");
                    }
                    last=now;
                }
                if(schritt==Aktion.Zu)Check(last.Count==6&&last.ContainsKey(alle[8].Bild),"Hintergrundwechsel");
            }
        }
        return tests;
    }
    static void Zeitplan(string dir){
        foreach(int w in new[]{0,1,2,3}){
            var o=ProOptionen();o.Ordner.Add(dir);o.Plan.Wahl=w;o.Plan.Fest=6;o.Plan.Layouts=82;
            o.Plan.Fliessend=w!=2;
            var q=new Quelle(o,64);
            var r=new Regie(o,861,1920,1080,false);var st=r.Pro;
            var arten=new HashSet<Aktion>();int hintergrund=0;
            for(int i=0;i<90;i++){
                var job=st.Naechste;double t=st.Wann;
                var serie=q.Holen(job,400);
                Check(serie.Count>=3&&serie.Count<=7&&serie.Select(f=>f.Name).Distinct().Count()==serie.Count,"Pro-Serie");
                if(job.Art==Aktion.Foto&&st.Schritt!=Aktion.Zu&&st.Gross){
                    Check(job.Index!=st.Haupt,"Hauptkachel geschützt");hintergrund++;
                }
                r.Beginnen(serie,3,t);arten.Add(job.Art);
                Check(st.Wann>=t+st.Dauer+.1&&st.Wann<t+60,"Zeitfolge");
                if(job.Art==Aktion.Layout&&w==2)Check(st.Dauer==0,"Direkter Layoutwechsel");
                Check(Frame(r,t+.003).Count>0,"Leerer Frame");
            }
            Check(arten.Count==5&&hintergrund>0,"Vollständiger Ablauf");
        }
        var ohne=ProOptionen();ohne.Ordner.Add(dir);ohne.Vollbilder=false;ohne.Minimum=ohne.Maximum=9;
        var deck=new Quelle(ohne,12);var s=new Studio(ohne,21,1920,1080,1,false);
        for(int i=0;i<32;i++){
            s.Nehmen(deck.Holen(s.Naechste,400),s.Wann);
            Check(s.Anzahl==9&&!s.Gross,"Neun Fotos ohne Vollbild");
        }
    }
    static int Layoutfahrten(List<Foto> alle){
        int tests=0;
        foreach(bool hoch in new[]{true,false})
        for(int von=0;von<7;von++)for(int bis=0;bis<7;bis++){
            var o=ProOptionen();o.Plan.Wahl=3;o.Plan.Fest=von;o.Plan.Formzeit=24;
            var r=new Regie(o,73+von,hoch?1080:3840,hoch?1920:2160,false);
            r.Beginnen(alle.Take(3+von).ToList(),5,0);
            var vor=Frame(r,4);
            o.Plan.Fest=bis;r.Pro.Naechste.Art=Aktion.Layout;
            var neu=alle.Take(9-bis).ToList();
            r.Beginnen(neu,5,4);
            var letzte=Frame(r,4);
            foreach(var p in vor)Check(letzte.ContainsKey(p.Key)&&Weg(p.Value,letzte[p.Key])<1e-5,"Sprung zum Layoutbeginn");
            for(int i=1;i<=150;i++){
                var bild=Frame(r,4+i/60.0);
                Check(bild.Count>0,"Leere Collage");
                foreach(var foto in bild)if(letzte.ContainsKey(foto.Key)){
                    Check(Weg(letzte[foto.Key],foto.Value)>1e-8,"Stillstand während Layoutwechsel");
                    tests++;
                }
                letzte=bild;
            }
            Check(letzte.Count==neu.Count&&r.Pro.Raster.Art==bis,"Layout vollständig");
        }
        return tests;
    }
    static void StudioPruefen(string temp){
        string dir=Path.Combine(temp,"Serie");
        var fotos=Directory.GetFiles(dir,"*.png").OrderBy(p=>p).Select(p=>Foto.Laden(p,600)).ToList();
        int g=Plaene();Console.WriteLine("OK: "+g+" Flächenprüfungen für Pro");
        Verfahren(fotos);Console.WriteLine("OK: 127 Layoutauswahlen mit allen vier Verfahren und Formatprüfung");
        int k=Kameras(fotos);Console.WriteLine("OK: "+k+" Kameravergleiche, Soft Expand und Push & Flow, beide Richtungen");
        int u=Layoutfahrten(fotos);Console.WriteLine("OK: "+u+" Bewegungsvergleiche beim Layoutwechsel, 49 Paare in Hoch- und Querformat");
        Zeitplan(dir);Console.WriteLine("OK: Pro-Ablauf, Hintergrundwechsel, Ausblenden der Vollbilder");
    }
 }
}
