using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;

namespace Lichtspielhaus {
 // Local index. Only labels, option names, help and profile descriptions are indexed.
 // User-entered paths and slide captions are deliberately left out.
 internal sealed class Treffer091 {
    internal readonly Ziel091 Ziel;
    internal readonly Stil Profil;
    internal readonly string Titel,Pfad,Option;
    readonly string name,kurz,lang,pfad;
    // Alternative names have the same weight as a title. This keeps individual
    // settings ahead of pages and help paragraphs that only mention a topic.
    static readonly Dictionary<string,string[]> synonyme=new Dictionary<string,string[]>{
        {"Zoom",new[]{"zoom","zoom speed","zoomstarke","zoom strength"}},
        {"Dubletten",new[]{"doppelte bilder","doppelte fotos","duplikate","duplicates","duplicate photos","duplicate images"}},
        {"Familie",new[]{"schrift","schriftart","schriftarten","font","fonts","typeface"}},
        {"Tiefe",new[]{"parallaxe","parallax","3d","depth","raumliche tiefe"}},
        {"Unscharf",new[]{"unscharf","weichzeichnung","blur"}},
        {"Gesichter",new[]{"gesicht","gesichtserkennung","face","faces","face detection"}},
        {"Einpassen",new[]{"zuschneiden","bildanpassung","crop","fit"}},
        {"Messen07",new[]{"ruckeln","lag","stutter","stuttering","benchmark"}},
        {"Verlauf",new[]{"wiederholung","repeat","repetition"}},
        {"Tempo",new[]{"geschwindigkeit","tempo","speed","motion speed"}},
        {"Ordner",new[]{"netzwerk","nas","network","folders","photo folders"}},
        {"Waagrecht",new[]{"uhr verschieben","move clock","clock position","uhr position"}},
        {"Senkrecht",new[]{"uhr verschieben","move clock","clock position","uhr position"}}
    };
    readonly string[] woerter;
    internal Treffer091(Ziel091 ziel,string titel,string pfadText,string aliase,string hilfetext,string option=null,Stil profil=null){
        Ziel=ziel;Profil=profil;Titel=titel;Pfad=pfadText;Option=option;
        name=Norm(titel);pfad=Norm(pfadText);kurz=Norm(aliase);lang=Norm(hilfetext);
        woerter=(name+" "+kurz+" "+pfad+" "+lang).Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries).Distinct().ToArray();
    }
    internal static string Norm(string wert){
        var b=new StringBuilder();bool trenn=false;
        string text=(wert??"").ToLowerInvariant().Replace("ß","ss");
        try{text=text.Normalize(NormalizationForm.FormD);}catch(ArgumentException){} // incomplete pasted Unicode
        foreach(char c in text){
            if(CharUnicodeInfo.GetUnicodeCategory(c)==UnicodeCategory.NonSpacingMark)continue;
            if(Char.IsLetterOrDigit(c)){
                if(trenn&&b.Length>0)b.Append(' ');
                trenn=false;b.Append(c);
            }else trenn=true;
        }
        return b.ToString();
    }
    // Bounded edit distance with adjacent transpositions. Rows are reused across comparisons.
    internal static bool Aehnlich(string a,string b,int grenze,int[,] d){
        int n=a.Length,m=b.Length;
        if(Math.Abs(n-m)>grenze||n<3||m<3||m>=d.GetLength(1))return false;
        for(int j=0;j<=m;j++)d[0,j]=j;
        for(int i=1;i<=n;i++){
            int min=d[i,0]=i;
            for(int j=1;j<=m;j++){
                int v=Math.Min(d[i-1,j]+1,Math.Min(d[i,j-1]+1,d[i-1,j-1]+(a[i-1]==b[j-1]?0:1)));
                if(i>1&&j>1&&a[i-1]==b[j-2]&&a[i-2]==b[j-1])v=Math.Min(v,d[i-2,j-2]+1);
                d[i,j]=v;min=Math.Min(v,min);
            }
            if(min>grenze)return false;
        }
        return d[n,m]<=grenze;
    }
    internal int Rang(string q,string[] begriffe,Dictionary<string,bool> fehler,int[,] matrix){
        string[] namen;
        if(Option==null&&Profil==null&&synonyme.TryGetValue(Ziel.Id,out namen)){
            if(namen.Contains(q))return 262;
            if(q.Length>=4&&namen.Any(n=>Aehnlich(q,n,q.Length>=8?2:1,matrix)))return 152;
        }
        int summe=name==q?200:name.StartsWith(q)?85:name.Contains(q)?65:kurz.Contains(q)?18:0;
        foreach(var wort in begriffe){
            if(name.Contains(wort)){summe+=70;continue;}
            if(kurz.Contains(wort)){summe+=42;continue;}
            if(pfad.Contains(wort)){summe+=34;continue;}
            if(lang.Contains(wort)){summe+=21;continue;}
            if(wort.Length<3)return 0;
            string ersatz=wort.Replace("ue","u").Replace("oe","o").Replace("ae","a");
            if(ersatz!=wort&&(name.Contains(ersatz)||kurz.Contains(ersatz)||pfad.Contains(ersatz)||lang.Contains(ersatz))){summe+=28;continue;}
            bool passt=false;
            foreach(string k in woerter){
                int max=wort.Length>=8?2:1;
                if(Math.Abs(wort.Length-k.Length)>max)continue;
                if(wort.Length==3&&(k.Length!=4||k[0]!=wort[0]||!name.Contains(k)&&!kurz.Contains(k)))continue;
                string cache=wort+" "+k;
                if(!fehler.TryGetValue(cache,out passt))fehler[cache]=passt=Aehnlich(wort,k,max,matrix);
                if(passt){summe+=name.Contains(k)?15:kurz.Contains(k)?9:5;break;}
            }
            if(!passt)return 0;
        }
        if(Profil!=null&&name==q)summe+=28;
        if(Option!=null&&name!=q)summe=Math.Max(1,summe-(Ziel.Id=="Familie"?55:9));
        if(Ziel.Menue)summe+=2;
        if(Ziel.Feld is Button&&summe<200)summe=Math.Max(1,summe-10);
        return summe;
    }
 }
 internal partial class Einstellungen {
    readonly List<Treffer091> index091=new List<Treffer091>();
    internal List<Treffer091> ergebnis091=new List<Treffer091>();
    readonly List<string> suchverlauf091=new List<string>();
    string verlaufDatei091;
    bool verlaufNeu091,schliesst091;
    int position091;
    readonly List<Button> trefferKnopf091=new List<Button>();
    StackPanel zeilen091;
    ScrollViewer liste091;
    Button mehr091;
    void Suchstart091(string datei){
        verlaufDatei091=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(datei??Optionen.Datei)),"Suchverlauf.txt");
        try{
            if(File.Exists(verlaufDatei091)&&new FileInfo(verlaufDatei091).Length<8192)
                suchverlauf091.AddRange(File.ReadLines(verlaufDatei091).Where(t=>t.Length<=96&&!String.IsNullOrWhiteSpace(t)).Distinct(StringComparer.CurrentCultureIgnoreCase).Take(8));
        }catch(IOException){}catch(UnauthorizedAccessException){}
        foreach(var z in ziele091.Values){
            if(z.Id=="KinoAn"||z.Id=="AktivierePro")continue;
            if(z.Seite!=15)index091.Add(Feldtreffer091(z));
            var cb=z.Feld as ComboBox;
            if(cb==null||z.Id=="Profil"||z.Id=="Eigenstil"||z.Id=="GewichtOrdner"||z.Id=="Format"||z.Id=="Bildschirm")continue;
            foreach(string w in cb.Items.OfType<string>().Distinct()){
                if(String.IsNullOrEmpty(w)||w=="Automatisch"||w=="Aus")continue;
                index091.Add(new Treffer091(z,w,z.Pfad+"  ›  "+z.Titel,"",Wahltext091(z,w),w));
            }
        }
        var box=Eing("Suche");
        box.GotKeyboardFocus+=delegate{if(box.Text.Length==0)VerlaufZeigen091();};
        box.PreviewMouseDown+=delegate{if(box.IsKeyboardFocused&&box.Text.Length==0)VerlaufZeigen091();};
    }
    bool VerlaufSichern091(){
        if(!verlaufNeu091)return true;
        try{
            File.WriteAllLines(verlaufDatei091,suchverlauf091);verlaufNeu091=false;return true;
        }catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
    }
    Treffer091 Feldtreffer091(Ziel091 z){
        var c=z.Feld as ContentControl;
        string original=c==null?"":c.Content as string;
        return new Treffer091(z,Titel091(z),z.Menue?"Menü":z.Pfad+"  ›  "+Titel091(z),
            z.Worte+" "+original+" "+AutomationProperties.GetName(z.Feld),z.Kurz+" "+z.Details);
    }
    IEnumerable<Treffer091> AktuelleTreffer091(){
        foreach(var t in index091)yield return t;
        foreach(var z in ziele091.Values.Where(x=>x.Seite==15))yield return Feldtreffer091(z);
        foreach(var s in vorlagen.Concat(eigene)){
            var text=Profilportraet.Fuer(s);
            yield return new Treffer091(ziele091["Profil"],s.Name,eigene.Contains(s)?"Profile  ›  Meine Profile":"Profile  ›  Vorlagen",
                "profil profile preset "+(eigene.Contains(s)?"eigenes own custom":"Vorlage"),
                text.Beschreibung+" "+text.Eignung+" "+String.Join(" ",Profilportraet.Effekte(s).Select(p=>p.Key+" "+p.Value)),null,s);
        }
    }
    internal List<Treffer091> Finden091(string eingabe){
        string q=Treffer091.Norm(eingabe);
        if(q.Length==0)return new List<Treffer091>();
        var begriffe=q.Split(' ').Distinct().ToArray();
        var fehler=new Dictionary<string,bool>();var matrix=new int[q.Length+1,q.Length+4];
        return AktuelleTreffer091().Select(t=>new{Treffer=t,Punkte=t.Rang(q,begriffe,fehler,matrix)})
            .Where(x=>x.Punkte>0).OrderByDescending(x=>x.Punkte).ThenBy(x=>x.Treffer.Titel.Length)
            .Select(x=>x.Treffer).ToList();
    }
    void Navigation091(){
        bool einfach=Haken("Einfach");
        for(int i=0;i<Seitenzahl;i++)
            F<RadioButton>("Tab"+i).Visibility=Sicht(!einfach||Basis091(i)||i==Reiter||ergebnis091.Any(t=>t.Ziel.Seite==i));
    }
    void Suchen(){
        if(schliesst091||platz091==null)return;
        string q=Eing("Suche").Text.Trim();F<TextBlock>("Suchhilfe").Visibility=Sicht(Eing("Suche").Text=="");
        ergebnis091=Finden091(q);Navigation091();position091=0;
        if(q==""){
            suche091.Visibility=Visibility.Collapsed;
            if(Eing("Suche").IsKeyboardFocused)VerlaufZeigen091();
            return;
        }
        HilfeZu091();
        var root=Suchfenster091(ergebnis091.Count==1?"Ein Treffer":ergebnis091.Count+" Treffer");
        var beschreibung=Text091(ergebnis091.Count==0?"Versuche einen anderen Begriff, etwa „Zoom“, „Ruckeln“ oder „Uhr verschieben“.":"↑ ↓   Auswählen       Enter   Öffnen       F1   Hilfe       Esc   Schließen",13,"Detail");
        beschreibung.Margin=new Thickness(0,6,0,10);root.Children.Add(beschreibung);
        zeilen091=new StackPanel();liste091=new ScrollViewer{MaxHeight=kompakt?460:557,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Content=zeilen091,Focusable=false};
        root.Children.Add(liste091);trefferKnopf091.Clear();mehr091=null;Mehr091();Markiere091(0);
    }
    StackPanel Suchfenster091(string titel){
        var p=new StackPanel();var kopf=new DockPanel();p.Children.Add(kopf);
        var zu=Symbol091("\uE8BB","Suche schließen",28);zu.Click+=delegate{Suchende091();};
        DockPanel.SetDock(zu,Dock.Right);kopf.Children.Add(zu);kopf.Children.Add(Text091(titel,18,"Ink",true));
        suche091.Child=p;suche091.Visibility=Visibility.Visible;return p;
    }
    void VerlaufZeigen091(){
        if(suchverlauf091.Count==0||schliesst091||offen091!=null)return;
        var p=Suchfenster091("Zuletzt gesucht");
        foreach(string text in suchverlauf091){
            var b=new Button{Content=Text091(text,14,"Ink"),Margin=new Thickness(0,6,0,0),Padding=new Thickness(8,5,8,5)};
            b.Click+=delegate{Eing("Suche").Text=text;Eing("Suche").Focus();Eing("Suche").SelectAll();};p.Children.Add(b);
        }
        var leer=new Button{Content="Suchverlauf leeren",HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,12,0,0),
            ToolTip="Mit „Speichern“ wird der Verlauf auch auf diesem PC geleert."};
        leer.Click+=delegate{suchverlauf091.Clear();verlaufNeu091=true;Suchende091();};p.Children.Add(leer);
    }
    void Mehr091(){
        if(mehr091!=null)zeilen091.Children.Remove(mehr091);
        int bis=Math.Min(trefferKnopf091.Count+14,ergebnis091.Count);
        for(int i=trefferKnopf091.Count;i<bis;i++){
            var treffer=ergebnis091[i];var z=treffer.Ziel;
            var row=new DockPanel{Margin=new Thickness(0,0,0,4)};
            string pfad=treffer.Pfad;
            if(z.Seite>=0&&!Basis091(z.Seite)&&Haken("Einfach"))pfad+="   ·   Erweitert";
            var b=Eintrag091(treffer.Titel,pfad,450);
            b.Click+=delegate{OeffneTreffer091(treffer,false);};trefferKnopf091.Add(b);
            var info=Symbol091("\uE946",treffer.Profil==null?"Öffnen und Hilfe anzeigen":"Profilkarte ansehen",35);
            info.Click+=delegate{OeffneTreffer091(treffer,true);};DockPanel.SetDock(info,Dock.Right);row.Children.Add(info);
            row.Children.Add(b);zeilen091.Children.Add(row);
        }
        if(bis<ergebnis091.Count){
            mehr091=new Button{Content="Weitere Treffer anzeigen",Margin=new Thickness(0,5,0,4)};
            mehr091.Click+=delegate{Mehr091();};zeilen091.Children.Add(mehr091);
        }
    }
    void Markiere091(int i){
        if(ergebnis091.Count==0)return;
        position091=Math.Max(0,Math.Min(i,ergebnis091.Count-1));
        if(position091>=trefferKnopf091.Count)Mehr091();
        for(int j=0;j<trefferKnopf091.Count;j++){
            Theme091(trefferKnopf091[j],Control.BackgroundProperty,j==position091?"Info":"Surface");
            Theme091(trefferKnopf091[j],Control.BorderBrushProperty,j==position091?"Accent":"Edge");
        }
        trefferKnopf091[position091].BringIntoView();
    }
    void Suchende091(){
        if(suche091==null)return;
        schliesst091=true;suche091.Child=null;suche091.Visibility=Visibility.Collapsed;
        Eing("Suche").Clear();ergebnis091.Clear();trefferKnopf091.Clear();
        zeilen091=null;liste091=null;mehr091=null;
        F<TextBlock>("Suchhilfe").Visibility=Visibility.Visible;schliesst091=false;Navigation091();
    }
    internal void OeffneTreffer091(Treffer091 t,bool hilfe){
        string q=Eing("Suche").Text.Trim();
        if(q.Length>0){
            suchverlauf091.RemoveAll(v=>String.Equals(v,q,StringComparison.CurrentCultureIgnoreCase));
            suchverlauf091.Insert(0,q);if(suchverlauf091.Count>8)suchverlauf091.RemoveAt(8);verlaufNeu091=true;
        }
        if(t.Profil!=null){Suchende091();ProfilkarteZeigen(t.Profil);return;}
        if(t.Ziel.Seite==8&&new[]{"Senkrecht","Waagrecht","Position"}.Contains(t.Ziel.Id)){
            var woerter=Treffer091.Norm(q).Split(' ');
            if(woerter.Contains("uhr")||woerter.Contains("clock"))F<RadioButton>("Teil0").IsChecked=true;
            else if(woerter.Contains("datum")||woerter.Contains("date"))F<RadioButton>("Teil1").IsChecked=true;
        }
        Springen091(t.Ziel,hilfe||t.Option!=null,t.Option);
    }
    void Tastatur091(object sender,KeyEventArgs e){
        var box=Eing("Suche");
        if(e.Key==Key.F&&Keyboard.Modifiers==ModifierKeys.Control){
            e.Handled=true;HilfeZu091();box.Focus();box.SelectAll();if(box.Text.Length==0)VerlaufZeigen091();return;
        }
        if(e.Key==Key.Escape&&Einblendung091){
            e.Handled=true;if(offen091!=null)HilfeZu091();else Suchende091();return;
        }
        if(box.IsKeyboardFocused){
            if(e.Key==Key.Enter||e.Key==Key.Down||e.Key==Key.Up||e.Key==Key.F1&&ergebnis091.Count>0){
                e.Handled=true;
                if(ergebnis091.Count==0)return;
                if(e.Key==Key.Enter||e.Key==Key.F1)OeffneTreffer091(ergebnis091[position091],e.Key==Key.F1);
                else Markiere091(position091+(e.Key==Key.Down?1:-1));return;
            }
        }
        if(e.Key!=Key.F1)return;
        e.Handled=true;
        if(offen091!=null){HilfeZu091();return;}
        var ziel=felder091.FirstOrDefault(p=>p.Key.IsKeyboardFocusWithin&&p.Key.IsVisible).Value;
        if(kompakt&&ziel==null)ziel=KurzZiel092();
        if(ziel==null)ziel=ziele091["Tab"+Reiter];
        string option=null;
        var cb=ziel.Feld as ComboBox;
        if(cb!=null&&cb.IsDropDownOpen){
            var item=Keyboard.FocusedElement as ComboBoxItem;
            if(item!=null)option=Convert.ToString(item.Content);
            cb.IsDropDownOpen=false;
        }
        HilfeAn091(ziel,option);
    }
 }
}
