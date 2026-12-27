using Reichsgilde.Core.Bauen;

/// <summary>
/// Eine Prüfkarte nur für Tests: ein Ringplatz mit drei Straßen, dazu alles, was Köln seit dem 27.12.2026 nicht mehr braucht, der Kern aber weiter kann (eigene Stellplätze, Schwenks,
/// Seitenstraßen, Höfe an der engen Straße). Die Kontrolltabellen und die Ringtafel sind für genau diese Straßen gerechnet. Der Heumarkt der Kölner Karte steht in <see cref="HeumarktLageTests"/>.
/// </summary>
static class Ringpruefkarte
{
    static readonly Lazy<string> _text = new(() => File.ReadAllText(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "..", "..", "tests", "Reichsgilde.Core.Tests", "Kartenvorlagen", "ringplatz-drei-strassen.json")));
    static readonly Lazy<Stadtkarte> _karte = new(Neu);

    internal static string Text => _text.Value;

    /// <summary>Gemeinsam, nur zum Lesen.</summary>
    internal static Stadtkarte Karte => _karte.Value;

    internal static Stadtkarte Neu() => Stadtkarte.AusJson(Text, Gebaeudekatalog.AusDatei(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "katalog.json")));
}
