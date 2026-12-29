using System;
using System.Linq;

namespace Lichtspielhaus {
 public partial class Szene {
    public bool ImmerAnders;
    public int Zufallszeit=30, Sperren;
 }

 internal static class Lotterie {
    // Die Reihenfolge ist auch die Bitbelegung in Projekten und Profilen.
    internal static readonly string[] Namen={"Stimmung","Aufteilung","Animation","Uhr","Kamerafahrt","Übergang","Muster","Farben","Rahmen","Schrift"};
    internal static readonly int Alle=(1<<Namen.Length)-1;
    static readonly string[] rahmen={"#FFFAF0","#FFFFFF","#19232D","#254443","#86E4D2","#F6BD78"};
    static int Andere(Random rng,int wert,int anzahl){
        return anzahl<2?0:(wert+1+rng.Next(anzahl-1))%anzahl;
    }
    internal static bool Aktiv(Szene s){return s.ImmerAnders&&(s.Sperren&Alle)!=Alle;}
    internal static bool NurAuflage(Szene s){
        const int auflage=(1<<3)|(1<<9);
        return (s.Sperren|auflage)==Alle;
    }
    internal static Szene Los(Szene s,int verfuegbar,Random rng){
        var neu=s.Kopie();
        Func<int,bool> frei=i=>(s.Sperren&(1<<i))==0;
        if(frei(0))neu.Stil=Andere(rng,s.Stil,4);
        if(frei(1)){
            int anzahl=Galerie.Max(verfuegbar,1,Szene.Limit);
            neu.Anzahl=Andere(rng,Math.Min(s.Anzahl,anzahl)-1,anzahl)+1;
            neu.Dynamisch=neu.Anzahl>2&&rng.Next(3)==0;
            neu.Minimum=neu.Dynamisch?rng.Next(1,neu.Anzahl):1;
            neu.Abstand=rng.Next(7);
        }
        if(frei(2)){
            neu.Animation=Andere(rng,s.Animation,Collagen.Namen.Length+1);
            neu.Originalablauf=false;
        }
        if(frei(3)){
            neu.Uhr=1+Andere(rng,Math.Max(0,s.Uhr-1),4);
            neu.UhrGroesse=rng.Next(14,neu.Stil>=2?28:21);
            neu.Datum=rng.Next(3)!=0;
            neu.UhrX=neu.Stil>=2?.5:(rng.Next(2)==0?.06:.94);
            neu.UhrY=neu.Stil>=2?.43:(rng.Next(2)==0?.09:.91);
        }
        if(frei(4)){
            neu.Bewegung=true;neu.Kamera=Andere(rng,s.Kamera,8);
            neu.Tempo=rng.Next(1,4);neu.Zoom=rng.Next(50,121);neu.Schwenk=rng.Next(45,126);
            foreach(var platz in neu.Bilder)platz.Kamera=-1;
        }
        if(frei(5)){
            neu.Wechsel=1+Andere(rng,Math.Max(0,s.Wechsel-1),18);
            neu.Effektzeit=rng.Next(8,26);
            neu.Szenenwechsel=rng.Next(1,19);neu.Szeneneffektzeit=rng.Next(12,33);
            foreach(var platz in neu.Bilder){platz.Uebergang=-1;platz.Zehntel=0;}
        }
        if(frei(6)){
            neu.Muster=1+Andere(rng,Math.Max(0,s.Muster-1),6);
            neu.Variante=rng.Next();neu.Lebt=true;
            neu.Farbwelt.Intensitaet=rng.Next(2);neu.Farbwelt.Tempo=rng.Next(45,121);
        }
        if(frei(7)&&String.IsNullOrEmpty(neu.Farbwelt.Fixiert)){
            neu.Palette=Andere(rng,s.Palette,4);
            neu.Farbwelt.Harmonie=rng.Next(6);
            neu.Farbwelt.Quelle=rng.Next(6);neu.Farbwelt.Kontrast=rng.Next(80,126);
        }
        if(frei(8)){
            neu.Rahmen=rng.Next(1,8);
            neu.Rahmenfarbe=rahmen[Andere(rng,Math.Max(0,Array.IndexOf(rahmen,s.Rahmenfarbe)),rahmen.Length)];
        }
        if(frei(9)&&!String.IsNullOrWhiteSpace(s.Text)){
            var schriften=SchriftEbene.Favoriten.Where(SchriftEbene.Lokal.ContainsKey).ToArray();
            if(schriften.Length>1)neu.Schriftart=schriften[Andere(rng,Math.Max(0,Array.IndexOf(schriften,s.Schriftart)),schriften.Length)];
            neu.TextGroesse=rng.Next(4,9);
        }
        return neu;
    }
 }
}
