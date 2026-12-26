using System.Buffers.Binary;
using System.Text;
using System.Text.RegularExpressions;

/// <summary>
/// Alle Zeichen, die in Spielertexten stehen, müssen in den Spielschriften oder in der Zeichenschrift (tools/assets/zeichenschrift_bauen.py)
/// vorkommen, sonst zeigt Godot ohne passende Systemschrift ein leeres Kästchen. Fehlt eines: dort eine Zeichnung ergänzen, Schrift neu bauen.
/// </summary>
static class ZeichenschriftTests
{
    static readonly string Spiel = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, ".."));
    static string Wurzel => Path.GetFullPath(Path.Combine(Spiel, ".."));

    /// <summary>Texte (Gruppe 1) behalten, Kommentare streichen. Bezeichner sind ASCII, also steht jedes andere Zeichen in einem Text.</summary>
    static readonly Regex TextOderKommentar = new("(\"\"\"[\\s\\S]*?\"\"\"|@\"(?:[^\"]|\"\")*\"|\"(?:\\\\.|[^\"\\\\\\n])*\"|'(?:\\\\.|[^'\\\\\\n])+')|//[^\\n]*|/\\*[\\s\\S]*?\\*/");
    static readonly Regex Ersatzfolge = new(@"\\u([0-9A-Fa-f]{4})|\\U([0-9A-Fa-f]{8})");

    static IEnumerable<string> Dateien(string ordner, params string[] endungen) =>
        Directory.EnumerateFiles(ordner, "*", SearchOption.AllDirectories)
            .Where(d => endungen.Contains(Path.GetExtension(d)))
            .Where(d => !Path.GetRelativePath(ordner, d).Split(Path.DirectorySeparatorChar).Any(t => t is ".godot" or "bin" or "obj" or "assets"))
            .Order(StringComparer.Ordinal);

    /// <summary>Jedes Zeichen jenseits von ASCII in den Texten, mit einer Datei, in der es vorkommt.</summary>
    static SortedDictionary<int, string> Verwendet()
    {
        var alle = new SortedDictionary<int, string>();
        var dateien = Dateien(Spiel, ".cs", ".json", ".tscn", ".tres", ".godot").Concat(Dateien(Path.Combine(Wurzel, "src"), ".cs", ".json"));
        foreach (var datei in dateien)
        {
            var text = File.ReadAllText(datei);
            if (datei.EndsWith(".cs")) text = TextOderKommentar.Replace(text, t => t.Groups[1].Value);
            // Szenen und Projektdatei: Kommentarzeilen beginnen mit „;“.
            else if (!datei.EndsWith(".json")) text = string.Join('\n', text.Split('\n').Where(z => !z.TrimStart().StartsWith(';')));
            text = Ersatzfolge.Replace(text, t =>
            {
                var nummer = Convert.ToInt32(t.Groups[1].Success ? t.Groups[1].Value : t.Groups[2].Value, 16);
                return Rune.IsValid(nummer) ? char.ConvertFromUtf32(nummer) : ""; // halbe Ersatzpaare
            });
            foreach (var z in text.EnumerateRunes())
                if (z.Value > 159 && z.Value != 0xFEFF && z.Value != 0xFFFD) alle.TryAdd(z.Value, Path.GetRelativePath(Wurzel, datei));
        }
        return alle;
    }

    static HashSet<int> Schrift(string datei) => BauzeichenTests.Zeichen(datei);

    static string Liste(IEnumerable<KeyValuePair<int, string>> fehlt) =>
        string.Join(", ", fehlt.Select(f => $"„{char.ConvertFromUtf32(f.Key)}“ U+{f.Key:X4} ({f.Value})"));

    /// <summary>Oberlänge und Unterlänge (Tabelle „hhea“) als Anteil der Schriftgröße.</summary>
    static (double Ober, double Unter) Hoehen(string datei)
    {
        var b = File.ReadAllBytes(Path.Combine(Spiel, "assets", "oberflaeche", "schriften", datei));
        int U16(int o) => BinaryPrimitives.ReadUInt16BigEndian(b.AsSpan(o));
        int Ort(string name) => Enumerable.Range(0, U16(4)).Select(i => 12 + 16 * i).Where(o => Encoding.ASCII.GetString(b, o, 4) == name)
            .Select(o => (int)BinaryPrimitives.ReadUInt32BigEndian(b.AsSpan(o + 8))).Single();
        double em = U16(Ort("head") + 18);
        return ((short)U16(Ort("hhea") + 4) / em, -(short)U16(Ort("hhea") + 6) / em);
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Zeichenschrift: Jedes Zeichen der Spielertexte hat die Textschrift oder die Zeichenschrift, Sinnbilder auch für Überschriften", () =>
        {
            var verwendet = Verwendet();
            Pruefe.Wahr(new[] { "ä", "⚠", "✗", "✔", "⚔" }.All(z => verwendet.ContainsKey(z[0])), "die Suche findet die Zeichen der Texte");
            var (text, titel, zeichen) = (Schrift("Alegreya-Variabel.ttf"), Schrift("GermaniaOne-Regular.ttf"), Schrift("ReichsgildeZeichen.ttf"));
            var fehlt = Liste(verwendet.Where(v => !text.Contains(v.Key) && !zeichen.Contains(v.Key)));
            Pruefe.Wahr(fehlt == "", "Im Spiel erscheint ein Kästchen, Zeichnung in tools/assets/zeichenschrift_bauen.py ergänzen: " + fehlt);
            // Die Themen der Szenen nennen Germania One direkt; Buchstaben (Namen in der Danksagung) stehen nur in der Textschrift.
            fehlt = Liste(verwendet.Where(v => !Rune.IsLetter(new Rune(v.Key)) && !titel.Contains(v.Key) && !zeichen.Contains(v.Key)));
            Pruefe.Wahr(fehlt == "", "In Überschriften mit Germania One fehlt: " + fehlt);
        }),
        ("Zeichenschrift: Sie ist nicht höher als die Spielschriften, die Zeilenhöhe bleibt", () =>
        {
            var zeichen = Hoehen("ReichsgildeZeichen.ttf");
            foreach (var datei in new[] { "Alegreya-Variabel.ttf", "GermaniaOne-Regular.ttf" })
            {
                var schrift = Hoehen(datei);
                Pruefe.Wahr(zeichen.Ober <= schrift.Ober && zeichen.Unter <= schrift.Unter, "höher als " + datei);
            }
        }),
        ("Zeichenschrift: Schriften.cs hängt sie an beide Schriftdateien und an die Überschrift", () =>
        {
            var code = File.ReadAllText(Path.Combine(Spiel, "scripts", "Schriften.cs"));
            foreach (var teil in new[] { "ReichsgildeZeichen.ttf", "Alegreya.Fallbacks = new", "Germania.Fallbacks = new", "{ Text, Zeichen }", "AusweichschriftEinhaengen();" })
                Pruefe.Wahr(code.Contains(teil), "fehlt in Schriften.cs: " + teil);
        }),
    };
}
