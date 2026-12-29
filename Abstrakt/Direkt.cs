using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Collections.Generic;

namespace Lichtspielhaus {
 internal partial class Editor {
    const string FotoFormat="Lichtspielhaus-Abstrakt-Foto",SzeneFormat="Lichtspielhaus-Abstrakt-Szene",TauschFormat="Lichtspielhaus-Abstrakt-Feld";
    string filter="";
    int ProSeite {get{return szeneLeiste?4:kompakt?5:8;}}
    List<string> Sichtbar(){
        if(String.IsNullOrWhiteSpace(filter))return bilder.Quelle.Fotos;
        return bilder.Quelle.Fotos.Where(path=>Path.GetFileName(path).IndexOf(filter.Trim(),StringComparison.CurrentCultureIgnoreCase)>=0).ToList();
    }
    void Streifen(){
        if(bilder==null||weg)return;
        var kopf=F<DockPanel>("StreifenKopf");kopf.Children.Clear();
        var area=F<UniformGrid>("Streifen");area.Children.Clear();
        klein.Cancel();klein=new CancellationTokenSource();
        var liste=Sichtbar();
        if(szeneLeiste)AuswahlPruefen();
        if(szeneLeiste&&aktuell==null){
            Add(kopf,Knopf("Fotos hinzufügen","\uE710",Dateien,"Frei"));
            Add(kopf,Knopf("Ordner hinzufügen","\uE8B7",Ordner,"Frei"),5);
            if(HatFotos)Add(kopf,Knopf("Neue Szene","\uE8B6",()=>Kopie(true),"Spezial"),5);
            area.Columns=1;
            var ablage=T("Fotos oder Ordner hierher ziehen",14,"Text");
            ablage.HorizontalAlignment=HorizontalAlignment.Center;
            Add(area,ablage);
            F<Button>("Zurueck").IsEnabled=F<Button>("Vor").IsEnabled=false;
            return;
        }
        int anzahl=szeneLeiste?P.Szenen.Count:liste.Count;
        int n=ProSeite;start=Math.Max(0,Math.Min(start,((anzahl-1)/n)*n));area.Columns=n;
        var plus=Knopf(kompakt?"":szeneLeiste?"Neue Szene":"Fotos","\uE710",()=>{if(szeneLeiste)Kopie(true);else Dateien();},"Frei",szeneLeiste?"Neue Szene":"Fotos hinzufügen");
        DockPanel.SetDock(plus,Dock.Right);Add(kopf,plus);
        if(!szeneLeiste){
            var od=Knopf(kompakt?"":"Ordner","\uE8B7",Ordner,"Frei","Ordner hinzufügen");DockPanel.SetDock(od,Dock.Right);Add(kopf,od);
        }
        var a=Knopf("Meine Fotos","",()=>{start=0;szeneLeiste=false;NurAktive();Seite(seite==4?0:4);Streifen();},szeneLeiste?"Frei":"Spezial");
        var b=Knopf("Szenen","",SzenenOeffnen,!szeneLeiste?"Frei":"Spezial");
        Add(kopf,a);Add(kopf,b,4);
        var stand=T((anzahl==0?"0":(start+1)+"–"+Math.Min(start+n,anzahl))+" von "+anzahl.ToString("N0",System.Globalization.CultureInfo.GetCultureInfo("de-DE")),13,"Text");
        Add(kopf,stand,11);
        if(szeneLeiste&&markiert.Count>1)Add(kopf,T(markiert.Count+" markiert",13,"Mint",true),11);
        if(!szeneLeiste&&filter!="")Add(kopf,Knopf("","\uE711",()=>{filter="";start=0;Streifen();if(seite==4)Tools();},"Frei","Fotofilter zurücksetzen"),4);
        if(!szeneLeiste&&!kompakt)Add(kopf,Knopf("","\uE721",Suche,"Frei","Nach Dateinamen suchen (Strg+F)"),6);
        F<Button>("Zurueck").IsEnabled=start>0;F<Button>("Vor").IsEnabled=start+n<anzahl;
        for(int i=start;i<Math.Min(start+n,anzahl);i++){
            int nr=i;bool s=szeneLeiste;
            string name=s?P.Szenen[i].Name:liste[i];
            string pf=s?P.Szenen[i].Bilder[0].Pfad:name;
            var frame=new Grid{ClipToBounds=true};
            var img=new Image{Stretch=Stretch.UniformToFill,SnapsToDevicePixels=true,ClipToBounds=true};
            RenderOptions.SetBitmapScalingMode(img,BitmapScalingMode.HighQuality);
            frame.Children.Add(img);
            if(s){
                var zeit=T(Szenendauer(P.Szenen[nr]),12,"Ink",true);zeit.Foreground=Brushes.White;
                frame.Children.Add(new Border{Background=new SolidColorBrush(Color.FromArgb(188,12,24,32)),CornerRadius=new CornerRadius(3),Margin=new Thickness(4),HorizontalAlignment=HorizontalAlignment.Right,VerticalAlignment=VerticalAlignment.Top,Padding=new Thickness(5,1,5,2),Child=zeit});
                if(markiert.Contains(P.Szenen[nr])){
                    var haken=T(P.Aktiv==nr?"\uE768":"\uE73E",12,"Basis");
                    haken.FontFamily=new FontFamily("Segoe MDL2 Assets");haken.HorizontalAlignment=HorizontalAlignment.Center;
                    var marke=new Border{Child=haken,Width=18,Height=18,CornerRadius=new CornerRadius(9),Margin=new Thickness(4),HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top};
                    marke.SetResourceReference(Border.BackgroundProperty,"Mint");frame.Children.Add(marke);
                }
                var text=T((i+1)+"   "+name,13,"Ink",true);text.Foreground=Brushes.White;text.TextWrapping=TextWrapping.NoWrap;text.TextTrimming=TextTrimming.CharacterEllipsis;
                frame.Children.Add(new Border{Background=new SolidColorBrush(Color.FromArgb(188,12,24,32)),VerticalAlignment=VerticalAlignment.Bottom,Padding=new Thickness(6,4,6,4),Child=text});
            }
            var tile=new Border{Child=frame,CornerRadius=new CornerRadius(5),Padding=new Thickness(1),BorderThickness=new Thickness(2),Cursor=Cursors.Hand,
                ToolTip=s?name+" · Strg für einzelne Szenen, Umschalt für einen Bereich. Zum Sortieren ziehen.":Path.GetFileName(name)+" · Zum Einsetzen ziehen oder anklicken",AllowDrop=s,Focusable=true};
            bool gewaehlt=s&&markiert.Contains(P.Szenen[nr]);
            tile.SetResourceReference(Border.BackgroundProperty,"Eingabe");tile.SetResourceReference(Border.BorderBrushProperty,gewaehlt?"Mint":"Basis");
            if(s)System.Windows.Automation.AutomationProperties.SetName(tile,name+(P.Aktiv==nr?" (aktiv)":gewaehlt?" (markiert)":""));
            Add(area,tile,2,0,2);
            if(s)SzenenBild(img,P.Szenen[nr].Kopie(),klein.Token);
            else if(!string.IsNullOrEmpty(pf)&&bilder.Quelle.Namen.Contains(pf))Miniatur(img,pf,klein.Token);
            Point punkt=new Point();bool down=false;
            tile.MouseLeftButtonDown+=(o,e)=>{tile.Focus();punkt=e.GetPosition(W);down=true;tile.CaptureMouse();e.Handled=true;};
            Action waehlen=()=>{if(s)SzeneWaehlen(nr,Keyboard.Modifiers);else Einsetzen(name,zuletzt);};
            tile.KeyDown+=(o,e)=>{if(e.Key==Key.Enter){waehlen();e.Handled=true;}};
            tile.MouseMove+=(o,e)=>{
                if(!down||e.LeftButton!=MouseButtonState.Pressed||(e.GetPosition(W)-punkt).Length<5||block)return;
                down=false;tile.ReleaseMouseCapture();Halt(!s);
                if(!s){gast=img.Source as BitmapSource;gastPfad=name;}
                try{DragDrop.DoDragDrop(tile,new DataObject(s?SzeneFormat:FotoFormat,s?nr.ToString():name),s?DragDropEffects.Move:DragDropEffects.Copy);}
                finally{GastEnde();}
            };
            tile.MouseLeftButtonUp+=(o,e)=>{if(down){down=false;tile.ReleaseMouseCapture();waehlen();e.Handled=true;}};
            tile.LostMouseCapture+=delegate{down=false;};
            if(s){
                tile.DragOver+=(o,e)=>{if(e.Data.GetDataPresent(SzeneFormat)){e.Effects=DragDropEffects.Move;e.Handled=true;}};
                tile.Drop+=(o,e)=>{
                    if(!e.Data.GetDataPresent(SzeneFormat))return;int von;
                    if(int.TryParse(e.Data.GetData(SzeneFormat) as string,out von))SzenenZiehen(von,nr);e.Handled=true;
                };
            }else{
                var menu=new ContextMenu();var skip=new MenuItem{Header="Foto aus dieser Sammlung ausblenden"};
                skip.Click+=delegate{if(bilder.Quelle.Fotos.Count<=1){Info("Das letzte Foto bleibt in der Sammlung.");return;}Halt();Merken();P.Aus.Add(name);NeuLesen();};
                menu.Items.Add(skip);tile.ContextMenu=menu;
            }
        }
    }
    async void SzenenBild(Image img,Szene sz,CancellationToken token){
        try{
            var mini=new List<BitmapSource>();
            foreach(var crop in sz.Bilder.Take(sz.Anzahl)){
                if(!bilder.Quelle.Namen.Contains(crop.Pfad))continue;
                var b=await bilder.Lade(crop.Pfad,260,token);
                if(b!=null)mini.Add(b);
            }
            token.ThrowIfCancellationRequested();if(mini.Count==0)return;
            var t=new Tafel(new Ansicht(sz,mini.ToArray()),350,150,false,0);
            t.Measure(new Size(350,150));t.Arrange(new Rect(0,0,350,150));t.UpdateLayout();
            var img2=new RenderTargetBitmap(350,150,96,96,PixelFormats.Pbgra32);
            img2.Render(t);img.Source=img2;
        }catch(OperationCanceledException){}
    }
    void Suche(){
        szeneLeiste=false;Seite(4);Streifen();
        if(suchfeld!=null){suchfeld.Focus();suchfeld.SelectAll();}
    }
    async void Miniatur(Image img,string path,CancellationToken cancel){
        try{
            var b=await bilder.Lade(path,260,cancel);if(!cancel.IsCancellationRequested)img.Source=b;
        }catch(OperationCanceledException){}
    }
    int zuletzt;
    BitmapSource gast;string gastPfad;
    string externPfad;
    string Einzeldatei(IDataObject daten){
        var items=daten.GetData(DataFormats.FileDrop) as string[];
        return items!=null&&items.Length==1&&Sammlung.Bild(items[0])?items[0]:null;
    }
    async void ExternVorschau(string f){
        if(f==externPfad||bilder==null||block)return;
        externPfad=f;
        try{
            var b=await bilder.Lade(f,850,lesen.Token);
            if(externPfad!=f||stage.Jetzt==null)return;
            gast=b;stage.Jetzt.Gast=b;stage.Jetzt.InvalidateVisual();
        }catch(OperationCanceledException){}
    }
    public async Task ExternSetze(string f,int i){
        if(aktuell==null||block||anprobeProfil!=null)return;
        Halt();
        if(!bilder.Quelle.Namen.Contains(f)){
            Merken();
            if(!P.Quellen.Contains(f,StringComparer.OrdinalIgnoreCase))P.Quellen.Add(f);
            P.Aus.RemoveAll(x=>String.Equals(x,f,StringComparison.OrdinalIgnoreCase));
            await Einlesen();
        }
        await Setze(f,i);
    }
    void GastEnde(){externPfad=null;
        gast=null;gastPfad=null;
        if(stage.Jetzt!=null){stage.Jetzt.Ziel=-1;stage.Jetzt.Gast=null;stage.Jetzt.InvalidateVisual();}
    }
    async void Einsetzen(string f,int i){await Setze(f,i);}
    public async Task Setze(string f,int i){
        if(block||aktuell==null||anprobeProfil!=null||aktuell.Fotos.Length==0||!bilder.Quelle.Namen.Contains(f))return;
        Halt();if(i<0||i>=aktuell.Fotos.Length)i=0;
        var token=lesen.Token;
        try{
            int orig=Array.FindIndex(aktuell.S.Bilder,a=>a.Pfad==f);
            if(orig==i)return;
            if(orig>=0&&orig<aktuell.Fotos.Length){Tausche(orig,i);return;}
            var foto=await bilder.LadeFoto(f,kante,token);token.ThrowIfCancellationRequested();
            if(foto==null){Info("Das Foto konnte nicht gelesen werden.");return;}
            foto.Info=await bilder.AnalyseFuer(f,foto.Bild,P.Szene.Gesichter,token);token.ThrowIfCancellationRequested();
            Merken();aktuell.Fotos[i]=foto.Bild;aktuell.Infos[i]=foto.Info;aktuell.Originale[i]=foto;
            P.Szene.Bilder[i]=P.Szene.Bilder[i].NeuesFoto(f);zuletzt=i;
            NeuZeichnen();if(seite==8||seite==15)Tools();if(szeneLeiste)Streifen();
        }catch(OperationCanceledException){}
    }
    public void Tausche(int a,int b){
        if(a==b||Math.Min(a,b)<0||Math.Max(a,b)>=aktuell.Fotos.Length)return;
        Merken();var f=aktuell.Fotos[a];var crop=P.Szene.Bilder[a];
        aktuell.Fotos[a]=aktuell.Fotos[b];aktuell.Fotos[b]=f;P.Szene.Bilder[a]=P.Szene.Bilder[b];P.Szene.Bilder[b]=crop;
        var info=aktuell.Infos[a];aktuell.Infos[a]=aktuell.Infos[b];aktuell.Infos[b]=info;
        var foto=aktuell.Originale[a];aktuell.Originale[a]=aktuell.Originale[b];aktuell.Originale[b]=foto;
        NeuZeichnen();if(seite==8||seite==15)Tools();if(szeneLeiste)Streifen();
    }
    // Reservierte Kennungen dürfen mit keinem Fotoplatz kollidieren.
    const int UhrZug=Szene.Limit,TextZug=Szene.Limit+1;
    internal int Treffer(Point ort){
        if(stage.Oben.Text.Contains(ort))return TextZug;
        if(stage.Oben.Uhr.Contains(ort))return UhrZug;
        return stage.Hit(ort);
    }
    internal void Kontext(Point ort,int treffer){
        if(treffer==TextZug)Seite(11);
        else if(treffer==UhrZug)Seite(1);
        else if(treffer>=0){zuletzt=treffer;Seite(8);}
        else if(stage.Jetzt!=null&&stage.Jetzt.Schmuck.Contains(ort))Seite(10);
        else Seite(9);
    }
    int zug=-1;
    Point beginn;
    double x0,y0;
    bool started;
    async void EinzelDrop(string f,int idx){await ExternSetze(f,idx);}
    void Bindung(){
        F<Button>("Zurueck").Click+=delegate{start-=ProSeite;Streifen();};
        F<Button>("Vor").Click+=delegate{start+=ProSeite;Streifen();};
        F<UniformGrid>("Streifen").MouseWheel+=(o,e)=>{start+=e.Delta<0?ProSeite:-ProSeite;Streifen();e.Handled=true;};
        W.DragLeave+=delegate{begruesst.Ziehen=false;};
        W.DragOver+=(o,e)=>{begruesst.Ziehen=e.Data.GetDataPresent(DataFormats.FileDrop);e.Effects=e.Data.GetDataPresent(DataFormats.FileDrop)?DragDropEffects.Copy:DragDropEffects.None;e.Handled=true;};
        W.Drop+=(o,e)=>{begruesst.Ziehen=false;var pfade=e.Data.GetData(DataFormats.FileDrop) as string[];if(pfade!=null)Hinzufuegen(pfade);e.Handled=true;};
        var a=stage.Feld;a.AllowDrop=true;
        a.DragOver+=(o,e)=>{
            bool swap=e.Data.GetDataPresent(TauschFormat);
            if(!swap&&!e.Data.GetDataPresent(FotoFormat)){
                string f=Einzeldatei(e.Data);if(f==null||aktuell==null)return;
                Halt();ExternVorschau(f);
            }
            int idx=stage.Hit(e.GetPosition(a));
            if(stage.Jetzt!=null&&stage.Jetzt.Ziel!=idx){stage.Jetzt.Ziel=idx;stage.Jetzt.Gast=gast;stage.Jetzt.InvalidateVisual();}
            e.Effects=idx<0?DragDropEffects.None:swap?DragDropEffects.Move:DragDropEffects.Copy;e.Handled=true;
        };
        a.DragLeave+=delegate{if(externPfad!=null)GastEnde();if(stage.Jetzt!=null){stage.Jetzt.Ziel=-1;stage.Jetzt.Gast=null;stage.Jetzt.InvalidateVisual();}};
        a.Drop+=(o,e)=>{
            int idx=stage.Hit(e.GetPosition(a));if(idx<0){GastEnde();return;}
            string ext=Einzeldatei(e.Data);if(ext!=null){GastEnde();e.Handled=true;EinzelDrop(ext,idx);return;}
            if(e.Data.GetDataPresent(FotoFormat)&&gastPfad!=null){Einsetzen(gastPfad,idx);e.Handled=true;}
            if(e.Data.GetDataPresent(TauschFormat)){int von;if(int.TryParse(e.Data.GetData(TauschFormat) as string,out von))Tausche(von,idx);e.Handled=true;}
        };
        a.MouseWheel+=(o,e)=>{
            if(aktuell==null||block)return;Halt();Point pt=e.GetPosition(a);int idx=stage.Hit(pt);if(idx<0||idx>=aktuell.Fotos.Length)return;
            Merken();var z=P.Szene.Bilder[idx];var r=stage.Jetzt.Rahmen[idx];var b=aktuell.Fotos[idx];var vor=Tafel.AusschnittBild(b,r,z,P.Szene.Ganz);
            z.Zoom=Tafel.K(z.Zoom*Math.Pow(1.12,e.Delta/120.0),1,6);
            var nach=Tafel.AusschnittBild(b,r,z,P.Szene.Ganz);
            if(nach.Width>r.Width)z.X=Tafel.K((pt.X-r.X-(pt.X-vor.X)*nach.Width/vor.Width)/(r.Width-nach.Width),0,1);
            if(nach.Height>r.Height)z.Y=Tafel.K((pt.Y-r.Y-(pt.Y-vor.Y)*nach.Height/vor.Height)/(r.Height-nach.Height),0,1);
            zuletzt=idx;if(seite==8)Tools();
            stage.Jetzt.InvalidateVisual();e.Handled=true;
        };
        a.MouseLeftButtonDown+=(o,e)=>{
            if(aktuell==null||block)return;
            beginn=e.GetPosition(a);started=false;
            int treffer=Treffer(beginn);
            bool los=spiel!=null&&spiel.Aktiv&&stage.Bild!=null&&Lotterie.Aktiv(stage.Bild.S);
            Halt();zug=los?Treffer(beginn):treffer;
            var s=P.Szene;
            if(zug==TextZug){x0=s.TextX;y0=s.TextY;}
            else if(zug==UhrZug){x0=s.UhrX;y0=s.UhrY;}
            else{
                if(zug<0){Kontext(beginn,zug);e.Handled=true;return;}
                if(zug>=aktuell.Fotos.Length){zug=-1;e.Handled=true;return;}
                zuletzt=zug;var z=s.Bilder[zug];x0=z.X;y0=z.Y;
                if(e.ClickCount==2){Merken();z.X=z.Y=.5;z.Zoom=1;stage.Jetzt.InvalidateVisual();zug=-1;if(seite==8)Tools();return;}
            }
            a.CaptureMouse();e.Handled=true;
        };
        a.MouseMove+=(o,e)=>{
            if(aktuell==null||block)return;
            Point pt=e.GetPosition(a);
            if(zug<0||e.LeftButton!=MouseButtonState.Pressed){
                a.Cursor=stage.Oben.Uhr.Contains(pt)||stage.Oben.Text.Contains(pt)?Cursors.SizeAll:Cursors.Hand;return;
            }
            var v=pt-beginn;if(!started&&v.Length<3)return;
            var s=P.Szene;
            if(zug<UhrZug&&(zug>=aktuell.Fotos.Length||stage.Jetzt==null||zug>=stage.Jetzt.Rahmen.Length)){
                zug=-1;a.ReleaseMouseCapture();return;
            }
            if(zug<UhrZug&&(Keyboard.Modifiers&ModifierKeys.Shift)!=0){
                int von=zug;zug=-1;a.ReleaseMouseCapture();gast=aktuell.Fotos[von];
                try{DragDrop.DoDragDrop(a,new DataObject(TauschFormat,von.ToString()),DragDropEffects.Move);}finally{GastEnde();}return;
            }
            if(!started){Merken();started=true;}
            if(zug>=UhrZug){
                var r=zug==UhrZug?stage.Oben.Uhr:stage.Oben.Text;
                var bereich=stage.Oben.Bereich(zug==UhrZug);
                double x=Tafel.K(x0+v.X/Math.Max(1,bereich.Width-r.Width),0,1),y=Tafel.K(y0+v.Y/Math.Max(1,bereich.Height-r.Height),0,1);
                if(zug==UhrZug){s.UhrX=x;s.UhrY=y;}else{s.TextX=x;s.TextY=y;}
                stage.Oben.InvalidateVisual();
            }else if(zug<aktuell.Fotos.Length){
                var r=stage.Jetzt.Rahmen[zug];var z=s.Bilder[zug];var dest=Tafel.AusschnittBild(aktuell.Fotos[zug],r,z,s.Ganz);
                if(dest.Width>r.Width+.1)z.X=Tafel.K(x0-v.X/(dest.Width-r.Width),0,1);
                if(dest.Height>r.Height+.1)z.Y=Tafel.K(y0-v.Y/(dest.Height-r.Height),0,1);
                stage.Jetzt.InvalidateVisual();
            }
        };
        a.MouseLeftButtonUp+=delegate{
            int id=zug;zug=-1;a.ReleaseMouseCapture();
            if(id<0)return;
            if(!started)Kontext(beginn,id);else if(seite==8)Tools();
        };
        a.LostMouseCapture+=delegate{zug=-1;};
        W.PreviewKeyDown+=(o,e)=>{
            if(e.Key==Key.F11){Voll();e.Handled=true;return;}
            if(Keyboard.Modifiers==ModifierKeys.Control&&e.Key==Key.S){Speichere();e.Handled=true;return;}
            if(Keyboard.Modifiers==ModifierKeys.Control&&e.Key==Key.F&&HatFotos){Suche();e.Handled=true;return;}
            if(Keyboard.FocusedElement is TextBox)return;
            if(Keyboard.Modifiers==ModifierKeys.Control&&(e.Key==Key.Z||e.Key==Key.Y)){Undo(e.Key==Key.Y);e.Handled=true;return;}
            if(e.Key==Key.Escape&&seite==5){Seite(0);e.Handled=true;return;}
            if(aktuell==null||anprobeProfil!=null)return;
            if(SzenenTaste(e.Key,Keyboard.Modifiers,e.IsRepeat)){e.Handled=true;return;}
            if(e.Key==Key.Escape){if(spiel!=null&&spiel.Aktiv)Halt(false);else if(kleinmodus)Minimal();else Seite(0);e.Handled=true;}
            if(e.Key==Key.Space){Wiedergabe();e.Handled=true;}
            if(e.Key==Key.M&&Keyboard.Modifiers==ModifierKeys.Control){Minimal();e.Handled=true;}
        };
    }
 }
}
