using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Windows;
using System.Windows.Media;

namespace Lichtspielhaus {
 internal static class Fototest {
    class Bericht {
        internal int Vergleiche,Anzahl,Getestet,Gelesen,Geprueft,MitGesicht,Gruppen,Hoch,Quer,Quadrat,Fehler,Ordner,Ausgelassen;
        internal readonly Dictionary<string,int> Formate=new Dictionary<string,int>();
        internal readonly List<Foto> Stichprobe=new List<Foto>();
    }
    static void Lesen(string pfad,Bericht daten){
        var opt=Stil.Vorlagen().First(p=>p.Name=="Cinematic Pro").Kopie<Optionen>("Test");
        opt.Ordner.Add(pfad);opt.Unterordner=true;
        var q=new Queue<string>();q.Enqueue(pfad);
        string[] ext={".jpg",".jpeg",".jpe",".jfif",".png",".bmp",".tif",".tiff",".heic",".heif",".webp",".avif",".gif"};
        var dateien=new List<string>();
        while(q.Count>0){
            string d=q.Dequeue();
            try{
                foreach(var f in new DirectoryInfo(Foto.DateiPfad(d)).EnumerateFileSystemInfos()){
                    if((f.Attributes&FileAttributes.ReparsePoint)!=0)continue;
                    if(f is DirectoryInfo){if((f.Attributes&(FileAttributes.Hidden|FileAttributes.System))==0)q.Enqueue(Foto.NormalPfad(f.FullName));}
                    else if(ext.Contains(f.Extension.ToLowerInvariant()))dateien.Add(Foto.NormalPfad(f.FullName));
                }
                daten.Ordner++;
            }catch(Exception e){
                daten.Fehler++;if(d==pfad)Console.WriteLine("Ordner nicht erreichbar. Windows-Fehler "+(e.HResult&65535)+".");
            }
        }
        daten.Anzahl=dateien.Count;
        int n=Math.Min(dateien.Count,250);
        Console.WriteLine("Ordner gelesen: {0}   |   Bilddateien: {1}   |   Stichprobe: {2}",daten.Ordner,daten.Anzahl,n);
        var watch=System.Diagnostics.Stopwatch.StartNew();
        for(int i=0;i<n;i++){
            string p=dateien[(int)((long)i*dateien.Count/n)];
            var bild=Foto.Laden(p,1080);daten.Getestet++;
            if(bild==null){daten.Ausgelassen++;continue;}
            string typ=Path.GetExtension(p).ToLowerInvariant();
            if(!daten.Formate.ContainsKey(typ))daten.Formate[typ]=0;
            daten.Formate[typ]++;daten.Gelesen++;
            if(bild.Ratio>1.01)daten.Quer++;else if(bild.Ratio<.99)daten.Hoch++;else daten.Quadrat++;
            var info=bild.Info=Analyse.Pruefen(bild,true);
            if(info.Geprueft)daten.Geprueft++;
            if(info.Anzahl>0)daten.MitGesicht++;if(info.Anzahl>1)daten.Gruppen++;
            daten.Stichprobe.Add(bild);daten.Vergleiche+=Bewegung(daten);daten.Stichprobe.Clear();
            if(watch.ElapsedMilliseconds>=5000){Console.WriteLine("Analysiert: {0} von {1}",i+1,n);watch.Restart();}
        }
    }
    static int Bewegung(Bericht b){
        if(b.Stichprobe.Count==0)return 0;
        var o=Stil.Vorlagen().First(p=>p.Name=="Cinematic Pro").Kopie<Optionen>("Probe");
        var z=new Random(19);int pruefungen=0;
        foreach(var f in b.Stichprobe)for(int typ=0;typ<7;typ++){
            var weg=new Fahrt(o,z,f,0){Typ=typ};
            foreach(var r in new[]{new Rect(0,0,3840,2160),new Rect(0,0,480,1080),new Rect(0,0,1680,420)}){
                Rect alt=weg.Kino(f,r,0,false);
                for(int i=1;i<=360;i++){
                    var neu=weg.Kino(f,r,i/60.0,false);
                    if(neu==alt||Double.IsNaN(neu.X)||Math.Abs(neu.Width/neu.Height-f.Ratio)>.0001)throw new Exception("Bewegung");
                    if(f.Info.Anzahl>0){
                        var g=f.Info.Rahmen;
                        var box=new Rect(neu.Left+neu.Width*g.X,neu.Top+neu.Height*g.Y,g.Width*neu.Width,g.Height*neu.Height);
                        if(!Rect.Inflate(r,.001,.001).Contains(box))throw new Exception("Ausschnitt");
                    }
                    alt=neu;pruefungen++;
                }
            }
        }
        return pruefungen;
    }
    [MTAThread] public static int Main(string[] args){ Foto.LangePfade();
        Console.OutputEncoding=System.Text.Encoding.UTF8;
        Console.WriteLine("Lichtspielhaus 0.9.4   |   Foto-Lesetest");
        Console.WriteLine("Pro Ordnerbaum werden bis zu 250 Fotos im Arbeitsspeicher untersucht.");
        if(args.Length==0){Console.WriteLine("Ziehe einen Fotoordner auf Fototest.exe.");return 1;}
        int code=0;
        for(int i=0;i<args.Length;i++){
            Console.WriteLine("\nTest {0} von {1}",i+1,args.Length);
            try{
                var daten=new Bericht();Lesen(args[i],daten);
                Console.WriteLine("Lesbar: {0}   |   Nicht lesbar: {1}   |   Ordnerfehler: {2}",daten.Gelesen,daten.Ausgelassen,daten.Fehler);
                Console.WriteLine(String.Join("   ",daten.Formate.Select(k=>k.Key+" "+k.Value)));
                Console.WriteLine("Querformat: {0}   |   Hochformat: {1}   |   Quadratisch: {2}",daten.Quer,daten.Hoch,daten.Quadrat);
                Console.WriteLine("Gesichtssuche erfolgreich ausgeführt: {0}   |   Treffer in Bildern: {1}   |   Davon Gruppen: {2}",daten.Geprueft,daten.MitGesicht,daten.Gruppen);
                Console.WriteLine("Bewegungsprüfungen: "+daten.Vergleiche);
                if(daten.Gelesen==0||daten.Ausgelassen>0||daten.Fehler>0)code=2;
                daten.Stichprobe.Clear();
            }catch(Exception e){Console.WriteLine("Testfehler: "+e.GetType().Name);code=3;}
        }
        Console.WriteLine("Fertig. Keine Bilder oder Einstellungen gespeichert.");
        return code;
    }
 }
}


