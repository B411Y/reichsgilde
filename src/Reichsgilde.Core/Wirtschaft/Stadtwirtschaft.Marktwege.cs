using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;

namespace Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Wege der Karren auf Karten mit Ringfahrbahn (<see cref="Marktwege"/>; Köln ab Datenversion 117): je Betrieb <b>und Karrenart</b>, hin und zurück
/// verschieden. Ohne <c>markt_ring</c> in der Karte ist hier alles null, und es gilt der bisherige Weg.
/// </summary>
public sealed partial class Stadtwirtschaft
{
    private (Stadtkarte Karte, Marktwege? Wege)? _marktwege;

    /// <summary>Die Wege am neuen Platz (null: Karte ohne Ringfahrbahn oder alte Daten).</summary>
    internal Marktwege? Marktwege
    {
        get
        {
            if (Karte is not { } karte || !NachWeglaengeGerechnet) return null;
            if (_marktwege is not { } m || !ReferenceEquals(m.Karte, karte)) _marktwege = m = (karte, MarktwegeRechnen(karte));
            return m.Wege;
        }
    }

    private Marktwege? MarktwegeRechnen(Stadtkarte karte) => Marktring.Fuer(karte) is null ? null : Reichsgilde.Core.Bauen.Marktwege.Fuer(karte, Karrennetz);

    /// <summary>Der Marktplatz mit Ringfahrbahn dieser Partie (null: keiner).</summary>
    public Marktring? Marktring => Marktwege?.Ring;

    /// <summary>Alle Wege eines Betriebs für eine Karrenart, einmal gerechnet (sie hängen nur an der Karte).</summary>
    private sealed class Betriebswege
    {
        public required (Kartenort Anker, Kartenort Hof) Start { get; init; }
        public required IReadOnlyList<Handelsweg> Halte { get; init; }
        public required Handelsweg? AndererMarkt { get; init; }
        public required Handelsweg? Markt { get; init; }
        public bool HafenGesucht { get; set; }
        public Handelsweg? Hafen { get; set; }
    }

    private readonly Dictionary<Betrieb, Betriebswege?[]> _betriebswege = new(ReferenceEqualityComparer.Instance);

    private Betriebswege? WegeVon(Betrieb betrieb, Karrenklasse art)
    {
        if (Marktwege is not { } wege) return null;
        if (_betriebswege.TryGetValue(betrieb, out var bekannt) && bekannt[(int)art] is { } fertig) return fertig;
        if (Bauen.PlatzVon(betrieb.Name) is not { } platz) return null; // (ohne Platz nicht merken: er kann noch kommen)
        if (bekannt is null) _betriebswege[betrieb] = bekannt = new Betriebswege?[3];
        return bekannt[(int)art] = WegeAb(wege, Karrenweg.Start(platz, betrieb, Karte!.Katalog), art);
    }

    private static Betriebswege WegeAb(Marktwege wege, (Kartenort Anker, Kartenort Hof) start, Karrenklasse art) => new()
    {
        Start = start, Halte = wege.Halte(start, art), AndererMarkt = wege.AndererMarkt(start, art), Markt = wege.Markt(start, art),
    };

    /// <summary>Nur für Tests: Dieser Betrieb steht an diesem Halteplatz und Hof, ohne Platz auf der Karte.</summary>
    internal void WegeFuerTestSetzen(Betrieb betrieb, (Kartenort Anker, Kartenort Hof) start) =>
        _betriebswege[betrieb] = Enum.GetValues<Karrenklasse>().Select(a => (Betriebswege?)WegeAb(Marktwege!, start, a)).ToArray();

    /// <summary>Alle Halte am neuen Platz, die ein Karren dieser Art von diesem Betrieb aus erreicht (leer: keiner oder Karte ohne Ringfahrbahn).</summary>
    internal IReadOnlyList<Handelsweg> HalteVon(Betrieb betrieb, string karrenTyp) => WegeVon(betrieb, Karrenmasse.Klasse(karrenTyp))?.Halte ?? Array.Empty<Handelsweg>();

    /// <summary>
    /// Der Weg eines Betriebs zu einem Markt und zurück (nur Karten mit Ringfahrbahn): zu dem mit dieser Kennung, sonst zum nächsten – dem mit dem kürzesten
    /// Rundweg samt Ring.
    /// </summary>
    internal Handelsweg? MarktwegVon(Betrieb betrieb, string karrenTyp, string? kennung = null)
    {
        var art = Karrenmasse.Klasse(karrenTyp);
        if (WegeVon(betrieb, art) is not { } w) return null;
        if (kennung is null || w.Markt?.Ziel.Kennung == kennung) return w.Markt;
        if (w.AndererMarkt?.Ziel.Kennung == kennung) return w.AndererMarkt;
        var wege = Marktwege!;
        if (wege.Ring.Platz.Kennung == kennung) return w.Halte.Count == 0 ? null : w.Halte.Aggregate((a, b) => b.Kosten < a.Kosten - 1e-9 ? b : a);
        return wege.AndereMaerkte.FirstOrDefault(m => m.Kennung == kennung) is { } markt ? wege.Zu(markt, w.Start, art) : null;
    }

    /// <summary>Der Weg, den ein Karren dieses Betriebs auf einer gezählten Fahrt nahm (<see cref="Bauen.Wegebau.FahrtZaehlen"/>) – null, wenn es ihn nicht mehr gibt.</summary>
    internal Platzfahrt? WegDerFahrt(Betrieb betrieb, Fahrtart f)
    {
        var typ = Karrenmasse.Typ(f.Art);
        var weg = f.Markt is null ? HafenwegVon(betrieb, typ) : f.Halt >= 0 ? HalteVon(betrieb, typ).FirstOrDefault(h => h.Halt == f.Halt) : MarktwegVon(betrieb, typ, f.Markt);
        return f.Zurueck ? weg?.Zurueck : weg?.Hin;
    }

    /// <summary>Der nächste Markt außer dem neuen Platz (für das Ausweichen).</summary>
    internal Handelsweg? AndererMarktVon(Betrieb betrieb, string karrenTyp) => WegeVon(betrieb, Karrenmasse.Klasse(karrenTyp))?.AndererMarkt;

    /// <summary>Der Weg eines Betriebs zum nächsten Hafen und zurück (nur Karten mit Ringfahrbahn).</summary>
    internal Handelsweg? HafenwegVon(Betrieb betrieb, string karrenTyp)
    {
        var art = Karrenmasse.Klasse(karrenTyp);
        if (!Schiffahrt.KarrenZumHafen || WegeVon(betrieb, art) is not { } w) return null;
        if (!w.HafenGesucht) (w.HafenGesucht, w.Hafen) = (true, Marktwege!.Hafen(Schiffahrt.Hafengebaeude, w.Start, art));
        return w.Hafen;
    }

    /// <summary>
    /// Die Strecke von einem Start (Halteplatz und Hof) zum nächsten Markt oder Hafen und zurück, wie der Kern sie für diese Karrenart nach dem Bau rechnet –
    /// auf Karten mit Ringfahrbahn mit deren Wegen, sonst wie immer (<see cref="StreckeWieImBild"/>).
    /// </summary>
    internal (IReadOnlyList<Fahrtstueck> Hin, IReadOnlyList<Fahrtstueck> Zurueck, Kartengebaeude? Markt, IReadOnlyList<Kartenort>? Punkte) StreckeAb(
        (Kartenort Anker, Kartenort Hof) start, string karrenTyp, bool zumHafen = false)
    {
        var haefen = zumHafen ? Schiffahrt.Hafengebaeude : null;
        if (Marktwege is not { } wege) return StreckeWieImBild(start, Karte!, Karrennetz!, haefen);
        var art = Karrenmasse.Klasse(karrenTyp);
        return AlsStrecke(haefen is not null ? wege.Hafen(haefen, start, art) : wege.Markt(start, art), haefen ?? Karte!.Marktplaetze);
    }

    private static (IReadOnlyList<Fahrtstueck> Hin, IReadOnlyList<Fahrtstueck> Zurueck, Kartengebaeude? Markt, IReadOnlyList<Kartenort>? Punkte) AlsStrecke(
        Handelsweg? weg, IReadOnlyList<Kartengebaeude> ziele) => weg is null
        ? (Array.Empty<Fahrtstueck>(), Array.Empty<Fahrtstueck>(), ziele.Count > 0 ? ziele[0] : null, null)
        : (weg.Hin.Stuecke, weg.Zurueck.Stuecke, weg.Ziel, weg.Hin.Punkte);

    // ── Eine Fahrt eines Karrens ────────────────────────────────────────────

    private readonly Dictionary<(Fahrort, Fahrort, Karrenklasse), Platzfahrt?> _platzfahrten = new();

    /// <summary>Die Fahrt zwischen zwei Orten auf einer Karte mit Ringfahrbahn (gemerkt; nur nachgeschlagen, nie der Reihe nach gelesen).</summary>
    private Platzfahrt? PlatzfahrtZwischen(Fahrort von, Fahrort nach, Karrenklasse art)
    {
        if (_platzfahrten.TryGetValue((von, nach, art), out var bekannt)) return bekannt;
        if (_platzfahrten.Count > 4000) _platzfahrten.Clear();
        return _platzfahrten[(von, nach, art)] = Marktwege!.Fahrt(von, nach, art);
    }

    /// <summary>
    /// Der Weg einer Fahrt dieses Karrens (nur Karten mit Ringfahrbahn, sonst null). Kein Betrieb: ein Handelsort – der Hafen oder der Markt
    /// <paramref name="kennung"/> (null: der nächste des Betriebs, von dem er kommt oder zu dem er fährt; zwischen zwei Handelsorten der des eigenen Betriebs).
    /// Steht er am neuen Platz, beginnt die Fahrt an seinem Halt.
    /// </summary>
    internal Platzfahrt? Reiseweg(Karren karren, Betrieb? von, Betrieb? nach, bool vonHafen, bool nachHafen, string? kennung)
    {
        if (Marktwege is not { } wege) return null;
        var art = Karrenmasse.Klasse(karren.Typ);
        Fahrort? Hof(Betrieb b) => WegeVon(b, art) is { } w ? Fahrort.VomHof(w.Start) : null;
        if (von is not null && nach is not null)
            return Hof(von) is { } a && Hof(nach) is { } b ? PlatzfahrtZwischen(a, b, art) : null;
        if (von is not null) return (nachHafen ? HafenwegVon(von, karren.Typ) : MarktwegVon(von, karren.Typ, kennung))?.Hin;

        var bezug = nach ?? karren.Heimat;
        if (!vonHafen && HaltVon(karren) is { } halt)
        {
            var ziel = nach is not null ? Hof(nach) : HafenwegVon(bezug, karren.Typ) is { } h ? Fahrort.Handelsort(h.Ziel) : null;
            return ziel is { } z ? PlatzfahrtZwischen(Fahrort.AmHalt(halt), z, art) : null;
        }
        var ab = vonHafen ? HafenwegVon(bezug, karren.Typ) : MarktwegVon(bezug, karren.Typ, kennung);
        if (ab is null) return null;
        if (nach is not null) return ab.Zurueck;
        var nachOrt = nachHafen ? HafenwegVon(bezug, karren.Typ) : MarktwegVon(bezug, karren.Typ, kennung);
        if (nachOrt is null) return null;
        var start = ab.Halt >= 0 ? Fahrort.AmHalt(ab.Halt) : Fahrort.Handelsort(ab.Ziel, ab.Hin.Punkte[^1]);
        if (nachOrt.Halt < 0) return PlatzfahrtZwischen(start, Fahrort.Handelsort(nachOrt.Ziel, nachOrt.Hin.Punkte[^1]), art);
        return HalteAb(start, art).OrderBy(f => f.Kosten).FirstOrDefault();
    }

    /// <summary>Die Fahrten von einem Ort zu jedem Halt des neuen Platzes, den diese Art erreicht (feste Reihenfolge der Halte).</summary>
    private IEnumerable<Platzfahrt> HalteAb(Fahrort start, Karrenklasse art)
    {
        var hand = art == Karrenklasse.Handkarren;
        var (von, bis) = hand ? (Reichsgilde.Core.Bauen.Marktring.LangeHalte, Reichsgilde.Core.Bauen.Marktring.LangeHalte + Marktring!.Anschluesse.Count) : (0, Reichsgilde.Core.Bauen.Marktring.LangeHalte);
        for (var h = von; h < bis; h++)
            if (PlatzfahrtZwischen(start, Fahrort.AmHalt(h), art) is { } f) yield return f;
    }

    /// <summary>Die reine Fahrzeit eines Wegs (ganze Minuten, Mindest- und Höchstdauer, ohne Warten); ohne Weg <paramref name="fest"/>.</summary>
    private int MinutenAuf(Platzfahrt? weg, string karrenTyp, int fest) =>
        weg is not null && NachWeglaenge(karrenTyp) is { } art ? NachLaenge(weg.Stuecke, art, fest) : fest;

    /// <summary>
    /// <see cref="KarrenFahrt(Karren, Betrieb?, Betrieb?, bool, bool)"/> auf Karten mit Ringfahrbahn. Ohne Weg die festen Zeiten bzw. die Zeit ohne Strecke
    /// wie überall.
    /// </summary>
    private (int Minuten, IReadOnlyList<Fahrtstueck>? Strecke) KarrenFahrtAmRing(Karren karren, Betrieb? von, Betrieb? nach, bool vonHafen, bool nachHafen)
    {
        // eine Fahrt zum Markt: der Markt, zu dem er unterwegs ist – sonst (Vorschau) der nächste; vom Markt weg: der, an dem er steht
        var kennung = nach is null && !nachHafen && !karren.Unterwegs ? null : karren.MarktKennung;
        var weg = Reiseweg(karren, von, nach, vonHafen, nachHafen, kennung);
        var typ = karren.Typ;
        var fest = (von, nach) switch
        {
            ({ } a, { } b) => Fahrzeit(a, typ, zumMarkt: true) + Fahrzeit(b, typ, zumMarkt: false),
            ({ } a, null) => FesteFahrzeit(a.Ort),
            (null, { } b) => FesteFahrzeit(b.Ort),
            _ => FesteFahrzeit(karren.Heimat.Ort),
        };
        return (MinutenAuf(weg, typ, fest), weg?.Stuecke);
    }
}
