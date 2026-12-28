using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Serialization;

namespace Lichtspielhaus {
 internal static class Profilablage094 {
    const int MaxName=40, MaxDatei=256*1024, MaxZip=64*1024*1024, MaxAnzahl=4096;
    static readonly StringComparer Vergleich=StringComparer.OrdinalIgnoreCase;
    static readonly string[] Reserviert=Stil.Vorlagen().Select(s=>s.Name).Concat(new[]{"Individuell"}).ToArray();
    static readonly XmlSerializer StilXml=new XmlSerializer(typeof(Stil));
    static readonly char[] Verboten=Path.GetInvalidFileNameChars();
    static readonly Regex Geraet=new Regex(@"^(CON|PRN|AUX|NUL|CONIN\$|CONOUT\$|COM[1-9¹²³]|LPT[1-9¹²³]) *(\.|$)",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
    internal static string Ordner(string path){return Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path)),"Profile");}
    internal static string Namensfehler(string name){
        if(String.IsNullOrWhiteSpace(name))return "Bitte einen Profilnamen eingeben.";
        if(name.Length>MaxName)return "Bitte höchstens 40 Zeichen verwenden.";
        if(name!=name.Trim()||name.EndsWith(".",StringComparison.Ordinal)||name.IndexOfAny(Verboten)>=0)
            return "Bitte einen gültigen Windows-Dateinamen ohne abschließenden Punkt verwenden.";
        if(Geraet.IsMatch(name))return "Dieser Name ist für Windows reserviert.";
        try{XmlConvert.VerifyXmlChars(name);}catch(XmlException){return "Der Name enthält ungültige Zeichen.";}
        return null;
    }
    static string Kurz(string s,int n){
        if(s.Length<=n)return s;
        return s.Substring(0,Char.IsHighSurrogate(s[n-1])?n-1:n);
    }
    // Older versions allowed profile titles that could not be used as Windows filenames.
    static string Bereinigt(string name){
        string n=Kurz(new string((name??"").Trim().Select(c=>Verboten.Contains(c)?'_':c).ToArray()),MaxName).TrimEnd(' ','.');
        if(Geraet.IsMatch(n))n=Kurz("_"+n,MaxName).TrimEnd(' ','.');
        return Namensfehler(n)==null?n:"Mein Profil";
    }
    internal static string Vorschlag(string basis,IEnumerable<Stil> eigene){
        var belegt=new HashSet<string>(Reserviert.Concat(eigene.Select(s=>s.Name)),Vergleich);
        string stamm=Regex.Replace(Bereinigt(basis),@"(?<=.)_[0-9]{2,}$","");
        for(int i=1;;i++){
            string nr="_"+i.ToString("D2",CultureInfo.InvariantCulture);
            string name=Kurz(stamm,MaxName-nr.Length)+nr;
            if(!belegt.Contains(name))return name;
        }
    }
    static byte[] Inhalt(Stil stil){
        using(var m=new MemoryStream()){
            // Always serialize a pure Stil, even if the caller passed Optionen.
            StilXml.Serialize(m,stil.Kopie<Stil>(stil.Name));
            if(m.Length>MaxDatei||Encoding.UTF8.GetCharCount(m.GetBuffer(),0,(int)m.Length)>65536)
                throw new InvalidDataException("Das Profil ist zu groß.");
            return m.ToArray();
        }
    }
    static Stil Lesen(Stream stream){
        var regeln=new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=65536};
        using(var r=XmlReader.Create(stream,regeln)){
            var stil=(Stil)StilXml.Deserialize(r);
            if(stil==null)throw new InvalidDataException("Das Profil ist leer.");
            while(r.Read()){} // Also reject trailing XML outside the root element.
            stil.Pruefen();stil.Name=Bereinigt(stil.Name);return stil;
        }
    }
    static void Ausgeben(string ziel,Action<Stream> schreiben){
        string tmp=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(ziel)),Guid.NewGuid().ToString("N")+".tmp");
        try{
            using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write))schreiben(f);
            if(File.Exists(ziel))File.Replace(tmp,ziel,null);else File.Move(tmp,ziel);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    internal static void Export(string ziel,Stil stil){
        byte[] daten=Inhalt(stil);Ausgeben(ziel,s=>s.Write(daten,0,daten.Length));
    }
    internal static void Zip(string ziel,IEnumerable<Stil> eigene){
        Ausgeben(ziel,delegate(Stream stream){
            var namen=new HashSet<string>(Vergleich);
            int rest=MaxZip;
            using(var zip=new ZipArchive(stream,ZipArchiveMode.Create,true,Encoding.UTF8)){
                foreach(var s in eigene){
                    string n=Bereinigt(s.Name);
                    if(!namen.Add(n))throw new InvalidDataException("Ein Profilname ist doppelt vorhanden.");
                    var daten=Inhalt(s);
                    if(namen.Count>MaxAnzahl||(rest-=daten.Length)<0)throw new InvalidDataException("Zu viele Profile für eine ZIP-Datei.");
                    using(var z=zip.CreateEntry(n+".xml").Open())z.Write(daten,0,daten.Length);
                }
                if(namen.Count==0)throw new InvalidDataException("Es gibt noch keine eigenen Profile.");
            }
        });
    }
    internal static List<Stil> Import(string xmlOderZip){
        var liste=new List<Stil>();
        using(var f=File.OpenRead(xmlOderZip)){
            if(!Vergleich.Equals(Path.GetExtension(xmlOderZip),".zip")){
                if(f.Length>MaxDatei)throw new InvalidDataException("Die Profildatei ist zu groß.");
                liste.Add(Lesen(f));return liste;
            }
            if(f.Length>MaxZip)throw new InvalidDataException("Das ZIP-Archiv ist zu groß.");
            using(var zip=new ZipArchive(f,ZipArchiveMode.Read)){
                if(zip.Entries.Count==0||zip.Entries.Count>MaxAnzahl)throw new InvalidDataException("Ungültige Anzahl an Profilen.");
                int rest=MaxZip;
                foreach(var e in zip.Entries){
                    // Never extract archive paths. Check the actual decompressed size as well as the header.
                    if(e.FullName.IndexOfAny(Verboten)>=0||!Vergleich.Equals(Path.GetExtension(e.FullName),".xml")||e.Length>MaxDatei)
                        throw new InvalidDataException("Das Archiv darf nur einzelne XML-Profile enthalten.");
                    using(var s=e.Open())using(var m=new MemoryStream()){
                        byte[] puffer=new byte[8192];int n;
                        while((n=s.Read(puffer,0,puffer.Length))>0){
                            if(m.Length+n>MaxDatei||(rest-=n)<0)throw new InvalidDataException("Das Archiv ist zu groß.");
                            m.Write(puffer,0,n);
                        }
                        if(m.Length!=e.Length)throw new InvalidDataException("Das Archiv ist beschädigt.");
                        m.Position=0;liste.Add(Lesen(m));
                    }
                }
            }
        }
        return liste;
    }

    // Only files successfully read by this session may be replaced or removed.
    sealed class Stand {
        internal string Konfiguration;
        internal bool Defekt,Gesperrt;
        internal readonly Dictionary<string,string> Dateien=new Dictionary<string,string>(Vergleich);
        internal readonly List<Stil> Alt=new List<Stil>();
    }
    static readonly Dictionary<string,Stand> Staende=new Dictionary<string,Stand>(Vergleich);
    static string Marke(Stream f){using(var h=SHA256.Create())return Convert.ToBase64String(h.ComputeHash(f));}
    static string Marke(string file){if(!File.Exists(file))return null;using(var f=File.OpenRead(file))return Marke(f);}
    static void Eindeutig(Stil s,List<Stil> liste){
        s.Name=Bereinigt(s.Name);
        if(Reserviert.Contains(s.Name,Vergleich)||liste.Any(p=>Vergleich.Equals(p.Name,s.Name)))s.Name=Vorschlag(s.Name,liste);
        liste.Add(s);
    }
    internal static Optionen Vorbereiten(Optionen o){
        var ursprung=o.Eigene.ToDictionary(p=>p.Name,Vergleich);
        var belegt=new HashSet<string>(Reserviert.Concat(ursprung.Keys),Vergleich);
        foreach(var s in o.Eigene){
            if(Namensfehler(s.Name)==null&&!Reserviert.Contains(s.Name,Vergleich))continue;
            string n=Bereinigt(s.Name);
            s.Name=belegt.Contains(n)?Vorschlag(n,o.Eigene):n;
            belegt.Add(s.Name);
        }
        Stil profil;
        if(ursprung.TryGetValue(o.Name??"",out profil))o.Name=profil.Name;
        foreach(var bild in o.Monitore.Liste.Where(a=>a!=null))
            if(ursprung.TryGetValue(bild.Profil??"",out profil))bild.Profil=profil.Name;
        return o;
    }
    internal static Optionen Laden(string path,out string warnung){
        path=Path.GetFullPath(path);
        string ordner=Ordner(path);warnung=null;
        var o=Vorbereiten(Optionen.Lesen(path));
        var stand=new Stand{Defekt=o.Lesefehler};
        Staende.Remove(path);
        var profile=new List<Stil>();
        try{
            stand.Konfiguration=Marke(path);
            bool migration=!o.Profilordner||!Directory.Exists(ordner);
            if(migration)foreach(var s in o.Eigene){
                profile.Add(s);
                stand.Alt.Add(s.Kopie<Stil>(s.Name));
            }
            if(Directory.Exists(ordner)){
                foreach(string file in Directory.GetFiles(ordner,"*.xml").Where(p=>Vergleich.Equals(Path.GetExtension(p),".xml")).OrderBy(p=>p,Vergleich)){
                    try{
                        using(var f=File.OpenRead(file)){
                            if(f.Length>MaxDatei||(File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0)throw new InvalidDataException();
                            var s=Lesen(f);f.Position=0;stand.Dateien.Add(file,Marke(f));
                            Eindeutig(s,profile);
                        }
                    }catch(Exception){warnung="Einzelne Profildateien konnten nicht gelesen werden und bleiben unverändert.";}
                }
            }
            if(!migration){
                // Preserve the saved list order while picking up additions, edits and deletions in Explorer.
                var reihe=o.Eigene.Select((p,i)=>new{p.Name,i}).ToDictionary(p=>p.Name,p=>p.i);
                profile=profile.OrderBy(p=>reihe.ContainsKey(p.Name)?reihe[p.Name]:Int32.MaxValue).ToList();
                var da=new HashSet<string>(profile.Select(p=>p.Name),Vergleich);
                // Keep one last copy of missing or broken profile files before replacing the compatibility mirror.
                stand.Alt.AddRange(o.Eigene.Where(p=>!da.Contains(p.Name)).Select(p=>p.Kopie<Stil>(p.Name)));
                var aktiv=profile.FirstOrDefault(p=>p.Name==o.Name);
                // A legacy profile can inherit the active caption. Keep the actual presentation intact
                // unless the selected profile itself was edited outside the program.
                if(aktiv==null){
                    if(reihe.ContainsKey(o.Name))o.Name="";
                }else if(!reihe.ContainsKey(o.Name)||!Inhalt(aktiv).SequenceEqual(Inhalt(o.Eigene[reihe[o.Name]]))){
                    var neu=aktiv.Kopie<Optionen>(aktiv.Name);
                    neu.Favoriten=o.Favoriten;neu.Speicher=o.Speicher;neu.Monitore=o.Monitore;neu.Einfach=o.Einfach;
                    neu.Ordner=o.Ordner;neu.Unterordner=o.Unterordner;neu.Messung=o.Messung;
                    neu.Regeln=o.Regeln;neu.Ignoriert=o.Ignoriert;neu.Profilordner=true;o=neu;
                }
            }
            o.Eigene=profile;
            if(stand.Defekt)warnung="Die bisherige Konfiguration ist nicht lesbar. Beim Speichern wird das Original neben der neuen Optionen.xml gesichert. "+warnung;
        }catch(Exception){
            stand.Gesperrt=true;
            warnung="Die Einstellungsdatei oder der Profilordner ist nicht lesbar. Bitte prüfe den Zugriff und öffne Lichtspielhaus erneut.";
        }
        Staende[path]=stand;
        return o;
    }
    static string Sicherung(string ordner,string name){
        string ziel=Directory.CreateDirectory(Path.Combine(ordner,"Sicherungen")).FullName;
        return Path.Combine(ziel,Bereinigt(name)+"_"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff",CultureInfo.InvariantCulture)+"_"+Guid.NewGuid().ToString("N").Substring(0,6)+".xml");
    }
    static void Aendern(string ziel,byte[] daten,string backup,Stack<Action> zurueck){
        if(daten==null)File.Move(ziel,backup);
        else{
            string tmp=Path.Combine(Path.GetDirectoryName(ziel),Guid.NewGuid().ToString("N")+".tmp");
            try{
                File.WriteAllBytes(tmp,daten);
                if(backup==null)File.Move(tmp,ziel);else File.Replace(tmp,ziel,backup);
            }finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
        zurueck.Push(delegate{
            if(backup==null)File.Delete(ziel);
            else if(daten==null)File.Move(backup,ziel);
            else File.Replace(backup,ziel,null);
        });
    }
    internal static void Speichern(string path,Optionen o){
        path=Path.GetFullPath(path);
        string ordner=Ordner(path);Directory.CreateDirectory(ordner);
        // A second settings window must not undo changes made in the first one.
        using(new FileStream(Path.Combine(ordner,".schreiben"),FileMode.CreateNew,FileAccess.Write,FileShare.None,1,FileOptions.DeleteOnClose)){
            Stand alt;
            if(!Staende.TryGetValue(path,out alt)){
                string hinweis;Laden(path,out hinweis);
                if(!Staende.TryGetValue(path,out alt))throw new IOException(hinweis);
            }
            if(alt.Gesperrt)throw new IOException("Bitte prüfe den Zugriff auf die Einstellungen und öffne Lichtspielhaus erneut.");
            if(alt.Konfiguration!=Marke(path)||alt.Dateien.Any(p=>p.Value!=Marke(p.Key)))
                throw new IOException("Die Einstellungen oder Profile wurden inzwischen geändert. Bitte öffne Lichtspielhaus erneut.");
            var neu=new Stand();
            var daten=new Dictionary<string,byte[]>(Vergleich);
            foreach(var s in o.Eigene){
                string fehler=Namensfehler(s.Name);
                if(fehler!=null||Reserviert.Contains(s.Name,Vergleich))throw new InvalidDataException(fehler??"Dieser Profilname ist reserviert.");
                string ziel=Path.Combine(ordner,s.Name+".xml");
                if(!alt.Dateien.ContainsKey(ziel)&&File.Exists(ziel))throw new IOException("Die Datei „"+s.Name+".xml“ ist bereits vorhanden. Bitte wähle einen anderen Namen.");
                byte[] b=Inhalt(s);daten.Add(ziel,b);
                using(var m=new MemoryStream(b))neu.Dateien.Add(ziel,Marke(m));
            }
            var zurueck=new Stack<Action>();
            bool vorher=o.Profilordner;
            try{
                // Profiles edited or removed during the very first 0.9.4 session also have a predecessor.
                foreach(var p in alt.Alt){
                    byte[] stand,original=Inhalt(p);
                    if(!daten.TryGetValue(Path.Combine(ordner,p.Name+".xml"),out stand)||!stand.SequenceEqual(original))
                        Aendern(Sicherung(ordner,p.Name),original,null,zurueck);
                }
                foreach(var p in daten){
                    string marke;
                    bool vorhanden=alt.Dateien.TryGetValue(p.Key,out marke);
                    if(marke==neu.Dateien[p.Key])continue;
                    Aendern(p.Key,p.Value,vorhanden?Sicherung(ordner,Path.GetFileNameWithoutExtension(p.Key)):null,zurueck);
                }
                foreach(string file in alt.Dateien.Keys.Where(f=>!daten.ContainsKey(f)))
                    Aendern(file,null,Sicherung(ordner,Path.GetFileNameWithoutExtension(file)),zurueck);
                // Last commit is the existing atomic options write. The mirror keeps full configuration exports compatible.
                if(alt.Defekt&&alt.Konfiguration!=null)
                    File.Copy(path,path+".defekt-"+Guid.NewGuid().ToString("N")+".bak");
                o.Profilordner=true;o.Speichern(path);
            }catch{
                bool fehler=false;
                while(zurueck.Count>0)try{zurueck.Pop()();}catch{fehler=true;}
                if(fehler)throw new IOException("Nicht alle Änderungen konnten rückgängig gemacht werden. Bitte prüfe den Ordner „Sicherungen“.");
                throw;
            }finally{o.Profilordner=vorher;}
            neu.Konfiguration=Marke(path);Staende[path]=neu;
        }
    }
 }
}
