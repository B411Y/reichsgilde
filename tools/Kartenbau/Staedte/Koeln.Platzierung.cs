using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;

namespace Reichsgilde.Kartenbau.Staedte;

// Köln: Geometrie-Hilfen mit Abstandsprüfung (für die Umlandbetriebe an den Straßen) und die Kreuzungen der Wege.

public sealed partial class Koeln
{
    // ── Geometrie-Hilfen ─────────────────────────────────────────────────────

    /// <summary>Das Rechteck <paramref name="breite"/> × <paramref name="tiefe"/> um <paramref name="mitte"/>, gedreht wie ein Gebäude.</summary>
    private static List<Kartenort> Rechteck(Kartenort mitte, double breite, double tiefe, double drehung)
    {
        var ecken = new List<Kartenort>();
        foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
        {
            var d = Kartengeometrie.Dreh(sx * breite / 2, sz * tiefe / 2, drehung);
            ecken.Add(P(mitte.X + d.X, mitte.Z + d.Z));
        }
        return ecken;
    }

    /// <summary>Der Punkt der Linie bei Länge <paramref name="s"/> und die Richtung dort (Einheitsvektor); null außerhalb der Linie.</summary>
    private static (Kartenort Punkt, double Tx, double Tz)? Auf(IReadOnlyList<Kartenort> linie, double s)
    {
        if (s < 0) return null;
        for (var i = 0; i + 1 < linie.Count; i++)
        {
            var l = linie[i].Abstand(linie[i + 1]);
            if (l < 1e-9) continue;
            if (s <= l)
            {
                var (tx, tz) = ((linie[i + 1].X - linie[i].X) / l, (linie[i + 1].Z - linie[i].Z) / l);
                return (P(linie[i].X + tx * s, linie[i].Z + tz * s), tx, tz);
            }
            s -= l;
        }
        return null;
    }

    private static double Laenge(IReadOnlyList<Kartenort> linie)
    {
        var l = 0.0;
        for (var i = 0; i + 1 < linie.Count; i++) l += linie[i].Abstand(linie[i + 1]);
        return l;
    }

    /// <summary>
    /// Steht an dieser Stelle nichts im Weg? Abstand zu Gebäuden (<paramref name="abstand"/>),
    /// zu Wegen (halbe Breite + 0,3 m), zu Mauern (<paramref name="mauerAbstand"/>, sonst 4 m) und zum Wasser (3 m).
    /// </summary>
    private bool Frei(IReadOnlyList<Kartenort> umriss, double abstand = 1.5, double wasserAbstand = 3, double mauerAbstand = 4)
    {
        foreach (var g in E.Gebaeude)
        {
            var e = g.Ecken();
            if (e.Count > 0 && Kartengeometrie.AbstandVielecke(umriss, e) < abstand) return false;
        }
        foreach (var w in E.Wege)
            if (Kartengeometrie.AbstandVielecke(umriss, w.Verlauf, false) < w.BreiteWirksam / 2 + 0.3) return false;
        foreach (var m in E.Mauern)
            if (Kartengeometrie.AbstandVielecke(umriss, m.Ecken, m.Geschlossen) < mauerAbstand) return false;
        if (E.Wasserform.Ueberlappt(umriss) is not null) return false;
        foreach (var p in umriss.Append(Kartengeometrie.Mitte(umriss)))
            if (E.Wasserform.Uferabstand(p.X, p.Z, 8) < wasserAbstand) return false;
        return true;
    }

    // ── Kreuzungen ───────────────────────────────────────────────────────────

    /// <summary>
    /// Wo sich zwei Wege kreuzen oder einer am anderen endet, bekommt jeder einen gemeinsamen Stützpunkt (Wegenetz, Karren, Gassennetz: so
    /// ist jede Kreuzung eindeutig). Nur Karren- und Fußwege untereinander, keine Brücke über Wasser.
    /// </summary>
    private void KreuzungenVerbinden()
    {
        var wege = E.Wege.ToList();
        var treffer = new List<(EntwurfWeg A, EntwurfWeg B, Kartenort Ort)>();
        for (var i = 0; i < wege.Count; i++)
            for (var j = i + 1; j < wege.Count; j++)
            {
                var (a, b) = (wege[i].Verlauf, wege[j].Verlauf);
                for (var s = 0; s + 1 < a.Count; s++)
                    for (var t = 0; t + 1 < b.Count; t++)
                        if (Kartengeometrie.Schnitt(a[s], a[s + 1], b[t], b[t + 1]) is { } ort
                            && !treffer.Any(x => x.A == wege[i] && x.B == wege[j] && x.Ort.Abstand(ort) < 1))
                            treffer.Add((wege[i], wege[j], ort));
            }
        foreach (var (a, b, ort) in treffer)
            foreach (var w in new[] { a, b })
                if (w.Punkte.All(p => p.Abstand(ort) > 0.6))
                    E.StuetzpunktEinfuegenBei(w, ort.X, ort.Z);
    }
}
