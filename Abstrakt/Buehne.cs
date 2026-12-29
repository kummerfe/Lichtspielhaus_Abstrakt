using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Globalization;
using System.Linq;

namespace Lichtspielhaus {
 // Alle Koordinaten gehören zur selben Zeichenfläche, auch bei Hochformat und Panorama.
 internal sealed class Aufteilung {
    public readonly Rect[] Fotos;
    public Rect Tafel=Rect.Empty;
    internal readonly Rect bildraum;
    readonly Form form;
    readonly double spalt;
    readonly int[] ordnung;
    readonly int uhrplatz=-1;
    public Aufteilung(double w,double h,int n,Szene s,Foto[] original=null){
        Fotos=new Rect[n];if(n==0)return;
        double unit=Math.Min(w,h),m=s.Stil==1?unit*s.Rahmen*.0175:0;
        spalt=unit*s.Abstand/720;
        if(s.Stil==1)spalt+=m*.54;
        if(s.Stil>=2)spalt+=unit*.004;
        double v=w-2*m,u=h-2*m;
        if(s.Stil==2){
            if(w>=h){v=w*.64;Tafel=new Rect(v,0,w-v,h);}
            else{u=h*.65;Tafel=new Rect(0,u,w,h-u);}
        }
        bildraum=new Rect(m,m,v,u);
        if(s.Stil==3){
            form=new Form(n==1?0:4,n+1,v<u,0,0);
            // Die Uhr gehört in die letzte Kachel und zählt nie als Foto.
            uhrplatz=n;
        }else if(s.Dynamisch&&n>1&&original!=null){
            var plan=s.Vorlage==null?new Ablauf{Layouts=1}:s.Vorlage.Plan;
            int grenze=s.Vorlage==null?48:s.Vorlage.Grenzen;
            var zufall=new Random((original[0].Name??"").GetHashCode());
            form=Form.Wahlen(plan,original.ToList(),v/u,null,0,grenze,zufall,out ordnung);
            form.Anpassen(ordnung.Select(i=>original[i]).ToList());
        }else if(n>=4)form=new Form(0,n,v<u,0,0);
        if(form!=null){Zeit(0);return;}
        if(n==1){Fotos[0]=bildraum;return;}
        bool hoch=v<u*.98;double g=spalt;
        if(n==2){
            Fotos[0]=hoch?new Rect(m,m,v,(u-g)/2):new Rect(m,m,(v-g)/2,u);
            Fotos[1]=hoch?new Rect(m,m+(u+g)/2,v,(u-g)/2):new Rect(m+(v+g)/2,m,(v-g)/2,u);
        }else if(hoch){
            double a=(u-g)*.60;
            Fotos[0]=new Rect(m,m,v,a);Fotos[1]=new Rect(m,m+a+g,(v-g)/2,u-a-g);Fotos[2]=new Rect(m+(v+g)/2,m+a+g,(v-g)/2,u-a-g);
        }else{
            double l=(v-g)*.63;
            Fotos[0]=new Rect(m,m,l,u);Fotos[1]=new Rect(m+l+g,m,v-l-g,(u-g)/2);Fotos[2]=new Rect(m+l+g,m+(u+g)/2,v-l-g,(u-g)/2);
        }
    }
    public void Zeit(double t){
        if(form==null)return;
        form.Berechnen(t);
        for(int i=0;i<form.N;i++){
            var r=form.Felder[i];
            double w=bildraum.Width,h=bildraum.Height;
            double g=Math.Min(spalt,Math.Min(w*r.Width,h*r.Height)*.55);
            var ort=new Rect(bildraum.X+r.X*(w+g),bildraum.Y+r.Y*(h+g),r.Width*(w+g)-g,r.Height*(h+g)-g);
            if(i==uhrplatz)Tafel=ort;else Fotos[ordnung==null?i:ordnung[i]]=ort;
        }
    }
 }
 internal partial class Tafel : FrameworkElement {
    public readonly Ansicht Inhalt;
    readonly Aufteilung plan;
    public Rect[] Rahmen{get{return plan.Fotos;}}
    public Rect Schmuck{get{return plan.Tafel;}}
    public BitmapSource Gast;
    public int Ziel=-1;
    public static double K(double x,double a,double b){return Math.Max(a,Math.Min(b,x));}
    public static Rect[] Layout(double w,double h,int n,int stil,double rahmen){
        return new Aufteilung(w,h,n,new Szene{Stil=stil,Rahmen=(int)rahmen}).Fotos;
    }
    public static Rect AusschnittBild(BitmapSource b,Rect r,Ausschnitt a,bool ganz){
        double x=r.Width/b.PixelWidth,y=r.Height/b.PixelHeight,z=(ganz?Math.Min(x,y):Math.Max(x,y))*a.Zoom;
        double w=b.PixelWidth*z,h=b.PixelHeight*z;
        return new Rect(r.X+(r.Width-w)*(w<=r.Width?.5:a.X),r.Y+(r.Height-h)*(h<=r.Height?.5:a.Y),w,h);
    }
    readonly Rect feld;
    readonly Brush grund;
    readonly Blick[] kamera;
    internal string Kameraname{
        get{
            if(!bewegt||collage!=null)return "";
            var blick=kamera.FirstOrDefault(b=>b!=null);
            return blick==null?"Still":Filmstil.Kameras[Galerie.Max(blick.Bewegung.Typ,0,6)];
        }
    }
    readonly bool bewegt;
    readonly Inhalt leitmotiv;
    double zeit,uebergang,ausklang;
    double[] feldzeit;
    int effekt;
    Tafel vorher;
    BitmapSource[] masken;
    public Tafel(Ansicht v,double w,double h,bool anim,double dauer,Tafel vorgaenger=null){
        Inhalt=v;Width=w;Height=h;feld=new Rect(0,0,w,h);bewegt=anim;
        var s=v.S;
        grund=s.Stil==1?new SolidColorBrush(Galerie.Ton(s.Rahmenfarbe)):s.Stil>=2?Brushes.FloralWhite:Brushes.Black;
        plan=new Aufteilung(w,h,v.Fotos.Length,s,v.Originale);
        if(v.Fotos.Length>0)leitmotiv=v.Infos[0]??(s.Stil>=2?Analyse.Pruefen(v.Originale[0],false):null);
        kamera=new Blick[v.Fotos.Length];
        if(anim&&s.Animation>0&&v.Fotos.Length>0)CollageStart(vorgaenger);
        else if(anim){
            var o=s.Vorlage==null?new Optionen():s.Vorlage.Kopie<Optionen>(s.Profil);
            o.Modus=5;o.Einpassen=s.Ganz?1:0;o.Bewegung=true;o.Tempo=s.Tempo;o.Zoom=s.Zoom;o.Schwenk=s.Schwenk;
            o.Film.Gesichter=s.Gesichter;o.Film.Motive=s.Motive;
            var rng=new Random(v.Fotos.Length==0?0:(v.Originale[0].Name??"").GetHashCode());
            for(int i=0;i<kamera.Length;i++){
                int typ=s.Bilder[i].Kamera;
                if(typ==0||typ<0&&!s.Bewegung)continue;
                if(typ<0)typ=s.Kamera;
                Foto foto=v.Originale[i];
                var fahrt=new Fahrt(o,rng,foto,0);
                if(!o.Regisseur.Aktiv)fahrt.D=null;
                if(typ>0)fahrt.Typ=typ-1;
                kamera[i]=new Blick(foto,Rahmen[i],o,fahrt);
            }
        }
        MusterStart();
        RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.Linear);
    }
    internal int WechselVon(Tafel quelle,double dauer,int index,int letzter,bool szene=false){
        var s=Inhalt.S;
        if(fortsetzung||quelle==null||Inhalt.Fotos.Length==0)return letzter;
        bool getrennt=szene&&s.Szenenwechsel>=0;
        effekt=getrennt?s.Szenenwechsel:s.Wechsel;
        int zehntel=getrennt?s.Szeneneffektzeit:s.Effektzeit;
        if(collage==null&&!szene&&s.Bilder.Take(Rahmen.Length).Any(a=>a.Uebergang>=0)){
            feldzeit=new double[Rahmen.Length];
            for(int i=0;i<feldzeit.Length;i++){
                var a=s.Bilder[i];
                if(a.Uebergang<=0)continue;
                double zeitfeld=a.Zehntel>0?a.Zehntel*.1:1.5;
                feldzeit[i]=dauer>0?Math.Min(zeitfeld,dauer*.82):zeitfeld;
            }
            ausklang=feldzeit.Max();
        }
        if(effekt==0&&ausklang==0)return letzter;
        quelle.vorher=null;quelle.masken=null;vorher=quelle;
        var stil=s.Vorlage==null?new Filmstil():s.Vorlage.Film;
        if(effekt==9)effekt=3+stil.Effekt(letzter-3,new Random(index*379+(Inhalt.Originale[0].Name??"").GetHashCode()));
        if(effekt==18){
            var kino=s.Vorlage==null?new Kinoprogramm():s.Vorlage.Kino09.Kopie();
            kino.Uebergang=8;effekt=10+Filmregie09.Auswaehlen(quelle.Inhalt.Originale.FirstOrDefault(),Inhalt.Originale[0],kino,index);
        }
        if(effekt==11)masken=Filmregie09.LumaMasken(Inhalt.Originale[0]);
        uebergang=effekt==0?0:zehntel>0?.1*zehntel:effekt==1?.82:effekt==2?1.55:effekt>=10?2.6:.1*stil.Zeiten[effekt-3];
        if(dauer>0)uebergang=Math.Min(uebergang,dauer*.82);
        ausklang=Math.Max(ausklang,uebergang);
        return effekt;
    }
    public bool Laeuft{get{return vorher!=null||collage!=null||bewegt&&(Inhalt.S.Dynamisch||kamera.Any(k=>k!=null));}}
    public void Zeit(double t){
        zeit=t;
        if(collage!=null)collage.Zeit(t);
        else if(bewegt&&Inhalt.S.Dynamisch)plan.Zeit(t);
        if(t>=ausklang){vorher=null;masken=null;}
        InvalidateVisual();
    }
    internal Rect Bildort(int i,Rect r){
        var s=Inhalt.S;var crop=s.Bilder[i];
        var basis=AusschnittBild(Inhalt.Fotos[i],r,crop,s.Ganz);
        var blick=kamera[i];if(blick==null)return basis;
        var dest=blick.Sichtbar(zeit,r);
        // Individuelle Ausschnitte behalten ihre Vergrößerung und ihren gewählten Schwerpunkt.
        if(crop.Zoom!=1||crop.X!=.5||crop.Y!=.5){
            double w=dest.Width*crop.Zoom,h=dest.Height*crop.Zoom;
            double x=(dest.X+dest.Width*.5-r.X-r.Width*.5)*.24;
            double y=(dest.Y+dest.Height*.5-r.Y-r.Height*.5)*.24;
            dest=new Rect(r.X+(w<=r.Width?(r.Width-w)*.5:K((r.Width-w)*crop.X+x,r.Width-w,0)),
                r.Y+(h<=r.Height?(r.Height-h)*.5:K((r.Height-h)*crop.Y+y,r.Height-h,0)),w,h);
        }
        return Blick.Mix(basis,dest,Blick.Weich(zeit/1.6));
    }
    internal double UhrBewertung(Rect ort){
        double wert=0;
        for(int i=0;i<Rahmen.Length;i++){
            var r=Rahmen[i];
            var teil=Rect.Intersect(ort,r);
            if(teil.IsEmpty)continue;
            if(!r.Contains(ort))wert+=1;
            var info=Inhalt.Infos[i];
            if(info==null)continue;
            var bild=collage==null?Bildort(i,r):r;
            if(!info.Rahmen.IsEmpty){
                var f=info.Rahmen;
                var gesicht=new Rect(bild.X+f.X*bild.Width,bild.Y+f.Y*bild.Height,f.Width*bild.Width,f.Height*bild.Height);
                if(teil.IntersectsWith(gesicht))wert+=20;
            }
            if(teil.Contains(bild.X+info.X*bild.Width,bild.Y+info.Y*bild.Height))wert+=3;
        }
        return wert;
    }
    // Ein kleines Abbild der aktuellen Collage genügt für die Platzwahl.
    // Es wird nur beim Positionswechsel erstellt.
    internal byte[] UhrVorschau(int w,int h){
        var v=new DrawingVisual();
        using(var dc=v.RenderOpen()){
            dc.PushTransform(new ScaleTransform(w/Width,h/Height));
            SzeneZeichnen(dc);
            dc.Pop();
        }
        var b=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        b.Render(v);
        var p=new byte[w*h*4];
        b.CopyPixels(p,w*4,0);
        return p;
    }
    void SzeneZeichnen(DrawingContext d,double p=1){
        d.DrawRectangle(grund,null,feld);
        if(collage!=null){
            collage.Zeichnen(d);
            if(!Schmuck.IsEmpty)Farbe(d);
            return;
        }
        if(!Schmuck.IsEmpty)Farbe(d);
        for(int i=0;i<Rahmen.Length;i++){
            Rect r=Rahmen[i];bool gast=Gast!=null&&i==Ziel;
            var b=gast?Gast:Inhalt.Fotos[i];var info=Inhalt.Infos[i];
            double zoom=0;
            if(p<1&&(effekt==5||effekt==8)){
                double x=(r.X+r.Width*.5)/Width-.5,y=(r.Y+r.Height*.5)/Height-.5;
                if(effekt==5){
                    double wellen=Blick.Weich((p-.33*Math.Sqrt(x*x+y*y))/.76);
                    zoom=.19*Math.Pow(Math.Sin(Math.PI*wellen),2);
                    d.PushOpacity(wellen);
                }else{
                    double weg=1-Blick.Weich((p-.12*(i%3))/.76);
                    if(Math.Abs(x)>=Math.Abs(y))r.Offset((x<0?-1:1)*weg*Width*.48,0);
                    else r.Offset(0,Math.Sign(y)*weg*Height*.48);
                }
            }
            d.PushClip(new RectangleGeometry(r));
            var dest=gast?AusschnittBild(b,r,new Ausschnitt(),Inhalt.S.Ganz):Bildort(i,r);
            if(!Inhalt.S.Ganz&&info!=null&&info.Weich!=null&&(dest.Width<r.Width||dest.Height<r.Height)){
                d.PushOpacity(.62);d.DrawImage(info.Weich,AusschnittBild(b,r,new Ausschnitt(),false));d.Pop();
            }
            if(zoom>0)dest.Inflate(dest.Width*zoom*.5,dest.Height*zoom*.5);
            d.DrawImage(b,dest);
            if(p<1&&effekt==6&&info!=null&&info.Weich!=null){
                d.PushOpacity(1-Blick.Weich(p));d.DrawImage(info.Weich,dest);d.Pop();
            }
            if(i==Ziel){r.Inflate(-3,-3);d.DrawRectangle(null,new Pen(Brushes.Aquamarine,6),r);}
            d.Pop();
            if(effekt==5&&p<1)d.Pop();
        }
    }
    void Einzelwechsel(DrawingContext d){
        // Der Rahmen bleibt fest. Auch bei einer anderen Aufteilung wird nur innerhalb des neuen Felds gezeichnet.
        for(int i=0;i<Rahmen.Length;i++){
            int art=Inhalt.S.Bilder[i].Uebergang;
            if(art<0)continue;
            Rect r=Rahmen[i];
            double p=feldzeit[i]==0?1:Blick.Weich(zeit/feldzeit[i]);
            d.PushClip(new RectangleGeometry(r));
            d.DrawRectangle(grund,null,r);
            if(p<1&&i<vorher.Rahmen.Length){
                var alt=vorher.Inhalt;
                d.DrawImage(alt.Fotos[i],AusschnittBild(alt.Fotos[i],r,alt.S.Bilder[i],alt.S.Ganz));
            }
            if(art==2)d.PushTransform(new TranslateTransform(r.Width*(1-p),0));
            if(art==3)d.PushClip(new RectangleGeometry(new Rect(r.X,r.Y,r.Width*p,r.Height)));
            if(art==4)d.PushTransform(new ScaleTransform(1.25-.25*p,1.25-.25*p,r.X+r.Width/2,r.Y+r.Height/2));
            if(art==1||art==4)d.PushOpacity(p);
            d.DrawRectangle(grund,null,r);
            d.DrawImage(Inhalt.Fotos[i],Bildort(i,r));
            if(art==1||art==4)d.Pop();
            if(art>=2)d.Pop();
            d.Pop();
        }
    }
    protected override void OnRender(DrawingContext d){
        if(vorher==null||zeit>=uebergang)SzeneZeichnen(d);
        else Ueberblenden(d);
        if(vorher!=null&&feldzeit!=null)Einzelwechsel(d);
    }
    void Ueberblenden(DrawingContext d){
        double p=Blick.Weich(zeit/uebergang);
        if(effekt==4)d.PushTransform(new TranslateTransform(-p*Width,0));
        if(effekt==7)d.PushTransform(new ScaleTransform(1+.24*p,1+.24*p,Width*.5,Height*.5));
        vorher.SzeneZeichnen(d);
        if(effekt==4||effekt==7)d.Pop();
        if(effekt>=10){
            Filmregie09.Einblenden(d,feld,effekt-10,p,vorher.leitmotiv,leitmotiv,masken,
                ()=>SzeneZeichnen(d),()=>Bildort(0,feld));
            return;
        }
        if(effekt==3||effekt==7){
            double z=effekt==3?.88+.12*p:1+.12*(1-p);
            d.PushTransform(new ScaleTransform(z,z,Width*.5,Height*.5));
        }else if(effekt==4)d.PushTransform(new TranslateTransform((1-p)*Width,0));
        if(effekt!=4)d.PushOpacity(p);
        SzeneZeichnen(d,p);
        if(effekt!=4)d.Pop();
        if(effekt==3||effekt==4||effekt==7)d.Pop();
    }
 }
 internal class Auflage:FrameworkElement {
    public Szene S;public Rect Uhr=Rect.Empty,Text=Rect.Empty,Schmuck=Rect.Empty;
    const double Intervall=60, Dauer=1.5;
    Point von,nach;
    double beginn,anteil;
    internal void UhrStart(){
        von=nach=new Point(S.UhrX,S.UhrY);
        beginn=0;
    }
    internal bool UhrWechsel(double zeit,Tafel tafel){
        if(!S.UhrAutomatisch||S.Uhr==0||Uhr.IsEmpty)return false;
        if(zeit>=beginn+Intervall){
            beginn=Math.Floor(zeit/Intervall)*Intervall;
            von=nach;
            nach=Uhrplatz(tafel);
        }
        if(beginn==0||von==nach)return false;
        if(zeit-beginn<Dauer){
            anteil=Blick.Weich((zeit-beginn)/Dauer);
        }else{
            von=nach;
            anteil=1;
        }
        InvalidateVisual();
        return von!=nach;
    }
    Point Uhrplatz(Tafel tafel){
        var flaeche=Bereich(true);
        double dx=flaeche.Width-Uhr.Width,dy=flaeche.Height-Uhr.Height;
        if(Math.Max(dx,dy)<1)return von;
        const int w=128,h=96;
        byte[] p=tafel.UhrVorschau(w,h);
        double best=Double.PositiveInfinity;
        Point ziel=von;
        foreach(double x in new[]{.05,.5,.95})foreach(double y in new[]{.05,.5,.95}){
            double abstand=new Vector((x-von.X)*dx,(y-von.Y)*dy).Length;
            if(abstand<.25*Math.Max(dx,dy))continue;
            var ort=new Rect(flaeche.X+x*dx,flaeche.Y+y*dy,Uhr.Width,Uhr.Height);
            double wert=Text.IntersectsWith(ort)?30:0;
            if(Schmuck.IsEmpty)wert+=tafel.UhrBewertung(ort);
            // Je ruhiger und kontrastreicher der Hintergrund, desto besser.
            int l=(int)(ort.Left*w/ActualWidth),r=Math.Min(w,(int)Math.Ceiling(ort.Right*w/ActualWidth));
            int o=(int)(ort.Top*h/ActualHeight),u=Math.Min(h,(int)Math.Ceiling(ort.Bottom*h/ActualHeight));
            double summe=0,quadrate=0;
            for(int j=o;j<u;j++)for(int i=l;i<r;i++){
                int k=4*(j*w+i);
                double helligkeit=(p[k]*.11+p[k+1]*.59+p[k+2]*.30)/255;
                summe+=helligkeit;quadrate+=helligkeit*helligkeit;
            }
            int n=(r-l)*(u-o);
            double mittel=summe/n;
            wert+=6*(quadrate/n-mittel*mittel)+(HellerGrund&&!Schmuck.IsEmpty?1-mittel:mittel);
            wert-=.1*abstand/Math.Max(dx,dy);
            if(wert<best){best=wert;ziel=new Point(x,y);}
        }
        return ziel;
    }
    public Foto Foto;
    public bool HellerGrund=true;
    static readonly CultureInfo De=CultureInfo.GetCultureInfo("de-AT");
    static readonly Brush Dunkel=new SolidColorBrush(Color.FromRgb(24,30,36));
    static FormattedText Schrift(string t,double size,Brush farbe,FontFamily familie,bool duenn){
        return new FormattedText(t,De,FlowDirection.LeftToRight,
            new Typeface(familie,FontStyles.Normal,duenn?FontWeights.Light:FontWeights.Normal,FontStretches.Normal),size,farbe,1);
    }
    static void Malen(DrawingContext d,FormattedText t,Point p,bool dunkel){
        if(!dunkel){
            var schatten=t.BuildGeometry(new Point(p.X,p.Y+1.6));
            d.DrawGeometry(new SolidColorBrush(Color.FromArgb(110,0,0,0)),new Pen(new SolidColorBrush(Color.FromArgb(56,0,0,0)),2),schatten);
        }
        d.DrawText(t,p);
    }
    internal Rect Bereich(bool uhr){
        var r=uhr&&!Schmuck.IsEmpty?Schmuck:new Rect(0,0,ActualWidth,ActualHeight);
        double pad=Math.Min(r.Width,r.Height)*(uhr&&!Schmuck.IsEmpty?.06:.022);
        r.Inflate(-pad,-pad);return r;
    }
    internal void Zeichnen(DrawingContext d,DateTime now){
        Uhr=Text=Rect.Empty;if(S==null||ActualWidth<1||ActualHeight<1)return;
        double w=ActualWidth,h=ActualHeight,unit=Math.Min(h,w);
        if(S.Uhr>0){
            bool analog=S.Uhr>1,hell=!Schmuck.IsEmpty&&HellerGrund;
            var sicher=Bereich(true);
            var farbe=hell?Dunkel:Brushes.White;
            var schrift=new FontFamily("Segoe UI");
            double dia=unit*S.UhrGroesse/100;
            var u=Schrift(now.ToString("HH:mm"),dia*.81,farbe,schrift,true);
            var dat=Schrift(now.ToString("dddd, d. MMMM",De),Math.Max(unit*.023,dia*.172),farbe,schrift,false);
            double wh=analog?dia:u.Width,hh=analog?dia:u.Height*.88;
            double bw=Math.Max(wh,S.Datum?dat.Width:0),bh=hh+(S.Datum?dat.Height+unit*.011:0);
            double mass=Math.Min(1,Math.Min(sicher.Width/bw,(!Schmuck.IsEmpty?.50:1)*sicher.Height/bh));
            var start=new Point(S.UhrX,S.UhrY);
            bool wechsel=S.UhrAutomatisch&&beginn>0&&von!=nach;
            if(wechsel){
                d.PushOpacity(1-anteil);
                UhrMalen(d,now,von,sicher,mass,bw,bh,dia,u,dat,hell);
                d.Pop();
                d.PushOpacity(anteil);
            }
            UhrMalen(d,now,S.UhrAutomatisch&&beginn>0?nach:start,sicher,mass,bw,bh,dia,u,dat,hell);
            if(wechsel)d.Pop();
        }
        if(!String.IsNullOrWhiteSpace(S.Text)){
            var r=Bereich(false);
            var text=SchriftEbene.Ersetzen(S.Text,Foto,now);
            if(String.IsNullOrWhiteSpace(text))return;
            var t=Schrift(text,unit*S.TextGroesse/100,Brushes.White,SchriftEbene.Familie(S.Schriftart),false);
            t.MaxTextWidth=r.Width;t.MaxTextHeight=h*.65;t.Trimming=TextTrimming.CharacterEllipsis;
            double ww=Math.Min(r.Width,t.Width);
            var p=new Point(r.X+S.TextX*(r.Width-ww),r.Y+S.TextY*(r.Height-t.Height));
            Text=new Rect(p,new Size(ww,t.Height));
            bool hell=HellerGrund&&Schmuck.Contains(Text);
            if(!string.IsNullOrEmpty(S.Textfarbe))t.SetForegroundBrush(new SolidColorBrush(Galerie.Ton(S.Textfarbe)));
            else if(hell)t.SetForegroundBrush(Dunkel);
            Malen(d,t,p,hell);
        }
    }
    void UhrMalen(DrawingContext d,DateTime now,Point ort,Rect sicher,double mass,double bw,double bh,double dia,FormattedText u,FormattedText dat,bool hell){
            double x=sicher.X+ort.X*(sicher.Width-bw*mass),y=sicher.Y+ort.Y*(sicher.Height-bh*mass);
            Uhr=new Rect(x,y,bw*mass,bh*mass);
            d.PushTransform(new MatrixTransform(mass,0,0,mass,x,y));
            if(S.Uhr>1){
                d.PushTransform(new TranslateTransform((bw-dia)*.5,0));
                Analog094.Draw(d,S.Uhr-1,dia,now,S.Sekunde,S.Gleitend,true);d.Pop();
            }else Malen(d,u,new Point((bw-u.Width)*.5,-dia*.1),hell);
            if(S.Datum){
                // Auf dunklen Formen am unteren Rand bleibt das Datum kontrastreich.
                if(hell&&Uhr.Bottom>Schmuck.Top+.68*Schmuck.Height){
                    var pill=new Rect((bw-dat.Width)*.5-dia*.05,bh-dat.Height,dat.Width+dia*.1,dat.Height);
                    d.DrawRoundedRectangle(new SolidColorBrush(Color.FromArgb(212,255,255,250)),null,pill,dia*.04,dia*.04);
                }
                Malen(d,dat,new Point((bw-dat.Width)*.5,bh-dat.Height),hell);
            }
            d.Pop();
    }
    protected override void OnRender(DrawingContext d){Zeichnen(d,DateTime.Now);}
 }
 internal class Buehne:Viewbox {
    public readonly Grid Feld;
    public readonly Auflage Oben;
    public Tafel Jetzt;
    public Ansicht Bild {get{return Jetzt==null?null:Jetzt.Inhalt;}}
    readonly DispatcherTimer tick=new DispatcherTimer(DispatcherPriority.Background);
    readonly Stopwatch spielzeit=new Stopwatch();
    // Die Bildfolge startet bei jedem Foto neu. Die Uhr hat ihren eigenen Takt.
    readonly Stopwatch uhrzeit=new Stopwatch();
    bool uhrblende;
    internal double VorschauVorlauf;
    internal double Musterlauf{get{return spielzeit.Elapsed.TotalSeconds+(Jetzt==null?0:Jetzt.MusterOffset);}}
    int index,voriger=-1;
    long sekunde;
    public double W,H;
    public Buehne(double ratio){
        Stretch=Stretch.Uniform;
        H=ratio<1?1280/ratio:720; W=H*ratio;
        Feld=new Grid{Width=W,Height=H,ClipToBounds=true,Background=Brushes.Black};
        Oben=new Auflage{IsHitTestVisible=false};Feld.Children.Add(Oben);Child=Feld;
        tick.Tick+=delegate{
            double t=spielzeit.Elapsed.TotalSeconds+VorschauVorlauf;
            if(spielzeit.IsRunning&&Jetzt!=null&&(Jetzt.Laeuft||Jetzt.MusterAktiv(t)))Jetzt.Zeit(t);
            uhrblende=uhrzeit.IsRunning&&Oben.UhrWechsel(uhrzeit.Elapsed.TotalSeconds,Jetzt);
            if(Jetzt!=null&&Jetzt.HellerGrund!=Oben.HellerGrund){
                Oben.HellerGrund=Jetzt.HellerGrund;Oben.InvalidateVisual();
            }
            long jetzt=DateTime.Now.Ticks/TimeSpan.TicksPerSecond;
            if(Oben.S!=null&&(Gleitet||sekunde!=jetzt)){
                if(Gleitet||Oben.S.Uhr>1||sekunde/60!=jetzt/60)Oben.InvalidateVisual();
                sekunde=jetzt;
            }
            Takt();
        };
        Loaded+=delegate{Uhrzeit();}; Unloaded+=delegate{tick.Stop();};
    }
    bool Gleitet{get{return Oben.S!=null&&Oben.S.Uhr>1&&Oben.S.Sekunde&&Oben.S.Gleitend;}}
    void Takt(){
        bool bewegt=spielzeit.IsRunning&&Jetzt!=null&&(Jetzt.Laeuft||Jetzt.MusterAktiv(spielzeit.Elapsed.TotalSeconds));
        bool muster=spielzeit.IsRunning&&Jetzt!=null&&Jetzt.Lebt;
        if(!bewegt&&!Gleitet&&!muster&&(Oben.S==null||Oben.S.Uhr==0&&!Oben.S.Text.Contains("{"))){tick.Stop();return;}
        var zeit=TimeSpan.FromMilliseconds(bewegt||Gleitet||uhrblende?33:muster||uhrzeit.IsRunning?100:Math.Max(12,1001-DateTime.Now.Millisecond));
        if(tick.Interval!=zeit)tick.Interval=zeit;
        if(!tick.IsEnabled)tick.Start();
    }
    public void Uhrzeit(){tick.Stop();if(IsLoaded)Takt();}
    public void Standbild(){spielzeit.Stop();uhrzeit.Stop();Uhrzeit();}
    void UhrEinstellen(Szene s,bool anim){
        if(!anim||!s.UhrAutomatisch||s.Uhr==0){
            uhrzeit.Reset();uhrblende=false;
        }
        if(!uhrzeit.IsRunning){
            Oben.UhrStart();
            if(anim&&s.UhrAutomatisch&&s.Uhr>0)uhrzeit.Start();
        }
    }
    internal void NeueAuflage(Szene s){
        // Die Uhr und die Schrift haben keine eigene Bildfolge.
        Jetzt.Inhalt.S=Oben.S=s;UhrEinstellen(s,true);Oben.InvalidateVisual();Uhrzeit();
    }
    public void Anzeige(Ansicht v,bool anim,bool weich,double sec,bool szenenwechsel=false,bool fotowechsel=true){
        var old=Jetzt;
        Jetzt=new Tafel(v,W,H,anim,sec,szenenwechsel?null:old);Oben.S=v.S;Oben.Foto=v.Originale.FirstOrDefault();Oben.Schmuck=Jetzt.Schmuck;
        UhrEinstellen(v.S,anim);
        // Bei kurzen Fotointervallen läuft die Musteruhr über den Bildwechsel hinweg.
        if(weich&&old!=null&&!szenenwechsel)Jetzt.MusterVon(old,spielzeit.Elapsed.TotalSeconds,fotowechsel);
        Oben.HellerGrund=Jetzt.HellerGrund;
        if(weich)voriger=Jetzt.WechselVon(old,sec,++index,voriger,szenenwechsel);
        if(old!=null)Feld.Children.Remove(old);
        Feld.Children.Insert(0,Jetzt);Oben.InvalidateVisual();spielzeit.Restart();
        if(VorschauVorlauf>0)Jetzt.Zeit(VorschauVorlauf);
        Uhrzeit();
    }
    public void Stop(){tick.Stop();spielzeit.Stop();uhrzeit.Reset();uhrblende=false;Feld.Children.Clear();Feld.Children.Add(Oben);Jetzt=null;Oben.S=null;Oben.Foto=null;}
    public int Hit(Point pt){return Jetzt==null?-1:Array.FindIndex(Jetzt.Rahmen,r=>r.Contains(pt));}
 }
}
