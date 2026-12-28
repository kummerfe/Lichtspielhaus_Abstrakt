using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

[assembly: AssemblyTitle("Lichtspielhaus – Einrichtung")]
[assembly: AssemblyProduct("Lichtspielhaus")]
[assembly: AssemblyVersion("0.9.4.0")]

namespace LichtspielhausInstallation {
 internal static class Installation {
    const string Name="Lichtspielhaus.scr";
    const string Tiefenmodell="model-small.onnx";
    static string Hash(string datei){
        using(var f=File.OpenRead(datei))using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(f));
    }
    static void Kopieren(string ordner,bool test=false){
        Directory.CreateDirectory(ordner);
        var dir=new DirectoryInfo(ordner);
        if((dir.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException("Bitte verwende einen lokalen Programmordner ohne Umleitung.");
        string tmp=Path.Combine(ordner,Guid.NewGuid().ToString("N")+".tmp");
        string ziel=Path.Combine(ordner,Name);
        try{
            using(var src=new GZipStream(Assembly.GetExecutingAssembly().GetManifestResourceStream(Name+".gz"),CompressionMode.Decompress))
            using(var outp=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))src.CopyTo(outp);
            if(File.Exists(ziel)){
                if(Hash(ziel)==Hash(tmp))return;
                if((File.GetAttributes(ziel)&FileAttributes.ReparsePoint)!=0||FileVersionInfo.GetVersionInfo(ziel).ProductName!="Lichtspielhaus")
                    throw new IOException("Am Ziel befindet sich eine andere Datei. Sie wurde beibehalten.");
                if(!test&&MessageBox.Show("Auf Lichtspielhaus 0.9.4 – A New Team aktualisieren? Die bisherige Programmdatei wird gesichert.",
                    "Lichtspielhaus",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)throw new OperationCanceledException();
                File.Replace(tmp,ziel,ziel+"."+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".bak");
            }else File.Move(tmp,ziel);
        }finally{if(File.Exists(tmp))File.Delete(tmp);}
    }
    static SolidColorBrush Farbe(byte r,byte g,byte b){return new SolidColorBrush(Color.FromRgb(r,g,b));}
    static void ModellKopieren(string ordner,string basis){
        string quelle=Path.Combine(basis,Tiefenmodell),ziel=Path.Combine(ordner,Tiefenmodell);
        if(!File.Exists(quelle)||File.Exists(ziel))return;
        string tmp=Path.Combine(ordner,Guid.NewGuid().ToString("N")+".tmp");
        try{File.Copy(quelle,tmp);File.Move(tmp,ziel);}
        finally{if(File.Exists(tmp))File.Delete(tmp);}
        const string lizenz="MiDaS-LIZENZ.txt";
        string lizenzQuelle=Path.Combine(basis,lizenz),lizenzZiel=Path.Combine(ordner,lizenz);
        if(File.Exists(lizenzQuelle)&&!File.Exists(lizenzZiel))File.Copy(lizenzQuelle,lizenzZiel);
    }
    static TextBlock Text(string text,double grad,Brush farbe){
        return new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,FontSize=grad,Foreground=farbe,Margin=new Thickness(0,0,0,14)};
    }
    [STAThread] public static int Main(string[] args){
        if(args.Length==1&&args[0]=="/test"){
            try{
                string dir=Path.Combine(Path.GetTempPath(),"Lichtspielhaus-Probe-"+Guid.NewGuid().ToString("N"));
                string probe=Path.Combine(dir,Name);
                string alt=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Test093.scr");
                bool update=File.Exists(alt);
                if(update){Directory.CreateDirectory(dir);File.Copy(alt,probe);}
                Kopieren(dir,true);Kopieren(dir,true);ModellKopieren(dir,AppDomain.CurrentDomain.BaseDirectory);ModellKopieren(dir,AppDomain.CurrentDomain.BaseDirectory);
                var original=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,Name);
                bool ok=FileVersionInfo.GetVersionInfo(probe).FileVersion=="0.9.4.0";
                if(update){
                    var sicherung=Directory.GetFiles(dir,Name+".*.bak");
                    ok=ok&&sicherung.Length==1&&Hash(alt)==Hash(sicherung[0]);
                    foreach(var kopie in sicherung)File.Delete(kopie);
                }
                if(File.Exists(original))ok=ok&&Hash(probe)==Hash(original);
                string modellQuelle=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,Tiefenmodell);
                string modellProbe=Path.Combine(dir,Tiefenmodell);
                if(File.Exists(modellQuelle))ok=ok&&File.Exists(modellProbe)&&Hash(modellQuelle)==Hash(modellProbe);
                File.Delete(probe);File.Delete(modellProbe);File.Delete(Path.Combine(dir,"MiDaS-LIZENZ.txt"));Directory.Delete(dir,false);
                return ok?0:1;
            }catch{return 2;}
        }
        var pfad=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Lichtspielhaus");
        var ziel=Path.Combine(pfad,Name);
        var basis=Farbe(19,34,44);var detail=Farbe(199,216,224);var akzent=Farbe(112,225,199);
        var body=new StackPanel{Margin=new Thickness(30)};
        var w=new Window{Title="Lichtspielhaus 0.9.4 – A New Team",Content=body,Width=555,SizeToContent=SizeToContent.Height,ResizeMode=ResizeMode.NoResize,WindowStartupLocation=WindowStartupLocation.CenterScreen,Background=basis,FontFamily=new FontFamily("Segoe UI")};
        var logo=Text("L I C H T S P I E L H A U S      /      0.9.4   –   A New Team",13,akzent);logo.FontWeight=FontWeights.SemiBold;body.Children.Add(logo);
        body.Children.Add(Text("Bildschirmschoner einrichten",25,Brushes.White));
        body.Children.Add(Text("Installationsordner für dein Benutzerkonto",15,detail));
        body.Children.Add(Text(pfad,14,akzent));
        body.Children.Add(Text("Vorhandene Einstellungen bleiben erhalten. Bei einem Update wird die bisherige Programmdatei gesichert.",14,detail));
        var aktiv=new CheckBox{IsChecked=true,Content="In Windows als Bildschirmschoner auswählen",Foreground=Brushes.White,FontSize=14,Margin=new Thickness(0,5,0,24)};body.Children.Add(aktiv);
        var modell=new CheckBox{Content="Zusätzlich das MiDaS-Modell installieren (67 MB)",IsChecked=false,Foreground=Brushes.White,FontSize=14,Margin=new Thickness(0,0,0,20)};
        if(File.Exists(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,Tiefenmodell))&&!File.Exists(Path.Combine(pfad,Tiefenmodell)))body.Children.Add(modell);
        var zeile=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
        var nein=new Button{Content="Abbrechen",IsCancel=true,Padding=new Thickness(18,9,18,9),Margin=new Thickness(0,0,12,0)};
        var ja=new Button{Content=File.Exists(ziel)?"Aktualisieren":"Installieren",Padding=new Thickness(22,9,22,9),FontWeight=FontWeights.SemiBold,Background=akzent,Foreground=basis};
        nein.Click+=delegate{w.Close();};
        ja.Click+=delegate{
            try{
                Kopieren(pfad);
                if(modell.IsChecked==true)ModellKopieren(pfad,AppDomain.CurrentDomain.BaseDirectory);
                if(aktiv.IsChecked==true)Process.Start(new ProcessStartInfo(ziel){Verb="install",UseShellExecute=true});
                else Process.Start(new ProcessStartInfo(ziel,"/c"){UseShellExecute=false});
                w.Close();
            }catch(OperationCanceledException){}catch(Exception e){
                MessageBox.Show(w,"Einrichtung nicht vollständig abgeschlossen. "+e.Message+"\nFalls die Datei schon vorhanden ist, kannst du sie per Rechtsklick konfigurieren oder installieren.","Lichtspielhaus");
            }
        };
        zeile.Children.Add(nein);zeile.Children.Add(ja);body.Children.Add(zeile);
        w.ShowDialog();return 0;
    }
 }
}
