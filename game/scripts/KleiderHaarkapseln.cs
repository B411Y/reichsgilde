using System.Numerics;

namespace Reichsgilde;

/// <summary>
/// Haar-Kollisionskapseln am Kragen je Körper. Die festen Werte in KleiderKatalog sind an den Menschen gemessen und liegen
/// im Kopfraum der Frisur. Hier wandern sie mit der Kragenlinie (kleidmass_&lt;id&gt;.json) auf den Zielkörper: Lage relativ zur
/// Kragenmitte, Maßstab nach der Halstiefe des Kragens. Kennt Godot nicht, damit die Tests sie prüfen können.
/// </summary>
internal static class KleiderHaarkapseln
{
    /// <summary>Sitz der Frisur auf dem Stufe-20-Körper: Ursprung des Kopfraums im Binderaum und sein Maßstab.</summary>
    internal readonly record struct Kopfsitz(Vector3 Ort, float Mass);

    /// <summary>Mitte zwischen vorderstem und hinterstem Punkt der Kragenlinie und die halbe Tiefe.</summary>
    internal static (Vector3 Mitte, float Tiefe) Kragen(Kleidmass m)
    {
        var l = m.KragenLinie;
        var vorn = new Vector3(l[0], l[1], l[2]);
        var hinten = new Vector3(l[96], l[97], l[98]);
        return ((vorn + hinten) * .5f, Math.Abs(vorn.Z - hinten.Z) * .5f);
    }

    internal static HaarKapsel[] Uebertragen(HaarKapsel[] kapseln, Kleidmass vorbild, Kopfsitz vorbildSitz, Kleidmass ziel, Kopfsitz zielSitz)
    {
        var (von, vonTiefe) = Kragen(vorbild);
        var (nach, nachTiefe) = Kragen(ziel);
        float s = nachTiefe / vonTiefe;
        Vector3 Ort(Vector3 p) => (nach + (vorbildSitz.Ort + p * vorbildSitz.Mass - von) * s - zielSitz.Ort) / zielSitz.Mass;
        return Array.ConvertAll(kapseln, k => new HaarKapsel(Ort(k.A), Ort(k.B), k.Radius * vorbildSitz.Mass * s / zielSitz.Mass));
    }
}
