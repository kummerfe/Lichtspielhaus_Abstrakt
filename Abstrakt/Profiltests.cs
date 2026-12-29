using System;
using System.IO;
using System.Linq;

namespace Lichtspielhaus {
 internal static class Profiltests {
    static void Pruefe(bool ok,string zweck){if(!ok)throw new Exception("Profiltest: "+zweck);}
    internal static void Pruefen(string tempdir){
        var ziel=Directory.CreateDirectory(Path.Combine(tempdir,"Profiltests")).FullName;
        var alt=Path.Combine(ziel,"Klassik","Optionen.xml");
        var datei=Path.Combine(ziel,"Abstrakt","Projekt.xml");
        var ordner=Directory.CreateDirectory(Profilablage094.Ordner(alt)).FullName;
        var xml=Path.Combine(ordner,"Urlaub.xml");
        var v=new Stil{Name="Urlaub",Modus=5,Sekunden=45,Zoom=72,Schwenk=42,Mischen=false,Vollbilder=false,
            Minimum=4,Maximum=8,Film=new Filmstil{Fahrten=64,Effekte=8,Gesichter=false},
            Schrift=new Beschriftung{Uhrdesign=3,Gleitend=false,Text="Sommer"}};
        v.Schrift.Uhr.An=v.Schrift.Titel.An=true;
        Profilablage094.Export(xml,v);
        var original=File.ReadAllBytes(xml);
        var lib=new Profilbruecke(datei,alt);
        Pruefe(lib.Klassik.Single().Name=="Urlaub"&&lib.Eigene.Count==0,"Originalprofil lesen");
        var p=new Projekt();p.Szenen.Add(new Szene());p.Normal();
        p.Quellen.Add("NurImProjekt");
        var s=p.Szene;
        s.Bilder[0]=new Ausschnitt{Pfad="Privat.jpg",X=.31,Zoom=2,Kamera=2};
        Profilbruecke.Anwenden(p,lib.Klassik.Single());
        Pruefe(s.Anzahl==8&&s.Dynamisch&&s.Minimum==4&&s.Dauer==45&&!p.Mischen,"Bildfolge");
        Pruefe(s.Kamera==7&&s.Wechsel==6&&s.Effektzeit==32&&!s.Gesichter&&s.Zoom==72&&s.Schwenk==42,"Bewegung");
        Pruefe(s.Uhr==4&&s.Sekunde&&!s.Gleitend&&s.Text=="Sommer","Uhr und Beschriftung");
        Pruefe(s.Bilder[0].Kamera==-1&&s.Bilder[0].X==.31&&s.Bilder[0].Zoom==2&&s.Bilder[0].Pfad=="Privat.jpg","Ausschnitt behalten");
        s.Vorlage.Film.Zeiten[3]=11;
        Pruefe(lib.Klassik[0].Film.Zeiten[3]==32,"Keine Referenz auf Quelldaten");
        s.Anzahl=10;s.Stil=3;s.Lebt=true;s.Muster=5;s.Variante=812;s.Palette=2;s.Musterzeit=11;s.Dauer=37;
        s.Wechsel=17;s.Effektzeit=55;s.Bilder[9].Kamera=4;s.UhrX=.8234;s.UhrAutomatisch=true;s.Rahmenfarbe="#E4D71E";s.Textfarbe="";
        var neu=Profilbruecke.Erstellen(p,"Reise");
        lib.Speichern(neu,false);
        string kopie=Path.Combine(Profilablage094.Ordner(datei),"Reise.xml");
        string inhalt=File.ReadAllText(kopie);
        Pruefe(!inhalt.Contains("Privat.jpg")&&!inhalt.Contains("NurImProjekt")&&!inhalt.Contains("Vorlage"),"Keine Fotodaten oder verschachtelten Profile");
        lib=new Profilbruecke(datei,alt);
        p=new Projekt();p.Szenen.Add(new Szene());p.Normal();s=p.Szene;
        Profilbruecke.Anwenden(p,lib.Eigene.Single());
        Pruefe(s.Anzahl==10&&s.Stil==3&&s.Dauer==37&&s.Wechsel==17&&s.Effektzeit==55&&s.Bilder[9].Kamera==4,"Eigene Einstellungen");
        Pruefe(s.Lebt&&s.Muster==5&&s.Musterzeit==11&&s.Palette==2&&s.Variante==812&&s.Rahmenfarbe=="#E4D71E","Nachklang");
        Pruefe(s.UhrX==.8234&&s.Uhr==4&&s.UhrAutomatisch&&s.Text=="Sommer"&&s.Textfarbe==""&&!s.Gleitend,"Eigene Beschriftung");
        var zip=Path.Combine(ziel,"Profile.zip");
        Profilablage094.Zip(zip,lib.Eigene.Concat(lib.Klassik));
        var import=lib.Import(zip);
        Pruefe(import.Count==2&&import[0].Name=="Reise_01"&&import[1].Name=="Urlaub_01","ZIP und Namenskonflikte");
        Pruefe(lib.Import(xml).Single().Name=="Urlaub_02","XML-Import ohne Überschreiben");
        Pruefe(new Profilbruecke(datei,alt).Eigene.Count==4,"Dauerhaft abgelegt");
        bool gesperrt=false;
        try{lib.Exportziel(xml);}catch(IOException){gesperrt=true;}
        Pruefe(gesperrt&&original.SequenceEqual(File.ReadAllBytes(xml))&&!File.Exists(alt),"0.9.4 bleibt unverändert");
        foreach(var stil in lib.Vorlagen){
            Profilbruecke.Anwenden(p,stil);
            Pruefe(s.Profil==stil.Name&&s.Vorlage!=null&&s.Vorlage.Abstrakt==null,"Vorlage "+stil.Name);
            if(stil.Kino09.Aktiv)Pruefe(s.Wechsel==(stil.Kino09.Uebergang==9?2:10+stil.Kino09.Uebergang),"Kinoübergang "+stil.Name);
        }
        Console.WriteLine("OK  Profile aus 0.9.4, "+lib.Vorlagen.Count+" Vorlagen, eigene Profile, XML und ZIP");
    }
 }
}
