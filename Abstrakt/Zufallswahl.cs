using System;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace Lichtspielhaus {
 internal partial class Editor {
    readonly Random wuerfel=new Random();
    // Eine frühere Gestaltung pro Szene bleibt beim Wechsel der Werkzeugseite erhalten.
    // Projektdateien und gespeicherte Profile enthalten keine Vorschauhistorie.
    readonly ConditionalWeakTable<Szene,Szene> letzteWahl=new ConditionalWeakTable<Szene,Szene>();
    internal Szene letzteAutomatik;

    void Zufallswahl(){
        Titel("Überrasche mich");
        var s=P.Szene;
        bool alles=(s.Sperren&Lotterie.Alle)==Lotterie.Alle;
        var los=Knopf("Neu würfeln","\uE8B1",()=>Variante(false),"Haupt");
        los.IsEnabled=!alles;Add(Ecke,los,0,1,0,5);
        Szene alt;
        var zurueck=Knopf("Vorherige Variante","\uE7A7",()=>Variante(true));
        zurueck.IsEnabled=letzteWahl.TryGetValue(s,out alt);
        Add(Ecke,zurueck,0,0,0,5);
        Add(Ecke,Knopf("Als Szene speichern","\uE734",()=>Liebling(false),"Spezial"));
        if(letzteAutomatik!=null)
            Add(Ecke,Knopf("Letzte Automatik sichern","\uE734",()=>Liebling(true),"Frei","Die letzte Variante aus der Wiedergabe als eigene Szene speichern"),0,5);
        Linie();
        Option("Immer wieder anders",s.ImmerAnders,an=>{P.Szene.ImmerAnders=an;Tools();});
        if(s.ImmerAnders){
            Label("Neue Variante nach");
            Zeitfelder("Zufallsintervall",s.Zufallszeit,n=>P.Szene.Zufallszeit=n);
            Notiz("Beim Abspielen wechselt die Gestaltung. Mit „Genau so!“ kannst du die sichtbare Variante sichern.");
        }
        Linie();
        Label("Was soll bleiben?");
        var auswahl=new UniformGrid{Columns=2};
        for(int i=0;i<Lotterie.Namen.Length;i++){
            int bit=1<<i;
            bool fest=(s.Sperren&bit)!=0;
            string name=Lotterie.Namen[i];
            var b=Knopf(name,fest?"\uE72E":"\uE785",()=>SperrenAendern(bit),fest?"Spezial":"",
                name+(fest?" freigeben":" vor Änderungen durch den Zufall schützen"));
            b.Padding=new Thickness(2,7,2,7);b.FontSize=13;
            b.HorizontalContentAlignment=HorizontalAlignment.Left;
            var inhalt=(StackPanel)b.Content;
            var symbol=(TextBlock)inhalt.Children[0];
            symbol.FontSize=14;symbol.Margin=new Thickness(6,0,5,0);
            AutomationProperties.SetName(b,"Sperre "+name);
            AutomationProperties.SetItemStatus(b,fest?"Gesperrt":"Frei");
            Add(auswahl,b,2,2,2,2);
        }
        Add(Ecke,auswahl);
        var gruppe=new UniformGrid{Rows=1};
        var anAlle=Knopf("Alles sperren","",()=>SperrenAendern(-1),"Frei");
        var ausAlle=Knopf("Alles entsperren","",()=>SperrenAendern(0),"Frei");
        anAlle.IsEnabled=!alles;ausAlle.IsEnabled=s.Sperren!=0;
        anAlle.Padding=ausAlle.Padding=new Thickness(2,7,2,7);
        anAlle.FontSize=ausAlle.FontSize=13;
        Add(gruppe,anAlle);Add(gruppe,ausAlle);Add(Ecke,gruppe,0,6);
        Notiz(alles?"Gib mindestens einen Bereich frei, damit sich die Gestaltung ändern kann.":"Geschlossene Schlösser schützen die Auswahl beim Würfeln und während der Wiedergabe.");
    }

    void SperrenAendern(int bit){
        if(block)return;
        Halt(false);
        var s=P.Szene;
        int neu=bit==-1?Lotterie.Alle:bit==0?0:s.Sperren^bit;
        if(s.Sperren==neu)return;
        Merken();s.Sperren=neu;Tools();Live();
    }

    void Variante(bool vorher){
        if(block||aktuell==null)return;
        Halt(false);
        var s=P.Szene;
        Szene neu;
        if(vorher){
            Szene alt;
            if(!letzteWahl.TryGetValue(s,out alt))return;
            neu=alt.Kopie();
            // Zuletzt gewählte Sperren und Zeitsteuerung bleiben beim Vergleich bestehen.
            neu.Name=s.Name;neu.Sperren=s.Sperren;neu.ImmerAnders=s.ImmerAnders;
            neu.Zufallszeit=s.Zufallszeit;neu.Dauer=s.Dauer;neu.Unbegrenzt=s.Unbegrenzt;neu.Fotozeit=s.Fotozeit;
        }else{
            if((s.Sperren&Lotterie.Alle)==Lotterie.Alle)return;
            neu=Lotterie.Los(s,bilder.Quelle.Fotos.Count,wuerfel);
        }
        VarianteLaden(neu,false);
    }
    void Liebling(bool automatisch){
        if(block||aktuell==null)return;
        bool lauf=!vorfuehren&&spiel!=null&&spiel.Aktiv&&stage.Bild!=null&&Lotterie.Aktiv(stage.Bild.S);
        Halt();
        var szene=automatisch||lauf?letzteAutomatik:P.Szene;
        if(szene==null)return;
        string name=NameDialog("Als Szene speichern",P.Vorschlag("Liebling"),false);
        if(name==null)return;
        var neu=szene.Kopie();
        // Der Favorit behält seine Gestaltung. Die ursprüngliche Szene würfelt weiter.
        neu.Name=name;neu.ImmerAnders=false;
        VarianteLaden(neu,true);
    }
    async void VarianteLaden(Szene neu,bool speichern){
        // Bilder zuerst laden. Bei einem Abbruch oder einer zwischenzeitlichen Änderung
        // bleiben Vorschau, aktives Projekt und Undo-Verlauf gemeinsam auf dem alten Stand.
        var original=P.Szene;
        int werkzeug=seite;
        var stand=alt.LastOrDefault();
        lesen.Cancel();lesen=new CancellationTokenSource();var token=lesen.Token;
        try{
            var v=await bilder.Folge(neu,true,aktuell,kante,token);
            if(token.IsCancellationRequested||weg||seite!=werkzeug||original!=P.Szene||stand!=alt.LastOrDefault())return;
            if(v.Fotos.Length==0){Info("Für diese Variante sind keine Fotos lesbar.");return;}
            Merken();voriges.Clear();
            if(speichern){P.Szenen.Add(v.S);P.Aktiv=P.Szenen.Count-1;}
            else{
                letzteWahl.Add(v.S,original.Kopie());
                P.Szenen[P.Aktiv]=v.S;
            }
            aktuell=v;NurAktive();NeuZeichnen();
            if(speichern){SzenenOeffnen();Speichere();}
            else{Tools();if(szeneLeiste)Streifen();}
        }catch(OperationCanceledException){}
    }
 }
}
