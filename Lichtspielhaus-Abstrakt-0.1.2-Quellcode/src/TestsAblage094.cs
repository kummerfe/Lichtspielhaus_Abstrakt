using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace Lichtspielhaus {
 internal static class TestsAblage094 {
    static void Check(bool ok,string test){if(!ok)throw new Exception("Profilablage: "+test);}
    static void Fehler(Action aktion,string test){
        try{aktion();}catch(Exception){return;}
        throw new Exception("Profilablage: "+test+" wurde nicht abgelehnt.");
    }
    internal static void Run(string temp){
        string ort=Directory.CreateDirectory(Path.Combine(temp,"Ablage094")).FullName;
        string path=Path.Combine(ort,"Optionen.xml"),ordner=Profilablage094.Ordner(path),backup=Path.Combine(ordner,"Sicherungen");
        string titel="Österreich & Meer";
        string datei=Path.Combine(ordner,titel+".xml");
        var liste=new List<Stil>();
        Check(Profilablage094.Vorschlag("Cinematic",liste)=="Cinematic_01","Vorlagenname");
        liste.Add(new Stil{Name="cinematic_01"});
        Check(Profilablage094.Vorschlag("Cinematic_01",liste)=="Cinematic_02","Kopie einer Variante");
        liste.Add(new Stil{Name="Cinematic_03"});
        Check(Profilablage094.Vorschlag("Cinematic",liste)=="Cinematic_02","Erste freie Nummer");
        foreach(string name in new[]{"","..","a.","b ","a/b","a\\b","C:Datei","NUL","lpt1.dat","Com³",new string('a',41)})
            Check(Profilablage094.Namensfehler(name)!=null,"Dateiname "+name);
        Check(Profilablage094.Namensfehler(titel)==null&&Profilablage094.Vorschlag(new string('a',40),liste).Length==40,"Eigener Titel");
        var bisher=new Optionen{Name="Sonne/Meer"};
        bisher.Eigene.Add(new Stil{Name=bisher.Name});bisher.Eigene.Add(new Stil{Name="Sonne_Meer"});
        bisher.Monitore.Liste.Add(new Anzeige{Nummer=1,Profil=bisher.Name});
        bisher.Monitore.Liste.Add(new Anzeige{Nummer=2,Profil="Sonne_Meer"});
        Profilablage094.Vorbereiten(bisher);
        Check(bisher.Name=="Sonne_Meer_01"&&bisher.Monitore.Liste[0].Profil==bisher.Name&&bisher.Monitore.Liste[1].Profil=="Sonne_Meer","Alte Dateinamen und Monitorverweise");

        var alt=new Optionen{Name=titel,Zoom=60,Unterordner=false};
        alt.Eigene.Add(new Stil{Name=titel,Zoom=60,Beschreibung="Panorama"});
        alt.Eigene.Add(new Stil{Name="Alt",Zoom=82});
        alt.Ordner.Add(@"D:\Persönlich");alt.Favoriten.Add("Zoom");
        alt.Monitore.Liste.Add(new Anzeige{Nummer=2,Profil=titel});
        alt.Speichern(path);
        string warnung;
        var o=Profilablage094.Laden(path,out warnung);
        Check(String.IsNullOrEmpty(warnung)&&o.Eigene.Count==2&&!Directory.Exists(ordner),"Alte Profile ohne Schreibzugriff lesen");
        o.Eigene[0].Zoom=o.Zoom=88;o.Eigene[1].Name="Umbenannt";
        Profilablage094.Speichern(path,o);
        Check(Directory.GetFiles(ordner,"*.xml").Length==2&&File.Exists(datei),"Getrennte XML-Dateien");
        Check(Directory.GetFiles(backup,"*.xml").Select(p=>Einstellungen.Importieren(p).Zoom).OrderBy(n=>n).SequenceEqual(new[]{60,82}),"Vorgängerversionen bei Migration");
        Check(!File.ReadAllText(datei).Contains("Persönlich")&&!File.ReadAllText(datei).Contains("Favoriten"),"Keine persönlichen Pfade");
        o=Profilablage094.Laden(path,out warnung);
        Check(o.Name==titel&&o.Zoom==88&&o.Eigene.Count==2&&o.Eigene[0].Beschreibung=="Panorama"&&!o.Unterordner&&o.Favoriten.Single()=="Zoom"&&o.Monitore.Liste.Single().Profil==titel,"Wieder öffnen");
        Profilablage094.Speichern(path,o);
        Check(Directory.GetFiles(backup,"*.xml").Length==2,"Keine Sicherung bei unverändertem Profil");
        o.Eigene[0].Zoom=o.Zoom=92;
        Profilablage094.Speichern(path,o);
        Check(Directory.GetFiles(backup,"*.xml").Any(p=>Einstellungen.Importieren(p).Zoom==88),"Vorgängerversion bei Überschreiben");

        string zip=Path.Combine(ort,"Alle.zip"),xml=Path.Combine(ort,"Einzeln.xml");
        Profilablage094.Zip(zip,o.Eigene);Profilablage094.Export(xml,o);
        Check(Einstellungen.Importieren(xml).Zoom==92&&Profilablage094.Import(xml).Single().Name==titel&&!File.ReadAllText(xml).Contains("Persönlich"),"Einzelexport ohne Pfade");
        var ausZip=Profilablage094.Import(zip);
        Check(ausZip.Select(s=>s.Name).SequenceEqual(o.Eigene.Select(s=>s.Name))&&ausZip[0].Zoom==92,"ZIP-Rückimport");
        using(var z=ZipFile.OpenRead(zip))Check(z.Entries.Select(e=>e.FullName).SequenceEqual(o.Eigene.Select(s=>s.Name+".xml")),"ZIP-Dateinamen");
        o.Eigene.RemoveAt(1);
        Profilablage094.Speichern(path,o);
        Check(Directory.GetFiles(ordner,"*.xml").Length==1&&Directory.GetFiles(backup,"*.xml").Length==4,"Löschen mit Sicherung");

        // Simulate failure of the final options write after one replacement and one new file.
        var vorher=File.ReadAllBytes(datei);
        using(File.Open(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
            o.Eigene.Add(new Stil{Name="Zusatz"});o.Eigene[0].Zoom=111;
            Fehler(()=>Profilablage094.Speichern(path,o),"Gesperrte Konfiguration");
        }
        Check(File.ReadAllBytes(datei).SequenceEqual(vorher)&&Directory.GetFiles(ordner,"*.xml").Length==1&&Directory.GetFiles(backup,"*.xml").Length==4,"Änderungen zurückrollen");
        Profilablage094.Export(datei,new Stil{Name=titel,Zoom=101});
        Fehler(()=>Profilablage094.Speichern(path,o),"Zwischenzeitliche Bearbeitung");
        Profilablage094.Export(Path.Combine(ordner,"Zusatz.xml"),new Stil{Name="Zusatz"});
        o=Profilablage094.Laden(path,out warnung);
        Check(o.Zoom==101&&o.Eigene.Count==2,"Dateien im Explorer geändert und ergänzt");
        File.Delete(Path.Combine(ordner,"Zusatz.xml"));
        File.WriteAllText(Path.Combine(ordner,"Fremd.xml"),"<keinProfil/>");
        o=Profilablage094.Laden(path,out warnung);
        Check(!String.IsNullOrEmpty(warnung)&&o.Eigene.Count==1,"Manuell gelöscht und Fremddatei erkannt");
        Profilablage094.Speichern(path,o);
        Check(File.ReadAllText(Path.Combine(ordner,"Fremd.xml"))=="<keinProfil/>","Fremddatei bleibt unangetastet");
        File.WriteAllText(xml,"<!DOCTYPE Stil [<!ENTITY x 'test'>]><Stil><Name>&x;</Name></Stil>");
        Fehler(()=>Profilablage094.Import(xml),"Externe XML-Definition");
        string ungueltig=Path.Combine(ort,"Fremd.zip");
        using(var z=ZipFile.Open(ungueltig,ZipArchiveMode.Create))
            using(var s=new StreamWriter(z.CreateEntry("../Fremd.xml").Open(),Encoding.UTF8))s.Write("<Stil/>");
        Fehler(()=>Profilablage094.Import(ungueltig),"Pfad im Archiv");
        Check(!File.Exists(Path.Combine(ort,"Fremd.xml")),"Kein Entpacken auf Datenträger");
        File.WriteAllText(path,"<defekt>");
        o=Profilablage094.Laden(path,out warnung);
        Check(o.Eigene.Count==1&&!String.IsNullOrEmpty(warnung),"Erhaltene Einzelprofile trotz defekter Optionen");
        Profilablage094.Speichern(path,o);
        Check(File.ReadAllText(Directory.GetFiles(ort,"Optionen.xml.defekt-*.bak").Single())=="<defekt>"&&!Optionen.Lesen(path).Lesefehler,"Original einer beschädigten Konfiguration sichern");
        Console.WriteLine("OK: Profilnamen, XML-Migration, Vorgängerversionen, ZIP, Konflikte und Rücknahme bei Schreibfehlern");
    }
 }
}
