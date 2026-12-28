using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Xml;

namespace Lichtspielhaus {
 internal static class Inhalt092 {
    internal static Stream Lesen(string name){
        var quelle=Assembly.GetExecutingAssembly().GetManifestResourceStream(name+".gz");
        return new GZipStream(quelle,CompressionMode.Decompress);
    }
 }
 internal static class Hilfetexte091 {
    internal static readonly Dictionary<string,string[]> Texte=new Dictionary<string,string[]>();
    static Hilfetexte091(){
        var xml=new XmlDocument{XmlResolver=null};
        using(var s=Inhalt092.Lesen("Hilfe.xml"))xml.Load(s);
        foreach(XmlElement el in xml.DocumentElement.SelectNodes("Eintrag"))
            Texte.Add(el.GetAttribute("Id"),new[]{el["Titel"].InnerText,el["Kurz"].InnerText,
                el["Erklärung"].InnerText,el["Suchbegriffe"].InnerText});
    }
 }
}
