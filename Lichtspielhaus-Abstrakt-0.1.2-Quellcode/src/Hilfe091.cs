using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace Lichtspielhaus {
 internal partial class Einstellungen {
    // Style the item container only. The closed ComboBox keeps its normal selection text.
    void Auswahlhilfe091(Ziel091 z,ComboBox cb){
        var style=new Style(typeof(ComboBoxItem),cb.ItemContainerStyle??fenster.FindResource(typeof(ComboBoxItem)) as Style);
        var reihe=new FrameworkElementFactory(typeof(DockPanel));
        var knopf=new FrameworkElementFactory(typeof(Button));
        knopf.SetValue(DockPanel.DockProperty,Dock.Right);
        knopf.SetValue(Control.FontFamilyProperty,new FontFamily("Segoe MDL2 Assets"));
        knopf.SetValue(Control.FontSizeProperty,13.0);knopf.SetValue(Control.FontWeightProperty,FontWeights.Normal);
        knopf.SetValue(Control.PaddingProperty,new Thickness(1));knopf.SetValue(FrameworkElement.WidthProperty,24.0);
        knopf.SetValue(FrameworkElement.HeightProperty,21.0);knopf.SetValue(UIElement.FocusableProperty,false);
        knopf.SetValue(Control.BorderBrushProperty,Brushes.Transparent);
        knopf.SetValue(Control.BackgroundProperty,Brushes.Transparent);
        knopf.SetBinding(Control.ForegroundProperty,new Binding("Foreground"){RelativeSource=new RelativeSource(RelativeSourceMode.FindAncestor,typeof(ComboBoxItem),1)});
        knopf.SetValue(ContentControl.ContentProperty,"\uE946");
        knopf.SetBinding(AutomationProperties.NameProperty,new Binding("."){StringFormat="Hilfe zu {0}"});
        knopf.SetValue(FrameworkElement.ToolTipProperty,z.Kurz);
        knopf.AddHandler(ToolTipService.ToolTipOpeningEvent,new ToolTipEventHandler(delegate(object sender,ToolTipEventArgs e){
            var b=(Button)sender;string w=Convert.ToString(b.DataContext);
            var stil=Profiloption091(z,w);
            string text=stil!=null?Profilportraet.Fuer(stil).Beschreibung:Wahltext091(z,w);
            b.ToolTip=new TextBlock{MaxWidth=320,TextWrapping=TextWrapping.Wrap,Text=text};
        }));
        knopf.AddHandler(Button.ClickEvent,new RoutedEventHandler(delegate(object sender,RoutedEventArgs e){
            e.Handled=true;string w=Convert.ToString(((Button)sender).DataContext);
            var stil=Profiloption091(z,w);
            cb.IsDropDownOpen=false;
            if(stil!=null)ProfilkarteZeigen(stil);else HilfeUmschalten091(z,w);
        }));
        reihe.AppendChild(knopf);
        var t=new FrameworkElementFactory(typeof(TextBlock));t.SetBinding(TextBlock.TextProperty,new Binding("."));
        t.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);
        t.SetValue(TextBlock.TextWrappingProperty,TextWrapping.Wrap);reihe.AppendChild(t);
        style.Setters.Add(new Setter(ContentControl.ContentTemplateProperty,new DataTemplate{VisualTree=reihe}));
        cb.ItemContainerStyle=style;
    }
    Stil Profiloption091(Ziel091 z,string wert){
        return z.Id=="Profil"||z.Id=="Eigenstil"?vorlagen.Concat(eigene).FirstOrDefault(s=>s.Name==wert):null;
    }
    void HilfeUmschalten091(Ziel091 z,string option){
        if(offen091==z&&(option==null||option091==option))HilfeZu091();else HilfeAn091(z,option);
    }
    void HilfeZu091(){
        offen091=null;option091=null;hilfe091.Visibility=Visibility.Collapsed;hilfe091.Child=null;
    }
    static void Absatz091(Panel p,string inhalt,string farbe="Ink",bool fett=false){
        if(String.IsNullOrWhiteSpace(inhalt))return;
        var t=Text091(inhalt,14,farbe,fett);t.Margin=new Thickness(0,8,0,1);t.LineHeight=21;p.Children.Add(t);
    }
    void HilfeAn091(Ziel091 z,string option){
        if(suche091.Visibility==Visibility.Visible)Suchende091();
        offen091=z;option091=option;
        Grid.SetColumn(hilfe091,!kompakt&&z.Pfad=="Fotoordner"?4:2);
        hilfe091.HorizontalAlignment=HorizontalAlignment.Center;hilfe091.Width=478;
        hilfe091.Margin=new Thickness(0,18,0,0);hilfe091.MaxHeight=kompakt?550:650;
        var p=new StackPanel();
        var kopf=new DockPanel();var zu=Symbol091("\uE8BB","Hilfe schließen",26);
        zu.Click+=delegate{HilfeZu091();};DockPanel.SetDock(zu,Dock.Right);kopf.Children.Add(zu);
        kopf.Children.Add(Text091(z.Menue?"BEREICHSHILFE":z.Pfad+"   /   Hilfe",13,"Accent",true));p.Children.Add(kopf);
        var titel=Text091(option??Titel091(z),21,"Ink",true);titel.Margin=new Thickness(0,4,0,1);p.Children.Add(titel);
        string knopf;Action aus;
        string grund=Sperrgrund091(z.Id,z.Seite,out knopf,out aus);
        if(grund!=null){
            var status=new StackPanel();
            var rahmen=new Border{Child=status,Margin=new Thickness(0,10,0,4),CornerRadius=new CornerRadius(7),Padding=new Thickness(12,9,12,11)};
            Theme091(rahmen,Border.BackgroundProperty,"Info");
            status.Children.Add(Text091("Momentan deaktiviert",14,"Note",true));
            Absatz091(status,grund,"Note");
            if(aus!=null){
                var aktion=new Button{Name="Aktivieren091",Content=knopf,HorizontalAlignment=HorizontalAlignment.Left,
                    FontSize=13,Margin=new Thickness(0,9,0,0),Background=Farbe("#006D64"),Foreground=Brushes.White};
                aktion.Click+=delegate{
                    HilfeZu091();Protokoll();aus();Protokoll();Springen091(z,false,option);
                };status.Children.Add(aktion);
            }
            p.Children.Add(rahmen);
        }
        if(option!=null){
            var stil=Profiloption091(z,option);
            Absatz091(p,stil!=null?Profilportraet.Fuer(stil).Beschreibung:Wahltext091(z,option),"Accent",true);
            Absatz091(p,Titel091(z),"Detail",true);
        }
        Absatz091(p,z.Kurz,"Ink",true);Absatz091(p,z.Details);
        if(z.Id=="Profil"||z.Id=="Eigenstil"){
            var profil=Profiloption091(z,option)??AktuelleKarte();
            var b=new Button{Content="Profilkarte öffnen",HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,12,0,0)};
            b.Click+=delegate{HilfeZu091();ProfilkarteZeigen(profil);};p.Children.Add(b);
        }
        if(z.Id=="Tiefe"||z.Id=="Zoom"||z.Id=="Schwenk"||z.Id=="Kino:Tiefenwirkung"||z.Id=="Fx0"){
            var demo=Beispiel091(z.Id);
            p.Children.Add(demo);
        }
        if(z.Menue&&grund==null&&Reiter!=z.Seite){
            var b=new Button{Content="Bereich öffnen",HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,10,0,0)};
            b.Click+=delegate{Springen091(z,false,null);};p.Children.Add(b);
        }
        var ende=Text091("Esc oder erneut auf das Symbol klicken, um die Hilfe zu schließen.",12,"Detail");
        ende.Margin=new Thickness(0,14,0,0);p.Children.Add(ende);
        hilfe091.Child=new ScrollViewer{Content=p,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,Focusable=false};
        hilfe091.Visibility=Visibility.Visible;
    }
    // A small illustration, independent of the user's photos and playback clock.
    FrameworkElement Beispiel091(string id){
        var feld=new Canvas{Width=410,Height=105,Background=Farbe("#163844"),ClipToBounds=true};
        bool zoom=id=="Zoom"||id=="Fx0",pan=id=="Schwenk";
        var an=new Button{Content="Abspielen",FontSize=12,Padding=new Thickness(8,3,8,3)};
        var bewegung=new StackPanel{Margin=new Thickness(0,13,0,0)};
        bewegung.Children.Add(feld);
        var fuss=new DockPanel{Margin=new Thickness(0,5,0,0)};DockPanel.SetDock(an,Dock.Right);fuss.Children.Add(an);
        fuss.Children.Add(Text091(zoom?"Beispiel für die Größenänderung":pan?"Beispiel für einen Schwenk":"Beispiel mit drei Tiefenebenen",12,"Detail"));
        bewegung.Children.Add(fuss);
        var lagen=new Canvas[3];
        for(int i=0;i<3;i++){
            int n=i;
            var bild=lagen[i]=new Canvas{Background=Farbe(new[]{"#40828A","#D99867","#8BCEB9"}[n]),Width=92+21*n,Height=52+11*n,ClipToBounds=true};
            Canvas.SetLeft(bild,new[]{55,142,227}[n]);Canvas.SetTop(bild,new[]{12,18,24}[n]);
            var sonne=new Ellipse{Width=17,Height=17,Fill=Farbe("#FFE1A8")};Canvas.SetLeft(sonne,21+15*n);Canvas.SetTop(sonne,8);
            bild.Children.Add(sonne);
            bild.Children.Add(new Polygon{Points=new PointCollection{new Point(0,46),new Point(25,27),new Point(52,48),new Point(83,18),new Point(135,61),new Point(135,80),new Point(0,80)},Fill=Farbe("#255564"),Opacity=.78});
            feld.Children.Add(new Border{Width=bild.Width+4,Height=bild.Height+4,Child=bild,Background=Brushes.White,Padding=new Thickness(2),
                RenderTransformOrigin=new Point(.5,.5),Margin=new Thickness(Canvas.GetLeft(bild),Canvas.GetTop(bild),0,0)});
        }
        bool laeuft=false;
        Action umschalten=delegate{
            laeuft=!laeuft;an.Content=laeuft?"Anhalten":"Abspielen";
            for(int i=0;i<3;i++){
                var ebene=(Border)feld.Children[i];ebene.RenderTransform=Transform.Identity;
                if(!laeuft)continue;
                Func<double,double,DoubleAnimation> anim=(a,b)=>new DoubleAnimation(a,b,TimeSpan.FromSeconds(3)){
                    RepeatBehavior=RepeatBehavior.Forever,AutoReverse=true,AccelerationRatio=.35,DecelerationRatio=.35};
                if(zoom){
                    var skala=new ScaleTransform();ebene.RenderTransform=skala;
                    double bis=id=="Fx0"?1.5-.22*i:1.26;
                    skala.BeginAnimation(ScaleTransform.ScaleXProperty,anim(.86,bis));
                    skala.BeginAnimation(ScaleTransform.ScaleYProperty,anim(.86,bis));
                }else{
                    double weg=pan?35:6+17*i;
                    var fahrt=new TranslateTransform();ebene.RenderTransform=fahrt;
                    fahrt.BeginAnimation(TranslateTransform.XProperty,anim(-weg,weg));
                }
            }
        };
        an.Click+=delegate{umschalten();};
        if(SystemParameters.ClientAreaAnimation)umschalten();
        return bewegung;
    }
 }
}
