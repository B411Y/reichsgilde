using Reichsgilde.Core.Dynastie;

namespace Reichsgilde;

/// <summary>
/// Kleiderfarben des Hauses im Charaktereditor (Nutzer, 23.12.2026): die Hauptfarbe des Wappens für Obergewand und Rock, die Zweitfarbe für
/// Borten und Säume. Quelle ist dieselbe wie beim Wandbehang: <see cref="Wappen.Palettenfarbe"/> und die Töne der Färberei aus
/// <see cref="Behangfarbe"/>. Silber hat dort keine Farbe und wird zu heller, ungefärbter Wolle. Ohne Godot, damit <c>GewandfarbeTests</c> es prüfen kann.
/// </summary>
public static class Gewandfarbe
{
    /// <summary>Ungefärbte Wolle für Silber (sRGB).</summary>
    public const string Naturwolle = "#c9c1ae";

    /// <summary>So weit liegen Gewand und Borte in der Helligkeit (sRGB, 0–1) oder im Farbton mindestens auseinander.</summary>
    public const float Mindestabstand = 0.20f;

    public static (float R, float G, float B) Wolle(Tinktur t)
    {
        if (Wappen.Palettenfarbe(t) is not { } haus) return Behangfarbe.Lesen(Naturwolle);
        var (r, g, b) = Behangfarbe.Lesen(haus);
        return Behangfarbe.Behang(r, g, b);
    }

    /// <summary>Gewand und Borte zu einem Wappen (sRGB, 0–1). Liegen beide Töne zu nah beieinander, wird die Borte dunkler wie der Behangsaum, bei dunklem Gewand heller.</summary>
    public static ((float R, float G, float B) Gewand, (float R, float G, float B) Borte) Zu(Wappen wappen)
    {
        var (gewand, borte) = (Wolle(wappen.Farbe1), Wolle(wappen.Farbe2));
        if (Abstand(gewand, borte) >= Mindestabstand) return (gewand, borte);
        borte = Helligkeit(gewand) > 0.30f
            ? (borte.R * Behangfarbe.SaumFaktor, borte.G * Behangfarbe.SaumFaktor, borte.B * Behangfarbe.SaumFaktor)
            : (borte.R + (1 - borte.R) * 0.35f, borte.G + (1 - borte.G) * 0.35f, borte.B + (1 - borte.B) * 0.35f);
        return (gewand, borte);
    }

    public static float Helligkeit((float R, float G, float B) f) => 0.299f * f.R + 0.587f * f.G + 0.114f * f.B;

    public static float Abstand((float R, float G, float B) a, (float R, float G, float B) b) =>
        MathF.Sqrt((a.R - b.R) * (a.R - b.R) + (a.G - b.G) * (a.G - b.G) + (a.B - b.B) * (a.B - b.B));
}
