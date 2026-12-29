using System.Reflection;
using Lichtspielhaus;

[assembly:AssemblyProduct(Edition.Produkt)]
[assembly:AssemblyVersion(Edition.Dateiversion)]
[assembly:AssemblyFileVersion(Edition.Dateiversion)]
#if SETUP
[assembly:AssemblyTitle(Edition.Titel+" – Einrichtung")]
#else
[assembly:AssemblyTitle(Edition.Titel)]
#endif

namespace Lichtspielhaus {
 internal static class Edition {
    // Der Produktname kennzeichnet auch ältere Installationen beim Aktualisieren.
    internal const string Produkt="Lichtspielhaus abstrakt";
    internal const string Nummer="0.1.4";
    internal const string Dateiversion=Nummer+".0";
    internal const string Bezeichnung=Nummer+" – Curtain Up";
    internal const string Titel=Produkt+" "+Bezeichnung;
 }
}
