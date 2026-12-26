using System.Text.Json;
using System.Text.Json.Nodes;
using Reichsgilde;
using Reichsgilde.Core.Glaube;

static class DomahtnischTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Dom der Ahtnen: Einrichtung je Stadtglaube, christliche wie bisher", () =>
        {
            Pruefe.Gleich((true, false, false, false), Domeinrichtung.Zeigt(false, Konfession.Neuahtnisch));
            Pruefe.Gleich((true, true, true, false), Domeinrichtung.Zeigt(true, null));
            Pruefe.Gleich((true, false, false, false), Domeinrichtung.Zeigt(true, Konfession.Katholisch));
            Pruefe.Gleich((false, true, false, false), Domeinrichtung.Zeigt(true, Konfession.Evangelisch));
            Pruefe.Gleich((false, false, false, true), Domeinrichtung.Zeigt(true, Konfession.Altahtnisch));
            Pruefe.Gleich((false, false, false, true), Domeinrichtung.Zeigt(true, Konfession.Neuahtnisch));
            Pruefe.Gleich((false, false, false, false), Domeinrichtung.Zeigt(true, Konfession.Naturglaube));
        });

        yield return ("Dom der Ahtnen: Plan für Köln mit Dochten, Lichtern, Haltern und Dateien", () =>
        {
            using var plan = Lesen("dom_ahtnisch.json");
            var dom = plan.RootElement.GetProperty("dome").GetProperty("koelner_dom");
            var kerzen = dom.GetProperty("kerzen").EnumerateArray().ToArray();
            var namen = kerzen.Select(k => k.GetProperty("docht").GetString()!).ToArray();
            Pruefe.Gleich(namen.Length, namen.Distinct().Count());

            var altar = kerzen.Where(k => k.GetProperty("rolle").GetString() == "Ahtnisch").ToArray();
            Pruefe.Gleich(6, altar.Length);
            Pruefe.Gleich(6, dom.GetProperty("leuchter").GetArrayLength());
            var lichter = altar.Where(k => k.GetProperty("energie").GetSingle() > 0).ToArray();
            Pruefe.Gleich(2, lichter.Length);
            var x = lichter.Select(k => k.GetProperty("licht")[0].GetSingle()).ToArray();
            Pruefe.Wahr(x.Min() < 0 && x.Max() > 0, "Lichter links und rechts vom Tuch");

            var halter = dom.GetProperty("halter");
            var orte = halter.GetProperty("orte").EnumerateArray().ToArray();
            var saeulen = kerzen.Where(k => k.GetProperty("rolle").GetString() == "Schiff").ToArray();
            Pruefe.Gleich(orte.Length, saeulen.Length);
            for (var i = 0; i < orte.Length; i++) Pruefe.Gleich($"Feuer_Saeule_{i + 1}", saeulen[i].GetProperty("docht").GetString()!);
            Pruefe.Gleich(2, saeulen.Count(k => k.GetProperty("energie").GetSingle() > 0));
            Pruefe.Gleich(orte.Count(o => o[0].GetSingle() < 0), orte.Count(o => o[0].GetSingle() > 0));
            var staerkstes = lichter.Max(k => k.GetProperty("energie").GetSingle());
            Pruefe.Wahr(saeulen.All(k => k.GetProperty("energie").GetSingle() <= staerkstes), "die Säulen bleiben gedämpft");

            var ordner = Path.Combine(Spiel(), "assets", "modelle", "gebaeude", "neubau", "ahtnisch");
            foreach (var datei in new[]
            {
                dom.GetProperty("tuch").GetProperty("datei").GetString() + ".glb", "leuchter.glb",
                halter.GetProperty("datei").GetString() + ".glb", dom.GetProperty("altar").GetProperty("datei").GetString() + ".glb",
                dom.GetProperty("geistlicher").GetProperty("datei").GetString() + ".glb",
                "tuch_nah.png", "tuch_fern.png", "ahtnisch_albedo.png", "altar_albedo.png", "kleid.png", "aermel.png",
            })
                Pruefe.Wahr(File.Exists(Path.Combine(ordner, datei)), datei);

            using var aufstellung = Lesen("dom_koeln_aufstellung.json");
            var stuecke = aufstellung.RootElement.GetProperty("instanzen").EnumerateArray()
                .Select(i => i.GetProperty("id").GetString()!).ToHashSet();
            foreach (var weg in dom.GetProperty("aus").EnumerateArray())
                Pruefe.Wahr(stuecke.Contains(weg.GetString()!), weg.GetString()!);
        });

        yield return ("Dom der Ahtnen: Glaubenswechsel hin und zurück liefert wieder dieselbe Einrichtung", () =>
        {
            var vorher = Domeinrichtung.Zeigt(true, Konfession.Neuahtnisch);
            foreach (var dazwischen in new Konfession?[] { Konfession.Katholisch, Konfession.Evangelisch, null, Konfession.Naturglaube })
            {
                Pruefe.Wahr(!Domeinrichtung.Zeigt(true, dazwischen).Ahtnisch, "andere Glauben zeigen nichts Ahtnisches");
                Pruefe.Gleich(vorher, Domeinrichtung.Zeigt(true, Konfession.Neuahtnisch));
            }
        });

        yield return ("Dom der Ahtnen: der echte Plan besteht die Prüfung vor dem Bau", () =>
        {
            Pruefe.Gleich("", Domeinrichtung.AhtnischPlanfehler(Koeln(Plantext()), Da) ?? "");
        });

        yield return ("Dom der Ahtnen: zu kurze Liste oder fehlendes Teil verhindert den Bau", () =>
        {
            foreach (var (alt, neu) in new[]
            {
                ("\"licht\": [-0.9, 2.2, -8.3]", "\"licht\": [-0.9, 2.2]"),
                ("\"farbe\": [1.0, 0.68, 0.4]", "\"farbe\": [1.0]"),
                ("\"ort\": [0.80, 0.1, -1.70]", "\"ort\": [0.80]"),
                ("\"docht\": [0, 0.188, -0.155]", "\"docht\": [0, 0.188]"),
                ("[-2.336, 2.3, 2.34, -90]", "[-2.336, 2.3, 2.34]"),
                ("[\"Gross\", -0.68, 0.4, -11.15]", "[\"Gross\", -0.68, 0.4]"),
                ("\"altar\":", "\"altar_weg\":"),
                ("\"halter\":", "\"halter_weg\":"),
                ("\"aus\":", "\"aus_weg\":"),
                ("\"energie\": 1.1,", ""),
            })
            {
                var text = Plantext();
                Pruefe.Wahr(text.Contains(alt), "Stelle im Plan: " + alt);
                Pruefe.Wahr(Domeinrichtung.AhtnischPlanfehler(Koeln(text.Replace(alt, neu)), Da) is not null, "Fehler erwartet: " + alt);
            }
            foreach (var datei in new[] { "tuch_koelner_dom.glb", "leuchter.glb", "wandhalter.glb", "altar.glb", "geistlicher.glb", "tuch_fern.png", "aermel.png" })
                Pruefe.Wahr(Domeinrichtung.AhtnischPlanfehler(Koeln(Plantext()), d => d != datei && Da(d)) is not null, "Fehler erwartet ohne " + datei);
        });

        yield return ("Dom der Ahtnen: fehlender oder doppelter Docht und leeres aus verhindern den Bau", () =>
        {
            void Abgelehnt(string fall, Action<JsonObject> aendern)
            {
                var plan = JsonNode.Parse(Plantext())!["dome"]!["koelner_dom"]!.AsObject();
                aendern(plan);
                Pruefe.Wahr(Domeinrichtung.AhtnischPlanfehler(Koeln(plan), Da) is not null, "Fehler erwartet: " + fall);
            }
            var alle = JsonNode.Parse(Plantext())!["dome"]!["koelner_dom"]!["kerzen"]!.AsArray().Count;
            for (var i = 0; i < alle; i++)
            {
                var nummer = i;
                Abgelehnt($"Kerze {nummer} fehlt", p => p["kerzen"]!.AsArray().RemoveAt(nummer));
            }
            Abgelehnt("Docht doppelt", p => p["kerzen"]![1]!["docht"] = p["kerzen"]![0]!["docht"]!.GetValue<string>());
            Abgelehnt("Säulendocht falsch benannt", p => p["kerzen"]![alle - 1]!["docht"] = "Feuer_Saeule_99");
            Abgelehnt("aus leer", p => p["aus"] = new JsonArray());
            Abgelehnt("aus doppelt", p => p["aus"] = new JsonArray("leuchter_gross_2", "leuchter_gross_2"));
            // Köln: genau die beiden großen Leuchter der festen Einrichtung weichen den ahtnischen, sonst bliebe einer sichtbar
            var weg = Koeln(Plantext()).GetProperty("aus").EnumerateArray().Select(n => n.GetString()!).Order(StringComparer.Ordinal);
            Pruefe.Wahr(weg.SequenceEqual(new[] { "leuchter_gross_2", "leuchter_gross_5" }), "aus in Köln: beide großen Leuchter");
        });

        yield return ("Dom der Ahtnen: Schatten nur für das Altarpaar, nie für die Säulenkerzen", () =>
        {
            foreach (var katholisch in new[] { true, false })
            {
                Pruefe.Wahr(!Domlicht.WirftSchatten("Ahtnisch", katholisch, 0), "ohne Budget");
                Pruefe.Wahr(Domlicht.WirftSchatten("Ahtnisch", katholisch, 2), "Paar");
                Pruefe.Wahr(Domlicht.WirftSchatten("Ahtnisch", katholisch, 6), "volles Budget");
                foreach (var budget in new[] { 0, 2, 6 })
                    Pruefe.Wahr(!Domlicht.WirftSchatten("Schiff", katholisch, budget), "Säulenkerzen");
            }
        });

        yield return ("Dom der Ahtnen: Tuchbilder passen aufeinander (fern ist die vierte Stufe von nah)", () =>
        {
            Pruefe.Gleich((128, 4096), Groesse("tuch_nah.png"));
            Pruefe.Gleich((8, 256), Groesse("tuch_fern.png"));
        });
    }

    private static string Plantext() => File.ReadAllText(Path.Combine(Spiel(), "daten", "dom_ahtnisch.json"));

    private static JsonElement Koeln(string text)
    {
        using var dok = JsonDocument.Parse(text);
        return dok.RootElement.GetProperty("dome").GetProperty("koelner_dom").Clone();
    }

    private static JsonElement Koeln(JsonObject plan)
    {
        using var dok = JsonDocument.Parse(plan.ToJsonString());
        return dok.RootElement.Clone();
    }

    private static bool Da(string datei) =>
        File.Exists(Path.Combine(Spiel(), "assets", "modelle", "gebaeude", "neubau", "ahtnisch", datei));

    private static string Spiel() => Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft())!)!;

    private static JsonDocument Lesen(string datei) =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine(Spiel(), "daten", datei)));

    // PNG: Breite und Höhe stehen als große Ganzzahlen ab Byte 16
    private static (int, int) Groesse(string datei)
    {
        var kopf = File.ReadAllBytes(Path.Combine(Spiel(), "assets", "modelle", "gebaeude", "neubau", "ahtnisch", datei)).AsSpan(16, 8);
        return (System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(kopf),
            System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(kopf[4..]));
    }
}
