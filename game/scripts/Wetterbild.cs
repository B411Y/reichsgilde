namespace Reichsgilde;

/// <summary>
/// Regeln für Stoffe mit eigenem Bild an Gebäuden (Kölner Dom, Schmieden): Sie bekommen Schnee und Nässe wie die übrigen Häuser, über eine Fassung von
/// <c>oberflaeche.gdshader</c> mit ihrem Bild (<c>EIGENES_BILD</c>, <see cref="T:Reichsgilde.Oberflaechendetails"/>). Kennt Godot nicht (WetterbildTests.cs).
/// </summary>
public static class Wetterbild
{
    /// <summary>
    /// Metaangabe am Stoff eines Gebäudes, das draußen steht. Nur mit ihr ersetzt <c>Oberflaechendetails</c> einen Stoff mit Bild: Gesichter, Tiere,
    /// Bücher und Möbel haben auch Bilder und behalten ihren Stoff. Kopien (<c>Duplicate</c>) erben die Angabe.
    /// </summary>
    public const string Merkmal = "rg_wetterbild";

    /// <summary>
    /// Die Sandsteinquader der Schmiede bekommen im Spiel eine Höhenkarte und bleiben darum ohne Schnee. Der Stoff der Datei hat sie noch nicht:
    /// Er bekommt das Merkmal nie, sonst hätten Kaminköpfe und Stufen im Rohbau Schnee und verlören ihn beim Fertigwerden.
    /// </summary>
    public const string Quader = "Schmied_Sand";

    /// <summary>Die Modelle, deren Stoffe das Merkmal bekommen.</summary>
    public static bool Gebaeude(string datei) => datei.StartsWith("gebaeude/", StringComparison.Ordinal);

    /// <summary>
    /// Kann die Fassung mit Bild den Stoff zeichnen? Der Shader ist undurchsichtig und doppelseitig, leuchtet nicht und rechnet keine Parallaxe
    /// (die Sandsteinquader der Schmiede behalten darum ihren Stoff).
    /// </summary>
    public static bool Geeignet(bool undurchsichtig, bool leuchtet, bool doppelseitig, bool hoehenkarte) =>
        undurchsichtig && !leuchtet && doppelseitig && !hoehenkarte;

    /// <summary>
    /// Merkt sich <c>Oberflaechendetails.Ableiten</c> das Ergebnis zu diesem Ausgangsstoff? Reine Shader-Stoffe (<paramref name="grundstoff"/> falsch) nie: Zu ihnen
    /// gibt es nichts abzuleiten, und der Speicher hielte sie bis zum Ende der Stadt fest. Ein Bild ohne Merkmal auch nicht: Der Raum kann denselben Stoff
    /// zeigen, bevor das Haus draußen ihn kennzeichnet (Stadtansicht.Modelle.cs).
    /// </summary>
    public static bool Merken(bool grundstoff, bool erzeugt, bool bild, bool merkmal) => grundstoff && (erzeugt || !bild || merkmal);

    /// <summary>Die Schicht der Material-Bibliothek, deren Dachdeckung der Schnee folgt; null = der Stoff ist keine Deckung (es zählt nur die Neigung).</summary>
    public static string? Schicht(string stoff) => stoff switch
    {
        "Schmied_Ton" or "Schmied_Brand" => "Dachziegel",
        "Schiefer" => "Schiefer",
        _ => null,
    };
}
