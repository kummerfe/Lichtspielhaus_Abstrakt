using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Xml.Serialization;
using Microsoft.Win32;

namespace Lichtspielhaus {
 internal partial class Einstellungen {
    readonly string profilpfad094;
    string quelle094="",vergleich094;
    static readonly XmlSerializer stilXml094=new XmlSerializer(typeof(Stil));

    // The existing controls switch to "Individuell" on an edit. Remember the
    // selected source and compare only presentation data, after UI normalization.
    static string Inhalt094(Stil stil){
        var s=stil.Kopie<Stil>("");
        s.Beschreibung="";
        using(var text=new StringWriter()){stilXml094.Serialize(text,s);return text.ToString();}
    }
    void Profilbasis094(){
        quelle094=Aktiv;vergleich094=Inhalt094(Werte());
    }
    bool Belegt094(string name){
        return String.Equals(name,"Individuell",StringComparison.OrdinalIgnoreCase)||
            vorlagen.Concat(eigene).Any(p=>String.Equals(p.Name,name,StringComparison.OrdinalIgnoreCase));
    }
    void Verweise094(string alt,string neu){
        foreach(var m in schirme.Liste)if(m.Profil==alt)m.Profil=neu;
        if(quelle094==alt)quelle094=neu;
        Auswahl(Aktiv==alt?neu:Aktiv,neu);
        if(kompakt)KurzLaden092();
        MonitorZeigen();Protokoll();
    }
    bool Speichern094(){
        var o=Werte();
        bool geaendert=vergleich094!=Inhalt094(o);
        var original=eigene.FirstOrDefault(p=>p.Name==quelle094);
        if(geaendert){
            var dialog=new Profilfenster094(fenster,quelle094,original!=null,false,eigene,Belegt094);
            if(dialog.ShowDialog()!=true)return false;
            o.Name=dialog.Ergebnis;
            o.Beschreibung=original==null?"":original.Beschreibung;
            var neu=o.Kopie<Stil>(o.Name);
            if(original!=null&&neu.Name==original.Name)o.Eigene[eigene.IndexOf(original)]=neu;
            else o.Eigene.Add(neu);
        }else if(o.Name=="")o.Name=quelle094;
        // Only commit the proposed profile to the UI after the files were saved.
        Profilablage094.Speichern(profilpfad094,o);
        if(geaendert||o.Name!=Aktiv){
            eigene=o.Eigene;
            Auswahl(o.Name,o.Name);Profilbasis094();
            if(kompakt)KurzLaden092();
            if(Reiter==14)MonitorZeigen();
        }
        Protokoll();Nachricht("Änderungen gespeichert.");
        return true;
    }
    void Umbenennen094(){
        int i=Liste.SelectedIndex;if(i<0)return;
        string alt=eigene[i].Name;
        var dialog=new Profilfenster094(fenster,alt,false,true,eigene,Belegt094);
        if(dialog.ShowDialog()!=true||dialog.Ergebnis==alt)return;
        Protokoll();eigene[i].Name=dialog.Ergebnis;Verweise094(alt,dialog.Ergebnis);
        Nachricht("Profil umbenannt. Mit „Speichern“ übernimmst du die Änderung.");
    }
    void Exportziel094(string datei){
        string ziel=Path.GetFullPath(datei);
        if(ziel.Equals(Path.GetFullPath(profilpfad094),StringComparison.OrdinalIgnoreCase)||
            ziel.StartsWith(Path.GetFullPath(Profilablage094.Ordner(profilpfad094))+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
            throw new IOException("Bitte wähle für den Export einen Ort außerhalb der lokalen Profilablage.");
    }
    void Export094(bool zip,bool markiert){
        if(zip&&eigene.Count==0||markiert&&Liste.SelectedIndex<0||!zip&&!markiert&&!PlanOK())return;
        try{
            Stil s=zip?null:markiert?eigene[Liste.SelectedIndex]:Werte().Kopie<Stil>(Aktiv==""?"Mein Stil":Aktiv);
            var dialog=new SaveFileDialog{
                Title=zip?"Alle eigenen Profile sichern":"Profil mit Texten und ohne Fotoordner exportieren",
                Filter=zip?"ZIP-Archiv (*.zip)|*.zip":"Lichtspielhaus-Profil (*.xml)|*.xml",
                FileName=zip?"Lichtspielhaus-Profile-"+DateTime.Now.ToString("yyyy-MM-dd")+".zip":s.Name+".xml"};
            if(dialog.ShowDialog(fenster)!=true)return;
            Exportziel094(dialog.FileName);
            if(zip)Profilablage094.Zip(dialog.FileName,eigene);
            else Profilablage094.Export(dialog.FileName,s);
            Nachricht(zip?"Alle eigenen Profile als ZIP gesichert.":"„"+s.Name+"“ als XML exportiert.");
        }catch(Exception e){Nachricht("Export fehlgeschlagen. "+e.Message);}
    }
    internal void Import094(string datei){
        var liste=Profilablage094.Import(datei);
        if(liste.Count==0)throw new InvalidDataException("Keine Profile gefunden.");
        // Reserve free names in the whole archive before numbering duplicates.
        var reserviert=eigene.Concat(liste).ToList();
        var namen=new HashSet<string>(eigene.Concat(vorlagen).Select(s=>s.Name),StringComparer.OrdinalIgnoreCase);
        namen.Add("Individuell");
        int konflikte=0;
        foreach(var s in liste){
            string n=(s.Name??"").Trim();
            if(Profilablage094.Namensfehler(n)!=null)n="Import";
            if(!namen.Add(n)){
                n=Profilablage094.Vorschlag(n,reserviert);namen.Add(n);konflikte++;
            }
            s.Name=n;
        }
        Protokoll();
        eigene.AddRange(liste);
        string name=liste[0].Name;
        if(liste.Count==1&&!String.Equals(Path.GetExtension(datei),".zip",StringComparison.OrdinalIgnoreCase)){
            Auswahl(name,name);Anzeigen(liste[0]);Profilbasis094();Aenderung();
            Nachricht("„"+name+"“ geladen. Mit „Speichern“ behalten.");
        }else{
            Auswahl(Aktiv,name);
            Nachricht(liste.Count+" Profile geladen. "+(konflikte>0?konflikte+" Namen angepasst. ":"")+"Mit „Speichern“ behalten.");
        }
        if(kompakt)KurzLaden092();
        Liste.ScrollIntoView(name);Protokoll();
    }
    void Profilwerkzeuge094(){
        AktionAn("Verwalten094",delegate{Ansicht092(false);F<RadioButton>("Tab2").IsChecked=true;Liste.Focus();});
        AktionAn("Umbenennen094",Umbenennen094);
        AktionAn("Einzel094",delegate{Export094(false,true);});
        AktionAn("Export",delegate{Export094(false,false);});
        AktionAn("Zip094",delegate{Export094(true,false);});
        AktionAn("Ordner094",delegate{
            try{
                var ordner=Directory.CreateDirectory(Profilablage094.Ordner(profilpfad094));
                Process.Start(new ProcessStartInfo(ordner.FullName){UseShellExecute=true});
            }catch(Exception e){Nachricht("Ordner konnte nicht geöffnet werden. "+e.Message);}
        });
        AktionAn("Import",delegate{
            var dlg=new OpenFileDialog{Title="Profil oder ZIP-Sicherung importieren",
                Filter="Lichtspielhaus (*.xml, *.zip)|*.xml;*.zip|Profil (*.xml)|*.xml|Sicherung (*.zip)|*.zip"};
            if(dlg.ShowDialog(fenster)!=true)return;
            try{Import094(dlg.FileName);}
            catch(Exception e){Nachricht("Import fehlgeschlagen. "+e.Message);}
        });
    }
 }

 internal sealed class Profilfenster094:Window {
    internal string Ergebnis;
    internal Profilfenster094(Window owner,string basis,bool aktualisierbar,bool umbenennen,
                               List<Stil> eigene,Func<string,bool> belegt){
        Title=umbenennen?"Profil umbenennen":"Profil speichern";Icon=owner.Icon;
        Owner=owner;WindowStartupLocation=WindowStartupLocation.CenterOwner;
        Resources.MergedDictionaries.Add(owner.Resources);
        FontFamily=owner.FontFamily;FontSize=14;ShowInTaskbar=false;
        SetResourceReference(BackgroundProperty,"LSBase");SetResourceReference(ForegroundProperty,"LSInk");
        Width=Math.Min(456,SystemParameters.WorkArea.Width-12);
        ResizeMode=ResizeMode.NoResize;SizeToContent=SizeToContent.Height;UseLayoutRounding=true;
        var panel=new StackPanel{Margin=new Thickness(23,18,23,20)};
        var inhalt=new Border{Child=panel};inhalt.SetResourceReference(Border.BackgroundProperty,"LSBase");Content=inhalt;
        panel.Children.Add(new TextBlock{Text=Title,FontWeight=FontWeights.SemiBold,FontSize=21});
        var hinweis=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,7,0,13)};
        hinweis.SetResourceReference(TextBlock.ForegroundProperty,"LSDetail");
        hinweis.Text=umbenennen?"Die Monitorzuordnungen bleiben erhalten.":
            aktualisierbar?"Beim Aktualisieren von „"+basis+"“ liegt die vorige Version im Profilordner unter „Sicherungen“.":
            String.IsNullOrEmpty(basis)?"Gib deinen Einstellungen einen Namen.":"Die Vorlage „"+basis+"“ bleibt unverändert.";
        panel.Children.Add(hinweis);
        var kopie=new CheckBox{Name="Kopie094",Content="Als Kopie speichern",Margin=new Thickness(0,0,0,12)};
        if(aktualisierbar)panel.Children.Add(kopie);
        var name=new StackPanel();panel.Children.Add(name);
        name.Children.Add(new TextBlock{Text="Profilname",FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,0,0,5)});
        var feld=new TextBox{Name="Name094",Height=36,MaxLength=40,
            Text=umbenennen?basis:Profilablage094.Vorschlag(basis,eigene)};
        AutomationProperties.SetName(feld,"Profilname");name.Children.Add(feld);
        var fehler=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,6,0,0)};
        fehler.SetResourceReference(TextBlock.ForegroundProperty,"LSNote");name.Children.Add(fehler);
        var vorschlag=new Button{Name="Vorschlag094",HorizontalAlignment=HorizontalAlignment.Left,
            Padding=new Thickness(8,5,8,5),Margin=new Thickness(0,6,0,0)};
        name.Children.Add(vorschlag);
        var reihe=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,20,0,0)};
        panel.Children.Add(reihe);
        reihe.Children.Add(new Button{Name="Abbrechen094",Content="Abbrechen",IsCancel=true,Margin=new Thickness(0,0,8,0)});
        var ok=new Button{Name="Anlegen094",IsDefault=true,Foreground=Brushes.White,
            BorderThickness=new Thickness(),Background=new SolidColorBrush(Color.FromRgb(0,109,100))};
        reihe.Children.Add(ok);
        Func<bool> update=()=>aktualisierbar&&kopie.IsChecked!=true;
        Action pruefen=delegate{
            bool direkt=update();
            name.Visibility=direkt?Visibility.Collapsed:Visibility.Visible;
            ok.Content=umbenennen?"Umbenennen":direkt?"Aktualisieren":aktualisierbar?"Kopie speichern":"Speichern";
            string n=feld.Text.Trim();
            string grund=Profilablage094.Namensfehler(n);
            bool doppelt=grund==null&&belegt(n)&&!(umbenennen&&n==basis);
            ok.IsEnabled=direkt||(!doppelt&&grund==null&&(!umbenennen||n!=basis));
            fehler.Text=doppelt?"Dieser Name ist bereits vergeben.":grund??"";
            fehler.Visibility=fehler.Text==""?Visibility.Collapsed:Visibility.Visible;
            vorschlag.Visibility=doppelt?Visibility.Visible:Visibility.Collapsed;
            if(doppelt){
                vorschlag.Tag=Profilablage094.Vorschlag(n,eigene);
                vorschlag.Content=new TextBlock{Text="„"+vorschlag.Tag+"“ verwenden",TextWrapping=TextWrapping.Wrap};
            }
        };
        vorschlag.Click+=delegate{feld.Text=(string)vorschlag.Tag;feld.Focus();feld.SelectAll();};
        kopie.Click+=delegate{pruefen();if(!update()){feld.Focus();feld.SelectAll();}};
        feld.TextChanged+=delegate{pruefen();};
        ok.Click+=delegate{if(!ok.IsEnabled)return;Ergebnis=update()?basis:feld.Text.Trim();DialogResult=true;};
        Loaded+=delegate{if(update())ok.Focus();else{feld.Focus();feld.SelectAll();}};
        pruefen();
    }
 }
}
