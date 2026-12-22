using Reichsgilde.Core.Dynastie;

namespace Reichsgilde;

// ═════════════════════════════════════════════════════════════════════════════
//  Versehrungen an Figur und Porträt (VS-1, reine Logik ohne Godot – VersehrungsbildTests übersetzt die Datei mit)
//
//  Der Kern liefert je Person ein Versehrungsbild (Familienbuch.Versehrungsbild). Hier entsteht daraus, was die Darstellung anbaut:
//  Beinverband (solange der Bruch heilt), Augenklappe, Hinken – je mit Seite. Dazu die Bildprobe für Entwickler
//  (--versehrungsbild, --versehrungsseite): ein gestelltes Bild für eine Person, nur Darstellung, nichts im Spielstand.
// ═════════════════════════════════════════════════════════════════════════════

/// <summary>Was die Darstellung an einer Figur anbaut; <c>null</c> = nichts an diesem Teil.</summary>
public sealed record Versehrungsanbau(Koerperseite? Verband, Koerperseite? Klappe, Koerperseite? Hinken)
{
    public static readonly Versehrungsanbau Keiner = new(null, null, null);
    public bool IstLeer => Verband is null && Klappe is null && Hinken is null;
}

public static class Versehrungsdarstellung
{
    /// <summary>Die Werte von <c>--versehrungsbild</c>.</summary>
    public static readonly string[] Bildproben = { "vorher", "bruch", "geheilt", "lahm", "klappe", "reihe" };

    /// <summary>
    /// Das gestellte Bild der Entwickler-Bildprobe: „vorher“ und „geheilt“ (beim Medicus) leer, „bruch“ mit Verband, „lahm“ hinkend,
    /// „klappe“ mit Augenklappe – alles auf der Seite <paramref name="seite"/> („links“, „rechts“, sonst links). Unbekannter Wert: null (keine Probe).
    /// </summary>
    public static Versehrungsbild? Bildprobe(string? wert, string? seite)
    {
        if (wert is null || Array.IndexOf(Bildproben, wert) < 0) return null;
        var s = seite == "rechts" ? Koerperseite.Rechts : Koerperseite.Links;
        return wert switch
        {
            "bruch" => new Versehrungsbild(false, false, false, false, false, s, s, s, new Bruchverband(0, 0, Versehrungsteil.Bein, s)),
            "lahm" => new Versehrungsbild(false, false, false, true, false, s, s, s, null),
            "klappe" => new Versehrungsbild(false, false, true, false, false, s, s, s, null),
            _ => new Versehrungsbild(false, false, false, false, false, s, s, s, null),
        };
    }

    /// <summary>
    /// <c>--versehrungsbild=reihe</c> (Prüfhilfe): die Zustände nebeneinander – gesund, Bruch (Verband), lahm (Hinken), Klappe –, alle auf der Seite
    /// <paramref name="seite"/>. „geheilt“ sieht aus wie gesund und bekommt keine eigene Figur.
    /// </summary>
    public static (string Name, Versehrungsbild Bild)[] Reihe(string? seite) => new[]
    {
        ("gesund", Bildprobe("vorher", seite)!), ("bruch", Bildprobe("bruch", seite)!), ("lahm", Bildprobe("lahm", seite)!), ("klappe", Bildprobe("klappe", seite)!),
    };

    /// <summary>Das Bild einer Person: die Bildprobe, wenn gesetzt, sonst das des Kerns (beim Öffnen bzw. Jahreswechsel neu gelesen).</summary>
    public static Versehrungsbild Lesen(Familienbuch buch, Person p, Versehrungsbild? probe = null) => probe ?? buch.Versehrungsbild(p);

    /// <summary>
    /// Was an der Figur sitzt: Verband nur, solange der Bruch heilt (Seite des Bruchs), Klappe an <see cref="Versehrungsbild.AugeSeite"/>,
    /// Hinken an <see cref="Versehrungsbild.BeinSeite"/>. Narbe, Brandmal und Hand bauen (noch) nichts an.
    /// </summary>
    public static Versehrungsanbau Anbau(Versehrungsbild? v) => v is null ? Versehrungsanbau.Keiner : new(
        v.Bruch?.Seite,
        v.Augenklappe ? v.AugeSeite : null,
        v.Hinken ? v.BeinSeite : null);
}
