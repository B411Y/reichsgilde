using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;

namespace Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Wo auf einer Fahrt ein Überfall geschieht (Nutzer 21.12.2026, UE-1 = A: „Überfälle werden nicht direkt an den Tormauern gemacht … sondern eher
/// weiter draußen im Umland“). Recherche `Austausch/n4/begleitschutz/ueberfallort/RECHERCHE.md`: mindestens eine Bogenschussweite vor der Mauer
/// (Langbogen rund 229 m, im Kartenmaßstab Köln etwa 1 : 9,65 also 25 Spielmeter Luftlinie), auf offener Straße bei zwei Dritteln des Außenwegs.
///
///   • Fahrt aus der Stadt hinaus: das Tor ist der erste Meter außerhalb der Mauer; die Stelle liegt bei zwei Dritteln des Weges vom Tor zum Ziel,
///     weiter draußen, bis jede Mauer mindestens <see cref="MauerAbstand"/> entfernt ist, spätestens <see cref="VorDemZiel"/> vor dem Ziel.
///   • Fahrt in die Stadt hinein: dasselbe rückwärts (die Stelle liegt draußen, bevor der Karren das Tor erreicht).
///   • Fahrt ganz draußen (Umland ↔ Umland, Hafen vor der Mauer) oder ohne Mauer: auf halber Strecke.
///
/// Rechnet nur mit der Geometrie (deterministisch, keine Zufallszahl). Ergebnis ist der Anteil der Weglänge (0 = Start, 1 = Ziel).
/// </summary>
public static class Ueberfallstelle
{
    /// <summary>Mindestabstand (Spielmeter Luftlinie) der Stelle zu jeder Stadtmauer.</summary>
    public const double MauerAbstand = 25;

    /// <summary>Anteil des Außenwegs (vom Tor zum Ziel bzw. vom Start zum Tor), bei dem die Stelle auf offener Straße liegt.</summary>
    public const double AnteilAussenweg = 2.0 / 3.0;

    /// <summary>So weit (Meter Weg) vor dem Ziel bzw. hinter dem Start liegt die Stelle mindestens.</summary>
    public const double VorDemZiel = 5;

    /// <summary>Schrittweite der Suche (Meter).</summary>
    private const double Schritt = 1;

    /// <summary>
    /// Anteil der Weglänge (0 = Start, 1 = Ziel), bei dem der Karren auf diesem Weg überfallen wird. <paramref name="punkte"/> in Fahrtrichtung,
    /// <paramref name="mauern"/> die Stadtmauern der Karte. Ohne brauchbaren Weg 0 (der Wurf fällt gleich bei der Abfahrt, wie früher).
    /// </summary>
    public static double Anteil(IReadOnlyList<Kartenort>? punkte, IReadOnlyList<Kartenmauer> mauern)
    {
        if (punkte is null || punkte.Count < 2) return 0;
        var laengen = new double[punkte.Count];
        for (var i = 1; i < punkte.Count; i++)
        {
            var (dx, dz) = (punkte[i].X - punkte[i - 1].X, punkte[i].Z - punkte[i - 1].Z);
            laengen[i] = laengen[i - 1] + Math.Sqrt(dx * dx + dz * dz);
        }
        var gesamt = laengen[^1];
        if (gesamt <= 0) return 0;
        var flaechen = mauern.Where(m => m.Linie.Count >= 3).Select(m => (IReadOnlyList<double[]>)m.Linie).ToList();
        if (flaechen.Count == 0) return 0.5;

        Kartenort Punkt(double meter)
        {
            meter = Math.Clamp(meter, 0, gesamt);
            var i = 1;
            while (i < laengen.Length - 1 && laengen[i] < meter) i++;
            var stueck = laengen[i] - laengen[i - 1];
            var t = stueck > 0 ? (meter - laengen[i - 1]) / stueck : 0;
            return new Kartenort(punkte[i - 1].X + t * (punkte[i].X - punkte[i - 1].X), punkte[i - 1].Z + t * (punkte[i].Z - punkte[i - 1].Z));
        }
        bool Drinnen(double meter) { var p = Punkt(meter); return flaechen.Any(f => Geometrie.ImVieleck(p.X, p.Z, f)); }
        double Abstand(double meter)
        {
            var p = Punkt(meter);
            var best = double.PositiveInfinity;
            foreach (var m in mauern)
            {
                var n = m.Linie.Count;
                var kanten = m.Geschlossen || n >= 3 ? n : n - 1;
                for (var k = 0; k < kanten; k++)
                {
                    var (a, b) = (m.Linie[k], m.Linie[(k + 1) % n]);
                    best = Math.Min(best, Geometrie.AbstandZurStrecke(p.X, p.Z, a[0], a[1], b[0], b[1]));
                }
            }
            return best;
        }

        var startDrinnen = Drinnen(0);
        var zielDrinnen = Drinnen(gesamt);
        if (startDrinnen == zielDrinnen) return 0.5; // ganz draußen (oder ganz drinnen): halbe Strecke

        // Meter vom Ende der Stadt aus gezählt (hinaus: ab Start, hinein: ab Ziel rückwärts)
        double Ort(double vonDerStadt) => startDrinnen ? vonDerStadt : gesamt - vonDerStadt;
        double tor = 0;
        while (tor < gesamt && Drinnen(Ort(tor))) tor += Schritt;
        var aussen = gesamt - tor;
        var spaetestens = Math.Max(tor, gesamt - Math.Min(VorDemZiel, aussen / 2));
        var stelle = Math.Min(tor + aussen * AnteilAussenweg, spaetestens);
        while (stelle < spaetestens && Abstand(Ort(stelle)) < MauerAbstand) stelle = Math.Min(stelle + Schritt, spaetestens);
        return Ort(stelle) / gesamt;
    }
}
