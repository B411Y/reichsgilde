using System.Text;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;

/// <summary>
/// Straßenfronten und Parzellen (Häuserzeilen auf den Bauzonen, Plan 3 vom 21.11.2026, PR 1): Die Zeilen entstehen aus Bauzonen und Wegen –
/// Giebel zur Straße, Fassade an Fassade innerhalb der Mauer, Eckhaus an der Blockecke, einzeln vor der Mauer, 70 % bebaut.
/// </summary>
static class StadtfrontenTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Fronten: An einer geraden Straße stehen beidseitig Parzellen von 4, 6 oder 8 m, Fassade an Fassade, in der Bauzone, Vorderseite zur Straße", GeradeStrasse),
        ("Fronten: Keine zwei Parzellen überdecken sich, auch nicht an der Blockecke", KeineUeberdeckung),
        ("Fronten: An der Blockecke zweier Straßen steht ein Eckhaus 8 × 8 m", Eckhaus),
        ("Fronten: Vor der Mauer stehen Einzelhäuser mit mindestens 4 m Abstand, in der Mauer Zeilen", VorDerMauer),
        ("Fronten: An einer schrägen Straße folgen die Parzellen der Straße", SchraegeStrasse),
        ("Fronten: Etwa 30 % der Frontbreite bleiben frei, in Lücken ab 8 m, nie am Eckhaus", DreissigProzentFrei),
        ("Fronten: Keine Front ohne Bauzone, keine an Leinpfad, Feldweg und Fußweg", OhneZone),
        ("Fronten: Köln ergibt zweimal dieselben Parzellen, keine überdeckt einen Weg oder eine andere", Koeln),
    };

    // ── Hilfen ───────────────────────────────────────────────────────────────

    static List<double[]> Rechteck(double x0, double z0, double x1, double z1) =>
        new() { new[] { x0, z0 }, new[] { x1, z0 }, new[] { x1, z1 }, new[] { x0, z1 } };

    static Kartenweg Weg(string name, Wegklasse klasse, params double[][] linie) => new() { Name = name, Klasse = klasse, Linie = linie.ToList() };

    /// <summary>Eine Mauer um ein Rechteck (geschlossen über die gedachte Linie vom Ende zum Anfang).</summary>
    static Kartenmauer Mauer(double x0, double z0, double x1, double z1) => new() { Name = "Mauer", Linie = Rechteck(x0, z0, x1, z1) };

    /// <summary>Gerade Straße von West nach Ost (z = 0, 5 m breit), Bauzonen 40 m tief beidseitig, alles in einer Mauer.</summary>
    static Stadtkarte Gerade(bool mitMauer = true) => new()
    {
        Wege = { Weg("Hauptstraße", Wegklasse.Haupt, new[] { -100.0, 0 }, new[] { 100.0, 0 }) },
        Bauzonen =
        {
            new Bauzone { Kennung = "N", Art = Lage.Kern, Flaeche = Rechteck(-90, -42, 90, -4) },
            new Bauzone { Kennung = "S", Art = Lage.Mauerring, Flaeche = Rechteck(-90, 4, 90, 42) },
        },
        Mauern = { mitMauer ? Mauer(-150, -150, 150, 150) : Mauer(500, 500, 600, 600) },
    };

    static void Nahe(double erwartet, double wert, string was) =>
        Pruefe.Wahr(Math.Abs(erwartet - wert) < 1e-6, $"{was}: erwartet {erwartet}, war {wert}");

    static double Abstand(double ax, double az, double bx, double bz) => Math.Sqrt((ax - bx) * (ax - bx) + (az - bz) * (az - bz));

    static void InZone(Stadtkarte k, Parzelle p)
    {
        // Die Vorderkante liegt am Wegrand vor der Zone; ab 3,5 m dahinter liegt alles in einer Zone
        foreach (var (u, w) in new[] { (0.5, 3.5), (p.Breite - 0.5, 3.5), (0.5, p.Tiefe - 0.5), (p.Breite - 0.5, p.Tiefe - 0.5) })
        {
            var (x, z) = (p.Ax + p.Rx * u + p.Tx * w, p.Az + p.Rz * u + p.Tz * w);
            Pruefe.Wahr(k.Bauzonen.Any(b => b.Enthaelt(x, z)), $"{p.Kennung}: in einer Bauzone");
        }
    }

    // ── Tests ────────────────────────────────────────────────────────────────

    static void GeradeStrasse()
    {
        var k = Gerade();
        var f = k.Fronten;
        Pruefe.Gleich(2, f.Abschnitte.Count, "je Straßenseite ein Abschnitt");
        foreach (var a in f.Abschnitte)
        {
            Pruefe.Wahr(a.Zeile, $"{a.Kennung}: Zeile (in der Mauer)");
            Pruefe.Wahr(a.Breite > 150, $"{a.Kennung}: fast die ganze Zone (180 m) ist Front, war {a.Breite}");
            for (var i = 0; i < a.Parzellen.Count; i++)
            {
                var p = a.Parzellen[i];
                Pruefe.Wahr(p.Breite is 4 or 6 or 8, $"{p.Kennung}: Breite 4, 6 oder 8, war {p.Breite}");
                Nahe(8, p.Tiefe, "Tiefe");
                InZone(k, p);
                // Vorderseite zur Straße: der Eingang liegt näher an der Achse als die Mitte, die Front 3 m (halbe Breite + 0,5) davon
                var e = p.Flaeche.Eingang;
                Nahe(3, Math.Abs(e.Z), "Front 3 m von der Achse");
                Pruefe.Wahr(Math.Abs(p.Z) > Math.Abs(e.Z), $"{p.Kennung}: Vorderseite zur Straße");
                if (i > 0)
                {
                    var v = a.Parzellen[i - 1];
                    var (vx, vz) = (v.Ax + v.Rx * v.Breite, v.Az + v.Rz * v.Breite);
                    Nahe(0, Abstand(vx, vz, p.Ax, p.Az), "Fassade an Fassade"); // Fassade an Fassade
                }
            }
            Pruefe.Wahr(a.Parzellen.Select(p => p.Breite).Distinct().Count() >= 2, $"{a.Kennung}: verschiedene Breiten");
        }
        // Drehung: Nordseite schaut nach Süden (0°), Südseite nach Norden (180°)
        Pruefe.Wahr(f.Parzellen.Where(p => p.Z < 0).All(p => Math.Abs(p.DrehungGrad) < 1e-6 || Math.Abs(p.DrehungGrad - 360) < 1e-6), "Nordseite 0°");
        Pruefe.Wahr(f.Parzellen.Where(p => p.Z > 0).All(p => Math.Abs(p.DrehungGrad - 180) < 1e-6), "Südseite 180°");
        Pruefe.Wahr(f.Parzellen.Where(p => p.Z < 0).All(p => p.Lage == Lage.Kern) && f.Parzellen.Where(p => p.Z > 0).All(p => p.Lage == Lage.Mauerring), "Lage aus der Zone");
        Pruefe.Wahr(f.Parzellen.All(p => p.Karrenstrasse), "an einer Hauptstraße");
        Pruefe.Wahr(f.Parzellen.Where(p => p.Lage == Lage.Kern).All(p => p.Stufe is 2 or 3), "Kern: Stufe 2 oder 3");
        Pruefe.Wahr(f.Parzellen.Where(p => p.Lage == Lage.Mauerring).All(p => p.Stufe is 1 or 2), "Mauerring: Stufe 1 oder 2");
    }

    static void PruefeUeberdeckung(Stadtfronten f)
    {
        var ps = f.Parzellen;
        for (var i = 0; i < ps.Count; i++)
            for (var j = i + 1; j < ps.Count; j++)
                if (Abstand(ps[i].X, ps[i].Z, ps[j].X, ps[j].Z) < 12)
                    Pruefe.Wahr(!Stadtfronten.Ueberlappen(ps[i], ps[j]), $"{ps[i].Kennung} und {ps[j].Kennung} überdecken sich");
    }

    /// <summary>Kreuzung zweier Straßen, Bauzonen in allen vier Blöcken.</summary>
    static Stadtkarte Kreuzung() => new()
    {
        Wege =
        {
            Weg("Hauptstraße", Wegklasse.Haupt, new[] { -100.0, 0 }, new[] { 100.0, 0 }),
            Weg("Quergasse", Wegklasse.Gasse, new[] { 0.0, -100 }, new[] { 0.0, 100 }),
        },
        Bauzonen =
        {
            new Bauzone { Kennung = "NW", Art = Lage.Kern, Flaeche = Rechteck(-80, -40, -4, -4) },
            new Bauzone { Kennung = "NO", Art = Lage.Kern, Flaeche = Rechteck(4, -40, 80, -4) },
            new Bauzone { Kennung = "SW", Art = Lage.Kern, Flaeche = Rechteck(-80, 4, -4, 40) },
            new Bauzone { Kennung = "SO", Art = Lage.Kern, Flaeche = Rechteck(4, 4, 80, 40) },
        },
        Mauern = { Mauer(-150, -150, 150, 150) },
    };

    static void KeineUeberdeckung()
    {
        PruefeUeberdeckung(Gerade().Fronten);
        PruefeUeberdeckung(Kreuzung().Fronten);
    }

    static void Eckhaus()
    {
        var f = Kreuzung().Fronten;
        var ecken = f.Parzellen.Where(p => p.Art == Parzellenart.Eckhaus).ToList();
        // Je Block eine Ecke an der Kreuzung (die Gasse ist 3 m breit: die Front beginnt 2 m neben ihrer Achse)
        foreach (var (sx, sz) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
        {
            var hier = ecken.Where(p => Math.Sign(p.X) == sx && Math.Sign(p.Z) == sz && Math.Abs(p.X) < 12 && Math.Abs(p.Z) < 12).ToList();
            Pruefe.Gleich(1, hier.Count, $"Block ({sx}, {sz}): ein Eckhaus an der Kreuzung");
            Nahe(8, hier[0].Breite, "Eckhaus 8 m");
        }
        Pruefe.Wahr(ecken.All(p => p.Breite == 8 && p.Tiefe == 8), "Eckhaus 8 × 8");
        PruefeUeberdeckung(f);
    }

    static void VorDerMauer()
    {
        var f = Gerade(mitMauer: false).Fronten;
        Pruefe.Wahr(f.Parzellen.Count > 10, "es gibt Häuser");
        Pruefe.Wahr(f.Parzellen.All(p => p.Art == Parzellenart.Einzelhaus && p.Stufe == 1), "vor der Mauer: Einzelhäuser, Stufe 1");
        foreach (var a in f.Abschnitte)
        {
            Pruefe.Wahr(!a.Zeile, $"{a.Kennung}: keine Zeile");
            for (var i = 1; i < a.Parzellen.Count; i++)
            {
                var (v, p) = (a.Parzellen[i - 1], a.Parzellen[i]);
                Pruefe.Wahr(Abstand(v.Ax + v.Rx * v.Breite, v.Az + v.Rz * v.Breite, p.Ax, p.Az) >= 4 - 1e-6, $"{p.Kennung}: 4 m Abstand");
            }
        }
        // Mauer nur um die Nordseite: Nord Zeile, Süd einzeln
        var halb = Gerade(mitMauer: false);
        halb.Mauern.Clear();
        halb.Mauern.Add(Mauer(-150, -150, 150, -1));
        var g = halb.Fronten;
        Pruefe.Wahr(g.Abschnitte.Where(a => a.Parzellen[0].Z < 0).All(a => a.Zeile), "Nordseite in der Mauer: Zeile");
        Pruefe.Wahr(g.Abschnitte.Where(a => a.Parzellen[0].Z > 0).All(a => !a.Zeile), "Südseite vor der Mauer: einzeln");
    }

    static void SchraegeStrasse()
    {
        // 30° gegen die x-Achse (Richtung (cos 30°, sin 30°)), eine Bauzone als gedrehtes Rechteck links der Laufrichtung
        var (c, s) = (Math.Sqrt(3) / 2, 0.5);
        double[] P(double u, double w) => new[] { c * u + s * w, s * u - c * w }; // u entlang, w nach links (Häuserseite)
        var k = new Stadtkarte
        {
            Wege = { Weg("Schräge Gasse", Wegklasse.Haupt, P(-100, 0), P(100, 0)) },
            Bauzonen = { new Bauzone { Kennung = "Z", Art = Lage.Kern, Flaeche = new List<double[]> { P(-80, 3), P(80, 3), P(80, 40), P(-80, 40) } } },
            Mauern = { Mauer(-300, -300, 300, 300) },
        };
        var f = k.Fronten;
        Pruefe.Wahr(f.Parzellen.Count >= 15, $"Parzellen an der schrägen Straße, waren {f.Parzellen.Count}");
        foreach (var p in f.Parzellen)
        {
            Nahe(c, p.Rx, "Richtung x");
            Nahe(s, p.Rz, "Richtung z");
            // Vorderseite zur Straße: Richtung Vorne zeigt gegen die Tiefe
            var v = p.Flaeche.Vorne;
            Nahe(-1, v.X * p.Tx + v.Z * p.Tz, "Vorderseite zur Straße");
        }
        PruefeUeberdeckung(f);
    }

    static void DreissigProzentFrei()
    {
        foreach (var k in new[] { Gerade(), Kreuzung(), Gerade(mitMauer: false) })
        {
            var f = k.Fronten;
            var alle = f.Parzellen.Sum(p => p.Breite);
            var frei = f.Parzellen.Where(p => p.StartFrei).Sum(p => p.Breite);
            Pruefe.Wahr(frei >= 0.3 * alle - 1e-9 && frei <= 0.3 * alle + 16, $"frei {frei} von {alle} m (Ziel 30 %)");
            Pruefe.Gleich(f.Parzellen.Count(p => !p.StartFrei), f.Bebaut);
            Pruefe.Wahr(f.Parzellen.Where(p => p.Art == Parzellenart.Eckhaus).All(p => !p.StartFrei), "Eckhaus nie frei");
            foreach (var a in f.Abschnitte.Where(a => a.Zeile))
            {
                // Lücken (zusammenhängend freie Parzellen) mindestens 8 m – außer der Abschnitt ist kürzer
                var breite = 0.0;
                foreach (var p in a.Parzellen.Append(null))
                {
                    if (p is { StartFrei: true }) { breite += p.Breite; continue; }
                    if (breite > 0) Pruefe.Wahr(breite >= 8 - 1e-9 || a.Breite < 8, $"{a.Kennung}: Lücke {breite} m");
                    breite = 0;
                }
                for (var i = 0; i < a.Parzellen.Count; i++)
                    if (a.Parzellen[i].Art == Parzellenart.Eckhaus)
                        foreach (var j in new[] { i - 1, i + 1 })
                            if (j >= 0 && j < a.Parzellen.Count)
                                Pruefe.Wahr(!a.Parzellen[j].StartFrei, $"{a.Parzellen[j].Kennung}: neben dem Eckhaus keine Lücke");
            }
        }
    }

    static void OhneZone()
    {
        var k = Gerade();
        k.Bauzonen.Clear();
        Pruefe.Gleich(0, k.Fronten.Parzellen.Count, "ohne Bauzone keine Parzelle");
        foreach (var klasse in new[] { Wegklasse.Leinpfad, Wegklasse.Feldweg, Wegklasse.Fussweg })
        {
            var m = Gerade();
            m.Wege[0] = Weg("Pfad", klasse, new[] { -100.0, 0 }, new[] { 100.0, 0 });
            Pruefe.Gleich(0, m.Fronten.Parzellen.Count, $"{klasse}: keine Front");
        }
        var umland = Gerade();
        umland.Bauzonen.Clear();
        umland.Bauzonen.Add(new Bauzone { Kennung = "U", Art = Lage.Umland, Flaeche = Rechteck(-90, -42, 90, -4) });
        Pruefe.Gleich(0, umland.Fronten.Parzellen.Count, "im Umland keine Parzelle");
    }

    /// <summary>Alle Parzellen als Text (Zahlen als Bits, ohne Ländereinstellung) – für den Gleichheitstest.</summary>
    public static string Fingerabdruck(Stadtfronten f)
    {
        var sb = new StringBuilder();
        foreach (var p in f.Parzellen)
        {
            sb.Append(p.Kennung).Append(';').Append((int)p.Art).Append(';').Append((int)p.Lage).Append(';').Append(p.Stufe).Append(';').Append(p.StartFrei ? 1 : 0);
            foreach (var d in new[] { p.Ax, p.Az, p.Rx, p.Rz, p.Breite, p.DrehungGrad })
                sb.Append(';').Append(BitConverter.DoubleToInt64Bits(d).ToString("X16"));
            sb.Append('\n');
        }
        return sb.ToString();
    }

    public static Stadtfronten KoelnFronten() => Stadtkarte.AusDatei(Datenpfad.Karte("koeln")).Fronten;

    static void Koeln()
    {
        var karte = Stadtkarte.AusDatei(Datenpfad.Karte("koeln"));
        var f = karte.Fronten;
        Pruefe.Gleich(Fingerabdruck(f), Fingerabdruck(KoelnFronten()), "zweimal gerechnet");
        Pruefe.Wahr(f.Parzellen.Count > 100, $"Köln hat Parzellen, waren {f.Parzellen.Count}");
        Pruefe.Wahr(f.Abschnitte.Any(a => a.Zeile) && f.Abschnitte.Any(a => !a.Zeile), "Zeilen in der Mauer, Einzelhäuser davor");
        Pruefe.Wahr(f.Parzellen.Any(p => p.Art == Parzellenart.Eckhaus), "Eckhäuser");
        Pruefe.Wahr(f.AnteilFrei >= 0.3 - 1e-9 && f.AnteilFrei < 0.33, $"30 % frei, waren {f.AnteilFrei}");
        PruefeUeberdeckung(f);
        // Keine Parzelle reicht auf einen Weg (ihre Ecken und Mitte liegen weiter als die halbe Breite von jeder Achse)
        foreach (var p in f.Parzellen)
            foreach (var w in karte.Wege.Where(w => w.Verlauf.Count >= 2))
                foreach (var (x, z) in p.Ecken().Append((p.X, p.Z)))
                {
                    var d = double.MaxValue;
                    for (var i = 0; i + 1 < w.Verlauf.Count; i++)
                        d = Math.Min(d, StreckenAbstand(x, z, w.Verlauf[i], w.Verlauf[i + 1]));
                    Pruefe.Wahr(d >= w.BreiteWirksam / 2 - 0.05, $"{p.Kennung} liegt auf {w.Name} ({d:0.00} m)");
                }
    }

    static double StreckenAbstand(double px, double pz, double[] a, double[] b)
    {
        var (dx, dz) = (b[0] - a[0], b[1] - a[1]);
        var l2 = dx * dx + dz * dz;
        var t = l2 == 0 ? 0 : Math.Clamp(((px - a[0]) * dx + (pz - a[1]) * dz) / l2, 0, 1);
        return Abstand(px, pz, a[0] + t * dx, a[1] + t * dz);
    }
}
