using Reichsgilde.Core.Bauen;

namespace Reichsgilde;

/// <summary>Gedrehtes Rechteck in Weltmetern. Die Drehung wird einmal je Fläche ausgewertet.</summary>
internal readonly record struct BueschelSperre(double X, double Z, double HalbX, double HalbZ, double Drehung)
{
    private readonly double _c = Math.Cos(Drehung);
    private readonly double _s = Math.Sin(Drehung);

    public static bool Bebaut(Bauzustand zustand) => zustand != Bauzustand.Bauplatz;

    public bool Enthaelt(double x, double z)
    {
        var (dx, dz) = (x - X, z - Z);
        return Math.Abs(dx * _c - dz * _s) <= HalbX && Math.Abs(dx * _s + dz * _c) <= HalbZ;
    }

    // Das umschließende Rechteck reicht für die Vorauswahl, auch an Kachelgrenzen.
    public bool Beruehrt(int i, int j, double seite)
    {
        var rx = Math.Abs(_c) * HalbX + Math.Abs(_s) * HalbZ;
        var rz = Math.Abs(_s) * HalbX + Math.Abs(_c) * HalbZ;
        return X + rx >= i * seite && X - rx <= (i + 1) * seite
            && Z + rz >= j * seite && Z - rz <= (j + 1) * seite;
    }

    public static bool Gesperrt(BueschelSperre[] sperren, double x, double z)
    {
        foreach (var sperre in sperren)
            if (sperre.Enthaelt(x, z)) return true;
        return false;
    }
}
