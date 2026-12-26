namespace Reichsgilde;

/// <summary>Wann das Vorwärmen hinter dem Ladebild aufhört (Hauptszene.ErsteBilderAbwarten). Ohne Godot, damit ein Test es prüft (VorwaermregelTests.cs).</summary>
public static class Vorwaermregel
{
    /// <summary>
    /// In diesem Bild, gezählt ab 0, entstehen Vögel, Tiere und die Pipelines der ersten Baustelle. Vorher ist nie Schluss: Sonst holt es das laufende Spiel
    /// nach und steht dabei auf langsamen Rechnern mehrere Sekunden (25.12.2026).
    /// </summary>
    public const int Pflichtbild = 2;

    /// <summary>So viele Millisekunden wärmt das Spiel höchstens vor, sobald das Pflichtbild gezeigt ist.</summary>
    public const int Geduld = 5000;

    /// <param name="bild">Das eben gezeigte Bild, gezählt ab 0.</param>
    /// <param name="ruhig">So viele kurze Bilder gab es zuletzt in Folge.</param>
    /// <param name="vergangen">Millisekunden seit dem Beginn des Vorwärmens.</param>
    public static bool Fertig(int bild, int ruhig, ulong vergangen) => ruhig >= 3 || (bild >= Pflichtbild && vergangen > Geduld);
}
