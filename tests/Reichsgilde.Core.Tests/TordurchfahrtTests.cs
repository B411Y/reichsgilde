using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;

/// <summary>
/// Freie Tore auf jeder Karte (25.12.2026). Wo Mauerstücke, Türme und Torburgen stehen, rechnet der Kern aus der Linie der Mauer
/// (<see cref="Mauerplan"/>). Steht ein Tor auf einer Ecke der Linie, kürzt er nur eine der beiden Strecken, und das erste Mauerstück der anderen steht in
/// der Durchfahrt – so war es in Köln an fünf Toren. Ein Tor gehört darum auf eine gerade Strecke, mindestens <see cref="Mauerplan.TorAbstand"/> von
/// jeder Ecke entfernt (Köln: Koeln.TorstreckenAnlegen). Geprüft wird jede Karte unter game/karten, auch eine neue; Ausnahmen gibt es keine.
/// </summary>
static class TordurchfahrtTests
{
    // Halbe Maße der Modelle (stadtmauer.glb, stadtmauer_koeln.glb) in Metern: Durchfahrt 3,6 m breit, Torburg 9 m tief (wie TorwegeTests) und zu beiden
    // Seiten bis 7,9 m neben der Tormitte geschlossen, Mauer 2 m dick; Halbmesser von Mauerturm und Eckturm
    const double DurchfahrtHalb = 1.8, TiefeHalb = 4.5, BurgHalb = 7.9, MauerHalb = 1, Mauerturm = 2.8, Eckturm = 3.6;

    public static IEnumerable<(string, Action)> Alle()
    {
        foreach (var datei in Directory.GetFiles(Path.GetDirectoryName(Datenpfad.Karte("koeln"))!, "*.json").OrderBy(p => p, StringComparer.Ordinal))
            yield return ($"Tordurchfahrt: Karte {Path.GetFileNameWithoutExtension(datei)} – in keinem Tor steht ein Mauerstück oder ein Turm, und neben jedem Tor geht die Mauer ohne Lücke weiter", () =>
            {
                foreach (var m in Stadtkarte.AusDatei(datei).Mauern)
                {
                    var plan = Mauerplan.Von(m);
                    Pruefe.Gleich(m.Tore.Count, plan.Tore.Count, $"{m.Name}: jedes Tor der Karte steht im Mauerplan");
                    Pruefe.Gleich("", string.Join("; ", Fehler(plan)), m.Name);
                }
            });
        yield return ("Tordurchfahrt: Gegenprobe – ein Tor auf einer Ecke der Mauer fällt auf (Eigelsteintor bis zum 25.12.2026), auf einer geraden Strecke nicht", () =>
        {
            var tor = new[] { ("Eigelsteintor", -22.35, -142.65) };
            var (davor, danach) = (new[] { new[] { 8.3, -149.2 }, new[] { -7.2, -146.7 } }, new[] { new[] { -37, -137.05 }, new[] { -51, -129.9 } });
            var alt = Mauerplan.Von(davor.Append(new[] { -22.35, -142.65 }).Concat(danach).ToArray(), geschlossen: false, tor);
            Pruefe.Gleich(1, Fehler(alt).Count, string.Join("; ", Fehler(alt)));
            var imTor = alt.Stuecke.MinBy(s => (s.X + 22.35) * (s.X + 22.35) + (s.Z + 142.65) * (s.Z + 142.65));
            Pruefe.Gleich((-24.2, -142.0), (Math.Round(imTor.X, 1), Math.Round(imTor.Z, 1)), "das Mauerstück aus dem Befund");
            var gerade = Mauerplan.Von(davor.Append(new[] { -15.1, -145 }).Append(new[] { -29.6, -140.3 }).Concat(danach).ToArray(), geschlossen: false, tor);
            Pruefe.Gleich("", string.Join("; ", Fehler(gerade)));
        });
    }

    /// <summary>Was an den Toren einer Mauer nicht stimmt: Mauerstücke und Türme in der Durchfahrt, Lücken zwischen Torburg und Mauer.</summary>
    static List<string> Fehler(Mauerplan plan)
    {
        var fehler = new List<string>();
        var mauer = plan.Stuecke.Select(s => (Was: "Mauerstück", Lage: s, Ecken: Kasten(s, s.Laenge / 2, MauerHalb)))
            .Concat(plan.Tuerme.Select(t => (Was: "Mauerturm", Lage: t, Ecken: Kasten(t, Mauerturm, Mauerturm))))
            .Concat(plan.Ecktuerme.Select(t => (Was: "Eckturm", Lage: t, Ecken: Kasten(t, Eckturm, Eckturm)))).ToList();
        foreach (var tor in plan.Tore)
        {
            var durchfahrt = Kasten(tor.Lage, DurchfahrtHalb, TiefeHalb);
            fehler.AddRange(mauer.Where(t => Kartengeometrie.Ueberlappen(durchfahrt, t.Ecken)).Select(t => $"{tor.Name}: {t.Was} bei {new Kartenort(t.Lage.X, t.Lage.Z)} steht in der Durchfahrt"));
            foreach (var seite in new[] { -1, 1 })
            {
                var rand = new Kartenort(tor.Lage.X + seite * BurgHalb * tor.Lage.EntlangX, tor.Lage.Z + seite * BurgHalb * tor.Lage.EntlangZ);
                if (!mauer.Any(t => Kartengeometrie.ImVieleck(rand, t.Ecken))) fehler.Add($"{tor.Name}: Lücke in der Mauer bei {rand}");
            }
        }
        return fehler;
    }

    /// <summary>Der Grundriss eines Mauerteils: <paramref name="laengs"/> und <paramref name="quer"/> sind die halben Maße entlang der Mauer und quer dazu.</summary>
    static Kartenort[] Kasten(Mauerlage l, double laengs, double quer) => new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) }
        .Select(v => new Kartenort(l.X + v.Item1 * laengs * l.EntlangX + v.Item2 * quer * l.FeldX, l.Z + v.Item1 * laengs * l.EntlangZ + v.Item2 * quer * l.FeldZ)).ToArray();
}
