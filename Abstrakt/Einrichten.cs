using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Diagnostics;
#if SETUP
[assembly:AssemblyTitle("Lichtspielhaus abstrakt – Einrichtung")]
[assembly:AssemblyProduct("Lichtspielhaus abstrakt")]
[assembly:AssemblyVersion("0.1.2.0")]
#endif
namespace Lichtspielhaus {
 internal static class Einrichten {
    internal const string Name="Lichtspielhaus-Abstrakt.scr";
    internal static string Ordner{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","LichtspielhausAbstrakt");}}
    public static string Ziel{get{return Path.Combine(Ordner,Name);}}
    static string Hash(string datei){
        using(var f=File.OpenRead(datei))using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(f));
    }
    static Stream Quelle(){
#if SETUP
        return Assembly.GetExecutingAssembly().GetManifestResourceStream("Bildschirmschoner");
#else
        return File.OpenRead(Assembly.GetExecutingAssembly().Location);
#endif
    }
    static string Kopieren(string ordner){
        Directory.CreateDirectory(ordner);
        if((File.GetAttributes(ordner)&FileAttributes.ReparsePoint)!=0)throw new IOException("Der Programmordner ist eine Verknüpfung.");
        string tmp=Path.Combine(ordner,Guid.NewGuid().ToString("N")+".tmp");
        string ziel=Path.Combine(ordner,Name);
        try{
            using(var src=Quelle())using(var aus=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))src.CopyTo(aus);
            if(FileVersionInfo.GetVersionInfo(tmp).ProductName!="Lichtspielhaus abstrakt")throw new IOException("Programmdatei unvollständig.");
            if(!File.Exists(ziel))File.Move(tmp,ziel);
            else{
                if((File.GetAttributes(ziel)&FileAttributes.ReparsePoint)!=0||FileVersionInfo.GetVersionInfo(ziel).ProductName!="Lichtspielhaus abstrakt")
                    throw new IOException("Am Ziel befindet sich eine andere Datei. Sie wurde beibehalten.");
                if(Hash(ziel)!=Hash(tmp))File.Replace(tmp,ziel,ziel+"."+DateTime.Now.ToString("yyyyMMdd-HHmmssfff")+".bak");
            }
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
        return ziel;
    }
    public static void Aktivieren(Window owner){
        bool lokal=String.Equals(Assembly.GetExecutingAssembly().Location,Ziel,StringComparison.OrdinalIgnoreCase);
        string info=lokal?"Windows öffnet die Bildschirmschoner-Einstellungen für Lichtspielhaus abstrakt.":("Lichtspielhaus abstrakt für dein Benutzerkonto einrichten?\n\n"+Ziel+"\n\nWindows öffnet danach die Bildschirmschoner-Einstellungen.");
        if(MessageBox.Show(owner,info+"\n\nDie bisherige Windows-Auswahl kann sich ändern. Die Programmdateien und Profile von 0.9.4 bleiben erhalten.","Bildschirmschoner einrichten",MessageBoxButton.OKCancel,MessageBoxImage.Question)!=MessageBoxResult.OK)return;
        try{
            var ziel=lokal?Ziel:Kopieren(Ordner);
            Process.Start(new ProcessStartInfo(ziel){Verb="install",UseShellExecute=true});
        }catch(Exception e){MessageBox.Show(owner,"Windows konnte den Bildschirmschoner nicht einrichten.\n"+e.Message+"\n\nFalls die SCR-Datei schon vorhanden ist, kannst du im Explorer per Rechtsklick „Installieren“ wählen.\n"+Ziel,"Lichtspielhaus abstrakt");}
    }
#if SETUP
    static SolidColorBrush B(string s){return (SolidColorBrush)new BrushConverter().ConvertFromString("#"+s);}
    static TextBlock Text(string text,double grad,Brush farbe){
        return new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,FontSize=grad,Foreground=farbe,Margin=new Thickness(0,0,0,14)};
    }
    [STAThread] public static int Main(string[] args){
        if(args.Length>0&&args[0]=="/test"){
            try{
                string dir=Path.Combine(Path.GetTempPath(),"Lichtspielhaus-Abstrakt-Probe-"+Guid.NewGuid().ToString("N"));
                var f=Kopieren(dir);Kopieren(dir);
                string original=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,Name);
                bool ok=FileVersionInfo.GetVersionInfo(f).FileVersion=="0.1.2.0"&&(!File.Exists(original)||Hash(original)==Hash(f));
                File.Delete(f);Directory.Delete(dir,false);return ok?0:1;
            }catch{return 2;}
        }
        var basis=B("13202B");var detail=B("BFD1DB");var mint=B("86E4D2");
        var body=new StackPanel{Margin=new Thickness(30)};
        var w=new Window{Title="Lichtspielhaus abstrakt 0.1.2",Content=body,Width=570,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterScreen,Background=basis,FontFamily=new FontFamily("Segoe UI")};
        var logo=Text("Lichtspielhaus abstrakt   ·   0.1.2",18,mint);logo.FontWeight=FontWeights.SemiBold;body.Children.Add(logo);
        body.Children.Add(Text("Deine Galerie einrichten",26,Brushes.White));
        body.Children.Add(Text("Die Installation gilt für dein Windows-Konto. Lichtspielhaus 0.9.4 und dessen Profile bleiben erhalten.",15,detail));
        body.Children.Add(Text(Ziel,14,mint));
        body.Children.Add(Text("Danach öffnet sich die Galerie. Dort kannst du Fotos hinzufügen und unter „Erweitert“ den Bildschirmschoner in Windows auswählen.",15,detail));
        var zeile=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,14,0,0)};
        var nein=new Button{Content="Abbrechen",IsCancel=true,Padding=new Thickness(18,9,18,9),Margin=new Thickness(0,0,12,0)};
        var ja=new Button{Content=File.Exists(Ziel)?"Aktualisieren und öffnen":"Installieren und öffnen",Padding=new Thickness(20,9,20,9),FontWeight=FontWeights.SemiBold,Background=mint,Foreground=basis};
        nein.Click+=delegate{w.Close();};
        ja.Click+=delegate{
            try{
                var ziel=Kopieren(Ordner);
                Process.Start(new ProcessStartInfo(ziel,"/c"){UseShellExecute=false});
                w.Close();
            }catch(Exception e){MessageBox.Show(w,"Einrichtung nicht abgeschlossen.\n"+e.Message,w.Title);}
        };
        zeile.Children.Add(nein);zeile.Children.Add(ja);body.Children.Add(zeile);
        w.ShowDialog();return 0;
    }
#endif
 }
}
