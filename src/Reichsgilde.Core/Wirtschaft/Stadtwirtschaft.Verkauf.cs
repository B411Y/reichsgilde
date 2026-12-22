using Reichsgilde.Core.Speichern;

namespace Reichsgilde.Core.Wirtschaft;

/// <summary>Ein Posten der Lagerware, die beim Verkauf mitgeht: Stück und Erlös (Marktpreis abzüglich Bearbeitungsgebühr).</summary>
public sealed record Lagerposten(string Ware, int Stueck, double Wert);

/// <summary>
/// Was der Verkauf eines Betriebs bringen würde – für die Rückfrage vor dem Verkauf.
/// Alle Beträge in Gulden; <see cref="Summe"/> fließt ins Bargeld (dazu die <see cref="Kasse"/> eines Geldleihers).
/// </summary>
/// <param name="Betrieb">Name des Betriebs.</param>
/// <param name="IstPacht">Umlandbetrieb: Die Pacht wird gekündigt, für den Betrieb selbst gibt es nichts.</param>
/// <param name="Stufe">Gebäudestufe – so steht er danach zum Verkauf.</param>
/// <param name="Wert">Voller Wert: Kaufpreis der Stufe 1 und alle Ausbauten bis zur Stufe (Pacht: 0). So viel zahlt der nächste Käufer.</param>
/// <param name="Gebaeudeerloes">Was das Haus für den Betrieb bekommt (75 % des Werts).</param>
/// <param name="Lagerware">Die mitverkaufte Ware, je Ware mit Erlös.</param>
/// <param name="Warenerloes">Summe der Lagerware (Marktpreis −20 %, ohne Wirkung auf den Markt).</param>
/// <param name="Abrechnung">Anteilige Löhne, Wächter und Unterhalt bzw. Pacht bis heute – wird abgezogen.</param>
/// <param name="Summe">Gebäude + Ware − Abrechnung.</param>
/// <param name="Kasse">Geldleiher: Die Kasse kommt zurück ins Bargeld (kein Erlös, das Geld gehört dem Haus schon).</param>
/// <param name="Personal">Arbeitskräfte, die mit dem Betrieb gehen (Art → Anzahl).</param>
/// <param name="Karren">Karren, die mit dem Betrieb gehen.</param>
/// <param name="Waechter">Geht ein Wächter mit?</param>
/// <param name="Verboten">Warum der Verkauf gerade nicht geht (null = er geht).</param>
public sealed record Verkaufsvorschau(
    string Betrieb, bool IstPacht, int Stufe, double Wert, double Gebaeudeerloes,
    IReadOnlyList<Lagerposten> Lagerware, double Warenerloes, double Abrechnung, double Summe, double Kasse,
    IReadOnlyDictionary<string, int> Personal, IReadOnlyList<string> Karren, bool Waechter, string? Verboten);

/// <summary>
/// Betriebe verkaufen und verkaufte Betriebe wieder erwerben (Entscheidung zu PR #75, Regeln vom 16.10.2026).
///
///   • Eine Werkstatt bringt 75 % ihres Werts (Kaufpreis der Stufe 1 + alle Ausbauten), eine Umlandpacht wird gekündigt.
///   • Personal, Wächter und Karren gehen mit; die Lagerware wird zum Marktpreis −20 % mitverkauft.
///   • Mindestens ein Betrieb bleibt; nicht während eines Umbaus und nicht, solange ein Karren unterwegs ist.
///   • Danach ist der Betrieb wieder eine freie Liegenschaft – mit seiner Stufe, zum vollen Wert und nur für Käufer
///     mit dem Meistergrad dieser Stufe. Das gilt auch für die Startbetriebe.
/// </summary>
public sealed partial class Stadtwirtschaft
{
    /// <summary>Verkaufte Betriebe, die wieder zu haben sind – gehen den gleichnamigen Einträgen aus den Daten vor.</summary>
    private readonly List<LiegenschaftDaten> _abgegeben = new();

    /// <summary>
    /// Liegenschaften, die noch niemandem gehören: die aus den Daten und verkaufte Betriebe
    /// (diese mit ihrer Stufe in <see cref="LiegenschaftDaten.Art"/>, dem vollen Wert als Kaufpreis, <see cref="LiegenschaftDaten.Bebaut"/>
    /// und <see cref="LiegenschaftDaten.MindestGrad"/>).
    /// </summary>
    public IEnumerable<LiegenschaftDaten> FreieLiegenschaften =>
        Daten.Liegenschaften.Where(l => _abgegeben.All(a => a.Name != l.Name))
            .Concat(_abgegeben)
            .Where(l => _betriebe.All(b => b.Name != l.Name) && !_ohnePlatz.Contains(l.Name));

    /// <summary>Werkstätten zum Kauf, für die die Karte keinen Platz mehr hat (alte Spielstände) – sie sind nicht mehr zu haben.</summary>
    private readonly HashSet<string> _ohnePlatz = new();

    /// <summary>
    /// Nach dem Laden (Karte, Konten und Betriebe stehen): Werkstätten auf Werkstattplätzen der Karte (alte Spielstände) werden Grundstücke
    /// (<see cref="Bauen.Bauwesen.AltePlaetzeUmwandeln"/>). Werkstätten in der Stadt ohne Platz bekommen
    /// ein Grundstück in einer Bauzone (<see cref="Bauen.Bauwesen.OhnePlatzEinordnen"/>); freie Werkstätten ohne Platz sind nicht mehr
    /// zu haben. Betrifft alte Spielstände mit den zehn Werkstätten zum Kauf, die seit PR #162 gestrichen sind. Gibt die Namen der
    /// Betriebe zurück, für die keine Stelle frei war (sie arbeiten weiter, nur ohne Bild).
    /// </summary>
    internal IReadOnlyList<string> PlaetzeNachDemLaden()
    {
        if (Karte is null) return Array.Empty<string>();
        // Alte Spielstände (vor „nur noch Bauzonen“, 15.11.2026): Werkstätten auf Werkstattplätzen der Karte werden Grundstücke derselben Fläche
        Bauen.AltePlaetzeUmwandeln(_betriebe.Where(b => b.InDerStadt).Select(b => (b.Name, Stufe1(b)))
            .Concat(FreieLiegenschaften.Where(l => Daten.KenntArt(l.Art) && Daten.Art(l.Art).InDerStadt).Select(l => (l.Name, l.Art))).ToList());
        var ohne = Bauen.OhnePlatzEinordnen(_betriebe.Where(b => b.InDerStadt).Select(b => (b.Name, Stufe1(b))).ToList());
        foreach (var l in FreieLiegenschaften.Where(l => Daten.KenntArt(l.Art) && Daten.Art(l.Art).InDerStadt && Bauen.PlatzVon(l.Name) is null).ToList())
            _ohnePlatz.Add(l.Name);
        return ohne;
    }

    private Betriebsart Stufe1(Betrieb b) => Daten.Berufe.TryGetValue(b.Artdaten.Beruf, out var beruf) ? beruf.Werkstatt : b.Art;

    /// <summary>
    /// Am Ende des Aufbaus einer Partie: Eine Werkstatt in der Stadt, die noch keinen Platz hat (eine zweite Stadtwerkstatt eines Hauses alter
    /// Karten bei „Schwer“; das Los gibt jedem Haus eine Stelle), bekommt die erste freie Stelle der Bauzonen.
    /// </summary>
    internal void StartbetriebeEinordnen() => Bauen.OhnePlatzEinordnen(_betriebe.Where(b => b.InDerStadt).Select(b => (b.Name, Stufe1(b))).ToList());

    /// <summary>
    /// Ein Haus hat einen Betrieb verkauft oder eine Pacht gekündigt. Der Betrieb gehört niemandem mehr
    /// (er steht nicht mehr in <see cref="Betriebe"/>); die Liegenschaft ist wieder frei.
    /// </summary>
    public event Action<Betrieb, LiegenschaftDaten>? BetriebAbgegeben;

    private LiegenschaftDaten? Liegenschaft(string name) => _ohnePlatz.Contains(name) ? null
        : _abgegeben.FirstOrDefault(x => x.Name == name) ?? Daten.Liegenschaften.FirstOrDefault(x => x.Name == name);

    /// <summary>Warum dieses Haus die Liegenschaft nicht erwerben kann (null = es geht).</summary>
    public string? LiegenschaftErwerbVerboten(Konto konto, string name)
    {
        if (Liegenschaft(name) is not { } l)
            return $"Eine Liegenschaft „{name}“ gibt es nicht.";
        if (_betriebe.FirstOrDefault(b => b.Name == name) is { } vergeben)
            return $"{name} gehört bereits {vergeben.Konto.Inhaber}.";
        if (konto.Stand < Daten.StandStufe(l.MindestStand))
            return $"{name} ist erst ab dem Stand {l.MindestStand} zu haben – {konto.Inhaber} ist {StandVon(konto).Name}.";
        var art = Daten.Art(l.Art);
        if (Daten.Berufe.Count > 0 && konto.Berufe.Count > 0 && !konto.Beherrscht(art.Beruf)) // ohne jedes Handwerk darf man mit jedem anfangen
            return $"{name} ist ein Betrieb der {art.Beruf}. {konto.Inhaber} beherrscht dieses Handwerk nicht – erst erlernen.";
        if (Kirchenwesen.KirchengrenzeVerboten(konto, l.Art) is { } kirchen) return kirchen; // höchstens eine Kirche je Glaube
        if (l.MindestGrad > 1 && konto.Meistergrad(art.Beruf) < l.MindestGrad)
            return $"{name} ist eine {art.Name} (Stufe {art.Stufe}) – dafür braucht es {art.Beruf} im {l.MindestGrad}. Meistergrad, " +
                   $"{konto.Inhaber} ist im {konto.Meistergrad(art.Beruf)}.";
        // Kaufpreis plus die Kosten des ersten Jahres müssen gedeckt sein – sonst droht sofort die Schuldenfalle.
        if (konto.Vermoegen < l.Kaufpreis + art.Fixkosten)
            return $"Für {name} braucht es {Zahlenformat.Ganz(l.Kaufpreis + art.Fixkosten)} {Daten.Allgemein.Waehrung} " +
                   $"({(l.IstPacht ? "erste Jahrespacht" : $"Kaufpreis {Zahlenformat.Ganz(l.Kaufpreis)} und ein Jahr Unterhalt")}).";
        return null;
    }

    private Befehlsergebnis LiegenschaftErwerbenAusfuehren(Konto konto, string name)
    {
        if (LiegenschaftErwerbVerboten(konto, name) is { } grund)
            return Befehlsergebnis.Abgelehnt(grund);
        var l = Liegenschaft(name)!;
        var waehrung = Daten.Allgemein.Waehrung;
        if (l.Kaufpreis > 0) konto.Investition(l.Kaufpreis);
        var betrieb = BetriebEroeffnen(l.Name, l.Art, konto); // leer, mit dem Startkarren – auch ein gebrauchter Betrieb
        foreach (var kennung in l.Einrichtung) betrieb.EinrichtungHinzufuegen(kennung); // die Einrichtung ist im Haus geblieben
        _abgegeben.RemoveAll(x => x.Name == name);
        Melden(l.IstPacht
            ? $"{konto.Inhaber} pachtet {name} ({Zahlenformat.Ganz(Daten.Fixkosten(l.Art))} {waehrung} Pacht im Jahr)."
            : $"{konto.Inhaber} kauft {name} für {Zahlenformat.Ganz(l.Kaufpreis)} {waehrung}.");
        BetriebErworben?.Invoke(betrieb);
        return Befehlsergebnis.Ok($"{name} gehört nun {konto.Inhaber}. Jetzt Personal einstellen!");
    }

    // ── Wert eines Betriebs ─────────────────────────────────────────────────

    /// <summary>
    /// Was ein Betrieb wert ist: Kaufpreis der Stufe 1 plus alle Ausbauten bis zu seiner Stufe
    /// (Gießerei 3.500, Schmiede 6.000, Goldschmiede 11.000) plus der Preis der Einrichtung. Eine Pacht ist nichts wert.
    /// </summary>
    public double Betriebswert(Betrieb betrieb) =>
        Wert(betrieb.Name, betrieb.Art) is var wert and > 0 ? wert + Werkstaetten.Einrichtungswert(betrieb) : 0;

    /// <summary>Bauwert eines Betriebs: Kaufpreis der Stufe 1 plus Ausbauten, ohne Einrichtung (Grundlage der Reparatur nach einem Blitzschlag). Pacht: 0.</summary>
    internal double Bauwert(Betrieb betrieb) => Wert(betrieb.Name, betrieb.Art);

    private double Wert(string name, Betriebsart art)
    {
        var (grundart, ausbauten) = Grundart(art);
        return Grundpreis(name, grundart) is var preis and > 0 ? preis + ausbauten : 0;
    }

    /// <summary>Die Stufe-1-Art, aus der diese Art durch Ausbau entsteht, und was die Ausbauten bis hierher gekostet haben.</summary>
    private (Betriebsart Art, double Ausbauten) Grundart(Betriebsart art)
    {
        double summe = 0;
        for (var i = 0; i < 10; i++) // die Prüfung der Daten schließt Kreise aus; die Grenze ist nur Vorsicht
        {
            var vorher = Daten.Betriebsarten.Where(x => x.Value.Ausbau == art).Select(x => (Art: x.Key, Daten: x.Value)).FirstOrDefault();
            if (vorher.Daten is null) break;
            summe += vorher.Daten.AusbauKosten;
            art = vorher.Art;
        }
        return (art, summe);
    }

    /// <summary>
    /// Die Liegenschaft aus den Daten, nach der sich ein Betrieb richtet (Mindeststand): die gleichnamige, sonst die günstigste derselben Art.
    /// Werkstätten in der Stadt stehen seit Datenversion 40 nicht mehr unter „liegenschaften“ – für sie gibt es meist keine (dann Bürger).
    /// </summary>
    internal LiegenschaftDaten? Vorbild(string name, Betriebsart grundart) =>
        Daten.Liegenschaften.FirstOrDefault(l => l.Name == name)
        ?? Daten.Liegenschaften.Where(l => l.Art == grundart).OrderBy(l => l.Kaufpreis).ThenBy(l => l.Name, StringComparer.Ordinal).FirstOrDefault();

    /// <summary>
    /// Kaufpreis der Stufe 1: der der gleichnamigen Liegenschaft, sonst der der Art („kaufpreis“ unter „betriebsarten“), sonst der
    /// der günstigsten Liegenschaft dieser Art, sonst der der günstigsten Werkstatt der Stadt. Umland wird gepachtet (0).
    /// So kostet die Startgießerei am Weinmarkt so viel wie eine neu gebaute Gießerei.
    /// </summary>
    internal double Grundpreis(string name, Betriebsart grundart)
    {
        if (Daten.Liegenschaften.FirstOrDefault(l => l.Name == name) is { } gleichnamig) return gleichnamig.Kaufpreis;
        var art = Daten.Art(grundart);
        if (!art.InDerStadt) return 0;
        if (art.Kaufpreis > 0) return art.Kaufpreis;
        if (Vorbild(name, grundart) is { } l) return l.Kaufpreis;
        return Daten.Betriebsarten.Values.Select(x => x.Kaufpreis).Concat(Daten.Liegenschaften.Select(x => x.Kaufpreis))
            .Where(p => p > 0).DefaultIfEmpty(0).Min();
    }

    /// <summary>Welcher Meistergrad für eine Werkstatt dieser Art (Stufe) nötig ist.</summary>
    private int MindestGrad(Betriebsart art) => Daten.Meistergrade?.GradFuerStufe(Daten.Art(art).Stufe) ?? 1;

    private LiegenschaftDaten FreieLiegenschaft(string name, Betriebsart art, double kaufpreis, string mindestStand, List<string>? einrichtung = null) => new()
    {
        Name = name, Art = art, Kaufpreis = kaufpreis, MindestStand = mindestStand, Bebaut = true, MindestGrad = MindestGrad(art),
        Einrichtung = einrichtung ?? new(),
    };

    // ── Verkaufen ───────────────────────────────────────────────────────────

    /// <summary>Warum dieses Haus den Betrieb (gerade) nicht verkaufen kann (null = es geht).</summary>
    public string? VerkaufVerboten(Konto konto, Betrieb betrieb)
    {
        if (betrieb.Konto != konto || !_betriebe.Contains(betrieb))
            return $"{betrieb.Name} gehört nicht {konto.Inhaber}.";
        if (!konto.IstAktiv)
            return $"{konto.Inhaber} kann nichts mehr verkaufen.";
        if (_betriebe.Count(b => b.Konto == konto) <= 1)
            return $"{betrieb.Name} ist der letzte Betrieb von {konto.Inhaber} – einer muss bleiben.";
        if (betrieb.UmbauMinuten > 0)
            return $"{betrieb.Name} wird gerade umgebaut – verkaufen erst, wenn der Umbau fertig ist.";
        if (betrieb.Karren.FirstOrDefault(k => k.Zustand != KarrenZustand.AmBetrieb) is { } unterwegs)
            return $"{unterwegs.Name} ist unterwegs – verkaufen erst, wenn alle Karren am Betrieb stehen.";
        // Selbst gefahren: Karren dieses Betriebs, die woanders stehen, und fremde Karren, die hier stehen oder hierher fahren (Datenversion 98)
        if (betrieb.Karren.FirstOrDefault(k => k.StandortBetrieb is not null) is { } woanders)
            return $"{woanders.Name} steht an {woanders.StandortBetrieb} – verkaufen erst, wenn alle Karren am Betrieb stehen.";
        if (_betriebe.Where(b => b != betrieb).SelectMany(b => b.Karren)
                .FirstOrDefault(k => k.StandortBetrieb == betrieb.Name || k.ZielBetrieb == betrieb.Name || k.VonBetrieb == betrieb.Name) is { } gast)
            return $"{gast.Name} ({gast.Heimat.Name}) steht an {betrieb.Name} oder fährt dorthin – erst wegschicken.";
        return null;
    }

    /// <summary>Was der Verkauf dieses Betriebs jetzt bringen würde – und ob er geht (für die Rückfrage in der Oberfläche).</summary>
    public Verkaufsvorschau VerkaufVorschau(Betrieb betrieb)
    {
        var v = Daten.Verkauf;
        var wert = Betriebswert(betrieb);
        var lager = LagerMitKarren(betrieb).Where(x => x.Value > 0)
            .Select(x => new Lagerposten(x.Key, x.Value, x.Value * Marktpreis(x.Key) * (1 - v.WarenAbschlag)))
            .ToList();
        var (loehne, fix) = Abrechnung(betrieb);
        var gebaeude = wert * v.Anteil;
        var waren = lager.Sum(x => x.Wert);
        return new Verkaufsvorschau(
            betrieb.Name, wert <= 0, betrieb.Stufe, wert, gebaeude, lager, waren, loehne + fix, gebaeude + waren - loehne - fix,
            Bank.IstAktiv ? Bank.Kasse(betrieb) : 0,
            new Dictionary<string, int>(betrieb.Belegung), betrieb.Karren.Select(k => k.Name).ToList(), betrieb.Waechter,
            VerkaufVerboten(betrieb.Konto, betrieb));
    }

    /// <summary>
    /// Das Lager samt der Ladung der Karren, die am Betrieb stehen (selbst gefahren steht ein Karren beladen da): Beim Verkauf wird die Ladung
    /// erst abgeladen und mit ausgezahlt (<see cref="VerkaufenAusfuehren"/>), wie beim Verkauf eines einzelnen Karrens.
    /// </summary>
    private static SortedDictionary<string, int> LagerMitKarren(Betrieb betrieb)
    {
        var summe = new SortedDictionary<string, int>(betrieb.Lager.ToDictionary(x => x.Key, x => x.Value), StringComparer.Ordinal);
        foreach (var karren in betrieb.Karren.Where(k => k.Zustand == KarrenZustand.AmBetrieb && k.StandortBetrieb is null))
            foreach (var (ware, stueck) in karren.Ladung)
                summe[ware] = summe.GetValueOrDefault(ware) + stueck;
        return summe;
    }

    /// <summary>Marktpreis einer Ware – Waren ohne Marktstand zum Grundpreis.</summary>
    private double Marktpreis(string ware) =>
        Markt.Staende.Any(s => s.Ware == ware) ? Markt[ware].Preis : Daten.Waren.GetValueOrDefault(ware)?.Grundpreis ?? 0;

    /// <summary>
    /// Löhne (mit Wächter) und Unterhalt bzw. Pacht, anteilig bis heute. Sonst würden sie erst am Jahresende fällig –
    /// und wer kurz davor verkauft, hätte das ganze Jahr umsonst arbeiten lassen.
    /// </summary>
    private (double Loehne, double Fixkosten) Abrechnung(Betrieb betrieb)
    {
        var anteil = Uhr.TagesFortschritt;
        var loehne = betrieb.Belegung.Sum(b => betrieb.Abrechnungslohn(b.Key, b.Value)) + (betrieb.Waechter && Daten.Gauner is { } g ? g.WaechterKosten : 0);
        return (loehne * anteil, betrieb.Unterhalt * anteil);
    }

    /// <summary>
    /// Lohn, der beim Entlassen so vieler Arbeitskräfte dieser Art fällig wird: anteilig bis heute, wie beim Betriebsverkauf
    /// (<see cref="Abrechnung"/>; Nutzer 22.12.2026). Vor dem Entlassen fragen, danach buchen.
    /// </summary>
    internal double LohnBisHeute(Betrieb betrieb, string arbeitskraft, int anzahl) =>
        anzahl <= 0 ? 0 : betrieb.Abrechnungslohn(arbeitskraft, anzahl) * Uhr.TagesFortschritt;

    /// <summary>Lohn, der beim Entlassen eines Wächters (Betrieb oder Wohnhaus) fällig wird: anteilig bis heute.</summary>
    internal double WaechterlohnBisHeute => (Daten.Gauner?.WaechterKosten ?? 0) * Uhr.TagesFortschritt;

    /// <summary>„ (Lohn bis heute: 120 Gulden)“ für die Antwort auf das Entlassen – leer, wenn nichts fällig war.</summary>
    internal string LohnText(double lohn) => lohn > 0 ? $" (Lohn bis heute: {Zahlenformat.Ganz(lohn)} {Daten.Allgemein.Waehrung})" : "";

    private Befehlsergebnis VerkaufenAusfuehren(Betrieb betrieb)
    {
        var konto = betrieb.Konto;
        if (VerkaufVerboten(konto, betrieb) is { } grund)
            return Befehlsergebnis.Abgelehnt(grund);
        // Beladene Karren am Betrieb (selbst gefahren) laden erst ab – die Ladung wird mit der Lagerware ausgezahlt, statt zu verschwinden.
        foreach (var karren in betrieb.Karren.Where(k => k.Ladung.Count > 0)) karren.Abladen(betrieb);
        var vorschau = VerkaufVorschau(betrieb);
        var waehrung = Daten.Allgemein.Waehrung;

        var (loehne, fix) = Abrechnung(betrieb);
        if (loehne > 0) betrieb.PersonalBuchen(loehne);
        if (fix > 0) betrieb.FixkostenBuchen(fix);
        if (vorschau.Gebaeudeerloes + vorschau.Warenerloes > 0) konto.Verkauf(vorschau.Gebaeudeerloes + vorschau.Warenerloes);
        var frei = Freigeben(betrieb, vorschau.Wert);

        var ware = vorschau.Lagerware.Count > 0 ? $", die Lagerware {Zahlenformat.Ganz(vorschau.Warenerloes)}" : "";
        var abzug = vorschau.Abrechnung > 0.5 ? $", abzüglich {Zahlenformat.Ganz(vorschau.Abrechnung)} Löhne und {(vorschau.IstPacht ? "Pacht" : "Unterhalt")} bis heute" : "";
        Melden(vorschau.IstPacht
            ? $"{konto.Inhaber} kündigt die Pacht für {betrieb.Name}."
            : $"{konto.Inhaber} verkauft {betrieb.Name} ({betrieb.Artdaten.Name}) für {Zahlenformat.Ganz(vorschau.Gebaeudeerloes)} {waehrung}.");
        BetriebAbgegeben?.Invoke(betrieb, frei);
        return Befehlsergebnis.Ok(vorschau.IstPacht
            ? $"Die Pacht für {betrieb.Name} ist gekündigt{ware}{abzug}. Personal und Karren gehen mit."
            : $"{betrieb.Name} ist verkauft: {Zahlenformat.Ganz(vorschau.Gebaeudeerloes)} {waehrung} für das Haus{ware}{abzug}. " +
              "Personal, Wächter und Karren gehen mit.");
    }

    /// <summary>
    /// Der Betrieb gehört niemandem mehr: Kasse zurück ins Bargeld, aus Gästebuch, Kirchenbuch und Hinterzimmer streichen,
    /// und er steht als freie Liegenschaft zum Verkauf – mit seiner Stufe und dem vollen Wert.
    /// </summary>
    private LiegenschaftDaten Freigeben(Betrieb betrieb, double wert)
    {
        if (Bank.IstAktiv)
        {
            Bank.KasseAufloesen(betrieb);
            Bank.BetriebFreigegeben(betrieb);
        }
        Gastwirtschaft.BetriebAufgegeben(betrieb);
        Kirchenwesen.BetriebAufgegeben(betrieb);
        Gauner.BetriebAufgegeben(betrieb);
        _betriebe.Remove(betrieb);

        var vorbild = Vorbild(betrieb.Name, Grundart(betrieb.Art).Art);
        var stand = vorbild?.MindestStand ?? Daten.Staende[Math.Min(1, Daten.Staende.Count - 1)].Name;
        var frei = FreieLiegenschaft(betrieb.Name, betrieb.Art, wert, stand, wert > 0 ? betrieb.Einrichtung.ToList() : null);
        _abgegeben.RemoveAll(x => x.Name == betrieb.Name);
        _abgegeben.Add(frei);
        return frei;
    }

    /// <summary>
    /// Betriebe bankrotter oder erloschener Häuser stehen zum Verkauf wie verkaufte Werkstätten (Entscheidung vom 17.10.2026) –
    /// ohne Erlös: Die Gläubiger bzw. die Stadt nehmen sie. Personal ist schon fort (<see cref="Stilllegen"/>), Lager und Karren gehen mit.
    /// </summary>
    private void ToteBetriebeFreigeben()
    {
        if (_betriebe.All(b => b.Konto.IstAktiv)) return;
        foreach (var gruppe in _betriebe.Where(b => !b.Konto.IstAktiv).GroupBy(b => b.Konto).ToList())
        {
            foreach (var betrieb in gruppe)
            {
                var frei = Freigeben(betrieb, Betriebswert(betrieb)); // nicht im Aufruf: „?.Invoke“ wertet ohne Zuhörer die Argumente nicht aus
                BetriebAbgegeben?.Invoke(betrieb, frei);
            }
            Melden($"Die Betriebe von {gruppe.Key.Inhaber} stehen nun zum Verkauf: {string.Join(", ", gruppe.Select(b => b.Name))}.");
        }
    }

    /// <summary>Eine neu gebaute Werkstatt, deren Bauherr nicht mehr im Spiel ist: Sie steht zum Verkauf (Stufe 1, Neubaupreis).</summary>
    internal void NeubauFreigeben(string name, Betriebsart art, string mindestStand)
    {
        _abgegeben.RemoveAll(x => x.Name == name);
        _abgegeben.Add(FreieLiegenschaft(name, art, Grundpreis("", art), mindestStand));
    }

    /// <summary>
    /// Ein Startbetrieb der Karte, den beim Start niemand bekommt (Schwierigkeit „Normal“: der Umlandbetrieb eines KI-Hauses):
    /// Er steht frei wie ein gekündigter Betrieb – Umland zur Pacht, eine Werkstatt zum Kaufpreis ihrer Art, ab dem Stand ihres Vorbilds.
    /// </summary>
    internal void StartbetriebFreigeben(string name, Betriebsart art)
    {
        var stand = Vorbild(name, Grundart(art).Art)?.MindestStand ?? Daten.Staende[Math.Min(1, Daten.Staende.Count - 1)].Name;
        _abgegeben.RemoveAll(x => x.Name == name);
        _abgegeben.Add(FreieLiegenschaft(name, art, Wert(name, art), stand));
    }

    /// <summary>Eine neue Werkstatt ist fertig gebaut – für die Darstellung wie ein Kauf (<see cref="BetriebErworben"/>).</summary>
    internal void ErworbenMelden(Betrieb betrieb) => BetriebErworben?.Invoke(betrieb);

    // ── Speichern ───────────────────────────────────────────────────────────

    private List<FreieLiegenschaftStand>? AbgegebeneSichern() => _abgegeben.Count == 0 ? null
        : _abgegeben.Select(l => new FreieLiegenschaftStand
        {
            Name = l.Name, Art = l.Art, Kaufpreis = l.Kaufpreis, MindestStand = l.MindestStand, Einrichtung = l.Einrichtung.Count > 0 ? l.Einrichtung.ToList() : null,
        }).ToList();

    private void AbgegebeneWiederherstellen(List<FreieLiegenschaftStand>? s)
    {
        foreach (var l in s ?? new())
            _abgegeben.Add(FreieLiegenschaft(l.Name, l.Art, l.Kaufpreis, l.MindestStand, l.Einrichtung?.Select(EinrichtungDaten.AktuelleKennung).ToList()));
    }
}
