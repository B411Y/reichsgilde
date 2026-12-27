using System.Text.Json.Nodes;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Wie viele KI-Häuser Tests und Messungen auf einer Karte aufstellen, wenn sie „alle Häuser der Karte“ meinen. Bis zum 17.11.2026 nannte die
/// Karte ihre KI-Häuser fest (Köln sieben, Greybox drei, Messstadt acht, Probestadt zwei); seitdem würfelt jede Partie ihre Gegner, und die
/// Karte nennt nur noch die Namen der Stadt („hausnamen“) – je früherem Haus einen. Damit Messreihen und Tests vergleichbar bleiben, zählen
/// sie weiter so viele Häuser: die festen einer älteren Karte, sonst die Namen der Stadt; ohne beides eines.
/// </summary>
static class Kartenhaeuser
{
    public static int Anzahl(string kartenText)
    {
        var start = JsonNode.Parse(kartenText)!["start"];
        if (start?["haeuser"] is JsonArray { Count: > 0 } haeuser) return haeuser.Count;
        return start?["hausnamen"] is JsonArray { Count: > 0 } namen ? namen.Count : 1;
    }
}

/// <summary>
/// Eine Instanz je Testklasse, auch im Parallellauf. Nur die Vorlagen für Partieaufbau und die Anzahl der KI-Häuser merken.
/// Der Partieaufbau erzeugt für jede Partie eine eigene Karte mit ihrer Startbelegung.
/// </summary>
sealed class TestStartkarten
{
    readonly Dictionary<string, (Stadtkarte Karte, int Rivalen)> _vorlagen = new(StringComparer.Ordinal);

    public (Simulation Sim, Stadtwirtschaft W) Partie(Wirtschaftsdaten daten, string? kennung, int startwert)
    {
        Stadtkarte? karte = null;
        NeuePartie neu;
        if (kennung is not null)
        {
            if (!_vorlagen.TryGetValue(kennung, out var vorlage))
            {
                var pfad = Datenpfad.Karte(kennung);
                var text = File.ReadAllText(pfad);
                var katalog = Gebaeudekatalog.AusDatei(Stadtkarte.KatalogZu(pfad));
                vorlage = (Stadtkarte.AusJson(text, katalog), Kartenhaeuser.Anzahl(text));
                _vorlagen.Add(kennung, vorlage);
            }
            karte = vorlage.Karte;
            neu = new NeuePartie(Rivalen: vorlage.Rivalen);
        }
        else neu = new NeuePartie();
        var (sim, _) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Zufallsstartwert = startwert, Siegbedingung = Siegbedingung.Endlos },
            daten, neu, karte: karte);
        sim.Tick(); // die Einwohner ziehen ein
        return (sim, sim.Wirtschaft!);
    }
}

/// <summary>
/// Die Karten des Spiels, wie sie bis zum 17.11.2026 waren: mit festen KI-Häusern im Abschnitt „start“ (Köln sieben, Greybox drei, Messstadt
/// acht, Probestadt zwei; die Abschnitte liegen unter Kartenvorlagen/). Für Tests, die bestimmte Häuser brauchen (feste Aufstellung
/// <c>Aufstellungsart.Vorgabe</c>, Haus Eisenbart mit seiner Grube …) – und zugleich der Beleg, dass eine ältere Karte weiter lädt und läuft.
/// Alles außer „start“ ist die heutige Karte.
/// </summary>
static class Altkarte
{
    static readonly object Schloss = new();
    static readonly Dictionary<string, string> Texte = new(StringComparer.Ordinal);

    /// <summary>Der Text der Karte mit den festen Häusern von früher.</summary>
    public static string Text(string kennung)
    {
        lock (Schloss)
        {
            if (Texte.TryGetValue(kennung, out var bekannt)) return bekannt;
            var text = Zusammensetzen(kennung);
            Texte.Add(kennung, text);
            return text;
        }
    }

    static string Vorlagen => Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft())))!, "tests", "Reichsgilde.Core.Tests", "Kartenvorlagen");

    /// <summary>
    /// Köln, wie es bis Datenversion 116 war (Stand von main am 27.12.2026, vor dem Heumarkt westlich der Rheingasse), mit den festen Häusern von früher: die Referenzkarte für
    /// Vergleiche, die es auf der neuen Karte so nicht mehr gibt.
    /// </summary>
    public static string KoelnBis116()
    {
        using var datei = File.OpenRead(Path.Combine(Vorlagen, "koeln-bis-datenversion-116.json.gz"));
        using var gzip = new System.IO.Compression.GZipStream(datei, System.IO.Compression.CompressionMode.Decompress);
        using var leser = new StreamReader(gzip);
        return Zusammensetzen("koeln", TestJson.MitLf(leser.ReadToEnd()));
    }

    static string Zusammensetzen(string kennung) => Zusammensetzen(kennung, TestJson.MitLf(File.ReadAllText(Datenpfad.Karte(kennung))));

    static string Zusammensetzen(string kennung, string neu)
    {
        var ordner = Vorlagen;
        var start = TestJson.MitLf(File.ReadAllText(Path.Combine(ordner, $"start-{kennung}.json")));
        var von = neu.IndexOf("\n \"start\": {", StringComparison.Ordinal) + 1;
        var bis = System.Text.RegularExpressions.Regex.Match(neu[(von + 5)..], "\n \"[a-z]").Index + von + 5 + 1;
        return neu[..von] + start + neu[bis..];
    }

    /// <summary>
    /// Die Karte als Datei (im Ausgabeordner der Tests, mit dem Katalog daneben wie im Spiel: altkarten/karten/ und altkarten/daten/) – für
    /// alles, was einen Pfad braucht.
    /// </summary>
    public static string Pfad(string kennung)
    {
        var wurzel = Path.Combine(AppContext.BaseDirectory, "altkarten");
        var pfad = Path.Combine(wurzel, "karten", kennung + ".json");
        lock (Schloss)
        {
            var text = Text(kennung);
            if (!File.Exists(pfad) || File.ReadAllText(pfad) != text)
            {
                Directory.CreateDirectory(Path.Combine(wurzel, "karten"));
                File.WriteAllText(pfad, text);
            }
            var katalog = Path.Combine(wurzel, "daten", "katalog.json");
            var echt = Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "katalog.json");
            if (!File.Exists(katalog) || File.ReadAllText(katalog) != File.ReadAllText(echt))
            {
                Directory.CreateDirectory(Path.Combine(wurzel, "daten"));
                File.Copy(echt, katalog, overwrite: true);
            }
        }
        return pfad;
    }
}
