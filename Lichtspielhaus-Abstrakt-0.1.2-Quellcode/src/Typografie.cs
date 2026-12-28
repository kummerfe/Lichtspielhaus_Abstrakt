using System;
using System.IO;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Linq;

namespace Lichtspielhaus {
 internal sealed partial class SchriftEbene {
    Foto motiv;bool gross;
    internal void Bezug(Foto foto,bool voll){
        if(motiv==foto&&gross==voll)return;
        if(motiv!=foto)animationsStart=spielzeit;
        motiv=foto;gross=voll;
        if(Daten.Fotodaten||Enumerable.Range(0,5).Any(n=>Daten.Teil(n).Kontrast||Daten.Teil(n).Glas||Daten.Teil(n).Automatisch))InvalidateVisual();
    }
    internal static readonly string[] Variablen={"Uhrzeit","Datum","Wochentag","Fotodatum","Kamera","Objektiv","Aufnahmeort","Ordnername","Bildnummer",
        "Jahreszahl","Kalenderwoche","Jahreszeit","Brennweite","Blende","ISO","Belichtungszeit","Bildauflösung","AlterDesFotos","AnzahlFotos"};
    internal static readonly string[] Animationen={"Aus","Sanft ein- und ausblenden","Buchstabenweise einblenden","Gleiten","Schreibmaschine","Lichtreflex","Weich zu scharf","Kinotitel","Auseinanderwandern"};
    internal static string Ersetzen(string s,Foto f,DateTime t){
        if(String.IsNullOrEmpty(s)||!s.Contains("{"))return s;
        string ordner="";if(f!=null)try{ordner=Path.GetFileName(Path.GetDirectoryName(f.Name));}catch{}
        string[] werte={t.ToString("HH:mm",at),t.ToString("dd.MM.yyyy",at),t.ToString("dddd",at),
            f==null?"":f.Datum,f==null?"":f.Kamera,f==null?"":f.Objektiv,f==null?"":f.Ort,ordner,
            f==null||f.Gesamt<1?"":f.Nummer+" von "+f.Gesamt,
            t.Year.ToString(at),Kalenderwoche(t).ToString(at),new[]{"Winter","Frühling","Sommer","Herbst"}[(t.Month%12)/3],
            f==null?"":f.Brennweite,f==null?"":f.Blende,f==null?"":f.Iso,f==null?"":f.Belichtungszeit,
            f==null||f.OriginalBreite==0?"":f.OriginalBreite+" × "+f.OriginalHoehe,
            f==null||f.Aufnahme==DateTime.MinValue?"":Alter(f.Aufnahme,t),f==null||f.Gesamt<1?"":f.Gesamt.ToString(at)};
        for(int i=0;i<werte.Length;i++)s=s.Replace("{"+Variablen[i]+"}",werte[i]??"");
        return s.Trim();
    }
    static int Kalenderwoche(DateTime t){
        var tag=(int)t.DayOfWeek;if(tag>=1&&tag<=3)t=t.AddDays(3);
        return at.Calendar.GetWeekOfYear(t,CalendarWeekRule.FirstFourDayWeek,DayOfWeek.Monday);
    }
    static string Alter(DateTime aufnahme,DateTime jetzt){
        int jahre=Math.Max(0,jetzt.Year-aufnahme.Year-(aufnahme.AddYears(jetzt.Year-aufnahme.Year)>jetzt?1:0));
        return jahre==0?Math.Max(0,(int)(jetzt.Date-aufnahme.Date).TotalDays)+" Tage":jahre+(jahre==1?" Jahr":" Jahre");
    }
    static double Uhrmass(Beschriftung b,Rect safe,double h){return Math.Min(safe.Width,h*b.Durchmesser*.01);}
    static void Zifferblatt(DrawingContext dc,Beschriftung b,double d,DateTime t){
        Analog094.Draw(dc,b.Uhrdesign,d,t,b.Sekundenzeiger,b.Gleitend,b.Uhr.Schatten);
    }
    // Keep the entire clock and optional date inside the safe area even in
    // portrait mode. The same rectangle drives automatic text placement and drag.
    static Rect UhrMalen(DrawingContext dc,Beschriftung b,Rect safe,double d,DateTime t,Rect[] boxen,DrawingGroup live,double dw=0,double dh=0){
        double w=Math.Max(d,dw),h=d+(dh>0?d*.055+dh:0);
        var feld=new Rect(safe.X+(safe.Width-w)*b.Uhr.X*.01,safe.Y+(safe.Height-h)*b.Uhr.Y*.01,w,h);
        if(boxen.Length>0)boxen[0]=feld;
        dc.PushTransform(new TranslateTransform(feld.X+(w-d)*.5,feld.Y));
        dc.PushOpacity(b.Uhr.Deckkraft*.01);
        if(live==null)Zifferblatt(dc,b,d,t);else dc.DrawDrawing(live);
        dc.Pop();dc.Pop();
        return new Rect(feld.X+(w-dw)*.5,feld.Bottom-dh,dw,dh);
    }
    protected override void OnRender(DrawingContext dc){
        if(uhrbild!=null){
            double d=Uhrmass(Daten,Bereich(ActualWidth,ActualHeight),ActualHeight);
            if(d!=durchmesser){durchmesser=d;Zeiger(DateTime.Now);}
        }
        Malen(dc,Daten,ActualWidth,ActualHeight,jetzt,Boxen,motiv,gross,spielzeit-animationsStart,uhrbild);
    }
    internal static void Malen(DrawingContext dc,Beschriftung b,double w,double h,DateTime t,Rect[] boxen,Foto f=null,bool voll=false,double zeit=-1,DrawingGroup live=null){
        if(w<1||h<1)return;
        var safe=Bereich(w,h);double einheit=Math.Min(h,w*1.4)/1080;
        double uhr=b.Analog?Uhrmass(b,safe,h):0;
        for(int i=0;i<(b.Fotodatum&&voll?6:5);i++){
            if(i<boxen.Length)boxen[i]=Rect.Empty;
            if(i==0&&uhr>0){
                if(!b.Datum.An)UhrMalen(dc,b,safe,uhr,t,boxen,live);
                continue;
            }
            bool unterUhr=i==1&&uhr>0;
            var z=i<5?b.Teil(i):new Zeile{X=96,Y=94,Groesse=27,Deckkraft=78,Glas=true,An=true};
            if(!z.An)continue;
            string inhalt=Ersetzen(i==5?"{Fotodatum}":Inhalt(b,i,t),f,t);
            if(String.IsNullOrWhiteSpace(inhalt))continue;
            int animation=zeit<0?0:z.Animation;
            double ein=Blick.Weich(zeit/2.1),aus=animation==1?Blick.Weich((22-zeit%24)/2):1;
            if(animation==1)ein=Blick.Weich((zeit%24)/2);
            if(animation==2||animation==4){
                var buchstaben=StringInfo.ParseCombiningCharacters(inhalt);
                int n=(int)Math.Min(buchstaben.Length,Math.Floor(zeit*(animation==4?15:9))+1);
                if(n<buchstaben.Length)inhalt=inhalt.Substring(0,buchstaben[n])+(animation==4?"▏":"");
            }
            var schrift=new Typeface(Familie(z.Familie),z.Stil==4?FontStyles.Italic:FontStyles.Normal,
                z.Stil==1?FontWeights.Light:z.Stil==2?FontWeights.SemiBold:z.Stil==3?FontWeights.Bold:FontWeights.Normal,FontStretches.Normal);
            double grad=Math.Max(1,einheit*z.Groesse),rand=.19*grad;
            var g=new GeometryGroup{FillRule=FillRule.Nonzero};
            var info=f==null?null:f.Info;
            bool hell=info!=null&&.299*info.R+.587*info.G+.114*info.B>151;
            var a=z.Kontrast?(hell?Color.FromRgb(14,24,32):Colors.White):Galerie.Ton(z.Farbe);
            var farbe=new SolidColorBrush(a);
            var stift=(a.R*.3+a.G*.59+a.B*.11>135)?Brushes.Black:Brushes.White;
            Brush tinte=z.Verlauf?(Brush)new LinearGradientBrush(a,Galerie.Ton(z.Endfarbe),26):farbe;
            double laufweite=z.Laufweite+(animation==8?Blick.Weich(zeit/11)*25:0);
            if(laufweite==0){
                var ft=new FormattedText(inhalt,at,FlowDirection.LeftToRight,schrift,grad,farbe,1);
                ft.LineHeight=grad*z.Zeilen*.01;
                if(i>=2&&ft.Width>safe.Width-2*rand)ft.MaxTextWidth=Math.Max(grad*2,safe.Width-2*rand);
                g.Children.Add(ft.BuildGeometry(new Point()));
            }else{
                double y=0;
                foreach(string zeile in inhalt.Replace("\r","").Split('\n')){
                    double x=0;var teile=StringInfo.GetTextElementEnumerator(zeile);
                    while(teile.MoveNext()){
                        var ft=new FormattedText(teile.GetTextElement(),at,FlowDirection.LeftToRight,schrift,grad,farbe,1);
                        g.Children.Add(ft.BuildGeometry(new Point(x,y)));x+=ft.WidthIncludingTrailingWhitespace+grad*laufweite*.01;
                    }
                    y+=grad*z.Zeilen*.01;
                }
            }
            if(g.Bounds.IsEmpty){
                if(unterUhr)UhrMalen(dc,b,safe,uhr,t,boxen,live);
                continue;
            }
            var rahmen=g.Bounds;rahmen.Inflate(rand,rand*.84);
            var dreh=new RotateTransform(z.Winkel);
            var platz=dreh.TransformBounds(rahmen);
            double skala=Math.Min(1,Math.Min(safe.Width/platz.Width,safe.Height/platz.Height));
            if(unterUhr)skala=Math.Min(skala,Math.Min((safe.Height-uhr*1.055)/platz.Height,Math.Max(uhr*1.45,h*.25)/platz.Width));
            double bw=Math.Min(safe.Width,platz.Width*skala),bh=Math.Min(safe.Height,platz.Height*skala);
            var box=new Rect(safe.X+(safe.Width-bw)*z.X*.01,safe.Y+(safe.Height-bh)*z.Y*.01,bw,bh);
            if(unterUhr)box=UhrMalen(dc,b,safe,uhr,t,boxen,live,bw,bh);
            else{
                if(z.Automatisch)box=Textposition(box,safe,w,h,info,boxen,i);
                if(animation==3||animation==7)box.Offset(animation==3?(1-ein)*.028*w:0,animation==7?(1-ein)*.031*h:0);
            }
            if(z.Kontrast&&info!=null&&info.Weich!=null){
                var m=info.Weich;int x=Math.Max(0,Math.Min(m.PixelWidth-1,(int)((box.X+bw*.5)/w*m.PixelWidth)));
                int y=Math.Max(0,Math.Min(m.PixelHeight-1,(int)((box.Y+bh*.5)/h*m.PixelHeight)));
                var p=new byte[4];m.CopyPixels(new Int32Rect(x,y,1,1),p,4,0);hell=.299*p[2]+.587*p[1]+.114*p[0]>151;
                a=hell?Color.FromRgb(14,24,32):Colors.White;farbe=new SolidColorBrush(a);stift=hell?Brushes.White:Brushes.Black;
                tinte=z.Verlauf?(Brush)new LinearGradientBrush(a,Galerie.Ton(z.Endfarbe),26):farbe;
            }
            if(animation==5){
                double reflex=(zeit*.40)%1.5-.25;var glanz=new LinearGradientBrush{StartPoint=new Point(0,.5),EndPoint=new Point(1,.5)};
                glanz.GradientStops.Add(new GradientStop(a,reflex-.15));glanz.GradientStops.Add(new GradientStop(Colors.LemonChiffon,reflex));glanz.GradientStops.Add(new GradientStop(a,reflex+.15));tinte=glanz;
            }
            if(i<boxen.Length&&!unterUhr)boxen[i]=box;
            dc.PushTransform(new TranslateTransform(box.X-platz.X*skala,box.Y-platz.Y*skala));
            double sichtbarkeit=animation==1?ein*aus:animation==3||animation==7?ein:animation==6?.3+.7*ein:1;
            if(unterUhr)sichtbarkeit*=b.Uhr.Deckkraft*.01;
            dc.PushTransform(new ScaleTransform(skala,skala));dc.PushTransform(dreh);dc.PushOpacity(z.Deckkraft*.01*sichtbarkeit);
            if(animation==6&&ein<1){dc.PushOpacity((1-ein)*.39);dc.DrawGeometry(null,new Pen(farbe,grad*.12*(1-ein)),g);dc.Pop();}
            if(z.Glas){
                if(info!=null&&info.Weich!=null){
                    var brush=new ImageBrush(info.Weich){Opacity=.52,ViewboxUnits=BrushMappingMode.RelativeToBoundingBox,
                        Viewbox=new Rect(box.X/w,box.Y/h,box.Width/w,box.Height/h)};
                    dc.DrawRoundedRectangle(brush,null,rahmen,rand,rand);
                }
                var licht=hell&&z.Kontrast?Colors.White:Color.FromRgb(8,19,32);
                var oben=licht;oben.A=154;licht.A=85;
                dc.DrawRoundedRectangle(new LinearGradientBrush(oben,licht,88),new Pen(new SolidColorBrush(Color.FromArgb(97,255,255,255)),grad*.016),rahmen,rand,rand);
            }else if(z.Schild)dc.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(146,13,22,28)),null,rahmen,rand*.5,rand*.5);
            if(z.Schatten){
                if(unterUhr){
                    dc.PushOpacity(.46);
                    dc.DrawGeometry(null,new Pen(stift,Math.Max(1.3,grad*.065)){LineJoin=PenLineJoin.Round},g);
                    dc.Pop();
                }
                var d=Math.Max(.48,grad*.021);dc.PushOpacity(.51);dc.PushTransform(new TranslateTransform(d,d*1.4));
                dc.DrawGeometry(stift,null,g);dc.Pop();dc.Pop();
            }
            if(z.Leuchten>0)for(int j=6;j>=1;j--){
                dc.PushOpacity(.058);dc.DrawGeometry(null,new Pen(farbe,grad*z.Leuchten*.009*j){LineJoin=PenLineJoin.Round},g);dc.Pop();
            }
            if(z.Kontur>0)dc.DrawGeometry(null,new Pen(stift,grad*z.Kontur*.021){LineJoin=PenLineJoin.Round},g);
            dc.DrawGeometry(tinte,null,g);dc.Pop();dc.Pop();dc.Pop();dc.Pop();
        }
    }
    static Rect Textposition(Rect gewuenscht,Rect sicher,double w,double h,Inhalt info,Rect[] boxen,int n){
        Rect beste=gewuenscht;double best=double.MaxValue;
        for(int i=-1;i<9;i++){
            Rect x=i<0?gewuenscht:new Rect(sicher.X+(sicher.Width-gewuenscht.Width)*(i%3)*.5,sicher.Y+(sicher.Height-gewuenscht.Height)*(i/3)*.5,gewuenscht.Width,gewuenscht.Height);
            double wert=.12*(Math.Abs(x.X-gewuenscht.X)/w+Math.Abs(x.Y-gewuenscht.Y)/h);
            for(int j=0;j<Math.Min(n,boxen.Length);j++)if(!boxen[j].IsEmpty&&x.IntersectsWith(boxen[j]))wert+=4;
            if(info!=null){
                var norm=new Rect(x.X/w,x.Y/h,x.Width/w,x.Height/h);
                if(!info.Rahmen.IsEmpty&&norm.IntersectsWith(info.Rahmen))wert+=10;
                if(norm.Contains(new Point(info.X,info.Y)))wert+=3;
                foreach(var ziel in info.Ziele)if(norm.Contains(ziel))wert+=1.3;
            }
            if(wert<best){best=wert;beste=x;}
        }
        return beste;
    }
 }
}
