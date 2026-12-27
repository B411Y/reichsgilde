using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;

namespace Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Abstand zwischen gebuchten Karren desselben Hofs auf dem Weg zwischen Hof und Platz (Regel 6 der <see cref="Marktbuchungen"/>). Auf dem Platz und in seinen Zufahrten gelten die
/// Fenster der Buchung; davor fuhren zwei Wagen vom selben Hof ineinander. Geprüft wird an den Punkten, die beide Fahrten gemeinsam haben:
/// • gleiche Richtung: Der hintere erreicht jeden gemeinsamen Punkt erst, wenn der vordere ihn ganz verlassen hat.
/// • Gegenrichtung: Auf der geraden Straße hat jeder seine Spur; an Straßenecken und am Hof, wo die Wagen ausschwenken, ist nur einer von beiden.
/// Alles folgt aus den Buchungen selbst, gespeichert wird nichts dazu.
/// </summary>
internal static class Hofabstand
{
    /// <summary>
    /// Luft in Metern: vor der Nase zum vorderen Wagen auf dem Weg hinaus und heim, dazu vor und hinter einer Ecke im Gegenverkehr. Pferdewagen brauchen mehr, weil ihr Bogen die Ecke
    /// abkürzt (rund 4 m); der große Wagen heim am meisten: Dort rollt der vordere langsam auf den Hof, während der hintere noch durch die letzte Ecke zieht.
    /// </summary>
    private static (double Hinaus, double Heim, double Ecke) Luft(Karrenklasse k) => k switch
    {
        Karrenklasse.Handkarren => (0.5, 0.5, 2.5),
        Karrenklasse.Pferdekarren => (2.5, 2.5, 2),
        _ => (4, 6.5, 2),
    };

    /// <summary>So weit (Meter) reicht der Hof: Dort liegen beide Spuren noch zusammen.</summary>
    private const double Hofraum = 8;

    /// <summary>Ab dieser Drehung ist ein Punkt eine Ecke (Kosinus von 15 Grad).</summary>
    private const double Gerade = 0.9659258;

    /// <summary>Ein Punkt der Fahrt: von wann bis wann der Wagen ihn belegt, an einer Ecke auch mit dem Raum zum Ausschwenken.</summary>
    internal readonly record struct Stelle(Kartenort Ort, double Von, double Bis, bool IstEcke, double EckeVon, double EckeBis);

    /// <summary>Eine Fahrt vom Hof weg oder zum Hof hin mit ihren Zeiten außerhalb des Platzes.</summary>
    internal sealed record Hoffahrt(bool Hinaus, Kartenort Hof, IReadOnlyList<Stelle> Stellen, double HofVon, double HofBis);

    /// <summary>Die Zeiten einer Fahrt. <paramref name="minute"/>: gerechnete Minuten seit der Abfahrt → Spielminute (kommt an, fährt weiter).</summary>
    internal static Hoffahrt Zeiten(Platzfahrt f, bool hinaus, IReadOnlyList<double> bis, Func<double, bool, double> minute, Karrenklasse klasse)
    {
        var m = Karrenmasse.Von(klasse);
        var (raus, heim, ecke) = Luft(klasse);
        var luft = hinaus ? raus : heim;
        var punkte = f.Punkte;
        var meter = new double[punkte.Count];
        for (var i = 0; i < f.Stuecke.Count; i++) meter[i + 1] = meter[i] + f.Stuecke[i].Laenge;
        double Wann(double wo, bool weiter)
        {
            if (wo <= 0) return minute(0, false);
            if (wo >= meter[^1]) return minute(bis[^1], true);
            var i = 0;
            while (meter[i + 1] < wo) i++;
            var weit = meter[i + 1] - meter[i];
            return minute(weit > 1e-9 ? bis[i] + (bis[i + 1] - bis[i]) * (wo - meter[i]) / weit : bis[i + 1], weiter);
        }

        // auf den Bahnen des Platzes gelten die Fenster der Buchung
        var (von, letzter) = (int.MaxValue, int.MinValue);
        foreach (var b in f.Bahnen) (von, letzter) = (Math.Min(von, b.VonStueck), Math.Max(letzter, b.BisStueck));
        var dahinter = m.Laenge - m.Vorn;
        var stellen = new List<Stelle>();
        for (var i = 0; i < punkte.Count; i++)
        {
            if (i > von && i < letzter) continue;
            stellen.Add(new Stelle(punkte[i], Wann(meter[i] - m.Vorn - luft, false), Wann(meter[i] + dahinter, true), IstEcke(punkte, i),
                Wann(meter[i] - m.Vorn - ecke, false), Wann(meter[i] + dahinter + ecke, true)));
        }
        return hinaus
            ? new Hoffahrt(true, punkte[0], stellen, minute(0, false), Wann(Hofraum + dahinter, true))
            : new Hoffahrt(false, punkte[^1], stellen, Wann(meter[^1] - Hofraum - m.Vorn, false), minute(bis[^1], true));
    }

    private static bool IstEcke(IReadOnlyList<Kartenort> punkte, int i)
    {
        var (a, b) = (i - 1, i + 1);
        while (a >= 0 && punkte[a].Abstand(punkte[i]) < 1e-6) a--;
        while (b < punkte.Count && punkte[b].Abstand(punkte[i]) < 1e-6) b++;
        if (a < 0 || b >= punkte.Count) return false;
        var (ax, az, bx, bz) = (punkte[i].X - punkte[a].X, punkte[i].Z - punkte[a].Z, punkte[b].X - punkte[i].X, punkte[b].Z - punkte[i].Z);
        return ax * bx + az * bz < Gerade * Math.Sqrt((ax * ax + az * az) * (bx * bx + bz * bz));
    }

    /// <summary>Kommen sich die beiden nicht in die Quere?</summary>
    internal static bool Frei(Hoffahrt a, Hoffahrt b)
    {
        if (a.Hof.Abstand(b.Hof) > 0.05) return true;
        if (a.Hinaus != b.Hinaus && !Getrennt(a.HofVon, a.HofBis, b.HofVon, b.HofBis)) return false;
        foreach (var x in a.Stellen)
            foreach (var y in b.Stellen)
            {
                if (x.Ort.Abstand(y.Ort) > 0.05) continue;
                if (a.Hinaus == b.Hinaus)
                {
                    if (!Getrennt(x.Von, x.Bis, y.Von, y.Bis)) return false;
                }
                else if ((x.IstEcke || y.IstEcke) && !Getrennt(x.EckeVon, x.EckeBis, y.EckeVon, y.EckeBis)) return false;
            }
        return true;
    }

    private static bool Getrennt(double von1, double bis1, double von2, double bis2) => bis1 <= von2 + 1e-9 || bis2 <= von1 + 1e-9;
}
