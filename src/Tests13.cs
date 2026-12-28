using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Collections.Generic;

namespace Lichtspielhaus {
 internal static partial class Pruefung {
    static void Profile(string temp){
        string datei=Path.Combine(temp,"Profil.xml");
        var anfang=Optionen.Lesen(datei);
        Check(anfang.Name=="Cinematic Gallery"&&anfang.Modus==5,"Erststart");
        File.WriteAllText(datei,@"<Optionen><Ordner><string>D:\Äpfel</string><string>\\NAS\Fotos</string></Ordner>
<Unterordner>false</Unterordner><Mischen>false</Mischen><Uhr>true</Uhr><Bewegung>true</Bewegung>
<Modus>2</Modus><Sekunden>45</Sekunden><Wechsel>2</Wechsel><Abstand>8</Abstand>
<Maximum>6</Maximum><Einpassen>1</Einpassen><Tempo>3</Tempo></Optionen>");
        var alt=Optionen.Lesen(datei);
        Check(!alt.Unterordner&&!alt.Mischen&&alt.Uhr&&alt.Bewegung&&alt.Modus==2&&alt.Sekunden==45&&alt.Wechsel==2&&
            alt.Abstand==8&&alt.Maximum==6&&alt.Einpassen==1&&alt.Tempo==3&&alt.Ordner.Count==2&&alt.Ordner[1]==@"\\NAS\Fotos","XML von 1.2");
        alt.Ordner=new List<string>{temp};
        var e=new Einstellungen(alt);var w=e.fenster;
        Func<string,ComboBox> c=n=>(ComboBox)w.FindName(n);
        Action<string> klick=n=>{var b=(Button)w.FindName(n);Check(b.IsEnabled,"Schalter "+n);b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));};
        var name=(TextBox)w.FindName("NeuerName");var l=(ListBox)w.FindName("Eigene");
        Check(e.Werte().Name==""&&e.Werte().Sekunden==45&&e.Werte().Ordner.Single()==temp,"Vorherige Konfiguration");
        foreach(var stil in Stil.Vorlagen()){
            c("Profil").SelectedItem=stil.Name;
            var neu=e.Werte();
            Check(neu.Modus==stil.Modus&&neu.Name==stil.Name&&neu.Dauer==stil.Dauer&&neu.Zoom==stil.Zoom&&neu.Maximum==stil.Maximum&&
                neu.Grenzen==stil.Grenzen&&neu.Vollbilder==stil.Vollbilder&&neu.Ordner.Single()==temp&&!neu.Unterordner,"Vorlage "+stil.Name);
        }
        c("Minimum").SelectedIndex=7;Check(e.Werte().Maximum==9,"Minimum");
        c("Maximum").SelectedIndex=1;Check(e.Werte().Minimum==3,"Maximum");
        ((Slider)w.FindName("Zoom")).Value=82;((Slider)w.FindName("Schwenk")).Value=111;
        ((Slider)w.FindName("Dauer")).Value=36;((Slider)w.FindName("Grenzen")).Value=62;
        c("Bildrate").SelectedItem="Bis 120 FPS";
        Check(e.Werte().Name=="","Eigener Stil");
        name.Text="living collage";klick("Merken");Check(l.Items.Count==0,"Reservierter Name");
        name.Text="  Österreich & Meer ";klick("Merken");
        string titel="Österreich & Meer";
        Check(e.Werte().Name==titel&&l.Items.Count==1,"Anlegen");
        name.Text=titel;klick("Merken");Check(l.Items.Count==1,"Doppeltes Profil");
        c("Profil").SelectedIndex=2;l.SelectedIndex=0;klick("Laden");
        var profil=e.Werte();
        Check(profil.Zoom==82&&profil.Schwenk==111&&profil.DauerZehntel==36&&profil.Grenzen==62&&profil.Bildrate==120,"Laden");
        ((Slider)w.FindName("Dauer")).Value=50;klick("Ersetzen");e.Werte().Speichern(datei);
        var kopie=Optionen.Lesen(datei);
        Check(kopie.Eigene.Single().Dauer==5&&kopie.Name==titel&&kopie.Ordner.Single()==temp,"Profil speichern");
        klick("Loeschen");Check(e.Werte().Name==""&&e.Werte().Eigene.Count==0,"Profil löschen");
        w.Close();
        var e2=new Einstellungen(Optionen.Lesen(datei));Check(e2.Werte().Name==titel,"Abbrechen");e2.fenster.Close();
        Console.WriteLine("OK: 1.2-Import, Vorlagen, eigene Profile, Grenzwerte und Ordnererhalt");
    }
    static void NeueSzenen(string temp){
        var dir=Directory.CreateDirectory(Path.Combine(temp,"Serie")).FullName;
        var fotos=new List<Foto>();
        for(int i=0;i<12;i++){
            string f=Path.Combine(dir,i.ToString("D2")+".png");
            File.Copy(Path.Combine(temp,"ÄÖÜ",(1+i%6)+".png"),f);
            fotos.Add(Foto.Laden(f,600));
        }
        int rasterTests=0,bewegung=0;
        foreach(bool quer in new[]{true,false}){
            int w=quer?1920:1080,h=quer?1080:1920;
            foreach(double phase in new[]{.7,2.1,3.8,5.6}){
                for(int n=2;n<=9;n++)for(int m=2;m<=9;m++){
                    var a=new Raster(w,h,0,phase,100);a.Planen(fotos.Take(n).ToList());
                    var b=new Raster(w,h,0,phase,100);b.Planen(fotos.Take(m).ToList());
                    var flaechen=new Rect[9];
                    for(int i=0;i<=30;i++){
                        double t=i/30.0;
                        var alt=a.Felder(t);var neu=b.Felder(t);
                        for(int j=0;j<9;j++){
                            var r=Blick.Mix(alt[j],neu[j],Blick.Weich(t));flaechen[j]=r;
                            Check(r.Left>=-.0001&&r.Top>=-.0001&&r.Right<=w+.0001&&r.Bottom<=h+.0001,"Bildrand");
                            for(int k=0;k<j;k++){
                                var p=Rect.Intersect(flaechen[k],r);Check(p.IsEmpty||p.Width*p.Height<.0001,"Schnittfläche");
                            }
                        }
                        Check(Math.Abs(flaechen.Sum(r=>r.Width*r.Height)-w*h)<.0001,"Lücke im Raster");rasterTests++;
                    }
                }
            }
            foreach(int fit in new[]{0,1})foreach(int grenzen in new[]{0,70,100}){
                var opt=new Optionen{Modus=3,Einpassen=fit,Grenzen=grenzen,DauerZehntel=18};
                var r=new Regie(opt,35,w,h,false);double t=0;
                foreach(var s in new[]{"012","032","03245","032456789","03245","4","412","41","417826"}){
                    var neu=s.Select(ch=>fotos[ch-'0']).ToList();
                    var vor=Frame(r,t);r.Beginnen(neu,5,t);
                    var last=Frame(r,t);
                    foreach(var paar in vor)Check(last.ContainsKey(paar.Key)&&Weg(last[paar.Key],paar.Value)<.0001,"Sprung zum Szenenstart");
                    for(int i=1;i<=128;i++){
                        var jetzt=Frame(r,t+i/60.0);
                        foreach(var p in jetzt)if(last.ContainsKey(p.Key)){
                            Check(Weg(last[p.Key],p.Value)>.0000001,"Stillstand Living Collage");
                            bewegung++;
                        }
                        last=jetzt;
                    }
                    Check(last.Count==s.Length,"Kachelzahl");t+=5;
                }
            }
        }
        var raum=new Rect(0,0,900,450);
        var nurZoom=new Blick(fotos[0],raum,new Optionen{Schwenk=0},new Random(10));
        var nurPan=new Blick(fotos[0],raum,new Optionen{Zoom=0},new Random(10));
        Check(Schwenk(nurZoom.Sichtbar(0),nurZoom.Sichtbar(2))<.000001&&Math.Abs(nurZoom.Sichtbar(0).Width-nurZoom.Sichtbar(2).Width)>.001,"Nur Zoom");
        Check(Schwenk(nurPan.Sichtbar(0),nurPan.Sichtbar(2))>.001&&nurPan.Sichtbar(0).Width==nurPan.Sichtbar(2).Width,"Nur Schwenk");
        var o=new Optionen{Ordner=new List<string>{dir},Modus=3,Maximum=9,Minimum=3};
        var q=new Quelle(o,215);var s1=q.Szene(500);var s2=q.Szene(500);var s3=q.Szene(500);var s4=q.Szene(500);var s5=q.Szene(500);var s6=q.Szene(500);
        Check(s1.Count==3&&s2.Count==3&&s2.Intersect(s1).Count()==2,"Einzelwechsel");
        Check(s3.Count>3&&s3.Intersect(s2).Count()==3&&s4.Intersect(s3).Count()==s3.Count-1,"Layoutwechsel");
        Check(s5.Count==1&&s4.Any(f=>f.Name==s5[0].Name)&&s6[0].Name==s5[0].Name,"Vollbild und zurück");
        o.Vollbilder=false;o.Minimum=9;
        var fest=new Quelle(o,55);
        for(int i=0;i<20;i++)Check(fest.Szene(500).Select(f=>f.Name).Distinct().Count()==9,"Neun verschiedene Motive");
        o.Modus=2;var serie=new Quelle(o,41);
        Check(Mosaik.Plan(serie.Szene(500),1920,1080,new Random(5),2).Length==9,"Neun klassische Kacheln");
        Console.WriteLine("OK: "+rasterTests+" Raster, "+bewegung+" Bewegungsvergleiche in Living Collage, Einzelwechsel und neun Fotos");
    }
 }
}
