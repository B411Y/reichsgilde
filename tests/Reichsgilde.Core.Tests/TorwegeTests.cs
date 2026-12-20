using Reichsgilde;
using Reichsgilde.Core.Bauen;

/// <summary>
/// Wege an den Stadttoren im Gassennetz der Darstellung (W-2, 19.12.2026, <see cref="Torwege"/>): Kein Netzweg darf schräg durch eine Torburg führen.
/// Nur der Bogen in der Mitte ist frei (3,2 m breit), die Torburg ist rund 16 m breit und 9 m tief (Stadtansicht.Begehbarkeit.cs). Am Greybox-Westtor
/// lief der Abzweig zum Steinbruch am Felsenhang vom Tor aus fast an der Mauer entlang, in Köln Venloer und Bonner Straße schräg aus dem Tor.
/// Die Karten selbst bleiben, wie sie sind (Bauzonen, Fahrzeiten, Kapazität).
/// </summary>
static class TorwegeTests
{
    // Halbe Maße der Torburg: Bogen 1,6 m, Burg 8 m je Seite, 4,5 m tief je Seite der Mauerlinie
    const double BogenHalb = 1.6, BurgHalb = 8, TiefeHalb = 4.5;

    public static IEnumerable<(string, Action)> Alle()
    {
        foreach (var name in new[] { "greybox", "koeln", "probestadt", "messstadt" })
        {
            var karte = name;
            yield return ($"Torwege: Im Gassennetz der Karte {karte} schneidet kein Weg eine Torburg neben dem Bogen", () =>
            {
                var k = Stadtkarte.AusDatei(Datenpfad.Karte(karte));
                var tore = Tore(k);
                var fehler = k.Wege.SelectMany(w => Schnitte(w.Name, Torwege.Begradigen(NetzPunkte(w), tore), tore)).ToList();
                if (fehler.Count > 0) throw new Exception(string.Join("; ", fehler.Take(5)));
            });
        }
        yield return ("Torwege: Ohne Begradigung schnitten der Greybox-Abzweig zum Felsenhang und in Köln Venloer und Bonner Straße die Torburg", () =>
        {
            foreach (var (karte, weg) in new[] { ("greybox", "Weg zum Abzweig Steinbruch am Felsenhang"), ("koeln", "Venloer Straße"), ("koeln", "Bonner Straße") })
            {
                var k = Stadtkarte.AusDatei(Datenpfad.Karte(karte));
                var w = k.Wege.Single(x => x.Name == weg);
                if (Schnitte(w.Name, NetzPunkte(w), Tore(k)).Count == 0) throw new Exception($"{weg} schneidet die Torburg schon in der Karte nicht mehr – Test anpassen");
            }
        });
        yield return ("Torwege: Ein Weg gerade durch den Bogen bleibt, wie er ist; ein schräger bekommt den Punkt 5,5 m vor dem Tor", () =>
        {
            var tore = new List<(float, float, float, float)> { (0, 0, 1, 0) }; // Tor bei 0|0, außen ist +X
            var gerade = Torwege.Begradigen(new List<(float, float)> { (0, 0), (20, 0.5f) }, tore);
            if (gerade.Count != 2) throw new Exception($"gerade: {gerade.Count} Punkte");
            var schraeg = Torwege.Begradigen(new List<(float, float)> { (0, 0), (3, -20) }, tore);
            if (schraeg.Count != 3 || Math.Abs(schraeg[1].X - Torwege.VorAussen) > 1e-4 || Math.Abs(schraeg[1].Z) > 1e-4)
                throw new Exception(string.Join(" ", schraeg.Select(p => $"({p.X}|{p.Z})")));
        });
    }

    /// <summary>Die Tore wie die Darstellung sie liest: Torpunkt und Richtung nach außen (weg von der Mitte der Mauer, senkrecht zum Mauerstück).</summary>
    static List<(float X, float Z, float AussenX, float AussenZ)> Tore(Stadtkarte k)
    {
        var tore = new List<(float, float, float, float)>();
        foreach (var m in k.Mauern)
        {
            if (m.Linie.Count < 2) continue;
            var (mx, mz) = (m.Linie.Average(p => p[0]), m.Linie.Average(p => p[1]));
            foreach (var t in m.Tore)
            {
                if (t.Punkt is not { Length: 2 } p) continue;
                var (a, b) = Mauerstueck(m, p[0], p[1]);
                var (dx, dz) = (b[0] - a[0], b[1] - a[1]);
                var l = Math.Sqrt(dx * dx + dz * dz);
                var (nx, nz) = (-dz / l, dx / l);
                if (nx * ((a[0] + b[0]) / 2 - mx) + nz * ((a[1] + b[1]) / 2 - mz) < 0) (nx, nz) = (-nx, -nz);
                tore.Add(((float)p[0], (float)p[1], (float)nx, (float)nz));
            }
        }
        return tore;
    }

    /// <summary>Die Netzpunkte eines Weges wie Stadtansicht.Karte.NetzPunkte: bei glatten Wegen ohne Punkte näher als 2 m.</summary>
    static List<(float X, float Z)> NetzPunkte(Kartenweg w)
    {
        var punkte = w.Verlauf.Select(p => ((float)p[0], (float)p[1])).ToList();
        if (!w.IstGlatt || punkte.Count < 3) return punkte;
        var liste = new List<(float X, float Z)> { punkte[0] };
        for (var i = 1; i < punkte.Count - 1; i++)
            if (Weite(punkte[i], liste[^1]) >= 2 && Weite(punkte[i], punkte[^1]) >= 2) liste.Add(punkte[i]);
        liste.Add(punkte[^1]);
        return liste;
    }

    static float Weite((float X, float Z) a, (float X, float Z) b) => MathF.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));

    /// <summary>Wo eine Linie durch eine Torburg außerhalb des Bogens geht (je Tor die erste Stelle).</summary>
    static List<string> Schnitte(string name, List<(float X, float Z)> linie, List<(float X, float Z, float AussenX, float AussenZ)> tore)
    {
        var fehler = new List<string>();
        foreach (var tor in tore)
            for (var i = 0; i + 1 < linie.Count; i++)
            {
                var (a, b) = (linie[i], linie[i + 1]);
                var schritte = Math.Max(1, (int)(Weite(a, b) / 0.25f));
                var getroffen = false;
                for (var s = 0; s <= schritte && !getroffen; s++)
                {
                    var t = (double)s / schritte;
                    var (x, z) = (a.X + (b.X - a.X) * t - tor.X, a.Z + (b.Z - a.Z) * t - tor.Z);
                    var quer = Math.Abs(x * tor.AussenX + z * tor.AussenZ);    // durch das Tor
                    var laengs = Math.Abs(-x * tor.AussenZ + z * tor.AussenX); // entlang der Mauer
                    if (quer < TiefeHalb && laengs > BogenHalb && laengs < BurgHalb) getroffen = true;
                }
                if (getroffen) { fehler.Add($"{name} bei Tor ({tor.X:0.0}|{tor.Z:0.0})"); break; }
            }
        return fehler;
    }

    /// <summary>Das Mauerstück, auf dem das Tor liegt.</summary>
    static (double[] A, double[] B) Mauerstueck(Kartenmauer m, double x, double z)
    {
        var punkte = m.Linie;
        var stuecke = m.Geschlossen ? punkte.Count : punkte.Count - 1;
        var beste = (punkte[0], punkte[1]);
        var bester = double.MaxValue;
        for (var i = 0; i < stuecke; i++)
        {
            var (a, b) = (punkte[i], punkte[(i + 1) % punkte.Count]);
            var (vx, vz) = (b[0] - a[0], b[1] - a[1]);
            var l2 = vx * vx + vz * vz;
            if (l2 < 1e-9) continue;
            var t = Math.Clamp(((x - a[0]) * vx + (z - a[1]) * vz) / l2, 0, 1);
            var (qx, qz) = (a[0] + vx * t - x, a[1] + vz * t - z);
            if (qx * qx + qz * qz >= bester) continue;
            bester = qx * qx + qz * qz;
            beste = (a, b);
        }
        return beste;
    }
}
