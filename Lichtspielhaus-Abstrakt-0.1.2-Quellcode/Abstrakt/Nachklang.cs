using System;
using System.Windows;
using System.Windows.Media;

namespace Lichtspielhaus {
 internal static class Nachklang {
    internal static readonly string[] Muster={"Automatisch","Wellen","Berglandschaften","Skylines","Organische Formen","Geometrische Formen","Sonnenbögen"};

    // Ein Motiv ist eine reine Funktion von Analyse und Variante. Damit bleiben beim
    // Anhalten, Neuzeichnen oder Spiegeln auf einen zweiten Monitor alle Details stabil.
    internal static void Zeichnen(DrawingContext d,Rect r,Inhalt info,int muster,int variante,int palette){
        if(r.IsEmpty||r.Width<=0||r.Height<=0)return;
        var blatt=new Blatt(d,r,info??new Inhalt{R=93,G=130,B=137},variante,palette);
        d.PushClip(new RectangleGeometry(r));
        d.PushTransform(new TranslateTransform(r.X,r.Y));
        blatt.Zeichnen(muster);
        d.Pop();d.Pop();
    }

    sealed class Blatt {
        readonly DrawingContext d;
        readonly Inhalt foto;
        readonly Random rng;
        readonly double w,h,u,linie,kueste;
        readonly Color papier,ton,tinte,akzent;

        static byte Kanal(double x){return (byte)Math.Round(Math.Min(255,Math.Max(0,x)));}
        static Color Mix(Color a,Color b,double t){
            return Color.FromRgb(Kanal(a.R+(b.R-a.R)*t),Kanal(a.G+(b.G-a.G)*t),Kanal(a.B+(b.B-a.B)*t));
        }
        static double Grau(Color c){return .299*c.R+.587*c.G+.114*c.B;}
        static Color Helligkeit(Color c,double wert){
            double y=Grau(c);
            return y>wert?Mix(c,Colors.Black,1-wert/y):Mix(c,Colors.White,(wert-y)/Math.Max(1,255-y));
        }
        static SolidColorBrush Farbe(Color c){
            var pinsel=new SolidColorBrush(c);pinsel.Freeze();return pinsel;
        }
        Brush Ton(double t){return Farbe(t<0?Mix(ton,tinte,-t):Mix(ton,papier,t));}
        double Los(double a,double b){return a+(b-a)*rng.NextDouble();}

        internal Blatt(DrawingContext dc,Rect r,Inhalt info,int variante,int palette){
            d=dc;foto=info;w=r.Width;h=r.Height;u=Math.Min(w,h);linie=u*.0018;
            rng=new Random(unchecked((int)(info.Hash^(info.Hash>>32))+variante*1000003));
            kueste=h*Math.Max(.768,Math.Min(.83,.79+.10*(info.Horizont-.5)+.045*(info.Y-.5)));
            var c=Color.FromRgb(Kanal(info.R),Kanal(info.G),Kanal(info.B));
            byte grau=Kanal(Grau(c));var neutral=Color.FromRgb(grau,grau,grau);
            // Farbstiche eines Fotos erhalten, bei sehr dunklen oder hellen Motiven
            // aber einen Mindestabstand zwischen den einzelnen Ebenen einhalten.
            c=Mix(neutral,c,1.45);
            if(palette==1)c=Mix(c,Color.FromRgb(213,107,48),.55);
            if(palette==2)c=Mix(c,Color.FromRgb(41,133,173),.58);
            if(palette==3)c=neutral;
            ton=Helligkeit(c,103+.20*grau);
            papier=Mix(ton,palette==3?Colors.White:Color.FromRgb(255,251,242),.84);
            tinte=Mix(Helligkeit(ton,36),palette==3?Colors.Black:Color.FromRgb(20,29,44),.36);
            akzent=Mix(ton,palette==3?Colors.White:Color.FromRgb(249,183,99),.65);
        }

        internal void Zeichnen(int muster){
            if(muster<=0||muster>=Muster.Length){
                // Bildschwerpunkt, Gesichter, Horizont und Farbe sind Heuristiken.
                // Ein anderes Motiv bleibt bei jedem Wechsel möglich.
                muster=rng.Next(1,Muster.Length);
                if(rng.Next(3)!=0){
                    if(foto.Anzahl>0)muster=4;
                    else if(foto.Horizont!=.5)muster=foto.B>foto.R?1:foto.R>foto.B+26?6:2;
                    else if(foto.Wert>.76)muster=rng.Next(2)==0?3:5;
                }
            }
            bool spiegel=foto.X+Los(-.14,.14)>.5;
            if(spiegel)d.PushTransform(new MatrixTransform(-1,0,0,1,w,0));
            d.DrawRectangle(Farbe(papier),null,new Rect(0,0,w,h));
            switch(muster){
                case 1:Wellen();break;
                case 2:Berge();break;
                case 3:Stadt();break;
                case 4:Blattwerk();break;
                case 5:Kacheln();break;
                case 6:Sonne();break;
            }
            if(spiegel)d.Pop();
        }
        void Scheibe(Point p,double radius,Brush farbe,int ringe){
            d.DrawEllipse(farbe,null,p,radius,radius);
            var stift=new Pen(Ton(.21),linie);
            for(int i=1;i<=ringe;i++){
                double rad=radius+u*(.012+i*.015);
                d.DrawEllipse(null,stift,p,rad,rad);
            }
        }
        void Welle(double y,double phase,double periode,double hoehe,Brush flaeche,Pen stift){
            // Kubische Halbwellen mit horizontaler Tangente an jedem Scheitelpunkt.
            var form=new StreamGeometry();
            using(var g=form.Open()){
                double x=-phase*periode;
                g.BeginFigure(new Point(x,y-hoehe),flaeche!=null,flaeche!=null);
                while(x<w){
                    g.BezierTo(new Point(x+.37*periode,y-hoehe),new Point(x+.63*periode,y+hoehe),new Point(x+periode,y+hoehe),true,false);
                    x+=periode;hoehe=-hoehe;
                }
                if(flaeche!=null){g.LineTo(new Point(x,h),false,false);g.LineTo(new Point(-phase*periode,h),false,false);}
            }
            form.Freeze();d.DrawGeometry(flaeche,stift,form);
        }
        void Wellen(){
            Scheibe(new Point(w-u*.02,-u*.035),u*Los(.17,.235),Ton(.12),5);
            for(int i=0;i<4;i++)
                Welle(kueste+h*(i*.063-.025),Los(0,1),Los(.59,.87)*u,Los(.052,.09)*u*(i%2==0?1:-1),Ton(.41-.425*i),null);
            double phase=Los(.18,.56),periode=Los(.58,.88)*u;
            var stift=new Pen(Ton(.89),linie*.83);
            for(int i=0;i<9;i++)Welle(kueste+u*(.036+i*.009),phase+i*.011,periode,u*(.055+i*.002),null,stift);
        }
        void Himmel(){
            // Ein paar entfernte Vögel setzen einen Gegenakzent zur Sonne.
            var stift=new Pen(Ton(-.26),linie*1.35){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
            int n=rng.Next(3,6);
            for(int i=0;i<n;i++){
                double x=u*(.075+.05*i),y=u*(.078+Los(0,.068)),a=u*Los(.012,.026);
                var pfad=new StreamGeometry();
                using(var g=pfad.Open()){
                    g.BeginFigure(new Point(x-a,y),false,false);
                    g.QuadraticBezierTo(new Point(x-a*.33,y),new Point(x,y+a*.4),true,false);
                    g.QuadraticBezierTo(new Point(x+a*.27,y-a*.18),new Point(x+a,y-a*.26),true,false);
                }
                pfad.Freeze();d.DrawGeometry(null,stift,pfad);
            }
        }
        void Berge(){
            Himmel();
            Scheibe(new Point(w*Los(.73,.88),kueste-u*.105),u*.081,Farbe(akzent),3);
            for(int i=0;i<4;i++){
                double x=-u*.18,y=kueste+(i-.7)*h*.066;
                var pfad=new StreamGeometry();
                var licht=new StreamGeometry();
                var brush=Ton(.56-i*.47);
                using(var g=pfad.Open())using(var l=licht.Open()){
                    g.BeginFigure(new Point(x,h),true,true);
                    while(x<w){
                        double gipfel=x+u*Los(.14,.28),tal=gipfel+u*Los(.12,.23);
                        double z=y+u*Los(-.093,-.035);
                        g.LineTo(new Point(x,y),true,false);
                        g.LineTo(new Point(gipfel,z),true,false);
                        g.LineTo(new Point(tal,y),true,false);
                        l.BeginFigure(new Point(gipfel,z),true,true);
                        l.LineTo(new Point(tal,y),true,false);
                        l.LineTo(new Point(gipfel+u*.026,y+.064*h),true,false);
                        l.LineTo(new Point(gipfel+u*.061,z+(y-z)*.62),true,false);
                        x=tal;
                    }
                    g.LineTo(new Point(x,h),true,false);
                }
                pfad.Freeze();d.DrawGeometry(brush,null,pfad);
                licht.Freeze();d.DrawGeometry(Ton(.66-i*.47),null,licht);
            }
        }
        void Stadt(){
            Himmel();
            Scheibe(new Point(w*Los(.68,.87),kueste-u*.08),u*.096,Farbe(akzent),2);
            var licht=Farbe(akzent);
            for(int i=0;i<3;i++){
                double x=-u*.035;
                var wand=Ton(.44-i*.61);
                while(x<w){
                    double breite=u*Los(.025,.073),y=kueste+.069*h*i+u*Los(-.105,.016);
                    bool turm=rng.Next(6)==0&&(x<w*.3||x>w*.65);
                    if(turm){
                        y-=.063*u;
                        d.DrawRectangle(wand,null,new Rect(x+.23*breite,y-u*.022,.54*breite,u*.024));
                        d.DrawLine(new Pen(wand,linie*1.6),new Point(x+breite*.5,y),new Point(x+breite*.5,y-u*.06));
                    }
                    d.DrawRectangle(wand,null,new Rect(x,y,breite+linie,h-y));
                    if(i==2){
                        for(double xx=x+.01*u;xx<x+breite-.007*u;xx+=.014*u)
                            for(double yy=y+.014*u;yy<h-.01*u;yy+=.018*u)
                                if(rng.Next(5)==0)d.DrawRectangle(licht,null,new Rect(xx,yy,.005*u,.008*u));
                    }
                    x+=breite;
                }
            }
        }
        void Blattwerk(){
            // Die überlappenden Blätter bekommen eine einzelne geschwungene Ader.
            for(int i=0;i<3;i++)Welle(kueste+h*(.013+.09*i),Los(0,1),u*Los(.35,.8),u*Los(.05,.105),Ton(.65-.62*i),null);
            for(int i=0;i<2;i++){
                d.PushTransform(new MatrixTransform(i==0?1:-1,0,0,i==0?1:-1,i==0?0:w,i==0?h:0));
                double groesse=i==0?1:.72;
                for(int j=0;j<5;j++){
                    double laenge=groesse*u*Los(.26,.39),breite=laenge*Los(.13,.21);
                    d.PushTransform(new RotateTransform(8+j*21+Los(-5,5)));
                    var form=new StreamGeometry();
                    using(var g=form.Open()){
                        g.BeginFigure(new Point(0,.035*u),true,true);
                        g.BezierTo(new Point(-breite,-laenge*.29),new Point(-breite,-laenge*.46),new Point(0,-laenge),true,false);
                        g.BezierTo(new Point(breite,-laenge*.75),new Point(breite,-laenge*.21),new Point(0,.035*u),true,false);
                    }
                    form.Freeze();d.DrawGeometry(Ton(.32-j*.31),null,form);
                    var ader=new StreamGeometry();
                    using(var g=ader.Open()){
                        g.BeginFigure(new Point(),false,false);
                        g.QuadraticBezierTo(new Point(breite*.38,-laenge*.44),new Point(0,-laenge*.87),true,false);
                    }
                    ader.Freeze();d.DrawGeometry(null,new Pen(Ton(.83),linie),ader);
                    d.Pop();
                }
                d.Pop();
            }
        }
        void Kacheln(){
            int n=(int)Math.Ceiling(6*w/u);
            double a=w/n;
            var farben=new[]{Ton(-.93),Ton(-.34),Ton(.14),Ton(.59),Farbe(akzent)};
            for(int i=0;i<n+2;i++){
                int anzahl=i>=n?1:i==0||i==n-1||rng.Next(3)==0?2:1;
                for(int j=0;j<anzahl;j++){
                    var r=new Rect(i>=n?(i-n)*a:i*a,i>=n?0:h-(j+1)*a,a,a);
                    int k=rng.Next(farben.Length);
                    var farbe=farben[(k+2)%farben.Length];
                    d.DrawRectangle(farben[k],null,r);
                    d.PushClip(new RectangleGeometry(r));
                    d.PushTransform(new RotateTransform(90*rng.Next(4),r.X+a*.5,r.Y+a*.5));
                    switch(rng.Next(5)){
                        case 0:d.DrawEllipse(farbe,null,new Point(r.X+a*.5,r.Y+a*.5),.36*a,.36*a);break;
                        case 1:
                            for(int l=1;l<10;l++)d.DrawEllipse(null,new Pen(farbe,linie*1.8),r.TopLeft,l*a*.1,l*a*.1);
                            break;
                        case 2:
                            for(int l=-5;l<=5;l++)d.DrawLine(new Pen(farbe,a*.067),new Point(r.X+l*a*.2,r.Top),new Point(r.Right+l*a*.2,r.Bottom));
                            break;
                        default:d.DrawEllipse(farbe,null,r.TopLeft,a,a);break;
                    }
                    d.Pop();d.Pop();
                }
            }
        }
        void Sonne(){
            double y=h-u*.099;
            var mitte=new Point(w*Los(.33,.67),y);
            var stift=new Pen(Ton(.23),linie);
            double mass=Math.Min(1,h/u*.78);
            for(int i=0;i<7;i++){
                double rad=mass*u*(.31+.011*i);
                d.DrawEllipse(null,stift,mitte,rad,rad);
            }
            for(int i=0;i<5;i++){
                double rad=mass*u*(.29-.052*i);
                d.DrawEllipse(i==4?Farbe(akzent):Ton(.53-i*.41),null,mitte,rad,rad);
            }
            d.DrawRectangle(Ton(-.91),null,new Rect(0,y,w,h-y));
            for(int i=0;i<9;i++){
                double x=mitte.X+Los(-.016,.016)*u,breite=u*Los(.024,.084)*(1-i*.061);
                double yy=y+(i+1)*.0098*u;
                d.DrawLine(new Pen(Farbe(akzent),linie*1.4),new Point(x-breite,yy),new Point(x+breite,yy));
            }
        }
    }
 }
}
