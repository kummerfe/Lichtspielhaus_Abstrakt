using System.IO;
using System.IO.Compression;

// Build tool only. The installed screensaver contains both compressed resources.
internal static class Ressourcen {
    static void Main(string[] args){
        foreach(string name in args.Length==0?new[]{"Fenster.xaml","Hilfe.xml"}:args)
            using(var src=File.OpenRead(name))
            using(var dst=new GZipStream(File.Create(name+".gz"),CompressionMode.Compress))
                src.CopyTo(dst);
    }
}
