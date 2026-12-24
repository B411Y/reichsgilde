using System.Text.Json;

/// <summary>Keine zwei Einträge des Lexikons (<c>game/daten/lexikon.json</c>) heißen gleich – sonst sind sie in der Liste und unter „Erwähnt in“ nicht zu unterscheiden.</summary>
static class LexikonTitelTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Lexikon: Jeder Titel kommt nur einmal vor", () =>
        {
            var datei = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft())))!, "game", "daten", "lexikon.json");
            using var json = JsonDocument.Parse(File.ReadAllText(datei), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            var doppelt = json.RootElement.EnumerateArray().GroupBy(e => e.GetProperty("titel").GetString()!, StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Count() > 1).Select(g => g.Key).ToList();
            Pruefe.Wahr(doppelt.Count == 0, "Doppelte Titel: " + string.Join(", ", doppelt));
        }),
    };
}
