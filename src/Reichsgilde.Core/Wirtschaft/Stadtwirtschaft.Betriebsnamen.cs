using Reichsgilde.Core.Bauen;

namespace Reichsgilde.Core.Wirtschaft;

/// <summary>Ein früherer Name eines Betriebs und wie er heute heißt.</summary>
public sealed record FruehererName(string Alt, string Neu);

/// <summary>
/// Der Name eines Betriebs wächst beim Ausbau mit (Nutzer, 23.12.2026): „Gießerei an der Ostgasse“ → „Schmiede an der Ostgasse“ →
/// „Goldschmiede an der Ostgasse“, bei allen Berufen und Häusern gleich.
///
///   • Nur die Betriebsart am Anfang wechselt; Lage, Hausname und Zusatz („… II“) bleiben. Beginnt der Name nicht mit einer Betriebsart des
///     Berufs (ein eigener Name), bleibt er ganz.
///   • Der Name ist zugleich der Schlüssel (Befehle, Spielstand, Kassen- und Gästebücher). Beim Umbenennen ziehen darum alle Verzeichnisse mit
///     (<see cref="BetriebUmbenennen"/>).
///   • Geschriebenes behält den damaligen Namen (Meldungen, Chronik, Vorfälle, Spuren vor Gericht). Damit es seinen Betrieb weiter findet, merkt
///     sich die Stadt die früheren Namen: <see cref="AktuellerName"/>, <see cref="BetriebMitName"/>, <see cref="NamenVon"/>. Ein früherer Name
///     bleibt vergeben, ein Neubau bekommt ihn nicht (sonst zeigte alte Post auf das falsche Haus).
/// </summary>
public sealed partial class Stadtwirtschaft
{
    /// <summary>Frühere Namen in der Reihenfolge der Umbenennungen; <see cref="FruehererName.Neu"/> ist immer der heutige Name.</summary>
    private readonly List<FruehererName> _fruehereNamen = new();

    /// <summary>Frühere Namen umbenannter Betriebe, die ältesten zuerst.</summary>
    public IReadOnlyList<FruehererName> FruehereNamen => _fruehereNamen;

    /// <summary>
    /// Ein Betrieb heißt seit dem Ausbau anders (Betrieb, alter Name) – für die Darstellung (Schild, Auswahl). Der neue Name gilt schon.
    /// </summary>
    public event Action<Betrieb, string>? BetriebUmbenannt;

    /// <summary>War das einmal der Name eines Betriebs, der heute anders heißt?</summary>
    public bool IstFruehererName(string name) => _fruehereNamen.Any(f => f.Alt == name);

    /// <summary>Wie der Betrieb mit diesem (vielleicht früheren) Namen heute heißt; unbekannte Namen kommen unverändert zurück.</summary>
    public string AktuellerName(string name) => _fruehereNamen.FirstOrDefault(f => f.Alt == name)?.Neu ?? name;

    /// <summary>Der erste Name dieses Betriebs, vor allen Ausbauten – für alles, was fest aus dem Namen gewürfelt ist (Fuhrmann, Steckbrief).</summary>
    public string UrsprungsName(string name)
    {
        var heute = AktuellerName(name);
        return _fruehereNamen.FirstOrDefault(f => f.Neu == heute)?.Alt ?? name;
    }

    /// <summary>Der Betrieb mit diesem heutigen oder früheren Namen (null: gibt es nicht oder er gehört gerade niemandem).</summary>
    public Betrieb? BetriebMitName(string? name)
    {
        if (name is null) return null;
        var heute = AktuellerName(name);
        return _betriebe.FirstOrDefault(b => b.Name == heute);
    }

    /// <summary>Alle Namen, unter denen dieser Betrieb in alten Aufzeichnungen steht: der heutige und die früheren.</summary>
    public IEnumerable<string> NamenVon(Betrieb b) => _fruehereNamen.Where(f => f.Neu == b.Name).Select(f => f.Alt).Prepend(b.Name);

    /// <summary>
    /// Wie dieser Betrieb als <paramref name="neu"/> heißen wird: die Betriebsart am Anfang getauscht, sonst gleich; ist der Name schon vergeben, mit
    /// der nächsten römischen Zahl wie beim Neubau. Ein eigener Name (ohne Betriebsart des Berufs am Anfang) bleibt.
    /// </summary>
    public string NameNachAusbau(Betrieb betrieb, Betriebsart neu)
    {
        var alt = betrieb.Name;
        var ziel = Daten.Art(neu);
        // Auch die Arten niedrigerer Stufen: In alten Spielständen heißt eine Schmiede noch „Gießerei …“ – der nächste Ausbau holt es nach.
        var vorsatz = Daten.Betriebsarten.Values
            .Where(a => a.InDerStadt && a.Beruf == ziel.Beruf && a.Stufe <= ziel.Stufe && (alt == a.Name || alt.StartsWith(a.Name + " ", StringComparison.Ordinal)))
            .Select(a => a.Name).OrderByDescending(n => n.Length).ThenBy(n => n, StringComparer.Ordinal).FirstOrDefault();
        if (vorsatz is null) return alt;
        var name = ziel.Name + alt[vorsatz.Length..];
        if (name == alt || !Bauen.NameVergeben(name, alt)) return name;
        return Bauen.MitZusatz(Bauwesen.OhneZusatz(name), alt);
    }

    /// <summary>Gibt dem Betrieb einen neuen Namen und zieht alles nach, was ihn beim Namen führt. Der alte Name bleibt als früherer bekannt.</summary>
    private void BetriebUmbenennen(Betrieb betrieb, string neu)
    {
        var alt = betrieb.Name;
        if (alt == neu) return;
        for (var i = 0; i < _fruehereNamen.Count; i++)
            if (_fruehereNamen[i].Neu == alt) _fruehereNamen[i] = _fruehereNamen[i] with { Neu = neu };
        _fruehereNamen.Add(new FruehererName(alt, neu));
        betrieb.NameSetzen(neu);

        Bauen.BetriebUmbenannt(alt, neu);
        Wegebau.BetriebUmbenannt(alt, neu);
        Bank.BetriebUmbenannt(alt, neu);
        Gastwirtschaft.BetriebUmbenannt(alt, neu);
        Kirchenwesen.BetriebUmbenannt(alt, neu);
        Gauner.BetriebUmbenannt(alt, neu);
        Diebe.BetriebUmbenannt(alt, neu);
        Blitz.BetriebUmbenannt(alt, neu);
        Schiffahrt.BetriebUmbenannt(alt, neu);
        Einwohnerschaft.BetriebUmbenannt(alt, neu);
        foreach (var karren in _betriebe.SelectMany(b => b.Karren)) karren.BetriebUmbenannt(alt, neu);
        foreach (var rivale in _rivalen) rivale.BetriebUmbenannt(alt, neu);
        Zuhoerer.Rufen(BetriebUmbenannt, betrieb, alt);
    }

    /// <summary>
    /// Ein Befehl mit einem früheren Namen gilt dem Betrieb von heute: Er kann vor dem Ausbau gegeben und erst danach ausgeführt worden sein
    /// (Zugtakt des Mehrspielers, eine offene Tafel).
    /// </summary>
    private Befehl MitAktuellemNamen(Befehl befehl)
    {
        if (_fruehereNamen.Count == 0) return befehl;
        string? Heute(string? name) => name is null ? null : AktuellerName(name);
        return befehl switch
        {
            KarrenLosschicken k => k with { Betrieb = AktuellerName(k.Betrieb), ZielBetrieb = Heute(k.ZielBetrieb) },
            BetriebsBefehl b => b with { Betrieb = AktuellerName(b.Betrieb) },
            Beauftragen b => b with { Betrieb = Heute(b.Betrieb) },
            Einbrechen e => e with { Betrieb = AktuellerName(e.Betrieb) },
            SchiffsauftragErteilen s => s with { Betrieb = Heute(s.Betrieb) },
            AblassKaufen a => a with { Kirche = AktuellerName(a.Kirche) },
            LiegenschaftErwerben l => l with { Name = AktuellerName(l.Name) },
            Entwickler.EntwicklerBlitz b => b with { Gebaeude = Heute(b.Gebaeude) },
            _ => befehl,
        };
    }

    /// <summary>Für die Verzeichnisse nach Betriebsnamen: Der Eintrag des alten Namens steht danach unter dem neuen.</summary>
    internal static void Umschluesseln<T>(IDictionary<string, T> verzeichnis, string alt, string neu)
    {
        if (!verzeichnis.TryGetValue(alt, out var wert)) return;
        verzeichnis.Remove(alt);
        verzeichnis[neu] = wert;
    }

    /// <summary>Wie <see cref="Umschluesseln{T}(IDictionary{string, T}, string, string)"/> für eine Menge.</summary>
    internal static void Umschluesseln(ISet<string> menge, string alt, string neu)
    {
        if (menge.Remove(alt)) menge.Add(neu);
    }
}
