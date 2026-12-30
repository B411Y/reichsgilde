namespace Reichsgilde.Core.Bauen;

/// <summary>
/// Ein gedrehtes Rechteck wie eine <see cref="Parzelle"/>: Ecke vorn links (<see cref="Ax"/>, <see cref="Az"/>), Einheitsvektor entlang der Straße
/// (<see cref="Rx"/>, <see cref="Rz"/>) und in die Tiefe von der Straße weg (<see cref="Tx"/>, <see cref="Tz"/>), Breite und Tiefe in Metern.
/// Für Häuser an der Front, die schräg stehen dürfen (Häuserzeilen PR 2). Rechnet nur mit + − × ÷ und <see cref="DetMathe.Atan2"/>.
/// </summary>
public readonly record struct Rechteck(double Ax, double Az, double Rx, double Rz, double Tx, double Tz, double Breite, double Tiefe)
{
    private const double Genauigkeit = 1e-6;

    /// <summary>Mitte der Fläche.</summary>
    public double X => Ax + Rx * Breite / 2 + Tx * Tiefe / 2;

    /// <summary>Mitte der Fläche.</summary>
    public double Z => Az + Rz * Breite / 2 + Tz * Tiefe / 2;

    /// <summary>Drehung in Grad (0 bis unter 360) wie Godot <c>Rotation.Y</c>: die Vorderseite zeigt zur Straße (−T).</summary>
    public double DrehungGrad
    {
        get
        {
            var g = DetMathe.Atan2(-Tx, -Tz) * 180 / Math.PI;
            return g < 0 ? g + 360 : g;
        }
    }

    /// <summary>Als Fläche des Bauwesens (Mitte, Breite an der Straße, Tiefe, Drehung).</summary>
    public Hausflaeche Flaeche => new(X, Z, Breite, Tiefe, DrehungGrad);

    /// <summary>Die vier Ecken (vorn links, vorn rechts, hinten rechts, hinten links).</summary>
    public (double X, double Z)[] Ecken() => new[]
    {
        (Ax, Az), (Ax + Rx * Breite, Az + Rz * Breite),
        (Ax + Rx * Breite + Tx * Tiefe, Az + Rz * Breite + Tz * Tiefe), (Ax + Tx * Tiefe, Az + Tz * Tiefe),
    };

    /// <summary>Das umschließende achsparallele Rechteck (x0, z0, x1, z1).</summary>
    public (double X0, double Z0, double X1, double Z1) Rahmen()
    {
        var e = Ecken();
        double x0 = e[0].X, x1 = e[0].X, z0 = e[0].Z, z1 = e[0].Z;
        for (var i = 1; i < 4; i++)
        {
            x0 = Math.Min(x0, e[i].X); x1 = Math.Max(x1, e[i].X);
            z0 = Math.Min(z0, e[i].Z); z1 = Math.Max(z1, e[i].Z);
        }
        return (x0, z0, x1, z1);
    }

    /// <summary>Der Punkt bei <paramref name="u"/> Metern entlang und <paramref name="t"/> Metern in die Tiefe (von der Ecke vorn links).</summary>
    public (double X, double Z) Punkt(double u, double t) => (Ax + Rx * u + Tx * t, Az + Rz * u + Tz * t);

    /// <summary>Liegt der Punkt in der Fläche (nicht nur auf ihrem Rand)?</summary>
    public bool Enthaelt(double x, double z)
    {
        var u = (x - Ax) * Rx + (z - Az) * Rz;
        var t = (x - Ax) * Tx + (z - Az) * Tz;
        return u > Genauigkeit && u < Breite - Genauigkeit && t > Genauigkeit && t < Tiefe - Genauigkeit;
    }

    /// <summary>
    /// Überdecken sich die beiden Flächen? Berühren zählt nicht (Trennachsen-Test mit 1e-6 m Spiel – für achsparallele Rechtecke dasselbe wie
    /// <see cref="Grundriss.Ueberlappt"/>).
    /// </summary>
    public bool Ueberlappt(Rechteck o)
    {
        var a = Ecken();
        var b = o.Ecken();
        return !(Trennt(a, b, Rx, Rz) || Trennt(a, b, Tx, Tz) || Trennt(a, b, o.Rx, o.Rz) || Trennt(a, b, o.Tx, o.Tz));
    }

    private static bool Trennt((double X, double Z)[] a, (double X, double Z)[] b, double nx, double nz)
    {
        double amin = double.MaxValue, amax = double.MinValue, bmin = double.MaxValue, bmax = double.MinValue;
        for (var i = 0; i < 4; i++)
        {
            var pa = a[i].X * nx + a[i].Z * nz;
            var pb = b[i].X * nx + b[i].Z * nz;
            amin = Math.Min(amin, pa); amax = Math.Max(amax, pa);
            bmin = Math.Min(bmin, pb); bmax = Math.Max(bmax, pb);
        }
        return amax <= bmin + Genauigkeit || bmax <= amin + Genauigkeit;
    }

    /// <summary>Ein achsparalleler Grundriss als Rechteck (Vorderseite nach <see cref="Grundriss.Vorne"/>).</summary>
    public static Rechteck Von(Grundriss g)
    {
        var (vx, vz) = g.Vorne;
        var (tx, tz) = (-vx, -vz);       // in die Tiefe: weg von der Vorderseite
        var (rx, rz) = (-tz, tx);        // entlang der Vorderseite
        var ax = g.X + vx * g.Tiefe / 2 - rx * g.Breite / 2;
        var az = g.Z + vz * g.Tiefe / 2 - rz * g.Breite / 2;
        return new Rechteck(ax, az, rx, rz, tx, tz, g.Breite, g.Tiefe);
    }

    /// <summary>
    /// Der achsparallele Grundriss, der dieses Rechteck umschließt: Mitte wie das Rechteck, Drehung das nächste Viertel der Vorderseite (für Name,
    /// Lage und die festen Bauten der Karte; gleich dem Rechteck, wenn es achsparallel steht).
    /// </summary>
    public Grundriss Umschliessend()
    {
        var (x0, z0, x1, z1) = Rahmen();
        var drehung = Grundriss.DrehungZu(-Tx, -Tz);
        var (bx, bz) = (x1 - x0, z1 - z0);
        return drehung % 2 == 1
            ? new Grundriss((x0 + x1) / 2, (z0 + z1) / 2, bz, bx, drehung)
            : new Grundriss((x0 + x1) / 2, (z0 + z1) / 2, bx, bz, drehung);
    }
}
