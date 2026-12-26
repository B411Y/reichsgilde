using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;

namespace Reichsgilde.Core.Wirtschaft;

// ═════════════════════════════════════════════════════════════════════════════
//  Marktbuchungen: Wer darf am Marktplatz mit Ringfahrbahn wann fahren und halten?
//
//  Jede Fahrt, die am neuen Platz hält, über ihn führt oder ein Stück einer engen Straße benutzt, wird vor der Abfahrt ganz gebucht. Eine Buchung hält fest,
//  wann der Karren welches Stück enge Straße belegt (Marktfenster), welchen Halt er von wann bis wann hat und wie er durch den Ring fährt. Fünf Regeln
//  entscheiden, ob zwei Buchungen zusammenpassen (Marktbuchungen): Halt, Rangierbereich, Gegenverkehr, Hintereinander, Ring.
//
//  Buchungen werden nie neu gerechnet. Der Karren wartet auf seine Abfahrt, wo er steht – auf der Straße steht nie einer.
// ═════════════════════════════════════════════════════════════════════════════

/// <summary>Was gebucht ist: ein Halt am neuen Platz oder nur die Durchfahrt (hin zu einem Ziel, zurück vom Handelsort).</summary>
public enum Buchungsart { Halt, DurchfahrtHin, DurchfahrtZurueck }

/// <summary>Was ein Ort einer gebuchten Fahrt ist.</summary>
public enum Fahrzielart { Betrieb, Markt, Hafen }

/// <summary>Start oder Ziel einer Fahrt: ein Betrieb (sein Name), ein Markt (seine Kennung in der Karte) oder der Hafen.</summary>
public readonly record struct Fahrziel(Fahrzielart Art, string Name)
{
    public static Fahrziel Betrieb(Betrieb b) => new(Fahrzielart.Betrieb, b.Name);
    public static Fahrziel Markt(string kennung) => new(Fahrzielart.Markt, kennung);
    public static readonly Fahrziel Hafen = new(Fahrzielart.Hafen, "");
}

/// <summary>
/// Ein benutztes Stück einer engen Straße mit den Minuten, in denen es belegt ist. Alle Zeiten sind Spielminuten mit Nachkommastellen, Stellen sind Meter vor
/// der Platzkante.
/// </summary>
public sealed record Marktfenster
{
    /// <summary>Welche Straße (Nummer des Anschlusses in der Karte).</summary>
    public int Strasse { get; init; }

    /// <summary>+1 zum Platz hin, −1 vom Platz weg.</summary>
    public int Richtung { get; init; }

    /// <summary>Zwischen diesen beiden Stellen fährt er.</summary>
    public double StelleAussen { get; init; }
    public double StelleInnen { get; init; }

    /// <summary>Minute des Zugpunkts an der inneren Stelle (am Stellplatz Ankunft bzw. Abfahrt).</summary>
    public double Anker { get; init; }

    /// <summary>Minuten je Meter Straße auf diesem Stück.</summary>
    public double MinutenJeMeter { get; init; }

    /// <summary>Kommt oder fährt er am äußeren Ende der engen Straße (sonst mittendrin: Hof, Seitenstraße)?</summary>
    public bool VonAussen { get; init; }

    /// <summary>Gehört das Stück einem Handkarren zum oder vom Stellplatz?</summary>
    public bool Stellplatz { get; init; }

    /// <summary>Am Stellplatz: Minuten zwischen dem Halt und dem Beginn des Rangierbereichs (sonst 0).</summary>
    public double Versatz { get; init; }

    /// <summary>Minuten von der Nase bis zum Zugpunkt, vom Zugpunkt bis zum Heck und der Abstand dahinter (1,50 m).</summary>
    public double Nase { get; init; }
    public double Heck { get; init; }
    public double Folge { get; init; }

    /// <summary>So lange ist die enge Straße belegt.</summary>
    public double Von { get; init; }
    public double Bis { get; init; }

    /// <summary>So lange ist der Rangierbereich belegt (null: er kommt nicht hinein).</summary>
    public double? RangierVon { get; init; }
    public double? RangierBis { get; init; }

    /// <summary>Minute des Zugpunkts an einer Stelle.</summary>
    internal double Bei(double stelle) => Anker - Richtung * (Versatz + (stelle - StelleInnen) * MinutenJeMeter);

    internal Marktfenster Verschoben(double minuten) => this with
    {
        Anker = Anker + minuten, Von = Von + minuten, Bis = Bis + minuten, RangierVon = RangierVon + minuten, RangierBis = RangierBis + minuten,
    };

    /// <summary>„Getrennt“: das Ende des einen Fensters aufgerundet ≤ Anfang des anderen abgerundet.</summary>
    internal static bool Getrennt(double von1, double bis1, double von2, double bis2) =>
        Math.Ceiling(bis1 - 1e-6) <= Math.Floor(von2 + 1e-6) || Math.Ceiling(bis2 - 1e-6) <= Math.Floor(von1 + 1e-6);

    /// <summary>
    /// Regeln 2 bis 4 für zwei Fahrten in der engen Straße (die zweite um <paramref name="minuten"/> verschoben).
    /// </summary>
    internal static bool Vertragen(Marktfenster f, Marktfenster g, double minuten, Func<int, double> rangierbereich)
    {
        if (f.Strasse != g.Strasse) return true;
        var hand = f.Stellplatz || g.Stellplatz;
        // Rangierbereich: mit einem Handkarren zum oder vom Stellplatz getrennt, egal in welcher Richtung
        if (hand && f.RangierVon is { } rv && g.RangierVon is { } gv && !Getrennt(rv, f.RangierBis!.Value, gv + minuten, g.RangierBis!.Value + minuten)) return false;
        if (Getrennt(f.Von, f.Bis, g.Von + minuten, g.Bis + minuten)) return true;
        if (f.Richtung != g.Richtung) return false; // Gegenverkehr
        // Hintereinander: an beiden Enden des gemeinsamen Stücks
        var aussen = Math.Min(f.StelleAussen, g.StelleAussen);
        var innen = Math.Max(f.Stellplatz ? 0 : f.StelleInnen, g.Stellplatz ? 0 : g.StelleInnen);
        if (innen > aussen) return true; // kein gemeinsames Stück
        if (hand) innen = Math.Max(innen, rangierbereich(f.Strasse));
        innen = Math.Min(innen, aussen); // das gemeinsame Stück liegt ganz im Rangierbereich
        return Folgt(f, 0, g, minuten, aussen, innen) || Folgt(g, minuten, f, 0, aussen, innen);
    }

    /// <summary>Fährt <paramref name="hinten"/> an beiden Stellen mit Abstand hinter <paramref name="vorn"/>?</summary>
    private static bool Folgt(Marktfenster vorn, double mv, Marktfenster hinten, double mh, double aussen, double innen)
    {
        bool An(double stelle) => hinten.Bei(stelle) + mh - hinten.Nase >= vorn.Bei(stelle) + mv + vorn.Heck + vorn.Folge + 1 - 1e-6;
        return An(aussen) && An(innen);
    }
}

/// <summary>Eine gebuchte Fahrt eines Karrens (siehe Kopf der Datei).</summary>
public sealed class Marktbuchung
{
    /// <summary>Fortlaufend: höchste vorhandene + 1.</summary>
    public int Nummer { get; internal set; }
    public int Karrennummer { get; internal set; }
    public Buchungsart Art { get; internal init; }
    public Karrenklasse Klasse { get; internal init; }

    /// <summary>Wo die Fahrt beginnt.</summary>
    public Fahrziel Start { get; internal set; }

    /// <summary>Wohin er fährt: bei einem Halt ohne gebuchte Ausfahrt der neue Platz, sonst das nächste Ziel.</summary>
    public Fahrziel Ziel { get; internal set; }

    /// <summary>In dieser Minute wurde gefragt.</summary>
    public long Anfrage { get; internal init; }
    public long Abfahrt { get; internal init; }

    /// <summary>Ankunft am Halt bzw. (Durchfahrt) am Ziel.</summary>
    public long Ankunft { get; internal init; }

    /// <summary>Abfahrt vom Halt (null: Halt ohne Ende, bis der Spieler den Karren wegschickt; bei einer Durchfahrt immer null).</summary>
    public long? HaltBis { get; internal set; }

    /// <summary>Ankunft dort, wohin er vom Halt fährt (null wie <see cref="HaltBis"/>).</summary>
    public long? Daheim { get; internal set; }

    /// <summary>0 bis 3 lange Halte, ab 4 der Stellplatz je Anschluss (null: Durchfahrt).</summary>
    public int? Halt { get; internal init; }

    /// <summary>Anschluss, über den er kommt bzw. fährt (null: keiner bzw. noch nicht gebucht).</summary>
    public int? Von { get; internal init; }
    public int? Nach { get; internal set; }

    /// <summary>Ist er von seinem Start losgefahren?</summary>
    public bool Losgefahren { get; internal set; }

    /// <summary>Fuhr der Karren beim Buchen nach der Verwalterregel?</summary>
    public bool Automatisch { get; internal init; }

    /// <summary>Wartet er unterwegs vor dem geschlossenen Stadttor, von wann bis wann (null: nein).</summary>
    public long? TorVon { get; internal init; }
    public long? TorBis { get; internal init; }

    /// <summary>Wartet er auf der Heimfahrt an der offenen Klappbrücke, von wann bis wann.</summary>
    public long? BrueckeVon { get; internal set; }
    public long? BrueckeBis { get; internal set; }

    public IReadOnlyList<Marktfenster> Fenster { get; internal set; } = Array.Empty<Marktfenster>();

    /// <summary>So viele der <see cref="Fenster"/> gehören zur ersten Fahrt (bis zum Halt), der Rest zur Ausfahrt.</summary>
    internal int FensterHin { get; init; }

    /// <summary>Er ist am Ziel. Die Fenster bleiben belegt, bis das letzte zu Ende ist.</summary>
    internal bool Erledigt { get; set; }

    internal Karren? Karren { get; set; }

    /// <summary>Halt ohne gebuchte Ausfahrt?</summary>
    public bool OhneEnde => Halt is not null && HaltBis is null;

    /// <summary>Die Fahrten durch den Ring mit ihrer Minute (Ankunft am Halt, Abfahrt vom Halt, Platzkante hinein bei einer Durchfahrt).</summary>
    internal IReadOnlyList<(Ringbewegung Bewegung, double Minute)> Ringfahrten { get; set; } = Array.Empty<(Ringbewegung, double)>();

    /// <summary>
    /// Zählen die Fenster einer Durchfahrt vorwärts ab der Abfahrt (vom Handelsort heim, aus der Stadt aufs Land) statt rückwärts von der Ankunft? Bei einem Halt
    /// steht es fest: hin rückwärts von der Ankunft, vom Halt weg vorwärts von der Abfahrt.
    /// </summary>
    internal bool AbAbfahrt { get; init; }

    /// <summary>
    /// Gerechnete Minuten seit der Abfahrt an jedem Punkt der Fahrt zum Halt bzw. Ziel und der Fahrt vom Halt weg – so, wie sie beim Buchen galten. Belag und
    /// Jahreszeit können sich unterwegs ändern, die gebuchten Zeiten nicht. Danach richtet sich die Bahn, auch nach dem Laden.
    /// </summary>
    internal double[]? MinutenHin { get; init; }
    internal double[]? MinutenHeim { get; init; }

    /// <summary>
    /// Halteplatz und Hof des Betriebs, bei dem die Fahrt beginnt, wie beim Buchen (null: sie beginnt an einem Handelsort). Der Hinweg zu einem Halt folgt daraus,
    /// auch wenn dieser Betrieb verkauft wird, während der Karren am Halt steht.
    /// </summary>
    internal (Kartenort Anker, Kartenort Hof)? Starthof { get; set; }

    /// <summary>Gerechnete Bahn (nicht gespeichert, sie folgt ganz aus der Buchung).</summary>
    internal IReadOnlyList<Bahnpunkt>? Bahn { get; set; }

    /// <summary>Ihr erster Teil bis zum Halt bzw. Ziel; er bleibt gleich, wenn die Ausfahrt dazukommt.</summary>
    internal IReadOnlyList<Bahnpunkt>? BahnHin { get; set; }

    /// <summary>Ein Betrieb heißt seit dem Ausbau anders: Start und Ziel ziehen mit.</summary>
    internal void BetriebUmbenannt(string alt, string neu)
    {
        if (Start is { Art: Fahrzielart.Betrieb } s && s.Name == alt) Start = s with { Name = neu };
        if (Ziel is { Art: Fahrzielart.Betrieb } z && z.Name == alt) Ziel = z with { Name = neu };
    }

    internal Marktbuchung MitAusfahrt(Fahrziel ziel, long haltBis, long daheim, int nach, IReadOnlyList<Marktfenster> hinaus, (long Von, long Bis)? bruecke, double[] minuten) => new()
    {
        Nummer = Nummer, Karrennummer = Karrennummer, Art = Art, Klasse = Klasse, Start = Start, Ziel = ziel, Anfrage = Anfrage, Abfahrt = Abfahrt, Ankunft = Ankunft,
        HaltBis = haltBis, Daheim = daheim, Halt = Halt, Von = Von, Nach = nach, Losgefahren = Losgefahren, Automatisch = Automatisch, TorVon = TorVon, TorBis = TorBis,
        BrueckeVon = bruecke?.Von, BrueckeBis = bruecke?.Bis, FensterHin = FensterHin, Fenster = Fenster.Take(FensterHin).Concat(hinaus).ToList(), Karren = Karren, BahnHin = BahnHin,
        AbAbfahrt = AbAbfahrt, MinutenHin = MinutenHin, MinutenHeim = minuten, Starthof = Starthof,
    };

    /// <summary>Bis zu dieser Minute belegt sie noch etwas (null: ohne Ende).</summary>
    internal double? BelegtBis => OhneEnde ? null : Math.Max(Math.Max(HaltBis ?? Ankunft, Daheim ?? Ankunft), Fenster.Count == 0 ? 0 : Fenster.Max(f => Math.Max(f.Bis, f.RangierBis ?? 0)));
}

/// <summary>
/// Ein Punkt der gebuchten Fahrt für die Darstellung (<see cref="Stadtwirtschaft.Karrenbahn"/>): der Zugpunkt, sein Blick (0 Norden, 90 Osten) und die Spielminute
/// mit Nachkommastellen.
/// </summary>
/// <param name="Fest">Fertiger Punkt der Bahn (enge Straße, Ring, Halt): nicht versetzen, nicht runden. Sonst ein Eckpunkt auf der Straßenmitte wie im <c>Karrenverlauf</c>.</param>
public readonly record struct Bahnpunkt(double X, double Z, double Blick, double Minute, bool Rueckwaerts, bool Fest);
