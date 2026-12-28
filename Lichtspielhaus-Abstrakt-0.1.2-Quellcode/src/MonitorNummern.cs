using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using R=System.Drawing.Rectangle;

namespace Lichtspielhaus {
 internal sealed class MonitorNummern {
    const int ErweiterterStil=-20;
    const int MausklickDurchlassen=0x20,OhneAktivierung=0x08000000;
    const uint PositionOhneAktivierung=0x10;

    [DllImport("user32.dll")]static extern int GetWindowLong(IntPtr hwnd,int index);
    [DllImport("user32.dll")]static extern int SetWindowLong(IntPtr hwnd,int index,int stil);
    [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr hwnd,IntPtr nach,int x,int y,int breite,int hoehe,uint flags);

    readonly List<Window> fenster=new List<Window>();
    readonly DispatcherTimer timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(3)};

    internal MonitorNummern(){timer.Tick+=delegate{Schliessen();};}

    internal void Anzeigen(Window besitzer,IEnumerable<KeyValuePair<int,R>> bildschirme){
        Schliessen();
        foreach(var bildschirm in bildschirme){
            int nummer=bildschirm.Key;
            var flaeche=bildschirm.Value;
            int breite=Math.Min(flaeche.Width,Math.Max(160,Math.Min(380,flaeche.Width/4)));
            int hoehe=Math.Min(flaeche.Height,Math.Max(100,Math.Min(225,flaeche.Height/4)));
            int x=flaeche.Left+(flaeche.Width-breite)/2,y=flaeche.Top+(flaeche.Height-hoehe)/2;

            var titel=nummer==1?"Hauptbildschirm":"Bildschirm";
            var text=new StackPanel{Margin=new Thickness(10)};
            text.Children.Add(new TextBlock{Text=nummer.ToString(CultureInfo.InvariantCulture),Foreground=Brushes.White,
                HorizontalAlignment=HorizontalAlignment.Center,FontSize=74,FontWeight=FontWeights.SemiBold});
            text.Children.Add(new TextBlock{Text=titel,Foreground=new SolidColorBrush(Color.FromRgb(173,235,220)),
                HorizontalAlignment=HorizontalAlignment.Center,FontSize=17});
            var karte=new Border{Background=new SolidColorBrush(Color.FromRgb(19,34,44)),
                BorderBrush=new SolidColorBrush(Color.FromRgb(81,210,182)),BorderThickness=new Thickness(2),CornerRadius=new CornerRadius(14),
                Child=new Viewbox{Child=text}};
            var w=new Window{Owner=besitzer,Title=titel+" "+nummer,Tag=nummer,Content=karte,AllowsTransparency=true,
                Background=Brushes.Transparent,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.Manual,
                ShowInTaskbar=false,ShowActivated=false,Topmost=true,Width=breite,Height=hoehe,FontFamily=new FontFamily("Segoe UI")};
            IntPtr hwnd=IntPtr.Zero;
            Action positionieren=delegate{SetWindowPos(hwnd,new IntPtr(-1),x,y,breite,hoehe,PositionOhneAktivierung);};
            w.SourceInitialized+=delegate{
                hwnd=new WindowInteropHelper(w).Handle;
                SetWindowLong(hwnd,ErweiterterStil,GetWindowLong(hwnd,ErweiterterStil)|MausklickDurchlassen|OhneAktivierung);
                positionieren();
            };
            w.Closed+=delegate{fenster.Remove(w);};
            fenster.Add(w);w.Show();positionieren();
        }
        if(fenster.Count>0)timer.Start();
    }

    internal void Schliessen(){
        timer.Stop();
        foreach(var w in fenster.ToArray())w.Close();
    }
 }
}
