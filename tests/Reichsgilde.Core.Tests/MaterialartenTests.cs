using System.Text.Json;

/// <summary>Materialarten der Oberflächendetails (game/daten/materialarten.json): dieselbe Suche wie im Spiel (Oberflaechendetails.ArtVon) und in bausteine.materialart.</summary>
public static class MaterialartenTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Materialarten: die Öfen aus „Ziegelmauer“ bekommen Mauerstruktur", () =>
        {
            using var tabelle = JsonDocument.Parse(File.ReadAllText(Datei()));
            var w = tabelle.RootElement;
            Pruefe.Wahr(Art(w, "Ziegelmauer") == "mauer", $"Ziegelmauer: {Art(w, "Ziegelmauer")}");
            Pruefe.Wahr(Art(w, "Dachziegel") == "ziegel" && Art(w, "Putz") == "keine", "Nachbarnamen haben ihre Art gewechselt");
        });
    }

    private static string Art(JsonElement w, string name)
    {
        if (w.GetProperty("namen").TryGetProperty(name, out var art)) return art.GetString()!;
        foreach (var regel in w.GetProperty("enthaelt").EnumerateArray())
            if (name.Contains(regel[0].GetString()!, StringComparison.Ordinal)) return regel[1].GetString()!;
        return "keine";
    }

    private static string Datei()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "game", "daten", "materialarten.json"))) d = d.Parent;
        return d is null ? "" : Path.Combine(d.FullName, "game", "daten", "materialarten.json");
    }
}
