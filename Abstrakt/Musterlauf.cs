using System;
using System.Windows;
using System.Windows.Media;

namespace Lichtspielhaus {
 // Die lokale Bildzeit wird bei jedem Fotowechsel auf null gesetzt. Der Takt
 // der Zeichnung und deren Bewegungsphase laufen bis zur nächsten Szene weiter.
 internal partial class Tafel {
    internal double MusterOffset;
    int motiv,nummer=-1;
    Inhalt musterfoto;
    Farbsatz zielton;
    Farbsatz? startton;
    double letzteZeichnung=-1;
    int letzteMinute=-1;
    DrawingGroup muster,alt;
    Rect letzteTafel;
    double Blende{get{return Math.Min(1.15,.74*Inhalt.S.Musterzeit);}}
    int Nummer(double t){return Inhalt.S.MusterUhr?(int)((t+MusterOffset)/Inhalt.S.Musterzeit):0;}
    internal int MusterNummer{get{return Nummer(zeit);}}
    internal int Motiv{get{return Nachklang.Motiv(musterfoto,motiv,unchecked(Inhalt.S.Variante+MusterNummer));}}
    internal Farbsatz AktuelleFarben{get{return Farben(zeit,DateTime.Now.TimeOfDay.TotalHours);}}
    internal bool HellerGrund{get{return !Schmuck.IsEmpty&&Farbsatz.Grau(AktuelleFarben.Papier)>=140;}}
    internal void MusterStart(){
        if(Schmuck.IsEmpty)return;
        musterfoto=leitmotiv;
        motiv=Inhalt.S.Muster;
        zielton=Farbsatz.Bestimmen(Inhalt,Rahmen);
    }
    internal void MusterVon(Tafel quelle,double seitBild,bool fotowechsel=true){
        if(quelle==null||quelle.Schmuck.IsEmpty||Schmuck.IsEmpty)return;
        var s=Inhalt.S;
        MusterOffset=quelle.MusterOffset+seitBild;
        if(s.Farbwelt.Weich&&String.IsNullOrEmpty(s.Farbwelt.Fixiert)){
            var farbe=quelle.AktuelleFarben;
            if(!farbe.Equals(AktuelleFarben))startton=farbe;
        }
        // Beim reinen Farbwechsel behalten auch die Wolken, Gebäude und Wellen
        // ihren Ursprung. Hierfür genügt das kleine Analyseobjekt des Leitmotivs.
        if(fotowechsel&&s.Farbwelt.MusterBeimBild){
            motiv=quelle.Motiv%6+1;
        }else if(quelle.Inhalt.S.Muster==s.Muster&&quelle.Inhalt.S.Variante==s.Variante){
            musterfoto=quelle.musterfoto;motiv=quelle.motiv;
            if(quelle.Schmuck==Schmuck&&quelle.nummer==Nummer(0)){
                nummer=quelle.nummer;alt=quelle.alt;
            }
        }
    }
    Farbsatz Farben(double t,double stunde){
        var s=Inhalt.S;
        var farben=s.Farbwelt.Tageszeit&&String.IsNullOrEmpty(s.Farbwelt.Fixiert)?
            zielton.Tageszeit(stunde,s.Palette==3):zielton;
        return startton.HasValue?startton.Value.Bis(farben,Blick.Weich(t/1.35)):farben;
    }
    public bool Lebt{get{return !Schmuck.IsEmpty&&(Inhalt.S.Lebt||Inhalt.S.MusterUhr||Inhalt.S.Farbwelt.Tageszeit||startton.HasValue);}}
    internal bool MusterAktiv(double t){
        if(!Lebt)return false;
        return Inhalt.S.Lebt||startton.HasValue||alt!=null||Nummer(t)!=nummer||
            (Inhalt.S.Farbwelt.Tageszeit&&DateTime.Now.Minute!=letzteMinute);
    }
    void Farbe(DrawingContext d){
        var s=Inhalt.S;
        var welt=s.Farbwelt;
        double seit=zeit+MusterOffset;
        int n=Nummer(zeit);
        DateTime jetzt=welt.Tageszeit?DateTime.Now:DateTime.MinValue;
        // Für Kamera- und Übergangsframes statische Zeichnungen wiederverwenden.
        bool neu=n!=nummer;
        if(letzteTafel!=Schmuck)alt=null;
        else if(neu)alt=muster;
        if(muster==null||neu||letzteTafel!=Schmuck||letzteMinute!=jetzt.Minute||
            (s.Lebt||startton.HasValue)&&seit!=letzteZeichnung){
            if(zeit>=1.35)startton=null;
            nummer=n;letzteZeichnung=seit;letzteMinute=jetzt.Minute;letzteTafel=Schmuck;
            muster=new DrawingGroup();
            double stunde=welt.Tageszeit?jetzt.TimeOfDay.TotalHours:-1;
            double kraft=!s.Lebt?0:welt.Intensitaet==0?.23:welt.Intensitaet==1?.56:1;
            using(var dc=muster.Open())Nachklang.Zeichnen(dc,Schmuck,musterfoto,motiv,unchecked(s.Variante+n),
                Farben(zeit,stunde),seit*(.01*welt.Tempo),kraft,stunde);
            muster.Freeze();
        }
        double p=Blick.Weich((seit-n*(double)s.Musterzeit)/Blende);
        if(alt!=null&&p<1){
            d.DrawDrawing(alt);d.PushOpacity(p);d.DrawDrawing(muster);d.Pop();
        }else{d.DrawDrawing(muster);alt=null;}
    }
 }
}
