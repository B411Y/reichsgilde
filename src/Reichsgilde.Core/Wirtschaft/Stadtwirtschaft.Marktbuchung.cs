using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Die Marktbuchungen in der Stadtwirtschaft: Anfragen der Karren (automatisch am Ende jeder Minute, selbst gefahren mit dem Befehl), Wege und Tore für
/// die Suche, Abfragen für Darstellung und Oberfläche. Nur auf Karten mit Ringfahrbahn; sonst ruht hier alles.
/// </summary>
public sealed partial class Stadtwirtschaft
{
    private Marktbuchungen? _marktbuchungen;

    /// <summary>Die Buchungen am Marktplatz mit Ringfahrbahn (leer ohne einen).</summary>
    public Marktbuchungen Marktbuchungen => _marktbuchungen ??= new Marktbuchungen(this);

    /// <summary>
    /// Die Buchung, auf deren Abfahrt dieser Karren wartet oder mit der er fährt – null: keine, auch sobald er am Ziel ist (nach einem Halt am neuen Platz erst
    /// dort, wohin er von da fährt). Wer am neuen Platz steht, hat also immer eine.
    /// </summary>
    public Marktbuchung? BuchungVon(Karren karren) => karren.Buchung;

    /// <summary>Alle Karren aller Betriebe in fester Reihenfolge.</summary>
    internal IEnumerable<Karren> AlleKarren => _betriebe.SelectMany(b => b.Karren);

    internal bool KarrenGibtEs(Karren karren) => karren.Heimat.Konto.IstAktiv && _betriebe.Contains(karren.Heimat) && karren.Heimat.Karren.Contains(karren);

    /// <summary>Gibt dem Karren seine feste Nummer, die höchste vorhandene + 1 (nur auf Karten mit Ringfahrbahn, einmal).</summary>
    internal void KarrennummerGeben(Karren karren)
    {
        if (karren.Karrennummer != 0 || Marktring is null) return;
        var hoechste = Marktbuchungen.Alle.Count == 0 ? 0 : Marktbuchungen.Alle.Max(b => b.Karrennummer);
        foreach (var k in AlleKarren) hoechste = Math.Max(hoechste, k.Karrennummer);
        karren.Karrennummer = hoechste + 1;
    }

    /// <summary>Karren ohne Nummer (entstanden, bevor die Karte gesetzt war) bekommen sie vor allen Fahrten der Minute, in der Reihenfolge der Betriebe.</summary>
    private void KarrennummernGeben()
    {
        if (Marktring is null) return;
        foreach (var b in _betriebe)
            foreach (var k in b.Karren)
                if (k.Karrennummer == 0) KarrennummerGeben(k);
    }

    private Karren KarrenMitNummer(Karren karren)
    {
        KarrennummerGeben(karren);
        return karren;
    }

    // ── Orte und Wege für die Suche ─────────────────────────────────────────

    /// <summary>Der Halt, an dem dieser Karren am neuen Platz steht (null: er steht dort nicht).</summary>
    internal int? HaltVon(Karren karren) => karren.Buchung is { Halt: { } h, Losgefahren: true } && karren.StehtAmHandelsort && !karren.ZielHafen ? h : null;

    /// <summary>Wo dieser Karren steht (unterwegs: woher er kommt).</summary>
    internal Fahrziel StandortZiel(Karren karren)
    {
        if (!karren.StehtAmHandelsort) return Fahrziel.Betrieb((karren.Unterwegs ? karren.Herkunft(this) : karren.StandortVon(this)) ?? karren.Heimat);
        if (karren.ZielHafen) return Fahrziel.Hafen;
        return Fahrziel.Markt(karren.MarktKennung ?? MarktwegVon(karren.Heimat, karren.Typ)?.Ziel.Kennung ?? "");
    }

    private Fahrort? OrtVon(Fahrziel ziel, Karren karren)
    {
        switch (ziel.Art)
        {
            case Fahrzielart.Betrieb:
                return BetriebMitName(ziel.Name) is { } b && WegeVon(b, Karrenmasse.Klasse(karren.Typ)) is { } w ? Fahrort.VomHof(w.Start) : null;
            case Fahrzielart.Hafen:
                return HafenwegVon(karren.Heimat, karren.Typ) is { } h ? Fahrort.Handelsort(h.Ziel, h.Hin.Punkte[^1]) : null;
            default:
                return MarktwegVon(karren.Heimat, karren.Typ, ziel.Name) is { Halt: < 0 } m ? Fahrort.Handelsort(m.Ziel, m.Hin.Punkte[^1]) : null;
        }
    }

    /// <summary>Halteplatz und Hof des Betriebs, bei dem eine Fahrt beginnt (null: sie beginnt an einem Handelsort).</summary>
    internal (Kartenort Anker, Kartenort Hof)? HofVon(Fahrziel start, Karren karren) =>
        start.Art == Fahrzielart.Betrieb && BetriebMitName(start.Name) is { } b ? WegeVon(b, Karrenmasse.Klasse(karren.Typ))?.Start : null;

    /// <summary>Die Halte am neuen Platz, die dieser Karren von dort aus erreicht, mit dem Weg hin und dem Weg vom Halt zum eigenen Betrieb.</summary>
    internal IEnumerable<(int Halt, Platzfahrt Hin, Platzfahrt Heim)> HalteFuer(Karren karren, Fahrziel von)
    {
        var heim = HalteVon(karren.Heimat, karren.Typ);
        if (von.Art == Fahrzielart.Betrieb)
        {
            if (BetriebMitName(von.Name) is not { } b) yield break;
            foreach (var h in HalteVon(b, karren.Typ))
                if (heim.FirstOrDefault(x => x.Halt == h.Halt) is { } zurueck) yield return (h.Halt, h.Hin, zurueck.Zurueck);
            yield break;
        }
        if (von.Art == Fahrzielart.Markt && von.Name == Marktring!.Platz.Kennung || OrtVon(von, karren) is not { } start) yield break;
        foreach (var f in HalteAb(start, Karrenmasse.Klasse(karren.Typ)))
            if (heim.FirstOrDefault(x => x.Halt == f.Halt) is { } zurueck) yield return (f.Halt, f, zurueck.Zurueck);
    }

    /// <summary>Der billigste Weg vom Halt zu einem Ziel.</summary>
    internal Platzfahrt? WegVomHalt(Karren karren, int halt, Fahrziel ziel)
    {
        if (ziel == Fahrziel.Betrieb(karren.Heimat)) return HalteVon(karren.Heimat, karren.Typ).FirstOrDefault(h => h.Halt == halt)?.Zurueck;
        return OrtVon(ziel, karren) is { } ort ? PlatzfahrtZwischen(Fahrort.AmHalt(halt), ort, Karrenmasse.Klasse(karren.Typ)) : null;
    }

    /// <summary>Der Weg zwischen zwei Orten, die beide nicht am neuen Platz liegen.</summary>
    internal Platzfahrt? WegOhneHalt(Karren karren, Fahrziel von, Fahrziel ziel)
    {
        if (von.Art == Fahrzielart.Betrieb && BetriebMitName(von.Name) is { } b && ziel.Art != Fahrzielart.Betrieb)
            return (ziel.Art == Fahrzielart.Hafen ? HafenwegVon(b, karren.Typ) : MarktwegVon(b, karren.Typ, ziel.Name))?.Hin;
        if (ziel == Fahrziel.Betrieb(karren.Heimat) && von.Art != Fahrzielart.Betrieb)
            return (von.Art == Fahrzielart.Hafen ? HafenwegVon(karren.Heimat, karren.Typ) : MarktwegVon(karren.Heimat, karren.Typ, von.Name))?.Zurueck;
        return OrtVon(von, karren) is { } a && OrtVon(ziel, karren) is { } z ? PlatzfahrtZwischen(a, z, Karrenmasse.Klasse(karren.Typ)) : null;
    }

    /// <summary>Der Weg der ersten (bis zum Halt oder Ziel) bzw. zweiten Fahrt (vom Halt weg) einer Buchung.</summary>
    internal Platzfahrt? WegDerBuchung(Marktbuchung b, bool vomHalt)
    {
        if (b.Karren is not { } k) return null;
        if (b.Halt is not { } halt) return vomHalt ? null : WegOhneHalt(k, b.Start, b.Ziel);
        if (vomHalt) return b.OhneEnde ? null : WegVomHalt(k, halt, b.Ziel);
        // vom gemerkten Hof: Der Startbetrieb kann inzwischen verkauft sein
        if (b.Starthof is { } start) return PlatzfahrtZwischen(Fahrort.VomHof(start), Fahrort.AmHalt(halt), b.Klasse);
        return HalteFuer(k, b.Start).Where(h => h.Halt == halt).Select(h => h.Hin).FirstOrDefault();
    }

    /// <summary>Die reine Fahrzeit dieses Karrens auf einem Weg (ganze Minuten, Mindest- und Höchstdauer).</summary>
    internal int Reisezeit(Platzfahrt weg, Karren karren) => MinutenAuf(weg, karren.Typ, FesteFahrzeit(karren.Heimat.Ort));

    // ── Stadttor ────────────────────────────────────────────────────────────

    /// <summary>Hält das Stadttor diesen Karren auf, wenn er von dort kommt bzw. dorthin fährt (Betrieb im Umland, ohne Nachtfahrt-Erlaubnis)?</summary>
    internal bool HaeltAmTor(Karren karren, Fahrziel ort) => Daten.Logistik.Tore is not null && !karren.NachtsFahren
        && ort.Art == Fahrzielart.Betrieb && BetriebMitName(ort.Name)?.Ort == Arbeitsort.Umland;

    internal bool TorOffen(long minute) => Daten.Logistik.Tore?.IstZu(new Spielzeit(Math.Max(0, minute))) != true;

    /// <summary>Wann das Tor nach dieser Minute wieder aufgeht: 4:00 Uhr am folgenden Tag.</summary>
    internal long TorWiederAuf(long minute) => (minute / Spielzeit.MinutenProTag + 1) * Spielzeit.MinutenProTag;

    /// <summary>So weit vor der Mauer wartet ein Karren, wenn das Tor zu ist (Meter Weg).</summary>
    private const double VorDerMauer = 10;

    /// <summary>Punkt der Fahrt (Nummer und Anteil bis zum nächsten), an dem der Karren vor dem Stadttor wartet: <see cref="VorDerMauer"/> vor der Mauer.</summary>
    internal (int Stueck, double Anteil) Torpunkt(Platzfahrt weg)
    {
        var mauern = Karte!.Mauern.Where(m => m.Linie.Count >= 3).Select(m => (IReadOnlyList<double[]>)m.Linie).ToList();
        bool Drinnen(Kartenort p) => mauern.Any(m => Kartengeometrie.ImVieleck(p, m.Select(Kartenort.Aus).ToList()));
        var p = weg.Punkte;
        var laenge = 0.0;
        double? mauer = null;
        for (var i = 0; i + 1 < p.Count && mauer is null; i++)
        {
            var l = p[i].Abstand(p[i + 1]);
            for (var s = 0.0; s < l; s += 1)
                if (Drinnen(new Kartenort(p[i].X + (p[i + 1].X - p[i].X) * s / l, p[i].Z + (p[i + 1].Z - p[i].Z) * s / l)))
                {
                    mauer = laenge + s;
                    break;
                }
            laenge += l;
        }
        var ziel = Math.Max(0, (mauer ?? 0) - VorDerMauer);
        for (var i = 0; i + 1 < p.Count; i++)
        {
            var l = p[i].Abstand(p[i + 1]);
            if (ziel <= l) return (i, l > 0 ? ziel / l : 0);
            ziel -= l;
        }
        return (0, 0);
    }

    /// <summary>Minuten von der Abfahrt bis dorthin, wo er vor dem Tor wartet.</summary>
    internal long MinutenBisZumTor(Platzfahrt weg, int fahrzeit)
    {
        var (stueck, anteil) = Torpunkt(weg);
        var ganz = Fahrminuten(weg.Stuecke, 1);
        if (ganz <= 0) return 0;
        var bis = Fahrminuten(weg.Stuecke.Take(stueck).ToList(), 1) + Fahrminuten(new[] { weg.Stuecke[stueck] }, 1) * anteil;
        return (long)Math.Floor(fahrzeit * bis / ganz);
    }

    // ── Anfragen der automatischen Karren ───────────────────────────────────

    private readonly List<(Karren Karren, bool Rueckfahrt)> _anfragen = new();

    internal void MarktAnfragen(Karren karren, bool rueckfahrt)
    {
        KarrennummerGeben(karren);
        _anfragen.Add((karren, rueckfahrt));
    }

    /// <summary>
    /// Nach allen Karren einer Minute: die Anfragen buchen, Rückfahrten zuerst, sonst nach Karrennummer – die zufällige Reihenfolge der Karren entscheidet hier
    /// nicht. Wessen Abfahrt dieselbe Minute ist, fährt gleich.
    /// </summary>
    private void AnfragenBuchen(Spielzeit zeit)
    {
        if (Marktring is null) return;
        Marktbuchungen.Aufraeumen(zeit.VergangeneMinuten);
        if (_anfragen.Count == 0) return;
        foreach (var (karren, rueckfahrt) in _anfragen.OrderBy(a => a.Rueckfahrt ? 0 : 1).ThenBy(a => a.Karren.Karrennummer).ToList())
        {
            if (!KarrenGibtEs(karren)) continue;
            if (rueckfahrt) karren.RueckfahrtBuchen(zeit, this);
            else karren.HinfahrtBuchen(zeit, this);
        }
        _anfragen.Clear();
    }

    /// <summary>
    /// Wohin ein automatischer Karren jetzt zum Handeln führe und seine Buchung dafür: der nächste Handelsort – oder, wenn am neuen Platz für seine Art kein Halt
    /// mehr bleibt, der nächste andere (Ausweichen). Null: Es gibt keinen.
    /// </summary>
    internal (Fahrziel Ziel, Marktsuche Suche)? HinfahrtSuchen(Karren karren, long ab)
    {
        var von = Fahrziel.Betrieb(karren.Heimat);
        var (heimat, typ) = (karren.Heimat, karren.Typ);
        var ziel = FaehrtZumHafen(heimat, typ) ? Fahrziel.Hafen : MarktwegVon(heimat, typ) is { } nah ? Fahrziel.Markt(nah.Ziel.Kennung) : (Fahrziel?)null;
        if (ziel is not { } z) return null;
        var suche = Marktbuchungen.Suchen(karren, von, z, ab, Daten.Logistik.VerweilenMinuten);
        if (suche.Ausgang != Suchausgang.KeinHalt) return (z, suche);
        // Ausweichen: der nächste andere Markt, oder der offene Hafen, wenn sein Rundweg kürzer ist
        var markt = AndererMarktVon(heimat, typ);
        var minuten = markt is null ? int.MaxValue : Reisezeit(markt.Hin, karren) + Reisezeit(markt.Zurueck, karren);
        if (Schiffahrt.KarrenZumHafen && Schiffahrt.HafenOffen && HafenwegVon(heimat, typ) is { } hafen && Reisezeit(hafen.Hin, karren) + Reisezeit(hafen.Zurueck, karren) < minuten)
            z = Fahrziel.Hafen;
        else if (markt is not null) z = Fahrziel.Markt(markt.Ziel.Kennung);
        else return null;
        return (z, Marktbuchungen.Suchen(karren, von, z, ab));
    }

    /// <summary>Braucht die Fahrt dieses automatischen Karrens zum nächsten Handelsort eine Buchung?</summary>
    internal bool HinfahrtBrauchtBuchung(Karren karren)
    {
        if (Marktring is null) return false;
        var weg = FaehrtZumHafen(karren.Heimat, karren.Typ) ? HafenwegVon(karren.Heimat, karren.Typ) : MarktwegVon(karren.Heimat, karren.Typ);
        return weg?.Hin.Buchen == true;
    }

    /// <summary>Braucht die Fahrt vom Handelsort, an dem er steht, nach Hause eine Buchung?</summary>
    internal bool RueckfahrtBrauchtBuchung(Karren karren) =>
        Marktring is not null && (karren.Buchung is not null || WegOhneHalt(karren, StandortZiel(karren), Fahrziel.Betrieb(karren.Heimat))?.Buchen == true);

    // ── Texte ───────────────────────────────────────────────────────────────

    /// <summary>„um 10:40“, „morgen um 04:10“, „in 2 Tagen um 04:10“ – von <paramref name="jetzt"/> aus gesehen.</summary>
    internal static string UmText(long minute, long jetzt) => Tagwort(minute, jetzt) + "um " + new Spielzeit(minute).UhrzeitText;

    /// <summary>„10:32“, „morgen 04:42“, „in 2 Tagen 04:42“.</summary>
    internal static string AnText(long minute, long jetzt) => Tagwort(minute, jetzt) + new Spielzeit(minute).UhrzeitText;

    private static string Tagwort(long minute, long jetzt)
    {
        var tage = minute / Spielzeit.MinutenProTag - jetzt / Spielzeit.MinutenProTag;
        return tage <= 0 ? "" : tage == 1 ? "morgen " : $"in {Zahlenformat.Ganz(tage)} Tagen ";
    }

    /// <summary>„zum Markt“, „zum Hafen“, „heim“, „nach Gießerei“ (für Buchungen dieses Karrens).</summary>
    internal static string WohinText(Fahrziel ziel, Karren karren) => ziel.Art switch
    {
        Fahrzielart.Markt => "zum Markt",
        Fahrzielart.Hafen => "zum Hafen",
        _ => ziel.Name == karren.Heimat.Name ? "heim" : "nach " + ziel.Name,
    };

    // ── Befehl „Losschicken“ (selbst gefahren) ──────────────────────────────

    /// <summary>
    /// Sucht für alle Karren eines Befehls der Reihe nach, als wären die vorigen schon gebucht. Trägt nichts ein. Zurück: je Karren die Suche – oder der Grund, warum
    /// der ganze Befehl nicht geht.
    /// </summary>
    private (string? Grund, List<Marktsuche> Suchen) LosschickenPlanen(Betrieb betrieb, IReadOnlyList<int> nummern, Betrieb? ziel, bool hafen)
    {
        var karren = nummern.Select(n => betrieb.Karren[n]).ToList();
        var ergebnis = new List<Marktsuche>();
        var platz = Marktring!.Platz;
        // zuerst zählen: Der erste Karren zum neuen Platz braucht einen freien Halt, der zweite zwei …
        var gebraucht = new Dictionary<bool, int> { [true] = 0, [false] = 0 };
        var ziele = karren.Select(k => LosschickenZiel(k, ziel, hafen)).ToList();
        for (var i = 0; i < karren.Count; i++)
        {
            if (ziele[i] is not { Art: Fahrzielart.Markt } m || m.Name != platz.Kennung) continue;
            var hand = Karrenmasse.Klasse(karren[i].Typ) == Karrenklasse.Handkarren;
            if (Marktbuchungen.FreieHalte(karren[i], karren) < ++gebraucht[hand])
                return ($"Für {karren[i].Name} ist {Wortform.AnDerStrasse(platz.Name ?? "Markt")} kein Halt frei. Erst muss dort ein Karren weggeschickt werden.", ergebnis);
        }
        var dazu = new List<Marktbuchung>();
        for (var i = 0; i < karren.Count; i++)
        {
            if (ziele[i] is not { } z)
            {
                ergebnis.Add(new Marktsuche(Suchausgang.BrauchtKeine));
                continue;
            }
            var k = karren[i];
            // am Halt mit gebuchter Abfahrt: spätestens zur alten Abfahrt, danach kann der Halt schon vergeben sein
            var spaetestens = HaltVon(k) is not null ? k.Buchung!.HaltBis : null;
            var suche = Marktbuchungen.Suchen(k, StandortZiel(k), z, Uhr.VergangeneMinuten, null, spaetestens, karren, dazu);
            if (suche.Ausgang == Suchausgang.BisDahinNichtFrei)
                return ($"{k.Name}: Der Weg ist bis {AnText(spaetestens!.Value, Uhr.VergangeneMinuten)} nicht frei, dann fährt er {WohinText(k.Buchung!.Ziel, k)}.", ergebnis);
            if (suche.Ausgang == Suchausgang.KeinHalt)
                return ($"Für {k.Name} ist {Wortform.AnDerStrasse(platz.Name ?? "Markt")} kein Halt frei. Erst muss dort ein Karren weggeschickt werden.", ergebnis);
            if (suche.Buchung is { } b) dazu.Add(b);
            ergebnis.Add(suche);
        }
        return (null, ergebnis);
    }

    /// <summary>Wohin ein Fahrbefehl diesen Karren schickt: Betrieb, Hafen oder der nächste Markt von dort, wo er steht (null: kein Weg zu einem Markt).</summary>
    private Fahrziel? LosschickenZiel(Karren karren, Betrieb? ziel, bool hafen)
    {
        if (ziel is not null) return Fahrziel.Betrieb(ziel);
        if (hafen) return Fahrziel.Hafen;
        var ab = karren.StehtAmHandelsort ? karren.Heimat : karren.StandortVon(this) ?? karren.Heimat;
        return MarktwegVon(ab, karren.Typ) is { } m ? Fahrziel.Markt(m.Ziel.Kennung) : null;
    }
}
