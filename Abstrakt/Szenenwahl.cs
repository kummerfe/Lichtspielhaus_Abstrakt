using System;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace Lichtspielhaus {
 internal partial class Editor {
    // Die Auswahl folgt beim Sortieren den Szenen. Nur Undo-Kopien brauchen Indizes.
    readonly HashSet<Szene> markiert=new HashSet<Szene>();
    Szene anker;
    sealed class Wahlstand { internal int[] Auswahl; internal int Anker; }
    readonly ConditionalWeakTable<Projekt,Wahlstand> wahlverlauf=new ConditionalWeakTable<Projekt,Wahlstand>();
    void NurAktive(){
        markiert.Clear();anker=P.Szene;if(anker!=null)markiert.Add(anker);
    }
    void AuswahlPruefen(){
        if(!szeneLeiste||!markiert.Contains(P.Szene))NurAktive();
    }
    Projekt AuswahlKopie(){
        var k=P.Kopie();
        if(szeneLeiste&&markiert.Count>1&&markiert.Contains(P.Szene)){
            wahlverlauf.Add(k,new Wahlstand{
                Auswahl=Enumerable.Range(0,P.Szenen.Count).Where(i=>markiert.Contains(P.Szenen[i])).ToArray(),
                Anker=P.Szenen.IndexOf(anker)
            });
        }
        return k;
    }
    void AuswahlLaden(Projekt ziel){
        NurAktive();
        Wahlstand w;
        if(!szeneLeiste)return;
        if(wahlverlauf.TryGetValue(ziel,out w)){
            foreach(int i in w.Auswahl)markiert.Add(ziel.Szenen[i]);
            if(w.Anker>=0)anker=ziel.Szenen[w.Anker];
        }
        start=P.Aktiv/ProSeite*ProSeite;
    }
    static string Szenendauer(Szene s){
        if(s.Unbegrenzt)return "∞";
        int t=s.Dauer;
        if(t<60)return t+" s";
        return (t>=3600?t/3600+":":"")+(t/60%60).ToString("00")+":"+(t%60).ToString("00");
    }
    void SzenenOeffnen(){
        Halt();AuswahlPruefen();szeneLeiste=true;
        start=P.Aktiv/ProSeite*ProSeite;Seite(2);Streifen();
    }
    async void SzeneAnzeigen(int i){
        bool neu=P.Aktiv!=i||aktuell==null||aktuell.S!=P.Szenen[i];
        P.Aktiv=i;SzenenOeffnen();
        if(neu){voriges.Clear();await Aktiviere(true);if(!weg&&szeneLeiste)Streifen();}
    }
    internal void SzeneWaehlen(int i,ModifierKeys tasten){
        if(block||i<0||i>=P.Szenen.Count)return;
        Halt(false);AuswahlPruefen();
        bool strg=(tasten&ModifierKeys.Control)!=0;
        var szene=P.Szenen[i];
        if((tasten&ModifierKeys.Shift)!=0){
            int von=P.Szenen.IndexOf(anker);
            if(von<0)von=P.Aktiv;
            if(!strg)markiert.Clear();
            for(int j=Math.Min(von,i);j<=Math.Max(von,i);j++)markiert.Add(P.Szenen[j]);
        }else if(strg&&markiert.Contains(szene)&&markiert.Count>1){
            markiert.Remove(szene);
            i=i==P.Aktiv?P.Szenen.FindIndex(markiert.Contains):P.Aktiv;
            anker=P.Szenen[i];
        }else{
            if(!strg)markiert.Clear();
            markiert.Add(szene);anker=szene;
        }
        SzeneAnzeigen(i);
    }
    void AlleSzenen(){
        if(block)return;
        Halt(false);markiert.Clear();markiert.UnionWith(P.Szenen);anker=P.Szene;
        SzenenOeffnen();
    }
    internal bool SzenenTaste(Key taste,ModifierKeys tasten,bool wiederholt){
        if(P.Szene==null||anprobeProfil!=null||!szeneLeiste||kleinmodus||block||Keyboard.FocusedElement is TextBox)return false;
        if(tasten==ModifierKeys.Control&&taste==Key.A){if(!wiederholt)AlleSzenen();return true;}
        if(tasten==ModifierKeys.None&&taste==Key.Delete){if(!wiederholt)EntferneSzene();return true;}
        return false;
    }
    void Sortiere(int delta){
        if(block)return;
        Halt(false);AuswahlPruefen();
        var s=P.Szenen;var aktiv=P.Szene;
        bool geaendert=false;
        // Jede ausgewählte Gruppe rückt genau einen Platz vor oder zurück.
        for(int i=delta<0?1:s.Count-2;i>=0&&i<s.Count;i-=delta){
            if(!markiert.Contains(s[i])||markiert.Contains(s[i+delta]))continue;
            if(!geaendert){Merken();geaendert=true;}
            var tmp=s[i];s[i]=s[i+delta];s[i+delta]=tmp;
        }
        if(geaendert){P.Aktiv=s.IndexOf(aktiv);SzenenOeffnen();}
    }
    internal void SzenenZiehen(int von,int ziel){
        var s=P.Szenen;
        if(block||von<0||von>=s.Count||ziel<0||ziel>=s.Count||von==ziel)return;
        Halt(false);AuswahlPruefen();
        bool gruppe=markiert.Contains(s[von]);
        if(gruppe&&markiert.Contains(s[ziel]))return;
        var aktiv=gruppe?P.Szene:s[von];var nachbar=s[ziel];
        Merken();
        if(!gruppe){markiert.Clear();markiert.Add(aktiv);anker=aktiv;}
        var pack=s.Where(markiert.Contains).ToList();
        s.RemoveAll(markiert.Contains);
        s.InsertRange(s.IndexOf(nachbar)+(von<ziel?1:0),pack);
        SzeneAnzeigen(s.IndexOf(aktiv));
    }
    void Duplizieren(){
        if(block)return;
        Halt(false);AuswahlPruefen();Merken();
        var s=P.Szenen;int ziel=s.FindLastIndex(markiert.Contains)+1;
        var originale=s.Where(markiert.Contains).ToList();
        int aktiv=ziel+originale.IndexOf(P.Szene);
        markiert.Clear();
        foreach(var original in originale){
            var kopie=original.Kopie();
            string basis=original.Name.Substring(0,Math.Min(40,original.Name.Length));
            kopie.Name=P.Vorschlag(basis);s.Insert(ziel++,kopie);markiert.Add(kopie);
        }
        anker=s[aktiv];SzeneAnzeigen(aktiv);
    }
    void EntferneSzene(){
        if(block||P.Szene==null)return;
        Halt(false);AuswahlPruefen();Merken();
        int erste=P.Szenen.FindIndex(markiert.Contains);
        P.Szenen.RemoveAll(markiert.Contains);
        if(P.Szenen.Count==0){
            P.Aktiv=0;NurAktive();start=0;voriges.Clear();letzteAutomatik=null;
            Leer();Seite(0);Streifen();
            Info("Alle Szenen entfernt. Deine Fotos bleiben erhalten.   ·   Strg+Z zum Wiederherstellen",5500);
            return;
        }
        int i=Math.Min(erste,P.Szenen.Count-1);
        markiert.Clear();markiert.Add(P.Szenen[i]);anker=P.Szenen[i];
        SzeneAnzeigen(i);
    }
    void Zentrierknopf(){
        AuswahlPruefen();
        var b=Knopf(markiert.Count>1?"Uhren zentrieren ("+markiert.Count+")":"Uhr zentrieren","\uE81D",()=>{
            Halt(false);AuswahlPruefen();
            if(!markiert.Any(s=>s.UhrX!=.5||s.UhrY!=.5))return;
            Merken();foreach(var s in markiert)s.UhrX=s.UhrY=.5;
            NeuZeichnen();
        },"Frei","Die Uhr in ihrer Fläche mittig platzieren");
        Add(Ecke,b);
    }
    void SzenenWerkzeug(){
        AuswahlPruefen();Titel("Szenen");
        int n=markiert.Count;
        var kopf=new DockPanel();
        var alle=Knopf(n==P.Szenen.Count?"Nur aktive":"Alle","",()=>{
            if(n!=P.Szenen.Count)AlleSzenen();else SzeneWaehlen(P.Aktiv,ModifierKeys.None);
        },"Frei","Strg+A markiert alle Szenen");
        alle.IsEnabled=P.Szenen.Count>1;DockPanel.SetDock(alle,Dock.Right);Add(kopf,alle);
        var name=T(n==1?P.Szene.Name:n+" Szenen markiert",15,"Mint",true);
        name.TextWrapping=TextWrapping.NoWrap;name.TextTrimming=TextTrimming.CharacterEllipsis;name.ToolTip=P.Szene.Name;
        Add(kopf,name);Add(Ecke,kopf,0,0,0,4);
        var g=new UniformGrid{Columns=2};
        var neu=Knopf("Neue Szene","\uE710",()=>Kopie(true),"Spezial");
        var um=Knopf("Umbenennen","",Umbenennen);um.IsEnabled=n==1;
        var frueher=Knopf("Früher","\uE76B",()=>Sortiere(-1));
        var spaeter=Knopf("Später","\uE76C",()=>Sortiere(1));
        frueher.IsEnabled=P.Szenen.FindLastIndex(markiert.Contains)>=n;
        spaeter.IsEnabled=P.Szenen.FindIndex(markiert.Contains)<P.Szenen.Count-n;
        var kopie=Knopf("Duplizieren","\uE8C8",Duplizieren);
        var del=Knopf("Entfernen","\uE74D",EntferneSzene,"","Auswahl entfernen (Entf)");
        AutomationProperties.SetName(del,n==1?"Szene entfernen":"Szenen entfernen");del.IsEnabled=true;
        foreach(var b in new[]{neu,um,frueher,spaeter,kopie,del}){
            b.Padding=new Thickness(2,7,2,7);b.FontSize=13;Add(g,b,2,0,2,4);
        }
        Add(Ecke,g);Zentrierknopf();
        Notiz(n>1?"Zeit und Übergänge gelten für die Auswahl. Bei gemischten Werten siehst du die aktive Szene.":"Mit Strg einzeln markieren, mit Umschalt einen Bereich wählen. Zum Sortieren ziehen.");
        Linie();Zeit();
        Zeile("Fotostreifen einblenden","\uEB9F",()=>{szeneLeiste=false;NurAktive();start=0;Seite(0);Streifen();});
    }
    // Drei Felder bilden eine einzige Änderung. Bei ungültiger Eingabe gilt
    // bis zur Korrektur der letzte gültige Wert, auch bei Strg+S.
    void Zeitfelder(string titel,int wert,Action<int> setzen){
        var g=new UniformGrid{Rows=1};
        string[] namen={"Stunden","Minuten","Sekunden"};
        var felder=new TextBox[3];
        var hilfe=T("",12,"Text");hilfe.Visibility=Visibility.Collapsed;
        bool intern=false,gemerkt=false;
        Action format=delegate{
            intern=true;
            int[] teile={wert/3600,wert/60%60,wert%60};
            for(int i=0;i<3;i++)felder[i].Text=teile[i].ToString("00");
            intern=false;hilfe.Visibility=Visibility.Collapsed;
        };
        Action aendern=delegate{
            if(intern)return;
            int sek=0;
            for(int i=0;i<3;i++){
                int teil;
                if(!int.TryParse(felder[i].Text,out teil)||teil<0||teil>(i==0?999:59)){
                    hilfe.Text=namen[i]+" von 0 bis "+(i==0?"999":"59")+" eingeben.";
                    hilfe.Visibility=Visibility.Visible;return;
                }
                sek=sek*60+teil;
            }
            if(sek==0){hilfe.Text="Bitte mindestens 1 Sekunde eingeben.";hilfe.Visibility=Visibility.Visible;return;}
            hilfe.Visibility=Visibility.Collapsed;
            if(wert==sek||block)return;
            Halt(false);if(!gemerkt){Merken();gemerkt=true;}
            wert=sek;setzen(sek);Live();
        };
        for(int i=0;i<3;i++){
            var spalte=new StackPanel();
            var f=new TextBox{MaxLength=i==0?3:2,TextAlignment=TextAlignment.Center,ToolTip=titel+" · "+namen[i]};
            felder[i]=f;AutomationProperties.SetName(f,titel+" "+namen[i]);
            f.TextChanged+=delegate{aendern();};
            f.PreviewTextInput+=(o,e)=>e.Handled=e.Text.Any(c=>c<'0'||c>'9');
            f.GotKeyboardFocus+=delegate{f.SelectAll();};
            f.PreviewMouseLeftButtonDown+=(o,e)=>{if(!f.IsKeyboardFocusWithin){f.Focus();e.Handled=true;}};
            f.KeyDown+=(o,e)=>{if(e.Key==Key.Enter){f.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next));e.Handled=true;}};
            var label=T(namen[i],12,"Text");label.HorizontalAlignment=HorizontalAlignment.Center;
            Add(spalte,f);Add(spalte,label,0,3);Add(g,spalte,2,0,2);
        }
        format();
        g.LostKeyboardFocus+=(o,e)=>{
            var ziel=e.NewFocus as DependencyObject;
            if(ziel!=null&&g.IsAncestorOf(ziel))return;
            format();gemerkt=false;
        };
        Add(Ecke,g,0,0,0,5);Add(Ecke,hilfe);
    }
    void Zeit(){
        AuswahlPruefen();
        var s=P.Szene;var ziel=markiert.ToArray();
        Label("Szenendauer");
        Option("Unbegrenzt",s.Unbegrenzt,an=>{
            foreach(var z in ziel)z.Unbegrenzt=an;
            if(szeneLeiste)Streifen();Tools();
        });
        if(!s.Unbegrenzt)Zeitfelder("Szenendauer",s.Dauer,n=>{
            foreach(var z in ziel){z.Dauer=n;z.Unbegrenzt=false;}
            if(szeneLeiste)Streifen();
        });
        else Notiz("Die Wiedergabe bleibt in dieser Szene.");
        if(ziel.Any(z=>z.Originalablauf&&z.Animation>0))
            Notiz("Für Animationen mit Originalablauf gilt deren eigener Takt. Unter „Animationen“ kannst du ihn ausschalten.");
        Option("Alle Fotos wechseln",s.Fotozeit>0,an=>{
            foreach(var z in ziel)z.Fotozeit=an?(z.Fotozeit==0?8:z.Fotozeit):0;
            Tools();
        });
        if(s.Fotozeit>0)Zeitfelder("Fotoabstand",s.Fotozeit,n=>{foreach(var z in ziel)z.Fotozeit=n;});
        else Notiz(s.Unbegrenzt?"Die Fotos bleiben stehen.":"Die Fotos wechseln mit der Szene.");
        WechselWerkzeug(ziel,false);
        WechselWerkzeug(ziel,true);
        Linie();
        Option("Szenen wiederholen",P.Wiederholen,an=>{P.Wiederholen=an;Tools();});
        if(!P.Wiederholen)Notiz("Im Vollbild bleibt am Ende die letzte Ansicht stehen.");
    }
    void WechselWerkzeug(Szene[] ziel,bool szene){
        var s=P.Szene;
        var namen=szene?new[]{"Wie Fotoübergang"}.Concat(Uebergaenge).ToArray():Uebergaenge;
        int effekt=szene?s.Szenenwechsel:s.Wechsel;
        int dauer=szene?s.Szeneneffektzeit:s.Effektzeit;
        Liste(szene?"Szenenübergang":"Fotoübergang",namen,szene?effekt+1:effekt,n=>{
            foreach(var z in ziel){
                if(szene)z.Szenenwechsel=n-1;
                else{
                    z.Wechsel=n;
                    if(n==9&&z.Vorlage!=null)z.Vorlage.Film.Effekte=63;
                }
            }
        });
        if(effekt<=0)return;
        Action<int> setzen=n=>{foreach(var z in ziel){if(szene)z.Szeneneffektzeit=n;else z.Effektzeit=n;}};
        if(dauer>0)Regler("Übergangsdauer",dauer,1,80," s",setzen,.1);
        var b=Knopf(dauer==0?"Dauer anpassen":"Standarddauer","",()=>{
            Halt(false);Merken();setzen(dauer==0?15:0);Tools();Live();
        },"Frei");
        AutomationProperties.SetName(b,(szene?"Szenen":"Foto")+"übergang "+(dauer==0?"Dauer anpassen":"Standarddauer"));
        Add(Ecke,b);
    }
 }
}
