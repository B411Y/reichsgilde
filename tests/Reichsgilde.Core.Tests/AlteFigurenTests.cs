using System.Text.Json;

internal static class AlteFigurenTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Alte Figuren und Passanten enthalten kein Barett mehr", OhneBarett);
    }

    private static void OhneBarett()
    {
        var ort = new DirectoryInfo(AppContext.BaseDirectory);
        while (ort != null && !File.Exists(Path.Combine(ort.FullName, "Reichsgilde.sln")))
            ort = ort.Parent;
        var figuren = Path.Combine(ort!.FullName, "game", "assets", "modelle", "figuren");
        var alt = Directory.GetFiles(figuren, "figur_*.glb");
        var probe = Directory.GetFiles(Path.Combine(figuren, "probe"), "passant_probe*.glb");
        Pruefe.Gleich(4, alt.Length);
        Pruefe.Gleich(10, probe.Length);
        foreach (var pfad in alt.Concat(probe))
        {
            using var glb = new BinaryReader(File.OpenRead(pfad));
            Pruefe.Gleich(0x46546C67u, glb.ReadUInt32(), pfad);
            Pruefe.Gleich(2u, glb.ReadUInt32(), pfad);
            Pruefe.Gleich(glb.BaseStream.Length, (long)glb.ReadUInt32(), pfad);
            int laenge = glb.ReadInt32();
            Pruefe.Gleich(0x4E4F534Au, glb.ReadUInt32(), pfad);
            using var daten = JsonDocument.Parse(glb.ReadBytes(laenge));
            foreach (var liste in new[] { "nodes", "meshes", "materials" })
                foreach (var teil in daten.RootElement.GetProperty(liste).EnumerateArray())
                {
                    var name = teil.GetProperty("name").GetString()!;
                    Pruefe.Wahr(!name.Contains("barett", StringComparison.OrdinalIgnoreCase),
                        $"{pfad} enthält noch {liste}/{name}");
                }
        }
    }
}
