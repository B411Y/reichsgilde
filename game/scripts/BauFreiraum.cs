using KernRechteck = Reichsgilde.Core.Bauen.Rechteck; // die Darstellung hat ein eigenes „Rechteck“

namespace Reichsgilde;

/// <summary>
/// Ist neben einer Baustelle Platz, damit das Gerüst weiter hinausrücken kann (S2-24)? Der Streifen, den es zusätzlich braucht, darf nichts berühren:
/// kein Nachbargrundstück, keinen Weg, keinen Garten, keine Mauer und kein kleines Hindernis. Alles sind gedrehte Rechtecke im Stadtraum; ohne Godot, damit ein Test es prüfen kann.
/// </summary>
internal static class BauFreiraum
{
    // seite: 0 vorn (+Z), 3 links (−X) des Gebäudes, wie bei BauStellen. mitte, quer, tief: Mitte des Umrisses und seine Achsen (X und Z des Gebäudes) im Stadtraum, samt Streckung.
    // Der Streifen beginnt an der heutigen Gerüstlinie und ist so breit, wie sie hinausrückt. An seinen Enden bleibt die Zugabe des Umrisses weg:
    // Was dort steht, berührt schon die heutige Linie (in Köln stoßen die Grundstücke so dicht aneinander).
    private const double Zugabe = 0.45; // Umriss gegen Modellmaß, wie in Stadtansicht.S2.cs

    public static KernRechteck Streifen(int seite, (double X, double Z) mitte, (double X, double Z) quer, (double X, double Z) tief, double breite, double tiefe, double weiter)
    {
        double lq = Math.Sqrt(quer.X * quer.X + quer.Z * quer.Z), lt = Math.Sqrt(tief.X * tief.X + tief.Z * tief.Z);
        var (qx, qz, tx, tz) = (quer.X / lq, quer.Z / lq, tief.X / lt, tief.Z / lt);
        double b = breite * lq, t = tiefe * lt, lang = seite == 0 ? b - Zugabe * lq : t - Zugabe * lt;
        return seite == 0
            ? new(mitte.X - qx * lang / 2 + tx * t / 2, mitte.Z - qz * lang / 2 + tz * t / 2, qx, qz, tx, tz, lang, weiter * lt)
            : new(mitte.X - qx * (b / 2 + weiter * lq) - tx * lang / 2, mitte.Z - qz * (b / 2 + weiter * lq) - tz * lang / 2, qx, qz, tx, tz, weiter * lq, lang);
    }

    // Mitte, zwei Einheitsachsen und halbe Maße.
    public static KernRechteck Um(double x, double z, double ax, double az, double bx, double bz, double halbA, double halbB) =>
        new(x - ax * halbA - bx * halbB, z - az * halbA - bz * halbB, ax, az, bx, bz, 2 * halbA, 2 * halbB);

    // Ein gerades Wegstück mit seiner halben Breite.
    public static KernRechteck Strecke(double ax, double az, double bx, double bz, double halb)
    {
        double dx = bx - ax, dz = bz - az, l = Math.Sqrt(dx * dx + dz * dz);
        if (l < 1e-6) return Um(ax, az, 1, 0, 0, 1, halb, halb);
        return Um((ax + bx) / 2, (az + bz) / 2, dx / l, dz / l, -dz / l, dx / l, l / 2, halb);
    }

    // Was im Weg ist, sonst null. Worin die Mitte des Gebäudes liegt, ist es selbst oder sein eigenes Grundstück.
    public static string? ImWeg(KernRechteck streifen, (double X, double Z) mitte, IEnumerable<(string Art, KernRechteck Flaeche)> hindernisse)
    {
        foreach (var (art, f) in hindernisse)
            if (f.Ueberlappt(streifen) && !Enthaelt(f, mitte)) return art;
        return null;
    }

    /// <summary>So viel tiefer (Meter) als am Haus darf der Boden im Streifen liegen; darunter hingen die Pfosten sichtbar in der Luft.</summary>
    public const double HangHoechstens = 0.05;

    // Fällt der Boden im Streifen ab (Hang neben dem Haussockel)? fuss: Höhe, auf der das Haus und das Gerüst stehen; geprüft wird mindestens jeden Meter.
    public static bool AmHang(KernRechteck streifen, double fuss, Func<double, double, double> boden)
    {
        int nu = Math.Max(1, (int)Math.Ceiling(streifen.Breite)), nt = Math.Max(1, (int)Math.Ceiling(streifen.Tiefe));
        for (var i = 0; i <= nu; i++)
            for (var k = 0; k <= nt; k++)
            {
                var (x, z) = streifen.Punkt(streifen.Breite * i / nu, streifen.Tiefe * k / nt);
                if (fuss - boden(x, z) > HangHoechstens) return true;
            }
        return false;
    }

    private static bool Enthaelt(KernRechteck f, (double X, double Z) p)
    {
        double dx = p.X - f.Ax, dz = p.Z - f.Az, u = dx * f.Rx + dz * f.Rz, t = dx * f.Tx + dz * f.Tz;
        return u >= 0 && u <= f.Breite && t >= 0 && t <= f.Tiefe;
    }
}
