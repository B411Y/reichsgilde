using Reichsgilde;
using Reichsgilde.Core.Bauen;
using Rechteck = Reichsgilde.Core.Bauen.Rechteck;

/// <summary>Füllhäuser (Nutzer, 05.12.2026): eingeschossige Kulissenhäuser in den Zeilen – Anteil, Obergrenze nebeneinander, Breite, Lage, fest bei jeder Rechnung.</summary>
static class FuellhaeuserTests
{
    static readonly Lazy<(Stadtkarte Karte, Stadtfronten Fronten)> Koeln = new(() =>
    {
        var karte = Stadtkarte.AusDatei(Datenpfad.Karte("koeln"));
        return (karte, karte.Fronten);
    });

    static readonly List<(string, double)> Gewichte = new() { ("mensch", 5), ("halbling", 2), ("zwerg", 2), ("elb", 1) };

    static List<Zeilenbelegung.Stueck> Start(Stadtfronten f) =>
        f.Parzellen.Where(p => !p.StartFrei).Select(p => new Zeilenbelegung.Stueck(p.Kennung, 0, p.Breite, Zeilenbelegung.Art.Kulisse)).ToList();

    static List<Zeilenbelegung.Haus> Plan(IReadOnlyList<Zeilenbelegung.Stueck> stuecke, bool fuell = true)
    {
        var (karte, f) = Koeln.Value;
        var leer = Array.Empty<Rechteck>();
        var plan = fuell ? Fuellhausplan.Planen(f, karte) : null;
        var m = Zeilenbelegung.MischungFuer(Gewichte, Zeilenbelegung.Planen(f, stuecke, leer, karte.Wege, new Zeilenbelegung.Mischung(Gewichte, 0), null, plan));
        return Zeilenbelegung.Planen(f, stuecke, leer, karte.Wege, m, null, plan);
    }

    static bool Innen(Zeilenbelegung.Haus h, double x, double z, double rand)
    {
        var (dx, dz) = (x - h.Ox, z - h.Oz);
        var u = dx * h.Ex + dz * h.Ez;
        var w = dx * h.Tx + dz * h.Tz;
        return u > rand && u < h.Breite - rand && w > rand && w < h.TiefeWirksam - rand;
    }

    static IEnumerable<(double X, double Z)> Proben(Zeilenbelegung.Haus h)
    {
        foreach (var u in new[] { 0.3, h.Breite / 2, h.Breite - 0.3 })
            foreach (var w in new[] { 0.3, h.TiefeWirksam / 2, h.TiefeWirksam - 0.3 })
                yield return (h.Ox + h.Ex * u + h.Tx * w, h.Oz + h.Ez * u + h.Tz * w);
    }

    /// <summary>Wie tief dringen zwei gedrehte Rechtecke ineinander (m)? 0 = frei oder nur Berührung (Trennachsenprüfung über die vier Achsen).</summary>
    static double Eindringtiefe((double X, double Z)[] a, (double X, double Z)[] b)
    {
        var tiefe = double.MaxValue;
        foreach (var r in new[] { a, b })
            for (var i = 0; i < 2; i++)
            {
                var (ax, az) = (r[i + 1].X - r[i].X, r[i + 1].Z - r[i].Z);
                var l = Math.Sqrt(ax * ax + az * az);
                (ax, az) = (-az / l, ax / l);
                double Proj((double X, double Z) p) => p.X * ax + p.Z * az;
                var (amin, amax) = (a.Min(Proj), a.Max(Proj));
                var (bmin, bmax) = (b.Min(Proj), b.Max(Proj));
                var d = Math.Min(amax, bmax) - Math.Max(amin, bmin);
                if (d <= 0) return 0;
                tiefe = Math.Min(tiefe, d);
            }
        return tiefe;
    }

    /// <summary>Eckpunkte des Rechtecks u0..u1 × v0..v1 im Rahmen des Hauses (Reihenfolge so, dass Nachbarn Kanten sind).</summary>
    static (double X, double Z)[] Rahmenrechteck(Zeilenbelegung.Haus h, double u0, double u1, double v0, double v1) =>
        new[] { (u0, v0), (u1, v0), (u1, v1), (u0, v1) }.Select(p => (h.Ox + h.Ex * p.Item1 + h.Tx * p.Item2, h.Oz + h.Ez * p.Item1 + h.Tz * p.Item2)).ToArray();

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Füllhäuser: Auswahl nach Streuwert – etwa jedes vierte Haus (seit 05.12.2026, vorher jedes dritte), nie mehr als drei nebeneinander, zweimal gerechnet gleich", () =>
        {
            var schluessel = Enumerable.Range(0, 6000).Select(i => "P" + i + "|" + (i % 7) * 400).ToList();
            var a = Fuellhaeuser.Bestimmen(schluessel);
            Pruefe.Gleich(string.Join("", a.Select(x => x ? "1" : "0")), string.Join("", Fuellhaeuser.Bestimmen(schluessel).Select(x => x ? "1" : "0")), "fest");
            var anteil = a.Count(x => x) / (double)a.Length;
            Pruefe.Wahr(anteil > 0.22 && anteil < 0.27, $"Anteil {anteil:0.000}");
            int reihe = 0, laengste = 0;
            foreach (var x in a) { reihe = x ? reihe + 1 : 0; laengste = Math.Max(laengste, reihe); }
            Pruefe.Gleich(Fuellhaeuser.MaxReihe, laengste, "längste Reihe");
            // eine Zeile mit lauter Wunsch-Häusern wird gekappt: der Wunsch allein (ohne Obergrenze) hätte längere Reihen
            var wunsch = schluessel.Select(k => Zeilenplan.Streuwert(k + "|fuellhaus") % Fuellhaeuser.Nenner == 0).ToArray();
            var ohne = 0; reihe = 0;
            foreach (var x in wunsch) { reihe = x ? reihe + 1 : 0; ohne = Math.Max(ohne, reihe); }
            Pruefe.Wahr(ohne > Fuellhaeuser.MaxReihe, $"ohne Obergrenze gäbe es {ohne} nebeneinander");
        }),

        ("Füllhäuser: jeder Platz von 4 bis 14 m bekommt ein Modell, das sich um höchstens ein Fünftel in der Breite ändern muss; alle acht Modelle haben ihre Breite", () =>
        {
            foreach (var b in new[] { 4.0, 6.0, 8.0, 10.0, 12.0, 14.0 })
                for (var i = 0; i < 20; i++)
                {
                    var art = Fuellhaeuser.Waehlen(b, "x" + i)!;
                    var streck = b / art.Breite;
                    Pruefe.Wahr(streck >= Fuellhaeuser.StreckMin - 1e-6 && streck <= Fuellhaeuser.StreckMax + 1e-6, $"{b} m mit {art.Modul} ({art.Breite} m) Faktor {streck:0.00}");
                }
            Pruefe.Gleich(8, Fuellhaeuser.Alle.Length);
            Pruefe.Gleich(8, Fuellhaeuser.Alle.Select(a => a.Modul).Distinct().Count());
            Pruefe.Wahr(Fuellhaeuser.Alle.All(a => Fuellhaeuser.Ist(a.Modul) && !Fuellhaeuser.Ist("k_g4") && Zeilenplan.Breite(a.Modul) == 0), "Füllhaus-Modulnamen sind keine Zeilenmodule");
        }),
        ("Füllhäuser: auf einem Platz kommt jedes Modell vor, das in den Streckbereich passt – auch die breiten Traufhäuser auf 8 m (Wurf aus den höheren Bits, 05.12.2026)", () =>
        {
            // Früher nahm der Modellwurf die untersten Bits des Streuwerts; die hängen nur an der Zahl der ungeraden Zeichen, auf 8 m kam darum fast nur f_g6_stroh.
            foreach (var b in new[] { 4.0, 6.0, 8.0 })
            {
                var passend = Fuellhaeuser.Alle.Where(a => b / a.Breite is >= Fuellhaeuser.StreckMin - 1e-6 and <= Fuellhaeuser.StreckMax + 1e-6).Select(a => a.Modul).ToList();
                var gewaehlt = Enumerable.Range(0, 400).Select(i => Fuellhaeuser.Waehlen(b, "P" + i + "|" + (i % 7) * 400)!.Modul).ToList();
                foreach (var m in passend)
                {
                    var n = gewaehlt.Count(x => x == m);
                    Pruefe.Wahr(n > 400 / passend.Count / 2, $"{b} m: {m} {n} von 400 (passend {passend.Count})");
                }
            }
            Pruefe.Wahr(Fuellhaeuser.Waehlen(8, "x") is not null && new[] { "f_g8_ziegel", "f_t6_stroh", "f_t6_ziegel" }
                .All(m => Enumerable.Range(0, 400).Any(i => Fuellhaeuser.Waehlen(8, "x" + i)!.Modul == m)), "Traufhäuser 8,5 und 10 m auf einem Platz von 8 m");
        }),

        ("Füllhäuser Köln: rund ein Viertel der Kulissen, nie mehr als drei in einer Reihe, nur Kulissen, nur Menschen, keine Ecke, Breite im Streckbereich", () =>
        {
            var f = Koeln.Value.Fronten;
            var plan = Plan(Start(f));
            var fuell = plan.Where(h => Fuellhaeuser.Ist(h.Modul) && !Fuellhaeuser.IstEckL(h.Modul)).ToList();
            var anteil = fuell.Count / (double)plan.Count;
            Pruefe.Wahr(anteil > 0.15 && anteil < 0.33, $"Anteil Füllhäuser {anteil:0.00} ({fuell.Count} von {plan.Count})");
            foreach (var h in fuell)
            {
                Pruefe.Gleich("mensch_s1", h.Satz, h.Parzelle);
                Pruefe.Gleich(0, h.EckGiebel, "keine Ecke " + h.Parzelle);
                Pruefe.Gleich(0, h.Einwohnerhaus, "kein Einwohnerhaus " + h.Parzelle);
                Pruefe.Wahr(h.VolkFest, "Volk fest, nicht in der Völkermischung");
                var streck = h.Breite / Fuellhaeuser.Von(h.Modul)!.Breite;
                Pruefe.Wahr(streck >= Fuellhaeuser.StreckMin - 1e-6 && streck <= Fuellhaeuser.StreckMax + 1e-6, $"{h.Parzelle}: {h.Modul} auf {h.Breite} m, Faktor {streck:0.00}");
            }
            int reihe = 0, laengste = 0;
            string? abschnitt = null;
            foreach (var h in plan)
            {
                if (h.Abschnitt != abschnitt) { abschnitt = h.Abschnitt; reihe = 0; }
                reihe = Fuellhaeuser.Ist(h.Modul) ? reihe + 1 : 0;
                laengste = Math.Max(laengste, reihe);
            }
            Pruefe.Wahr(laengste <= Fuellhaeuser.MaxReihe && laengste >= 1, $"längste Reihe {laengste}");
            // Zwei Plätze zu einem breiten Haus (F16, 05.12.2026): Der Kern legt die Paare fest (Fuellhausplan.Paare); jedes wird genau ein Haus über beide Plätze
            var kern = Fuellhausplan.Planen(f, Koeln.Value.Karte);
            Pruefe.Wahr(kern.Paare.Count >= 5, $"Köln: {kern.Paare.Count} Paare (F17 B: jedes zweite mögliche)");
            var breit = fuell.Where(h => h.Breite >= Fuellhaeuser.PaarMin - 1e-6).ToList();
            Pruefe.Gleich(kern.Paare.Count, breit.Count, "jedes Paar des Kerns ein breites Haus");
            foreach (var h in breit)
            {
                Pruefe.Wahr(h.Breite <= Fuellhaeuser.PaarMax + 1e-6, $"breites Füllhaus {h.Parzelle} {h.Breite} m");
                Pruefe.Wahr(h.Modul is "f_t8_stroh" or "f_t8_ziegel", $"Paar {h.Parzelle} trägt ein Modell, das auf keinen einzelnen Platz passt ({h.Modul})");
                Pruefe.Wahr(kern.Paare.Any(pp => pp.Erste == h.Parzelle || pp.Zweite == h.Parzelle), $"{h.Parzelle} ist ein Paar des Kerns");
                Pruefe.Wahr(plan.Count(x => x.Parzelle == h.Parzelle) == 1, $"breites Füllhaus {h.Parzelle}");
            }
            // die Wurfregel der Darstellung gilt nur noch zum Messen (--fuelltest=1, ohne Plan des Kerns): Summe 10 bis 14 m, etwa jedes zweite Paar
            var wuerfe = Enumerable.Range(0, 400).Count(i => Fuellhaeuser.Paar(6, 6, "P" + i));
            Pruefe.Wahr(wuerfe is > 150 and < 250, $"Wurf auf etwa jedes zweite Paar ({wuerfe} von 400)");
            Pruefe.Wahr(Enumerable.Range(0, 400).All(i => !Fuellhaeuser.Paar(4, 4, "P" + i) && !Fuellhaeuser.Paar(8, 8, "P" + i)), "nur 10 bis 14 m zusammen");
            // alle acht Modelle stehen in Köln (F16: die Traufhäuser auf einem 8-m-Platz, f_t8_stroh und f_t8_ziegel auf Paaren; F17 B: mindestens einmal)
            foreach (var a in Fuellhaeuser.Alle)
                Pruefe.Wahr(fuell.Count(h => h.Modul == a.Modul) >= 1, $"{a.Modul} in Köln ({fuell.Count(h => h.Modul == a.Modul)})");
            Pruefe.Gleich(string.Join(";", plan), string.Join(";", Plan(Start(f))), "fest");
        }),

        ("Füllhäuser Köln: keine Überlappung (auch mit den gewöhnlichen Häusern), die Mitte jedes gewöhnlichen Hauses bleibt belegt", () =>
        {
            var f = Koeln.Value.Fronten;
            var mit = Plan(Start(f));
            var ohne = Plan(Start(f), false);
            for (var i = 0; i < mit.Count; i++)
                for (var j = 0; j < mit.Count; j++)
                    if (i != j && Proben(mit[i]).Any(p => Innen(mit[j], p.X, p.Z, 0.05)))
                        throw new Exception($"{mit[i].Parzelle} durchdringt {mit[j].Parzelle}");
            // jedes Haus ohne Füllhäuser (Ecken ausgenommen) liegt zur Hälfte seiner Fläche in einem Haus mit Füllhäusern – die Plätze bleiben belegt
            foreach (var h in ohne.Where(h => h.EckGiebel == 0))
            {
                var (mx, mz) = h.Mitte;
                Pruefe.Wahr(mit.Any(m => Innen(m, mx, mz, 0)), $"Mitte von {h.Parzelle} ist belegt");
            }
        }),

        ("Füllhäuser: Einwohnerhäuser und Kulissen mit festem Volk bleiben gewöhnliche Häuser, die Nachbarn eines Füllhauses sehen es als Nachbar", () =>
        {
            var f = Koeln.Value.Fronten;
            var stuecke = Start(f).Select((s, i) => i % 2 == 0 ? s : new Zeilenbelegung.Stueck(s.Parzelle, s.Von, s.Bis, Zeilenbelegung.Art.Einwohnerhaus, "zwerg", 2, 100 + i)).ToList();
            var plan = Plan(stuecke);
            Pruefe.Wahr(plan.Where(h => h.Einwohnerhaus > 0).All(h => !Fuellhaeuser.Ist(h.Modul)), "Einwohnerhaus ist nie Füllhaus");
            Pruefe.Wahr(plan.Where(h => h.Satz.StartsWith("zwerg")).All(h => h.Modul.StartsWith("k_")), "festes Volk: Zeilenmodul");
            var alle = Plan(Start(f));
            foreach (var h in alle.Where(h => Fuellhaeuser.Ist(h.Modul) && h.Zeile))
            {
                var (mx, mz) = h.Mitte;
                var links = alle.Any(o => o != h && Innen(o, h.Ox - h.Ex * 0.4 + h.Tx * 4, h.Oz - h.Ez * 0.4 + h.Tz * 4, 0));
                var rechts = alle.Any(o => o != h && Innen(o, h.Ox + h.Ex * (h.Breite + 0.4) + h.Tx * 4, h.Oz + h.Ez * (h.Breite + 0.4) + h.Tz * 4, 0));
                Pruefe.Gleich(links, h.NachbarLinks, "Nachbar links " + h.Parzelle);
                Pruefe.Gleich(rechts, h.NachbarRechts, "Nachbar rechts " + h.Parzelle);
            }
        }),

        ("L-Eckhaus Köln: ersetzt auf Wurf das Giebelhaus der Ecke, beide Dachvarianten und beide Eckarten kommen vor, Nachbarn machen Platz, keine Überlappung, fest bei jeder Rechnung", () =>
        {
            var f = Koeln.Value.Fronten;
            var plan = Plan(Start(f));
            var ohne = Plan(Start(f), false);
            var ls = plan.Where(h => Fuellhaeuser.IstEckL(h.Modul)).ToList();
            var ecken = ohne.Where(h => h.EckGiebel > 0).Select(h => h.Parzelle).ToHashSet();
            Pruefe.Wahr(ls.Count > 0, "Köln hat L-Eckhäuser");
            var wuerfe = ecken.Select(e => (int)((Zeilenplan.Streuwert(e + "|eckldach") >> 8) % (uint)Fuellhaeuser.EckL.Length)).Distinct().Count();
            Pruefe.Gleich(2, wuerfe, "beide Dachvarianten werden gewürfelt (Ziegel und Stroh)");
            Pruefe.Wahr(plan.Count(h => h.EckGiebel > 0 && h.Modul == "k_g8") > 0, "auch Giebelhäuser an Ecken bleiben");
            Pruefe.Wahr(ls.All(h => ecken.Contains(h.Parzelle)), "L nur an Ecken");
            foreach (var h in ls)
            {
                Pruefe.Wahr(h.VolkFest && h.Satz == "mensch_s1" && h.Einwohnerhaus == 0, "Kulisse, Mensch");
                Pruefe.Wahr(h.Breite >= 11.1 && h.Breite <= 17.6 && h.TiefeWirksam >= 11.1 && h.TiefeWirksam <= 17.6, $"{h.Parzelle}: {h.Breite} × {h.TiefeWirksam}");
                // Streckung 0,8 bis 1,25 (Modell 14 × 14 m)
                Pruefe.Wahr(h.Breite / Fuellhaeuser.EckMass is >= 0.8 and <= 1.25 && h.TiefeWirksam / Fuellhaeuser.EckMass is >= 0.8 and <= 1.25, "Streckung " + h.Parzelle);
            }
            // keine Überlappung: Proben im Flügel A (u ab 6) und im Flügel B (v ab 6) gegen alle anderen Häuser
            foreach (var l in ls)
            {
                var punkte = new List<(double, double)>();
                foreach (var fu in new[] { 0.1, 0.5, 0.9 })
                    foreach (var fv in new[] { 0.1, 0.5, 0.9 })
                    {
                        var (ua, va) = (6 + (l.Breite - 6) * fu, l.TiefeWirksam * fv);     // Flügel A
                        var (ub, vb) = (6 * fu, 6 + (l.TiefeWirksam - 6) * fv);            // Flügel B
                        punkte.Add((l.Ox + l.Ex * ua + l.Tx * va, l.Oz + l.Ez * ua + l.Tz * va));
                        punkte.Add((l.Ox + l.Ex * ub + l.Tx * vb, l.Oz + l.Ez * ub + l.Tz * vb));
                    }
                foreach (var o in plan.Where(o => o != l))
                    foreach (var (x, z) in punkte)
                    {
                        var (dx, dz) = (x - o.Ox, z - o.Oz);
                        var (u, w) = (dx * o.Ex + dz * o.Ez, dx * o.Tx + dz * o.Tz);
                        Pruefe.Wahr(!(u > 0.05 && u < o.Breite - 0.05 && w > 0.05 && w < o.TiefeWirksam - 0.05), $"{l.Parzelle} durchdringt {o.Parzelle}");
                    }
            }
            Pruefe.Gleich(string.Join(";", plan), string.Join(";", Plan(Start(f))), "fest");
            // Der Platz an der Ecke (u und v unter 6) bleibt frei von Häusern
            foreach (var l in ls)
            {
                var (x, z) = (l.Ox + l.Ex * 3 + l.Tx * 3, l.Oz + l.Ez * 3 + l.Tz * 3);
                foreach (var o in plan.Where(o => o != l))
                {
                    var (dx, dz) = (x - o.Ox, z - o.Oz);
                    var (u, w) = (dx * o.Ex + dz * o.Ez, dx * o.Tx + dz * o.Tz);
                    Pruefe.Wahr(!(u > 0 && u < o.Breite && w > 0 && w < o.TiefeWirksam), $"Platz von {l.Parzelle} frei");
                }
            }
        }),
        ("L-Eckhaus Köln: beide Flügel (ganze Rechtecke, nicht nur Proben) dringen in kein anderes Haus ein (höchstens 0,3 m, Dachüberstand nicht gerechnet)", () =>
        {
            var f = Koeln.Value.Fronten;
            var plan = Plan(Start(f));
            foreach (var l in plan.Where(h => Fuellhaeuser.IstEckL(h.Modul)))
            {
                var flaeche = new[] { Rahmenrechteck(l, Fuellhaeuser.EckPlatzU * l.Breite / Fuellhaeuser.EckMass, l.Breite, 0, l.TiefeWirksam), Rahmenrechteck(l, 0, Fuellhaeuser.EckPlatzU * l.Breite / Fuellhaeuser.EckMass, Fuellhaeuser.EckPlatzV * l.TiefeWirksam / Fuellhaeuser.EckMass, l.TiefeWirksam) };
                foreach (var o in plan.Where(o => o != l))
                {
                    var rahmen = Rahmenrechteck(o, 0, o.Breite, 0, o.TiefeWirksam);
                    foreach (var fl in flaeche)
                    {
                        Pruefe.Wahr(Eindringtiefe(fl, rahmen) <= 0.3, $"{l.Parzelle} ({l.Ox:0.0},{l.Oz:0.0}) dringt {Eindringtiefe(fl, rahmen):0.00} m in {o.Parzelle} {o.Modul} ({o.Ox:0.0},{o.Oz:0.0}) ein");
                    }
                }
            }
        }),
    };
}
