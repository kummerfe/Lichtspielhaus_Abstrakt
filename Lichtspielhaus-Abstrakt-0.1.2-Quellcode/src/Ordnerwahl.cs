using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Forms=System.Windows.Forms;

namespace Lichtspielhaus {
 internal partial class Einstellungen {
    TextBox Eingabe {get{return F<TextBox>("Pfad");}}
    string bearbeitet, offline;
    bool prueft, geschlossen;
    int auftrag;
    readonly DispatcherTimer frist=new DispatcherTimer{Interval=TimeSpan.FromSeconds(4)};

    // Normalize ordinary drive paths and UNC shares without performing any network I/O.
    internal static string Normal(string eingabe){
        string s=(eingabe??"").Trim();
        if(s.Length>=2 && s[0]=='"' && s[s.Length-1]=='"')s=s.Substring(1,s.Length-2);
        s=Environment.ExpandEnvironmentVariables(s).Replace('/','\\');
        bool netz=s.StartsWith(@"\\",StringComparison.Ordinal);
        bool laufwerk=s.Length>=3 && s[1]==':' && s[2]=='\\' &&
            ((s[0]>='A'&&s[0]<='Z')||(s[0]>='a'&&s[0]<='z'));
        if(!laufwerk&&!netz)throw new FormatException("Bitte einen vollständigen Ordnerpfad eingeben.");
        if(netz){
            var teile=s.Substring(2).Split('\\');
            if(teile.Length<2||String.IsNullOrWhiteSpace(teile[0])||String.IsNullOrWhiteSpace(teile[1])||
                teile[0]=="."||teile[0]==".."||teile[1]=="."||teile[1]=="..")
                throw new FormatException(@"Freigabe ergänzen, z. B. \\NAS\Bilder.");
        }
        if(s.Substring(2).IndexOfAny(new[]{'*','?',':','<','>','"','|'})>=0 || s.Any(c=>c<32))
            throw new FormatException("Der Pfad enthält ein ungültiges Zeichen.");
        try {
            string p=Path.GetFullPath(s).TrimEnd('\\');
            return p.Length==2?p+"\\":p;
        }catch{throw new FormatException("Bitte Schreibweise und Länge des Pfads prüfen.");}
    }
    void Status(string meldung,bool warnung=false){
        var info=F<TextBlock>("Status");info.Text=meldung;info.ToolTip=meldung;OrdnerHinweis092();
        if(warnung)info.Foreground=Farbe(Haken("Dunkel")?"#FFB694":"#A13C15");
        else Theme091(info,TextBlock.ForegroundProperty,"Detail");
    }
    void Felder(){
        bool leer=String.IsNullOrWhiteSpace(Eingabe.Text);
        F<TextBlock>("Beispiel").Visibility=leer?Visibility.Visible:Visibility.Collapsed;
        var add=F<Button>("Hinzufuegen");
        add.Content=offline!=null?"Trotzdem":bearbeitet!=null?"Übernehmen":"Hinzufügen";
        add.IsEnabled=!prueft&&!leer;
        F<Button>("Entfernen").IsEnabled=F<Button>("Aendern").IsEnabled=ordner.SelectedIndex>=0&&!prueft;
        F<Button>("Speichern").IsEnabled=F<Button>("Testen").IsEnabled=F<Button>("Durchsuchen").IsEnabled=!prueft;
    }
    void Abbrechen(){
        auftrag++;frist.Stop();prueft=false;bearbeitet=null;offline=null;
        Eingabe.Clear();Felder();Status("Pfad einfügen und mit Enter bestätigen.");
    }
    void Bearbeiten(){
        if(prueft||ordner.SelectedIndex<0)return;
        bearbeitet=(string)ordner.SelectedItem;
        Eingabe.Text=bearbeitet;Eingabe.Focus();Eingabe.SelectAll();Felder();
        Status("Enter übernimmt den neuen Pfad. Esc bricht die Änderung ab.");
    }
    void Entfernen(){
        if(prueft||ordner.SelectedIndex<0)return;
        string alt=(string)ordner.SelectedItem;
        if(alt==bearbeitet)Abbrechen();
        ordner.Items.Remove(alt);Felder();Aenderung();Status("Ordner aus der Liste entfernt.");
    }
    void Eintragen(string p,Action danach,bool ohnePruefung){
        string vorhanden=ordner.Items.Cast<string>().FirstOrDefault(old=>
            String.Equals(old.TrimEnd('\\'),p.TrimEnd('\\'),StringComparison.OrdinalIgnoreCase));
        if(vorhanden!=null && bearbeitet!=null && vorhanden!=bearbeitet){
            Status("Dieser Ordner ist schon enthalten. Esc bricht die Änderung ab.",true);return;
        }
        bool neu=vorhanden==null;
        if(neu){
            if(bearbeitet!=null)ordner.Items[ordner.Items.IndexOf(bearbeitet)]=p;
            else ordner.Items.Add(p);
        }
        Abbrechen();ordner.SelectedItem=vorhanden??p;ordner.ScrollIntoView(ordner.SelectedItem);
        Status(ohnePruefung?"Pfad übernommen. Der Ordner ist derzeit nicht erreichbar.":
            neu?"Ordner übernommen. Mit „Speichern“ dauerhaft sichern.":"Dieser Ordner ist bereits in der Liste.",ohnePruefung);
        if(neu)Aenderung();
        if(danach!=null)danach();
    }
    void NichtErreichbar(){
        if(!prueft)return;
        auftrag++;frist.Stop();prueft=false;offline=Normal(Eingabe.Text);Felder();
        Status("Nicht erreichbar. Pfad prüfen oder „Trotzdem“ wählen.",true);
    }
    void Uebernehmen(Action danach){
        if(prueft)return;
        if(String.IsNullOrWhiteSpace(Eingabe.Text)){
            if(bearbeitet!=null){Status("Pfad eingeben oder mit Esc abbrechen.",true);Eingabe.Focus();return;}
            if(danach!=null)danach();return;
        }
        string p;
        try{p=Normal(Eingabe.Text);}
        catch(FormatException ex){Status(ex.Message,true);Eingabe.Focus();return;}
        if(offline==p){
            if(danach!=null){Status("Zum Übernehmen zuerst „Trotzdem“ wählen.",true);return;}
            Eintragen(p,null,true);return;
        }
        int id=++auftrag;prueft=true;Felder();Status("Ordner wird geprüft …");frist.Start();
        var dispatcher=fenster.Dispatcher;
        ThreadPool.QueueUserWorkItem(delegate{
            bool erreichbar=false,verzeichnis=false;
            try{
                var a=File.GetAttributes(p);erreichbar=true;verzeichnis=(a&FileAttributes.Directory)!=0;
            }catch{}
            if(dispatcher.HasShutdownStarted)return;
            dispatcher.BeginInvoke(new Action(delegate{
                if(geschlossen||id!=auftrag)return;
                if(!erreichbar){NichtErreichbar();return;}
                frist.Stop();prueft=false;Felder();
                if(!verzeichnis){Status("Das ist eine Datei. Wähle bitte den Ordner aus.",true);return;}
                Eintragen(p,danach,false);
            }));
        });
    }
    void OrdnerEinrichten(){
        frist.Tick+=delegate{NichtErreichbar();};
        fenster.Closed+=delegate{geschlossen=true;frist.Stop();};
        Eingabe.TextChanged+=delegate{
            auftrag++;frist.Stop();prueft=false;offline=null;Felder();
            Status(bearbeitet==null?"Pfad einfügen und mit Enter bestätigen.":"Enter übernimmt den neuen Pfad. Esc bricht die Änderung ab.");
        };
        fenster.PreviewKeyDown+=delegate(object s,KeyEventArgs e){
            if(e.Key==Key.Escape&&!Einblendung091&&(Eingabe.Text.Length>0||bearbeitet!=null)){
                e.Handled=true;Abbrechen();return;
            }
            if(e.Key==Key.Enter && Eingabe.IsKeyboardFocusWithin){
                e.Handled=true;Uebernehmen(null);
            }
        };
        ordner.SelectionChanged+=delegate{Felder();};
        ordner.MouseDoubleClick+=delegate{Bearbeiten();};
        ordner.PreviewKeyDown+=delegate(object s,KeyEventArgs e){
            if(e.Key==Key.F2){Bearbeiten();e.Handled=true;}
            else if(e.Key==Key.Delete){Entfernen();e.Handled=true;}
        };
        var bereich=F<Border>("Ordnerbereich");
        bereich.PreviewDragOver+=delegate(object s,DragEventArgs e){
            if(!e.Data.GetDataPresent(DataFormats.FileDrop))return;
            e.Effects=DragDropEffects.Copy;e.Handled=true;
        };
        bereich.PreviewDrop+=delegate(object s,DragEventArgs e){
            if(!e.Data.GetDataPresent(DataFormats.FileDrop))return;
            e.Handled=true;var dirs=e.Data.GetData(DataFormats.FileDrop) as string[];
            if(dirs==null||dirs.Length!=1){Status("Bitte jeweils einen Ordner hierherziehen.",true);return;}
            Eingabe.Text=dirs[0];Uebernehmen(null);
        };
        F<Button>("Aendern").Click+=delegate{Bearbeiten();};
        F<Button>("Entfernen").Click+=delegate{Entfernen();};
        F<Button>("Hinzufuegen").Click+=delegate{Uebernehmen(null);};
        F<Button>("Durchsuchen").Click+=delegate{
            using(var dlg=new Forms.FolderBrowserDialog{Description="Fotoordner für Lichtspielhaus auswählen",ShowNewFolderButton=false}){
                if(bearbeitet!=null)dlg.SelectedPath=bearbeitet;
                if(dlg.ShowDialog(new Besitzer(fenster))==Forms.DialogResult.OK){
                    Eingabe.Text=dlg.SelectedPath;Uebernehmen(null);
                }
            }
        };
        Felder();
    }
 }
}
