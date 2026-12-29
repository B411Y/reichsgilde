namespace Reichsgilde.Core.Bauen;

// ═════════════════════════════════════════════════════════════════════════════
//  Gerechnete Formen einer Karte, von allen ihren Partiekarten geteilt (23.12.2026, Testzeit und schnellerer Partiestart)
//
//  Jede Partie bekommt eine eigene Kopie der Karte (Stadtkarte.MitBelegung: andere Startbelegung, andere Betriebsnamen). Das Bett der Wege, der
//  Wasserplan und das Karrennetz hängen aber nur an der Geometrie – Wege, Mauern, Gewässer, Höhen, Übergänge, Häfen und Marktplätze –, und die ist
//  in jeder Kopie dieselbe. Darum rechnet sie die erste Partie, und die nächsten auf derselben Karte lesen sie hier. Nicht dazu gehört, was an der
//  einzelnen Partie hängt: Die Einebnung unter gebauten Häusern bleibt in der Gelaendeform jeder Partiekarte.
//
//  • Die Werte sind Bit für Bit dieselben wie neu gerechnet (KartenformenTests); gemerkt wird nur, nichts anders gerechnet.
//  • Ein Stand gilt nur für genau die Geometrie, mit der er gerechnet wurde (Formenstand: dieselben Objekte in derselben Reihenfolge und derselbe Stand
//    des Höhenrasters). Kommt ein Weg dazu oder fällt einer weg, beginnt das Fach leer.
//  • Kein statischer Speicher: Das Fach hängt an der Karte und verschwindet mit ihr. Es steht nicht im Spielstand.
//  • Gesperrt: Der parallele Testlauf teilt Karten zwischen Fäden. Was hier liegt, ändert danach niemand (das Karrennetz merkt sich Fahrten hinter
//    seiner eigenen Sperre).
// ═════════════════════════════════════════════════════════════════════════════

/// <summary>
/// Woran die gerechneten Formen einer Karte hängen: die Objekte ihrer Geometrie (nach dem Laden unveränderlich, nur die Listen könnten sich ändern).
/// </summary>
internal sealed class Formenstand
{
    private readonly object?[] _objekte;

    private Formenstand(object?[] objekte) => _objekte = objekte;

    public static Formenstand Von(Stadtkarte k)
    {
        var teile = new List<object?>();
        void Liste(IEnumerable<object> objekte)
        {
            teile.Add(null); // Trennung der Listen
            teile.AddRange(objekte);
        }
        Liste(k.Wege);
        Liste(k.Mauern);
        Liste(k.Wasser);
        Liste(k.Uebergaenge);
        teile.Add(null);
        // Gebäude zählen nur als Hafen (Kaimauer) und Marktplatz (Kreuzung); die Partiekarte kopiert manche (anderer Betriebsname), darum ihre Werte
        foreach (var g in k.Gebaeude)
            if (g.Baustein is { AmUfer: true } || Stadtkarte.IstMarkt(g.Katalog))
                teile.AddRange(new object?[] { g.Punkt, g.Baustein, g.Katalog, g.Name, g.Drehung, g.Massstab, g.Anschluesse });
        teile.Add(null);
        teile.Add(k.Hoehen);
        teile.Add(k.Hoehen?.Stand);
        return new Formenstand(teile.ToArray());
    }

    public bool GleichWie(Formenstand o)
    {
        if (_objekte.Length != o._objekte.Length) return false;
        for (var i = 0; i < _objekte.Length; i++)
        {
            var (a, b) = (_objekte[i], o._objekte[i]);
            // Zahlen und Texte nach ihrem Wert, alles andere muss dasselbe Objekt sein
            if (!ReferenceEquals(a, b) && !(a is ValueType or string && a.Equals(b))) return false;
        }
        return true;
    }
}

/// <summary>Das Fach mit den gerechneten Formen einer Karte und ihrer Partiekarten (siehe Kopf der Datei).</summary>
internal sealed class Kartenformen
{
    private readonly object _sperre = new();
    private Formenstand? _stand;
    private Hoehenraster? _wegbett;

    /// <summary>Je Klappbrücke (Gewässer) ein Plan, je Klappbrücke und Art des Netzes ein Netz – nur nachgeschlagen.</summary>
    private readonly Dictionary<string, (List<Wasserquerung>, List<Wegsperre>, List<Faehrverbindung>)> _plaene = new(StringComparer.Ordinal);
    private readonly Dictionary<(string Klappbruecke, bool Marktlinien, bool AlleWege), Karrennetz> _netze = new();

    /// <summary>Das Bett der Wege, Mauern und Gewässer – null: noch nicht gerechnet, oder die Karte hat sich seit <paramref name="angelegt"/> geändert.</summary>
    public Hoehenraster? Wegbett(Stadtkarte karte, Formenstand angelegt)
    {
        lock (_sperre) return Gilt(karte, angelegt) ? _wegbett : null;
    }

    public void WegbettAblegen(Stadtkarte karte, Formenstand angelegt, Hoehenraster bett)
    {
        lock (_sperre)
            if (Gilt(karte, angelegt)) _wegbett ??= bett.Kopie(); // eine Kopie: Das eigene Bett rechnet nach jedem Bau in Teilen neu
    }

    public (List<Wasserquerung>, List<Wegsperre>, List<Faehrverbindung>)? Plan(Stadtkarte karte, Formenstand angelegt, string? klappbruecke)
    {
        lock (_sperre) return Gilt(karte, angelegt) && _plaene.TryGetValue(klappbruecke ?? "", out var p) ? p : null;
    }

    public void PlanAblegen(Stadtkarte karte, Formenstand angelegt, string? klappbruecke, (List<Wasserquerung>, List<Wegsperre>, List<Faehrverbindung>) plan)
    {
        lock (_sperre)
            if (Gilt(karte, angelegt)) _plaene.TryAdd(klappbruecke ?? "", plan);
    }

    /// <summary>Das Karrennetz der Karte (<see cref="Karrennetz.Von"/>): gemerkt oder jetzt gerechnet.</summary>
    public Karrennetz Netz(Stadtkarte karte, Formenstand angelegt, bool marktlinien, bool alleWege)
    {
        var schluessel = (karte.Klappbruecke ?? "", marktlinien, alleWege);
        lock (_sperre)
        {
            if (Gilt(karte, angelegt) && _netze.TryGetValue(schluessel, out var bekannt)) return bekannt;
            var netz = Karrennetz.Von(karte, marktlinien, alleWege);
            if (Gilt(karte, angelegt)) _netze[schluessel] = netz;
            return netz;
        }
    }

    /// <summary>
    /// Ist die Geometrie der Karte noch die, mit der ihre Formen angelegt wurden? Gehört das Fach dann noch einer anderen Geometrie, wird es geleert.
    /// </summary>
    private bool Gilt(Stadtkarte karte, Formenstand angelegt)
    {
        if (!Formenstand.Von(karte).GleichWie(angelegt)) return false;
        if (_stand is null || !_stand.GleichWie(angelegt))
        {
            (_stand, _wegbett) = (angelegt, null);
            _plaene.Clear();
            _netze.Clear();
        }
        return true;
    }
}
