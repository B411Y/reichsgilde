using System.Text.Json.Nodes;

static class StadtgegenstandTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Stadtgegenstände der Ortsrezepte haben je Detailstufe ein Grundnetz und eine verschneite Winterfassung", () =>
        {
            var daten = Path.GetDirectoryName(Datenpfad.Wirtschaft())!;
            var rezepte = JsonNode.Parse(File.ReadAllText(Path.Combine(daten, "restflaechen.json")))!;
            var modelle = Path.Combine(daten, "..", "assets", "modelle");
            var teile = rezepte["ortsrezepte"]!["koeln"]!.AsArray()
                .SelectMany(ort => ort!["teile"]!.AsArray())
                .Where(t => t!["m"]!.GetValue<string>().StartsWith("props/fuellung_stadt_", StringComparison.Ordinal));
            Pruefe.Wahr(teile.Any(), "Stadtgegenstände in Köln");
            foreach (var teil in teile)
            {
                var datei = teil!["m"]!.GetValue<string>();
                var name = teil["k"]!.GetValue<string>();
                Pruefe.Wahr(name.EndsWith("_0", StringComparison.Ordinal), datei);
                var bytes = File.ReadAllBytes(Path.Combine(modelle, datei + ".glb"));
                var glb = JsonNode.Parse(bytes.AsSpan(20, BitConverter.ToInt32(bytes, 12)))!;
                var netze = glb["nodes"]!.AsArray().Where(n => n!["mesh"] != null)
                    .ToDictionary(n => n!["name"]!.GetValue<string>(), n => glb["meshes"]![n!["mesh"]!.GetValue<int>()]!["primitives"]!.AsArray());
                for (var stufe = 0; stufe < 3; stufe++)
                {
                    var knoten = name[..^1] + stufe;
                    var sommer = netze[knoten];
                    var winter = netze[knoten + "_Winter"];
                    Pruefe.Wahr(winter.Any(f => JsonNode.DeepEquals(f, sommer[0])), knoten + " behält das Grundnetz");
                    Pruefe.Wahr(winter.Any(f => glb["materials"]![f!["material"]!.GetValue<int>()]!["name"]!.GetValue<string>() == "Schnee"
                        && glb["accessors"]![f["indices"]!.GetValue<int>()]!["count"]!.GetValue<int>() >= 3), knoten + " trägt Schnee");
                }
            }
        });
    }
}
