using System.IO.Compression;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;

/// <summary>Unveränderliche Texte je Testlauf. Geänderte Fassungen und laufende Partien bleiben beim einzelnen Test.</summary>
static class Testdaten
{
    static readonly Lazy<string> Wirtschaftstext = new(() => TestJson.MitLf(File.ReadAllText(Datenpfad.Wirtschaft())));
    public static string WirtschaftJson => Wirtschaftstext.Value;

    /// <summary>Nur den entpackten, auf das aktuelle Format gehobenen Text teilen. Jeder Test lädt seine eigene Partie.</summary>
    public static readonly Lazy<string> Greybox1406 = new(() =>
    {
        var datei = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft())))!,
            "tests", "Reichsgilde.Core.Tests", "Spielstaende", "format2-greybox-herbst1406.json.gz");
        using var gz = new GZipStream(File.OpenRead(datei), CompressionMode.Decompress);
        using var leser = new StreamReader(gz);
        return Speicherung.AltesFormatHeben(leser.ReadToEnd());
    });

    /// <summary>Für den Partieaufbau je Testklasse eine eigene Vorlage. Nie direkt an KarteSetzen geben,
    /// denn das bindet die Bauflächen der jeweiligen Stadt an die Karte.</summary>
    public static Lazy<Stadtkarte> Startkarte(string kennung) => new(() => Stadtkarte.AusDatei(Datenpfad.Karte(kennung)));

    /// <summary>Jede gesuchte Stelle muss genau einmal vorkommen, auch bei den Gegenproben mit ungültigen Werten.</summary>
    static string Ersetzen(params (string Alt, string Neu)[] ersetzen)
    {
        var json = WirtschaftJson;
        foreach (var (alt, neu) in ersetzen)
        {
            var stelle = json.IndexOf(alt, StringComparison.Ordinal);
            Pruefe.Wahr(stelle >= 0 && json.IndexOf(alt, stelle + alt.Length, StringComparison.Ordinal) < 0, $"„{alt}“ genau einmal in wirtschaft.json");
            json = json.Replace(alt, neu);
        }
        return json;
    }

    public static Wirtschaftsdaten Mit(params (string Alt, string Neu)[] ersetzen) => Wirtschaftsdaten.AusJson(Ersetzen(ersetzen));

    public static readonly (string Alt, string Neu) OhneGewitter = ("\"chance\": 0.25,\n    \"dauerMinuten\"", "\"chance\": 0,\n    \"dauerMinuten\"");
    public static readonly (string Alt, string Neu) SpringtNie = ("\"chanceJeStunde\": 0.15", "\"chanceJeStunde\": 0");
    public static readonly Lazy<string> OhneGewitterUndSprungJson = new(() => Ersetzen(OhneGewitter, SpringtNie));

    // Wirtschaftsdaten kann alte Betriebsarten nachtragen. Jede Klasse hält ihren eigenen Bestand.
    public static Lazy<Wirtschaftsdaten> OhneGewitterUndSprung() => new(() => Wirtschaftsdaten.AusJson(OhneGewitterUndSprungJson.Value));
}
