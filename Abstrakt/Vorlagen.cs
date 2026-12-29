using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Lichtspielhaus {
 internal partial class Editor {
    Ansicht anprobeProfil;
    Spiel vorlagenSpiel;
    bool anprobeMischen,ueberraschung;
    CancellationTokenSource anprobeLaden=new CancellationTokenSource();
    Button uebernehmen;
    TextBlock auswahlText;

    void AnprobeEnde(){
        anprobeLaden.Cancel();
        if(anprobeProfil==null)return;
        vorlagenSpiel.Stop();vorlagenSpiel=null;
        anprobeProfil=null;
        stage.VorschauVorlauf=0;stage.IsHitTestVisible=true;
        if(aktuell==null)Leer();
        else{NeuZeichnen();PlayStatus();}
    }

    Projekt Entwurf(Stil stil){
        var entwurf=new Projekt{Mischen=P.Mischen};
        entwurf.Szenen.Add(P.Szene==null?new Szene():P.Szene.Kopie());
        Profilbruecke.Anwenden(entwurf,stil);
        return entwurf;
    }

    void ProfileZeigen(){
        Titel("Vorlagen");
        try{
            if(profile==null){
                string klassik=String.Equals(Path.GetFullPath(pfad),Projekt.Pfad,StringComparison.OrdinalIgnoreCase)?
                    Optionen.Datei:Path.Combine(Path.GetDirectoryName(Path.GetFullPath(pfad)),"Klassik","Optionen.xml");
                profile=new Profilbruecke(pfad,klassik);
            }
        }catch(Exception e){Notiz("Die Profile konnten nicht geladen werden. "+e.Message);return;}
        var reiter=new UniformGrid{Rows=1};
        for(int i=0;i<2;i++){
            int n=i;
            var tab=Knopf(i==0?"Vorlagen":"Eigene","",()=>{
                AnprobeEnde();profilgruppe=n;profilwahl=null;Tools();
            },profilgruppe==i?"Spezial":"");
            Add(reiter,tab,1,0,1);
        }
        Add(Ecke,reiter,0,2,0,8);
        if(profile.Warnung!=null)Notiz(profile.Warnung);
        var gruppe=profilgruppe==0?profile.Vorlagen.Concat(profile.Klassik).ToList():profile.Eigene;
        if(profilgruppe==0){
            var los=Knopf("Überrasche mich","\uE8B1",Ueberraschen,"Spezial","Eine Vorlage für deine Fotos ausprobieren");
            los.MinHeight=52;Add(Ecke,los);
            if(ueberraschung&&anprobeProfil!=null)Add(Ecke,Knopf("Noch einmal","\uE72C",Ueberraschen),0,5);
            if(aktuell!=null)Zeile("Zufallseinstellungen","\uE713",()=>Seite(13));
        }
        auswahlText=T(anprobeProfil==null?"Wähle eine Karte für die Live-Vorschau.":profilwahl,14,"Mint",true);
        Add(Ecke,auswahlText,0,8,0,7);
        uebernehmen=Knopf("Als Szene übernehmen","\uE73E",Uebernehmen,"Haupt");
        uebernehmen.IsEnabled=anprobeProfil!=null;
        Add(Ecke,uebernehmen,0,0,0,8);
        if(gruppe.Count==0)Notiz("Hier erscheinen deine gespeicherten und importierten Profile.");
        var karten=new StackPanel();
        Add(Ecke,karten);
        foreach(var stil in gruppe){
            if(profilgruppe==0&&stil==profile.Klassik.FirstOrDefault())Label("Übernommene Designs");
            var s=Entwurf(stil).Szene;
            var text=Profilportraet.Fuer(stil).Beschreibung;
            var knopf=Knopf("","",()=>Vorschau(stil,false),stil.Name==profilwahl?"Spezial":"",text);
            knopf.Padding=new Thickness(7);knopf.HorizontalContentAlignment=HorizontalAlignment.Stretch;
            AutomationProperties.SetName(knopf,stil.Name);
            var inhalt=new StackPanel();
            var bild=new Image{Height=kompakt?64:86,Stretch=Stretch.UniformToFill,ClipToBounds=true};
            Add(inhalt,bild);
            Add(inhalt,T(stil.Name,15,"Ink",true),0,5);
            var menge=s.Anzahl==1?"Ein Foto":(s.Dynamisch?s.Minimum+"–":"")+s.Anzahl+" Fotos";
            Add(inhalt,T(menge+"   ·   "+stile[s.Stil],13,"Mint"),0,2);
            var info=T(text,13,"Text");
            info.MaxHeight=53;info.TextTrimming=TextTrimming.CharacterEllipsis;
            Add(inhalt,info,0,3);
            knopf.Content=inhalt;Add(karten,knopf,0,4,0,5);
            knopf.Tag=s;
        }
        KartenBilder(karten);
        Linie();
        if(aktuell!=null&&anprobeProfil==null)Add(Ecke,Knopf("Als Profil speichern","\uE74E",ProfilSichern,"Spezial"),0,0,0,6);
        Add(Ecke,Knopf("Importieren","\uE8B7",ProfilImport,"","XML-Profil oder ZIP mit mehreren Profilen übernehmen"));
        if(gruppe.Count>0){
            Label("Exportieren");
            var zeile=new UniformGrid{Rows=1};
            var xml=Knopf("XML","",()=>ProfilExport(gruppe,false),"","Ausgewähltes Profil exportieren");
            xml.IsEnabled=gruppe.Any(v=>v.Name==profilwahl);Add(zeile,xml,0,0,3);
            Add(zeile,Knopf("ZIP","",()=>ProfilExport(gruppe,true),"","Alle Profile dieser Liste exportieren"),3);
            Add(Ecke,zeile);
        }
        Add(Ecke,Knopf("Neu einlesen","\uE72C",()=>{profile=null;Tools();},"Frei"));
    }

    async void KartenBilder(StackPanel karten){
        var bestand=bilder;
        var fotos=new List<Foto>();
        foreach(var pfad in bestand.Quelle.Fotos.Take(12)){
            var foto=await bestand.LadeFoto(pfad,320,CancellationToken.None);
            if(weg||karten.Parent==null||bestand!=bilder)return;
            if(foto!=null)fotos.Add(foto);
            if(fotos.Count==Szene.Limit)break;
        }
        if(fotos.Count==0)return;
        foreach(var knopf in karten.Children.OfType<Button>()){
            var s=(Szene)knopf.Tag;
            var auswahl=fotos.Take(s.Anzahl).ToArray();
            var v=new Ansicht(s,auswahl.Select(f=>f.Bild).ToArray(),auswahl.Select(f=>f.Info).ToArray(),auswahl);
            var bild=(Image)((StackPanel)knopf.Content).Children[0];
            if(s.Animation>0)bild.Source=Vorschaukarte(v,s.Animation);
            else{
                var t=new Tafel(v,320,156,false,0);
                t.Measure(new Size(320,156));t.Arrange(new Rect(0,0,320,156));
                var mini=new RenderTargetBitmap(320,156,96,96,PixelFormats.Pbgra32);
                mini.Render(t);mini.Freeze();bild.Source=mini;
            }
        }
    }

    void Ueberraschen(){
        int n=bilder.Quelle.Fotos.Count;
        var passend=profile.Vorlagen.Concat(profile.Klassik).Where(v=>{
            var s=Entwurf(v).Szene;
            return (s.Dynamisch?s.Minimum:s.Anzahl)<=n;
        }).ToList();
        if(passend.Any(v=>v.Name!=profilwahl))passend.RemoveAll(v=>v.Name==profilwahl);
        if(passend.Count>0)Vorschau(passend[wuerfel.Next(passend.Count)],true);
        else Info("Füge weitere Fotos hinzu, um eine passende Vorlage zu finden.");
    }

    async void Vorschau(Stil stil,bool zufall){
        if(block||!HatFotos)return;
        AnprobeEnde();Halt(false);
        var entwurf=Entwurf(stil);
        var quelle=new Bilder(bilder.Quelle,entwurf.Mischen);
        anprobeLaden=new CancellationTokenSource();
        var token=anprobeLaden.Token;
        profilwahl=stil.Name;ueberraschung=zufall;
        auswahlText.Text=stil.Name+"  ·  Vorschau wird geladen …";
        uebernehmen.IsEnabled=false;
        try{
            var v=await quelle.Folge(entwurf.Szene,true,aktuell,kante,token);
            if(weg||token.IsCancellationRequested||seite!=5)return;
            if(v.Fotos.Length==0){Info("Für diese Vorlage sind keine Fotos lesbar.");return;}
            anprobeProfil=v;anprobeMischen=entwurf.Mischen;
            stage.IsHitTestVisible=false;
            // Die Anprobe beginnt nach dem Einblenden der ersten Fotos.
            stage.VorschauVorlauf=v.S.Animation>0?1.15:0;
            vorlagenSpiel=new Spiel(quelle,new List<Buehne>{stage},kante);
            vorlagenSpiel.Start(entwurf,v.Kopie(),false);
            ZeigeBuehne();
            Tools();F<ScrollViewer>("Scroller").ScrollToHome();
        }catch(OperationCanceledException){}
    }

    void Uebernehmen(){
        if(anprobeProfil==null||block)return;
        var v=anprobeProfil;
        Merken();vorlagenSpiel.Stop();vorlagenSpiel=null;
        anprobeProfil=null;stage.VorschauVorlauf=0;stage.IsHitTestVisible=true;
        P.Mischen=anprobeMischen;bilder.Zufall=P.Mischen;bilder.Neustart();
        v.S.Name=P.Vorschlag(v.S.Profil);
        P.Szenen.Add(v.S);P.Aktiv=P.Szenen.Count-1;
        aktuell=v;voriges.Clear();NurAktive();NeuZeichnen();PlayStatus();
        szeneLeiste=true;start=P.Aktiv/ProSeite*ProSeite;
        Seite(0);Streifen();Info("Szene übernommen   ·   "+v.S.Name);
    }

    async void NeueSzene(){
        if(block||!HatFotos)return;
        var name=NameDialog("Neue Szene",P.Vorschlag("Szene"),false);
        if(name==null)return;
        AnprobeEnde();Merken();P.Szenen.Add(new Szene{Name=name});
        P.Aktiv=P.Szenen.Count-1;NurAktive();
        await Aktiviere(true);SzenenOeffnen();
    }
 }
}
