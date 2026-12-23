using System.Text.Json;
using System.Text.RegularExpressions;

/// <summary>
/// Jeder Verweis <c>[[kennung]]</c> im Lexikon hat einen Eintrag, jeder Platzhalter <c>{wert:name}</c> steht in <c>game/scripts/Lexikon.cs</c>.
/// Ob der Wert auch da ist, prüft im Spiel <c>--lexikon-pruefen=1</c>.
/// </summary>
static class LexikonVerweiseTests
{
    static string Spiel => Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft())))!, "game");

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Lexikon: Jeder Verweis und jeder Platzhalter hat ein Ziel", () =>
        {
            using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(Spiel, "daten", "lexikon.json")),
                new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
            var eintraege = json.RootElement.EnumerateArray()
                .Select(e => (Kennung: e.GetProperty("kennung").GetString()!, Text: e.GetProperty("text").GetString()!)).ToList();
            var kennungen = eintraege.Select(e => e.Kennung).ToHashSet(StringComparer.Ordinal);
            var code = File.ReadAllText(Path.Combine(Spiel, "scripts", "Lexikon.cs"));
            var bekannt = Regex.Matches(code, "\\[\"([a-z0-9_]+)\"\\]").Select(m => m.Groups[1].Value).ToHashSet(StringComparer.Ordinal);
            // In Schleifen gebaute Namen wie w[$"haus_name_{n}"]: es zählt der feste Anfang (den genauen Namen prüft das Spiel)
            var anfaenge = Regex.Matches(code, "\\[\\$\"([a-z0-9_]+_)\\{").Select(m => m.Groups[1].Value).ToList();
            var fehlt = new List<string>();
            foreach (var (kennung, text) in eintraege)
            {
                foreach (Match m in Regex.Matches(text, @"\[\[([a-z0-9_-]+)(\|[^\]]*)?\]\]"))
                    if (!kennungen.Contains(m.Groups[1].Value)) fehlt.Add($"{kennung}: Verweis {m.Groups[1].Value}");
                foreach (Match m in Regex.Matches(text, @"\{wert:([a-z0-9_]+)\}"))
                    if (!bekannt.Contains(m.Groups[1].Value) && !anfaenge.Any(a => m.Groups[1].Value.StartsWith(a, StringComparison.Ordinal))) fehlt.Add($"{kennung}: Platzhalter {m.Groups[1].Value}");
            }
            Pruefe.Wahr(fehlt.Count == 0, string.Join("; ", fehlt));
        }),
    };
}
