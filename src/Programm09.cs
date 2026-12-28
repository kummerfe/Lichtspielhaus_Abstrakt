using System;
using System.Collections.Generic;
using System.Linq;

namespace Lichtspielhaus {
 public sealed class Kinoprogramm {
    public bool Aktiv, Reihenfolge, IntelligenteUebergaenge=true, Tiefenwirkung, Titel=true;
    public bool Seltene=true, Unterordner, Kombinationen=true, Rotation, Sparmodus;
    public int[] Anteile={30,20,15,15,10,10};
    public int[] Atmosphaere=new int[9];
    public int Mosaikform=5, Miniaturen=240, Layout=8, LayoutTempo=50, LayoutKraft=50, LayoutTakt=50;
    public int Tiefenstaerke=30, Tiefenfahrt, Uebergang=8, Geschichte, Minuten=2;
    public string GeschichtenOrt="", GeschichtenJahr="";
    public int Wiederholung=1, TexturMB=192;
    internal static readonly string[] Szenen={"Dynamische Collagen","Infinity Photo Wall","Infinity Mosaic","Entfaltete Vollbilder","Räumliche Kamerafahrten","Fotogeschichten"};
    internal static readonly string[] Formen={"Klassisch","Kreis","Spirale","Waben","Organisch","Automatischer Wechsel"};
    internal static readonly string[] Layouts={"Liquid Grid","Breathing Gallery","Split & Reveal","Magnetic Photos","Domino Flow","Unfolding Canvas","Carousel","Floating Islands","Automatischer Wechsel"};
    internal static readonly string[] Uebergaenge={"Match Cut","Luma Fade","Light Leak","Focus Pull","Film Burn","Glass Transition","Zoom Through","Soft Wipe","Automatisch","Sanft überblenden"};
    internal static readonly string[] Filmeffekte={"Film Grain","Bloom","Vignette","Bokeh","Dust Particles","Lens Flare","Ambient Glow","Cinemascope","Analog Film"};
    internal static readonly string[] Geschichten={"Automatisch","Reise und Aufnahmeort","Heute vor fünf Jahren","Ein Jahr","Landschaft und Natur","Stadt und Architektur","Sonnenuntergang","Winter","Zeitreise"};

    internal Kinoprogramm Kopie(){
        var k=(Kinoprogramm)MemberwiseClone();
        k.Anteile=(int[])Anteile.Clone();k.Atmosphaere=(int[])Atmosphaere.Clone();return k;
    }
    internal void Pruefen(){
        if(Anteile==null||Anteile.Length!=6)Anteile=new Kinoprogramm().Anteile;
        if(Atmosphaere==null||Atmosphaere.Length!=9)Atmosphaere=new int[9];
        for(int i=0;i<Anteile.Length;i++)Anteile[i]=Galerie.Max(Anteile[i],0,100);
        if(Anteile.Sum()==0)Anteile[0]=100;
        for(int i=0;i<Atmosphaere.Length;i++)Atmosphaere[i]=Galerie.Max(Atmosphaere[i],0,100);
        Mosaikform=Galerie.Max(Mosaikform,0,5);Miniaturen=Galerie.Max(Miniaturen,50,360);
        Layout=Galerie.Max(Layout,0,8);LayoutTempo=Galerie.Max(LayoutTempo,0,100);
        LayoutKraft=Galerie.Max(LayoutKraft,0,100);LayoutTakt=Galerie.Max(LayoutTakt,0,100);
        Tiefenstaerke=Galerie.Max(Tiefenstaerke,0,100);Tiefenfahrt=Galerie.Max(Tiefenfahrt,0,3);
        Uebergang=Galerie.Max(Uebergang,0,9);Geschichte=Galerie.Max(Geschichte,0,Geschichten.Length-1);
        Minuten=Galerie.Max(Minuten,1,10);Wiederholung=Galerie.Max(Wiederholung,0,3);
        TexturMB=Galerie.Max(TexturMB,24,768);
        GeschichtenOrt=(GeschichtenOrt??"").Trim();if(GeschichtenOrt.Length>120)GeschichtenOrt=GeschichtenOrt.Substring(0,120);
        int jahr;GeschichtenJahr=Int32.TryParse(GeschichtenJahr,out jahr)&&jahr>=1000&&jahr<=DateTime.Today.Year?jahr.ToString():"";
    }
    internal static IEnumerable<Stil> Vorlagen(){
        string[] namen={"Infinity Mosaic","Living Architecture","Cinematic Memories","Depth of Life","Hollywood","Luxury Lounge","Art Museum","Dreamscape","Time Machine","Pure Photography"};
        int[][] anteile={new[]{0,0,100,0,0,0},new[]{85,15,0,0,0,0},new[]{30,20,15,15,10,10},new[]{0,0,0,15,85,0},
            new[]{25,0,0,60,15,0},new[]{0,24,0,76,0,0},new[]{32,35,0,33,0,0},new[]{45,35,0,0,20,0},new[]{0,0,0,15,0,85},new[]{0,0,0,100,0,0}};
        for(int i=0;i<namen.Length;i++){
            var k=new Kinoprogramm{Aktiv=true,Anteile=anteile[i]};
            var s=new Stil{Name=namen[i],Modus=5,Minimum=3,Maximum=8,Kino09=k,Einpassen=i==9?1:0,Tempo=i==5||i==9?1:2,Abstand=0};
            if(i==1){k.Layout=2;k.LayoutKraft=65;}
            if(i==3)k.Tiefenwirkung=true;
            if(i==2||i==4){k.Atmosphaere[2]=i==4?48:20;k.Atmosphaere[6]=35;k.Atmosphaere[7]=i==4?42:0;}
            if(i==4)k.Uebergang=2;
            if(i==5){k.LayoutTempo=20;k.Uebergang=9;}
            if(i==6){s.Galerie.Rahmen=1;k.Layout=0;}
            if(i==7){k.Layout=7;k.Atmosphaere[3]=30;k.Uebergang=3;}
            if(i==8){k.Geschichte=8;k.Reihenfolge=true;}
            if(i==9){k.Uebergang=9;k.IntelligenteUebergaenge=false;s.Zoom=32;s.Schwenk=35;}
            yield return s;
        }
    }
 }
 internal sealed class Filmplan09 {
    readonly Kinoprogramm opt;
    readonly double[] rest=new double[6];
    int dran=-1;
    internal Filmplan09(Kinoprogramm o){opt=o;}
    internal int Naechste(Func<int,double> dauer){
        if(opt.Reihenfolge){
            do{dran=(dran+1)%rest.Length;}while(opt.Anteile[dran]==0);
            return dran;
        }
        dran=Enumerable.Range(0,rest.Length).Where(i=>opt.Anteile[i]>0).OrderByDescending(i=>rest[i]).ThenByDescending(i=>opt.Anteile[i]).First();
        double d=dauer(dran);
        for(int i=0;i<rest.Length;i++)rest[i]+=opt.Anteile[i]*d;
        rest[dran]-=opt.Anteile.Sum()*d;return dran;
    }
 }
}
