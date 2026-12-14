using System.Text.Json;
using Reichsgilde;

static class DomlichtTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Domlicht: Tag und Zehn-Uhr-Messe behalten Grundlicht und Glas", () =>
        {
            var tag = Domlicht.Bei(1, 0, false);
            Pruefe.Gleich(new Domlicht(0, 0, 0, 0), tag);
            Pruefe.Gleich(2.6f, tag.Grundlicht(2.6f));
            Pruefe.Gleich(tag with { Flammengroesse = 1 }, Domlicht.Bei(1, 0, true));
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
                Pruefe.Wahr(neu.Grundlicht(2.6f) <= alt.Grundlicht(2.6f) && neu.Grundlicht(2.6f) > 0, "Restlicht");
                Pruefe.Wahr(neu.Schein >= alt.Schein && neu.Schein - alt.Schein < 0.004f, "Überblendung der Lichter");
                Pruefe.Wahr(neu.Flammengroesse >= alt.Flammengroesse && neu.Flammengroesse - alt.Flammengroesse < 0.01f, "Docht");
                alt = neu;
            }
            Pruefe.Gleich(new Domlicht(1, 1, 1, 1), alt);
            Pruefe.Gleich(0.95f, alt.Kerzenstaerke(1, 0));
            Pruefe.Gleich(1.05f, alt.Kerzenstaerke(1, 1));
            Pruefe.Gleich(0f, Domlicht.Bei(1, 0, false).Kerzenstaerke(1, 1));
        });

        yield return ("Domlicht: höchstens vier Gruppen mit echten Dochten für jeden Stadtglauben", () =>
        {
            var pfad = Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "dom_koeln_aufstellung.json");
            using var plan = JsonDocument.Parse(File.ReadAllText(pfad));
            var gruppen = plan.RootElement.GetProperty("lichtgruppen");
            Pruefe.Gleich(4, gruppen.GetArrayLength());
            var dochte = plan.RootElement.GetProperty("instanzen").EnumerateArray()
                .Where(x => x.GetProperty("anker").TryGetProperty("Anker_Kerze", out _))
                .ToDictionary(x => x.GetProperty("anker").GetProperty("Anker_Kerze").GetString()!,
                              x => x.GetProperty("gruppe").GetString()!);
            Pruefe.Gleich(10, dochte.Count);
            var verwendet = new HashSet<string>();
            foreach (var gruppe in gruppen.EnumerateArray())
            {
                var namen = gruppe.GetProperty("dochte").EnumerateArray().Select(x => x.GetString()!).ToArray();
                Pruefe.Wahr(namen.All(x => dochte.ContainsKey(x) && verwendet.Add(x)), "Unbekannter oder doppelter Docht");
                foreach (var glaube in new[] { "Einrichtung_Katholisch", "Einrichtung_Evangelisch" })
                    Pruefe.Wahr(namen.Any(x => dochte[x] == "Fest" || dochte[x] == glaube), glaube);
                Pruefe.Wahr(gruppe.GetProperty("reichweite").GetSingle() is > 0 and <= 6, "Begrenzte Reichweite");
                Pruefe.Wahr(gruppe.GetProperty("energie").GetSingle() > 0, "Helligkeit");
            }
        });
    }
}
