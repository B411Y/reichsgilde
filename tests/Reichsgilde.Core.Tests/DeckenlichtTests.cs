using System.Text;
using Reichsgilde;

/// <summary>Deckenlicht der Wohnstuben (DL-1, 28.12.2026): fester Wert im Spiel, und nur die Stuben der Menschen und Zwerge tragen den Anker.</summary>
public static class DeckenlichtTests
{
    static string Spiel() => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, ".."));

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Deckenlicht: In den Wohnstuben leuchtet es mit 2,5", () =>
        {
            var code = File.ReadAllText(Path.Combine(Spiel(), "scripts", "Stadtansicht.Neubau.cs"));
            Pruefe.Wahr(code.Contains("private const float NeubauDeckenlicht = 2.5f;"), "Deckenlicht nicht 2,5");
            Pruefe.Wahr(code.Contains("LightEnergy = NeubauDeckenlicht,"), "Der Strahler nimmt den Wert nicht");
        }),

        ("Deckenlicht: Den Anker Licht_Decke haben nur die Wohnstuben der Menschen und Zwerge ab Stufe 2", () =>
        {
            var mit = Directory.EnumerateFiles(Path.Combine(Spiel(), "assets", "modelle"), "*.glb", SearchOption.AllDirectories)
                .Where(datei =>
                {
                    var b = File.ReadAllBytes(datei);
                    return Encoding.UTF8.GetString(b, 20, BitConverter.ToInt32(b, 12)).Contains("\"Licht_Decke\"");
                })
                .Select(Path.GetFileName).ToList();
            Pruefe.Wahr(mit.Count > 0, "kein Modell mit Licht_Decke");
            foreach (var name in mit)
                Pruefe.Wahr((name!.StartsWith("wohnhaus_mensch_s") || name.StartsWith("wohnhaus_zwerg_s")) && name.EndsWith("_innen.glb") && !name.Contains("_s1_"),
                    "Licht_Decke außerhalb der Wohnstuben: " + name);
        }),
    };
}
