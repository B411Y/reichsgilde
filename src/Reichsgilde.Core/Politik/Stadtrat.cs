using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde.Core.Politik;

/// <summary>Ein Ratsherr aus der Stadt (kein Spieler, keine KI) – mit fester Haltung zum Statut.</summary>
public sealed class Ratsherr : ICharakter
{
    public RatsherrDaten Daten { get; }
    public string Name => Daten.Name;
    public Fronstatut Haltung => Daten.Haltung;
    public Volk Volk => Daten.Volk;

    /// <summary>„R:Ulrich Wendelstein“ – für Befehle und Meinungen (<see cref="ICharakter"/>).</summary>
    public string Kennung => "R:" + Name;

    /// <summary>Mann oder Frau – aus den Daten; fehlt es dort (alte Daten), aus dem Vornamen: endet er auf a, e oder „ind“, eine Frau.</summary>
    public Geschlecht Geschlecht { get; }

    /// <summary>Gesicht, Haar und Augen fürs Porträt – aus den Daten; fehlt es dort (alte Daten), fest aus Namen und Volk abgeleitet.</summary>
    public Aussehen Aussehen { get; }

    /// <summary>
    /// Die Charakterzüge (PR #227) – aus den Daten oder, fehlen sie dort, aus dem Namen gewürfelt: Ein Ratsherr ist eine feste Figur
    /// der Stadt und hat in jeder Partie dieselben Züge. Er braucht darum keinen Platz im Spielstand.
    /// </summary>
    public IReadOnlyList<Charakterzug> Zuege { get; }

    public bool HatZug(string kennung) => Zuege.Any(z => z.Kennung == kennung);

    /// <summary>Faktor auf die Meinung je geschenktem Gulden (Gierig nimmt gern, Ehrlich ungern).</summary>
    public double Bestechlichkeit => Meinungswesen.Bestechlichkeit(this);

    internal Ratsherr(RatsherrDaten daten, CharakterzuegeDaten? zuege = null)
    {
        Daten = daten;
        var vorname = daten.Name.Split(' ')[0];
        Geschlecht = daten.Geschlecht
                     ?? (vorname.EndsWith('a') || vorname.EndsWith('e') || vorname.EndsWith("ind", StringComparison.Ordinal) ? Geschlecht.Frau : Geschlecht.Mann);
        Aussehen = daten.Aussehen?.Wert ?? AusDemNamen(daten.Name, daten.Volk);
        Zuege = ZuegeWuerfeln(daten, zuege);
    }

    private static IReadOnlyList<Charakterzug> ZuegeWuerfeln(RatsherrDaten daten, CharakterzuegeDaten? d)
    {
        if (d is not { IstAktiv: true }) return Array.Empty<Charakterzug>();
        if (daten.Zuege is { } fest) return fest.Select(d.Zug).OfType<Charakterzug>().OrderBy(z => z.Art).ToList();
        var h = 23;
        foreach (var c in daten.Name) h = unchecked(h * 31 + c); // string.GetHashCode wechselt von Start zu Start
        var wuerfel = new Zufallsquelle(Zugwuerfel.Mischen(h, daten.Name.Length, 3));
        var angeboren = Zugwuerfel.Angeboren(d, wuerfel, Array.Empty<Charakterzug>());
        return Zugwuerfel.Persoenlichkeit(d, wuerfel, daten.Volk, null, Array.Empty<Charakterzug>(), angeboren).Concat(angeboren).ToList();
    }

    /// <summary>Die Regel, nach der das Porträt bis Datenversion 57 das Aussehen aus dem Namen ableitete (für alte Daten).</summary>
    internal static Aussehen AusDemNamen(string name, Volk volk)
    {
        var h = 17;
        foreach (var c in name) h = unchecked(h * 31 + c); // string.GetHashCode wechselt von Start zu Start
        h &= int.MaxValue;
        var haare = Aussehenspalette.Haarfarben(volk);
        var augen = Aussehenspalette.Augenfarben(volk);
        return new Aussehen(h % Aussehenspalette.Gesichter, haare[(h / 5) % haare.Count], augen[(h / 11) % augen.Count]);
    }
}

/// <summary>Ein Sitz im Rat. Inhaber ist entweder ein Ratsherr der Stadt oder ein Haus (Spieler/KI) – oder niemand.</summary>
public sealed class Amt
{
    public AmtDaten Daten { get; }
    public string Name => Daten.Name;
    public int Stufe => Daten.Stufe;
    public Ratsherr? Ratsherr { get; internal set; }
    public Konto? Konto { get; internal set; }
    public bool IstBesetzt => Ratsherr is not null || Konto is not null;
    public string Inhaber => Konto?.Inhaber ?? Ratsherr?.Name ?? "unbesetzt";

    internal Amt(AmtDaten daten) => Daten = daten;
}

/// <summary>
/// Wer bei einer Wahl zur Wahl steht: ein Haus (Bewerber oder bisheriger Inhaber) oder der Ratsherr im Amt.
/// <see cref="Name"/> ist der Name, den der Befehl <see cref="WahlStimme"/> erwartet (Hausname bzw. Name des Ratsherrn).
/// </summary>
/// <param name="Haus">Das Haus – null steht für den Ratsherrn im Amt.</param>
/// <param name="IstAmtsinhaber">Hält das Amt bisher (Ratsherr oder Haus).</param>
public sealed record Wahlkandidat(string Name, Konto? Haus, bool IstAmtsinhaber);

/// <summary>Welche Voraussetzung einer Bewerbung um ein Amt geprüft wird (<see cref="Stadtrat.BewerbungPruefen"/>).</summary>
public enum Bewerbungsbedingung
{
    /// <summary>Das Amt gibt es (steht nur bei einem unbekannten Namen in der Liste, dann nach den Aktionspunkten als letzte Zeile).</summary>
    Amt,
    /// <summary>Die Aktionspunkte für den Befehl <see cref="AmtBewerben"/> reichen.</summary>
    Aktionspunkte,
    /// <summary>Das Haus hat sich dieses Jahr noch nicht beworben (eine Bewerbung pro Jahr).</summary>
    NochNichtBeworben,
    /// <summary>Der Mindeststand des Amtes ist erreicht.</summary>
    Stand,
    /// <summary>Das Amt liegt genau eine Stufe über dem eigenen (ohne Amt: Stufe 1).</summary>
    Stufe,
}

/// <summary>
/// Eine geprüfte Voraussetzung einer Bewerbung: erfüllt (grün) oder nicht (rot), mit Text für die Anzeige.
/// Ist sie nicht erfüllt, ist <see cref="Text"/> zugleich die Begründung, mit der der Befehl abgelehnt wird.
/// </summary>
public sealed record Bewerbungsvoraussetzung(Bewerbungsbedingung Bedingung, bool Erfuellt, string Text);

/// <summary>
/// Der Stadtrat: sieben Ämter in einer Pyramide, Wahlen, Gunst und Abstimmungen über das Statut.
///
/// Ablauf über das Jahr:
///   • Häuser ab dem Stand Bürger bewerben sich (eine Bewerbung pro Jahr, immer eine Stufe höher als ihr Amt).
///   • Mit Geschenken und Aktivitäten heben sie die Meinung einzelner Ratsherren über ihr Oberhaupt (PR #231, früher „Gunst“).
///   • Wer im Rat sitzt, kann eine Änderung des Fron- und Sklavenstatuts beantragen (ein Antrag pro Jahr).
///   • Häuser, die keine KI sind (der Spieler), legen ihre Stimmen vorab fest und können sie bis zur Sitzung ändern.
///     Ohne Stimme gilt die Vorgabe: bei Wahlen für den bisherigen Inhaber, beim Antrag Enthaltung.
///
/// Ratssitzung am Jahresende (in dieser Reihenfolge):
///   1. Amtseinkommen für alle Häuser im Amt (noch im alten Jahr verbucht; mit Stadtkasse aus der Kasse, auch für die Ratsherren)
///   2. Abstimmung über die Anträge (Tagesordnung: Statut, Stadtglaube, Pflaster, Steuersatz, Bauvorhaben, Fest) – alle Ratsmitglieder,
///      einfache Mehrheit, bei Gleichstand entscheidet der Bürgermeister
///   3. Wahlen – höchste Ämter zuerst. Es wählen die Inhaber der höheren Ämter (beim höchsten Amt alle übrigen).
///      Kandidaten wählen nicht mit. Gleichstand entscheidet das Los.
///   4. Danach verblassen die Gründe der Meinung aus Taten ein Stück (<see cref="Meinungswesen.Jahresende"/>).
/// Die Sitzung läuft Punkt für Punkt als <see cref="Ratssitzung"/> in einem Zug (PR #202; der Halt für die Oberfläche ist seit der Stimmrunde entfernt).
/// </summary>
public sealed class Stadtrat
{
    private readonly Stadtwirtschaft _w;
    private readonly PolitikDaten _daten;
    private readonly List<Amt> _aemter = new();
    private readonly List<Ratsherr> _ratsherren = new();
    private readonly Dictionary<Konto, string> _bewerbungen = new();
    private readonly List<string> _letzteSitzung = new();

    /// <summary>Festgelegte Stimmen bei Wahlen: (Wähler, Amt) → Haus oder (Haus null) der Ratsherr im Amt.</summary>
    private readonly Dictionary<(Konto Waehler, string Amt), (Konto? Haus, Ratsherr? Ratsherr)> _wahlStimmen = new();

    /// <summary>Hat dieses Haus bei dieser Wahl eine Stimme festgelegt, die noch gilt?</summary>
    internal bool HatWahlStimme(Konto konto, Amt amt, IReadOnlyList<Konto?> kandidaten) =>
        _wahlStimmen.TryGetValue((konto, amt.Name), out var stimme) && IstGueltig(amt, stimme, kandidaten);

    /// <summary>Festgelegte Stimmen zum Antrag auf ein Statut: Haus → dafür/dagegen (fehlt = Enthaltung).</summary>
    private readonly Dictionary<Konto, bool> _statutStimmen = new();
    private (Konto Antragsteller, Fronstatut Statut)? _antrag;

    public IReadOnlyList<Amt> Aemter => _aemter;
    public IReadOnlyList<Ratsherr> Ratsherren => _ratsherren;
    public PolitikDaten Daten => _daten;
    public bool IstAktiv => _aemter.Count > 0;

    /// <summary>Der Antrag, über den am Jahresende abgestimmt wird (null = keiner).</summary>
    public (Konto Antragsteller, Fronstatut Statut)? Antrag
    {
        get => _antrag;
        private set
        {
            _antrag = value;
            _statutStimmen.Clear(); // ein neuer oder kein Antrag: die Stimmen zum alten gelten nicht mehr
        }
    }

    /// <summary>Bewerbungen für die Wahl am Jahresende: Haus → Amt.</summary>
    public IReadOnlyDictionary<Konto, string> Bewerbungen => _bewerbungen;

    /// <summary>Was in der letzten Ratssitzung geschah (für Jahresbericht und Rathaus).</summary>
    public IReadOnlyList<string> LetzteSitzung => _letzteSitzung;

    internal Stadtrat(Stadtwirtschaft w, PolitikDaten daten)
    {
        _w = w;
        _daten = daten;
        foreach (var a in daten.Aemter.OrderByDescending(a => a.Stufe))
            _aemter.Add(new Amt(a));
        foreach (var r in daten.Ratsherren)
        {
            var ratsherr = new Ratsherr(r, w.Daten.Charakterzuege);
            _ratsherren.Add(ratsherr);
            if (r.Amt is { } amt && AmtNamens(amt) is { } sitz)
                sitz.Ratsherr = ratsherr;
        }
        foreach (var leer in _aemter.Where(a => !a.IstBesetzt))
            Nachruecken(leer);
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Auskunft
    // ═════════════════════════════════════════════════════════════════════════

    public Amt? AmtNamens(string name) => _aemter.FirstOrDefault(a => a.Name == name);
    public Amt? AmtVon(Konto konto) => _aemter.FirstOrDefault(a => a.Konto == konto);
    public Ratsherr? RatsherrNamens(string name) => _ratsherren.FirstOrDefault(r => r.Name == name);

    /// <summary>
    /// Was dieser Ratsherr vom Oberhaupt dieses Hauses hält (−100 … +100, PR #231): Züge, Volk, Glaube und die Gründe aus Taten
    /// (Geschenke, Stammtisch, Aktivitäten …). Danach richten sich seine Stimmen im Rat und vor Gericht.
    /// </summary>
    public double Meinung(Ratsherr ratsherr, Konto konto) => _w.Meinungen.Meinung(ratsherr, konto);

    /// <summary>Die Gunst von früher: nur die Gründe aus Taten (Geschenke, Stammtisch, Moschus …) – ohne Züge, Volk und Glaube.</summary>
    public double Gunst(Ratsherr ratsherr, Konto konto) => _w.Meinungen.Taten(ratsherr, konto);

    /// <summary>Meinung je geschenktem Gulden bei diesem Ratsherrn (erstes Geschenk im Jahr) – seine Charakterzüge machen ihn mehr oder weniger bestechlich.</summary>
    public double GunstJeGulden(Ratsherr ratsherr) => _daten.Gunst.JeGulden * ratsherr.Bestechlichkeit;

    /// <summary>Meinung je Gulden für das nächste Geschenk dieses Hauses – jedes weitere im selben Jahr wirkt weniger.</summary>
    public double GunstJeGulden(Ratsherr ratsherr, Konto von) => _w.Meinungen.GeschenkJeGulden(ratsherr, von);

    /// <summary>Ansehen eines Hauses: Stand und Vermögen, gedeckelt – minus Schande, solange es am Pranger steht.</summary>
    public double Ansehen(Konto konto)
    {
        var g = _daten.Gunst;
        return Math.Min(g.AnsehenHoechstwert, konto.Stand * g.AnsehenJeStand + Math.Max(0, konto.Reinvermoegen) / 1000 * g.AnsehenJe1000Gulden)
               - _w.Justiz.Schande(konto)               // wer am Pranger stand, verliert Ansehen
               - _w.Gesundheit.AnsehenAbzug(konto)      // Haarausfall, Lachanfälle des Oberhaupts
               - _w.Gastwirtschaft.AnsehenAbzug(konto)  // ein Würfeltisch im eigenen Wirtshaus
               - _w.Kirchenwesen.AnsehenAbzug(konto)    // eine Hetzschrift gegen das Haus
               - _w.Diebe.AnsehenAbzug(konto)           // ein Haus von Dieben
               + _w.Wache.AnsehenBonus(konto)           // ein Haus der Wache
               - _w.Bank.AnsehenAbzug(konto)            // ein Wucherkredit läuft
               + _w.Duft.AnsehenBonus(konto)            // Heiligenduft in der Kirche gestiftet
               + _w.Wohnen.AnsehenBonus(konto)          // ein stattliches Wohnhaus
               + _w.Wohnen.EinrichtungAnsehen(konto)    // Wappen über der Tür (PR #224)
               + _w.Wegebau.AnsehenBonus(konto)         // ein Weg auf Antrag gepflastert
               + _w.Ratsantraege.AnsehenBonus(konto)    // ein Fest oder Bauvorhaben auf Antrag
               - _w.Glaube.AnsehenAbzug(konto)          // gerade erst die Konfession gewechselt
               - _w.Meinungen.AnsehenAbzug(konto)       // Streit im Haus (PR #231)
               - _w.Geheimnisse.AnsehenAbzug(konto)     // ein Geheimnis bloßgestellt (Teil 3c)
               + _w.Familien.Lebenswirkung(konto).Ansehen // Gönner, Volksredner (Lebensweise)
               + konto.EntwicklerAnsehen;               // Entwicklerfenster (0 ohne Entwicklerhilfe)
    }

    /// <summary>Auf welche Ämter sich ein Haus jetzt bewerben darf: genau eine Stufe über seinem Amt, Stand erfüllt.</summary>
    public IEnumerable<Amt> WaehlbareAemter(Konto konto)
    {
        var stufe = (AmtVon(konto)?.Stufe ?? 0) + 1;
        return _aemter.Where(a => a.Stufe == stufe && konto.Stand >= _w.Daten.StandStufe(a.Daten.MindestStand));
    }

    /// <summary>
    /// Alle Voraussetzungen einer Bewerbung um dieses Amt, erfüllt oder nicht – in der Reihenfolge, in der der Befehl
    /// <see cref="AmtBewerben"/> sie prüft (Aktionspunkte, schon beworben, Stand, Stufe). Anzeige und Befehl nutzen dieselbe Liste.
    /// Bei einem unbekannten Amt folgt auf die Aktionspunkte nur die Zeile <see cref="Bewerbungsbedingung.Amt"/> (nicht erfüllt).
    /// </summary>
    public IReadOnlyList<Bewerbungsvoraussetzung> BewerbungPruefen(Konto konto, string amtName)
    {
        var liste = new List<Bewerbungsvoraussetzung>(4);

        // Zuerst die Aktionspunkte: Stadtwirtschaft.Ausfuehren prüft sie vor allen Regeln des Rates.
        var apFehlt = _w.ApFehlen(konto, new AmtBewerben(amtName), out var kosten);
        liste.Add(new(Bewerbungsbedingung.Aktionspunkte, !apFehlt,
            apFehlt ? $"Nicht genug Aktionspunkte: Das kostet {kosten} AP, {konto.Inhaber} hat noch {konto.Aktionspunkte.Vorrat}."
            : kosten == 0 ? "Kostet keine Aktionspunkte." : $"Kostet {kosten} AP ({konto.Inhaber} hat noch {konto.Aktionspunkte.Vorrat})."));

        if (AmtNamens(amtName) is not { } amt)
        {
            liste.Add(new(Bewerbungsbedingung.Amt, false, $"Ein Amt „{amtName}“ gibt es nicht."));
            return liste;
        }

        var beworben = _bewerbungen.TryGetValue(konto, out var schon);
        liste.Add(new(Bewerbungsbedingung.NochNichtBeworben, !beworben, beworben
            ? $"{konto.Inhaber} hat sich dieses Jahr schon beworben (als {schon}). Nur eine Bewerbung pro Jahr."
            : "Dieses Jahr noch nicht beworben."));

        var staende = _w.Daten.Staende;
        var eigenerStand = staende.Count == 0 ? "" : staende[Math.Clamp(konto.Stand, 0, staende.Count - 1)].Name;
        var standOk = konto.Stand >= _w.Daten.StandStufe(amt.Daten.MindestStand);
        liste.Add(new(Bewerbungsbedingung.Stand, standOk, standOk
            ? $"Stand {amt.Daten.MindestStand} erreicht ({konto.Inhaber}: {eigenerStand})."
            : $"Für das Amt {amt.Name} braucht es mindestens den Stand {amt.Daten.MindestStand} ({konto.Inhaber}: {eigenerStand})."));

        var eigenesAmt = AmtVon(konto);
        var eigene = eigenesAmt?.Stufe ?? 0;
        var stufeOk = amt.Stufe == eigene + 1;
        liste.Add(new(Bewerbungsbedingung.Stufe, stufeOk,
            stufeOk ? (eigene == 0 ? "Ein Amt der Stufe 1 – die Laufbahn beginnt unten." : $"Eine Stufe über dem eigenen Amt {eigenesAmt!.Name}.")
            : eigene == 0
                ? $"Die Laufbahn beginnt unten: zuerst ein Amt der Stufe 1 ({string.Join(" oder ", _aemter.Where(a => a.Stufe == 1).Select(a => a.Name))})."
                : $"Bewerben geht nur eine Stufe höher – {konto.Inhaber} ist {eigenesAmt!.Name} (Stufe {eigene})."));

        return liste;
    }

    /// <summary>Wer sich dieses Jahr um das Amt beworben hat – geordnet nach der Nummer des Hauses (Reihenfolge der Konten).</summary>
    public IReadOnlyList<Konto> BewerberFuer(Amt amt)
    {
        var liste = new List<Konto>();
        foreach (var k in _w.Konten) // Kontenreihenfolge = Kontonummer, nicht die Reihenfolge des Wörterbuchs
            if (_bewerbungen.TryGetValue(k, out var name) && name == amt.Name)
                liste.Add(k);
        return liste;
    }

    /// <summary>Die Ämter ohne Vorgesetzten (Wurzeln des Amtsbaums, heute nur der Bürgermeister) – in der Reihenfolge der Daten.</summary>
    public IReadOnlyList<Amt> Wurzelaemter() => AemterNachDaten(d => d.Vorgesetzt is null);

    /// <summary>Die Ämter direkt unter diesem (deren <c>vorgesetzt</c> es ist) – in der Reihenfolge der Daten.</summary>
    public IReadOnlyList<Amt> Untergebene(Amt amt) => AemterNachDaten(d => d.Vorgesetzt == amt.Name);

    private List<Amt> AemterNachDaten(Func<AmtDaten, bool> passt)
    {
        var liste = new List<Amt>();
        foreach (var d in _daten.Aemter)
            if (passt(d) && AmtNamens(d.Name) is { } amt)
                liste.Add(amt);
        return liste;
    }

    /// <summary>Wer über dieses Amt abstimmt: die Inhaber höherer Ämter, beim höchsten Amt alle übrigen.</summary>
    public IEnumerable<Amt> Waehler(Amt amt) =>
        amt.Stufe >= _daten.HoechsteStufe
            ? _aemter.Where(a => a != amt && a.IstBesetzt)
            : _aemter.Where(a => a.Stufe > amt.Stufe && a.IstBesetzt);

    /// <summary>
    /// Wie viele Punkte ein Ratsherr einem Kandidaten gibt (Konto oder bisheriger Ratsherr): Ansehen, seine Meinung über das Oberhaupt
    /// (darin Volk, Glaube, Züge und Geschenke – früher Gunst, Volksnähe und Glaubensnähe einzeln), Rhetorik und Amtsbonus.
    /// </summary>
    public double Punkte(Ratsherr waehler, Amt amt, Konto? kandidat)
    {
        var g = _daten.Gunst;
        if (kandidat is null) // der bisherige Ratsherr im Amt – weniger, wenn ein Geheimnis von ihm bloßgestellt wurde (Teil 3c)
            return g.AnsehenRatsherr + amt.Stufe * g.AnsehenRatsherrJeStufe + (amt.Ratsherr is not null ? g.Amtsbonus : 0)
                   - (amt.Ratsherr is { } r ? _w.Geheimnisse.AnsehenAbzug(r) : 0);
        return Ansehen(kandidat) + Meinung(waehler, kandidat)
               + _w.Familien.RhetorikPunkte(kandidat)
               + (amt.Konto == kandidat ? g.Amtsbonus : 0);
    }

    /// <summary>So viel niedriger liegen die Meinungsschwellen der Anträge dieses Hauses (Lebensweise „Fürsprecher“; 0 ohne).</summary>
    public double AntragSchwelleMinus(Konto antragsteller) => _w.Familien.Lebenswirkung(antragsteller).AntragSchwelleMinus;

    /// <summary>Würde dieser Ratsherr dem Statut zustimmen, das dieses Haus beantragt? (Nachbarstatut: Meinung ab der Schwelle)</summary>
    public bool StimmtZu(Ratsherr ratsherr, Fronstatut statut, Konto antragsteller)
    {
        var abstand = Math.Abs((int)statut - (int)ratsherr.Haltung);
        return abstand == 0 || abstand == 1 && Meinung(ratsherr, antragsteller) >= _daten.Gunst.SchwelleNachbarstatut - AntragSchwelleMinus(antragsteller);
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Stimmen der Häuser, die keine KI sind (der Spieler)
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Wer bei der Wahl zu diesem Amt zur Wahl steht – so wie die Sitzung sie bildet. Leer = keine Wahl (niemand bewirbt sich).</summary>
    public IReadOnlyList<Wahlkandidat> Kandidaten(Amt amt) =>
        KandidatenListe(amt).Select(k => new Wahlkandidat(k?.Inhaber ?? amt.Ratsherr!.Name, k, k is null || k == amt.Konto)).ToList();

    /// <summary>Darf dieses Haus bei der Wahl zu diesem Amt eine Stimme festlegen? (null = ja, sonst der Grund)</summary>
    public string? WahlStimmeVerboten(Konto konto, Amt amt)
    {
        if (StimmeGrundVerboten(konto) is { } grund) return grund;
        var kandidaten = KandidatenListe(amt);
        if (kandidaten.Count == 0) return $"Um das Amt {amt.Name} bewirbt sich dieses Jahr niemand – es gibt keine Wahl.";
        if (kandidaten.Contains(konto)) return $"{konto.Inhaber} steht bei dieser Wahl selbst zur Wahl und stimmt nicht mit.";
        if (!Waehler(amt).Any(s => s.Konto == konto)) return $"Über das Amt {amt.Name} stimmen nur die Inhaber höherer Ämter ab.";
        // Erpresst (Teil 3c): gesperrt nur, wenn der Erpresser diese Stimme wirklich bestimmt (dieselbe Regel wie WahlStimmeVonSitz)
        if (AmtVon(konto) is { } sitz && Erpresser(sitz) is { } erpresser && WahlErpresst(sitz, erpresser, amt, kandidaten) is { } fuer)
            return $"{erpresser.Inhaber} hat eure Stimme erpresst: Bei dieser Wahl stimmt ihr {(fuer ? $"für {erpresser.Inhaber}" : $"wie {erpresser.Inhaber}")}.";
        return null;
    }

    /// <summary>Die festgelegte Stimme dieses Hauses bei der Wahl zu diesem Amt – null, wenn keine (mehr) gilt; dann stimmt es nach der Vorgabe.</summary>
    public Wahlkandidat? WahlStimmeVon(Konto konto, Amt amt)
    {
        if (WahlStimmeVerboten(konto, amt) is not null || !_wahlStimmen.TryGetValue((konto, amt.Name), out var stimme)) return null;
        var kandidaten = KandidatenListe(amt);
        return IstGueltig(amt, stimme, kandidaten) ? Kandidaten(amt).First(k => k.Haus == stimme.Haus) : null;
    }

    /// <summary>Für wen dieses Haus ohne festgelegte Stimme stimmt: den bisherigen Inhaber (sonst den ersten Bewerber nach dem Namen).</summary>
    public Wahlkandidat? VorgabeStimme(Amt amt)
    {
        var kandidaten = KandidatenListe(amt);
        if (kandidaten.Count == 0) return null;
        var vorgabe = Vorgabe(amt, kandidaten);
        return Kandidaten(amt).First(k => k.Haus == vorgabe);
    }

    /// <summary>Darf dieses Haus zum Antrag auf ein Statut eine Stimme festlegen? (null = ja, sonst der Grund)</summary>
    public string? StatutStimmeVerboten(Konto konto)
    {
        if (StimmeVerboten(konto) is { } grund) return grund;
        if (Antrag is not { } antrag) return "Dieses Jahr liegt kein Antrag zum Statut vor.";
        if (antrag.Antragsteller == konto) return $"{konto.Inhaber} hat den Antrag gestellt und stimmt ohnehin dafür.";
        return null;
    }

    /// <summary>Die festgelegte Stimme dieses Hauses zum vorliegenden Antrag (true = dafür, false = dagegen, null = Enthaltung).</summary>
    public bool? StatutStimmeVon(Konto konto) =>
        StatutStimmeVerboten(konto) is null && _statutStimmen.TryGetValue(konto, out var ja) ? ja : null;

    /// <summary>
    /// Gemeinsame Prüfung für alle Stimmen im Rat zu Anträgen: Rat vorhanden, keine KI, Mitglied des Rates – und nicht erpresst
    /// (Teil 3c: gesperrt nur, wenn der Erpresser selbst einen Sitz hat; sonst stimmt das Haus wie sonst, siehe <see cref="StimmSitz"/>).
    /// </summary>
    internal string? StimmeVerboten(Konto konto)
    {
        if (StimmeGrundVerboten(konto) is { } grund) return grund;
        if (AmtVon(konto) is { } sitz && StimmSitz(sitz) is var stimmSitz && stimmSitz != sitz && Erpresser(sitz) is { } erpresser)
            return $"{erpresser.Inhaber} hat eure Stimme erpresst: In dieser Sitzung stimmt ihr bei allen Anträgen wie {erpresser.Inhaber}.";
        return null;
    }

    /// <summary>Rat vorhanden, keine KI, Mitglied des Rates (ohne die Erpressung).</summary>
    private string? StimmeGrundVerboten(Konto konto)
    {
        if (!IstAktiv) return "In dieser Stadt gibt es keinen Stadtrat.";
        if (_w.Rivalen.Any(r => r.Konto == konto)) return $"{konto.Inhaber} stimmt nach eigenem Ermessen ab.";
        if (AmtVon(konto) is null) return "Abstimmen dürfen nur Mitglieder des Rates.";
        return null;
    }

    /// <summary>
    /// Bestimmt der Erpresser bei dieser Wahl die Stimme dieses Sitzes? true = für ihn (er kandidiert), false = wie er (er wählt selbst mit),
    /// null = nein (der Sitz stimmt wie sonst).
    /// </summary>
    private bool? WahlErpresst(Amt sitz, Konto erpresser, Amt amt, IReadOnlyList<Konto?> kandidaten)
    {
        if (kandidaten.Contains(erpresser)) return true;
        if (AmtVon(erpresser) is { } eigener && eigener != sitz && WahlWaehler(amt, kandidaten).Contains(eigener)) return false;
        return null;
    }

    /// <summary>
    /// Wer die Stimme dieses Sitzes für die Sitzung erpresst hat (Geheimnisse, Teil 3c) – null, wenn niemand.
    /// </summary>
    public Konto? Erpresser(Amt sitz) => _w.Geheimnisse.ErpresserVon(sitz);

    /// <summary>
    /// Nach welchem Sitz dieser Sitz bei einem Antrag stimmt: Ist seine Stimme erpresst und hat der Erpresser selbst einen Sitz, nach dessen
    /// (auch bei dessen eigenem Antrag); sonst nach sich selbst. Hat der Erpresser keinen Sitz, stimmt der Erpresste wie sonst.
    /// </summary>
    public Amt StimmSitz(Amt sitz) => Erpresser(sitz) is { } e && AmtVon(e) is { } eigener && eigener != sitz ? eigener : sitz;

    /// <summary>
    /// Kandidaten einer Wahl: die Bewerber (aktiv, Stand erfüllt, nicht im Kerker, nach Namen) und der bisherige Inhaber (null = der Ratsherr im
    /// Amt). In den Kerker kommt ein Bewerber noch am Gerichtstag kurz vor der Sitzung.
    /// </summary>
    internal List<Konto?> KandidatenListe(Amt amt)
    {
        var kandidaten = _bewerbungen.Where(b => b.Value == amt.Name).Select(b => b.Key)
            .Where(k => k.IstAktiv && k.Stand >= _w.Daten.StandStufe(amt.Daten.MindestStand) && !_w.Justiz.ImKerker(k))
            .OrderBy(k => k.Inhaber, StringComparer.Ordinal)
            .Select(k => (Konto?)k)
            .ToList();
        if (kandidaten.Count == 0) return kandidaten;
        if (amt.Ratsherr is not null) kandidaten.Add(null);
        else if (amt.Konto is { } inhaber && !kandidaten.Contains(inhaber)) kandidaten.Add(inhaber);
        return kandidaten;
    }

    /// <summary>
    /// Die Stimme eines Hauses im Rat bei einer Wahl: eine KI nach ihrem Charakter, sonst die festgelegte Stimme,
    /// solange sie gültig ist – und ohne sie die Vorgabe.
    /// </summary>
    internal Konto? HausStimme(Konto haus, Amt amt, IReadOnlyList<Konto?> kandidaten)
    {
        if (_w.Rivalen.FirstOrDefault(r => r.Konto == haus) is { } ki)
            return ki.Wahlstimme(amt, kandidaten); // Spiel-KI: wählt nach ihrem Charakter
        if (_wahlStimmen.TryGetValue((haus, amt.Name), out var stimme) && IstGueltig(amt, stimme, kandidaten))
            return stimme.Haus;
        return Vorgabe(amt, kandidaten);
    }

    /// <summary>Vorgabe ohne festgelegte Stimme: der bisherige Inhaber, ist das Amt unbesetzt, der erste Bewerber nach dem Namen.</summary>
    private static Konto? Vorgabe(Amt amt, IReadOnlyList<Konto?> kandidaten)
    {
        var inhaber = amt.Ratsherr is not null ? null : amt.Konto;
        if (kandidaten.Contains(inhaber)) return inhaber;
        return kandidaten.Where(k => k is not null).OrderBy(k => k!.Inhaber, StringComparer.Ordinal).FirstOrDefault();
    }

    /// <summary>Steht der Gewählte noch zur Wahl? (Ein Haus unter den Kandidaten bzw. derselbe Ratsherr noch im Amt.)</summary>
    internal static bool IstGueltig(Amt amt, (Konto? Haus, Ratsherr? Ratsherr) stimme, IReadOnlyList<Konto?> kandidaten) =>
        stimme.Haus is { } haus ? kandidaten.Contains(haus)
        : stimme.Ratsherr is not null && amt.Ratsherr == stimme.Ratsherr && kandidaten.Contains(null);

    // ═════════════════════════════════════════════════════════════════════════
    //  Prognosen – dieselben Regeln wie in der Sitzung, nur ohne Los
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Wie stünde die Wahl heute? Zählt nur Wähler, die das Haus sicher wählen würden
    /// (bei Gleichstand entscheidet in der Sitzung das Los – das zählt hier als „unsicher").
    /// </summary>
    public (int Sicher, int Unsicher, int Waehler) WahlPrognose(Amt amt, Konto bewerber)
    {
        var mitbewerber = _bewerbungen.Where(b => b.Value == amt.Name && b.Key != bewerber).Select(b => (Konto?)b.Key).ToList();
        var gegner = new List<Konto?>(mitbewerber);
        if (amt.Ratsherr is not null) gegner.Add(null);
        else if (amt.Konto is { } inhaber && inhaber != bewerber) gegner.Add(inhaber);

        var alle = new List<Konto?>(gegner) { bewerber };
        int sicher = 0, unsicher = 0, waehlerzahl = 0;
        foreach (var sitz in Waehler(amt).Where(w => w.Konto != bewerber && !mitbewerber.Contains(w.Konto)))
        {
            waehlerzahl++;
            if (Erpresser(sitz) is not null) // erpresste Stimme (Teil 3c): dieselbe Regel wie in der Sitzung
            {
                var stimme = WahlStimmeVonSitz(sitz, amt, alle);
                if (stimme.Count == 1 && stimme[0] == bewerber) sicher++;
                else if (stimme.Count > 1 && stimme.Contains(bewerber)) unsicher++;
                continue;
            }
            if (sitz.Ratsherr is not { } r)
            {
                // Häuser nach derselben Regel wie in der Wahl: KI nach Charakter, sonst die festgelegte Stimme oder die Vorgabe.
                if (HausStimme(sitz.Konto!, amt, alle) == bewerber) sicher++;
                continue;
            }
            var eigene = Punkte(r, amt, bewerber);
            var beste = gegner.Select(g => Punkte(r, amt, g)).DefaultIfEmpty(double.MinValue).Max();
            if (eigene > beste + 1e-9) sicher++;
            else if (Math.Abs(eigene - beste) <= 1e-9) unsicher++;
        }
        return (sicher, unsicher, waehlerzahl);
    }

    /// <summary>
    /// Wie ginge die Abstimmung über ein Statut heute aus? Häuser, die keine KI sind, stimmen wie festgelegt
    /// (nur beim vorliegenden Antrag) und enthalten sich sonst.
    /// </summary>
    public (int Ja, int Nein, int Enthaltung, bool? Buergermeister) AbstimmungsPrognose(Konto antragsteller, Fronstatut statut) =>
        Zaehlen(sitz => StatutStimmeVonSitz(sitz, antragsteller, statut));

    /// <summary>Die Stimme eines Sitzes zum Statut (true dafür, false dagegen, null Enthaltung) – in Prognose und Sitzung dieselbe.</summary>
    internal bool? StatutStimmeVonSitz(Amt sitz, Konto antragsteller, Fronstatut statut) =>
        sitz.Ratsherr is { } r ? StimmtZu(r, statut, antragsteller)
        : sitz.Konto == antragsteller ? true
        : _w.Rivalen.FirstOrDefault(k => k.Konto == sitz.Konto) is { } ki ? ki.StimmtFuerStatut(statut)
        : Antrag == (antragsteller, statut) ? StatutStimmeVon(sitz.Konto!) // die festgelegte Stimme gilt nur dem vorliegenden Antrag
        : null;

    /// <summary>
    /// Zählt die Stimmen aller besetzten Sitze zu einem Antrag (Statut, Stadtglaube, Pflaster, Steuer, Bau, Fest) –
    /// mit der Stimme des Bürgermeisters für den Gleichstand.
    /// </summary>
    internal (int Ja, int Nein, int Enthaltung, bool? Buergermeister) Zaehlen(Func<Amt, bool?> stimmeVon)
    {
        int ja = 0, nein = 0, enthaltung = 0;
        bool? buergermeister = null;
        foreach (var amt in _aemter.Where(a => a.IstBesetzt))
        {
            var stimme = stimmeVon(StimmSitz(amt)); // erpresst: wie der Sitz des Erpressers (Teil 3c)
            if (stimme == true) ja++;
            else if (stimme == false) nein++;
            else enthaltung++;
            if (amt.Stufe == _daten.HoechsteStufe) buergermeister = stimme;
        }
        return (ja, nein, enthaltung, buergermeister);
    }

    /// <summary>Angenommen bei mehr Ja als Nein; bei Gleichstand entscheidet die Stimme des Bürgermeisters.</summary>
    public static bool IstAngenommen(int ja, int nein, bool? buergermeister) => ja > nein || ja == nein && buergermeister == true;

    // ═════════════════════════════════════════════════════════════════════════
    //  Befehle (aufgerufen über Stadtwirtschaft.Ausfuehren)
    // ═════════════════════════════════════════════════════════════════════════

    internal Befehlsergebnis Bewerben(Konto konto, string amtName)
    {
        // Dieselbe Prüfung wie in der Anzeige (Amtsbaum): die erste nicht erfüllte Voraussetzung ist der Grund.
        if (BewerbungPruefen(konto, amtName).FirstOrDefault(v => !v.Erfuellt) is { } fehlt)
            return Befehlsergebnis.Abgelehnt(fehlt.Text);
        var amt = AmtNamens(amtName)!;
        _bewerbungen[konto] = amt.Name;
        return Befehlsergebnis.Ok($"{konto.Inhaber} bewirbt sich um das Amt {amt.Name}. Gewählt wird am Jahresende.");
    }

    /// <summary>
    /// Zieht die Bewerbung um ein Amt zurück (bis zur Ratssitzung). Die AP der Bewerbung bleiben ausgegeben; wer sich danach
    /// neu bewirbt, zahlt wieder.
    /// </summary>
    internal Befehlsergebnis BewerbungZurueckziehen(Konto konto, string amtName)
    {
        if (AmtNamens(amtName) is not { } amt)
            return Befehlsergebnis.Abgelehnt($"Ein Amt „{amtName}“ gibt es nicht.");
        if (!_bewerbungen.TryGetValue(konto, out var beworben) || beworben != amt.Name)
            return Befehlsergebnis.Abgelehnt($"{konto.Inhaber} hat sich nicht um das Amt {amt.Name} beworben.");
        _bewerbungen.Remove(konto);
        return Befehlsergebnis.Ok($"{konto.Inhaber} zieht die Bewerbung um das Amt {amt.Name} zurück. Die Aktionspunkte sind verbraucht.");
    }

    /// <summary>
    /// Gunst ohne Geschenk (Stammtisch, Moschus, Bekehrung) bzw. gegen ein Haus (Zwietracht, negativ): ein Grund der Meinung aus einer Tat
    /// mit eigenem Text – hinterlässt keine Spur.
    /// </summary>
    internal void GunstAendern(Ratsherr ratsherr, Konto konto, string art, string text, double wert) =>
        _w.Meinungen.GunstAendern(ratsherr, konto, art, text, wert);

    internal Befehlsergebnis Schenken(Konto konto, string ratsherrName, double betrag)
    {
        if (RatsherrNamens(ratsherrName) is not { } ratsherr)
            return Befehlsergebnis.Abgelehnt($"Einen Ratsherrn „{ratsherrName}“ gibt es nicht.");
        if (betrag <= 0 || double.IsNaN(betrag))
            return Befehlsergebnis.Abgelehnt("Ein Geschenk muss etwas wert sein.");
        if (konto.Vermoegen < betrag)
            return Befehlsergebnis.Abgelehnt($"So viel Geld hat {konto.Inhaber} nicht.");
        var wert = _w.Meinungen.Schenken(konto, ratsherr, betrag); // Grund „Geschenke“, jedes weitere im Jahr wirkt weniger
        _w.Justiz.TatMelden(konto, Justiz.Vergehen.Bestechung, ratsherr.Name, betrag); // jedes Geschenk ist Bestechung
        return Befehlsergebnis.Ok($"{ratsherr.Name} nimmt das Geschenk an: Meinung {Zahlenformat.MitVorzeichen(wert)}, " +
                                  $"jetzt {Zahlenformat.Ganz(Meinung(ratsherr, konto))} über {konto.Inhaber}.");
    }

    internal Befehlsergebnis Beantragen(Konto konto, Fronstatut statut)
    {
        if (AmtVon(konto) is null)
            return Befehlsergebnis.Abgelehnt("Anträge stellen dürfen nur Mitglieder des Rates.");
        if (statut == _w.Statut)
            return Befehlsergebnis.Abgelehnt($"Das Statut {statut.Kuerzel()} gilt bereits.");
        if (Antrag is { } vorliegend)
            return Befehlsergebnis.Abgelehnt($"Für dieses Jahr liegt schon ein Antrag vor ({vorliegend.Antragsteller.Inhaber}: Statut {vorliegend.Statut.Kuerzel()}).");
        Antrag = (konto, statut);
        return Befehlsergebnis.Ok($"{konto.Inhaber} beantragt das Statut {statut.Kuerzel()} – {statut.Name()}. Der Rat stimmt am Jahresende ab.");
    }

    /// <summary>Stimme bei einer Wahl festlegen (Name eines Kandidaten) oder zurücknehmen (null) – gilt bis zur Sitzung.</summary>
    internal Befehlsergebnis WahlStimmeFestlegen(Konto konto, string amtName, string? kandidatName)
    {
        if (AmtNamens(amtName) is not { } amt)
            return Befehlsergebnis.Abgelehnt($"Ein Amt „{amtName}“ gibt es nicht.");
        if (WahlStimmeVerboten(konto, amt) is { } grund)
            return Befehlsergebnis.Abgelehnt(grund);
        var kandidaten = Kandidaten(amt);
        if (kandidatName is null)
        {
            _wahlStimmen.Remove((konto, amt.Name));
            return Befehlsergebnis.Ok($"{konto.Inhaber} nimmt die Stimme zur Wahl {amt.Name} zurück – es gilt die Vorgabe: für {VorgabeStimme(amt)!.Name}.");
        }
        if (kandidaten.FirstOrDefault(k => k.Name == kandidatName) is not { } wahl)
            return Befehlsergebnis.Abgelehnt($"„{kandidatName}“ steht bei der Wahl {amt.Name} nicht zur Wahl. Zur Wahl stehen: {string.Join(", ", kandidaten.Select(k => k.Name))}.");
        _wahlStimmen[(konto, amt.Name)] = (wahl.Haus, wahl.Haus is null ? amt.Ratsherr : null);
        return Befehlsergebnis.Ok($"{konto.Inhaber} stimmt bei der Wahl {amt.Name} für {wahl.Name}. Gewählt wird am Jahresende.");
    }

    /// <summary>Stimme zum Antrag auf ein Statut festlegen (true/false) oder sich enthalten (null) – gilt bis zur Sitzung.</summary>
    internal Befehlsergebnis StatutStimmeFestlegen(Konto konto, bool? ja)
    {
        if (StatutStimmeVerboten(konto) is { } grund)
            return Befehlsergebnis.Abgelehnt(grund);
        var antrag = Antrag!.Value;
        var worum = $"den Antrag von {antrag.Antragsteller.Inhaber} auf Statut {antrag.Statut.Kuerzel()} – {antrag.Statut.Name()}";
        if (ja is not { } stimme)
        {
            _statutStimmen.Remove(konto);
            return Befehlsergebnis.Ok($"{konto.Inhaber} enthält sich bei der Abstimmung über {worum}.");
        }
        _statutStimmen[konto] = stimme;
        return Befehlsergebnis.Ok($"{konto.Inhaber} stimmt {(stimme ? "für" : "gegen")} {worum}. Abgestimmt wird am Jahresende.");
    }

    /// <summary>
    /// Ein bankrottes Haus verliert sein Amt, seine Bewerbung, seinen Antrag und seine Stimmen; Stimmen für es verfallen.
    /// <paramref name="wie"/>: der Grund für die Hauschronik, wenn ein Amt verloren geht.
    /// </summary>
    internal void Ausscheiden(Konto konto, string wie = "Bankrott")
    {
        foreach (var schluessel in _wahlStimmen.Where(s => s.Key.Waehler == konto || s.Value.Haus == konto).Select(s => s.Key).ToList())
            _wahlStimmen.Remove(schluessel);
        _statutStimmen.Remove(konto);
        if (AmtVon(konto) is { } amt)
        {
            amt.Konto = null;
            Nachruecken(amt);
            _w.Familien.AmtVerloren(konto, amt.Name, wie);
        }
        _bewerbungen.Remove(konto);
        if (Antrag?.Antragsteller == konto) Antrag = null;
        _w.Glaube.Ausscheiden(konto);
        _w.Wegebau.Ausscheiden(konto);
        _w.Ratsantraege.Ausscheiden(konto);
        _w.Befugnisse.Ausscheiden(konto);
        _w.Domamt.Ausscheiden(konto, wie); // auch das Amt des Dompredigers
    }

    /// <summary>Ein Ratsherr ist verurteilt (Geheimnisse, Teil 3c): Er verliert seinen Sitz, ein anderer rückt nach.</summary>
    internal void RatsherrAbsetzen(Ratsherr r)
    {
        foreach (var amt in _aemter.Where(a => a.Ratsherr == r).ToList())
        {
            amt.Ratsherr = null;
            Nachruecken(amt);
        }
    }

    /// <summary>Nach einer Verurteilung rückt der bestochene Ratsherr öffentlich vom Haus ab.</summary>
    internal void GunstEntziehen(Ratsherr ratsherr, Konto konto) => _w.Meinungen.TatenEntfernen(ratsherr, konto);

    /// <summary>Zu Beginn der Jahresabrechnung: Das Protokoll der Ratssitzung beginnt leer.
    /// (Früher leerte erst die Sitzung selbst – dabei gingen Nachrücker aus Bankrott und Urteil verloren.)</summary>
    internal void ProtokollBeginnen() => _letzteSitzung.Clear();

    /// <summary>
    /// Erbfall: Das neue Oberhaupt beginnt im Rat von vorn – ohne Amt und ohne Bewerbung. Die Meinungen gelten Personen:
    /// Was die Ratsherren vom alten Oberhaupt hielten, gilt nicht für das neue.
    /// </summary>
    internal void Neuanfang(Konto konto) => Ausscheiden(konto, "Tod des Oberhaupts");

    // ═════════════════════════════════════════════════════════════════════════
    //  Ratssitzung am Jahresende
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Amtseinkommen – vor dem Jahresabschluss der Konten, damit es im abgelaufenen Jahr steht.</summary>
    internal void EinkommenZahlen()
    {
        if (_w.Kasse.IstAktiv)
        {
            _w.Kasse.GehaelterZahlen(); // aus der Stadtkasse – auch für die Ratsherren (PR #200)
            return;
        }
        foreach (var amt in _aemter.Where(a => a.Konto is not null))
            amt.Konto!.Amtseinkommen(amt.Daten.Einkommen);
    }

    /// <summary>
    /// Die Ratssitzung, die gerade abgehalten wird (null = keine). Sie läuft am Jahresende in einem Zug, ist also nur während der
    /// Jahresabrechnung gesetzt (z. B. in Meldungen der Sitzung). Siehe <see cref="Ratssitzung"/>.
    /// </summary>
    public Ratssitzung? LaufendeSitzung { get; private set; }

    /// <summary>Die zuletzt abgehaltene Ratssitzung mit dem Ergebnis je Punkt (null = seit Start oder Laden noch keine; nicht im Spielstand).</summary>
    public Ratssitzung? LetzteRatssitzung { get; private set; }

    // ── Stimmrunde vor der Sitzung (Ratssitzung PR 8, Entscheidung F5) ──────────────────────────────────────────────
    //
    // Die Menschen stimmen vor der Sitzung ab, nicht in ihr: in den letzten Minuten des Jahres (Frist „standard“ der Entscheidungen,
    // 120 Minuten = 21 bis 23 Uhr am letzten Tag) mit den üblichen Befehlen. Die Zeit läuft dabei weiter – im Mehrspieler wartet niemand.
    // Am Jahresende hält der Kern die ganze Sitzung in einem Zug ab; das Ergebnis steht dann fest (LetzteRatssitzung), und die Szene
    // spielt es nur noch ab. Wer nicht abstimmt, behält seine Voreinstellung (gesetzte Stimme, sonst Enthaltung bzw. Vorgabe bei Wahlen).
    // Die Stimmrunde hat keinen eigenen Zustand: Ob sie läuft, folgt aus der Uhr.

    /// <summary>Die Spielminute, mit der das Jahr endet und die Ratssitzung abgehalten wird – das Ende der Stimmrunde.</summary>
    public long StimmrundeFrist => (long)(_w.Uhr.Jahr - Zeit.Spielzeit.StartJahr + 1) * Zeit.Spielzeit.MinutenProTag;

    /// <summary>Die Spielminute, mit der die Stimmrunde beginnt (<see cref="StimmrundeFrist"/> minus die Frist „standard“ der Entscheidungen).</summary>
    public long StimmrundeBeginn => StimmrundeFrist - _w.Entscheidungen.Daten.FristStandard;

    /// <summary>Läuft gerade die Stimmrunde vor der Ratssitzung? (nur mit Rat)</summary>
    public bool StimmrundeLaeuft => IstAktiv && LaufendeSitzung is null && _w.Uhr.VergangeneMinuten >= StimmrundeBeginn;

    /// <summary>
    /// Die Punkte der kommenden Sitzung, zu denen dieses Haus in der Stimmrunde noch stimmen darf (eigene Stimme mit <see cref="Sitzungsstimme.Frei"/>),
    /// mit der Stimme, die ohne weiteren Befehl gilt. Leer außerhalb der Stimmrunde.
    /// </summary>
    public IReadOnlyList<Sitzungspunkt> Stimmrunde(Konto konto) =>
        StimmrundeLaeuft ? Sitzungsvorschau().Where(p => p.Stimmen.Any(s => s.Haus == konto && s.Frei)).ToList() : Array.Empty<Sitzungspunkt>();

    /// <summary>
    /// Die Tagesordnung der nächsten Ratssitzung mit den voraussichtlichen Stimmen und Begründungen – nach dem heutigen Stand.
    /// Läuft gerade eine Sitzung, ihre Punkte (abgehaltene mit Ergebnis). Leer ohne Rat oder ohne Anträge und Wahlen.
    /// </summary>
    public IReadOnlyList<Sitzungspunkt> Sitzungsvorschau() =>
        LaufendeSitzung?.Punkte ?? (IstAktiv ? new Ratssitzung(_w, null, _w.Jahr).Punkte : Array.Empty<Sitzungspunkt>());

    /// <summary>Die Ratssitzung – nach dem Jahresabschluss: Anträge, Wahlen, Verfall der Gunst. Ohne Halt in einem Zug.</summary>
    internal void Sitzung(Zufallsquelle zufall, int jahr) => SitzungBeginnen(zufall, jahr)?.AllesAbhalten();

    /// <summary>Beginnt die Ratssitzung: Sie läuft bis vor den ersten Punkt (null ohne Rat).</summary>
    internal Ratssitzung? SitzungBeginnen(Zufallsquelle zufall, int jahr)
    {
        if (!IstAktiv) return null;
        var sitzung = new Ratssitzung(_w, zufall, jahr);
        LaufendeSitzung = sitzung;
        sitzung.Beginnen();
        return sitzung;
    }

    /// <summary>Letzter Schritt der Sitzung: Bewerbungen und Stimmen verfallen, das Protokoll wird gemeldet. (Die Meinungen verblassen gleich danach.)</summary>
    internal void SitzungBeenden()
    {
        _bewerbungen.Clear();
        _wahlStimmen.Clear(); // neues Jahr, neue Wahl
        _w.Geheimnisse.SitzungVorbei(); // erpresste Stimmen sind abgegeben (Teil 3c)
        if (LaufendeSitzung is { } laufend) _w.Domamt.SitzungVorbei(laufend.Jahr); // Bewerbungen und Stimmen zum Dom verfallen

        foreach (var eintrag in _letzteSitzung)
            _w.Melden(eintrag.StartsWith("Wahl ", StringComparison.Ordinal) ? Meldungsart.Wahl
                : eintrag.StartsWith("Ratssitzung ", StringComparison.Ordinal) ? Meldungsart.Ratssitzung : Meldungsart.Sonstiges, eintrag);
        LetzteRatssitzung = LaufendeSitzung;
        LaufendeSitzung = null;
    }

    /// <summary>Ein Eintrag ins Protokoll der Sitzung (auch für Glaube, Wegebau und Anträge).</summary>
    internal void Protokollieren(string eintrag) => _letzteSitzung.Add(eintrag);

    /// <summary>Der Punkt „Statut“: abstimmen über den vorliegenden Antrag.</summary>
    internal (int Ja, int Nein, int Enthaltung, bool? Buergermeister, bool Angenommen) StatutAbstimmen(int jahr)
    {
        var (antragsteller, statut) = Antrag!.Value;
        var (ja, nein, enthaltung, buergermeister) = AbstimmungsPrognose(antragsteller, statut);
        var angenommen = IstAngenommen(ja, nein, buergermeister);
        _letzteSitzung.Add($"Ratssitzung {jahr}: Antrag von {antragsteller.Inhaber} auf Statut {statut.Kuerzel()} – {statut.Name()} " +
                           $"{(angenommen ? "ANGENOMMEN" : "abgelehnt")} ({ja} dafür, {nein} dagegen{(ja == nein ? ", der Bürgermeister entscheidet" : "")}).");
        if (angenommen)
            _w.StatutAendern(statut);
        return (ja, nein, enthaltung, buergermeister, angenommen);
    }

    /// <summary>Nach dem Punkt „Statut“ (auch ohne Antrag): Der Antrag ist erledigt.</summary>
    internal void StatutAntragSchliessen() => Antrag = null;

    /// <summary>
    /// Für wen dieser Sitz bei der Wahl stimmt – in Vorschau und Sitzung dieselbe Regel. Ein Ratsherr gibt dem Kandidaten mit den meisten
    /// Punkten seine Stimme; sind mehrere gleichauf, enthält die Liste alle (in der Sitzung entscheidet das Los). Ein Haus: eine KI nach
    /// ihrem Charakter, sonst die festgelegte Stimme oder die Vorgabe.
    /// </summary>
    internal List<Konto?> WahlStimmeVonSitz(Amt waehler, Amt amt, IReadOnlyList<Konto?> kandidaten)
    {
        // Erpresst (Teil 3c): für den Erpresser, wenn er kandidiert; sonst wie er, wenn er bei dieser Wahl selbst wählt; sonst wie sonst.
        if (Erpresser(waehler) is { } erpresser)
            switch (WahlErpresst(waehler, erpresser, amt, kandidaten))
            {
                case true: return new List<Konto?> { erpresser };
                case false: return EigeneWahlStimme(AmtVon(erpresser)!, amt, kandidaten);
            }
        return EigeneWahlStimme(waehler, amt, kandidaten);
    }

    private List<Konto?> EigeneWahlStimme(Amt waehler, Amt amt, IReadOnlyList<Konto?> kandidaten)
    {
        if (waehler.Ratsherr is { } r)
        {
            var beste = kandidaten.Max(k => Punkte(r, amt, k));
            return kandidaten.Where(k => Punkte(r, amt, k) >= beste - 1e-9).ToList();
        }
        return new List<Konto?> { HausStimme(waehler.Konto!, amt, kandidaten) };
    }

    /// <summary>Wer bei dieser Wahl abstimmt: die Wähler des Amtes ohne die Kandidaten.</summary>
    internal List<Amt> WahlWaehler(Amt amt, IReadOnlyList<Konto?> kandidaten) =>
        Waehler(amt).Where(w => w.Konto is null || !kandidaten.Contains(w.Konto)).ToList();

    /// <summary>Wie eine Wahl ausging: je Wähler die Stimme (Los = unter Gleichauf gezogen), die Zählung je Kandidat, der Gewinner.</summary>
    internal sealed record Wahlausgang(
        IReadOnlyList<(Amt Waehler, Konto? Wahl, bool Los)> Stimmen,
        IReadOnlyList<(Konto? Kandidat, int Stimmen)> Zaehlung,
        Konto? Gewinner,
        bool LosEntschied);

    /// <summary>Der Punkt „Wahl“: null, wenn niemand zur Wahl steht.</summary>
    internal Wahlausgang? Waehlen(Amt amt, Zufallsquelle zufall, int jahr)
    {
        var kandidaten = KandidatenListe(amt);
        if (kandidaten.Count == 0) return null;

        var stimmen = kandidaten.ToDictionary(k => k ?? Platzhalter, _ => 0);
        var einzeln = new List<(Amt, Konto?, bool)>();
        foreach (var waehler in WahlWaehler(amt, kandidaten))
        {
            var gleichauf = WahlStimmeVonSitz(waehler, amt, kandidaten); // KI nach Charakter, der Spieler wie festgelegt
            var wahl = gleichauf.Count == 1 ? gleichauf[0] : gleichauf[zufall.Next(gleichauf.Count)];
            einzeln.Add((waehler, wahl, gleichauf.Count > 1));
            stimmen[wahl ?? Platzhalter]++;
        }

        var hoechste = stimmen.Values.Max();
        var sieger = stimmen.Where(s => s.Value == hoechste).Select(s => s.Key).ToList();
        var gewinner = sieger.Count == 1 ? sieger[0] : sieger[zufall.Next(sieger.Count)];
        var zaehlung = string.Join(", ", stimmen.Select(s => $"{(s.Key == Platzhalter ? amt.Ratsherr?.Name : s.Key.Inhaber)} {s.Value}"));
        var ausgang = new Wahlausgang(einzeln, stimmen.Select(s => (s.Key == Platzhalter ? null : (Konto?)s.Key, s.Value)).ToList(),
            gewinner == Platzhalter ? null : gewinner, sieger.Count > 1);

        if (gewinner == Platzhalter || gewinner == amt.Konto)
        {
            _letzteSitzung.Add($"Wahl {jahr} – {amt.Name}: {amt.Inhaber} bleibt im Amt ({zaehlung}).");
            return ausgang;
        }

        // Neuer Amtsinhaber: Er gibt sein bisheriges Amt ab, das ein Nachrücker übernimmt.
        if (AmtVon(gewinner) is { } altesAmt)
        {
            altesAmt.Konto = null;
            Nachruecken(altesAmt);
        }
        var vorher = amt.Inhaber;
        var vorherHaus = amt.Konto;
        amt.Ratsherr = null;
        amt.Konto = gewinner;
        _letzteSitzung.Add($"Wahl {jahr} – {amt.Name}: {gewinner.Inhaber} löst {vorher} ab ({zaehlung}).");
        if (vorherHaus is not null) _w.Familien.AmtVerloren(vorherHaus, amt.Name, "abgewählt");
        _w.Familien.AmtErhalten(gewinner, amt.Name);
        return ausgang;
    }

    /// <summary>Platzhalter-Konto für „der Ratsherr im Amt" in der Stimmenzählung.</summary>
    private static readonly Konto Platzhalter = new("—", 0, 0);

    /// <summary>Ein freier Sitz geht an den ersten Ratsherrn ohne Amt.</summary>
    private void Nachruecken(Amt amt)
    {
        // Ein verurteilter Ratsherr (Geheimnisse, Teil 3c) rückt eine Weile in kein Amt nach. (Beim Aufbau des Rates gibt es die Geheimnisse noch nicht.)
        var frei = _ratsherren.FirstOrDefault(r => _aemter.All(a => a.Ratsherr != r) && (_w.Geheimnisse is null || !_w.Geheimnisse.IstGesperrt(r)));
        if (frei is null) return; // keine Nachrücker mehr – der Sitz bleibt leer
        amt.Ratsherr = frei;
        _letzteSitzung.Add($"{frei.Name} rückt als {amt.Name} in den Rat nach.");
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Speichern
    // ═════════════════════════════════════════════════════════════════════════

    internal RatStand Sichern(Func<Konto, int> kontoNummer) => new()
    {
        Aemter = _aemter.ToDictionary(a => a.Name, a => new SitzStand
        {
            Ratsherr = a.Ratsherr?.Name,
            Konto = a.Konto is null ? null : kontoNummer(a.Konto),
        }),
        // Sortiert: Nach einer zurückgezogenen und erneuerten Bewerbung hinge die Reihenfolge sonst davon ab, ob dazwischen geladen wurde.
        Bewerbungen = _bewerbungen.Select(b => (Nummer: kontoNummer(b.Key).ToString(), Amt: b.Value)).OrderBy(b => b.Nummer, StringComparer.Ordinal)
            .ToDictionary(b => b.Nummer, b => b.Amt),
        AntragKonto = Antrag is { } a1 ? kontoNummer(a1.Antragsteller) : null,
        AntragStatut = Antrag?.Statut,
        LetzteSitzung = new(_letzteSitzung),
        WahlStimmen = _wahlStimmen.OrderBy(s => kontoNummer(s.Key.Waehler)).ThenBy(s => s.Key.Amt, StringComparer.Ordinal)
            .Select(s => new WahlStimmeStand
            {
                Konto = kontoNummer(s.Key.Waehler),
                Amt = s.Key.Amt,
                Kandidat = s.Value.Haus is null ? null : kontoNummer(s.Value.Haus),
                Ratsherr = s.Value.Ratsherr?.Name,
            }).ToList(),
        StatutStimmen = _statutStimmen.OrderBy(s => kontoNummer(s.Key)).ToDictionary(s => kontoNummer(s.Key).ToString(), s => s.Value),
    };

    internal void Wiederherstellen(RatStand s, IReadOnlyList<Konto> konten)
    {
        foreach (var amt in _aemter)
        {
            amt.Ratsherr = null;
            amt.Konto = null;
            if (!s.Aemter.TryGetValue(amt.Name, out var sitz)) continue;
            amt.Ratsherr = sitz.Ratsherr is { } r ? RatsherrNamens(r) : null;
            amt.Konto = sitz.Konto is int k ? konten[k] : null;
        }
        // Die Gunst alter Spielstände (s.Gunst) übernimmt das Meinungswesen als Grund „Geschenke“.
        _bewerbungen.Clear();
        foreach (var (nummer, amt) in s.Bewerbungen)
            _bewerbungen[konten[int.Parse(nummer)]] = amt;
        Antrag = s.AntragKonto is int ak && s.AntragStatut is { } st ? (konten[ak], st) : null; // leert die Stimmen zum Statut
        _wahlStimmen.Clear();
        foreach (var w in s.WahlStimmen)
        {
            var ratsherr = w.Ratsherr is { } name ? RatsherrNamens(name) : null;
            if (w.Kandidat is int kandidat) _wahlStimmen[(konten[w.Konto], w.Amt)] = (konten[kandidat], null);
            else if (ratsherr is not null) _wahlStimmen[(konten[w.Konto], w.Amt)] = (null, ratsherr);
        }
        foreach (var (nummer, ja) in s.StatutStimmen)
            _statutStimmen[konten[int.Parse(nummer)]] = ja;
        _letzteSitzung.Clear();
        _letzteSitzung.AddRange(s.LetzteSitzung);
    }
}
