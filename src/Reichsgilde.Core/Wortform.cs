namespace Reichsgilde.Core;

/// <summary>
/// Deutsche Wortformen für Sätze aus Namen der Karte und der Daten: „Hohe Straße“ → „an der Hohen Straße“, „Regale kosten“. Alles nach festen
/// Endungen und Zeichenwerten, also auf jedem Rechner gleich – die Namen neuer Werkstätten stehen im Spielstand. Ein neuer Name, den die Listen
/// nicht kennen, fällt in den <c>WortformTests</c> auf (alle Straßen und Plätze der Karten, alle Einrichtungen).
/// </summary>
public static class Wortform
{
    /// <summary>Endungen männlicher und sächlicher Straßennamen („am …“); alles andere gilt als weiblich („an der …“).</summary>
    private static readonly string[] Am =
    {
        "markt", "platz", "weg", "pfad", "steig", "wall", "graben", "ring", "damm", "hof", "steg", "berg", "kai", "tor", "ufer", "feld", "bach", "hang", "wald", "forst",
        "stein", "büchel", "gässchen", "gäßchen", "garten", "winkel",
    };

    /// <summary>Weibliche Straßenwörter auf „-e“: „Gasse Weinmarkt“ beginnt mit einem Hauptwort, nicht mit einem Eigenschaftswort wie „Hohe Straße“.</summary>
    private static readonly string[] Weiblich = { "gasse", "straße", "strasse", "brücke", "pforte", "mühle", "allee", "zeile", "reihe", "weide", "wiese", "halde", "fähre", "treppe" };

    /// <summary>
    /// Eigenschaftswörter auf „-er“ („Alter Markt“). Nur diese werden gebeugt: Namen von Orten enden ebenso und bleiben („Mülheimer Weg“).
    /// </summary>
    private static readonly HashSet<string> Maennlich = new(StringComparer.Ordinal)
    {
        "Alter", "Neuer", "Hoher", "Tiefer", "Breiter", "Schmaler", "Enger", "Langer", "Kurzer", "Großer", "Kleiner", "Krummer", "Gerader", "Steiler", "Oberer", "Unterer",
        "Mittlerer", "Vorderer", "Hinterer", "Innerer", "Äußerer", "Linker", "Rechter", "Grüner", "Roter", "Weißer", "Schwarzer", "Blauer", "Goldener", "Steinerner",
        "Heiliger", "Fauler", "Stiller", "Dunkler", "Schöner", "Kalter", "Warmer", "Trockener", "Nasser",
    };

    /// <summary>Mit diesen Wörtern beginnt ein Name, der selbst schon sagt, wo es ist („Unter Fettenhennen“).</summary>
    private static readonly HashSet<string> Verhaeltniswoerter = new(StringComparer.Ordinal)
    {
        "Am", "An", "Auf", "Im", "In", "Bei", "Beim", "Unter", "Über", "Ober", "Vor", "Hinter", "Neben", "Zwischen", "Zum", "Zur", "Vorm",
    };

    /// <summary>
    /// Wo etwas an dieser Straße oder diesem Platz liegt: „Ostgasse“ → „an der Ostgasse“, „Hohe Straße“ → „an der Hohen Straße“, „Alter Markt“ →
    /// „am Alten Markt“, „Feldweg Ost-Nord“ → „am Feldweg Ost-Nord“, „Unter Fettenhennen“ bleibt.
    /// </summary>
    public static string AnDerStrasse(string name)
    {
        var worte = name.Split(' ');
        if (Verhaeltniswoerter.Contains(worte[0])) return name;
        var haupt = 0; // das Hauptwort, nach dem sich „am“ oder „an der“ richtet: das erste, das kein Eigenschaftswort und kein Ortsname davor ist
        for (; haupt + 1 < worte.Length && worte[haupt + 1] is { Length: > 0 } naechstes && char.IsUpper(naechstes[0]) && !IstHauptwort(worte[haupt]); haupt++)
        {
            var wort = worte[haupt];
            if (wort.EndsWith('e')) worte[haupt] = wort + "n"; // Hohe → Hohen
            else if (wort.EndsWith("es", StringComparison.Ordinal) || Maennlich.Contains(wort)) worte[haupt] = wort[..^1] + "n"; // Neues, Alter → Neuen, Alten
            else if (!wort.EndsWith("er", StringComparison.Ordinal)) break; // „Leinpfad Nord“ steht in keiner Liste: selbst das Hauptwort
        }
        return (Endet(worte[haupt], Am) ? "am " : "an der ") + string.Join(' ', worte);
    }

    private static bool IstHauptwort(string wort) => Endet(wort, Am) || Endet(wort, Weiblich);

    private static bool Endet(string wort, string[] endungen)
    {
        var klein = wort.ToLowerInvariant();
        return endungen.Any(e => klein.EndsWith(e, StringComparison.Ordinal));
    }

    /// <summary>Namen in der Mehrzahl, nach ihrem Ende: Regale, Kräuterregale, Hellebarden …</summary>
    private static readonly string[] Mehrzahlenden =
    {
        "regale", "schürzen", "handschuhe", "flakons", "kiele", "dietriche", "hellebarden", "armbrüste", "hunde", "hemden", "bretter", "bücher", "eiserne riegel",
    };

    /// <summary>Steht dieser Name eines Einrichtungsstücks in der Mehrzahl („Regale“, „Leimofen und Zwingen“)?</summary>
    public static bool IstMehrzahl(string name) => name.Contains(" und ", StringComparison.Ordinal) || Endet(name, Mehrzahlenden);

    /// <summary>„Regale kosten“, „Löschfass kostet“.</summary>
    public static string Kostet(string name) => name + (IstMehrzahl(name) ? " kosten" : " kostet");
}
