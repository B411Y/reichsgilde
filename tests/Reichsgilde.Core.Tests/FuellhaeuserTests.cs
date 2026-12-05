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
        var m = Zeilenbelegung.MischungFuer(Gewichte, Zeilenbelegung.Planen(f, stuecke, leer, karte.Wege, new Zeilenbelegung.Mischung(Gewichte, 0), null, fuell));
        return Zeilenbelegung.Planen(f, stuecke, leer, karte.Wege, m, null, fuell);
    }

    static bool Innen(Zeilenbelegung.Haus h, double x, double z, double rand)
    {
        var (dx, dz) = (x - h.Ox, z - h.Oz);
        var u = dx * h.Ex + dz * h.Ez;
        var w = dx * h.Tx + dz * h.Tz;
        return u > rand && u < h.Breite - rand && w > rand && w < Zeilenplan.Tiefe - rand;
    }

    static IEnumerable<(double X, double Z)> Proben(Zeilenbelegung.Haus h)
    {
        foreach (var u in new[] { 0.3, h.Breite / 2, h.Breite - 0.3 })
            foreach (var w in new[] { 0.3, Zeilenplan.Tiefe / 2, Zeilenplan.Tiefe - 0.3 })
                yield return (h.Ox + h.Ex * u + h.Tx * w, h.Oz + h.Ez * u + h.Tz * w);
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Füllhäuser: Auswahl nach Streuwert – etwa jedes dritte Haus, nie mehr als drei nebeneinander, zweimal gerechnet gleich", () =>
        {
            var schluessel = Enumerable.Range(0, 6000).Select(i => "P" + i + "|" + (i % 7) * 400).ToList();
            var a = Fuellhaeuser.Bestimmen(schluessel);
            Pruefe.Gleich(string.Join("", a.Select(x => x ? "1" : "0")), string.Join("", Fuellhaeuser.Bestimmen(schluessel).Select(x => x ? "1" : "0")), "fest");
            var anteil = a.Count(x => x) / (double)a.Length;
            Pruefe.Wahr(anteil > 0.29 && anteil < 0.36, $"Anteil {anteil:0.000}");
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

        ("Füllhäuser Köln: rund ein Drittel der Kulissen, nie mehr als drei in einer Reihe, nur Kulissen, nur Menschen, keine Ecke, Breite im Streckbereich", () =>
        {
            var f = Koeln.Value.Fronten;
            var plan = Plan(Start(f));
            var fuell = plan.Where(h => Fuellhaeuser.Ist(h.Modul)).ToList();
            var anteil = fuell.Count / (double)plan.Count;
            Pruefe.Wahr(anteil > 0.2 && anteil < 0.4, $"Anteil Füllhäuser {anteil:0.00} ({fuell.Count} von {plan.Count})");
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
            Pruefe.Wahr(fuell.Any(h => h.Breite >= Fuellhaeuser.PaarMin - 1e-6), "zwei Plätze zu einem breiten Haus kommen vor");
            Pruefe.Wahr(fuell.Select(h => h.Modul).Distinct().Count() >= 6, $"viele der acht Modelle kommen vor ({fuell.Select(h => h.Modul).Distinct().Count()})");
            Pruefe.Gleich(string.Join(";", plan), string.Join(";", Plan(Start(f))), "fest");
        }),

        ("Füllhäuser Köln: keine Überlappung (auch mit den gewöhnlichen Häusern), die Fläche der Plätze bleibt ganz belegt (Breite in der Summe gleich)", () =>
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
            Pruefe.Gleich(Math.Round(ohne.Sum(h => h.Breite), 3), Math.Round(mit.Sum(h => h.Breite), 3), "Summe der Breiten");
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
    };
}
