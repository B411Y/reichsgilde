using System.Text.Json;
using System.Text.RegularExpressions;
using Reichsgilde.Core.Wirtschaft;

/// <summary>Tests zu den Spielertexten in <c>game/daten</c>: fehlende Leerzeichen, Versprechen ohne Regel.</summary>
static class SpielertexteTests
{
    static string Datei(string name) => Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, name);

    static IEnumerable<string> Texte(JsonElement e) => e.ValueKind switch
    {
        JsonValueKind.Object => e.EnumerateObject().SelectMany(x => Texte(x.Value)),
        JsonValueKind.Array => e.EnumerateArray().SelectMany(Texte),
        JsonValueKind.String => new[] { e.GetString()! },
        _ => Array.Empty<string>(),
    };

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Spielertexte: Im Lexikon steht nach jedem Satzzeichen ein Leerzeichen", () =>
        {
            using var json = JsonDocument.Parse(File.ReadAllText(Datei("lexikon.json")));
            // Satzzeichen nach einem Wort oder einer Klammer, direkt davor ein neues Wort, ein Platzhalter oder ein Verweis; Kennungen wie
            // „zug:mutig“ und „{wert:…}“ haben dort Kleinbuchstaben
            var fehler = Texte(json.RootElement)
                .SelectMany(t => Regex.Matches(t, @".{0,20}[\p{L}\)\]}“][.:;!?,](\p{Lu}\p{Ll}|\{|\[\[).{0,20}").Select(m => m.Value)).ToList();
            Pruefe.Wahr(fehler.Count == 0, string.Join(" | ", fehler));
        }),

        ("Stände: Kein Stand verspricht kaiserliche Privilegien – dafür gibt es keine Regel", () =>
        {
            var daten = Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft());
            Pruefe.Wahr(daten.Staende.Any(s => s.Name == "Freiherr"), "den Freiherrn gibt es weiter");
            foreach (var s in daten.Staende)
                Pruefe.Wahr(!s.Privilegien.Contains("Kaiserliche", StringComparison.OrdinalIgnoreCase), $"{s.Name}: {s.Privilegien}");
        }),
    };
}
