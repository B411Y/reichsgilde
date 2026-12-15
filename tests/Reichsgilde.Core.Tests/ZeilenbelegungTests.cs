using Reichsgilde;
using Reichsgilde.Core.Bauen;
using Rechteck = Reichsgilde.Core.Bauen.Rechteck;

/// <summary>Häuserzeilen im Spiel (Plan 3, PR 5): Belegung der Fronten mit Modulen – Lage, Nachbarn, Haus an der Ecke, Völker, Stufen.</summary>
static class ZeilenbelegungTests
{
    static readonly Lazy<(Stadtkarte Karte, Stadtfronten Fronten)> Koeln = new(() =>
    {
        var karte = Stadtkarte.AusDatei(Datenpfad.Karte("koeln"));
        return (karte, karte.Fronten);
    });

    static readonly List<(string, double)> Gewichte = new() { ("mensch", 5), ("halbling", 2), ("zwerg", 2), ("elb", 1) };

    static List<Zeilenbelegung.Stueck> Start(Stadtfronten f) =>
        f.Parzellen.Where(p => !p.StartFrei).Select(p => new Zeilenbelegung.Stueck(p.Kennung, 0, p.Breite, Zeilenbelegung.Art.Kulisse)).ToList();

    /// <summary>Der Plan ohne Füllhäuser (die gewöhnlichen Häuser; mit Füllhäusern: FuellhaeuserTests.cs).</summary>
    static List<Zeilenbelegung.Haus> Plan(IReadOnlyList<Zeilenbelegung.Stueck> stuecke, IReadOnlyList<Rechteck>? grund = null)
    {
        var (karte, f) = Koeln.Value;
        grund ??= Array.Empty<Rechteck>();
        var m = Zeilenbelegung.MischungFuer(Gewichte, Zeilenbelegung.Planen(f, stuecke, grund, karte.Wege, new Zeilenbelegung.Mischung(Gewichte, 0), null, null));
        return Zeilenbelegung.Planen(f, stuecke, grund, karte.Wege, m, null, null);
    }

    /// <summary>Liegt der Punkt im Grundriss des Hauses (um <paramref name="rand"/> Meter nach innen verkleinert)?</summary>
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
        ("Zeilenbelegung Köln: jede bebaute Parzelle ab 4 m trägt ein Haus mit dem passenden Modul, zweimal gerechnet gleich", () =>
        {
            var f = Koeln.Value.Fronten;
            var plan = Plan(Start(f));
            Pruefe.Gleich(f.Parzellen.Count(p => !p.StartFrei && p.Breite >= 4 - 1e-6), plan.Count, "Häuser");
            foreach (var h in plan)
            {
                var p = f.Finde(h.Parzelle)!;
                Pruefe.Gleich(p.Art == Parzellenart.Eckhaus ? "k_g8" : "k_g" + (int)Math.Round(p.Breite), h.Modul, h.Parzelle);
                Pruefe.Wahr(Zeilenplan.SatzVon(h.Satz) is not null, h.Satz);
                Pruefe.Gleich(p.Stufe, Zeilenplan.SatzVon(h.Satz)!.Stufe, "Stufe der Kulisse nach der Lage " + h.Parzelle);
            }
            Pruefe.Gleich(string.Join(";", plan), string.Join(";", Plan(Start(f))), "fest");
        }),

        ("Zeilenbelegung Köln: keine zwei Häuser durchdringen sich, Nachbarn in der Zeile stehen Fassade an Fassade, Einzelhäuser frei", () =>
        {
            var plan = Plan(Start(Koeln.Value.Fronten));
            for (var i = 0; i < plan.Count; i++)
                for (var j = 0; j < plan.Count; j++)
                    if (i != j && Proben(plan[i]).Any(p => Innen(plan[j], p.X, p.Z, 0.05)))
                        throw new Exception($"{plan[i].Parzelle} durchdringt {plan[j].Parzelle}");
            // Zwei bebaute Parzellen nebeneinander in einer Zeile sind Nachbarn (Fassade an Fassade), auch an kleinen Knicken der Front
            var f = Koeln.Value.Fronten;
            var paare = 0;
            foreach (var a in f.Abschnitte.Where(a => a.Zeile))
                for (var i = 0; i + 1 < a.Parzellen.Count; i++)
                {
                    if (plan.FirstOrDefault(h => h.Parzelle == a.Parzellen[i].Kennung) is not { } hp || plan.FirstOrDefault(h => h.Parzelle == a.Parzellen[i + 1].Kennung) is not { } hq) continue;
                    if (hp.EckGiebel > 0 || hq.EckGiebel > 0) continue;   // Haus an der Ecke: Rahmen evtl. gedreht
                    Pruefe.Wahr(a.Links ? hp.NachbarRechts && hq.NachbarLinks : hp.NachbarLinks && hq.NachbarRechts, $"{hp.Parzelle} und {hq.Parzelle} sind Nachbarn");
                    paare++;
                }
            Pruefe.Wahr(paare > 50, $"Köln hat Häuser Fassade an Fassade, waren {paare}");
            Pruefe.Wahr(plan.Where(h => !h.Zeile).All(h => !h.NachbarLinks && !h.NachbarRechts), "Einzelhäuser vor der Mauer ohne Nachbarn");
        }),

        ("Zeilenbelegung Köln: an der Ecke steht ein normales Giebelhaus mit zufälliger Giebelrichtung, gleiche Grundfläche, Vorderseite frei, fest bei jeder Rechnung", () =>
        {
            var f = Koeln.Value.Fronten;
            var plan = Plan(Start(f));
            var ecken = plan.Where(h => h.EckGiebel > 0).ToList();
            Pruefe.Wahr(ecken.Count > 0, "Köln hat Häuser an der Ecke");
            Pruefe.Wahr(ecken.Any(e => e.EckGiebel == 1) && ecken.Any(e => e.EckGiebel == 2), $"beide Giebelrichtungen kommen vor ({ecken.Count(e => e.EckGiebel == 1)} / {ecken.Count(e => e.EckGiebel == 2)})");
            Pruefe.Gleich(0, plan.Count(h => h.Modul.StartsWith("eck")), "kein Eckhaus-Modul");
            foreach (var e in ecken)
            {
                Pruefe.Gleich("k_g8", e.Modul);
                // Grundfläche: dieselbe Mitte wie die 8 × 8 m der Parzelle (links der Laufrichtung: A + R · 4 + T · 4; rechts ebenso)
                var p = f.Finde(e.Parzelle)!;
                var (cx, cz) = (p.Ax + p.Rx * 4 + p.Tx * 4, p.Az + p.Rz * 4 + p.Tz * 4);
                Pruefe.Ungefaehr(cx, e.Mitte.X, 0.05); Pruefe.Ungefaehr(cz, e.Mitte.Z, 0.05);
                // Vorderseite: 2 m davor in halber Breite steht kein Haus
                var (x, z) = (e.Ox + e.Ex * 4 - e.Tx * 2, e.Oz + e.Ez * 4 - e.Tz * 2);
                Pruefe.Wahr(!plan.Any(h => h != e && Innen(h, x, z, 0)), $"Vorderseite von {e.Parzelle} frei");
            }
            Pruefe.Gleich(string.Join(";", ecken.Select(e => e.Parzelle + e.EckGiebel)), string.Join(";", Plan(Start(f)).Where(h => h.EckGiebel > 0).Select(e => e.Parzelle + e.EckGiebel)), "fest");
        }),

        ("Zeilenbelegung Köln: Halblinge stehen in Zeilen nur am Zeilenende und kommen insgesamt etwa auf ihr Gewicht (20 %)", () =>
        {
            var plan = Plan(Start(Koeln.Value.Fronten));
            Pruefe.Wahr(plan.Where(h => h.Zeile && h.Satz.StartsWith("halbling")).All(h => h.AmEnde), "Halblinge nur am Zeilenende");
            var anteil = plan.Count(h => h.Satz.StartsWith("halbling")) / (double)plan.Count;
            Pruefe.Wahr(anteil > 0.12 && anteil < 0.28, $"Anteil Halblinge {anteil:0.00}");
            foreach (var v in new[] { "mensch", "zwerg", "elb" }) Pruefe.Wahr(plan.Any(h => h.Satz.StartsWith(v)), v + " kommt vor");
        }),

        ("Zeilenbelegung: Einwohnerhaus nach Volk und Stufe der Bewohner, Grundstück als Nachbar, Rest unter 4 m bleibt leer, schmaleres Stück bekommt das kleinere Modul", () =>
        {
            var f = Koeln.Value.Fronten;
            var a = f.Abschnitte.First(x => x.Zeile && x.Parzellen.Count >= 4 && x.Parzellen.Take(4).All(p => p.Art == Parzellenart.Zeilenhaus && p.Breite >= 6 - 1e-6));
            var (p0, p1, p2, p3) = (a.Parzellen[0], a.Parzellen[1], a.Parzellen[2], a.Parzellen[3]);
            var stuecke = new List<Zeilenbelegung.Stueck>
            {
                new(p0.Kennung, 0, p0.Breite, Zeilenbelegung.Art.Einwohnerhaus, "zwerg", 3, 17),
                new(p2.Kennung, 0, p2.Breite - 1, Zeilenbelegung.Art.Kulisse),
                new(p3.Kennung, 0, 3, Zeilenbelegung.Art.Kulisse),
            };
            // p1 trägt ein Grundstück (Spielerhaus)
            var grund = new List<Rechteck> { new(p1.Ax, p1.Az, p1.Rx, p1.Rz, p1.Tx, p1.Tz, p1.Breite, p1.Tiefe) };
            var plan = Plan(stuecke, grund);
            var h0 = plan.Single(h => h.Parzelle == p0.Kennung);
            Pruefe.Gleich("zwerg_s3", h0.Satz);
            Pruefe.Gleich(17, h0.Einwohnerhaus);
            Pruefe.Wahr(h0.NachbarLinks || h0.NachbarRechts, "das Grundstück ist Nachbar des Einwohnerhauses");
            var h2 = plan.Single(h => h.Parzelle == p2.Kennung);
            Pruefe.Gleich(Zeilenplan.KoerperFuer(p2.Breite - 1), h2.Modul);
            Pruefe.Wahr(h2.NachbarLinks || h2.NachbarRechts, "das Grundstück ist Nachbar der Kulisse");
            Pruefe.Wahr(plan.All(h => h.Parzelle != p3.Kennung), "3-m-Rest ohne Haus");
            Pruefe.Wahr(plan.All(h => h.Parzelle != p1.Kennung), "das Grundstück plant die Darstellung nicht");
        }),
        ("Zeilenbelegung: nach einem schrägen Anschnitt ragt kein Giebel über das Reststück", () =>
        {
            var p = Koeln.Value.Fronten.Parzellen.First(p => p.Art == Parzellenart.Eckhaus && p.Breite >= 8);
            foreach (var breite in new[] { 3.99, 5.99, 7.99 })
            {
                var rest = new Zeilenbelegung.Stueck(p.Kennung, 0, breite, Zeilenbelegung.Art.Kulisse);
                var plan = Plan(new[] { rest });
                Pruefe.Gleich(breite < 4 ? 0 : 1, plan.Count);
                Pruefe.Wahr(plan.All(h => h.Breite <= breite), $"Giebel breiter als {breite} m");
            }
        }),
    };
}
