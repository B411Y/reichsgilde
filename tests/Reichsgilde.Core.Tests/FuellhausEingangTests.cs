using System.Text.Json;
using Reichsgilde;

static class FuellhausEingangTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        foreach (var art in Fuellhaeuser.Alle.Concat(Fuellhaeuser.EckL))
            yield return ($"Füllhaus {art.Modul} hat Schwelle und Vorplatz in jeder Stufe", () => Pruefen(art));
    }

    private static void Pruefen(Fuellhaeuser.Art art)
    {
        var ordner = new DirectoryInfo(AppContext.BaseDirectory);
        while (ordner is not null && !Directory.Exists(Path.Combine(ordner.FullName, "game", "assets")))
            ordner = ordner.Parent;
        var suffix = art.Modul == "f_t8_ziegel" ? "_3" : "";
        for (int lod = 0; lod < 3; lod++)
        {
            var datei = $"{art.Datei}_lod{lod}.glb";
            using var r = new BinaryReader(File.OpenRead(Path.Combine(ordner!.FullName, "game", "assets", "modelle", "gebaeude", "fuellhaus", datei)));
            r.BaseStream.Position = 12;
            int anzahl = r.ReadInt32();
            Pruefe.Wahr(r.ReadUInt32() == 0x4E4F534A, datei);
            using var doc = JsonDocument.Parse(r.ReadBytes(anzahl));
            var knoten = doc.RootElement.GetProperty("nodes");
            var namen = doc.RootElement.GetProperty("scenes")[0].GetProperty("nodes").EnumerateArray()
                .Select(i => knoten[i.GetInt32()]).ToDictionary(n => n.GetProperty("name").GetString()!);
            var schwelle = namen["Tuer_" + art.Modul[2..] + suffix].GetProperty("translation");
            var vorplatz = namen["Anker_Tuer" + suffix].GetProperty("translation");
            Pruefe.Wahr(namen.Keys.Count(k => k.StartsWith("Tuer_", StringComparison.Ordinal)) == 1 &&
                        namen.Keys.Count(k => k.StartsWith("Anker_Tuer", StringComparison.Ordinal)) == 1, datei);
            Pruefe.Wahr(Math.Abs(schwelle[1].GetDouble()) < 0.001 && schwelle[2].GetDouble() > -1, datei);
            Pruefe.Wahr(Math.Abs(vorplatz[0].GetDouble() - schwelle[0].GetDouble()) < 0.001 &&
                        Math.Abs(vorplatz[2].GetDouble() - schwelle[2].GetDouble() - 0.2) < 0.001, datei);
        }
    }
}
