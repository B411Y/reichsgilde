using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Jedes Textmuster in <c>game/daten/meldungen.json</c> (<c>beginnt</c>, <c>endet</c>, <c>enthaelt</c>, <c>regex</c>, auch in den Ausnahmen) braucht
/// noch eine Zeichenkette im Code oder in den Daten, die es trifft. Sonst fällt eine umformulierte Meldung still aus ihrer Art.
/// </summary>
static class MeldungsmusterTests
{
    static string Wurzel => Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft())))!;

    /// <summary>Platzhalter für eine eingesetzte Stelle <c>{…}</c>.</summary>
    const char Loch = '\u0001';

    /// <summary>Alle Zeichenketten eines C#-Textes (ohne Kommentare); mit „+“ verbundene werden zusammengesetzt.</summary>
    static List<string> Zeichenketten(string t)
    {
        var liste = new List<string>();
        var i = 0;
        var verbinden = false;
        Lesen(false);
        return liste;

        // Liest Code bis zum Ende bzw. (in einer Einsetzstelle) bis zur schließenden Klammer.
        void Lesen(bool inStelle)
        {
            var tiefe = 0;
            while (i < t.Length)
            {
                var c = t[i];
                if (c == '/' && i + 1 < t.Length && t[i + 1] == '/') { while (i < t.Length && t[i] != '\n') i++; continue; }
                if (c == '/' && i + 1 < t.Length && t[i + 1] == '*') { var e = t.IndexOf("*/", i + 2, StringComparison.Ordinal); i = e < 0 ? t.Length : e + 2; continue; }
                if (c == '\'') { i++; while (i < t.Length && t[i] != '\'') i += t[i] == '\\' ? 2 : 1; i++; verbinden = false; continue; }
                if (c == '"' || ((c == '$' || c == '@') && Anfuehrung(i))) { Kette(); continue; }
                if (c == '{') tiefe++;
                if (c == '}') { if (inStelle && tiefe == 0) return; tiefe--; }
                if (c == '+' && liste.Count > 0) { i++; continue; }
                if (!char.IsWhiteSpace(c)) verbinden = false;
                i++;
            }
        }

        bool Anfuehrung(int k)
        {
            while (k < t.Length && (t[k] == '$' || t[k] == '@')) k++;
            return k < t.Length && t[k] == '"';
        }

        void Kette()
        {
            bool stellen = false, woertlich = false;
            while (t[i] != '"') { stellen |= t[i] == '$'; woertlich |= t[i] == '@'; i++; }
            i++;
            var anhaengen = verbinden && liste.Count > 0;
            var platz = anhaengen ? liste.Count - 1 : liste.Count;
            if (!anhaengen) liste.Add("");
            var s = new StringBuilder();
            while (i < t.Length)
            {
                var c = t[i];
                if (!woertlich && c == '\\' && i + 1 < t.Length) { s.Append(t[i + 1] switch { 'n' => '\n', var x => x }); i += 2; continue; }
                if (woertlich && c == '"' && i + 1 < t.Length && t[i + 1] == '"') { s.Append('"'); i += 2; continue; }
                if (c == '"') { i++; break; }
                if (stellen && (c == '{' || c == '}') && i + 1 < t.Length && t[i + 1] == c) { s.Append(c); i += 2; continue; }
                if (stellen && c == '{') { i++; s.Append(Loch); Lesen(true); i++; continue; }
                s.Append(c);
                i++;
            }
            liste[platz] += s.ToString();
            verbinden = true;
        }
    }

    static void Werte(JsonElement e, List<string> liste)
    {
        switch (e.ValueKind)
        {
            case JsonValueKind.String: liste.Add(e.GetString()!); break;
            case JsonValueKind.Array: foreach (var x in e.EnumerateArray()) Werte(x, liste); break;
            case JsonValueKind.Object: foreach (var x in e.EnumerateObject()) Werte(x.Value, liste); break;
        }
    }

    static List<string> Texte()
    {
        var liste = new List<string>();
        foreach (var ordner in new[] { Path.Combine(Wurzel, "src"), Path.Combine(Wurzel, "game", "scripts") })
            foreach (var datei in Directory.EnumerateFiles(ordner, "*.cs", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal))
                if (!datei.Split(Path.DirectorySeparatorChar).Any(teil => teil is "bin" or "obj"))
                    liste.AddRange(Zeichenketten(File.ReadAllText(datei)));
        foreach (var datei in Directory.EnumerateFiles(Path.Combine(Wurzel, "game", "daten"), "*.json").OrderBy(x => x, StringComparer.Ordinal))
            if (Path.GetFileName(datei) != "meldungen.json")
            {
                using var json = JsonDocument.Parse(File.ReadAllText(datei), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
                Werte(json.RootElement, liste);
            }
        return liste;
    }

    static List<string> OhnePassendenText(string meldungenJson, List<string> texte)
    {
        var fehlt = new List<string>();
        var jahreszeit = new Regex("\u0001");
        using var json = JsonDocument.Parse(meldungenJson);
        foreach (var art in json.RootElement.GetProperty("arten").EnumerateArray())
        {
            var muster = art.GetProperty("muster").EnumerateArray().ToList();
            if (art.TryGetProperty("ausnahmen", out var ausnahmen)) muster.AddRange(ausnahmen.EnumerateArray());
            foreach (var m in muster)
                foreach (var feld in m.EnumerateObject())
                {
                    if (feld.Name is not ("beginnt" or "endet" or "enthaelt" or "regex")) continue;
                    var teile = new List<string>();
                    Werte(feld.Value, teile);
                    foreach (var teil in teile)
                    {
                        bool Passt(string s) => feld.Name switch
                        {
                            "beginnt" => s.StartsWith(teil, StringComparison.Ordinal) || (s.StartsWith("⚠ ", StringComparison.Ordinal) && s[2..].StartsWith(teil, StringComparison.Ordinal)),
                            "endet" => s.EndsWith(teil, StringComparison.Ordinal),
                            "enthaelt" => s.Contains(teil, StringComparison.Ordinal),
                            // Muster mit Jahr und Jahreszeit: die Einsetzstellen probeweise füllen
                            _ => Regex.IsMatch(s.Replace("\u0001", "1404"), teil) || Regex.IsMatch(jahreszeit.Replace(s, "Frühling", 1).Replace("\u0001", "1404"), teil),
                        };
                        if (!texte.Any(Passt)) fehlt.Add($"{art.GetProperty("id").GetString()}: {feld.Name} „{teil}“");
                    }
                }
        }
        return fehlt;
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Meldungsmuster: Zu jedem Muster in meldungen.json gibt es noch einen passenden Text im Code oder in den Daten", () =>
        {
            var fehlt = OhnePassendenText(File.ReadAllText(Path.Combine(Wurzel, "game", "daten", "meldungen.json")), Texte());
            Pruefe.Wahr(fehlt.Count == 0, string.Join("; ", fehlt));
        }),
        ("Meldungsmuster: Die Prüfung findet ein Muster ohne Text", () =>
        {
            var probe = "{\"arten\":[{\"id\":\"Probe\",\"muster\":[{\"beginnt\":\"Neuer Punkt\"},{\"enthaelt\":[\"gibt es nicht\"]}]}]}";
            var texte = Zeichenketten("Melden($\"Neuer Punkt: {p.Name(\"x\")} kann \" + \"etwas lernen.\"); // gibt es nicht");
            Pruefe.Gleich("Probe: enthaelt „gibt es nicht“", string.Join("; ", OhnePassendenText(probe, texte)));
            Pruefe.Wahr(texte.Any(s => s.EndsWith("kann etwas lernen.", StringComparison.Ordinal)), "verbundene Zeichenketten");
        }),
    };
}
