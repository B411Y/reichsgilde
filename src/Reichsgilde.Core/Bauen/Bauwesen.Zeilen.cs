using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde.Core.Bauen;

/// <summary>Was auf einem Stück einer Parzelle steht, solange kein Grundstück darauf liegt.</summary>
public enum Zeilenzustand
{
    /// <summary>Bauland: am Partiebeginn frei (bleibt frei) oder eine Lücke nach Abriss (wird nach ihrer Frist wieder Kulisse).</summary>
    Frei,

    /// <summary>Ein Kulissenhaus ohne Bewohner, die das Spiel kennt.</summary>
    Kulisse,

    /// <summary>Das Haus eines Einwohnerhaushalts (die Einwohner setzen es, Häuserzeilen PR 3).</summary>
    Einwohnerhaus,
}

/// <summary>Ein Stück einer Parzelle, auf dem ein Grundstück steht (Meter ab der vorderen linken Ecke der Parzelle entlang der Straße).</summary>
public sealed record Parzellenstueck(string Parzelle, double Von, double Bis)
{
    public double Breite => Bis - Von;
}

/// <summary>
/// Ein Platz in einer Häuserzeile: ein Stück einer <see cref="Bauen.Parzelle"/> (am Partiebeginn die ganze), auf dem eine Kulisse oder ein
/// Einwohnerhaus steht oder das frei ist. Wo ein Grundstück (Haus eines Spielers oder KI-Hauses) steht, gibt es keinen Platz – das Grundstück
/// nennt die Stücke in <see cref="Grundstueck.Parzellen"/>.
/// </summary>
public sealed class Zeilenplatz
{
    internal Zeilenplatz(int nummer, Parzelle parzelle, double von, double bis, Zeilenzustand zustand, long? freiBis)
    {
        Nummer = nummer;
        Parzelle = parzelle;
        Von = von;
        Bis = bis;
        Zustand = zustand;
        FreiBis = freiBis;
    }

    /// <summary>Feste Nummer (über Speichern und Laden gleich; der Rest einer angeschnittenen Kulisse behält sie).</summary>
    public int Nummer { get; }

    public Parzelle Parzelle { get; }

    /// <summary>Von hier (Meter ab der vorderen linken Ecke der Parzelle entlang der Straße) …</summary>
    public double Von { get; }

    /// <summary>… bis hier.</summary>
    public double Bis { get; }

    public double Breite => Bis - Von;

    public Zeilenzustand Zustand { get; internal set; }

    /// <summary>Lücke: ab dieser Spielminute steht hier wieder eine Kulisse (null: keine Lücke – Bauland vom Partiebeginn oder bebaut).</summary>
    public long? FreiBis { get; internal set; }

    /// <summary>Die Fläche des Stücks (Tiefe der Parzelle).</summary>
    public Rechteck Rechteck => new(Parzelle.Ax + Parzelle.Rx * Von, Parzelle.Az + Parzelle.Rz * Von, Parzelle.Rx, Parzelle.Rz, Parzelle.Tx, Parzelle.Tz,
        Breite, Parzelle.Tiefe);

    /// <summary>Wo das Haus steht (Mitte, Breite, Tiefe, Drehung).</summary>
    public Hausflaeche Flaeche => Rechteck.Flaeche;
}

/// <summary>Ein Stück eines Platzes, das ein Neubau überdeckt (in Metern der Parzelle).</summary>
public sealed record Ueberdeckung(Zeilenplatz Platz, double Von, double Bis)
{
    public double Breite => Bis - Von;
}

/// <summary>
/// Häuserzeilen (Plan 3 vom 21.11.2026, PR 2): die Belegung der Parzellen an den Straßenfronten in der Partie.
///
///   • Am Partiebeginn steht auf jeder Parzelle eine Kulisse, außer den 30 % Bauland (<see cref="Parzelle.StartFrei"/>). Jedes Grundstück (Haus
///     eines Spielers oder KI-Hauses) nimmt die Stücke, die es überdeckt (am Start kostenlos).
///   • <b>Wer zuerst kommt, mahlt zuerst</b> (Nutzer): Grundstücke werden nie überbaut. Kulissen und Einwohnerhäuser weichen einem Neubau gegen
///     Abriss-Geld (<see cref="ZeilenAbrissDaten"/>, je angefangene 4 m überdeckter Breite, mal Lagefaktor) – reicht das Geld nicht, wird
///     nicht gebaut. Vom Rest einer angeschnittenen Parzelle bleibt ab 3 m eine schmalere Kulisse stehen; ein schmalerer Rest fällt dem Neubau zu.
///   • Wird ein Grundstück abgerissen (nach dem Umzug, Abriss eines Leerstands), werden seine Stücke Lücken; nach 2 bis 4 Spieljahren (Wurf aus
///     der Zufallsquelle) steht dort wieder eine Kulisse.
///   • An der Front gebaut (<see cref="BauBefehl.Front"/>) beginnt das Gebäude in einer Parzelle, steht in ihrer Richtung (auch schräg), die
///     Fassade bündig mit der Zeile; der Vorplatz (ein Rasterfeld) liegt vor der Vorderlinie.
///
/// Ohne Abschnitt „zeilen“ in den Daten gibt es das alles nicht (gebaut wird wie vorher). Im Spielstand stehen nur die geänderten Parzellen.
/// </summary>
public sealed partial class Bauwesen
{
    private List<Zeilenplatz>? _plaetze;
    private (Stadtkarte Karte, Stadtfronten Fronten, Dictionary<string, (int Abschnitt, int Index, int Lauf)> Index)? _zeilenFronten;
    private readonly HashSet<string> _geaendert = new(StringComparer.Ordinal); // nur nachgeschlagen; gespeichert in der Reihenfolge der Fronten
    private int _naechsterPlatz = 1;
    private long? _naechsteFrist;

    /// <summary>Die Daten der Häuserzeilen – null, wenn das Bauwesen aus ist oder die Daten keinen Abschnitt „zeilen“ haben.</summary>
    public ZeilenDaten? Zeilendaten => IstAktiv ? _w.Daten.Zeilen : null;

    /// <summary>Gibt es Häuserzeilen (Bauwesen an und Abschnitt „zeilen“)?</summary>
    public bool ZeilenAktiv => Zeilendaten is not null;

    /// <summary>Die Straßenfronten, nach denen die Zeilen stehen (mit den Vorgaben der Daten) – null ohne Zeilen.</summary>
    public Stadtfronten? ZeilenFronten => FrontIndex()?.Fronten;

    /// <summary>Alle Plätze der Häuserzeilen in der Reihenfolge der Fronten (Parzelle für Parzelle, entlang der Straße) – leer ohne Zeilen.</summary>
    public IReadOnlyList<Zeilenplatz> Zeilenplaetze => Plaetze() ?? (IReadOnlyList<Zeilenplatz>)Array.Empty<Zeilenplatz>();

    /// <summary>Der Platz mit dieser Nummer (null: keiner – überbaut oder unbekannt).</summary>
    public Zeilenplatz? Zeilenplatz(int nummer) => Zeilenplaetze.FirstOrDefault(p => p.Nummer == nummer);

    private (Stadtkarte Karte, Fuellhausplan Plan, Dictionary<string, Rechteck> Flaechen)? _fuell;

    /// <summary>
    /// Startorte (Spieler und KI am Partiebeginn) dürfen Füllhaus-Parzellen nehmen (<see cref="FuellhausVerboten"/> schweigt). Je Faden: Die Darstellung
    /// fragt Bauorte auch neben der Simulation ab (siehe <c>_platzsucheSperre</c>); gesetzt und zurückgesetzt wird nur in <see cref="Startortrechnung"/>.
    /// </summary>
    [ThreadStatic] private static bool _startOhneFuellhaeuser;

    /// <summary>
    /// Die Füllhäuser der Zeilen, wie sie die Karte bestimmt (<see cref="Bauen.Fuellhausplan"/>, Nutzer 05.12.2026) – mit den Parzellen, die am
    /// Partiebeginn ein Startort nahm. Gesperrt sind nur die unberührten (<see cref="IstFuellhaus(string)"/>, <see cref="FuellhaeuserJetzt"/>). Leer ohne Zeilen.
    /// </summary>
    public Fuellhausplan Fuellhaeuser => Fuell()?.Plan ?? Fuellhausplan.Leer;

    /// <summary>
    /// Ist diese Parzelle ein Füllhaus der Kulisse (nicht bewohnbar, nicht zu kaufen, nicht zu überbauen)? Im Plan der Karte und seit dem Partiebeginn
    /// unberührt – eine Parzelle, die ein Startort nahm (oder auf der in einem Spielstand von vor den Füllhäusern schon jemand wohnte), ist keines.
    /// </summary>
    public bool IstFuellhaus(string parzelle) => Fuell() is { } f && f.Plan.Ist(parzelle) && !_geaendert.Contains(parzelle);

    /// <summary>Steht auf diesem Platz ein Füllhaus (<see cref="IstFuellhaus(string)"/>)?</summary>
    public bool IstFuellhaus(Zeilenplatz platz) => IstFuellhaus(platz.Parzelle.Kennung);

    /// <summary>
    /// Die Füllhäuser jetzt (für die Darstellung und Tests): die unberührten Parzellen, die L-Eckhäuser nur, wenn ihre drei Parzellen unberührt sind und
    /// kein Grundstück in ihrer Fläche steht (ein Startort kann hinter der Ecke liegen).
    /// </summary>
    public Fuellhausplan FuellhaeuserJetzt() =>
        Fuellhaeuser.Nur(k => !_geaendert.Contains(k), e => !_grundstuecke.Any(g => g.Art != Grundstuecksart.Bauplatz && RechteckVon(g).Ueberlappt(e.Rechteck)));

    private (Stadtkarte Karte, Fuellhausplan Plan, Dictionary<string, Rechteck> Flaechen)? Fuell()
    {
        if (FrontIndex() is not { } fi) return null;
        if (_fuell is { } f && ReferenceEquals(f.Karte, fi.Karte)) return f;
        var plan = Fuellhausplan.Planen(fi.Fronten, fi.Karte, Zeilendaten!.Vorgaben());
        var flaechen = new Dictionary<string, Rechteck>(StringComparer.Ordinal); // nur nachgeschlagen
        foreach (var kennung in plan.Parzellen)
        {
            var s = fi.Index[kennung];
            var p = fi.Fronten.Abschnitte[s.Abschnitt].Parzellen[s.Index];
            flaechen[kennung] = new Rechteck(p.Ax, p.Az, p.Rx, p.Rz, p.Tx, p.Tz, p.Breite, p.Tiefe);
        }
        _fuell = (fi.Karte, plan, flaechen);
        return _fuell;
    }

    /// <summary>Überdeckt diese Fläche ein Füllhaus (Parzelle oder L-Eckhaus)? Dann wird dort nicht gebaut (Teil von <see cref="PlatzVerboten(BauBefehl)"/>).</summary>
    private string? FuellhausVerboten(Rechteck r)
    {
        if (_startOhneFuellhaeuser || Fuell() is not { } f || f.Plan.Parzellen.Count == 0) return null;
        const string text = "Hier steht ein Haus der Stadt, das nicht zu kaufen ist.";
        var (x0, z0, x1, z1) = r.Rahmen();
        bool Trifft(Rechteck fr)
        {
            var (fx0, fz0, fx1, fz1) = fr.Rahmen();
            return fx0 < x1 && fx1 > x0 && fz0 < z1 && fz1 > z0 && r.Ueberlappt(fr);
        }
        foreach (var k in f.Plan.Parzellen)
            if (!_geaendert.Contains(k) && Trifft(f.Flaechen[k])) return text;
        foreach (var e in f.Plan.Eckhaeuser)
            if (!_geaendert.Contains(e.Ecke) && !_geaendert.Contains(e.Nachbar1) && !_geaendert.Contains(e.Nachbar2) && Trifft(e.Rechteck)) return text;
        return null;
    }

    /// <summary>Ein Einwohnerhaus weicht einem Neubau (der Haushalt muss umziehen – Häuserzeilen PR 3). Übergeben: der Platz vor dem Abriss.</summary>
    public event Action<Zeilenplatz>? EinwohnerhausWeicht;

    /// <summary>Die Belegung der Zeilen hat sich geändert (Neubau, Abriss, Lücke wieder Kulisse) – für die Darstellung.</summary>
    public event Action? ZeilenGeaendert;

    /// <summary>Die Belegung steht: Erst ziehen die Einwohner um und das Gelände wird neu eingeebnet (Kern, direkt), dann erfährt es die Darstellung.</summary>
    private void ZeilenMelden()
    {
        _w.Einwohnerschaft.Umziehen();
        _w.Karte?.BauflaechenGeaendert();
        _w.Zuhoerer.Rufen(ZeilenGeaendert);
    }

    private (Stadtkarte Karte, Stadtfronten Fronten, Dictionary<string, (int Abschnitt, int Index, int Lauf)> Index)? FrontIndex()
    {
        if (Zeilendaten is not { } d) return null;
        if (_zeilenFronten is { } z && ReferenceEquals(z.Karte, Karte)) return z;
        var fronten = Karte!.FrontenMit(d.Vorgaben());
        var index = new Dictionary<string, (int, int, int)>(StringComparer.Ordinal);
        var lauf = 0;
        for (var a = 0; a < fronten.Abschnitte.Count; a++)
            for (var i = 0; i < fronten.Abschnitte[a].Parzellen.Count; i++)
                index[fronten.Abschnitte[a].Parzellen[i].Kennung] = (a, i, lauf++);
        _zeilenFronten = (Karte, fronten, index);
        return _zeilenFronten;
    }

    /// <summary>Die Plätze; beim ersten Abruf aus den Fronten gebaut – die Grundstücke, die schon stehen, nehmen ihre Stücke (kostenlos).</summary>
    private List<Zeilenplatz>? Plaetze()
    {
        if (FrontIndex() is not { } fi) return null;
        if (_plaetze is not null) return _plaetze;
        _plaetze = StartPlaetze(fi.Fronten);
        foreach (var g in _grundstuecke) Belegen(g, Ueberdeckt(RechteckVon(g)));
        return _plaetze;
    }

    private List<Zeilenplatz> StartPlaetze(Stadtfronten fronten)
    {
        var liste = new List<Zeilenplatz>(fronten.Parzellen.Count);
        foreach (var p in fronten.Parzellen)
            liste.Add(new Zeilenplatz(liste.Count + 1, p, 0, p.Breite, p.StartFrei ? Zeilenzustand.Frei : Zeilenzustand.Kulisse, null));
        _naechsterPlatz = liste.Count + 1;
        return liste;
    }

    /// <summary>Wo das Haus eines Grundstücks steht – an der Front schräg, sonst sein Grundriss.</summary>
    internal static Rechteck RechteckVon(Grundstueck g) => g.Front ?? Rechteck.Von(g.Grundriss);

    /// <summary>Die Fläche, die das Gebäude des Befehls belegen würde (an der Front schräg, inkl. Vorplatz).</summary>
    public Rechteck RechteckVon(BauBefehl befehl) => FrontRechteck(befehl) ?? Rechteck.Von(Grundriss(befehl));

    // ── Bauen an der Front ───────────────────────────────────────────────────

    /// <summary>
    /// Die Fläche eines Befehls an der Front: beginnt in der Parzelle bei <see cref="Frontstelle.Von"/>, so breit und tief wie das Gebäude; der
    /// Vorplatz (ein Rasterfeld) liegt vor der Vorderlinie, die Fassade bündig mit der Zeile. Null: kein Befehl an der Front oder unbekannte Parzelle.
    /// </summary>
    public Rechteck? FrontRechteck(BauBefehl befehl)
    {
        if (befehl.Front is not { } f || Mass(befehl) is not { } m || FrontParzelle(f.Parzelle) is not { } fp) return null;
        var p = fp.Parzelle;
        var vor = Daten!.Raster;
        return new Rechteck(p.Ax + p.Rx * f.Von - p.Tx * vor, p.Az + p.Rz * f.Von - p.Tz * vor, p.Rx, p.Rz, p.Tx, p.Tz, m.Breite, m.Tiefe);
    }

    private (Frontabschnitt Abschnitt, Parzelle Parzelle, double Anfang)? FrontParzelle(string kennung)
    {
        if (FrontIndex() is not { } fi || !fi.Index.TryGetValue(kennung, out var stelle)) return null;
        var a = fi.Fronten.Abschnitte[stelle.Abschnitt];
        var anfang = 0.0;
        for (var i = 0; i < stelle.Index; i++) anfang += a.Parzellen[i].Breite + Nachbarabstand(a);
        return (a, a.Parzellen[stelle.Index], anfang);
    }

    /// <summary>Abstand zwischen zwei Häusern des Abschnitts (m): in einer Zeile 0, vor der Mauer der der Einzelhäuser (so setzt sie <see cref="Stadtfronten"/>).</summary>
    private double Nachbarabstand(Frontabschnitt a) => a.Zeile ? 0 : Zeilendaten!.EinzelAbstand;

    /// <summary>Länge des Abschnitts entlang der Front (m), mit den Abständen der Einzelhäuser.</summary>
    private double Laenge(Frontabschnitt a) => a.Breite + Nachbarabstand(a) * (a.Parzellen.Count - 1);

    private bool IstEinzeln(string parzelle) => FrontIndex() is { } fi && fi.Index.TryGetValue(parzelle, out var s) && !fi.Fronten.Abschnitte[s.Abschnitt].Zeile;

    /// <summary>
    /// Rastet die Mausposition des Befehls an der nächsten Straßenfront ein (Häuserzeilen): Das Gebäude beginnt oder endet bündig an einer
    /// Grenze der Zeile (Parzelle, Kulisse, Nachbarhaus) und steht in der Richtung der Straße. Gibt den Befehl mit <see cref="BauBefehl.Front"/>
    /// zurück (X, Z = Mitte, Drehung = nächstes Viertel) – oder null, wenn keine Front in 16 m Nähe ist oder es keine Zeilen gibt. Ob dort
    /// gebaut werden darf, sagt danach <see cref="Vorschau"/>.
    /// </summary>
    public BauBefehl? AnDieFront(BauBefehl befehl)
    {
        if (Mass(befehl) is not { } m || FrontIndex() is not { } fi) return null;
        BauBefehl? bester = null;
        var besterAbstand = 16.0 * 16.0;
        foreach (var (stelle, r) in Frontstellen(fi.Fronten, m.Breite, befehl))
        {
            var (vx, vz) = r.Punkt(m.Breite / 2, Daten!.Raster); // Mitte der Fassade an der Vorderlinie
            var abstand = (vx - befehl.X) * (vx - befehl.X) + (vz - befehl.Z) * (vz - befehl.Z);
            if (abstand >= besterAbstand - 1e-9) continue;
            besterAbstand = abstand;
            bester = befehl with { Front = stelle, X = r.X, Z = r.Z, Drehung = r.Umschliessend().Drehung };
        }
        return bester;
    }

    /// <summary>Was die Oberfläche zeigt, wenn mit Häuserzeilen keine Front in der Nähe ist (H12, 09.12.2026).</summary>
    public const string KeineZeileText = "Hier ist keine Häuserzeile.";

    /// <summary>
    /// Der Befehl unter der Maus beim Platzieren (H12 Schritt 2, 09.12.2026): Mit Häuserzeilen rastet er an der nächsten Front ein
    /// (<see cref="AnDieFront"/>); ist keine Front in 16 m Nähe, bleibt er auf dem Raster liegen (nur für den Umriss), und
    /// <see cref="KeineZeile"/> nennt den Grund. Ohne Zeilen wie <see cref="Einrasten"/>.
    /// </summary>
    public BauBefehl MausBefehl(BauBefehl roh) => (ZeilenAktiv ? AnDieFront(roh) : null) ?? Einrasten(roh);

    /// <summary>Mit Häuserzeilen gebaut wird nur an der Front: <see cref="KeineZeileText"/> für einen Befehl ohne Front, sonst null.</summary>
    public string? KeineZeile(BauBefehl befehl) => ZeilenAktiv && befehl.Front is null ? KeineZeileText : null;

    /// <summary>
    /// Alle Stellen an den Fronten, an denen ein Gebäude dieser Breite bündig beginnen kann, in fester Reihenfolge (Abschnitt für Abschnitt,
    /// entlang der Straße): an jeder Grenze eines Platzes oder Grundstücks beginnend oder endend. Ob dort gebaut werden darf, prüft
    /// <see cref="PlatzVerboten(BauBefehl)"/>.
    /// </summary>
    internal IEnumerable<(Frontstelle Stelle, Rechteck Rechteck)> Frontstellen(Stadtfronten fronten, double breite, BauBefehl vorlage)
    {
        var grenzen = new Dictionary<string, List<double>>(StringComparer.Ordinal); // je Parzelle die Grenzen darin (nur nachgeschlagen)
        void Grenze(string parzelle, double u)
        {
            if (!grenzen.TryGetValue(parzelle, out var l)) grenzen[parzelle] = l = new List<double>();
            l.Add(u);
        }
        foreach (var p in Plaetze()!) { Grenze(p.Parzelle.Kennung, p.Von); Grenze(p.Parzelle.Kennung, p.Bis); }
        foreach (var g in _grundstuecke)
            foreach (var s in g.Parzellen) { Grenze(s.Parzelle, s.Von); Grenze(s.Parzelle, s.Bis); }

        foreach (var a in fronten.Abschnitte)
        {
            var laenge = Laenge(a);
            var abstand = Nachbarabstand(a);
            var stellen = new List<double>();
            var anfang = 0.0;
            foreach (var p in a.Parzellen)
            {
                stellen.Add(anfang);
                stellen.Add(anfang + p.Breite - breite);
                if (grenzen.TryGetValue(p.Kennung, out var l))
                    foreach (var u in l)
                    {
                        stellen.Add(anfang + u);
                        if (a.Zeile || u > 1e-6) stellen.Add(anfang + u - breite); // vor der Mauer liegt vor dem Anfang der Abstand, kein Haus
                    }
                anfang += p.Breite + abstand;
            }
            stellen.Sort();
            var zuletzt = double.NegativeInfinity;
            foreach (var s in stellen)
            {
                if (s < -1e-6 || s + breite > laenge + 1e-6 || s - zuletzt < 1e-6) continue;
                zuletzt = s;
                if (StelleIm(a, Math.Max(0, s), abstand) is not var (parzelle, von)) continue; // beginnt im Abstand zweier Einzelhäuser
                var stelle = new Frontstelle(parzelle.Kennung, von);
                if (FrontRechteck(vorlage with { Front = stelle }) is { } r) yield return (stelle, r);
            }
        }
    }

    /// <summary>Welche Parzelle eines Abschnitts an dieser Stelle (Meter ab seinem Anfang) liegt und wie weit in ihr (null: im Abstand zweier Einzelhäuser).</summary>
    private static (Parzelle Parzelle, double Von)? StelleIm(Frontabschnitt a, double s, double abstand)
    {
        var anfang = 0.0;
        for (var i = 0; i < a.Parzellen.Count; i++)
        {
            var p = a.Parzellen[i];
            if (s < anfang - 1e-6) return null;
            if (s < anfang + p.Breite - 1e-6 || i == a.Parzellen.Count - 1) return (p, Math.Max(0, s - anfang));
            anfang += p.Breite + abstand;
        }
        throw new InvalidOperationException("Ein Abschnitt ohne Parzellen.");
    }

    /// <summary>
    /// Alle eingerasteten Befehle an den Fronten, an denen dieses Haus das Gebäude der Vorlage jetzt bauen darf (samt Abriss-Geld) – feste
    /// Reihenfolge wie die Fronten. Leer ohne Zeilen oder wenn das Haus das Gebäude gar nicht bauen darf. Für die KI (Häuserzeilen PR 3).
    /// </summary>
    public IReadOnlyList<BauBefehl> Frontorte(Konto konto, BauBefehl vorlage) => Startortrechnung(konto, () => FrontorteRechnen(konto, vorlage));

    /// <summary>
    /// Rechnet <paramref name="rechnung"/>; wählt <paramref name="konto"/> gerade seinen Startort (<see cref="StartwahlVon"/>), dürfen die Stellen
    /// Füllhaus-Parzellen nehmen (wie die gelosten Startorte, <see cref="Startstellen"/>).
    /// </summary>
    private T Startortrechnung<T>(Konto? konto, Func<T> rechnung)
    {
        if (konto is not null && StartwahlVon(konto) is null) return rechnung();
        var vorher = _startOhneFuellhaeuser;
        _startOhneFuellhaeuser = true;
        try { return rechnung(); }
        finally { _startOhneFuellhaeuser = vorher; }
    }

    /// <summary>Für Tests der Karte (Probeplan des Kartenwerkzeugs): rechnet, als gäbe es keine gesperrten Füllhäuser – wie die Startorte.</summary>
    internal T OhneFuellhaeuser<T>(Func<T> rechnung) => Startortrechnung(null, rechnung);

    private IReadOnlyList<BauBefehl> FrontorteRechnen(Konto konto, BauBefehl vorlage)
    {
        if (FrontIndex() is not { } fi || Mass(vorlage) is not { } m || BauherrVerboten(konto, vorlage) is not null) return Array.Empty<BauBefehl>();
        var orte = new List<BauBefehl>();
        lock (_platzsucheSperre) // die gemerkte Platzsuche wie FreieOrte – die Schlüssel sind bitgenau, das Ergebnis ist dasselbe wie mit einer frischen
        {
            if (_platzsuche is null || !_platzsuche.Fuer(Karte!)) _platzsuche = new Platzsuche(Karte!);
            foreach (var (stelle, r) in Frontstellen(fi.Fronten, m.Breite, vorlage).ToList())
            {
                var b = vorlage with { Front = stelle, X = r.X, Z = r.Z, Drehung = r.Umschliessend().Drehung };
                if (PlatzVerboten(b, _platzsuche) is null && AbrissGeldFehlt(konto, b) is null && ReserveVerboten(konto, b) is null) orte.Add(b); // wie BauVerboten; den Bauherrn prüft der Anfang
            }
        }
        return orte;
    }

    /// <summary>Warum das Gebäude an dieser Stelle der Front nicht stehen kann – oder null (Teil von <see cref="PlatzVerboten(BauBefehl)"/>).</summary>
    private string? FrontVerboten(BauBefehl befehl, Gebaeudemass mass, Platzsuche suche)
    {
        if (FrontIndex() is null) return "In dieser Stadt gibt es keine Häuserzeilen.";
        if (FrontParzelle(befehl.Front!.Parzelle) is not { } fp) return "Diese Parzelle gibt es nicht.";
        var (abschnitt, p, anfang) = fp;
        var f = befehl.Front;
        if (f.Von < -1e-6 || f.Von >= p.Breite - 1e-6) return "Die Stelle liegt nicht in der Parzelle.";
        if (anfang + f.Von + mass.Breite > Laenge(abschnitt) + 1e-6) return "So breit ist die Zeile hier nicht – das Gebäude ragte über ihr Ende.";
        if (befehl is WerkstattBauen && !p.Karrenstrasse)
            return "Die Vorderseite einer Werkstatt muss an einer Karrenstraße liegen (Haupt-, Ring- oder Wallstraße).";
        var r = FrontRechteck(befehl)!.Value;
        if (!abschnitt.Zeile && NachbarZuNah(r)) return $"Vor der Mauer stehen die Häuser einzeln – zum Nachbarn bleiben {Zahlenformat.Knapp(Zeilendaten!.EinzelAbstand)} m frei.";
        var d = Daten!;
        var vorlauf = d.Raster + Zeilendaten!.ZonenVorlauf; // ab hier liegt die Parzelle in einer Bauzone (der Vorplatz und der Rand davor nicht)
        var name = GebaeudeName(befehl);
        foreach (var (u, t) in Stichpunkte(mass.Breite, mass.Tiefe, d.Raster))
        {
            var (x, z) = r.Punkt(u, t);
            if (t >= d.Raster && suche.WegBei(x, z) is { } weg) return $"Hier verläuft {(weg.Name != "" ? weg.Name : "ein Weg")}.";
            if (t < vorlauf) continue;
            var zone = suche.ZoneBei(x, z);
            if (zone is null) return "Hier ist keine Bauzone – gebaut wird nur in den Bauzonen.";
            if (zone is { NurWerkstaetten: true } && befehl is not WerkstattBauen) return "Diese Bauzone ist für Werkstätten.";
            if (!mass.Lagen.Contains(zone.Art))
                return zone.Art == Lage.Umland ? "Im Umland wird nicht gebaut." : $"Ein {name} steht nur {LagenText(mass.Lagen)}.";
        }
        foreach (var fest in Karte!.Gebaeude)
        {
            if (fest.Art is Bausteinart.Wohnhausplatz or Bausteinart.Werkstattplatz || fest.Grundriss is not { } fg) continue;
            if (r.Ueberlappt(Rechteck.Von(fg))) return $"Hier steht {(fest.Name != "" ? fest.Name : "ein fester Bau")}.";
        }
        return null;
    }

    /// <summary>
    /// Steht seitlich näher als der Abstand der Einzelhäuser ein Haus (eines Spielers oder KI-Hauses, Kulisse, Einwohnerhaus)? Was der Neubau
    /// selbst überdeckt, weicht ganz (<see cref="Ueberdeckt"/>) und zählt nicht. Vorplatz gegen Vorplatz (schmaler Weg) zählt nicht, wie in der Zeile.
    /// </summary>
    private bool NachbarZuNah(Rechteck r)
    {
        var a = Zeilendaten!.EinzelAbstand;
        var weit = r with { Ax = r.Ax - r.Rx * a, Az = r.Az - r.Rz * a, Breite = r.Breite + 2 * a };
        return _grundstuecke.Any(g => g.Art != Grundstuecksart.Bauplatz && FrontUeberlappt(weit, g))
               || Plaetze()!.Any(p => p.Zustand != Zeilenzustand.Frei && weit.Ueberlappt(p.Rechteck) && !r.Ueberlappt(p.Rechteck));
    }

    /// <summary>Liegt dieses Stück einer Zeile (ohne Vorplatz) unter dem Grundstück oder seitlich näher daran als der Abstand der Einzelhäuser?</summary>
    private bool EinzelnZuNah(Rechteck stueck, Grundstueck g)
    {
        var a = g.Art == Grundstuecksart.Bauplatz ? 0 : Zeilendaten!.EinzelAbstand;
        var weit = stueck with { Ax = stueck.Ax - stueck.Rx * a, Az = stueck.Az - stueck.Rz * a, Breite = stueck.Breite + 2 * a };
        return stueck.Ueberlappt(RechteckVon(g)) || weit.Ueberlappt(g.Front is { } f ? OhneVorplatz(f) : RechteckVon(g));
    }

    /// <summary>
    /// Überdeckt ein Haus an der Front das Grundstück eines anderen? Zwischen zwei Häusern an Fronten dürfen sich die Vorplätze berühren und
    /// überdecken (schmale Gasse), nicht aber ein Vorplatz und ein Haus.
    /// </summary>
    private bool FrontUeberlappt(Rechteck r, Grundstueck anderes)
    {
        if (anderes.Front is not { } f) return r.Ueberlappt(RechteckVon(anderes));
        return OhneVorplatz(r).Ueberlappt(f) || r.Ueberlappt(OhneVorplatz(f));
    }

    internal Rechteck OhneVorplatz(Rechteck r)
    {
        var vor = Daten!.Raster;
        return r with { Ax = r.Ax + r.Tx * vor, Az = r.Az + r.Tz * vor, Tiefe = r.Tiefe - vor };
    }

    /// <summary>Stichpunkte einer Fläche: Mitten der Rasterfelder (entlang, in die Tiefe).</summary>
    private static IEnumerable<(double U, double T)> Stichpunkte(double breite, double tiefe, double raster)
    {
        var quer = Math.Max(1, (int)Math.Round(breite / raster));
        var tief = Math.Max(1, (int)Math.Round(tiefe / raster));
        for (var j = 0; j < tief; j++)
            for (var i = 0; i < quer; i++)
                yield return ((i + 0.5) * breite / quer, (j + 0.5) * tiefe / tief);
    }

    // ── Abriss-Geld ──────────────────────────────────────────────────────────

    /// <summary>
    /// Welche Stücke der Zeilen diese Fläche überdeckt (Berühren zählt nicht), in Metern der Parzelle. Ein Rest unter der Mindestbreite einer
    /// Kulisse fällt der Fläche zu, ebenso der ganze Rest eines Einzelhauses vor der Mauer (er stünde an der Wand des Neubaus). Leer ohne Zeilen.
    /// </summary>
    internal List<Ueberdeckung> Ueberdeckt(Rechteck r)
    {
        var liste = new List<Ueberdeckung>();
        if (_plaetze is not { } plaetze || Zeilendaten is not { } d) return liste;
        var (x0, z0, x1, z1) = r.Rahmen();
        var ecken = r.Ecken();
        foreach (var platz in plaetze)
        {
            var pr = platz.Rechteck;
            var (px0, pz0, px1, pz1) = pr.Rahmen();
            if (px0 >= x1 || px1 <= x0 || pz0 >= z1 || pz1 <= z0 || !r.Ueberlappt(pr)) continue;
            var p = platz.Parzelle;
            double umin = double.MaxValue, umax = double.MinValue;
            foreach (var (ex, ez) in ecken)
            {
                var u = (ex - p.Ax) * p.Rx + (ez - p.Az) * p.Rz;
                umin = Math.Min(umin, u);
                umax = Math.Max(umax, u);
            }
            var von = Math.Max(platz.Von, umin);
            var bis = Math.Min(platz.Bis, umax);
            if (bis - von <= 1e-6) continue;
            if (platz.Zustand != Zeilenzustand.Frei && IstEinzeln(p.Kennung)) (von, bis) = (platz.Von, platz.Bis);
            if (von - platz.Von < d.MindestKulisse - 1e-6) von = platz.Von;
            if (platz.Bis - bis < d.MindestKulisse - 1e-6) bis = platz.Bis;
            liste.Add(new Ueberdeckung(platz, von, bis));
        }
        return liste;
    }

    /// <summary>
    /// Das Abriss-Geld für diese Überdeckung (Nutzer 21.11.2026): je Art (Kulisse, Einwohnerhaus) und Lage die überdeckten Meter, je angefangene
    /// 4 m der Grundwert mal dem Lagefaktor. Freie Stücke kosten nichts.
    /// </summary>
    public double AbrissGeld(IReadOnlyList<Ueberdeckung> ueberdeckt)
    {
        if (Zeilendaten is not { } d) return 0;
        var geld = 0.0;
        foreach (var zustand in new[] { Zeilenzustand.Kulisse, Zeilenzustand.Einwohnerhaus })
            foreach (var lage in new[] { Lage.Kern, Lage.Mauerring, Lage.Vorstadt, Lage.Umland })
            {
                var meter = 0.0;
                foreach (var u in ueberdeckt)
                    if (u.Platz.Zustand == zustand && u.Platz.Parzelle.Lage == lage) meter += u.Breite;
                if (meter <= 1e-6) continue;
                var einheiten = Math.Ceiling(meter / d.Abriss.Je - 1e-9);
                geld += einheiten * (zustand == Zeilenzustand.Kulisse ? d.Abriss.Kulisse : d.Abriss.Einwohnerhaus) * d.Abriss.Faktor(lage);
            }
        return geld;
    }

    /// <summary>Was ein Neubau mit diesem Befehl abreißen würde (Kulissen und Einwohnerhäuser) und was das kostet – ohne Zeilen nichts.</summary>
    public (double Geld, IReadOnlyList<Zeilenplatz> Weichen) Abriss(BauBefehl befehl)
    {
        if (Plaetze() is null) return (0, Array.Empty<Zeilenplatz>());
        var u = Ueberdeckt(RechteckVon(befehl));
        var weichen = u.Where(x => x.Platz.Zustand != Zeilenzustand.Frei).Select(x => x.Platz).ToList();
        return (AbrissGeld(u), weichen);
    }

    // ── Belegen und freigeben ────────────────────────────────────────────────

    /// <summary>
    /// Das Grundstück nimmt die überdeckten Stücke: Sie verschwinden; vom Rest einer Parzelle bleibt links und rechts stehen, was er war (ein Rest
    /// eines Einwohnerhauses unter 4 m und der schmalere von zwei Resten werden Kulisse). Bezahlt ist vorher.
    /// </summary>
    private void Belegen(Grundstueck g, List<Ueberdeckung> ueberdeckt, bool melden = true)
    {
        if (_plaetze is not { } plaetze || ueberdeckt.Count == 0) return;
        var d = Zeilendaten!;
        foreach (var u in ueberdeckt)
        {
            var platz = u.Platz;
            plaetze.Remove(platz);
            _geaendert.Add(platz.Parzelle.Kennung);
            g.ParzellenListe.Add(new Parzellenstueck(platz.Parzelle.Kennung, u.Von, u.Bis));
            var links = u.Von - platz.Von > 1e-6 ? (platz.Von, u.Von) : ((double, double)?)null;
            var rechts = platz.Bis - u.Bis > 1e-6 ? (u.Bis, platz.Bis) : ((double, double)?)null;
            var zustandLinks = platz.Zustand;
            var zustandRechts = platz.Zustand;
            if (platz.Zustand == Zeilenzustand.Einwohnerhaus)
            {
                // Der Haushalt bleibt im breiteren Rest (bei Gleichstand links), wenn er breit genug ist; sonst weicht er.
                var bl = links is { } l ? l.Item2 - l.Item1 : 0;
                var br = rechts is { } r ? r.Item2 - r.Item1 : 0;
                var bleibtLinks = bl >= br && bl >= d.MindestEinwohnerhaus - 1e-6;
                var bleibtRechts = !bleibtLinks && br >= d.MindestEinwohnerhaus - 1e-6;
                if (!bleibtLinks) zustandLinks = Zeilenzustand.Kulisse;
                if (!bleibtRechts) zustandRechts = Zeilenzustand.Kulisse;
                if (!bleibtLinks && !bleibtRechts)
                {
                    _w.Einwohnerschaft.Weicht(platz);
                    _w.Zuhoerer.Rufen(EinwohnerhausWeicht, platz);
                }
                if (bleibtRechts) // die Nummer geht mit dem Haushalt
                {
                    if (links is { } l2) plaetze.Add(new Zeilenplatz(_naechsterPlatz++, platz.Parzelle, l2.Item1, l2.Item2, zustandLinks, null));
                    plaetze.Add(new Zeilenplatz(platz.Nummer, platz.Parzelle, rechts!.Value.Item1, rechts.Value.Item2, zustandRechts, null));
                    continue;
                }
            }
            var nummer = platz.Nummer;
            if (links is { } a) { plaetze.Add(new Zeilenplatz(nummer, platz.Parzelle, a.Item1, a.Item2, zustandLinks, platz.FreiBis)); nummer = _naechsterPlatz++; }
            if (rechts is { } b) plaetze.Add(new Zeilenplatz(nummer, platz.Parzelle, b.Item1, b.Item2, zustandRechts, platz.FreiBis));
        }
        Ordnen();
        if (melden) ZeilenMelden();
    }

    /// <summary>Ein Grundstück ist abgerissen: Seine Stücke werden Lücken (je zusammenhängendes Stück einer Parzelle ein Wurf für die Frist).
    /// Was davon unter einem Grundstück liegt, das noch steht, geht an dieses über – samt einem Rest unter der Mindestbreite, wie beim Bauen;
    /// vor der Mauer das ganze Stück, auch wenn es nur näher als der Abstand der Einzelhäuser daran liegt.</summary>
    private void Freigeben(Grundstueck g)
    {
        if (_plaetze is not { } plaetze || g.ParzellenListe.Count == 0 || FrontIndex() is not { } fi || Zeilendaten is not { } d) return;
        var stuecke = g.ParzellenListe.OrderBy(s => fi.Index.TryGetValue(s.Parzelle, out var i) ? i.Lauf : int.MaxValue).ThenBy(s => s.Von).ToList();
        var jetzt = _w.Uhr.VergangeneMinuten;
        var luecken = new HashSet<int>(); // nur nachgeschlagen
        for (var i = 0; i < stuecke.Count; i++)
        {
            var s = stuecke[i];
            var bis = s.Bis;
            while (i + 1 < stuecke.Count && stuecke[i + 1].Parzelle == s.Parzelle && Math.Abs(stuecke[i + 1].Von - bis) < 1e-6) bis = stuecke[++i].Bis;
            if (!fi.Index.TryGetValue(s.Parzelle, out var stelle)) continue;
            var parzelle = fi.Fronten.Abschnitte[stelle.Abschnitt].Parzellen[stelle.Index];
            var jahre = d.LueckeMindestJahre + _w.Zufall.NextDouble() * (d.LueckeHoechstJahre - d.LueckeMindestJahre);
            var frist = jetzt + (long)Math.Round(jahre * Spielzeit.MinutenProTag);
            luecken.Add(_naechsterPlatz);
            plaetze.Add(new Zeilenplatz(_naechsterPlatz++, parzelle, s.Von, bis, Zeilenzustand.Frei, frist));
            _geaendert.Add(s.Parzelle);
            if (_naechsteFrist is not { } n || frist < n) _naechsteFrist = frist;
        }
        g.ParzellenListe.Clear();
        Ordnen();
        // Das Haus hatte schmale Reste mitgenommen (Ueberdeckt), die es nicht überdeckte; steht dort inzwischen ein anderes, gehören sie jetzt ihm
        foreach (var anderes in _grundstuecke)
        {
            if (anderes == g) continue;
            var unter = Ueberdeckt(RechteckVon(anderes)).Where(u => luecken.Contains(u.Platz.Nummer) && !IstEinzeln(u.Platz.Parzelle.Kennung)).ToList();
            // Vor der Mauer ganz oder gar nicht: Eine Kulisse auf dem Rest stünde näher als der Abstand der Einzelhäuser an seiner Wand
            foreach (var platz in plaetze)
                if (luecken.Contains(platz.Nummer) && IstEinzeln(platz.Parzelle.Kennung) && EinzelnZuNah(platz.Rechteck, anderes))
                    unter.Add(new Ueberdeckung(platz, platz.Von, platz.Bis));
            if (unter.Count == 0) continue;
            var ab = _naechsterPlatz;
            Belegen(anderes, unter, melden: false); // gemeldet wird erst die fertige Belegung
            for (var n = ab; n < _naechsterPlatz; n++) luecken.Add(n); // ein neu nummerierter Rest kann unter einem dritten Haus liegen
        }
        ZeilenMelden();
    }

    /// <summary>
    /// Jede Spielminute: Lücken, deren Frist um ist, werden wieder Kulisse (ab der Mindestbreite einer Kulisse) – vor der Mauer nicht neben einem
    /// Haus, das inzwischen näher als der Abstand der Einzelhäuser steht: Dann gehört das Stück zu dessen Grundstück.
    /// </summary>
    private void LueckenSchliessen(long jetzt)
    {
        if (_naechsteFrist is not { } n || jetzt < n || _plaetze is not { } plaetze) return;
        var d = Zeilendaten!;
        long? naechste = null;
        var geaendert = false;
        for (var i = plaetze.FindIndex(p => p.FreiBis <= jetzt); i >= 0; i = plaetze.FindIndex(p => p.FreiBis <= jetzt))
        {
            var p = plaetze[i];
            geaendert = true;
            // Vor der Mauer steht inzwischen ein Neubau näher als der Abstand der Einzelhäuser: Die Lücke gehört zu ihm, wie beim Abriss (Freigeben)
            if (IstEinzeln(p.Parzelle.Kennung) && _grundstuecke.FirstOrDefault(g => EinzelnZuNah(p.Rechteck, g)) is { } neubau)
            {
                Belegen(neubau, new List<Ueberdeckung> { new(p, p.Von, p.Bis) }, melden: false);
                continue;
            }
            p.FreiBis = null;
            if (p.Breite >= d.MindestKulisse - 1e-6) p.Zustand = Zeilenzustand.Kulisse;
            var hier = i; // der Platz, in dem das Stück aufgeht
            var schmal = p.Zustand == Zeilenzustand.Frei; // ein schmales Stück ohne Frist: wird ein Haus, sobald es mit seinen Nachbarn breit genug ist
            if (schmal && Angrenzend(plaetze, i) is { } j) // zu schmal für ein Haus: Der Nachbar derselben Parzelle wird so viel breiter
            {
                schmal = SchmalerRest(plaetze[j]);
                Verbinden(plaetze, j, i);
                hier = j > i ? j - 1 : j;
            }
            // Ein schmaler Rest daneben, der bisher keinen Nachbarn hatte, gehört jetzt dazu
            foreach (var r in new[] { hier + 1, hier - 1 })
                if (r >= 0 && r < plaetze.Count && SchmalerRest(plaetze[r]) && Grenzen(plaetze[hier], plaetze[r]))
                {
                    Verbinden(plaetze, hier, r);
                    if (r < hier) hier = r; // der linke fiel weg
                }
            if (schmal && plaetze[hier].Breite >= d.MindestKulisse - 1e-6) plaetze[hier].Zustand = Zeilenzustand.Kulisse; // zusammen breit genug
        }
        foreach (var p in plaetze)
            if (p.FreiBis is { } frist && (naechste is not { } x || frist < x)) naechste = frist;
        _naechsteFrist = naechste;
        if (geaendert) ZeilenMelden();
    }

    /// <summary>Ein freies Stück, dessen Frist um war, das aber zu schmal für ein Haus ist (freies Bauland vom Partiebeginn ist nie so schmal).</summary>
    private bool SchmalerRest(Zeilenplatz p) => p is { Zustand: Zeilenzustand.Frei, FreiBis: null } && p.Breite < Zeilendaten!.MindestKulisse - 1e-6;

    /// <summary>Liegen die beiden Stücke in derselben Parzelle aneinander?</summary>
    private static bool Grenzen(Zeilenplatz a, Zeilenplatz b) =>
        a.Parzelle.Kennung == b.Parzelle.Kennung && (Math.Abs(a.Bis - b.Von) < 1e-6 || Math.Abs(b.Bis - a.Von) < 1e-6);

    /// <summary>Der angrenzende Platz derselben Parzelle (Stelle in der Liste): ein bebauter vor einem freien, sonst der linke – oder null.</summary>
    private static int? Angrenzend(List<Zeilenplatz> plaetze, int i)
    {
        int? links = i > 0 && Grenzen(plaetze[i - 1], plaetze[i]) ? i - 1 : null;
        int? rechts = i + 1 < plaetze.Count && Grenzen(plaetze[i], plaetze[i + 1]) ? i + 1 : null;
        if (links is { } l && rechts is { } r) return plaetze[l].Zustand == Zeilenzustand.Frei && plaetze[r].Zustand != Zeilenzustand.Frei ? r : l;
        return links ?? rechts;
    }

    /// <summary>Der Platz <paramref name="behaelt"/> nimmt das Stück <paramref name="weg"/> daneben auf (Nummer, Zustand und Frist bleiben seine).</summary>
    private void Verbinden(List<Zeilenplatz> plaetze, int behaelt, int weg)
    {
        var (a, b) = (plaetze[behaelt], plaetze[weg]);
        plaetze[behaelt] = new Zeilenplatz(a.Nummer, a.Parzelle, Math.Min(a.Von, b.Von), Math.Max(a.Bis, b.Bis), a.Zustand, a.FreiBis);
        plaetze.RemoveAt(weg);
        _geaendert.Add(a.Parzelle.Kennung);
    }

    /// <summary>Feste Reihenfolge: nach der Parzelle (wie die Fronten), dann entlang der Straße.</summary>
    private void Ordnen()
    {
        var index = FrontIndex()!.Value.Index;
        _plaetze!.Sort((a, b) =>
        {
            var c = index[a.Parzelle.Kennung].Lauf.CompareTo(index[b.Parzelle.Kennung].Lauf);
            return c != 0 ? c : a.Von.CompareTo(b.Von);
        });
    }

    /// <summary>
    /// Vor der Mauer: Liegt dieses freie Stück näher als der Abstand der Einzelhäuser an einem Haus eines Spielers oder KI-Hauses? Dort zieht kein
    /// Haushalt ein (Nutzer 23.12.2026). Häuser, die schon stehen, bleiben.
    /// </summary>
    internal bool FreiNebenNeubau(Zeilenplatz p) =>
        p.Zustand == Zeilenzustand.Frei && IstEinzeln(p.Parzelle.Kennung) && _grundstuecke.Any(g => EinzelnZuNah(p.Rechteck, g));

    /// <summary>
    /// Für die Einwohner (Häuserzeilen PR 3) und Tests: Auf diesem Platz wohnt ein Einwohnerhaushalt (ja) bzw. wieder nicht (Kulisse). Ein
    /// Haushalt darf auch auf einen freien Platz ziehen (Umzug, wenn keine Kulisse frei ist; eine Lücke verliert dann ihre Frist). Nur Plätze ab
    /// der Mindestbreite eines Einwohnerhauses und nicht frei neben einem Neubau (<see cref="FreiNebenNeubau"/>); gibt zurück, ob es ging.
    /// </summary>
    internal bool EinwohnerhausSetzen(int nummer, bool ja)
    {
        if (Zeilenplatz(nummer) is not { } p || (!ja && p.Zustand == Zeilenzustand.Frei)) return false;
        if (ja && (p.Breite < Zeilendaten!.MindestEinwohnerhaus - 1e-6 || IstFuellhaus(p) || FreiNebenNeubau(p))) return false;
        p.FreiBis = null;
        p.Zustand = ja ? Zeilenzustand.Einwohnerhaus : Zeilenzustand.Kulisse;
        _geaendert.Add(p.Parzelle.Kennung);
        ZeilenMelden();
        return true;
    }

    // ── Speichern, Laden ─────────────────────────────────────────────────────

    private ZeilenStand? ZeilenSichern()
    {
        if (Plaetze() is not { } plaetze || FrontIndex() is not { } fi) return null;
        var geaendert = _geaendert.OrderBy(k => fi.Index[k].Lauf).ToList();
        return new ZeilenStand
        {
            NaechsterPlatz = _naechsterPlatz,
            Geaendert = geaendert,
            Plaetze = plaetze.Where(p => _geaendert.Contains(p.Parzelle.Kennung)).Select(p => new ZeilenplatzStand
            {
                Nummer = p.Nummer, Parzelle = p.Parzelle.Kennung, Von = p.Von, Bis = p.Bis, Zustand = p.Zustand, FreiBis = p.FreiBis,
            }).ToList(),
        };
    }

    /// <summary>Nach dem Laden der Grundstücke: die Zeilen aus der Karte, die geänderten Parzellen aus dem Spielstand (ohne Stand: neu belegt).</summary>
    private void ZeilenWiederherstellen(ZeilenStand? s)
    {
        _plaetze = null;
        _geaendert.Clear();
        _naechsteFrist = null;
        if (FrontIndex() is not { } fi) return;
        if (s is null)
        {
            Plaetze(); // ein Stand ohne Zeilen (vor Format 5, nur in Tests): neu belegt wie am Partiebeginn
            return;
        }
        var plaetze = StartPlaetze(fi.Fronten);
        var weg = new HashSet<string>(s.Geaendert, StringComparer.Ordinal);
        plaetze.RemoveAll(p => weg.Contains(p.Parzelle.Kennung));
        foreach (var ps in s.Plaetze)
        {
            if (!fi.Index.TryGetValue(ps.Parzelle, out var stelle))
                throw new InvalidDataException($"Die Parzelle „{ps.Parzelle}“ gibt es in dieser Karte nicht.");
            var parzelle = fi.Fronten.Abschnitte[stelle.Abschnitt].Parzellen[stelle.Index];
            plaetze.Add(new Zeilenplatz(ps.Nummer, parzelle, ps.Von, ps.Bis, ps.Zustand, ps.FreiBis));
            if (ps.FreiBis is { } frist && (_naechsteFrist is not { } n || frist < n)) _naechsteFrist = frist;
        }
        foreach (var k in s.Geaendert)
        {
            if (!fi.Index.ContainsKey(k)) throw new InvalidDataException($"Die Parzelle „{k}“ gibt es in dieser Karte nicht.");
            _geaendert.Add(k);
        }
        _plaetze = plaetze;
        _naechsterPlatz = s.NaechsterPlatz;
        Ordnen();
    }
}
