using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Wertigkeit einer Ware für die Oberfläche (Rahmenfarbe, Tooltip): abgeleitet aus den Werkstätten, kein Datenfeld, nichts im Spielstand.
/// Ohne Godot, damit die Tests sie nutzen (WarenwertigkeitTests.cs).
/// </summary>
public static class Warenwertigkeit
{
    /// <summary>
    /// 0 schlicht (keine Werkstatt stellt sie her), 1 gut, 2 edel, 3 kostbar: die kleinste Stufe aller Betriebe, die die Ware als Produkt führen.
    /// Einzige Ausnahme ist Gold: nur am Markt zu kaufen und trotzdem kostbar (Nutzer 23.12.2026).
    /// </summary>
    public static int Stufe(Wirtschaftsdaten daten, string ware) =>
        ware == "Gold" ? 3 : daten.Betriebsarten.Values.Where(a => a.Produkte.Contains(ware)).Select(a => a.Stufe).DefaultIfEmpty(0).Min();

    public static string Wort(int stufe) => stufe switch { 1 => "Gut", 2 => "Edel", 3 => "Kostbar", _ => "Schlicht" };

    /// <summary>Dateiname des Warenbilds unter <c>assets/oberflaeche/waren/</c>.</summary>
    public static string Dateiname(string ware) =>
        "ware_" + Schluessel(ware) + ".webp";

    /// <summary>Der Warenname in Dateinamen: klein, Umlaute umschrieben, Leerzeichen als Unterstrich.</summary>
    public static string Schluessel(string ware) =>
        ware.ToLowerInvariant().Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss").Replace(' ', '_');
}
