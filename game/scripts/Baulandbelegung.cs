using Reichsgilde.Core.Bauen;

namespace Reichsgilde;

/// <summary>
/// Welche Gartenkästen des freien Baulands unter oder dicht an einem Haus liegen (Stadtansicht.Bauland.cs). Nach Bau oder Abriss wird nur neu geprüft, was die
/// geänderten Flächen berühren; das Ergebnis ist dasselbe wie die Prüfung aller Kästen. Ohne Godot, damit ein Test es prüfen kann (BaulandbelegungTests.cs).
/// </summary>
public static class Baulandbelegung
{
    /// <summary>Eine belegte Fläche: Mitte, Drehung um die Hochachse (Bogenmaß) und halbe Größe in Metern.</summary>
    public readonly record struct Flaeche(float X, float Z, float Drehung, float HalbX, float HalbZ);

    /// <summary>So viel Abstand (Meter) zu einem Haus bleibt für Gärten frei.</summary>
    private const float Abstand = 1.2f;

    /// <summary>Liegt das Haus (um <see cref="Abstand"/> vergrößert) auf dem Kasten? Geprüft werden die Mitte, die Ecken und die Mitte des Hauses.</summary>
    public static bool Beruehrt(Fuellkasten kasten, Flaeche haus)
    {
        var (mx, mz) = kasten.Mitte;
        var (hx, hz) = (kasten.Breite * Restflaechenfuellung.Raster / 2, kasten.Tiefe * Restflaechenfuellung.Raster / 2);
        var (c, sn) = (MathF.Cos(haus.Drehung), MathF.Sin(haus.Drehung));
        bool Drin(double x, double z)
        {
            var (dx, dz) = ((float)x - haus.X, (float)z - haus.Z);
            return MathF.Abs(dx * c - dz * sn) <= haus.HalbX + Abstand && MathF.Abs(dx * sn + dz * c) <= haus.HalbZ + Abstand;
        }
        return Drin(mx, mz) || Drin(mx - hx, mz - hz) || Drin(mx + hx, mz - hz) || Drin(mx - hx, mz + hz) || Drin(mx + hx, mz + hz)
            || (MathF.Abs(haus.X - (float)mx) <= hx && MathF.Abs(haus.Z - (float)mz) <= hz);
    }

    public static bool Belegt(Fuellkasten kasten, IReadOnlyList<Flaeche> haeuser)
    {
        foreach (var haus in haeuser)
            if (Beruehrt(kasten, haus)) return true;
        return false;
    }

    /// <summary>Was dazugekommen oder weggefallen ist (gleiche Flächen zählen einzeln, die Reihenfolge ist egal).</summary>
    public static List<Flaeche> Unterschied(IReadOnlyList<Flaeche> vorher, IReadOnlyList<Flaeche> jetzt)
    {
        var zahl = new Dictionary<Flaeche, int>();
        foreach (var f in vorher) zahl[f] = zahl.GetValueOrDefault(f) - 1;
        foreach (var f in jetzt) zahl[f] = zahl.GetValueOrDefault(f) + 1;
        return zahl.Where(z => z.Value != 0).Select(z => z.Key).ToList();
    }
}
