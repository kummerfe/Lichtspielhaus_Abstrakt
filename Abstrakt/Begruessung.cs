using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Media;

namespace Lichtspielhaus {
 internal sealed class Begruessung : FrameworkElement {
    static readonly string[] Sprueche={
        "Großartige Dinge werden hier entstehen!",
        "Vorhang auf für deine Fotos.",
        "Deine Fotos. Dein Kino.",
        "Hier entsteht großes Kino.",
        "Jede Geschichte beginnt mit einem Bild.",
        "Die Bühne gehört dir.",
        "Lass deine Erinnerungen lebendig werden.",
        "Was zeigen wir heute?",
        "Dein nächstes Meisterwerk beginnt hier.",
        "Licht aus. Bilder an."
    };

    // Drei und zehn sind teilerfremd. Bei jedem Schritt wechseln beide
    // Elemente, nach 30 Starts wurde jede Kombination genau einmal gezeigt.
    static readonly int start=NaechsterStart();
    static int NaechsterStart(){
        var entry=Assembly.GetEntryAssembly();
        if(entry==null||entry.EntryPoint==null||entry.EntryPoint.DeclaringType!=typeof(Programm))return 0;
        var ordner=Path.GetDirectoryName(Projekt.Pfad);
        var datei=Path.Combine(ordner,"Begruessung.txt");
        int index=0;
        try{
            Directory.CreateDirectory(ordner);
            using(var f=new FileStream(datei,FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
                int vorher=f.ReadByte();
                if(vorher>=0&&vorher<3*Sprueche.Length)index=(vorher+1)%(3*Sprueche.Length);
                f.Position=0;
                f.WriteByte((byte)index);
                f.SetLength(1);
            }
        }catch(IOException){}catch(UnauthorizedAccessException){}
        return index;
    }

    readonly int motiv;
    readonly string spruch;
    bool ziehen,fotos,hell;
    public bool Ziehen{get{return ziehen;}set{if(ziehen!=value){ziehen=value;Aktualisieren();}}}
    public bool Fotos{get{return fotos;}set{if(fotos!=value){fotos=value;Aktualisieren();}}}
    public bool Hell{get{return hell;}set{if(hell!=value){hell=value;InvalidateVisual();}}}
    string Hinweis{get{return ziehen?"Fotos hier ablegen":fotos?"Wähle eine Vorlage für deine erste Szene.":"Fotos oder Ordner hier ablegen";}}

    public Begruessung(bool hell):this(hell,start){}
    internal Begruessung(bool hell,int index){
        this.hell=hell;
        motiv=index%3;
        spruch=Sprueche[index%Sprueche.Length];
        Aktualisieren();
    }
    void Aktualisieren(){
        AutomationProperties.SetName(this,spruch+" "+Hinweis);
        InvalidateVisual();
    }
    static Color Farbe(string hex){return (Color)ColorConverter.ConvertFromString("#"+hex);}
    static Brush Pinsel(string hex){return new SolidColorBrush(Farbe(hex));}
    static Brush Schein(string hex,byte deckkraft){
        Color c=Farbe(hex);c.A=deckkraft;
        Color rand=c;rand.A=0;
        return new RadialGradientBrush(c,rand);
    }
    protected override void OnRender(DrawingContext d){
        double w=ActualWidth,h=ActualHeight;
        if(w<=0||h<=0)return;
        var rand=new Rect(0,0,w,h);
        var tint=Pinsel(hell?"182937":"F2F7FC");
        var mint=Pinsel(hell?"006D64":"86E4D2");
        var hinweis=ziehen?mint:Pinsel(hell?"506574":"BBCCD6");
        d.DrawRectangle(Pinsel(hell?"EFF3F5":"182733"),null,rand);
        d.DrawRectangle(Schein(motiv==0?"FFD99D":"54D5BB",hell?(byte)65:(byte)38),null,rand);
        if(ziehen)d.DrawRectangle(null,new Pen(mint,3),new Rect(2,2,Math.Max(0,w-4),Math.Max(0,h-4)));

        double faktor=Math.Min(w/1000,Math.Min(h/500,1.45));
        d.PushTransform(new TranslateTransform(w/2,h/2));
        d.PushTransform(new ScaleTransform(faktor,faktor));
        d.PushTransform(new TranslateTransform(0,-86));
        if(ziehen||motiv==2)Kacheln(d);
        else if(motiv==0)Kino(d);
        else Rahmen(d);
        d.Pop();
        Text(d,spruch,65,43,tint,FontWeights.SemiBold);
        Text(d,Hinweis,129,28,hinweis,ziehen?FontWeights.SemiBold:FontWeights.Normal);
        d.Pop();d.Pop();
    }
    static void Text(DrawingContext d,string s,double y,double groesse,Brush farbe,FontWeight gewicht){
        var schrift=new Typeface(new FontFamily("Segoe UI"),FontStyles.Normal,gewicht,FontStretches.Normal);
        var text=new FormattedText(s,CultureInfo.CurrentCulture,FlowDirection.LeftToRight,schrift,groesse,farbe,1);
        double skala=Math.Min(1,920/text.Width);
        d.PushTransform(new ScaleTransform(skala,skala));
        d.DrawText(text,new Point(-text.Width/2,y/skala-text.Height/2));
        d.Pop();
    }

    // Cinematic
    void Kino(DrawingContext d){
        var gold=Pinsel(hell?"B47731":"FFD99D");
        var metall=Pinsel(hell?"506574":"B0C7D0");
        var licht=new LinearGradientBrush(Farbe("FFFFDE9C"),Farbe("00FFD99D"),0);
        d.DrawGeometry(licht,null,Geometry.Parse("M-67,-24 L245,-119 245,119 -67,24 Z"));
        d.DrawEllipse(Schein("FFD99D",180),null,new Point(-64,0),95,95);
        d.DrawRoundedRectangle(metall,null,new Rect(-111,-23,44,46),5,5);
        d.DrawRoundedRectangle(gold,null,new Rect(-82,-26,15,52),4,4);
        d.DrawRoundedRectangle(Pinsel(hell?"304654":"12212D"),new Pen(metall,3),new Rect(-220,-39,122,82),12,12);
        foreach(double x in new[]{-194.0,-126.0}){
            var mitte=new Point(x,-66);
            d.DrawEllipse(Pinsel(hell?"FFFFFF":"23394A"),new Pen(metall,3),mitte,32,32);
            for(int i=0;i<5;i++){
                double winkel=i*2*Math.PI/5;
                d.DrawEllipse(metall,null,new Point(x+17*Math.Cos(winkel),-66+17*Math.Sin(winkel)),7,7);
            }
            d.DrawEllipse(gold,null,mitte,4,4);
        }
        d.DrawGeometry(null,new Pen(metall,5),Geometry.Parse("M-160,44 V62 L-196,104 M-160,62 L-124,104 M-160,62 V104"));
        d.DrawGeometry(gold,null,Geometry.Parse("M98,-24 L104,-6 122,0 104,6 98,24 92,6 74,0 92,-6 Z"));
        d.DrawEllipse(gold,null,new Point(157,-51),4,4);
        d.DrawEllipse(gold,null,new Point(71,49),3,3);
    }

    // Premium Minimal
    void Rahmen(DrawingContext d){
        var mint=Pinsel(hell?"006D64":"86E4D2");
        d.DrawEllipse(Schein("46C9B4",100),null,new Point(0,0),244,163);
        d.DrawRoundedRectangle(Pinsel(hell?"FFFFFF":"1B303C"),new Pen(mint,3),new Rect(-150,-93,300,186),14,14);
        d.DrawEllipse(Pinsel(hell?"C69044":"FFD99D"),null,new Point(66,-37),17,17);
        d.DrawGeometry(null,new Pen(mint,3),Geometry.Parse("M-118,48 L-45,-37 17,33 55,-6 117,48"));
    }

    // Creative Playground und die Ablage beim Ziehen
    void Kacheln(DrawingContext d){
        var rand=Pinsel(hell?"FFFFFF":"DEF0F3");
        var rahmen=new Pen(rand,ziehen?6:3);
        Kachel(d,-151,0,ziehen?0:-13,1,69,166,185,rahmen);
        Kachel(d,151,0,ziehen?0:12,6,224,139,92,rahmen);
        Kachel(d,0,ziehen?0:-11,ziehen?0:-3,2,103,170,152,rahmen);
    }
    static void Kachel(DrawingContext d,double x,double y,double winkel,int muster,byte r,byte g,byte b,Pen rand){
        d.PushTransform(new TranslateTransform(x,y));
        d.PushTransform(new RotateTransform(winkel));
        var flaeche=new Rect(-69,-57,138,114);
        d.DrawRectangle(Pinsel("24000000"),null,new Rect(-64,-49,138,114));
        Nachklang.Zeichnen(d,flaeche,new Inhalt{R=r,G=g,B=b},muster,2,0);
        d.DrawRectangle(null,rand,flaeche);
        d.Pop();d.Pop();
    }
 }
}
