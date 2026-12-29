using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde.Core.Wirtschaft;

/// <summary>Was eine Suche ergab.</summary>
public enum Suchausgang
{
    /// <summary>Eine Buchung wurde gefunden (<see cref="Marktsuche.Buchung"/>).</summary>
    Gefunden,

    /// <summary>Diese Fahrt berührt den neuen Platz und seine engen Straßen nicht: Der Karren fährt ohne Buchung.</summary>
    BrauchtKeine,

    /// <summary>Bis zur verlangten Minute ist der Weg nicht frei.</summary>
    BisDahinNichtFrei,

    /// <summary>Am neuen Platz bleibt für diesen Karren kein Halt.</summary>
    KeinHalt,
}

/// <summary>Das Ergebnis von <see cref="Marktbuchungen.Suchen"/>.</summary>
public sealed record Marktsuche(Suchausgang Ausgang, Marktbuchung? Buchung = null);

/// <summary>
/// Die Buchungen am neuen Platz (siehe <see cref="Marktbuchung"/>) und die Suche nach der besten. Sechs Regeln:
/// 1. Halt: Er gehört von Ankunft bis Abfahrt einem Karren (am Stellplatz zählt die Abfahrtsminute mit); ohne gebuchte Ausfahrt ohne Ende.
/// 2. Rangierbereich: Mit einem Handkarren zum oder vom Stellplatz sind die Fenster dort getrennt.
/// 3. Gegenverkehr: In der engen Straße sind die Fenster getrennt.
/// 4. Hintereinander: mit Abstand an beiden Enden des gemeinsamen Stücks.
/// 5. Ring: die verbotenen Zeitabstände zweier Pferdewagen (<see cref="Marktring.Sperren(Ringbewegung, double, Ringbewegung, double)"/>).
/// 6. Hof: Wagen desselben Hofs halten auch auf dem Weg zwischen Hof und Platz Abstand (<see cref="Hofabstand"/>); zu einem kleineren Karren nur, wenn das kaum aufhält.
/// </summary>
public sealed class Marktbuchungen
{
    private readonly Stadtwirtschaft _w;
    private readonly List<Marktbuchung> _liste = new();

    internal Marktbuchungen(Stadtwirtschaft w) => _w = w;

    /// <summary>Alle Buchungen, die noch etwas belegen, nach ihrer Nummer.</summary>
    public IReadOnlyList<Marktbuchung> Alle => _liste;

    private Marktring Ring => _w.Marktring!;

    // ── Fahrten mit Zeiten ──────────────────────────────────────────────────

    /// <summary>Eine Fahrt mit ihren Zeitfenstern, gemessen gegen die Ankunft (Fahrt zum Halt oder Ziel) oder die Abfahrt.</summary>
    /// <param name="Bis">Gerechnete Minuten seit der Abfahrt an jedem Punkt der Fahrt.</param>
    private sealed record Abschnitt(Platzfahrt Weg, int Minuten, IReadOnlyList<Marktfenster> Fenster, double Ringminute, double MeterJeMinute, double[] Bis);

    /// <param name="vonAnkunft">Minute 0 ist die Ankunft (sonst die Abfahrt). Fenster zählen immer rückwärts von der Ankunft bzw. vorwärts von der Abfahrt, auch wenn
    /// Mindest- oder Höchstdauer greifen.</param>
    private Abschnitt Rechnen(Platzfahrt f, Karren karren, bool vonAnkunft)
    {
        var meterJeMinute = Math.Max(karren.Daten.MeterJeMinute, 1e-9);
        var bis = new double[f.Punkte.Count];
        for (var i = 0; i < f.Stuecke.Count; i++) bis[i + 1] = bis[i] + _w.Fahrminuten(new[] { f.Stuecke[i] }, meterJeMinute);
        var null_ = vonAnkunft ? bis[^1] : 0;
        double Bei(int punkt) => bis[punkt] - null_;
        var m = Karrenmasse.Von(Karrenmasse.Klasse(karren.Typ));
        var fenster = new List<Marktfenster>();
        foreach (var t in f.Teile)
        {
            double meter = 0, minuten = 0;
            for (var i = t.VonStueck; i < t.BisStueck; i++)
            {
                meter += f.Stuecke[i].Laenge;
                minuten += bis[i + 1] - bis[i];
            }
            var q = meter > 0 ? minuten / meter : 1 / meterJeMinute;
            fenster.Add(Fenster(t, q, Bei(t.AnkerPunkt), m, Ring.Rangierbereich(t.Anschluss)));
        }
        return new Abschnitt(f, _w.Reisezeit(f, karren), fenster, f.Halt >= 0 ? 0 : Bei(f.KantePunkt), meterJeMinute, bis);
    }

    /// <summary>Die Belegung eines Stücks enge Straße. <paramref name="q"/> Minuten je Meter der Bahn, <paramref name="anker"/> Minute an der inneren Stelle.</summary>
    internal static Marktfenster Fenster(Strassenteil t, double q, double anker, Karrenmasse m, double rangierbereich)
    {
        var strasse = t.StelleAussen - t.StelleInnen;
        var f = new Marktfenster
        {
            Strasse = t.Anschluss, Richtung = t.Hinein ? 1 : -1, StelleAussen = t.StelleAussen, StelleInnen = t.StelleInnen, Anker = anker, VonAussen = t.VonAussen,
            Stellplatz = t.AmStellplatz, Nase = m.Vorn * q, Heck = (m.Laenge - m.Vorn) * q, Folge = Abstand * q,
        };
        var dahinter = m.Laenge - m.Vorn;
        if (t.AmStellplatz)
        {
            var je = strasse > 1e-9 ? (t.Meter - t.ImRangierbereich) / strasse * q : q;
            f = f with { MinutenJeMeter = je, Versatz = t.ImRangierbereich * q };
            return t.Hinein
                ? f with
                {
                    Von = anker - (t.Meter + (t.AmHof ? Dazu : m.Vorn)) * q, Bis = anker, RangierVon = anker - (t.ImRangierbereich + m.Vorn) * q, RangierBis = anker,
                }
                : f with
                {
                    Von = anker, Bis = anker + (t.Meter + (t.AmHof ? m.Laenge : dahinter)) * q, RangierVon = anker, RangierBis = anker + (t.ImRangierbereich + dahinter) * q,
                };
        }
        if (t.AmRing)
        {
            f = f with { MinutenJeMeter = strasse > 1e-9 ? t.Meter / strasse * q : q };
            return t.Hinein
                ? f with
                {
                    Von = anker - (t.Meter + (t.VonAussen ? m.Vorn : Dazu)) * q, Bis = anker + dahinter * q,
                    RangierVon = anker - (t.ImRangierbereich + m.Vorn) * q, RangierBis = anker + (dahinter + AmStellplatzVorbei) * q,
                }
                : f with
                {
                    Von = anker - m.Vorn * q, Bis = anker + (t.Meter + (t.VonAussen ? dahinter : m.Laenge)) * q,
                    RangierVon = anker - (m.Vorn + AmStellplatzVorbei) * q, RangierBis = anker + (t.ImRangierbereich + dahinter) * q,
                };
        }
        // nur ein Stück der engen Straße: Wer mittendrin dazukommt, zählt ab dort (die Nase 2,70 voraus); wer sie dort verlässt, bis dort und noch eine ganze Länge
        f = f with { MinutenJeMeter = q };
        var imRangierbereich = t.StelleInnen < rangierbereich - 0.01 ? Math.Min(rangierbereich, t.StelleAussen) - t.StelleInnen : (double?)null;
        return t.Hinein
            ? f with
            {
                Von = anker - (strasse + (t.VonAussen ? m.Vorn : Dazu)) * q, Bis = anker + m.Laenge * q,
                RangierVon = anker - (imRangierbereich + m.Vorn) * q, RangierBis = imRangierbereich is null ? null : anker + dahinter * q,
            }
            : f with
            {
                Von = anker - Dazu * q, Bis = anker + (strasse + (t.VonAussen ? dahinter : m.Laenge)) * q,
                RangierVon = imRangierbereich is null ? null : anker - m.Vorn * q, RangierBis = anker + (imRangierbereich + dahinter) * q,
            };
    }

    /// <summary>Abstand hinter einem Karren, so weit reicht die Nase voraus, wenn er mittendrin dazukommt, und so weit steht ein Handkarren am Stellplatz über die Kante (Meter).</summary>
    private const double Abstand = 1.50, Dazu = 2.70, AmStellplatzVorbei = 1.80;

    // ── Regeln ──────────────────────────────────────────────────────────────

    /// <summary>Regeln 2 bis 5: Passt die Fahrt, wenn ihre Minute 0 auf <paramref name="minute"/> fällt?</summary>
    private bool WegFrei(Abschnitt a, long minute, List<Marktbuchung> andere)
    {
        foreach (var b in andere)
        {
            foreach (var f in b.Fenster)
                foreach (var g in a.Fenster)
                    if (!Marktfenster.Vertragen(f, g, minute, Ring.Rangierbereich)) return false;
            if (a.Weg.Ring is { } meine)
                foreach (var (bewegung, zeit) in b.Ringfahrten)
                    if (Gesperrt(bewegung, zeit, meine, minute + a.Ringminute)) return false;
        }
        return true;
    }

    /// <summary>Die anderen Fahrten von und zu den Höfen, an denen diese Fahrt beginnt oder endet: von Karren aller Arten oder nur von denen, zu denen er den Abstand immer hält (<see cref="Hofabstand.Immer"/>).</summary>
    private List<Hofabstand.Hoffahrt> Hofnachbarn(Karren karren, List<Marktbuchung> andere, bool alleArten, params Fahrziel[] orte)
    {
        var hoefe = new List<Kartenort>();
        foreach (var o in orte)
            if (_w.HofVon(o, karren) is { } h) hoefe.Add(h.Hof);
        bool Dort((Kartenort Anker, Kartenort Hof)? hof) => hof is { } x && hoefe.Any(h => h.Abstand(x.Hof) < 0.05);
        var liste = new List<Hofabstand.Hoffahrt>();
        foreach (var b in andere)
        {
            if (b.Karren is not { } k || !alleArten && !Hofabstand.Immer(Karrenmasse.Klasse(karren.Typ), b.Klasse) || !Dort(b.Starthof ?? _w.HofVon(b.Start, k)) && !Dort(_w.HofVon(b.Ziel, k))) continue;
            liste.AddRange(_w.Hofzeiten(b, vomHalt: false));
            if (b.Halt is not null && !b.OhneEnde) liste.AddRange(_w.Hofzeiten(b, vomHalt: true));
        }
        return liste;
    }

    /// <summary>Regel 6: Hält die Hälfte dieser Buchung (zum Halt bzw. Ziel oder vom Halt weg) Abstand zu den anderen Wagen ihres Hofs?</summary>
    private bool HofFrei(List<Hofabstand.Hoffahrt> nachbarn, bool vomHalt, Func<Marktbuchung> buchung)
    {
        if (nachbarn.Count == 0) return true;
        foreach (var meine in _w.Hofzeiten(buchung(), vomHalt))
            foreach (var n in nachbarn)
                if (!meine.Frei(n)) return false;
        return true;
    }

    private bool Gesperrt(Ringbewegung a, double ta, Ringbewegung b, double tb)
    {
        var d = ta - tb;
        foreach (var s in Ring.Sperren(a, MeterJeMinute(a.Art), b, MeterJeMinute(b.Art)))
            if (s.Von - 1 < d && d < s.Bis + 1) return true;
        return false;
    }

    private double MeterJeMinute(Karrenklasse art)
    {
        foreach (var (typ, daten) in _w.Daten.Logistik.Karren.OrderBy(x => x.Key, StringComparer.Ordinal))
            if (Karrenmasse.Klasse(typ) == art) return Math.Max(daten.MeterJeMinute, 1e-9);
        return 1;
    }

    /// <summary>Regel 1: Ist dieser Halt von Ankunft bis Abfahrt frei? <paramref name="bis"/> null: ohne Ende.</summary>
    private static bool HaltFrei(int halt, long von, long? bis, List<Marktbuchung> andere)
    {
        var e = halt >= Marktring.LangeHalte ? 1 : 0;
        foreach (var b in andere)
        {
            if (b.Halt != halt) continue;
            if (bis is { } ab && ab + e <= b.Ankunft) continue;
            if (b.HaltBis is { } weg && weg + e <= von) continue;
            return false;
        }
        return true;
    }

    /// <summary>Regel 6 für die ganze Buchung: zum Halt bzw. Ziel und vom Halt weg.</summary>
    private bool HofFrei(Marktbuchung a, List<Hofabstand.Hoffahrt> nachbarn) =>
        HofFrei(nachbarn, false, () => a) && (a.Halt is null || a.OhneEnde || HofFrei(nachbarn, true, () => a));

    /// <summary>Welche Regel zwei Buchungen verletzen (null: keine) – für Tests. Den Abstand am Hof prüft sie nur zwischen Karren derselben Art: Bei verschiedenen hängt er davon ab, wer zuerst gebucht hat.</summary>
    internal string? Verletzt(Marktbuchung a, Marktbuchung b)
    {
        if (a.Halt is { } h && !HaltFrei(h, a.Ankunft, a.HaltBis, new List<Marktbuchung> { b })) return "Halt";
        foreach (var f in a.Fenster)
            foreach (var g in b.Fenster)
                if (!Marktfenster.Vertragen(f, g, 0, Ring.Rangierbereich)) return "Straße";
        foreach (var (x, tx) in a.Ringfahrten)
            foreach (var (y, ty) in b.Ringfahrten)
                if (Gesperrt(x, tx, y, ty)) return "Ring";
        if (a.Klasse == b.Klasse && !HofFrei(a, Hofnachbarn(a.Karren!, new List<Marktbuchung> { b }, false, a.Start, a.Ziel))) return "Hof";
        return null;
    }

    // ── Suche ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Wie viele Halte am neuen Platz dieser Karren nehmen könnte: für seine Art, für ihn erreichbar, ohne Buchung ohne Ende.
    /// <paramref name="ausser"/>: Karren, deren alte Buchung der Befehl ersetzt – sie zählen nicht mit.
    /// </summary>
    public int FreieHalte(Karren karren, IReadOnlyList<Karren>? ausser = null)
    {
        if (_w.Marktring is null) return 0;
        var andere = Andere(karren, ausser, null);
        return _w.HalteFuer(karren, _w.StandortZiel(karren)).Count(h => !andere.Any(b => b.OhneEnde && b.Halt == h.Halt));
    }

    private List<Marktbuchung> Andere(Karren karren, IReadOnlyList<Karren>? ersetzt, IReadOnlyList<Marktbuchung>? dazu)
    {
        // nur lesen: Eine Vorschau ändert nichts. Gelöscht werden verwaiste Buchungen jede Minute (Aufraeumen)
        var liste = new List<Marktbuchung>();
        foreach (var b in _liste)
            if (!Verwaist(b) && !ReferenceEquals(b, karren.Buchung) && (ersetzt is null || !ersetzt.Any(k => ReferenceEquals(k.Buchung, b)))) liste.Add(b);
        if (dazu is not null) liste.AddRange(dazu);
        return liste;
    }

    /// <summary>
    /// Sucht die beste Buchung für eine Fahrt und trägt sie nicht ein (<see cref="Eintragen"/>). Prüfung, Antwort und Ausführung eines Befehls rufen dieselbe Suche.
    /// </summary>
    /// <param name="von">Wo der Karren steht. Steht er am neuen Platz, wird die Ausfahrt gesucht.</param>
    /// <param name="ab">Ab dieser Minute.</param>
    /// <param name="stand">Standzeit am neuen Platz mit anschließender Heimfahrt; null: Halt ohne Ende (zählt nur, wenn das Ziel der neue Platz ist).</param>
    /// <param name="spaetestens">Spätestens zu dieser Minute muss er losfahren (null: egal).</param>
    /// <param name="ersetzt">Karren, deren Buchung derselbe Befehl ersetzt.</param>
    /// <param name="dazu">Buchungen, die derselbe Befehl schon gefunden hat.</param>
    public Marktsuche Suchen(Karren karren, Fahrziel von, Fahrziel ziel, long ab, int? stand = null, long? spaetestens = null,
        IReadOnlyList<Karren>? ersetzt = null, IReadOnlyList<Marktbuchung>? dazu = null)
    {
        if (_w.Marktring is null) return new Marktsuche(Suchausgang.BrauchtKeine);
        var andere = Andere(karren, ersetzt, dazu);
        var frueh = Suchen(karren, von, ziel, ab, stand, spaetestens, andere, null);
        if (frueh.Buchung is not { } b || HofFrei(b, Hofnachbarn(karren, andere, true, b.Start, b.Ziel))) return frueh;
        // hinter einem kleineren Karren vom selben Hof: Abstand nur, wenn er kaum aufhält
        const int mehr = Hofabstand.Hoechstens;
        var frist = new Frist(b.Abfahrt + mehr, b.Ankunft + mehr, (b.HaltBis ?? b.Ankunft) + mehr, (b.Daheim ?? b.Ankunft) + mehr);
        return Suchen(karren, von, ziel, ab, stand, spaetestens, andere, frist) is { Buchung: not null } spaeter ? spaeter : frueh;
    }

    /// <summary>
    /// Bis dahin muss er spätestens losfahren, ankommen, den Halt verlassen und daheim sein. Die Abfahrt zählt eigens: Mit einem anderen Halt oder nach dem Öffnen des Stadttors kann
    /// er viel später losfahren und doch fast zur selben Zeit ankommen.
    /// </summary>
    internal readonly record struct Frist(long Ab, long An, long Weg, long Daheim);

    /// <param name="frist">Abstand am Hof auch zu kleineren Karren, wenn es in dieser Frist geht (null: nur zu gleichen und größeren).</param>
    internal Marktsuche Suchen(Karren karren, Fahrziel von, Fahrziel ziel, long ab, int? stand, long? spaetestens, List<Marktbuchung> andere, Frist? frist)
    {
        var platz = Fahrziel.Markt(Ring.Platz.Kennung);
        if (von == platz && karren.Buchung is { Halt: { } halt } eigene) return Ausfahrt(karren, eigene, halt, ziel, ab, spaetestens, andere, frist);
        if (ziel == platz) return stand is { } minuten ? MitHeimfahrt(karren, von, ab, minuten, andere, frist) : OhneEnde(karren, von, ab, andere, frist);
        return Durchfahrt(karren, von, ziel, ab, spaetestens, andere, frist);
    }

    /// <summary>Punkte 1 und 2 der Suche: Hinfahrt, Halt und Heimfahrt, am frühesten daheim; bei Gleichstand der erste Halt und so kurz wie möglich stehen.</summary>
    private Marktsuche MitHeimfahrt(Karren karren, Fahrziel von, long ab, int stand, List<Marktbuchung> andere, Frist? frist)
    {
        var torHin = _w.HaeltAmTor(karren, von);
        var torHeim = _w.HaeltAmTor(karren, Fahrziel.Betrieb(karren.Heimat));
        var heimat = Fahrziel.Betrieb(karren.Heimat);
        var nachbarn = Hofnachbarn(karren, andere, frist is not null, von, heimat);
        (long Daheim, long An, long Weg, int Halt, Abschnitt Hin, Abschnitt Heim, (long, long)? Bruecke)? best = null;
        foreach (var (halt, wegHin, wegHeim) in _w.HalteFuer(karren, von))
        {
            var (hin, heim) = (Rechnen(wegHin, karren, vonAnkunft: true), Rechnen(wegHeim, karren, vonAnkunft: false));
            long? grenze = null;
            foreach (var b in andere)
                if (b.OhneEnde && b.Halt == halt && (grenze is null || b.Ankunft < grenze)) grenze = b.Ankunft;
            bool An(long a) => (frist is null || Torwarten(karren, hin, ab, a - hin.Minuten, torHin).Abfahrt <= frist.Value.Ab) && (!torHin || _w.TorOffen(a)) && Brueckenhalt(hin, a - hin.Minuten) is null && WegFrei(hin, a, andere)
                && HofFrei(nachbarn, false, () => NeuerHalt(karren, von, ab, a, halt, hin, torHin));
            long Daheim(long d, (long Von, long Bis)? b) => d + heim.Minuten + (b is { } w ? w.Bis - w.Von : 0);
            bool Heim(long d) => WegFrei(heim, d, andere) && HofFrei(nachbarn, true, () =>
                Brueckenhalt(heim, d) is var b ? MitAusfahrt(NeuerHalt(karren, von, ab, d - stand, halt, hin, torHin), heim, heimat, d, Daheim(d, b), b) : null!);

            for (var a = ab + hin.Minuten; (grenze is null || a < grenze) && (best is null || a + stand + heim.Minuten < best.Value.Daheim) && (frist is null || a <= frist.Value.An); a++)
            {
                if (torHin && !_w.TorOffen(a))
                {
                    a = _w.TorWiederAuf(a) - 1;
                    continue;
                }
                if (!HaltFrei(halt, a, a + stand, andere) || !An(a)) continue;
                var d = a + stand;
                while (true)
                {
                    if (torHeim && !_w.TorOffen(d)) d = _w.TorWiederAuf(d);
                    if (!HaltFrei(halt, a, d, andere) || frist is { } f && (d > f.Weg || Daheim(d, null) > f.Daheim)) { d = -1; break; }
                    if (Heim(d)) break;
                    d++;
                }
                if (d < 0) continue;
                var bruecke = Brueckenhalt(heim, d);
                var daheim = Daheim(d, bruecke);
                if (daheim > frist?.Daheim) continue;
                if (best is null || daheim < best.Value.Daheim)
                {
                    // so spät wie möglich ankommen (kürzer stehen)
                    for (var spaet = Math.Min(d - stand, frist?.An ?? long.MaxValue); spaet > a; spaet--)
                        if (HaltFrei(halt, spaet, d, andere) && An(spaet)) { a = spaet; break; }
                    best = (daheim, a, d, halt, hin, heim, bruecke);
                }
                break; // eine spätere Ankunft an diesem Halt ist nie früher daheim
            }
        }
        if (best is not var (heimAn, an, weg, h, fHin, fHeim, warten)) return new Marktsuche(Suchausgang.KeinHalt);
        var buchung = NeuerHalt(karren, von, ab, an, h, fHin, torHin);
        return new Marktsuche(Suchausgang.Gefunden, MitAusfahrt(buchung, fHeim, heimat, weg, heimAn, warten));
    }

    /// <summary>Punkt 7: Halt ohne Ende. Nur Halte ohne andere Buchung ohne Ende, erst nach der letzten Buchung dieses Halts.</summary>
    private Marktsuche OhneEnde(Karren karren, Fahrziel von, long ab, List<Marktbuchung> andere, Frist? frist)
    {
        var tor = _w.HaeltAmTor(karren, von);
        var nachbarn = Hofnachbarn(karren, andere, frist is not null, von);
        (long Summe, long An, int Halt, Abschnitt Hin)? best = null;
        foreach (var (halt, wegHin, wegHeim) in _w.HalteFuer(karren, von))
        {
            if (andere.Any(b => b.OhneEnde && b.Halt == halt)) continue;
            var hin = Rechnen(wegHin, karren, vonAnkunft: true);
            var heim = _w.Reisezeit(wegHeim, karren);
            for (var a = ab + hin.Minuten; (best is null || a + heim < best.Value.Summe) && (frist is null || a <= frist.Value.An); a++)
            {
                if (tor && !_w.TorOffen(a))
                {
                    a = _w.TorWiederAuf(a) - 1;
                    continue;
                }
                if (!HaltFrei(halt, a, null, andere) || Brueckenhalt(hin, a - hin.Minuten) is not null || !WegFrei(hin, a, andere)) continue;
                if (frist is not null && Torwarten(karren, hin, ab, a - hin.Minuten, tor).Abfahrt > frist.Value.Ab) continue;
                if (!HofFrei(nachbarn, false, () => NeuerHalt(karren, von, ab, a, halt, hin, tor))) continue;
                best = (a + heim, a, halt, hin);
                break;
            }
        }
        return best is var (_, an, h, fahrt) ? new Marktsuche(Suchausgang.Gefunden, NeuerHalt(karren, von, ab, an, h, fahrt, tor)) : new Marktsuche(Suchausgang.KeinHalt);
    }

    /// <summary>Punkt 8: die früheste freie Minute für den Weg hinaus.</summary>
    private Marktsuche Ausfahrt(Karren karren, Marktbuchung eigene, int halt, Fahrziel ziel, long ab, long? spaetestens, List<Marktbuchung> andere, Frist? frist)
    {
        if (_w.WegVomHalt(karren, halt, ziel) is not { } weg) return new Marktsuche(Suchausgang.BrauchtKeine);
        var tor = _w.HaeltAmTor(karren, ziel);
        var fahrt = Rechnen(weg, karren, vonAnkunft: false);
        var nachbarn = Hofnachbarn(karren, andere, frist is not null, ziel);
        for (var d = Math.Max(ab, eigene.Ankunft); (spaetestens is null || d <= spaetestens) && (frist is null || d <= frist.Value.Weg && d + fahrt.Minuten <= frist.Value.Daheim); d++)
        {
            if (tor && !_w.TorOffen(d))
            {
                d = _w.TorWiederAuf(d) - 1;
                continue;
            }
            if (!WegFrei(fahrt, d, andere)) continue;
            var bruecke = Brueckenhalt(fahrt, d);
            var buchung = MitAusfahrt(eigene, fahrt, ziel, d, d + fahrt.Minuten + (bruecke is { } w ? w.Bis - w.Von : 0), bruecke);
            if (HofFrei(nachbarn, true, () => buchung) && !(buchung.Daheim > frist?.Daheim)) return new Marktsuche(Suchausgang.Gefunden, buchung);
        }
        return new Marktsuche(Suchausgang.BisDahinNichtFrei);
    }

    private Marktsuche Durchfahrt(Karren karren, Fahrziel von, Fahrziel ziel, long ab, long? spaetestens, List<Marktbuchung> andere, Frist? frist)
    {
        if (_w.WegOhneHalt(karren, von, ziel) is not { Buchen: true } weg) return new Marktsuche(Suchausgang.BrauchtKeine);
        var (torHin, torHeim) = (_w.HaeltAmTor(karren, von), _w.HaeltAmTor(karren, ziel));
        if (torHin && torHeim) (torHin, torHeim) = (false, false); // von Umland zu Umland hält das Tor nie auf (wie überall)
        var vonAnkunft = !torHeim && !(von.Art != Fahrzielart.Betrieb && ziel.Art == Fahrzielart.Betrieb);
        var f = Rechnen(weg, karren, vonAnkunft);
        var nachbarn = Hofnachbarn(karren, andere, frist is not null, von, ziel);
        for (var t = ab; (spaetestens is null || t <= spaetestens) && (frist is null || t + f.Minuten <= frist.Value.An); t++)
        {
            if (torHin && !_w.TorOffen(t + f.Minuten))
            {
                t = _w.TorWiederAuf(t + f.Minuten) - f.Minuten - 1;
                continue;
            }
            if (torHeim && !_w.TorOffen(t))
            {
                t = _w.TorWiederAuf(t) - 1;
                continue;
            }
            if (Brueckenhalt(f, t) is not null || !WegFrei(f, vonAnkunft ? t + f.Minuten : t, andere)) continue;
            var anker = vonAnkunft ? t + f.Minuten : t;
            var (abfahrt, torVon, torBis) = Torwarten(karren, f, ab, t, torHin);
            if (abfahrt > frist?.Ab) continue;
            var buchung = new Marktbuchung
            {
                Karrennummer = karren.Karrennummer, Karren = karren, Klasse = Karrenmasse.Klasse(karren.Typ), Automatisch = _w.FaehrtAutomatisch(karren),
                Art = von.Art != Fahrzielart.Betrieb && ziel.Art == Fahrzielart.Betrieb ? Buchungsart.DurchfahrtZurueck : Buchungsart.DurchfahrtHin,
                Start = von, Ziel = ziel, Anfrage = ab, Abfahrt = abfahrt, Ankunft = t + f.Minuten, TorVon = torVon, TorBis = torBis,
                Von = f.Weg.Von >= 0 ? f.Weg.Von : null, Nach = f.Weg.Nach >= 0 ? f.Weg.Nach : null,
                Fenster = f.Fenster.Select(x => x.Verschoben(anker)).ToList(), FensterHin = f.Fenster.Count, MinutenHin = f.Bis, AbAbfahrt = !vonAnkunft,
                Ringfahrten = f.Weg.Ring is { } r ? new[] { (r, anker + f.Ringminute) } : Array.Empty<(Ringbewegung, double)>(),
            };
            if (HofFrei(nachbarn, false, () => buchung)) return new Marktsuche(Suchausgang.Gefunden, buchung);
        }
        return new Marktsuche(Suchausgang.BisDahinNichtFrei);
    }

    /// <summary>Wartezeit an der Klappbrücke, wenn er dann abführe (null: keine).</summary>
    private (long Von, long Bis)? Brueckenhalt(Abschnitt f, long abfahrt) =>
        _w.Klappbruecke.Halt(f.Weg.Stuecke, abfahrt, f.Minuten) is { } o ? (o.Von, o.Bis) : null;

    /// <summary>
    /// Läge die Abfahrt aus dem Umland in der Zeit, in der das Tor zu ist, fährt er sofort und wartet vor dem Tor, bis er weiter muss.
    /// </summary>
    private (long Abfahrt, long? TorVon, long? TorBis) Torwarten(Karren karren, Abschnitt f, long anfrage, long abfahrt, bool tor)
    {
        if (!tor || abfahrt <= anfrage || _w.TorOffen(abfahrt)) return (abfahrt, null, null);
        var bisTor = _w.MinutenBisZumTor(f.Weg, f.Minuten);
        return (anfrage, anfrage + bisTor, abfahrt + bisTor);
    }

    private Marktbuchung NeuerHalt(Karren karren, Fahrziel von, long anfrage, long an, int halt, Abschnitt hin, bool tor)
    {
        var (abfahrt, torVon, torBis) = Torwarten(karren, hin, anfrage, an - hin.Minuten, tor);
        return new Marktbuchung
        {
            Karrennummer = karren.Karrennummer, Karren = karren, Klasse = Karrenmasse.Klasse(karren.Typ), Automatisch = _w.FaehrtAutomatisch(karren), Art = Buchungsart.Halt,
            Start = von, Ziel = Fahrziel.Markt(Ring.Platz.Kennung), Anfrage = anfrage, Abfahrt = abfahrt, Ankunft = an, Halt = halt, Von = hin.Weg.Von, TorVon = torVon, TorBis = torBis,
            Fenster = hin.Fenster.Select(x => x.Verschoben(an)).ToList(), FensterHin = hin.Fenster.Count, MinutenHin = hin.Bis,
            Ringfahrten = hin.Weg.Ring is { } r ? new[] { (r, (double)an) } : Array.Empty<(Ringbewegung, double)>(),
        };
    }

    private static Marktbuchung MitAusfahrt(Marktbuchung b, Abschnitt hinaus, Fahrziel ziel, long weg, long daheim, (long, long)? bruecke)
    {
        var neu = b.MitAusfahrt(ziel, weg, daheim, hinaus.Weg.Nach, hinaus.Fenster.Select(x => x.Verschoben(weg)).ToList(), bruecke, hinaus.Bis);
        neu.Ringfahrten = b.Ringfahrten.Take(1).Concat(hinaus.Weg.Ring is { } r ? new[] { (r, (double)weg) } : Array.Empty<(Ringbewegung, double)>()).ToList();
        return neu;
    }

    // ── Eintragen, löschen, speichern ───────────────────────────────────────

    /// <summary>Trägt eine gefundene Buchung ein. Sie ersetzt die laufende Buchung dieses Karrens.</summary>
    internal void Eintragen(Karren karren, Marktbuchung b)
    {
        if (karren.Buchung is { } alt) _liste.Remove(alt);
        _w.KarrennummerGeben(karren); // erst jetzt: Die Suche allein vergibt keine Nummer
        b.Karrennummer = karren.Karrennummer;
        if (b.Nummer == 0) b.Nummer = (_liste.Count == 0 ? 0 : _liste.Max(x => x.Nummer)) + 1;
        b.Starthof ??= _w.HofVon(b.Start, karren);
        b.Karren = karren;
        karren.Buchung = b;
        var i = _liste.Count;
        while (i > 0 && _liste[i - 1].Nummer > b.Nummer) i--;
        _liste.Insert(i, b);
    }

    /// <summary>Der Karren ist am Ziel: Die Buchung ist für ihn erledigt, ihre Fenster bleiben belegt, bis das letzte zu Ende ist.</summary>
    internal void Erledigen(Karren karren)
    {
        if (karren.Buchung is not { } b) return;
        b.Erledigt = true;
        karren.Buchung = null;
    }

    /// <summary>Die laufende Buchung fällt weg (neuer Befehl, Wechsel, Verkauf).</summary>
    internal void Streichen(Karren karren)
    {
        if (karren.Buchung is not { } b) return;
        _liste.Remove(b);
        karren.Buchung = null;
    }

    /// <summary>Alle Buchungen eines Karrens fallen weg (verkauft, Haus am Ende).</summary>
    internal void Freigeben(Karren karren)
    {
        _liste.RemoveAll(b => ReferenceEquals(b.Karren, karren) || b.Karrennummer == karren.Karrennummer);
        karren.Buchung = null;
    }

    private bool Verwaist(Marktbuchung b) => b.Karren is not { } k || !_w.KarrenGibtEs(k);

    /// <summary>Buchungen von Karren, die es nicht mehr gibt oder deren Haus am Ende ist.</summary>
    private void VerwaisteLoeschen()
    {
        for (var i = _liste.Count - 1; i >= 0; i--)
            if (Verwaist(_liste[i]))
            {
                if (_liste[i].Karren is { } weg && ReferenceEquals(weg.Buchung, _liste[i])) weg.Buchung = null;
                _liste.RemoveAt(i);
            }
    }

    /// <summary>Jede Minute: abgelaufene und verwaiste Buchungen vergessen.</summary>
    internal void Aufraeumen(long jetzt)
    {
        if (_liste.Count == 0) return;
        VerwaisteLoeschen();
        // zwei Minuten länger als belegt: Die Abfahrtsminute am Stellplatz zählt mit, Fenster werden aufgerundet
        _liste.RemoveAll(b => b.Erledigt && b.BelegtBis is { } bis && bis + 2 < jetzt);
    }

    internal List<MarktbuchungStand>? Sichern() => _liste.Count == 0 ? null : _liste.Select(b => new MarktbuchungStand
    {
        Nummer = b.Nummer, Karrennummer = b.Karrennummer, Art = b.Art, Klasse = b.Klasse, StartArt = b.Start.Art, Start = b.Start.Name, ZielArt = b.Ziel.Art, Ziel = b.Ziel.Name,
        Anfrage = b.Anfrage, Abfahrt = b.Abfahrt, Ankunft = b.Ankunft, HaltBis = b.HaltBis, Daheim = b.Daheim, Halt = b.Halt, Von = b.Von, Nach = b.Nach,
        Losgefahren = b.Losgefahren, Automatisch = b.Automatisch, Erledigt = b.Erledigt, TorVon = b.TorVon, TorBis = b.TorBis, BrueckeVon = b.BrueckeVon, BrueckeBis = b.BrueckeBis,
        FensterHin = b.FensterHin, Fenster = b.Fenster.ToList(), AbAbfahrt = b.AbAbfahrt,
        MinutenHin = b.Erledigt ? null : b.MinutenHin, MinutenHeim = b.Erledigt ? null : b.MinutenHeim, // wer am Ziel ist, hat keine Bahn mehr
        Starthof = !b.Erledigt && b.Starthof is var (anker, hof) ? new[] { anker.X, anker.Z, hof.X, hof.Z } : null,
    }).ToList();

    internal void Wiederherstellen(IReadOnlyList<MarktbuchungStand>? stand)
    {
        _liste.Clear();
        if (stand is null || _w.Marktring is not { } ring) return;
        var karren = new Dictionary<int, Karren>();
        foreach (var k in _w.AlleKarren) if (k.Karrennummer > 0) karren[k.Karrennummer] = k;
        foreach (var s in stand.OrderBy(s => s.Nummer))
        {
            if (!karren.TryGetValue(s.Karrennummer, out var k)) continue;
            var b = new Marktbuchung
            {
                Nummer = s.Nummer, Karrennummer = s.Karrennummer, Karren = k, Art = s.Art, Klasse = s.Klasse, Start = new Fahrziel(s.StartArt, s.Start), Ziel = new Fahrziel(s.ZielArt, s.Ziel),
                Anfrage = s.Anfrage, Abfahrt = s.Abfahrt, Ankunft = s.Ankunft, HaltBis = s.HaltBis, Daheim = s.Daheim, Halt = s.Halt, Von = s.Von, Nach = s.Nach,
                Losgefahren = s.Losgefahren, Automatisch = s.Automatisch, Erledigt = s.Erledigt, TorVon = s.TorVon, TorBis = s.TorBis, BrueckeVon = s.BrueckeVon, BrueckeBis = s.BrueckeBis,
                FensterHin = s.FensterHin, Fenster = s.Fenster.ToList(), AbAbfahrt = s.AbAbfahrt, MinutenHin = s.MinutenHin, MinutenHeim = s.MinutenHeim,
                Starthof = s.Starthof is { Length: 4 } h ? (new Kartenort(h[0], h[1]), new Kartenort(h[2], h[3])) : null,
            };
            if (b.Klasse != Karrenklasse.Handkarren) b.Ringfahrten = RingfahrtenVon(b, ring);
            if (!b.Erledigt) k.Buchung = b;
            _liste.Add(b);
        }
    }

    /// <summary>Die Bewegungen im Ring aus den gespeicherten Feldern (nach dem Laden).</summary>
    private static IReadOnlyList<(Ringbewegung, double)> RingfahrtenVon(Marktbuchung b, Marktring ring)
    {
        var liste = new List<(Ringbewegung, double)>();
        if (b.Halt is { } halt)
        {
            if (b.Von is { } von) liste.Add((ring.Bewegung(b.Klasse, von, halt, -1), b.Ankunft));
            if (b.HaltBis is { } bis && b.Nach is { } nach) liste.Add((ring.Bewegung(b.Klasse, -1, halt, nach), bis));
        }
        else if (b.Von is { } ein && b.Nach is { } aus && b.Fenster.FirstOrDefault(f => f.Richtung > 0 && f.Strasse == ein && f.StelleInnen == 0) is { } f0)
            liste.Add((ring.Bewegung(b.Klasse, ein, -1, aus), f0.Anker));
        return liste;
    }
}

/// <summary>Eine Buchung im Spielstand (nur Karten mit Ringfahrbahn, Datenversion 117).</summary>
public sealed class MarktbuchungStand
{
    public int Nummer { get; init; }
    public int Karrennummer { get; init; }
    public Buchungsart Art { get; init; }
    public Karrenklasse Klasse { get; init; }
    public Fahrzielart StartArt { get; init; }
    public string Start { get; init; } = "";
    public Fahrzielart ZielArt { get; init; }
    public string Ziel { get; init; } = "";
    public long Anfrage { get; init; }
    public long Abfahrt { get; init; }
    public long Ankunft { get; init; }

    /// <summary>Leer (samt <see cref="Daheim"/> und <see cref="Nach"/>): Halt ohne Ende.</summary>
    public long? HaltBis { get; init; }
    public long? Daheim { get; init; }
    public int? Halt { get; init; }
    public int? Von { get; init; }
    public int? Nach { get; init; }
    public bool Losgefahren { get; init; }
    public bool Automatisch { get; init; }
    public bool Erledigt { get; init; }
    public long? TorVon { get; init; }
    public long? TorBis { get; init; }
    public long? BrueckeVon { get; init; }
    public long? BrueckeBis { get; init; }
    public int FensterHin { get; init; }
    public List<Marktfenster> Fenster { get; init; } = new();

    /// <summary>Zählen die Fenster einer Durchfahrt ab der Abfahrt (sonst rückwärts von der Ankunft)?</summary>
    public bool AbAbfahrt { get; init; }

    /// <summary>Gerechnete Minuten an jedem Punkt der Fahrt zum Halt bzw. Ziel und der Fahrt vom Halt weg, wie beim Buchen.</summary>
    public double[]? MinutenHin { get; init; }
    public double[]? MinutenHeim { get; init; }

    /// <summary>Halteplatz und Hof des Startbetriebs (x, z, x, z); leer, wenn die Fahrt an einem Handelsort begann.</summary>
    public double[]? Starthof { get; init; }
}
