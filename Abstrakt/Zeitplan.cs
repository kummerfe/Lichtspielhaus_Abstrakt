using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows.Threading;
using System.Threading;
using System.Threading.Tasks;

namespace Lichtspielhaus {
 // Zeiten in Sekunden auf einer monotonen Uhr. Bei Gleichstand hat die neue Szene Vorrang.
 internal sealed class Zeitplan {
    readonly Projekt plan;
    readonly bool probe;
    int aufrufe;
    internal int Index {get;private set;}
    internal double Beginn {get;private set;}
    internal double Ende {get;private set;}
    internal double Fototermin {get;private set;}
    internal int Naechste {get{return (Index+1)%plan.Szenen.Count;}}
    internal bool Letzte {get{return probe?aufrufe>=6:!plan.Wiederholen&&Naechste==0;}}
    internal bool ErsteRunde {get{return aufrufe<plan.Szenen.Count;}}
    internal bool SzeneFaellig {get{return Ende<=Fototermin;}}
    internal double Termin {get{return Math.Min(Ende,Fototermin);}}
    internal Zeitplan(Projekt p,bool test){plan=p;probe=test;Index=p.Aktiv;}
    internal void Eintritt(double jetzt){
        if(aufrufe>0)Index=Naechste;
        aufrufe++;Beginn=jetzt;
        var s=plan.Szenen[Index];
        Ende=probe?jetzt+20.0/6:s.Unbegrenzt?double.PositiveInfinity:jetzt+s.Dauer;
        Foto(jetzt,0);
    }
    internal void Foto(double jetzt,double original){
        double takt=original>0?original:plan.Szenen[Index].Fotozeit;
        Fototermin=probe||takt<=0?double.PositiveInfinity:jetzt+takt;
    }
 }
 // Ein Vorladeauftrag pro Spiel, unabhängig von der Monitorzahl im synchronen Modus.
 internal sealed partial class Spiel {
    readonly DispatcherTimer timer=new DispatcherTimer(DispatcherPriority.Background);
    readonly int kante;
    readonly Bilder bilder;
    readonly List<Buehne> ziele;
    readonly Stopwatch uhr=new Stopwatch();
    CancellationTokenSource lauf=new CancellationTokenSource();
    Task<Ansicht> naechste;
    Projekt plan;
    bool probe;
    internal Zeitplan Zeiten {get;private set;}
    internal double Jetzt {get{return uhr.Elapsed.TotalSeconds;}}
    internal double Laufzeit {get{return Jetzt-Zeiten.Beginn;}}
    public Action<Ansicht,int> Ausgabe;
    public Action Fertig;
    public bool Aktiv {get;private set;}
    public Spiel(Bilder b,List<Buehne> l,int size){
        bilder=b;ziele=l;kante=size;
        timer.Tick+=delegate{Weiter();};
    }
    public void Stop(){
        Aktiv=false;timer.Stop();uhr.Stop();lauf.Cancel();naechste=null;
    }
    public void Start(Projekt p,Ansicht a,bool test){
        Stop();lauf=new CancellationTokenSource();plan=p.Kopie();Aktiv=true;probe=test;
        Zeiten=new Zeitplan(plan,test);uhr.Restart();
        Zeige(a,true,false);
    }
    void Zeige(Ansicht v,bool eintritt,bool weich){
        double jetzt=Jetzt;
        if(eintritt)Zeiten.Eintritt(jetzt);
        else Zeiten.Foto(jetzt,0);
        bool szenenwechsel=eintritt&&plan.Szenen.Count>1;
        double dauer=Zeiten.Termin-jetzt;
        foreach(var b in ziele)b.Anzeige(v,true,weich,dauer,szenenwechsel);
        if(ziele[0].Jetzt.OriginalIntervall>0)Zeiten.Foto(Jetzt,ziele[0].Jetzt.OriginalIntervall);
        if(Ausgabe!=null)Ausgabe(v,Zeiten.Index);
        if(Aktiv)Planen();
    }
    void Wecker(double sek){
        // WPF begrenzt Timer auf Int32 Millisekunden. Auch sehr lange Szenen bleiben möglich.
        timer.Interval=TimeSpan.FromMilliseconds(Math.Max(1,Math.Min(21600000,Math.Ceiling(sek*1000))));
        timer.Start();
    }
    void Planen(){
        if(double.IsInfinity(Zeiten.Termin))return;
        double rest=Zeiten.Termin-Jetzt;
        if(Zeiten.SzeneFaellig&&Zeiten.Letzte){Wecker(rest);return;}
        // Auf großen Bildschirmen erst kurz vor dem Wechsel einen zweiten Bildsatz vorhalten.
        if(naechste==null&&rest>2.05){Wecker(rest-2);return;}
        if(naechste==null){
            bool neu=Zeiten.SzeneFaellig;
            var sz=plan.Szenen[neu?Zeiten.Naechste:Zeiten.Index];
            var tafel=ziele[0].Jetzt;
            naechste=!neu&&tafel.OriginalIntervall>0?tafel.OriginalFolge(bilder,kante,lauf.Token)
                :bilder.Folge(sz,neu&&Zeiten.ErsteRunde,ziele[0].Bild,kante,lauf.Token);
        }
        Wecker(Zeiten.Termin-Jetzt);
    }
    async void Weiter(){
        timer.Stop();
        if(!Aktiv)return;
        if(Zeiten.Termin-Jetzt>.0005){Planen();return;}
        if(Zeiten.SzeneFaellig&&Zeiten.Letzte){
            Stop();
            if(!probe)foreach(var b in ziele)b.Standbild();
            if(Fertig!=null)Fertig();
            return;
        }
        var token=lauf.Token;
        try{
            if(naechste==null){Planen();timer.Stop();}
            var v=await naechste;
            if(token.IsCancellationRequested)return;
            naechste=null;
            // Ein langsames Laufwerk darf die Szene nicht um einen Fototakt verlängern.
            if(!Zeiten.SzeneFaellig&&Jetzt>=Zeiten.Ende){Zeiten.Foto(Jetzt,0);Planen();return;}
            Zeige(v,Zeiten.SzeneFaellig,true);
        }catch(OperationCanceledException){}
    }
 }
}
