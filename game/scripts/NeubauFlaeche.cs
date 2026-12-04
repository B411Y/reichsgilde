using System.Text.RegularExpressions;

namespace Reichsgilde;

/// <summary>
/// Die belegte Grundfläche der Neubau-Wohnhäuser Stadtpalais (Stufe 4, 12 x 10 m) und Stadthof (Stufe 5, 16 x 14 m), ohne Godot (für <c>NeubauFlaecheTests</c>).
/// Darauf stehen weder Gras noch Büschel noch Bodenpflanzen der Natur (Stadtansicht.Neubau.cs): Das Modell steht auf dem Platz, die Pflanzen wurden vorher gestreut.
/// </summary>
public static class NeubauFlaeche
{
    /// <summary>Breite und Tiefe in Metern nach dem Dateinamen („…_s4_g1“, „…_s5_g1“); null für alle anderen Häuser.</summary>
    public static (double Breite, double Tiefe)? Groesse(string datei)
    {
        var m = Regex.Match(datei, "_s([45])_g\\d+$");
        return !m.Success ? null : m.Groups[1].Value == "4" ? (12, 10) : (16, 14);
    }

    /// <summary>Liegt der Punkt (x, z) in der Fläche um die Mitte (mx, mz), um die Hochachse gedreht wie <c>Rotation.Y</c> (Bogenmaß), samt Rand in Metern?</summary>
    public static bool Enthaelt((double Breite, double Tiefe) groesse, double mx, double mz, double drehung, double x, double z, double rand = 0.3)
    {
        var (dx, dz) = (x - mx, z - mz);
        var (c, s) = (Math.Cos(drehung), Math.Sin(drehung));
        var (lx, lz) = (dx * c - dz * s, dx * s + dz * c);
        return Math.Abs(lx) <= groesse.Breite / 2 + rand && Math.Abs(lz) <= groesse.Tiefe / 2 + rand;
    }
}
