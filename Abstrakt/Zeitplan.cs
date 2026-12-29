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
    readonly double[] restLos;
    int aufrufe;
    internal int Index {get;private set;}
    internal double Beginn {get;private set;}
    internal double Ende {get;private set;}
    internal double Fototermin {get;private set;}
    internal double Lostermin {get;private set;}
    internal int Naechste {get{return (Index+1)%plan.Szenen.Count;}}
    internal bool Letzte {get{return probe?aufrufe>=6:!plan.Wiederholen&&Naechste==0;}}
    internal bool ErsteRunde {get{return aufrufe<plan.Szenen.Count;}}
    internal bool SzeneFaellig {get{return Ende<=Math.Min(Fototermin,Lostermin);}}
    internal bool FotoFaellig {get{return !SzeneFaellig&&Fototermin<=Lostermin+.01;}}
    internal bool LosFaellig {get{return !SzeneFaellig&&Lostermin<=Fototermin+.01;}}
    internal double Termin {get{return Math.Min(Ende,Math.Min(Fototermin,Lostermin));}}
    internal Zeitplan(Projekt p,bool test){
        plan=p;probe=test;Index=p.Aktiv;
        restLos=p.Szenen.Select(s=>!probe&&Lotterie.Aktiv(s)?(double)s.Zufallszeit:double.PositiveInfinity).ToArray();
    }
    internal void Eintritt(double jetzt){
        if(aufrufe>0){
            // Bei kurzen Szenen läuft der Rest des Zufallsintervalls in der nächsten Runde ab.
            if(!double.IsInfinity(Lostermin))restLos[Index]=Math.Max(0,Lostermin-Ende);
            Index=Naechste;
        }
        aufrufe++;Beginn=jetzt;
        var s=plan.Szenen[Index];
        Ende=probe?jetzt+20.0/6:s.Unbegrenzt?double.PositiveInfinity:jetzt+s.Dauer;
        Lostermin=jetzt+restLos[Index];
        Foto(jetzt,0);
    }
    internal void Los(double jetzt){Lostermin=jetzt+plan.Szenen[Index].Zufallszeit;}
    internal void Abgelaufen(){Fototermin=Lostermin=double.PositiveInfinity;}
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
    readonly Random zufall=new Random(Guid.NewGuid().GetHashCode());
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
        bool los=!eintritt&&Zeiten.LosFaellig, foto=eintritt||Zeiten.FotoFaellig;
        bool original=ziele[0].Jetzt!=null&&ziele[0].Jetzt.OriginalIntervall>0;
        if(eintritt)Zeiten.Eintritt(jetzt);
        else{
            if(los){
                Zeiten.Los(jetzt);
                // Nur der interne Wiedergabeplan merkt sich die neue Variante.
                plan.Szenen[Zeiten.Index]=v.S.Kopie();
            }
            if(foto||original&&!v.S.Originalablauf)Zeiten.Foto(jetzt,0);
        }
        bool szenenwechsel=eintritt&&plan.Szenen.Count>1;
        double dauer=Zeiten.Termin-jetzt;
        if(los&&!foto&&Lotterie.NurAuflage(v.S)){
            foreach(var b in ziele)b.NeueAuflage(v.S);
            v=ziele[0].Bild;
        }else foreach(var b in ziele)b.Anzeige(v,true,weich,dauer,szenenwechsel,foto);
        if(ziele[0].Jetzt.OriginalIntervall>0&&(foto||!original))
            Zeiten.Foto(Jetzt,Math.Max(.05,ziele[0].Jetzt.OriginalIntervall-ziele[0].VorschauVorlauf));
        if(Ausgabe!=null)Ausgabe(v,Zeiten.Index);
        if(Aktiv)Planen();
    }
    void Wecker(double sek){
        // WPF begrenzt Timer auf Int32 Millisekunden. Auch sehr lange Szenen bleiben möglich.
        timer.Interval=TimeSpan.FromMilliseconds(Math.Max(1,Math.Min(21600000,Math.Ceiling(sek*1000))));
        timer.Start();
    }
    async Task<Ansicht> OriginalMitLos(Tafel tafel,CancellationToken token){
        var v=await tafel.OriginalFolge(bilder,kante,token);
        token.ThrowIfCancellationRequested();
        v.S=Lotterie.Los(v.S,bilder.Quelle.Fotos.Count,zufall);
        return v;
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
            if(Zeiten.LosFaellig&&Zeiten.FotoFaellig&&tafel.OriginalIntervall>0&&Lotterie.NurAuflage(sz)){
                naechste=OriginalMitLos(tafel,lauf.Token);
            }else if(Zeiten.LosFaellig){
                var los=Lotterie.Los(tafel.Inhalt.S,bilder.Quelle.Fotos.Count,zufall);
                if(!Zeiten.FotoFaellig&&los.Anzahl==tafel.Inhalt.S.Anzahl){
                    // Eine neue Gestaltung allein bewegt den Fotozeiger nicht.
                    var v=tafel.Inhalt.Kopie();v.S=los;naechste=Task.FromResult(v);
                }else naechste=bilder.Folge(los,!Zeiten.FotoFaellig,tafel.Inhalt,kante,lauf.Token);
            }else naechste=!neu&&tafel.OriginalIntervall>0?tafel.OriginalFolge(bilder,kante,lauf.Token)
                :bilder.Folge(sz,neu&&Zeiten.ErsteRunde,tafel.Inhalt,kante,lauf.Token);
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
            if(!Zeiten.SzeneFaellig&&Jetzt>=Zeiten.Ende){Zeiten.Abgelaufen();Planen();return;}
            Zeige(v,Zeiten.SzeneFaellig,true);
        }catch(OperationCanceledException){}
    }
 }
}
