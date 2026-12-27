using System.Globalization;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;

/// <summary>
/// Der Marktplatz mit Ringfahrbahn auf der Prüfkarte (<see cref="Ringpruefkarte"/>, die Straßen des Plans HM-1): alle Bahnen gegen die Kontrolltabellen des Plans (HM-1, 25.12.2026), der Ring gegen
/// eine unabhängig gerechnete Tafel (Kartenvorlagen/ringtafel-koeln.txt), dazu Drehen und der Standardanschluss der Vorlage.
/// </summary>
static class MarktringTests
{
    const Karrenklasse P = Karrenklasse.Pferdekarren, G = Karrenklasse.GrosserWagen;
    const int Nord = 0, Sued = 1, West = 2;

    static readonly Lazy<Gebaeudekatalog> Katalog = new(() => Gebaeudekatalog.AusDatei(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "katalog.json")));
    static readonly Lazy<Stadtkarte> Pruefkarte = new(() => Ringpruefkarte.Karte);
    static readonly Lazy<Marktring> Ring = new(() => Marktring.Fuer(Pruefkarte.Value)!);

    static void Nah(double soll, double ist, double spielraum, string was) =>
        Pruefe.Wahr(Math.Abs(soll - ist) <= spielraum, FormattableString.Invariant($"{was}: {ist:0.000} statt {soll:0.000}"));

    static string Vorlage(string datei) => Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "..", "..", "tests", "Reichsgilde.Core.Tests", "Kartenvorlagen", datei);

    /// <summary>Der größte Knick zwischen Deichsel und Fahrtrichtung: der Kasten läuft dem Zugpunkt nach.</summary>
    static double Knick(Ringbahn bahn, double deichsel)
    {
        var p = bahn.Punkte;
        var w = p[0].Blick * Math.PI / 180;
        var (x, z) = (p[0].X - deichsel * Math.Sin(w), p[0].Z + deichsel * Math.Cos(w));
        var knick = 0.0;
        for (var i = 1; i < p.Count; i++)
        {
            if (p[i].Meter - p[i - 1].Meter < 1e-9) continue;
            var kurs = Math.Atan2(p[i].X - p[i - 1].X, -(p[i].Z - p[i - 1].Z));
            var (dx, dz) = (p[i].X - x, p[i].Z - z);
            var l = Math.Sqrt(dx * dx + dz * dz);
            (x, z) = (p[i].X - dx / l * deichsel, p[i].Z - dz / l * deichsel);
            var d = Math.Atan2(dx, -dz) - kurs;
            knick = Math.Max(knick, Math.Abs(Math.Atan2(Math.Sin(d), Math.Cos(d))) * 180 / Math.PI);
        }
        return knick;
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Die Prüfkarte hat den Ringplatz mit drei Anschlüssen, die Greybox keinen", () =>
        {
            var r = Ring.Value;
            Pruefe.Gleich("nord,sued,west", string.Join(",", r.Anschluesse.Select(a => a.Seite)));
            Nah(38.5, r.Tiefe(Nord), 1e-9, "T Norden");
            Nah(26.5, r.Tiefe(Sued), 1e-9, "T Süden");
            Nah(27, r.Tiefe(West), 1e-9, "T Westen");
            Nah(10.5, r.Rangierbereich(Nord), 1e-9, "R Norden");
            Nah(12.7, r.Rangierbereich(Sued), 1e-9, "R Süden");
            Nah(12.5, r.Rangierbereich(West), 1e-9, "R Westen");
            Pruefe.Gleich<Marktring?>(null, Marktring.Fuer(Stadtkarte.AusDatei(Datenpfad.Karte("greybox"))));
        });

        yield return ("Pferdewagen: alle Längen zu den Halten, zurück und durch den Platz", () =>
        {
            var r = Ring.Value;
            // je Anschluss (Pferdekarren, großer Wagen) für die Halte +8,65, +12,20, −8,65, −12,20
            double[,] hinein = { { 132.8, 133.9, 136.4, 137.5, 77.3, 78.4, 80.8, 81.9 }, { 76.6, 77.7, 80.2, 81.2, 132.2, 133.2, 135.7, 136.8 }, { 55.5, 56.6, 59.1, 60.2, 111.1, 112.2, 114.6, 115.7 } };
            double[,] hinaus = { { 75.3, 74.4, 78.8, 77.9, 130.8, 129.9, 134.4, 133.5 }, { 130.7, 129.8, 134.2, 133.3, 75.1, 74.2, 78.7, 77.8 }, { 40.1, 39.1, 43.6, 42.7, 95.6, 94.7, 99.2, 98.2 } };
            for (var s = 0; s < 3; s++)
                for (var h = 0; h < 4; h++)
                    for (var a = 0; a < 2; a++)
                    {
                        var art = a == 0 ? P : G;
                        Nah(hinein[s, 2 * h + a], r.Bewegung(art, s, h, -1).Laenge, 0.3, $"{art} von {s} zum Halt {h}");
                        Nah(hinaus[s, 2 * h + a], r.Bewegung(art, -1, h, s).Laenge, 0.3, $"{art} vom Halt {h} nach {s}");
                    }
            foreach (var (von, nach, p, g) in new[] { (Nord, Sued, 55.5, 55.7), (Nord, West, 76.0, 76.1), (Sued, Nord, 54.9, 55.1), (Sued, West, 130.9, 131.0), (West, Nord, 145.0, 145.2), (West, Sued, 89.3, 89.5) })
            {
                Nah(p, r.Bewegung(P, von, -1, nach).Laenge, 0.3, $"Pferdekarren {von} nach {nach}");
                Nah(g, r.Bewegung(G, von, -1, nach).Laenge, 0.3, $"großer Wagen {von} nach {nach}");
            }
        });

        yield return ("Pferdewagen an den Höfen: Bogen, Länge und Rangierbereich", () =>
        {
            var r = Ring.Value;
            foreach (var (x, z, s, soll) in new[]
                     {
                         (35.5, 68.0, Nord, new[] { 18.13, 10.93, 19.44, 10.77, 18.06, 10.93, 19.50, 10.77 }), (35.5, 70.0, Nord, new[] { 16.13, 11.03, 17.44, 10.98, 16.06, 10.98, 17.50, 10.97 }),
                         (35.5, 72.0, Nord, new[] { 14.75, 11.20, 16.27, 11.21, 14.63, 11.19, 16.37, 11.23 }), (35.5, 74.0, Nord, new[] { 14.75, 11.20, 16.27, 11.21, 14.63, 11.19, 16.37, 11.23 }),
                         (4.5, 111.5, West, new[] { 17.46, 13.37, 17.05, 12.51, 17.44, 13.34, 17.09, 12.54 }), (6.5, 111.5, West, new[] { 15.46, 13.36, 15.05, 12.65, 15.44, 13.39, 15.09, 12.64 }),
                         (8.5, 111.5, West, new[] { 13.46, 13.46, 13.05, 13.05, 13.44, 13.44, 13.09, 13.09 }),
                     })
                for (var a = 0; a < 2; a++)
                {
                    var art = a == 0 ? P : G;
                    var hof = new Kartenort(x, z);
                    var hin = r.Hofbewegung(art, s, 0, -1, hof, null);
                    var heim = r.Hofbewegung(art, -1, 0, s, null, hof);
                    var tiefe = r.Rangierbereich(s);
                    Nah(soll[4 * a], hin.KanteHinein, 0.3, $"{art} Hof {x}/{z} hinein");
                    Nah(soll[4 * a + 1], hin.KanteHinein - r.MeterInTiefe(hin.Ganz, s, tiefe, true), 0.3, $"{art} Hof {x}/{z} hinein im Rangierbereich");
                    Nah(soll[4 * a + 2], heim.Ganz.Laenge - heim.KanteHinaus, 0.3, $"{art} Hof {x}/{z} hinaus");
                    Nah(soll[4 * a + 3], r.MeterInTiefe(heim.Ganz, s, tiefe, false) - heim.KanteHinaus, 0.3, $"{art} Hof {x}/{z} hinaus im Rangierbereich");
                    Pruefe.Wahr(Math.Max(Knick(hin.Ganz, a == 0 ? 3.94 : 4.265), Knick(heim.Ganz, a == 0 ? 3.94 : 4.265)) <= (a == 0 ? 25.3 : 27.4), $"{art} Hof {x}/{z}: Knick {Knick(hin.Ganz, a == 0 ? 3.94 : 4.265):0.0} / {Knick(heim.Ganz, a == 0 ? 3.94 : 4.265):0.0}");
                }
        });

        yield return ("Handkarren: jede Bahn endet genau am Stellplatz, Längen wie in der Kontrolltabelle", () =>
        {
            var r = Ring.Value;
            void Bahn(string was, Stellplatz s, Stellplatzbahn hin, Stellplatzbahn heim, double tiefe, double hinein, double abR, double hinaus, double bisR)
            {
                Nah(tiefe, hin.Tiefe, 0.01, was + " kommt dazu");
                Nah(hinein, hin.Laenge, 0.3, was + " hinein");
                Nah(abR, hin.ImRangierbereich, 0.3, was + " davon ab R");
                Nah(hinaus, heim.Laenge, 0.3, was + " hinaus");
                Nah(bisR, heim.ImRangierbereich, 0.3, was + " davon bis R");
                var e = hin.Bahn.Punkte[^1];
                var w = s.Blick * Math.PI / 180;
                Nah(s.Punkt.X + Marktring.Deichsel * Math.Sin(w), e.X, 0.01, was + " Ende x");
                Nah(s.Punkt.Z - Marktring.Deichsel * Math.Cos(w), e.Z, 0.01, was + " Ende z");
                Nah(s.Blick, e.Blick, 0.1, was + " Ende Blick");
            }
            void Aussen(string was, int a, double t, double h, double abR, double hinaus, double bisR) => Bahn(was, r.Stellplatz(a), r.Stellplatz(a).Hinein, r.Stellplatz(a).Hinaus, t, h, abR, hinaus, bisR);
            Aussen("Rheingasse Nord", Nord, 38.5, 41.81, 13.07, 41.13, 12.12);
            Aussen("Rheingasse Süd", Sued, 26.5, 27.88, 14.08, 28.59, 14.65);
            Aussen("Malzbüchel", West, 27, 28.41, 13.91, 27.79, 13.29);
            void Seite(string was, int a, double t, double h, double abR, double hinaus, double bisR) => Bahn(was, r.Stellplatz(a), r.Stellplatz(a).Seitenstrasse!.Hinein, r.Stellplatz(a).Seitenstrasse!.Hinaus, t, h, abR, hinaus, bisR);
            Seite("Bayenstraße", Nord, 27.5, 31.88, 13.10, 32.54, 12.12);
            Seite("Kartäuserwall", Sued, 15.5, 20.01, 14.18, 17.39, 14.65);
            void Hof(double x, double z, int a, double t, double h, double abR, double hinaus, double bisR)
            {
                var hof = r.Stellplatz(a).Hoefe.Single(q => q.Hof == new Kartenort(x, z));
                Bahn($"Hof {x}/{z}", r.Stellplatz(a), hof.Hinein, hof.Hinaus, t, h, abR, hinaus, bisR);
                Nah(0, hof.Hof.Abstand(new Kartenort(hof.Hinein.Bahn.Punkte[0].X, hof.Hinein.Bahn.Punkte[0].Z)), 0.12, $"Hof {x}/{z} beginnt am Hofpunkt");
                Nah(0, hof.Hof.Abstand(new Kartenort(hof.Hinaus.Bahn.Punkte[^1].X, hof.Hinaus.Bahn.Punkte[^1].Z)), 0.12, $"Hof {x}/{z} endet am Hofpunkt");
            }
            Hof(35.5, 68, Nord, 16.5, 22.19, 16.19, 20.52, 13.95);
            Hof(35.5, 70, Nord, 14.5, 20.19, 16.19, 18.80, 14.24);
            Hof(35.5, 72, Nord, 12.5, 18.19, 16.19, 17.21, 14.75);
            Hof(35.5, 74, Nord, 10.5, 16.19, 16.19, 15.88, 15.88);
            Hof(4.5, 111.5, West, 16.5, 19.00, 15.00, 18.56, 14.54);
            Hof(6.5, 111.5, West, 14.5, 17.00, 15.00, 16.60, 14.58);
            Hof(8.5, 111.5, West, 12.5, 15.00, 15.00, 14.65, 14.65);
        });

        yield return ("Handkarren und Wagen knicken höchstens so weit wie im Plan", () =>
        {
            var r = Ring.Value;
            // Ein Handkarren ist starr: Die Krümmung der Radachse gibt den Knick, arctan(2,635 · Krümmung)
            for (var a = 0; a < 3; a++)
            {
                var d = r.Anschluesse[a].Stellplatz!;
                foreach (var b in new[] { d.Hinein, d.Hinaus }.Concat((d.Hoefe ?? new()).SelectMany(h => new[] { h.Hinein, h.Hinaus })).Concat(d.Einmuendung is { } e ? new[] { e.Hinein, e.Hinaus } : Array.Empty<Marktbahn>()))
                    foreach (var s in b.Stuecke)
                        Pruefe.Wahr(Math.Atan(Marktring.Deichsel * Math.Max(Math.Abs(s.KruemmungVon), Math.Abs(s.KruemmungBis))) * 180 / Math.PI <= 39.22, "Knick des Handkarrens über 39,22 Grad");
                for (var h = 0; h < 4; h++)
                    foreach (var (art, deichsel) in new[] { (P, 3.94), (G, 4.265) })
                    {
                        Pruefe.Wahr(Knick(r.Bewegung(art, a, h, -1).Ganz, deichsel) <= (art == P ? 25.3 : 27.4), $"{art} von {a} zum Halt {h}: Knick über der Grenze des Plans");
                        Pruefe.Wahr(Knick(r.Bewegung(art, -1, h, a).Ganz, deichsel) <= (art == P ? 25.3 : 27.4), $"{art} vom Halt {h} nach {a}: Knick über der Grenze des Plans");
                    }
            }
        });

        yield return ("Ring: 60 Bewegungen und 1.830 Paare wie in der unabhängig gerechneten Tafel", () =>
        {
            var r = Ring.Value;
            var zug = new List<Ringbewegung>();
            var paare = 0;
            foreach (var zeile in File.ReadLines(Vorlage("ringtafel-koeln.txt")))
            {
                var t = zeile.Split(';');
                double Zahl(string s) => double.Parse(s, CultureInfo.InvariantCulture);
                int Seite(string s) => "NSW".IndexOf(s, StringComparison.Ordinal);
                if (t[0] == "M")
                {
                    var art = t[2] == "P" ? P : G;
                    var b = t[3] switch
                    {
                        "hin" => r.Bewegung(art, Seite(t[4]), int.Parse(t[5]), -1),
                        "raus" => r.Bewegung(art, -1, int.Parse(t[4]), Seite(t[5])),
                        _ => r.Bewegung(art, Seite(t[4]), -1, Seite(t[5])),
                    };
                    Nah(Zahl(t[6]), b.Laenge, 0.02, zeile);
                    zug.Add(b);
                    continue;
                }
                paare++;
                var soll = t.Skip(3).Select(s => s.Split(',').Select(Zahl).ToArray()).ToList();
                var ist = r.Sperren(zug[int.Parse(t[1])], zug[int.Parse(t[2])], 1.1);
                Pruefe.Gleich(soll.Count, ist.Count, zeile + " → " + string.Join(" ", ist));
                for (var i = 0; i < soll.Count; i++)
                {
                    Nah(soll[i][0], ist[i].Von, 0.45, zeile);
                    Nah(soll[i][1], ist[i].Bis, 0.45, zeile);
                }
            }
            Pruefe.Gleich(60, zug.Count);
            Pruefe.Gleich(1830, paare);
        });

        yield return ("Drehen und Verschieben: vier Drehungen mit gleichen Bahnlängen, Rückgängig ergibt dieselbe Datei", () =>
        {
            var text = Ringpruefkarte.Text;
            var e = Kartenentwurf.AusJson(text, Katalog.Value);
            var vorher = e.ZuJson();
            var soll = Laengen(Ring.Value);
            foreach (var grad in new[] { 90.0, 180, 270 })
            {
                e.Versetzen("MarktSued", 45, 95.5, grad);
                var g = e.GebaeudeMit("MarktSued")!;
                Pruefe.Gleich(grad, g.Drehung);
                var karte = new Stadtkarte { Gebaeude = new List<Kartengebaeude> { new() { Kennung = "M", Katalog = Stadtkarte.MarktringKatalog, Punkt = new[] { g.X, g.Z }, Drehung = g.Drehung, Anschluesse = g.Anschluesse!.ToList(), Vorlage = 1 } } };
                karte.Wege.AddRange(Pruefkarte.Value.Wege.Where(w => w.Name is "Rheingasse" or "Rheingasse Süd" or "Malzbüchel").Select(w => new Kartenweg { Name = w.Name, Klasse = w.Klasse, Linie = w.Linie.Select(p => Gedreht(p, grad)).ToList() }));
                var ist = Laengen(Marktring.Fuer(karte)!);
                for (var i = 0; i < soll.Count; i++) Nah(soll[i], ist[i], 1e-3, $"Drehung {grad}, Länge {i}");
                e.Rueckgaengig();
                Pruefe.Gleich(vorher, e.ZuJson(), $"rückgängig nach {grad} Grad");
            }

            static double[] Gedreht(double[] p, double grad)
            {
                var (s, c) = grad switch { 90 => (1, 0), 180 => (0, -1), _ => (-1, 0) };
                var (x, z) = (p[0] - 39, p[1] - 103.5);
                return new[] { 45 + x * c + z * s, 95.5 - x * s + z * c };
            }
        });

        yield return ("Standardanschluss: Stellplatz der Vorlage an allen vier Seiten, Längen wie im Plan", () =>
        {
            var karte = new Stadtkarte
            {
                Gebaeude = new List<Kartengebaeude>
                {
                    new()
                    {
                        Kennung = "M", Katalog = Stadtkarte.MarktringKatalog, Vorlage = 1, Baustein = Katalog.Value.Finde(Stadtkarte.MarktringKatalog),
                        Anschluesse = new()
                        {
                            new() { Seite = "nord", Weg = "N", Achse = new[] { 0.0, 0 }, Einfahrt = new[] { 15.75, -6.5 }, Ausfahrt = new[] { -15.75, -6.5 } },
                            new() { Seite = "sued", Weg = "S", Achse = new[] { 0.0, 0 }, Einfahrt = new[] { -15.75, 6.5 }, Ausfahrt = new[] { 15.75, 6.5 } },
                            new() { Seite = "west", Weg = "W", Achse = new[] { 0.0, 0 }, Einfahrt = new[] { -5.8, -16 }, Ausfahrt = new[] { -5.8, 16 } },
                            new() { Seite = "ost", Weg = "O", Achse = new[] { 0.0, 0 }, Einfahrt = new[] { 5.8, 16 }, Ausfahrt = new[] { 5.8, -16 } },
                        },
                    },
                },
            };
            var r = Marktring.Fuer(karte)!;
            for (var a = 0; a < 4; a++)
            {
                var s = r.Stellplatz(a);
                Nah(16, r.Tiefe(a), 1e-9, "T");
                Nah(16, s.Rangierbereich, 1e-9, "R");
                Nah(17.12, s.Hinein.Laenge, 0.02, $"Anschluss {a} hinein");
                Nah(18.31, s.Hinaus.Laenge, 0.02, $"Anschluss {a} hinaus");
                var e = s.Hinein.Bahn.Punkte[^1];
                var w = s.Blick * Math.PI / 180;
                Nah(s.Punkt.X + Marktring.Deichsel * Math.Sin(w), e.X, 0.01, $"Anschluss {a} Ende x");
                Nah(s.Punkt.Z - Marktring.Deichsel * Math.Cos(w), e.Z, 0.01, $"Anschluss {a} Ende z");
                for (var h = 0; h < 4; h++)
                {
                    r.Bewegung(P, a, h, -1);
                    r.Bewegung(G, -1, h, a);
                }
                for (var b = 0; b < 4; b++) r.Bewegung(G, a, -1, b); // auch zurück in dieselbe Straße
            }
        });
    }

    static List<double> Laengen(Marktring r)
    {
        var l = new List<double>();
        for (var a = 0; a < r.Anschluesse.Count; a++)
        {
            for (var h = 0; h < 4; h++)
            {
                l.Add(r.Bewegung(G, a, h, -1).Laenge);
                l.Add(r.Bewegung(P, -1, h, a).Laenge);
            }
            var s = r.Stellplatz(a);
            l.Add(s.Hinein.Laenge);
            l.Add(s.Hinaus.Laenge);
            l.AddRange(s.Hoefe.SelectMany(h => new[] { h.Hinein.Laenge, h.Hinaus.ImRangierbereich }));
            if (s.Seitenstrasse is { } e) l.AddRange(new[] { e.Hinein.Laenge, e.Hinaus.Laenge });
        }
        return l;
    }
}
