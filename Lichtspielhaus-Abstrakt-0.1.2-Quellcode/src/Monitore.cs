using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Forms=System.Windows.Forms;
using R=System.Drawing.Rectangle;
namespace Lichtspielhaus{
 internal class Abgleich{
    readonly Dictionary<int,Queue<string>> letzte=new Dictionary<int,Queue<string>>();
    internal void Wahl(int monitor,string pfad){
        lock(letzte){
            Queue<string> a;if(!letzte.TryGetValue(monitor,out a))a=letzte[monitor]=new Queue<string>();
            a.Enqueue(pfad);while(a.Count>16)a.Dequeue();
        }
    }
    internal bool Belegt(int monitor,string pfad){
        lock(letzte)return letzte.Any(x=>x.Key!=monitor&&x.Value.Contains(pfad,StringComparer.OrdinalIgnoreCase));
    }
 }
 internal static class Schirmplan{
    internal static readonly string[] Arten={"Unabhängig","Synchron","Panorama","Master & Satellite","Individuell","Wandernde Fotos","Nebenmonitor → Hauptmonitor"};
    static readonly Regex Kalenderplatzhalter=new Regex(@"\{(?:Uhrzeit|Datum|Wochentag|Jahreszahl|Kalenderwoche|Jahreszeit)\}");

    internal static R[] Flaechen(){
        return Forms.Screen.AllScreens.OrderBy(x=>x.Primary).Select(x=>x.Bounds).ToArray();
    }
    internal static int Nummer(int index,int anzahl){return index==anzahl-1?1:index+2;}

    static string OhneKalender(string text){
        if(String.IsNullOrEmpty(text)||!Kalenderplatzhalter.IsMatch(text))return text;
        return String.Join("\n",text.Replace("\r\n","\n").Split('\n').Select(zeile=>{
            if(!Kalenderplatzhalter.IsMatch(zeile))return zeile;
            var rest=Kalenderplatzhalter.Replace(zeile,"");
            rest=Regex.Replace(rest,@"\([ \t]*\)|\[[ \t]*\]","");
            return Regex.Replace(rest,@"[ \t]{2,}"," ").Trim(' ','\t',',','·','|','/','–','—','-');
        }));
    }

    internal static Beschriftung Aufschrift(Optionen o,int nr,Stil stil){
        var a=o.Monitore.Liste.FirstOrDefault(e=>e.Nummer==nr);
        if(a!=null&&a.Ausblenden)return new Beschriftung();

        var b=Beschriftung.Aus(stil);
        if(a!=null&&a.EigenerText){
            var erste=b.Uhr.Kopie();var zweite=b.Datum.Kopie();
            erste.An=zweite.An=true;
            erste.X=zweite.X=Galerie.Max(a.X,0,100);
            zweite.Y=Galerie.Max(a.Y,0,100);erste.Y=Math.Max(0,zweite.Y-13);
            erste.Inhalt="";zweite.Inhalt=a.Titel??"";
            b.Titel=erste;b.Text=a.Uhr??"";b.Zweite=zweite;b.Dritte.An=false;
        }
        if(nr!=1){
            b.Uhr.An=b.Datum.An=false;
            b.Text=OhneKalender(b.Text);
            b.Zweite.Inhalt=OhneKalender(b.Zweite.Inhalt);
            b.Dritte.Inhalt=OhneKalender(b.Dritte.Inhalt);
        }
        return b;
    }
    internal static Optionen Aus(Optionen o,int nr,Abgleich g){
        Stil s=o;string pfad="";
        if(o.Monitore.Art==4){
            var eintrag=o.Monitore.Liste.FirstOrDefault(e=>e.Nummer==nr);
            if(eintrag!=null){
                s=Stil.Vorlagen().Concat(o.Eigene).FirstOrDefault(v=>v.Name==eintrag.Profil)??o;
                pfad=eintrag.Pfad;
            }
        }
        var a=s.Kopie<Optionen>(s.Name);a.Ordner=String.IsNullOrWhiteSpace(pfad)?o.Ordner.ToList():new List<string>{pfad};
        a.Regeln=o.Regeln;a.Ignoriert=o.Ignoriert;a.Unterordner=o.Unterordner;a.Echt=o.Echt;a.Testpfad=o.Testpfad;
        a.Speicher=o.Speicher.Kopie();a.Gruppe=g;
        if(o.Monitore.Art==3){
            if(nr==1){a.Modus=1;a.Wechsel=1;a.Sekunden=15;}
            else{a.Modus=5;a.Vollbilder=false;}
        }
        a.Schrift=Aufschrift(o,nr,a);return a;
    }
    internal static R[] Aufbau(R[] flaechen,int art){
        return (art==2||art>=5)&&flaechen.Length>1?new[]{flaechen.Aggregate((a,b)=>R.Union(a,b))}:flaechen;
    }
 }
}
