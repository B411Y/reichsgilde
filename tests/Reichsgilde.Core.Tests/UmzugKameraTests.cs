using System.Text.RegularExpressions;

/// <summary>
/// Umzug des Spielers: Die Ansicht des Wohnhauses behält ihre Mitte, denn um sie sind Kontor und Wohnstube gebaut. Wer die Stadtkamera zum Haus führt,
/// muss darum fragen, wo es jetzt steht (<c>Stadtansicht.StadtortVon</c>). Godot läuft in den Tests nicht, gelesen wird der Quelltext.
/// </summary>
static class UmzugKameraTests
{
    static readonly string Skripte = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "..", "scripts"));

    internal static string Skript(string datei) => File.ReadAllText(Path.Combine(Skripte, datei)).ReplaceLineEndings("\n");

    /// <summary>Eine Methode aus dem Quelltext: ab dem Text <paramref name="kopf"/> bis zur schließenden Klammer in der Einrückung der Klasse oder, ohne Rumpf, bis zum Strichpunkt.</summary>
    internal static string Methode(string code, string kopf)
    {
        var anfang = code.IndexOf(kopf, StringComparison.Ordinal);
        Pruefe.Wahr(anfang >= 0 && code.IndexOf(kopf, anfang + 1, StringComparison.Ordinal) < 0, $"„{kopf}“ steht genau einmal im Quelltext");
        var zeilen = code[anfang..].Split('\n');
        return string.Join("\n", zeilen.Take(1 + Array.FindIndex(zeilen, z => z == "    }" || !zeilen.Skip(1).First().StartsWith("    {") && z.EndsWith(';'))));
    }

    /// <summary>Der Ort eines Gebäudes, gelesen aus der festen Mitte der Ansicht, die zu einer Kennung gehört.</summary>
    static readonly Regex FesteMitte = new(@"AnsichtZu\([^()]*\)\s*[?!]?\.Mitte");

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Umzug: Die Stadtkamera fährt dorthin, wo das Haus jetzt steht, nicht zur festen Mitte seiner Räume", () =>
        {
            Pruefe.Wahr(FesteMitte.IsMatch("if ((AnsichtZu(kennung)?.Mitte ?? HafenOderSchiffMitte(kennung)) is not { } mitte)"), "Gegenprobe: so stand es vorher da");
            foreach (var datei in Directory.GetFiles(Skripte, "*.cs"))
                Pruefe.Wahr(!FesteMitte.IsMatch(File.ReadAllText(datei)), $"{Path.GetFileName(datei)}: Ort eines Gebäudes aus der festen Mitte, nimm StadtortVon");
            var stadt = Skript("Stadtansicht.cs");
            Pruefe.Wahr(Methode(stadt, "public bool Hinfahren(string kennung)").Contains("StadtortVon(a)"), "Hinfahren fragt den jetzigen Ort");
            Pruefe.Wahr(Methode(stadt, "public bool KameraAufHofstelle(").Contains("Select(StadtortVon)"), "der Kamera-Start auch");
            var ort = Methode(stadt, "private Vector3 StadtortVon(InnenAnsicht a)");
            Pruefe.Wahr(ort.Contains("a == _wohnhausAnsicht") && ort.Contains("Bauen.Wohnhaus(") && ort.EndsWith(": a.Mitte;"), "Wohnhaus des Spielers vom Kern, alles andere steht fest");
        }),
    };
}
