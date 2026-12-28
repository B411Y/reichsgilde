using System.Text;
using System.Text.RegularExpressions;

/// <summary>
/// Sperre zum Charakterbaukasten (docs/CHARAKTERBAUKASTEN.md, Schritt 1): Figurendateien laden nur die heute bekannten Stellen. Gesucht wird in Code, Szenen und
/// Daten nach Texten, die eine Figurendatei nennen: Ordner, Dateiname (auch halb zusammengesetzt), Godot-Kennung (uid) und die Funktionen, die einen
/// Figurenpfad herausgeben. Zeilennummern spielen keine Rolle, es zählt, was in welcher Datei wie oft steht.
/// Bloße Namen zählen je Datei nur einmal: Ein weiterer Vergleich mit "m_w1" lädt nichts. Nicht zu finden ist ein Name, der mitten im Wort zerlegt und erst über
/// Variablen zusammengesetzt wird, und ein zweites Laden über denselben Wert (keine neue Quelle).
/// </summary>
static class FigurenLadestellenTests
{
    /// <summary>
    /// Die bekannten Stellen: Datei | was sie nennt | wie oft. „Ordner probe“ ist ein Pfad nach <c>figuren/probe</c>, „Name probe“ ein bloßer Dateiname von dort,
    /// „→“ eine Funktion oder Tabelle, die einen Figurenpfad herausgibt. DIE LISTE DARF NUR KÜRZER WERDEN.
    /// </summary>
    private const string Bekannt = """
        # Köpfe (figuren/koepfe): Editor, Porträt und Geistlicher
        daten/editor_koepfe.json | Ordner koepfe | 1
        scripts/KopfVorschau.cs | → EditorKoepfe.Zeile | 1
        scripts/KopfVorschau.Figur.cs | → Figurbueste.Fuer | 3
        scripts/Stadtansicht.Domgeistlicher.cs | → EditorKoepfe.Zeile | 1
        scripts/Figurbueste.cs | → EditorKoepfe.Zeile | 1
        scripts/Figurbueste.Aufbau.cs | → EditorKoepfe.Zeile | 1
        # Stadtkörper mit eigener Kopfkopie (figuren/koerper): Editor, Straße, Wohnstube, Figur im Ahtnendom
        scripts/Figurbueste.cs | Ordner koerper | 1
        scripts/Stadtansicht.Koerper.cs | Name koerper | 1
        scripts/Stadtansicht.Koerper.cs | Ordner koerper | 2
        scripts/Stadtansicht.Koerper.cs | → KoerperLaden | 2
        scripts/Stadtansicht.Einkleiden.cs | Ordner koerper | 1
        scripts/Stadtansicht.Kleiderablage.cs | Ordner koerper | 1
        scripts/Stadtansicht.Kleiderprobe.cs | Ordner koerper | 1
        scripts/Stadtansicht.Raumfiguren.cs | Ordner koerper | 1
        scripts/Stadtansicht.Raumfiguren.cs | → KoerperLaden | 1
        scripts/Stadtansicht.Raumfiguren.cs | Ordner bewegungen | 1
        scripts/Stadtansicht.Domahtnisch.cs | Ordner koerper | 1
        scripts/Stadtansicht.Frisuren.cs | → Koerperarten.Datei | 2
        # Kleidung (figuren/kleidung)
        scripts/KleiderDatei.cs | Ordner kleidung | 1
        scripts/KleiderDatei.cs | Name kleidung | 1
        scripts/KleiderNetz.cs | → KleiderDatei.Laden | 1
        scripts/Figurbueste.Aufbau.cs | → KleiderDatei.Pfad | 1
        scripts/Stadtansicht.Kleiderablage.cs | → KleiderDatei.Pfad | 2
        scripts/Stadtansicht.Kleiderablage.cs | → KleiderDatei.Vorladen | 1
        # Haar und Bart (figuren/frisuren, figuren/baerte)
        daten/haar_frisuren.json | Ordner frisuren | 1
        daten/haar_baerte.json | Ordner baerte | 1
        scripts/HaarBartKopf.Ruhe.cs | Ordner figuren | 1
        scripts/HaarBartKopf.Ruhe.cs | Ordner frisuren | 1
        # Ausnahme, Nutzer 27.12.2026, BK-2: 7 statt 3. Der vorhandene Bauweg der Bärte lädt dazu zwei Bilder der Hautschicht, das Zopfteil und die Ringtextur, keine zweite Figur.
        scripts/HaarBartKopf.Ruhe.cs | Ordner baerte | 7
        scripts/Stadtansicht.Frisuren.cs | Ordner frisuren | 2
        scripts/Stadtansicht.Koerper.cs | Ordner baerte | 1
        # Arbeitsmodelle (figuren/probe): fallen mit Schritt 5 und 6 weg
        scripts/Stadtansicht.Passantenprobe.cs | Ordner probe | 10
        scripts/Stadtansicht.Passantenprobe.cs | → ProbeArten.Datei | 5
        scripts/Stadtansicht.Passantenprobe.cs | → Modell(x.Datei) | 1
        scripts/Stadtansicht.Passantenprobe.cs | → FigurMasse | 1
        scripts/Stadtansicht.Passantencache.cs | → ProbeArten.Datei | 2
        scripts/Stadtansicht.Koerper.cs | → ProbeArten.Datei | 1
        scripts/Stadtansicht.Zugtiere.cs | → ProbeArten.Datei | 1
        # Alte Figuren (figuren/figur_<volk>): nur noch Ersatz, fallen mit Schritt 6 weg
        scripts/Stadtansicht.Figuren.cs | Ordner figuren | 6
        scripts/Stadtansicht.Figuren.cs | → FigurMasse | 2
        scripts/Stadtansicht.Fenstersilhouetten.cs | → FigurMasse | 1
        # Anbauteile (figuren/geleit, figuren/versehrung)
        scripts/Stadtansicht.Begleitschutz.cs | Ordner geleit | 1
        scripts/Stadtansicht.Versehrung.cs | Ordner versehrung | 1
        scripts/KopfVorschau.Versehrung.cs | Ordner versehrung | 1
        # Eine Handdatei für alle Körper: Ausnahme, Nutzer 28.12.2026, HA-10
        scripts/Handansatz.cs | Ordner haende | 3
        """;

    // ── Suche ────────────────────────────────────────────────────────────────

    /// <summary>
    /// Alle Texte eines C#- oder GDScript-Quelltexts, Kommentare zählen nicht. „a“ + „b“ wird ein Text, eingesetzte Werte und Variablen dazwischen werden {}.
    /// Dazu die Stelle, an der jeder Text beginnt. <paramref name="rest"/> ist der Code ohne Texte und Kommentare, alles Übrige steht an seiner alten Stelle.
    /// </summary>
    internal static List<(int Ab, string Text)> Texte(string code, bool gd, out string rest)
    {
        var alle = new List<(int Ab, StringBuilder Text)>();
        var ohne = new string(' ', code.Length).ToCharArray();
        var i = 0;
        Lesen(false);
        rest = new string(ohne);
        return alle.Select(t => (t.Ab, t.Text.ToString())).ToList();

        void Lesen(bool imWert)
        {
            StringBuilder? letzter = null;
            var seit = new StringBuilder(); // Code seit dem letzten Text
            var tiefe = 0;
            void Abschluss() { if (letzter is not null && seit.Length > 0 && seit[0] == '+') letzter.Append("{}"); }
            while (i < code.Length)
            {
                var c = code[i];
                if (gd ? c == '#' : c == '/' && i + 1 < code.Length && code[i + 1] == '/')
                {
                    while (i < code.Length && code[i] != '\n') i++;
                    continue;
                }
                if (!gd && c == '/' && i + 1 < code.Length && code[i + 1] == '*')
                {
                    var ende = code.IndexOf("*/", i + 2, StringComparison.Ordinal);
                    i = ende < 0 ? code.Length : ende + 2;
                    continue;
                }
                if (!gd && c == '\'') // einzelnes Zeichen
                {
                    i += i + 1 < code.Length && code[i + 1] == '\\' ? 3 : 2;
                    while (i < code.Length && code[i] != '\'') i++;
                    i++;
                    seit.Append('x');
                    continue;
                }
                if (Textanfang() is var (vor, dollar, roh))
                {
                    var zwischen = seit.ToString();
                    var angehaengt = letzter is not null && zwischen.StartsWith('+') && zwischen.EndsWith('+') && zwischen.IndexOfAny([';', ',', '{', '}']) < 0;
                    if (!angehaengt)
                    {
                        Abschluss();
                        alle.Add((i, letzter = new StringBuilder(zwischen.EndsWith('+') ? "{}" : "")));
                    }
                    else if (zwischen.Length > 1) letzter!.Append("{}");
                    seit.Clear();
                    ohne[i] = '"';
                    i += vor;
                    Text(letzter!, dollar, roh);
                    continue;
                }
                if (imWert && c == '}' && tiefe == 0) break;
                tiefe += c == '{' ? 1 : c == '}' ? -1 : 0;
                if (!char.IsWhiteSpace(c)) seit.Append(c);
                ohne[i] = c;
                i++;
            }
            Abschluss();
        }

        // Steht hier ein Text? Länge bis zum ersten Anführungszeichen, Zahl der $, wörtlich (@).
        (int Vor, int Dollar, bool Roh)? Textanfang()
        {
            int k = i, dollar = 0;
            var roh = false;
            if (gd) return code[k] is '"' or '\'' ? (0, 0, false) : null;
            for (; k < code.Length && code[k] is '$' or '@'; k++) { if (code[k] == '$') dollar++; else roh = true; }
            return k < code.Length && code[k] == '"' ? (k - i, dollar, roh) : null;
        }

        void Text(StringBuilder ziel, int dollar, bool woertlich)
        {
            var zeichen = code[i];
            var n = 0;
            while (i + n < code.Length && code[i + n] == zeichen) n++;
            if (n == 2) { i += 2; return; } // leerer Text
            var breite = n >= 3 && !woertlich ? n : 1;
            i += breite;
            while (i < code.Length)
            {
                var c = code[i];
                if (c == zeichen)
                {
                    if (woertlich && i + 1 < code.Length && code[i + 1] == zeichen) { ziel.Append(zeichen); i += 2; continue; }
                    var m = 0;
                    while (m < breite && i + m < code.Length && code[i + m] == zeichen) m++;
                    if (m == breite) { i += breite; return; }
                }
                if (c == '\\' && !woertlich && breite == 1 && i + 1 < code.Length)
                {
                    var hex = code[i + 1] switch { 'u' => 4, 'U' => 8, 'x' => 2, _ => 0 };
                    if (hex > 0 && i + 2 + hex <= code.Length && int.TryParse(code.AsSpan(i + 2, hex), System.Globalization.NumberStyles.HexNumber, null, out var wert))
                    {
                        ziel.Append((char)wert);
                        i += 2 + hex;
                        continue;
                    }
                    ziel.Append(code[i + 1] is 'n' or 'r' or 't' ? ' ' : code[i + 1]);
                    i += 2;
                    continue;
                }
                if (dollar > 0 && c == '{')
                {
                    var auf = 0;
                    while (i + auf < code.Length && code[i + auf] == '{') auf++;
                    if (breite == 1 && auf % 2 == 0) { ziel.Append('{', auf / 2); i += auf; continue; }
                    if (auf < dollar) { ziel.Append('{', auf); i += auf; continue; }
                    i += breite == 1 ? auf : dollar;
                    ziel.Append("{}");
                    Lesen(true);
                    i += breite == 1 ? 1 : dollar;
                    continue;
                }
                ziel.Append(c);
                i++;
            }
        }
    }

    /// <summary>Was eine Figurendatei verrät: die Unterordner, die Dateinamen der Modelle mit ihrem Ordner und die Kennungen von Godot, alles aus dem Ordner selbst gelesen.</summary>
    internal sealed record Kennzeichen(Regex Ordner, Dictionary<string, string> Namen, HashSet<string> Uids)
    {
        /// <param name="dateien">Modelle unterhalb von <c>figuren</c>, etwa <c>koerper/m_w1.glb</c>.</param>
        public static Kennzeichen Aus(IEnumerable<string> unterordner, IEnumerable<string> dateien, IEnumerable<string> uids) => new(
            new Regex($@"(?:^|[/}}])figuren(?:$|/(?<ort>[^/]*))|(?:^|\}}/?)(?<ort>{string.Join("|", unterordner.Select(Regex.Escape))})/", RegexOptions.CultureInvariant),
            dateien.Select(d => d.ToLowerInvariant()).GroupBy(d => Path.GetFileNameWithoutExtension(d)).Where(g => g.Key.Contains('_'))
                .ToDictionary(g => g.Key, g => g.Select(d => d.Contains('/') ? d[..d.IndexOf('/')] : "").OrderBy(o => o == "koerper" ? "" : o, StringComparer.Ordinal).First()), uids.ToHashSet());

        public static Kennzeichen VomSpiel()
        {
            var figuren = Figurendateien.Figurenordner();
            var dateien = Directory.GetFiles(figuren, "*", SearchOption.AllDirectories);
            return Aus(Directory.GetDirectories(figuren).Select(d => Path.GetFileName(d)!), dateien.Where(d => d.EndsWith(".glb")).Select(d => Figurendateien.Kurz(figuren, d)),
                dateien.Where(d => d.EndsWith(".import")).Select(d => Regex.Match(File.ReadAllText(d), "uid=\"(uid://[^\"]+)\"").Groups[1].Value).Where(u => u.Length > 0));
        }

        /// <summary>
        /// Welche Figurendatei dieser Text nennt, null für keine: „Ordner probe“ bei einem Pfad, „Name probe“ beim bloßen Dateinamen, „Kennung …“ bei einer uid.
        /// Pfade enthalten keine Leerzeichen, Sätze schon.
        /// </summary>
        public string? Ziel(string text)
        {
            if (Uids.Contains(text)) return "Kennung " + text;
            if (text.Length == 0 || text.Any(char.IsWhiteSpace)) return null;
            var t = Regex.Replace(text.ToLowerInvariant().Replace('\\', '/'), @"/(\./|/)+", "/");
            if (Ordner.Match(t) is { Success: true } m)
            {
                var ort = m.Groups["ort"].Value; // figuren/figur_elb liegt ohne Unterordner
                return "Ordner " + (ort == "" || ort.Contains('_') || ort.Contains('.') ? "figuren" : ort);
            }
            var name = Regex.Replace(t[(t.LastIndexOf('/') + 1)..], @"\.[a-z.]+$", "");
            var fest = name.Replace("{}", "");
            if (fest.Length < 4 || (fest.Length < 6 && !fest.Contains('_'))) return null;
            var muster = new Regex("^" + string.Join(".*", name.Split("{}").Select(Regex.Escape)) + "$");
            return Namen.FirstOrDefault(n => muster.IsMatch(n.Key)) is { Key: not null } f ? "Name " + (f.Value == "" ? "figuren" : f.Value) : null;
        }
    }

    /// <summary>Funktionen und Tabellen, die einen Figurenpfad oder Figurennamen herausgeben: Wer sie benutzt, lädt eine Figur, ohne ihren Pfad zu nennen.</summary>
    private static readonly Regex Ausgabe = new(
        @"\b(EditorKoepfe\s*\.\s*Zeile\s*\(|Figurbueste\s*\.\s*Fuer\s*\(|KleiderDatei\s*\.\s*(Pfad|Ordner|Laden|Vorladen)\b|KoerperLaden\s*\(\s*[^\s)]|FigurMasse\s*\(|(ProbeArten|Koerperarten)\s*\[[^\]]*\]\s*[!?]?\s*\.\s*Datei|Modell\s*\([^()""]*\.\s*Datei\s*\))",
        RegexOptions.CultureInvariant);

    private static readonly Regex Lader = new(@"\b(Load|LoadThreadedRequest|Laden|Modell|Importiert|AppendFromFile|Open|GetFileAsBytes)\s*(<[^<>]*>)?\s*\(", RegexOptions.CultureInvariant);

    /// <summary>Alle Fundstellen in einer Datei: wonach die Liste zählt, dazu Zeile und gefundener Text für die Meldung.</summary>
    internal static List<(string Ziel, string Ort)> Funde(string datei, string inhalt, Kennzeichen k)
    {
        var liste = new List<(string Ziel, string Ort)>();
        void Merken(string? ziel, int ab, string fund) { if (ziel is not null) liste.Add((ziel, $"Zeile {inhalt.AsSpan(0, ab).Count('\n') + 1}: {fund}")); }
        if (datei.EndsWith(".cs") || datei.EndsWith(".gd"))
        {
            var texte = Texte(inhalt, datei.EndsWith(".gd"), out var rest);
            foreach (var (ab, text) in texte) Merken(k.Ziel(text), ab, $"\"{text}\"");
            // Ein bloßer Dateiname lädt nichts, wenn die Datei gar nicht lädt (Maßtabellen je Körper). Der Ordner dazu fiele woanders auf.
            if (!Lader.IsMatch(rest)) liste.RemoveAll(t => t.Ziel.StartsWith("Name "));
            foreach (Match m in Ausgabe.Matches(rest))
            {
                var t = Regex.Replace(m.Value, @"\s+", "").TrimEnd('(', ')');
                Merken("→ " + (t.StartsWith("KoerperLaden") ? "KoerperLaden" : t.Contains("ProbeArten") ? "ProbeArten.Datei" : t.Contains("Koerperarten") ? "Koerperarten.Datei" : t.StartsWith("Modell") ? "Modell(x.Datei)" : t), m.Index, t);
            }
            return liste;
        }
        // Szenen und Daten: Es zählt nur, aus welchem Figurenordner sie lesen. Eine weitere Zeile für einen Kopf ist erlaubt, ein neuer Ordner nicht.
        if (!inhalt.Contains("figuren", StringComparison.OrdinalIgnoreCase) && !inhalt.Contains("uid://", StringComparison.Ordinal)) return [];
        foreach (Match m in Regex.Matches(inhalt, """
            "((?:[^"\\]|\\.)*)"
            """.Trim()))
            if (m.Groups[1].Value.Replace(@"\/", "/").Replace(@"\\", "/") is var t && t.Contains('/')) Merken(k.Ziel(t), m.Index, m.Value);
        return liste.DistinctBy(t => t.Ziel).ToList();
    }

    private static List<(string Datei, string Ziel, string Ort)> ImSpiel()
    {
        var spiel = Figurendateien.Spielordner();
        var wurzel = Path.GetDirectoryName(spiel)!;
        var k = Kennzeichen.VomSpiel();
        string[] arten = [".cs", ".gd", ".tscn", ".tres", ".json", ".gdshader", ".gdshaderinc", ".godot"];
        var ergebnis = new List<(string, string, string)>();
        // game/assets zuletzt nur für Szenen, Ressourcen und Skripte: Dort liegen sonst Bilder und Modelle.
        var dateien = Directory.EnumerateFileSystemEntries(spiel).Where(d => Path.GetFileName(d) is not (".godot" or "assets"))
            .SelectMany(d => Directory.Exists(d) ? Directory.EnumerateFiles(d, "*", SearchOption.AllDirectories) : [d])
            .Concat(Directory.EnumerateFiles(Path.Combine(spiel, "assets"), "*", SearchOption.AllDirectories).Where(d => !d.EndsWith(".json")))
            .Concat(Directory.EnumerateFiles(Path.Combine(wurzel, "src", "Reichsgilde.Core"), "*.cs", SearchOption.AllDirectories))
            .Where(d => arten.Contains(Path.GetExtension(d)));
        foreach (var d in dateien)
        {
            var kurz = Figurendateien.Kurz(wurzel, d);
            if (kurz.Contains("/obj/") || kurz.Contains("/bin/")) continue;
            ergebnis.AddRange(Funde(kurz, File.ReadAllText(d), k).Select(f => (kurz.StartsWith("game/") ? kurz[5..] : kurz, f.Ziel, f.Ort)));
        }
        return ergebnis;
    }

    internal static Dictionary<(string Datei, string Text), int> Liste(string text) => text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
        .Where(z => !z.StartsWith('#')).Select(z => z.Split(" | ")).ToDictionary(t => (t[0], t[1]), t => int.Parse(t[2]));

    /// <summary>Vergleicht Fund und Liste, null, wenn beide gleich sind.</summary>
    internal static string? Abweichung(List<(string Datei, string Ziel, string Ort)> alle, Dictionary<(string Datei, string Text), int> bekannt)
    {
        var funde = alle.GroupBy(f => (f.Datei, Text: f.Ziel)).ToDictionary(g => g.Key, g => (Zahl: g.Key.Text.StartsWith("Name ") ? 1 : g.Count(), Orte: g.Select(f => f.Ort)));
        var neu = funde.Where(f => f.Value.Zahl > bekannt.GetValueOrDefault(f.Key)).OrderBy(f => f.Key.ToString(), StringComparer.Ordinal)
            .Select(f => $"  {f.Key.Datei} | {f.Key.Text} | {f.Value.Zahl} (erlaubt {bekannt.GetValueOrDefault(f.Key)})\n      " + string.Join("\n      ", f.Value.Orte)).ToList();
        var weg = bekannt.Select(b => (b.Key, b.Value, Da: funde.GetValueOrDefault(b.Key).Zahl)).Where(b => b.Value > b.Da)
            .Select(b => $"  {b.Key.Datei} | {b.Key.Text} | {b.Value} (gefunden {b.Da})").Order(StringComparer.Ordinal).ToList();
        if (neu.Count + weg.Count == 0) return null;
        var s = new StringBuilder();
        if (neu.Count > 0)
            s.Append("Neue Ladestelle für Figurendateien:\n").AppendJoin('\n', neu)
                .Append("\nWas tun: keine eigene Figurendatei laden, sondern die Figur über den vorhandenen Bauweg holen (docs/CHARAKTERBAUKASTEN.md, „Wer benutzt heute was“). Die Liste nur mit Ja des Nutzers verlängern. "
                    + "Ist eine Stelle nur umgezogen oder umbenannt, die alte Zeile in FigurenLadestellenTests.Bekannt ersetzen.\n");
        if (weg.Count > 0)
            s.Append("Nicht mehr benutzte Einträge:\n").AppendJoin('\n', weg)
                .Append("\nWas tun: gut so, eine Ladestelle weniger. Die Zeile in FigurenLadestellenTests.Bekannt löschen oder ihre Zahl auf den gefundenen Wert senken.\n");
        return s.ToString().TrimEnd();
    }

    /// <summary>
    /// Bekannte Figuren außerhalb von <c>modelle/figuren</c>. Der Geistliche im Ahtnendom ist ein festes Netz: Hände, Unterarme und Halsrand sind aus dem Körper e_m1
    /// kopiert, der Kopf kommt aus dem Baukasten. DIE LISTE DARF NUR KÜRZER WERDEN.
    /// </summary>
    private static readonly string[] FigurenAnderswo = ["modelle/gebaeude/neubau/ahtnisch/geistlicher.glb"];

    /// <summary>Eine Figur hat ein Menschenskelett (Schreibweisen der drei Figurenarten) oder die Haut eines Baukastenkörpers.</summary>
    internal static bool IstFigur(IEnumerable<string> knochen, IEnumerable<string> materialien, HashSet<string> haut) =>
        knochen.Any(n => n.ToLowerInvariant() is "upperarm_l" or "leftupperarm" or "oberarm_l") || materialien.Any(haut.Contains);

    /// <summary>Namen der Materialien (<c>materials</c>) oder der Knochen (<c>skins</c>) eines Modells.</summary>
    private static List<string> Namen(System.Text.Json.JsonElement g, string was)
    {
        var teile = was == "skins" ? FigurenGlb.Liste(g, was).SelectMany(s => s.GetProperty("joints").EnumerateArray()).Select(j => g.GetProperty("nodes")[j.GetInt32()]) : FigurenGlb.Liste(g, was);
        return teile.Select(t => t.TryGetProperty("name", out var n) ? n.GetString()! : "").Where(n => n.Length > 0).ToList();
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Charakterbaukasten: Figurendateien laden nur die bekannten Stellen", () =>
        {
            if (Abweichung(ImSpiel(), Liste(Bekannt)) is { } fehler) throw new Exception(fehler);
        }),
        ("Charakterbaukasten: außerhalb von modelle/figuren liegt keine neue Figur", () =>
        {
            var assets = Path.Combine(Figurendateien.Spielordner(), "assets");
            var figuren = Figurendateien.Figurenordner();
            var haut = new[] { "koerper", "koepfe" }.SelectMany(o => Directory.EnumerateFiles(Path.Combine(figuren, o), "*.glb", SearchOption.AllDirectories))
                .SelectMany(d => Namen(FigurenGlb.Verzeichnis(d), "materials")).ToHashSet();
            var fremd = Directory.EnumerateFiles(assets, "*.glb", SearchOption.AllDirectories).Select(d => (Datei: d, Kurz: Figurendateien.Kurz(assets, d)))
                .Where(d => !d.Kurz.StartsWith("modelle/figuren/") && FigurenGlb.Verzeichnis(d.Datei) is var g && IstFigur(Namen(g, "skins"), Namen(g, "materials"), haut)).Select(d => d.Kurz).ToList();
            var neu = fremd.Except(FigurenAnderswo).ToList();
            var weg = FigurenAnderswo.Except(fremd).ToList();
            Pruefe.Wahr(neu.Count == 0, "Figur außerhalb von modelle/figuren: " + string.Join(", ", neu) + ". Was tun: Die Person aus dem Charakterbaukasten bauen statt eine eigene Datei mitzubringen.");
            Pruefe.Wahr(weg.Count == 0, "Nicht mehr benutzter Eintrag: " + string.Join(", ", weg) + ". Was tun: gut so, die Zeile in FigurenLadestellenTests.FigurenAnderswo löschen.");
            foreach (var knochen in new[] { "UpperArm_L", "LeftUpperArm", "Oberarm_L" }) Pruefe.Wahr(IstFigur(["root", knochen], [], haut), "Gegenprobe: Menschenskelett nicht erkannt: " + knochen);
            Pruefe.Wahr(IstFigur([], ["Kleid", "m_w1_Haut"], haut), "Gegenprobe: festes Netz mit der Haut eines Körpers nicht erkannt");
            Pruefe.Wahr(!IstFigur(["BN_L_UpperArm_039_040", "Kopf", "Deckel"], ["Eiche"], haut), "Gegenprobe: Pferd oder Truhe als Mensch erkannt");
        }),
        ("Charakterbaukasten: Gegenprobe – neue, umgebaute und verschwundene Ladestellen fallen auf", () =>
        {
            var k = Kennzeichen.Aus(["probe", "koerper"], ["probe/passant_probe_zwerg.glb", "koerper/m_w1.glb", "geleit/mensch.glb"], ["uid://abc1"]);
            // Jede Zeile ist eine Art, die Datei zu laden. Alle müssen auffallen.
            foreach (var code in new[]
            {
                "GD.Load(\"res://assets/modelle/figuren/probe/passant_probe_zwerg.glb\");",
                "Modell($\"figuren/koerper/{art}\");",
                "GD.Load(\"res://assets/modelle/\" + \"figu\" + \"ren/x.glb\");",
                "GD.Load(Wurzel + \"figuren/\" + name);",
                "GD.Load($\"{Wurzel}probe/{name}.glb\");",
                "var o = \"figuren\"; GD.Load(Path.Combine(w, o, n));",
                "GD.Load(@\"res://assets\\modelle\\Figuren\\x.glb\");",
                "GD.Load(\"res://assets/modelle/./figuren//x.glb\");",
                "GD.Load(\"res://assets/modelle/fig\\u0075ren/x.glb\");",
                "Laden(ordner, \"passant_\" + volk);",
                "Laden(ordner, $\"passant_probe_{volk}\");",
                "Laden(ordner, \"m_w1\");",
                "GD.Load(\"uid://abc1\");",
                "GD.Load($\"{(alt ? \"figuren/x\" : \"y\")}.glb\");",
                "GD.Load(\"\"\"res://assets/modelle/figuren/x.glb\"\"\");",
                "GD.Load(EditorKoepfe . Zeile(kopf)!.Modell);",
                "GD.Load(KleiderDatei.Pfad(k));",
                "Modell(ProbeArten[art].Datei);",
            })
                Pruefe.Wahr(Funde("a.cs", code, k).Count > 0, "nicht erkannt: " + code);
            Pruefe.Wahr(Funde("a.gd", "load('res://assets/modelle/figuren/x.glb') # Text", k).Count > 0, "GDScript nicht erkannt");
            Pruefe.Wahr(Funde("a.tscn", "[ext_resource path=\"res://assets/modelle/figuren/probe/x.glb\"]", k).Any(f => f.Ziel == "Ordner probe"), "Szene nicht erkannt");
            Pruefe.Wahr(Funde("a.tres", "[ext_resource uid=\"uid://abc1\"]", k).Count > 0, "Kennung in der Szene nicht erkannt");
            Pruefe.Wahr(Funde("a.json", "{\"modell\": \"res:\\/\\/assets\\/modelle\\/figuren\\/probe\\/x.glb\"}", k).Any(f => f.Ziel == "Ordner probe"), "Daten nicht erkannt");
            // Kein Fehlalarm bei Kommentaren, Sätzen und anderen Modellen.
            foreach (var code in new[]
            {
                "// figuren/probe/x.glb", "/* \"figuren/probe\" */", "GD.Print(\"Die figuren/probe fehlt\");", "Modell(\"innen/props/laterne\");", "Modell($\"gebaeude/{x}\");", "var hals = new[] { (\"m_w1\", 0.02f) };", "var c = '\"'; Modell(\"natur/baum\");",
                "Zeile($\"{a}_{b}\");", "GD.Load(\"res://assets/texturen/koerper/stoff.png\");", "Zeile(\"mensch\");",
            })
                Pruefe.Wahr(Funde("a.cs", code, k).Count == 0, "Fehlalarm: " + code);
            // Der Vergleich mit der Liste.
            var bekannt = Liste("# Kommentar\n a.cs | Ordner probe | 1\n b.cs | Name koerper | 1");
            string? Urteil(string a, string b, string c = "") => Abweichung(new[] { ("a.cs", a), ("b.cs", b), ("c.cs", c) }.SelectMany(d => Funde(d.Item1, d.Item2, k).Select(f => (d.Item1, f.Ziel, f.Ort))).ToList(), bekannt);
            const string A = "/* 1\n2 */ GD.Load(\"figuren/probe/x\");\n", B = "Modell(\"m_w1\");\n";
            Pruefe.Gleich(null, Urteil(A, B), "gleiche Liste");
            Pruefe.Gleich(null, Urteil(A, B + "if (k == \"m_w1\") return;"), "ein weiterer Vergleich mit einem bekannten Namen");
            Pruefe.Wahr(Urteil(A, B, B)!.Contains("Neue Ladestelle"), "neue Datei");
            Pruefe.Wahr(Urteil(A + "GD.Load(\"figuren/probe/y\");", B) is { } z && z.Contains("Zeile 2: \"figuren/probe/x\"") && z.Contains("Zeile 3: \"figuren/probe/y\""), "zweites Laden in derselben Datei, mit Zeile und Fund");
            Pruefe.Wahr(Urteil(A, B, "\n\nGD.Load(KleiderDatei.Pfad(k));")!.Contains("Zeile 3: KleiderDatei.Pfad"), "Ausgabefunktion mit Zeile und Fund");
            Pruefe.Wahr(Urteil(A, "")!.Contains("Nicht mehr benutzte"), "verschwundene Stelle");
        }),
    };
}
