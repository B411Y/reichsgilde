using System.Text.Json;
using Reichsgilde;

/// <summary>Deckenlicht der Wohnstuben (DL-1, 28.12.2026): fester Wert im Spiel, und nur die Stuben der Menschen und Zwerge tragen den Anker.</summary>
public static class DeckenlichtTests
{
    static string Spiel() => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, ".."));

    /// <summary>Gibt es einen Knoten dieses Namens, der in der Szene hängt? Stoffe oder Netze gleichen Namens zählen nicht.</summary>
    static bool HatKnoten(string datei, string name)
    {
        var b = File.ReadAllBytes(datei);
        using var json = JsonDocument.Parse(b.AsMemory(20, BitConverter.ToInt32(b, 12)));
        var wurzel = json.RootElement;
        if (!wurzel.TryGetProperty("nodes", out var knoten)) return false;
        var offen = new Stack<int>(wurzel.GetProperty("scenes").EnumerateArray()
            .SelectMany(szene => szene.GetProperty("nodes").EnumerateArray().Select(n => n.GetInt32())));
        while (offen.Count > 0)
        {
            var k = knoten[offen.Pop()];
            if (k.TryGetProperty("name", out var n) && n.GetString() == name) return true;
            if (k.TryGetProperty("children", out var kinder))
                foreach (var kind in kinder.EnumerateArray()) offen.Push(kind.GetInt32());
        }
        return false;
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Deckenlicht: In den Wohnstuben leuchtet es mit 2,5", () =>
        {
            var code = File.ReadAllText(Path.Combine(Spiel(), "scripts", "Stadtansicht.Neubau.cs"));
            Pruefe.Wahr(code.Contains("private const float NeubauDeckenlicht = 2.5f;"), "Deckenlicht nicht 2,5");
            Pruefe.Wahr(code.Contains("LightEnergy = NeubauDeckenlicht,"), "Der Strahler nimmt den Wert nicht");
        }),

        ("Deckenlicht: Den Anker Licht_Decke haben genau die 20 Wohnstuben der Menschen und Zwerge ab Stufe 2", () =>
        {
            var soll = new[] { "mensch", "zwerg" }
                .SelectMany(volk => new[] { "s2_g1", "s2_g2", "s2_g3", "s2_g4", "s3_g1", "s3_g2", "s3_g3", "s3_g4", "s4_g1", "s5_g1" }
                    .Select(haus => $"wohnhaus_{volk}_{haus}_innen.glb"))
                .Order(StringComparer.Ordinal).ToList();
            var mit = Directory.EnumerateFiles(Path.Combine(Spiel(), "assets", "modelle"), "*.glb", SearchOption.AllDirectories)
                .Where(datei => HatKnoten(datei, "Licht_Decke"))
                .Select(datei => Path.GetFileName(datei)).Order(StringComparer.Ordinal).ToList();
            Pruefe.Gleich(string.Join(" ", soll), string.Join(" ", mit));
        }),
    };
}
