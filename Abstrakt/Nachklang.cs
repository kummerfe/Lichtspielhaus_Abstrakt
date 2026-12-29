using System;
using System.Windows;
using System.Windows.Media;

namespace Lichtspielhaus {
 internal static class Nachklang {
    internal static readonly string[] Muster={"Automatisch","Wellen","Berglandschaften","Skylines","Organische Formen","Geometrische Formen","Sonnenbögen"};

    // Die Vorschaukarten brauchen keine Zeitquelle und kein eigenes Animationsobjekt.
    internal static void Zeichnen(DrawingContext d,Rect r,Inhalt info,int muster,int variante,int palette){
        info=info??new Inhalt{R=93,G=130,B=137};
        var farben=Farbsatz.Farben(Farbsatz.RGB(info.R,info.G,info.B),null,palette,new Farbwelt());
        Zeichnen(d,r,info,muster,variante,farben,0,0,-1);
    }
    // Nur der Zeitparameter bewegt ein Motiv. Seine Konturen und Zufallswerte
    // bleiben beim Anhalten, Neuzeichnen und Spiegeln auf mehreren Monitoren gleich.
    internal static void Zeichnen(DrawingContext d,Rect r,Inhalt info,int muster,int variante,Farbsatz farben,
        double zeit,double staerke,double stunde){
        if(r.IsEmpty||r.Width<=0||r.Height<=0)return;
        var blatt=new Blatt(d,r,info??new Inhalt{R=93,G=130,B=137},variante,farben,zeit,staerke,stunde);
        d.PushClip(new RectangleGeometry(r));
        d.PushTransform(new TranslateTransform(r.X,r.Y));
        blatt.Zeichnen(muster);
        d.Pop();d.Pop();
    }

    internal static int Motiv(Inhalt foto,int muster,int variante){
        if(muster>0&&muster<Muster.Length)return muster;
        foto=foto??new Inhalt{R=93,G=130,B=137};
        var rng=new Random(unchecked((int)(foto.Hash^(foto.Hash>>32))+variante*1000003));
        return Wahl(foto,rng);
    }
    static int Wahl(Inhalt foto,Random rng){
        int muster=rng.Next(1,Muster.Length);
        if(rng.Next(3)!=0){
            if(foto.Anzahl>0)muster=4;
            else if(foto.Horizont!=.5)muster=foto.B>foto.R?1:foto.R>foto.B+26?6:2;
            else if(foto.Wert>.76)muster=rng.Next(2)==0?3:5;
        }
        return muster;
    }
    sealed class Blatt {
        readonly DrawingContext d;
        readonly Inhalt foto;
        readonly Random rng;
        readonly double w,h,u,linie,kueste;
        readonly Color papier,ton,tinte,akzent;

        readonly double zeit,kraft,stunde;
        const double Kreis=2*Math.PI;
        double Schwingung(double sekunden,double phase){return kraft*Math.Sin(Kreis*zeit/sekunden+phase);}
        static SolidColorBrush Farbe(Color c){
            var pinsel=new SolidColorBrush(c);pinsel.Freeze();return pinsel;
        }
        Brush Ton(double t){return Farbe(t<0?Farbsatz.Mix(ton,tinte,-t):Farbsatz.Mix(ton,papier,t));}
        double Los(double a,double b){return a+(b-a)*rng.NextDouble();}

        internal Blatt(DrawingContext dc,Rect r,Inhalt info,int variante,Farbsatz f,double t,double bewegung,double ortszeit){
            d=dc;foto=info;w=r.Width;h=r.Height;u=Math.Min(w,h);linie=u*.0018;
            rng=new Random(unchecked((int)(info.Hash^(info.Hash>>32))+variante*1000003));
            kueste=h*Math.Max(.768,Math.Min(.83,.79+.10*(info.Horizont-.5)+.045*(info.Y-.5)));
            ton=f.Ton;papier=f.Papier;tinte=f.Tinte;akzent=f.Akzent;
            zeit=t;kraft=bewegung;stunde=ortszeit;
        }

        internal void Zeichnen(int muster){
            if(muster<=0||muster>=Muster.Length)muster=Wahl(foto,rng);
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
                // Zwei Halbwellen ergeben eine nahtlose Periode, auch rückwärts.
                phase=(phase%2+2)%2;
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
            for(int i=0;i<4;i++){
                double wanderung=(i%2==0?1:-1)*zeit*kraft/(6.2-i*.54);
                double y=kueste+h*(i*.063-.025)+u*.018*Schwingung(9+i,i);
                Welle(y,Los(0,1)+wanderung,Los(.59,.87)*u,
                    (Los(.052,.09)+.013*Schwingung(7+i,i+1))*u*(i%2==0?1:-1),Ton(.41-.425*i),null);
            }
            double phase=Los(.18,.56)+zeit*kraft/5.4,periode=Los(.58,.88)*u;
            var stift=new Pen(Ton(.89),linie*.83);
            for(int i=0;i<9;i++)
                Welle(kueste+u*(.036+i*.009+.014*Schwingung(11,i*.13)),phase+i*.011,periode,u*(.055+i*.002),null,stift);
        }
        void Himmel(){
            // Ein paar entfernte Vögel setzen einen Gegenakzent zur Sonne.
            var stift=new Pen(Ton(-.26),linie*1.35){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
            int n=rng.Next(3,6);
            for(int i=0;i<n;i++){
                double x=u*(.075+.05*i),y=u*(.078+Los(0,.068)),a=u*Los(.012,.026);
                x+=u*.064*Schwingung(24,i*.19);
                y+=u*.012*Schwingung(10,i*.63);
                var pfad=new StreamGeometry();
                using(var g=pfad.Open()){
                    g.BeginFigure(new Point(x-a,y),false,false);
                    g.QuadraticBezierTo(new Point(x-a*.33,y),new Point(x,y+a*.4),true,false);
                    g.QuadraticBezierTo(new Point(x+a*.27,y-a*.18),new Point(x+a,y-a*.26),true,false);
                }
                pfad.Freeze();d.DrawGeometry(null,stift,pfad);
            }
        }
        // Jede Wolke tritt jenseits der Schnittkante erneut ein.
        void Dunst(int lage){
            double strecke=w+1.4*u;
            var verlauf=new RadialGradientBrush();
            byte deckung=(byte)(lage==0?138:100);
            verlauf.GradientStops.Add(new GradientStop(Color.FromArgb(deckung,255,255,250),0));
            verlauf.GradientStops.Add(new GradientStop(Color.FromArgb(0,255,255,250),1));
            verlauf.Freeze();
            int anzahl=(int)Math.Ceiling(3*w/u)+2;
            for(int i=0;i<anzahl;i++){
                double p=(i+.3)/anzahl+lage*.45+zeit*kraft*u*(lage==0?.049:.083)/strecke;
                double x=(p-Math.Floor(p))*strecke-.7*u;
                double y=lage==0?h*(.09+.045*Math.Sin(i*2.7)):kueste+(lage-1)*.063*h;
                y+=.016*u*Schwingung(18,i*1.9);
                double breite=u*(.32+.076*Math.Sin(i));
                d.DrawEllipse(verlauf,null,new Point(x,y),breite,lage==0?.061*u:.042*u);
                if(lage==0)d.DrawEllipse(verlauf,null,new Point(x-.066*u,y-.02*u),breite*.45,.072*u);
            }
        }
        void Berge(){
            Himmel();
            Scheibe(new Point(w*Los(.73,.88),kueste-u*.105),u*.081,Farbe(akzent),3);
            if(kraft>0)Dunst(0);
            for(int i=0;i<4;i++){
                if((i==1||i==2)&&kraft>0)Dunst(i);
                double schub=u*(.014+.019*i)*Schwingung(34-i*3,i*.33);
                d.PushTransform(new TranslateTransform(schub,0));
                double x=-u*.18,y=kueste+(i-.7)*h*.066;
                var pfad=new StreamGeometry();
                var licht=new StreamGeometry();
                var brush=Ton(.56-i*.47);
                using(var g=pfad.Open())using(var l=licht.Open()){
                    g.BeginFigure(new Point(x,h),true,true);
                    while(x<w+(kraft>0?.11*u:0)){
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
                d.Pop();
            }
        }
        void Stadt(){
            Himmel();
            Scheibe(new Point(w*Los(.68,.87),kueste-u*.08),u*.096,Farbe(akzent),2);
            // Phasen sind ortsfest. Licht geht sanft in verschiedenen Wohnungen an und aus.
            double sonnenstand=stunde<0?.48:Farbsatz.Tageslicht(stunde);
            var fenster=new Brush[13];
            for(int j=0;j<fenster.Length;j++)
                fenster[j]=Farbe(Farbsatz.Mix(Farbsatz.Mix(ton,tinte,.78),akzent,j/12.0));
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
                            {
                                int schalter=rng.Next(5);
                                if(kraft==0&&schalter!=0)continue;
                                double phase=xx/u*218.5+yy/u*130.7;
                                double leuchten=kraft==0?1:Blick.Weich(.5+2*(Math.Sin(phase+zeit*(.11+.42*kraft)*(schalter+2)/4.0)-sonnenstand*.86));
                                int wert=(int)Math.Round(leuchten*12);
                                if(wert>0)d.DrawRectangle(fenster[wert],null,new Rect(xx,yy,.006*u,.009*u));
                            }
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
                    double wind=Schwingung(9+j*.63,i*1.7+j*.57)+.27*Schwingung(4.6,j);
                    d.PushTransform(new RotateTransform(8+j*21+Los(-5,5)+6.2*wind));
                    d.PushTransform(new SkewTransform(4.2*wind,0));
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
                    d.Pop();d.Pop();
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
                    double s=Schwingung(10+i%6,i*.82+j*1.47);
                    d.PushTransform(new RotateTransform(90*rng.Next(4)+s*38,r.X+a*.5,r.Y+a*.5));
                    d.PushTransform(new ScaleTransform(1+.18*s,1-.13*s,r.X+a*.5,r.Y+a*.5));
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
                    d.Pop();d.Pop();d.Pop();
                }
            }
        }
        void Sonne(){
            double y=h-u*.099;
            double bogen=stunde<0?Kreis*zeit*(.3+.7*kraft)/34:Kreis*(stunde-6)/24;
            double hoehe=stunde<0&&kraft==0?0:Math.Sin(bogen);
            double ost=stunde<0?kraft*Math.Cos(bogen):Math.Cos(bogen);
            double x0=w*Los(.33,.67);
            var mitte=new Point(x0-.18*u*ost,y-u*(.19*hoehe-(hoehe<0?.14*-hoehe:0)));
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
                x+=u*.018*Schwingung(5+i*.53,i*.34);
                breite*=Math.Max(.12,1+Math.Min(0,hoehe)*.9+.20*Schwingung(4+i*.44,i));
                double yy=y+(i+1)*.0098*u;
                d.DrawLine(new Pen(Farbe(akzent),linie*1.4),new Point(x-breite,yy),new Point(x+breite,yy));
            }
        }
    }
 }
}
