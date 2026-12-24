using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Ki;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde.Core.Partie;

// ═════════════════════════════════════════════════════════════════════════════
//  Würfeln um die Startplätze (Entscheidungen des Nutzers vom 23.12.2026)
//
//    • Würfeln: Jedes Haus wirft zwei Würfel, alle zugleich (StartWerfen; die Rivalen werfen von selbst). Eine Runde ist fertig, wenn alle
//      geworfen haben, die in ihr dran sind – erst dann stehen die Würfe der anderen in Wuerfe(runde). Wertung: Startwertung.
//    • Gleichstand: Nur die Gleichen würfeln in der nächsten Runde weiter und verteilen ihre Plätze unter sich. Mehrere Gruppen würfeln zugleich.
//    • Setzen: Reihum setzt jedes Haus Wohnhaus und Werkstatt. Der Mensch mit dem Baubefehl (Startform, Bauwesen.Start.cs), ein Rivale mit
//      RivalSetzen – je Befehl ein Gebäude, damit die Oberfläche das Tempo bestimmt.
//    • Rivalen losen ihre Stelle. Leicht: jede gleich wahrscheinlich. Normal und Schwer: je kürzer der Weg zum Markt, desto wahrscheinlicher
//      (kiStaerke.stadtmitteNormal und stadtmitteSchwer) – es zählt die Stärke des einzelnen Hauses. Ein Mensch, dessen Platz verfällt, wird immer
//      gleich wahrscheinlich gelost.
//    • Wartet ein Mensch zu lang, stellt StartplatzVerfallen sein Haus ans Ende, und sein Platz wird gelost. Wann das ist, entscheidet die
//      Oberfläche bzw. der Gastgeber: Uhrzeit gehört nicht in den Kern.
//    • Platz für alle: Bauwesen.Startreserve.cs hält jedem Haus, das noch setzt, eine Stelle frei.
//
//  Solange die Reihenfolge offen ist, läuft kein Tick (Simulation.Tick), und die KI der Rivalen ist noch nicht angemeldet: Sie handelte sonst,
//  bevor alle stehen. Augen und Plätze kommen aus eigenen Zufallsquellen je Haus und Runde – wer zuerst klickt, ändert nichts, und die übrigen
//  Würfe der Partie bleiben unberührt.
// ═════════════════════════════════════════════════════════════════════════════

/// <summary>Zwei Würfel, die höhere Zahl vorn.</summary>
public readonly record struct Augen
{
    public Augen(int a, int b)
    {
        if (a is < 1 or > 6 || b is < 1 or > 6) throw new ArgumentOutOfRangeException(nameof(a), "Ein Würfel zeigt 1 bis 6.");
        (Hoch, Tief) = (Math.Max(a, b), Math.Min(a, b));
    }

    public int Hoch { get; }
    public int Tief { get; }
    public bool IstPasch => Hoch == Tief;
    public bool IstMeier => Hoch == 2 && Tief == 1;
    public override string ToString() => $"{Hoch}{Tief}";
}

/// <summary>Die Wertung: Meier (21), dann die Pasche 66 bis 11, dann 65 bis 31.</summary>
public static class Startwertung
{
    /// <summary>Der Rang von 1 (Meier, am besten) bis 21 (31).</summary>
    public static int Rang(Augen a)
    {
        if (a.IstMeier) return 1;
        if (a.IstPasch) return 8 - a.Hoch; // 66 = 2 … 11 = 7
        var rang = 8;
        for (var hoch = 6; hoch > a.Hoch; hoch--) rang += hoch - 1; // je hoher Zahl die Würfe hoch|hoch-1 … hoch|1
        return rang + (a.Hoch - 1 - a.Tief);
    }
}

public enum Startphase { Wuerfeln, Setzen, Fertig }

/// <summary>Ein Wurf um die Startplätze.</summary>
public sealed record Startwurf(Konto Haus, int Runde, Augen Augen);

/// <summary>Ein gesetztes Startgebäude: wo es steht, sagt das Grundstück (<see cref="Grundstueck.Grundriss"/>, schräg an der Front <see cref="Grundstueck.Front"/>).</summary>
public sealed record Startsetzung(Konto Haus, Grundstueck Grundstueck)
{
    public bool IstWerkstatt => Grundstueck.Art == Grundstuecksart.Werkstatt;
}

/// <summary>Ein Betrieb, den ein Rivale zusammen mit seiner Werkstatt bekommt („Schwer“: der Umlandbetrieb).</summary>
public sealed record Startzugabe(string Name, Betriebsart Art, string? Produkt, string Kraft, int Anzahl);

/// <summary>Ein Haus der Reihenfolge.</summary>
/// <param name="Werkstatt">Die Werkstatt seines Startberufs.</param>
/// <param name="Profil">Die KI des Rivalen; null: ein Mensch.</param>
/// <param name="Werkstattname">Fester Name der Werkstatt (Rivalen); null: nach der Straße, an der sie steht.</param>
/// <param name="Produkt">Was die Werkstatt zuerst herstellt; null: die Voreinstellung.</param>
/// <param name="Staerke">Die Stärke des Rivalen: wie nah er zur Stadtmitte setzt; null (ein Mensch): jede Stelle gleich wahrscheinlich.</param>
internal sealed record Startteilnehmer(Konto Konto, Betriebsart Werkstatt, KiProfil? Profil = null, string? Werkstattname = null, string? Produkt = null,
    IReadOnlyList<Startzugabe>? Zugaben = null, KiStaerke? Staerke = null)
{
    public bool IstMensch => Profil is null;
}

/// <summary>Das Würfeln um die Startplätze und das Setzen reihum (siehe Kopf der Datei).</summary>
public sealed class Startreihenfolge
{
    private const int WurfSchluessel = 0x577566; // „Wuf“
    private const int PlatzSchluessel = 0x506C61; // „Pla“

    private readonly Stadtwirtschaft _w;
    private readonly int _startwert;
    private readonly List<Startteilnehmer> _teilnehmer;
    private readonly List<Startwurf> _wuerfe = new();
    private readonly List<Startsetzung> _setzungen = new();
    private readonly List<Konto> _verfallen = new(); // in der Reihenfolge, in der sie ans Ende kamen

    /// <summary>Die Rangfolge, soweit sie steht: Wer sich eine Gruppe teilt, würfelt noch darum.</summary>
    private List<List<Konto>> _gruppen;

    private bool _setztGerade;

    private Startreihenfolge(Stadtwirtschaft w, int startwert, IEnumerable<Startteilnehmer> teilnehmer)
    {
        (_w, _startwert, _teilnehmer) = (w, startwert, teilnehmer.ToList());
        _gruppen = new List<List<Konto>> { _teilnehmer.Select(t => t.Konto).ToList() };
    }

    /// <summary>Beim Aufbau der Partie: Die Häuser stehen fest und haben eine offene Startwahl; jetzt wird gewürfelt.</summary>
    /// <param name="plaetze">Für jedes Haus ein Platz, der ihm erst einmal freigehalten wird (dichte Aufstellung der Karte).</param>
    internal static Startreihenfolge Eroeffnen(Stadtwirtschaft w, int startwert, IReadOnlyList<Startteilnehmer> teilnehmer, IReadOnlyList<Startort> plaetze)
    {
        var s = new Startreihenfolge(w, startwert, teilnehmer);
        foreach (var t in teilnehmer) w.Bauen.StartwahlEroeffnen(t.Konto, t.Werkstatt);
        w.Bauen.StartreserveAnlegen(teilnehmer.Select(t => (t.Konto, t.Werkstatt)).ToList(), plaetze);
        w.Startreihenfolge = s;
        s.WegeVorrechnen();
        s.RundenAbschliessen();
        return s;
    }

    // ── Abfragen ─────────────────────────────────────────────────────────────

    public Startphase Phase { get; private set; }

    /// <summary>Die laufende Runde (ab 1); nach dem Würfeln die letzte.</summary>
    public int Runde { get; private set; } = 1;

    /// <summary>So viele Runden sind abgeschlossen (<see cref="Wuerfe"/> zeigt sie).</summary>
    public int FertigeRunden => Phase == Startphase.Wuerfeln ? Runde - 1 : _wuerfe.Select(x => x.Runde).DefaultIfEmpty(0).Max();

    /// <summary>Alle Häuser in Kontoreihenfolge.</summary>
    public IReadOnlyList<Konto> Haeuser => _teilnehmer.Select(t => t.Konto).ToList();

    /// <summary>Führt ein Mensch dieses Haus?</summary>
    public bool IstMensch(Konto haus) => Teilnehmer(haus) is { IstMensch: true };

    /// <summary>Ist dieses Haus in der laufenden Runde dabei und hat noch nicht geworfen?</summary>
    public bool MussWerfen(Konto haus) => Phase == Startphase.Wuerfeln && WuerfeltMit(haus) && EigenerWurf(haus, Runde) is null;

    /// <summary>Nur für die Würfelbühne: was der nächste gültige Wurf dieses Hauses zeigt. Null, wenn es nicht werfen muss.</summary>
    public Augen? VorgemerkteAugen(Konto haus) => MussWerfen(haus) ? AugenFuer(haus, Runde) : null;

    /// <summary>Der Wurf dieses Hauses in dieser Runde, gleich nachdem es geworfen hat – nur dem eigenen Spieler zeigen. Null: kein Wurf.</summary>
    public Startwurf? EigenerWurf(Konto haus, int runde) => _wuerfe.FirstOrDefault(x => x.Haus == haus && x.Runde == runde);

    /// <summary>Alle Würfe einer Runde, der beste zuerst (gleiche in Kontoreihenfolge) – leer, bis die Runde abgeschlossen ist.</summary>
    public IReadOnlyList<Startwurf> Wuerfe(int runde) => runde > FertigeRunden ? Array.Empty<Startwurf>()
        : _wuerfe.Where(x => x.Runde == runde).OrderBy(x => Startwertung.Rang(x.Augen)).ThenBy(x => Nummer(x.Haus)).ToList();

    /// <summary>Wer in welcher Reihenfolge setzt – leer, bis alle Gleichstände gelöst sind.</summary>
    public IReadOnlyList<Konto> Reihenfolge => Phase == Startphase.Wuerfeln ? Array.Empty<Konto>() : _gruppen.SelectMany(g => g).Concat(_verfallen).ToList();

    /// <summary>Wer gerade setzt (null: es wird noch gewürfelt, oder alle stehen).</summary>
    public Konto? AmZug => Phase == Startphase.Setzen ? Reihenfolge.FirstOrDefault(k => _w.Bauen.StartwahlOffen(k)) : null;

    /// <summary>Setzt das Haus am Zug mit <see cref="RivalSetzen"/> (ein Rivale oder ein Haus, dessen Platz gelost wird)? Falsch auch, wenn niemand am Zug ist.</summary>
    public bool WirdGesetzt => AmZug is { } k && (!IstMensch(k) || IstVerfallen(k));

    /// <summary>Wird der Platz dieses Hauses gelost, weil sein Spieler zu lang gewartet hat (<see cref="StartplatzVerfallen"/>)?</summary>
    public bool IstVerfallen(Konto haus) => _verfallen.Contains(haus);

    /// <summary>Die gesetzten Gebäude in der Reihenfolge des Setzens.</summary>
    public IReadOnlyList<Startsetzung> Setzungen => _setzungen;

    /// <summary>Das zuletzt gesetzte Gebäude (null: noch keins).</summary>
    public Startsetzung? LetzteSetzung => _setzungen.Count == 0 ? null : _setzungen[^1];

    private Startteilnehmer? Teilnehmer(Konto haus) => _teilnehmer.FirstOrDefault(t => t.Konto == haus);
    private int Nummer(Konto haus) => _teilnehmer.FindIndex(t => t.Konto == haus);
    private int Kontonummer(Konto haus)
    {
        for (var i = 0; i < _w.Konten.Count; i++) if (_w.Konten[i] == haus) return i;
        return -1;
    }

    // ── Würfeln ──────────────────────────────────────────────────────────────

    private bool WuerfeltMit(Konto haus) => _gruppen.Any(g => g.Count > 1 && g.Contains(haus));

    private Augen AugenFuer(Konto haus, int runde) => Wuerfeln(_startwert, Kontonummer(haus), runde);

    /// <summary>Der Wurf des Hauses mit dieser Kontonummer in dieser Runde: 36 gleich wahrscheinliche Augenpaare, unabhängig von allem anderen.</summary>
    internal static Augen Wuerfeln(int startwert, int konto, int runde)
    {
        var los = new Zufallsquelle(Zugwuerfel.Mischen(startwert, WurfSchluessel + runde, konto));
        var erster = los.Next(6) + 1;
        return new Augen(erster, los.Next(6) + 1);
    }

    private Befehlsergebnis Werfen(Konto haus)
    {
        if (Phase != Startphase.Wuerfeln) return Befehlsergebnis.Abgelehnt("Die Reihenfolge steht schon fest.");
        if (!WuerfeltMit(haus)) return Befehlsergebnis.Abgelehnt($"{haus.Inhaber} würfelt in dieser Runde nicht mit.");
        if (!MussWerfen(haus)) return Befehlsergebnis.Abgelehnt($"{haus.Inhaber} hat in dieser Runde schon geworfen.");
        var wurf = new Startwurf(haus, Runde, AugenFuer(haus, Runde));
        _wuerfe.Add(wurf);
        RundenAbschliessen();
        return Befehlsergebnis.Ok($"{haus.Inhaber} wirft {wurf.Augen}.");
    }

    /// <summary>Schließt die Runde, sobald kein Mensch mehr werfen muss – und gleich die nächsten, solange nur Rivalen darin würfeln.</summary>
    private void RundenAbschliessen()
    {
        while (Phase == Startphase.Wuerfeln)
        {
            if (_gruppen.All(g => g.Count == 1)) // niemand teilt sich mehr einen Platz (auch: nur ein Haus)
            {
                if (_wuerfe.Count > 0) Runde = _wuerfe.Max(x => x.Runde);
                Phase = Startphase.Setzen;
                return;
            }
            if (_teilnehmer.Any(t => t.IstMensch && MussWerfen(t.Konto))) return;
            foreach (var t in _teilnehmer.Where(t => MussWerfen(t.Konto)).ToList())
                _wuerfe.Add(new Startwurf(t.Konto, Runde, AugenFuer(t.Konto, Runde)));
            _gruppen = _gruppen.SelectMany(g => g.Count == 1 ? new[] { g }.AsEnumerable()
                : g.GroupBy(k => Startwertung.Rang(EigenerWurf(k, Runde)!.Augen)).OrderBy(x => x.Key).Select(x => x.ToList())).ToList();
            Runde++;
        }
    }

    /// <summary>Nur für Tests: Die ersten <paramref name="anzahl"/> Rivalen führt ein Mensch (der Partieaufbau kennt nur einen).</summary>
    internal void ZuMenschen(int anzahl)
    {
        for (var i = 0; i < _teilnehmer.Count && anzahl > 0; i++)
            if (!_teilnehmer[i].IstMensch) (_teilnehmer[i], anzahl) = (_teilnehmer[i] with { Profil = null, Staerke = null }, anzahl - 1);
    }

    // ── Setzen ───────────────────────────────────────────────────────────────

    /// <summary>Warum dieses Haus jetzt keinen Startplatz setzen darf – oder null.</summary>
    internal string? SetzenVerboten(Konto haus)
    {
        if (Phase == Startphase.Wuerfeln) return "Erst würfeln alle Häuser um die Reihenfolge.";
        if (AmZug is { } dran && dran != haus) return $"{haus.Inhaber} ist noch nicht an der Reihe – jetzt setzt {dran.Inhaber}.";
        return IstVerfallen(haus) && !_setztGerade ? $"Der Platz von {haus.Inhaber} wird ausgelost." : null;
    }

    /// <summary>Ein Startgebäude steht (aus <see cref="Bauwesen"/>).</summary>
    internal void Gesetzt(Konto haus, Grundstueck grundstueck)
    {
        _setzungen.Add(new Startsetzung(haus, grundstueck));
        _w.EinwohnerZaehlen(); // die Nachfrage folgt den Häusern sofort, wie nach dem Laden – die KI rechnet gleich damit
        if (_w.Bauen.StartwahlOffen(haus) || AmZug is not null) return;
        // Alle stehen: Erst jetzt führt die KI ihre Häuser (in Kontoreihenfolge).
        Phase = Startphase.Fertig;
        _w.Bauen.StartreserveAufheben();
        foreach (var t in _teilnehmer)
            if (t.Profil is { } profil) _w.KiAnmelden(t.Konto, profil);
        _w.EinwohnerZaehlen();
    }

    /// <summary>Wie die Werkstatt dieses Hauses heißt (null: nach der Straße).</summary>
    internal string? Werkstattname(Konto haus) => Teilnehmer(haus)?.Werkstattname;

    /// <summary>Die Werkstatt eines Rivalen steht: Startprodukt und die Betriebe, die er dazubekommt.</summary>
    internal void WerkstattAusstatten(Betrieb werkstatt)
    {
        KarrenwegeVorrechnen(werkstatt);
        if (Teilnehmer(werkstatt.Konto) is not { } t) return;
        if (t.Produkt is { } produkt) werkstatt.Produkt = produkt;
        foreach (var z in t.Zugaben ?? Array.Empty<Startzugabe>())
        {
            var b = _w.BetriebEroeffnen(z.Name, z.Art, t.Konto);
            if (z.Produkt is { } p) b.Produkt = p;
            _w.Einstellen(b, z.Kraft, z.Anzahl);
            _w.ErworbenMelden(b);
        }
    }

    private Befehlsergebnis Setzen()
    {
        if (AmZug is not { } haus) return Befehlsergebnis.Abgelehnt("Erst würfeln alle Häuser um die Reihenfolge.");
        if (!WirdGesetzt) return Befehlsergebnis.Abgelehnt($"{haus.Inhaber} wählt seinen Platz selbst.");
        _setztGerade = true;
        try
        {
            var wahl = _w.Bauen.StartwahlVon(haus)!;
            var los = new Zufallsquelle(Zugwuerfel.Mischen(_startwert, PlatzSchluessel + (wahl.WohnhausOffen ? 0 : 1), Kontonummer(haus)));
            var zug = Stadtmitte(Teilnehmer(haus)!);
            // erst im Stadtinneren; nur wenn dort nichts mehr frei ist, vor der Mauer (Nutzer 23.12.2026)
            var ort = Waehlen(_w.Bauen.Startvorrat(wahl.Vorlage, nurInnen: true)) ?? Waehlen(_w.Bauen.Startvorrat(wahl.Vorlage, nurInnen: false));
            return ort is null ? Befehlsergebnis.Abgelehnt($"Für {haus.Inhaber} ist kein Platz mehr frei.") : _w.Bauen.Bauen(haus, ort, _w.Uhr);

            BauBefehl? Waehlen(IReadOnlyList<BauBefehl> orte)
            {
                var rest = orte.ToList();
                var gewichte = zug > 1 && rest.Select(o => MinutenZurStadtmitte(o, wahl.Werkstatt)).ToList() is var minuten && !minuten.Contains(null)
                    ? Gewichte(minuten.ConvertAll(m => m!.Value), zug) : null; // null: jede gleich wahrscheinlich, wie beim Startortlos
                while (rest.Count > 0)
                {
                    var i = gewichte is null ? los.Next(rest.Count) : Ziehen(los, gewichte);
                    if (_w.Bauen.BauVerboten(haus, rest[i]) is null) return rest[i];
                    rest.RemoveAt(i);
                    gewichte?.RemoveAt(i);
                }
                return null;
            }
        }
        finally { _setztGerade = false; }
    }

    // ── Näher zur Stadtmitte ─────────────────────────────────────────────────

    /// <summary>Wie stark es dieses Haus zur Stadtmitte zieht (<see cref="KiStaerkeDaten.StadtmitteNormal"/>; 1: gar nicht, so auch jeder Mensch).</summary>
    private double Stadtmitte(Startteilnehmer t) => _w.Daten.KiStaerke?.Stadtmitte(t.Staerke) ?? 1;

    /// <summary>Der Weg von dieser Stelle zum nächsten Marktplatz, so lange wie der Startkarren der Werkstatt dafür braucht.</summary>
    private int? MinutenZurStadtmitte(BauBefehl ort, Betriebsart werkstatt) => _w.MinutenZurStadtmitte(_w.Bauen.Flaeche(ort), _w.Daten.Art(werkstatt).Startkarren);

    /// <summary>
    /// Was die Stellen im Los wiegen: halb so langer Weg = <paramref name="zug"/>-mal so viel. Es zählt das Verhältnis der Wege, denn von 300 auf 150
    /// Minuten bringt etwa so viel Vermögen wie von 150 auf 75 (docs/WIRTSCHAFTSMODELL.md, „Startplatz je nach Stärke“). Die nächste Stelle wiegt 10.000,
    /// jede mindestens 1 und behält so eine Chance. Ganze Zahlen, damit das Los auf jedem Rechner gleich fällt.
    /// </summary>
    internal static List<int> Gewichte(IReadOnlyList<int> minuten, double zug)
    {
        var hoch = DetMathe.Log(zug) / DetMathe.Log(2);
        double naechste = minuten.DefaultIfEmpty(1).Min();
        return minuten.Select(m => Math.Max(1, (int)Math.Round(10_000 * DetMathe.Pow(naechste / m, hoch), MidpointRounding.AwayFromZero))).ToList();
    }

    /// <summary>Zieht eine Stelle nach ihrem Gewicht (ein Wurf).</summary>
    internal static int Ziehen(Zufallsquelle los, List<int> gewichte)
    {
        var rest = los.Next(gewichte.Sum());
        var i = 0;
        while (rest >= gewichte[i]) rest -= gewichte[i++];
        return i;
    }

    /// <summary>
    /// Rechnet vorweg, was sonst mitten im Setzen das Bild anhielte (Partieaufbau und Laden laufen hinter dem Ladebildschirm): das Wegenetz der Stadt,
    /// die Karrenwege schon gesetzter Werkstätten und, wenn es einen Rivalen zur Stadtmitte zieht, die Wege aller Startstellen. Ändert kein Ergebnis.
    /// </summary>
    private void WegeVorrechnen()
    {
        if (_w.Karrennetz is null) return;
        foreach (var b in _w.Betriebe) KarrenwegeVorrechnen(b);
        if (_teilnehmer.FirstOrDefault(t => Stadtmitte(t) > 1) is not { } rivale) return;
        foreach (var vorlage in new BauBefehl[] { new WohnhausBauen(rivale.Konto.WohnhausStufe, 0, 0, 0), new WerkstattBauen(rivale.Werkstatt, 0, 0, 0) })
            foreach (var ort in _w.Bauen.Startvorrat(vorlage, nurInnen: true)) MinutenZurStadtmitte(ort, rivale.Werkstatt);
    }

    /// <summary>Die Wege der Karren zu Markt und Hafen, gleich beim Setzen gesucht – sonst suchte sie die KI nach dem letzten Zug für alle Häuser auf einmal.</summary>
    private void KarrenwegeVorrechnen(Betrieb betrieb)
    {
        _w.Fahrten(betrieb);
        _w.FahrtenZumHafen(betrieb);
    }

    private Befehlsergebnis Verfallen(string name)
    {
        if (_teilnehmer.FirstOrDefault(t => t.Konto.Inhaber == name) is not { IstMensch: true, Konto: var haus })
            return Befehlsergebnis.Abgelehnt($"„{name}“ ist kein Haus eines Spielers.");
        if (IstVerfallen(haus)) return Befehlsergebnis.Abgelehnt($"Der Platz von {name} wird schon ausgelost.");
        if (!(MussWerfen(haus) || AmZug == haus)) return Befehlsergebnis.Abgelehnt($"Auf {name} wartet gerade niemand.");
        foreach (var g in _gruppen) g.Remove(haus);
        _gruppen.RemoveAll(g => g.Count == 0);
        _verfallen.Add(haus);
        RundenAbschliessen();
        return Befehlsergebnis.Ok($"{name} kommt ans Ende, sein Platz wird ausgelost.");
    }

    // ── Befehle ──────────────────────────────────────────────────────────────

    internal static Befehlsergebnis Ausfuehren(Startreihenfolge? s, Konto absender, Startbefehl befehl)
    {
        // Sind alle fertig, gilt dieselbe Antwort wie ohne Reihenfolge: Nach dem Laden gibt es sie nicht mehr.
        if (s is null or { Phase: Startphase.Fertig }) return Befehlsergebnis.Abgelehnt("Um die Startplätze wird jetzt nicht gewürfelt.");
        if (!s.IstMensch(absender)) return Befehlsergebnis.Abgelehnt("Das bestimmen nur die Spieler.");
        return befehl switch
        {
            StartWerfen => s.Werfen(absender),
            RivalSetzen => s.Setzen(),
            StartplatzVerfallen v => s.Verfallen(v.Haus),
            _ => Befehlsergebnis.Abgelehnt("Unbekannter Befehl."),
        };
    }

    // ── Spielstand ───────────────────────────────────────────────────────────

    /// <summary>Null, sobald alle stehen – danach ist der Spielstand derselbe wie ohne Würfeln.</summary>
    internal StartreihenfolgeStand? Sichern(Func<Konto, int> nummer) => Phase == Startphase.Fertig ? null : new StartreihenfolgeStand
    {
        Startwert = _startwert,
        Phase = Phase,
        Runde = Runde,
        Teilnehmer = _teilnehmer.Select(t => new StartteilnehmerStand
        {
            Konto = nummer(t.Konto), Werkstatt = t.Werkstatt, Profil = t.Profil, Werkstattname = t.Werkstattname, Produkt = t.Produkt, Zugaben = t.Zugaben?.ToList(), Staerke = t.Staerke,
        }).ToList(),
        Gruppen = _gruppen.Select(g => g.Select(nummer).ToList()).ToList(),
        Verfallen = _verfallen.Select(nummer).ToList(),
        Wuerfe = _wuerfe.Select(x => new StartwurfStand { Konto = nummer(x.Haus), Runde = x.Runde, Hoch = x.Augen.Hoch, Tief = x.Augen.Tief }).ToList(),
        Setzungen = _setzungen.Select(x => new StartsetzungStand { Konto = nummer(x.Haus), Grundstueck = x.Grundstueck.Nummer }).ToList(),
        Reserve = _w.Bauen.StartreserveSichern(nummer),
    };

    /// <summary>Nach dem Laden von Konten und Grundstücken.</summary>
    internal static Startreihenfolge? Wiederherstellen(Stadtwirtschaft w, StartreihenfolgeStand? s)
    {
        if (s is null) return null;
        var konten = w.Konten;
        var r = new Startreihenfolge(w, s.Startwert, s.Teilnehmer.Select(t => new Startteilnehmer(konten[t.Konto], t.Werkstatt, t.Profil, t.Werkstattname, t.Produkt, t.Zugaben, t.Staerke)))
        {
            Phase = s.Phase,
            Runde = s.Runde,
            _gruppen = s.Gruppen.Select(g => g.Select(i => konten[i]).ToList()).ToList(),
        };
        r._verfallen.AddRange(s.Verfallen.Select(i => konten[i]));
        r._wuerfe.AddRange(s.Wuerfe.Select(x => new Startwurf(konten[x.Konto], x.Runde, new Augen(x.Hoch, x.Tief))));
        r._setzungen.AddRange(s.Setzungen.Select(x => new Startsetzung(konten[x.Konto], w.Bauen.Grundstuecke.Single(g => g.Nummer == x.Grundstueck))));
        w.Bauen.StartreserveWiederherstellen(s.Reserve, konten);
        r.WegeVorrechnen();
        return r;
    }
}
