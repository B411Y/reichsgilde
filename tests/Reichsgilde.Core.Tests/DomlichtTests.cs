using System.Text.Json;
using Reichsgilde;

static class DomlichtTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Domlicht: Tag und Zehn-Uhr-Messe behalten das Tagesglas", () =>
        {
            var tag = Domlicht.Bei(1, 0, false);
            Pruefe.Gleich(new Domlicht(0, 0, 0, 0), tag);
            Pruefe.Gleich(tag with { Schein = 0.24f, Flammengroesse = 1 }, Domlicht.Bei(1, 0, true));
        });

        yield return ("Domlicht: Abend vor dem Fensterlicht, Nacht und Rückweg ohne Sprung", () =>
        {
            var abend = Domlicht.Bei(0.65f, 0, false);
            Pruefe.Wahr(abend.Abend > 0 && abend.Schein > 0 && abend.Flammengroesse == 1, "Abend im Frühjahr");
            var alt = Domlicht.Bei(1, 0, false);
            for (var i = 1; i <= 1000; i++)
            {
                var t = i / 1000f;
                var neu = Domlicht.Bei(1 - t, t, false);
                Pruefe.Wahr(neu.Abend >= alt.Abend && neu.Nacht >= alt.Nacht, "Fensterglas");
                Pruefe.Wahr(neu.Schein >= alt.Schein && neu.Schein - alt.Schein < 0.004f, "Überblendung der Lichter");
                Pruefe.Wahr(neu.Flammengroesse >= alt.Flammengroesse && neu.Flammengroesse - alt.Flammengroesse < 0.01f, "Docht");
                alt = neu;
            }
            Pruefe.Gleich(new Domlicht(1, 1, 1, 1), alt);
            Pruefe.Gleich(0.95f, alt.Kerzenstaerke(1, 0));
            Pruefe.Gleich(1.05f, alt.Kerzenstaerke(1, 1));
            Pruefe.Gleich(0f, Domlicht.Bei(1, 0, false).Kerzenstaerke(1, 1));
        });

        yield return ("Domlicht: jeder Docht trägt genau eine Lichtquelle", () =>
        {
            using var plan = Plan();
            var dochte = plan.RootElement.GetProperty("instanzen").EnumerateArray()
                .Where(x => x.GetProperty("anker").TryGetProperty("Anker_Kerze", out _))
                .ToDictionary(x => x.GetProperty("anker").GetProperty("Anker_Kerze").GetString()!,
                              x => x.GetProperty("gruppe").GetString()!);
            Pruefe.Gleich(10, dochte.Count);
            foreach (var kerze in plan.RootElement.GetProperty("kerzen").EnumerateArray())
            {
                var name = kerze.GetProperty("docht").GetString()!;
                Pruefe.Wahr(dochte.Remove(name, out var gruppe), $"Unbekannter oder doppelter Docht {name}");
                var erwartet = kerze.GetProperty("rolle").GetString() switch
                {
                    "Altar" => "Einrichtung_Katholisch",
                    "Abendmahl" => "Einrichtung_Evangelisch",
                    "Chor" or "Seite" or "Hinten" => "Fest",
                    _ => throw new InvalidOperationException(name),
                };
                Pruefe.Gleich(erwartet, gruppe!);
                Pruefe.Wahr(kerze.GetProperty("reichweite").GetSingle() is > 0 and <= 5.2f, "Reichweite");
                Pruefe.Wahr(kerze.GetProperty("energie").GetSingle() > 0, "Helligkeit");
            }
            Pruefe.Gleich(0, dochte.Count);
        });

        yield return ("Domlicht: Schatten je Stufe und Einrichtung, links und rechts am Altar", () =>
        {
            using var plan = Plan();
            var rollen = plan.RootElement.GetProperty("kerzen").EnumerateArray()
                .Select(x => x.GetProperty("rolle").GetString()!).ToArray();
            foreach (var (kath, ev) in new[] { (true, false), (false, true), (true, true) })
            {
                var da = rollen.Where(x => (kath || x != "Altar") && (ev || x != "Abendmahl")).ToArray();
                Pruefe.Gleich(kath && ev ? 10 : 8, da.Length);
                Pruefe.Gleich(0, da.Count(x => Domlicht.WirftSchatten(x, kath, 0)));
                var paar = da.Where(x => Domlicht.WirftSchatten(x, kath, 2)).ToArray();
                Pruefe.Gleich(2, paar.Length);
                Pruefe.Wahr(paar.All(x => x == (kath ? "Altar" : "Abendmahl")), "Haupttisch");
                Pruefe.Gleich(6, da.Count(x => Domlicht.WirftSchatten(x, kath, 6)));
            }
            var altar = plan.RootElement.GetProperty("instanzen").EnumerateArray()
                .Where(x => x.GetProperty("anker").TryGetProperty("Anker_Kerze", out var n)
                    && n.GetString()!.StartsWith("Feuer_Altarkerze_", StringComparison.Ordinal))
                .Select(x => x.GetProperty("lage")[0].GetSingle()).ToArray();
            Pruefe.Wahr(altar.Length == 2 && altar.Min() < 0 && altar.Max() > 0, "Kerzenpaar");
        });
    }

    private static JsonDocument Plan() => JsonDocument.Parse(File.ReadAllText(
        Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "dom_koeln_aufstellung.json")));
}
