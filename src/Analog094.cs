using System;
using System.Windows;
using System.Windows.Media;

namespace Lichtspielhaus {
 internal static class Analog094 {
    // Ein Zifferblatt hat einen Durchmesser von 200 Einheiten einschließlich Schatten.
    // Pro Ausführung nur einmal zeichnen. Beim Abspielen drehen sich die drei Zeiger.
    static readonly DrawingGroup[][] modelle=new DrawingGroup[12][];

    public static void Draw(DrawingContext dc,int style,double size,DateTime time,bool seconds,bool smooth,bool shadow){
        if(style<1||style>3||!(size>0)||double.IsInfinity(size))return;
        bool klein=size<115;
        int index=(style-1)*4+(shadow?2:0)+(klein?1:0);
        var teile=modelle[index];
        if(teile==null){
            teile=new DrawingGroup[5];
            for(int i=0;i<teile.Length;i++){
                var gruppe=new DrawingGroup();
                using(var d=gruppe.Open()){
                    if(i==0&&shadow&&style!=2){
                        var schatten=new RadialGradientBrush();
                        schatten.GradientStops.Add(new GradientStop(Color.FromArgb(140,0,0,0),.95));
                        schatten.GradientStops.Add(new GradientStop(Color.FromArgb(0,0,0,0),1));
                        d.DrawEllipse(schatten,null,new Point(0,1.5),98.5,98.5);
                    }
                    if(style==1)Elegance(d,i,klein);
                    if(style==2)Minimal(d,i,klein,shadow);
                    if(style==3)Station(d,i,klein);
                }
                gruppe.Freeze();
                teile[i]=gruppe;
            }
            modelle[index]=teile;
        }
        double s=time.Second;
        if(seconds&&smooth)s+=(time.Ticks%TimeSpan.TicksPerSecond)/(double)TimeSpan.TicksPerSecond;
        double m=time.Minute+s/60;
        dc.PushTransform(new MatrixTransform(size/200,0,0,size/200,size*.5,size*.5));
        dc.DrawDrawing(teile[0]);
        Zeiger(dc,teile[1],(time.Hour%12+m/60)*30);
        Zeiger(dc,teile[2],m*6);
        if(seconds)Zeiger(dc,teile[3],s*6);
        dc.DrawDrawing(teile[4]);
        dc.Pop();
    }

    static void Zeiger(DrawingContext d,Drawing form,double winkel){
        d.PushTransform(new RotateTransform(winkel));
        d.DrawDrawing(form);
        d.Pop();
    }
    static Color Ton(uint rgb){return Color.FromRgb((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb);}
    static Brush Farbe(uint rgb){return new SolidColorBrush(Ton(rgb));}
    static Brush Glanz(double winkel,params uint[] farben){
        double x=.5*Math.Cos(winkel),y=.5*Math.Sin(winkel);
        var licht=new LinearGradientBrush{StartPoint=new Point(.5-x,.5-y),EndPoint=new Point(.5+x,.5+y)};
        for(int i=0;i<farben.Length;i++)licht.GradientStops.Add(new GradientStop(Ton(farben[i]),i/(farben.Length-1.0)));
        return licht;
    }
    static void Kreis(DrawingContext d,Brush b,double r){d.DrawEllipse(b,null,new Point(),r,r);}
    static void Stab(DrawingContext d,Brush b,double a,double e,double w,double rad=0,Pen rand=null){
        d.DrawRoundedRectangle(b,rand,new Rect(-w/2,-a,w,a-e),rad,rad);
    }
    static void Elegance(DrawingContext d,int teil,bool klein){
        var gold=Glanz(.15,0x997647,0xFFECC2,0xD1A66F);
        var hell=Farbe(0xF7DEB4);
        if(teil==0){
            Kreis(d,Glanz(.94,0xD7C6A7,0x605D57,0xF6E5C5,0x766957,0xF7DDB8,0x635D53,0xB9AD96),96);
            Kreis(d,Glanz(.94,0x242726,0xAD9C81,0x34312B,0x0D0F12,0x716C60),94.4);
            Kreis(d,Glanz(.89,0x494E54,0x252B31,0x11181D),92.6);
            if(!klein){
                var licht=new SolidColorBrush(Color.FromArgb(10,255,255,255));
                for(int i=0;i<120;i++){
                    d.PushTransform(new RotateTransform(i*3));
                    Stab(d,licht,92,10,.4);
                    d.Pop();
                }
                d.DrawEllipse(null,new Pen(Farbe(0xD6B787),.48),new Point(),89,89);
                d.DrawEllipse(null,new Pen(Farbe(0x937952),.24),new Point(),81.8,81.8);
            }
            for(int i=0;i<60;i++){
                d.PushTransform(new RotateTransform(i*6));
                if(i%5==0){
                    bool lang=i%15==0;
                    Stab(d,gold,86,lang?67:71,(lang?4.8:3.3)+(klein?2:0));
                    if(lang&&!klein)Stab(d,Farbe(0x2B2822),85,68,.65);
                }else if(!klein)Stab(d,hell,86,83,.68);
                d.Pop();
            }
        }else if(teil<=2){
            d.PushTransform(new ScaleTransform(klein?1.35:1,1));
            d.DrawGeometry(gold,null,Geometry.Parse(teil==1?"M 0,-58 L 5,-15 2,7 -2,7 -5,-15 Z":"M 0,-79 L 3.2,-19 1.6,8 -1.6,8 -3.2,-19 Z"));
            d.DrawGeometry(hell,null,Geometry.Parse(teil==1?"M 0,-58 L 0,0 -5,-15 Z":"M 0,-79 L 0,0 -3.2,-19 Z"));
            d.Pop();
        }else if(teil==3){
            Stab(d,hell,84,-20,klein?2.7:1.1);
            d.DrawEllipse(null,new Pen(hell,klein?2:1.2),new Point(0,18),3,3);
        }else{
            Kreis(d,gold,4.8);Kreis(d,Farbe(0x554637),2);Kreis(d,hell,1.2);
        }
    }
    static void Minimal(DrawingContext d,int teil,bool klein,bool schatten){
        // Auch auf sehr hellen Fotos bleiben Zeiger und Marken lesbar.
        for(int j=schatten?1:0;j>=0;j--){
            Brush b=j==0?Brushes.White:new SolidColorBrush(Color.FromArgb((byte)(klein?175:138),8,18,26));
            Pen rand=j==0?null:new Pen(b,klein?5.5:1.8);
            d.PushTransform(new TranslateTransform(0,j*(klein?1.2:.68)));
            if(teil==0){
                for(int i=0;i<12;i++){
                    d.PushTransform(new RotateTransform(i*30));
                    Stab(d,b,95,i%3==0?76:84,(i%3==0?2.8:2)+(klein?2.2:0),2,rand);
                    d.Pop();
                }
            }else if(teil==4)d.DrawEllipse(b,rand,new Point(),4,4);
            else{
                double breite=teil==1?4:teil==2?2.7:1.18;
                Stab(d,b,teil==1?52:teil==2?75:91,teil==3?-19:0,breite+(klein?2.4:0),2,rand);
            }
            d.Pop();
        }
    }
    static void Station(DrawingContext d,int teil,bool klein){
        var schwarz=Farbe(0x13171B);
        if(teil==0){
            Kreis(d,Farbe(0xF5F5EF),96);
            for(int i=0;i<60;i++){
                d.PushTransform(new RotateTransform(6*i));
                bool std=i%5==0;
                Stab(d,schwarz,89,std?65:79,std?8.2:klein?3.4:2.5);
                d.Pop();
            }
        }else if(teil<=2){
            Stab(d,schwarz,teil==1?49:77,-14,teil==1?11:7);
            if(teil==2)Kreis(d,schwarz,7);
        }else if(teil==3){
            var rot=Farbe(0xD5282D);
            Stab(d,rot,83,-25,klein?4:2.4);
            d.DrawEllipse(rot,null,new Point(0,25),7.3,7.3);
            Kreis(d,rot,4.4);
        }
    }
 }
}
