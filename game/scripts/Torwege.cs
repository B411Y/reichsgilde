using System;
using System.Collections.Generic;
using System.Linq;

namespace Reichsgilde;

/// <summary>
/// Wege an den Stadttoren im Gassennetz der Darstellung (W-2, 19.12.2026): Beginnt ein Weg der Karte an einem Tor und führt schräg weiter (Greybox:
/// Abzweig zum Steinbruch am Felsenhang fast an der Westmauer entlang; Köln: Venloer und Bonner Straße), gingen die Passanten durch die Torflanke.
/// Für das Netz führt der Weg darum erst gerade durch den Bogen bis vor die Torburg und biegt dort ab. Die Karte selbst (Kern, Bauzonen, Fahrzeiten)
/// bleibt unverändert. Ohne Godot, damit die Tests es prüfen können.
/// </summary>
public static class Torwege
{
    /// <summary>So weit (Meter) vor bzw. hinter der Mauerlinie endet die Torburg samt Körperradius: Der Torbogen ist 9 m lang (Stadtansicht.Begehbarkeit.cs).</summary>
    public const float VorAussen = 5.5f;

    /// <summary>Halbe Breite des freien Bogens (Meter).</summary>
    public const float BogenHalb = 1.6f;

    /// <summary>So nah (Meter) muss ein Wegende am Torpunkt liegen, damit es als „am Tor“ gilt.</summary>
    const float AmTor = 0.5f;

    /// <summary>
    /// Die Linie eines Weges für das Netz: Liegt ein Ende an einem Tor und weicht der nächste Punkt seitlich weiter als der halbe Bogen ab, kommt
    /// dazwischen ein Punkt <see cref="VorAussen"/> gerade vor (bzw. hinter) dem Tor. <paramref name="tore"/>: Torpunkt und Richtung nach außen (Einheitsvektor).
    /// </summary>
    public static List<(float X, float Z)> Begradigen(IReadOnlyList<(float X, float Z)> linie, IReadOnlyList<(float X, float Z, float AussenX, float AussenZ)> tore)
    {
        var l = linie.ToList();
        if (l.Count < 2) return l;
        foreach (var tor in tore)
        {
            if (Abstand(l[0], tor) < AmTor && Zwischenpunkt(tor, l[1]) is { } vorn)
            {
                // Punkte einer weichen Kurve, die noch in der Torburg liegen, fallen weg: der Weg geht erst gerade hinaus
                while (l.Count > 2 && InDerBurg(tor, l[1])) l.RemoveAt(1);
                l.Insert(1, vorn);
            }
            if (Abstand(l[^1], tor) < AmTor && Zwischenpunkt(tor, l[^2]) is { } hinten)
            {
                while (l.Count > 2 && InDerBurg(tor, l[^2])) l.RemoveAt(l.Count - 2);
                l.Insert(l.Count - 1, hinten);
            }
        }
        return l;
    }

    /// <summary>Der Punkt gerade vor bzw. hinter dem Tor auf der Seite des Nachbarpunkts – null, wenn der Weg schon gerade durch den Bogen führt.</summary>
    static (float X, float Z)? Zwischenpunkt((float X, float Z, float AussenX, float AussenZ) tor, (float X, float Z) nachbar)
    {
        var (rx, rz) = (nachbar.X - tor.X, nachbar.Z - tor.Z);
        var laengs = rx * tor.AussenX + rz * tor.AussenZ;            // durch das Tor
        var quer = Math.Abs(-rx * tor.AussenZ + rz * tor.AussenX);  // entlang der Mauer
        if (quer <= BogenHalb / 2) return null;
        var seite = laengs >= 0 ? 1f : -1f;
        return (tor.X + tor.AussenX * seite * VorAussen, tor.Z + tor.AussenZ * seite * VorAussen);
    }

    /// <summary>Halbe Breite der Torburg entlang der Mauer (Meter).</summary>
    const float BurgHalb = 8f;

    /// <summary>Ob ein Punkt in der Torburg liegt (näher als <see cref="VorAussen"/> an der Mauerlinie und nicht weiter als die halbe Burg seitlich).</summary>
    static bool InDerBurg((float X, float Z, float AussenX, float AussenZ) tor, (float X, float Z) p)
    {
        var (rx, rz) = (p.X - tor.X, p.Z - tor.Z);
        return Math.Abs(rx * tor.AussenX + rz * tor.AussenZ) < VorAussen && Math.Abs(-rx * tor.AussenZ + rz * tor.AussenX) < BurgHalb;
    }

    static float Abstand((float X, float Z) p, (float X, float Z, float AussenX, float AussenZ) tor) =>
        MathF.Sqrt((p.X - tor.X) * (p.X - tor.X) + (p.Z - tor.Z) * (p.Z - tor.Z));
}
