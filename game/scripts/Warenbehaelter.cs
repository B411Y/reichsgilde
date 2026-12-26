using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Worin eine Ware im Lager eines Raummodells liegt: Reisekiste oder Nagelkiste mit eingebranntem Zeichen, sonst der farbige Quader wie bisher. Die Kiste folgt
/// der <see cref="Warenwertigkeit.Stufe"/>. Eine Kiste bekommt nur, wessen Zeichenbild (<c>brand_&lt;ware&gt;.png</c>) vorhanden ist; eine Warenliste gibt es
/// nicht. Ohne Godot, damit die Tests sie nutzen (WarenbehaelterTests.cs). Die Netze stellt <c>Stadtansicht.Warenkisten.cs</c> auf.
/// </summary>
/// <param name="Name">Anfang der Modelldateien unter <c>assets/modelle/innen/</c>, leer beim Quader.</param>
/// <param name="Lage">Höhe einer Lage im Stapel (Meter).</param>
/// <param name="Sockel">Höhe der Mitte der untersten Kiste über dem Boden (Meter).</param>
public sealed record Warenbehaelter(string Name, float Lage, float Sockel)
{
    /// <summary>Der farbige Quader: 42 cm hoch, mit 4 cm Luft je Lage.</summary>
    public static readonly Warenbehaelter Quader = new("", 0.46f, 0.23f);

    /// <summary>Die verschnürte Kiste der schlichten Waren (Stufe 0); die Kisten stehen ohne Luft aufeinander.</summary>
    public static readonly Warenbehaelter Reisekiste = new("reisekiste", 0.42f, 0.21f);

    /// <summary>Die Nagelkiste der guten Waren (Stufe 1).</summary>
    public static readonly Warenbehaelter Nagelkiste = new("nagelkiste", 0.42f, 0.21f);

    private const string Ordner = "res://assets/modelle/innen/";

    /// <summary>Behälter einer Ware; <paramref name="vorhanden"/> sagt, ob es eine Datei (<c>res://…</c>) gibt. Fehlt eine, bleibt es beim Quader.</summary>
    public static Warenbehaelter Fuer(Wirtschaftsdaten daten, string ware, Func<string, bool> vorhanden)
    {
        if (ware == "Eisen") return Quader; // kommt als Stangenbündel, nicht in Kisten (Nutzer 26.12.2026)
        var kiste = Warenwertigkeit.Stufe(daten, ware) switch
        {
            0 => Reisekiste,
            1 => Nagelkiste,
            _ => Quader, // Eichenkiste (2) und Truhe (3) sind noch nicht eingebaut
        };
        return kiste.HatModell && kiste.Dateien(ware).All(vorhanden) ? kiste : Quader;
    }

    public bool HatModell => Name != "";

    /// <summary>Modell für <c>Stadtansicht.Modell</c> (ohne Ordner und Endung): <c>a</c> und <c>b</c> sind die Farbfassungen, <c>fern</c> die beiden Fernstufen.</summary>
    public string Modell(string teil) => $"innen/{Name}_{teil}";

    /// <summary>Das Brandzeichen einer Ware (Farbe und Deckung).</summary>
    public static string Zeichen(string ware) => $"{Ordner}brand_{Warenwertigkeit.Schluessel(ware)}.png";

    /// <summary>Die Normalkarte dazu: der Brand liegt vertieft im Holz.</summary>
    public static string ZeichenNormale(string ware) => $"{Ordner}brand_{Warenwertigkeit.Schluessel(ware)}_normal.png";

    /// <summary>Alles, was es für eine Kiste dieser Ware geben muss.</summary>
    public IEnumerable<string> Dateien(string ware) =>
        new[] { Zeichen(ware), ZeichenNormale(ware) }.Concat(new[] { "a", "b", "fern" }.Select(teil => $"res://assets/modelle/{Modell(teil)}.glb"));

    /// <summary>Höhe der Mitte der Kiste <paramref name="lage"/> (0 = unterste) über dem Boden.</summary>
    public float Mitte(int lage) => Sockel + lage * Lage;

    /// <summary>Höhe des Schilds über einem Stapel aus so vielen Kisten.</summary>
    public float Schild(int kisten) => 0.55f + kisten * Lage;

    /// <summary>Farbfassung (0 oder 1) fest nach Lagerplatz und Lage: Übereinander und nebeneinander wechselt sie, ohne Zufall.</summary>
    public static int Fassung(int platz, int lage) => (platz + lage) % 2;
}
