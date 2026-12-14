using System.Numerics;
using Reichsgilde.Core.Dynastie;

namespace Reichsgilde;

/// <summary>Farbtafel der Darstellung in sRGB. Die beiden Achsen sind die Haarwerte des Kerns.</summary>
internal static class Haarpalette
{
    // RGB 0–255. Der Rotanteil verschiebt Braun in Richtung Kupfer. Bei Blond ist der
    // sichtbare Honigton aus dem H4-Klicktest maßgebend (Kinn 41d etwa 176/136/82).
    private static readonly (int Hell, Vector3 Asch, Vector3 Kupfer)[] Naturtoene =
    {
        (0,   new(51, 46, 41),    new(66, 41, 31)),
        (75,  new(89, 75, 60),    new(117, 67, 43)),
        (110, new(111, 94, 74),   new(137, 74, 47)),
        (175, new(176, 136, 82),  new(176, 111, 72)),
        (255, new(214, 204, 181), new(209, 168, 128)),
    };

    public static Vector3 Srgb(Bartfarbe wert)
    {
        var i = 1;
        while (i < Naturtoene.Length - 1 && wert.Helligkeit > Naturtoene[i].Hell) i++;
        var a = Naturtoene[i - 1];
        var b = Naturtoene[i];
        var t = (wert.Helligkeit - a.Hell) / (float)(b.Hell - a.Hell);
        return Vector3.Lerp(Vector3.Lerp(a.Asch, b.Asch, t), Vector3.Lerp(a.Kupfer, b.Kupfer, t), wert.Rot / 255f) / 255f;
    }
}
