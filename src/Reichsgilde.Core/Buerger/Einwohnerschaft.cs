using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Glaube;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde.Core.Buerger;

/// <summary>
/// Die Bürger-KI: alle Einwohner der Stadt, die keinem Haus angehören.
///
/// Wer dazugehört:
///   • gewöhnliche Einwohner – <see cref="BuergerDaten.JeHaus"/> je Haus, festgelegt beim Spielstart; stirbt einer, zieht ein neuer zu,
///   • die Ratsherren des Stadtrats (Wahl, Gunst und Ämter regelt weiter der Rat),
///   • die ledigen Heiratskandidaten (Heirat und Weggang regelt weiter das Familienbuch – hier wird nur abgeglichen).
///
/// Tagesablauf (Vorbild Utility-KI): Jede volle Stunde wachsen die Bedürfnisse jedes Einwohners. Dann bewertet er jede
/// mögliche Handlung danach, wie viel Dringlichkeit sie stillt (gewichtet nach seinem Volk), und wählt die nützlichste.
/// Ein leichtes Rauschen aus dem eigenen Zufallsgenerator und ein Bonus fürs Weitermachen machen das Verhalten lebendig,
/// aber nicht sprunghaft. Am Jahresende (= Ende des Spieltags) schlafen alle aus: Die Bedürfnisse beginnen neu.
///
/// Schritt 1: Die Einwohner haben noch KEINE Wirkung auf Markt, Schänke, Kirche oder Diebe. Sie lesen den Kern nur
/// (Schänken, Kirchen, Kandidaten, Ratsherren) und würfeln ausschließlich mit ihrem eigenen Generator –
/// deshalb bleiben alle Messungen gleich.
/// </summary>
public sealed partial class Einwohnerschaft
{
    private readonly Stadtwirtschaft _w;
    private readonly BuergerDaten? _d;
    private Zufallsquelle _zufall;
    /// <summary>Eigener Generator der Einwohner, die nicht für die Wirtschaft zählen (Bürgerdichte) – so bleibt der Lauf von <see cref="_zufall"/> wie ohne sie.</summary>
    private Zufallsquelle _zufallExtra;
    /// <summary>Der Generator für den Einwohner, der gerade würfelt (<see cref="Wuerfel"/>); außerhalb solcher Stellen immer <see cref="_zufall"/>.</summary>
    private Zufallsquelle _z;
    private readonly List<Einwohner> _einwohner = new();
    private readonly List<Stadthaus> _haeuser = new();
    private bool _gegruendet;
    private int _naechsteNummer = 1;
    private int _verstorben;
    private int _zugezogen;
    private readonly double[] _einkehrErwartet = new double[24]; // gleitender Mittelwert der Einkehrenden je Uhrzeit (Kopplung)
    private double _messeErwartet; // gleitender Mittelwert der Betenden bis zur Messe (Kopplung)
    private int _betendeHeute;     // Einwohner-Stunden in Kirchen seit Tagesbeginn
    private readonly int[] _einkaeufe = new int[Spielzeit.StundenProTag]; // Einkaufende je Stunde, die letzten 19 Stunden (Ring)
    private int _einkaufFach;      // nächstes Fach im Ring
    private double _einkaufErwartet; // gleitender Mittelwert der Einkaufsstunden eines ganzen Tages
    private double _einkaufErwartetImMarkt; // das Übliche, mit dem MarktSetzen zuletzt rechnete (bis zur nächsten vollen Stunde gilt es am Markt)
    private readonly int[] _einkehrTage = new int[24]; // wie oft das Übliche schon gelernt wurde (siehe Lernen)
    private int _messeTage;
    private readonly double[] _passantenErwartet = new double[24]; // üblich Passanten je Uhrzeit (Taschendiebe)
    private readonly int[] _passantenTage = new int[24];
    private int _einkaufTage;
    private readonly Dictionary<string, double>[] _korb = Enumerable.Range(0, Spielzeit.StundenProTag)
        .Select(_ => new Dictionary<string, double>(StringComparer.Ordinal)).ToArray(); // Warenkorb je Stunde (Ring, wie _einkaeufe)
    private Dictionary<string, (string Korb, double Wert)>? _warenImKorb;  // Ware → Gruppe|Preisklasse und Gewicht (Nachfrage × Grundpreis)
    private readonly Dictionary<(Volk, string), Dictionary<string, double>> _neigungJe = new();
    private readonly Dictionary<string, double> _warenkorbfaktor = new(StringComparer.Ordinal);

    public Einwohnerschaft(Stadtwirtschaft w, BuergerDaten? daten, int zufallsstartwert)
    {
        _w = w;
        _d = daten;
        _zufall = new Zufallsquelle(unchecked(zufallsstartwert * 71 + 53));
        _zufallExtra = new Zufallsquelle(unchecked(zufallsstartwert * 97 + 31));
        _z = _zufall;
        Torwache = new Torwache(w, this, zufallsstartwert);
        Hafenarbeit = new Hafenarbeit(w, this);
        ZeilenAnmelden(); // Häuserzeilen PR 3: Umzug, wenn ein Einwohnerhaus weicht (Einwohnerschaft.Zeilen.cs)
    }

    /// <summary>Die Tagelöhner, die am Zierschiff die Ladung tragen – nur Ort und Weg, ohne Gewicht für die Wirtschaft (<see cref="Buerger.Hafenarbeit"/>).</summary>
    public Hafenarbeit Hafenarbeit { get; }

    /// <summary>Die Torwächter der Stadt – nicht in <see cref="Einwohner"/>, ohne Gewicht für die Wirtschaft (<see cref="Buerger.Torwache"/>).</summary>
    public Torwache Torwache { get; }

    public bool IstAktiv => _d is not null;
    public BuergerDaten Daten => _d ?? throw new InvalidOperationException("Es gibt keine Einwohner (buerger fehlt in den Daten).");

    // ═════════════════════════════════════════════════════════════════════════
    //  Auskunft (für Darstellung, Oberfläche und Tests)
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Alle Einwohner (gewöhnliche zuerst, dann Ratsherren, dann Kandidaten). Leer, bis die Partie das erste Mal tickt.</summary>
    public IReadOnlyList<Einwohner> Einwohner => _einwohner;

    /// <summary>Die aktuelle Spielminute (<see cref="Spielzeit.VergangeneMinuten"/>) – nach ihr richten sich Wege und Aufenthalte.</summary>
    private long Jetzt => _w.Uhr.VergangeneMinuten;

    /// <summary>Wer sich gerade an diesem Ort aufhält (wer unterwegs ist, zählt nirgends).</summary>
    public IEnumerable<Einwohner> Am(Stadtort ort) => _einwohner.Where(e => e.Wo(Jetzt)?.Ort == ort);

    /// <summary>Wer gerade in dieser Schänke oder Kirche ist (Name des Betriebs).</summary>
    public IEnumerable<Einwohner> Im(string betrieb) => _einwohner.Where(e => e.Wo(Jetzt)?.Betrieb == betrieb);

    /// <summary>Wer gerade in diesem Haus ist (Bewohner, Gesinde im Dienst).</summary>
    public IEnumerable<Einwohner> ImHaus(int haus) => _einwohner.Where(e => e.Wo(Jetzt) is { Ort: Stadtort.Heim } a && a.Haus == haus);

    /// <summary>Wer gerade unterwegs ist – für die Passanten in den Gassen und auf der Landstraße.</summary>
    public IEnumerable<Einwohner> Unterwegs => _einwohner.Where(e => e.IstUnterwegs(Jetzt));

    /// <summary>Alle Häuser, in denen Einwohner wohnen (einfache Wohnhäuser, Bürgerhäuser, Ratsherrenhäuser).</summary>
    public IReadOnlyList<Stadthaus> Wohnhaeuser => _haeuser;

    /// <summary>Wer in diesem Haus wohnt.</summary>
    public IEnumerable<Einwohner> Bewohner(int haus) => _einwohner.Where(e => e.Wohnhaus == haus);

    /// <summary>Der Einwohner mit dieser Nummer – auch ein Torwächter (die stehen nicht in <see cref="Einwohner"/>).</summary>
    public Einwohner? Nummer(int nummer) => _einwohner.FirstOrDefault(e => e.Nummer == nummer) ?? Torwache.Nummer(nummer)?.Person;

    /// <summary>Durchschnittliche Stimmung der Stadt (100 = alle zufrieden).</summary>
    public double Stimmung => _einwohner.Count == 0 ? 100 : _einwohner.Average(e => e.Stimmung);

    /// <summary>Gewöhnliche Einwohner, die im letzten Jahr gestorben bzw. zugezogen sind.</summary>
    public int VerstorbenImVorjahr => _verstorben;
    public int ZugezogenImVorjahr => _zugezogen;

    /// <summary>Bezeichnung der Rolle für diesen Einwohner, z. B. „Magd" statt „Knecht" für eine Frau.</summary>
    public string RollenName(Einwohner e) =>
        e.Geschlecht == Geschlecht.Frau && Daten.Rollen.TryGetValue(e.Rolle, out var r) && r.Frau.Length > 0 ? r.Frau : e.Rolle;

    // ═════════════════════════════════════════════════════════════════════════
    //  Ablauf
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Jede Spielminute (aus <see cref="Stadtwirtschaft"/>): Beim ersten Mal ziehen die Einwohner ein,
    /// danach planen alle zu jeder vollen Stunde, was sie in dieser Stunde tun.
    /// </summary>
    internal void Minute(Spielzeit zeit)
    {
        if (!IstAktiv) return;
        if (!_gegruendet)
        {
            if (_w.Konten.Count == 0) return; // ohne Häuser (z. B. Tests) wartet die Stadt noch
            Gruenden(zeit.Jahr);
            Planen(zeit);
            Torwache.Gruenden(zeit.Jahr); // nach allen Einwohnern, mit eigenem Generator
            return;
        }
        if (zeit.MinuteImTag % 60 == 0)
            Planen(zeit);
        Torwache.Minute();
    }

    /// <summary>Jahresende = Ende des Spieltags: Gewöhnliche Einwohner altern und sterben; neue ziehen zu; alle schlafen aus.</summary>
    internal void Jahresende(int neuesJahr)
    {
        if (!IstAktiv || !_gegruendet) return;
        _verstorben = 0;
        _zugezogen = 0;
        if (_w.Familien.IstAktiv)
            for (var i = 0; i < _einwohner.Count; i++)
            {
                var e = _einwohner[i];
                if (e.Herkunft != Herkunft.Stadt) continue; // Ratsherren und Kandidaten leben nach den Regeln von Rat und Familienbuch
                _z = Wuerfel(e);
                if (_z.NextDouble() >= _w.Familien.Sterberisiko(e.Volk, e.Alter(neuesJahr - 1))) continue;
                var neu = NeuerStadtbewohner(neuesJahr, zuzug: true, zaehlt: e.ZaehltFuerWirtschaft); // an derselben Stelle – die Reihenfolge bleibt
                neu.Wohnhaus = e.Wohnhaus; // der Zuzügler bezieht die Kammer des Verstorbenen und zählt wie er
                _einwohner[i] = neu;
                _verstorben++;
                _zugezogen++;
            }
        _z = _zufall;
        // Das Übliche am Markt: Einkaufsstunden des ganzen Tages (der Ring umfasst genau die 19 Stunden).
        if (Daten.Kopplung.Markt > 0)
        {
            var tag = (double)_einkaeufe.Sum();
            Lernen(ref _einkaufErwartet, ref _einkaufTage, tag);
        }
        foreach (var e in _einwohner)
        {
            _z = Wuerfel(e);
            Ausschlafen(e);
        }
        _z = _zufall;
        _betendeHeute = 0;
        Torwache.Jahresende(neuesJahr);
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Kopplung an die Schänke
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Ein Betrieb heißt seit dem Ausbau anders: Die Einträge nach Namen ziehen mit.</summary>
    internal void BetriebUmbenannt(string alt, string neu)
    {
        foreach (var e in _einwohner)
        {
            if (e.Betrieb == alt) e.Betrieb = neu;
            if (e.Weg is { } w && (w.Von.Betrieb == alt || w.Nach.Betrieb == alt)) e.Weg = w with { Von = Umbenannt(w.Von), Nach = Umbenannt(w.Nach) };
            if (e.Stammschaenke == alt) e.Stammschaenke = neu;
            if (e.Stammkirche == alt) e.Stammkirche = neu;
        }

        Aufenthalt Umbenannt(Aufenthalt a) => a.Betrieb == alt ? a with { Betrieb = neu } : a;
    }

    /// <summary>Wer in der Stunde, die gerade endet, in dieser Schänke saß (die Planung der nächsten Stunde folgt erst danach).</summary>
    public int Einkehrende(Betrieb schaenke) => _einwohner.Count(e => e.ZaehltFuerWirtschaft && e.Ort == Stadtort.Schaenke && e.Betrieb == schaenke.Name);

    /// <summary>Wie viele Einwohner zu dieser Uhrzeit üblicherweise in den Schänken sitzen (gleitender Mittelwert; 0 = noch keine Erfahrung).</summary>
    public double EinkehrErwartet(int stunde) => _einkehrErwartet[stunde];

    /// <summary>
    /// Gäste je Schänke für die Stunde, die gerade endet (aus <see cref="Gastwirtschaft"/>).
    /// Bisher: gaeste × Anziehung ÷ Summe. Mit Kopplung k wird gemischt mit der Rechnung nach den Einwohnern:
    ///   • Menge: gaeste × Faktor, Faktor = Einkehrende jetzt ÷ üblich zu dieser Uhrzeit (begrenzt auf 1 ± spanne).
    ///     Im Mittel bleibt es bei den Gästen der Daten – an vollen Abenden kommen mehr, an leeren weniger.
    ///   • Verteilung: nach den Einwohnern, die in der jeweiligen Schänke sitzen (sie wählen ihre Schänke nach der Anziehung).
    /// Ohne Kopplung oder ohne Einwohner gilt die bisherige Rechnung unverändert.
    /// </summary>
    internal Dictionary<Betrieb, double> Gaesteanteile(IReadOnlyList<Betrieb> schaenken, double gaeste, Func<Betrieb, double> anziehung, int stunde)
    {
        var summe = schaenken.Sum(anziehung);
        var alt = schaenken.ToDictionary(b => b, b => gaeste * anziehung(b) / summe);
        var k = IstAktiv && _gegruendet ? Daten.Kopplung.Schaenke : 0;
        if (k <= 0) return alt;

        var kd = Daten.Kopplung;
        var drin = schaenken.ToDictionary(b => b, Einkehrende);
        var alle = (double)drin.Values.Sum();
        var erwartet = _einkehrErwartet[stunde];
        var faktor = erwartet > 0 ? Math.Clamp(alle / erwartet, 1 - kd.Spanne, 1 + kd.Spanne) : 1;
        Lernen(ref _einkehrErwartet[stunde], ref _einkehrTage[stunde], alle);

        var ergebnis = new Dictionary<Betrieb, double>();
        foreach (var b in schaenken)
        {
            var anteil = alle > 0 ? drin[b] / alle : anziehung(b) / summe;
            ergebnis[b] = (1 - k) * alt[b] + k * gaeste * faktor * anteil;
        }
        return ergebnis;
    }

    /// <summary>
    /// Verteilt alle, die in dieser Stunde einkehren, nach der Anziehung auf die Schänken – als feste Quote
    /// (Verfahren der größten Reste, wie bei Sitzverteilungen). So bekommt ein Wirtshaus mit anderthalbfacher Anziehung
    /// genau anderthalbmal so viele Einwohner wie eine Schänke, ohne Würfelglück. Wer schon in einer Schänke sitzt
    /// oder heute schon eine hatte, bleibt dort, solange in ihr Platz ist.
    /// </summary>
    private List<Einwohner> SchaenkenVerteilen(List<Betrieb> schaenken)
    {
        var g = _w.Gastwirtschaft;
        var mitPlaetzen = g.IstAktiv && schaenken.Any(b => g.Sitzplaetze(b) is not null);
        // Erst die, die für die Wirtschaft zählen – mit den Plätzen nach ihrer Zahl, genau wie vor der Bürgerdichte –, dann die übrigen
        // in die restlichen Plätze. So verteilen sich die Zählenden wieder als feste Quote nach der Anziehung.
        var zaehlend = _einwohner.Count(e => e.ZaehltFuerWirtschaft);
        var ohnePlatz = Quote(_einwohner.Where(e => e.ZaehltFuerWirtschaft && e.Handlung == Handlung.Einkehren).ToList(), schaenken, g.Anziehung,
                     Stadtort.Schaenke, e => e.Stammschaenke, (e, n) => e.Stammschaenke = n,
                     mitPlaetzen ? b => g.EinwohnerPlaetze(b, zaehlend) ?? int.MaxValue : null,
                     Dringlichkeit);
        var uebrige = _einwohner.Where(e => !e.ZaehltFuerWirtschaft && e.Handlung == Handlung.Einkehren).ToList();
        if (uebrige.Count == 0) return ohnePlatz;
        var belegt = schaenken.ToDictionary(b => b.Name, b => _einwohner.Count(e => e.ZaehltFuerWirtschaft && e.Handlung == Handlung.Einkehren
                                                                              && !ohnePlatz.Contains(e) && e.Stammschaenke == b.Name));
        ohnePlatz.AddRange(Quote(uebrige, schaenken, g.Anziehung, Stadtort.Schaenke, e => e.Stammschaenke, (e, n) => e.Stammschaenke = n,
                     mitPlaetzen ? b => Math.Max(0, (g.EinwohnerPlaetze(b, _einwohner.Count) ?? int.MaxValue) - belegt[b.Name]) : null,
                     Dringlichkeit));
        return ohnePlatz;
    }

    /// <summary>
    /// Wie dringend ein Einwohner einkehren will: die Bedürfnisse, die Einkehren stillt, ungedeckelt und nach dem Volk gewichtet. Anders als
    /// <see cref="Nutzen"/> wächst sie weiter, solange er keinen Platz findet – so kommt, wer eben leer ausging, als Nächster dran.
    /// </summary>
    private double Dringlichkeit(Einwohner e)
    {
        var d = Daten;
        var summe = 0.0;
        foreach (var (b, _) in d.Handlungen[Handlung.Einkehren].Stillt)
            summe += e.Wert(b) * d.Gewicht(e.Volk, b);
        return summe;
    }

    /// <summary>
    /// Wie viele Einwohner in der zuletzt geplanten Stunde einkehren wollten, aber in keiner Schänke Platz fanden (Sitzplätze, Datenversion 67).
    /// Nur zum Ansehen und Messen; nicht im Spielstand (nach dem Laden 0 bis zur nächsten vollen Stunde).
    /// </summary>
    public int OhneSchankplatz { get; private set; }

    /// <summary>
    /// Wer betet, verteilt sich auf die Kirchen seiner Konfession (gibt es keine, auf alle), als Quote nach deren Anziehung
    /// (Stufe, Ansehen, Rhetorik des Predigers). Ohne Kirchen eines Hauses beten alle im Dom.
    /// </summary>
    private void KirchenVerteilen(List<Betrieb> kirchen)
    {
        if (kirchen.Count == 0) return;
        // Wie bei den Schänken: erst die Zählenden (feste Quote wie vor der Bürgerdichte), dann die übrigen
        foreach (var zaehlt in new[] { true, false })
            foreach (var gruppe in _einwohner.Where(e => e.ZaehltFuerWirtschaft == zaehlt && e.Handlung == Handlung.Beten).GroupBy(e => e.Glaube).OrderBy(g => g.Key))
                Quote(gruppe.ToList(), EigeneKirchen(gruppe.Key, kirchen), _w.Kirchenwesen.Anziehung,
                      Stadtort.Kirche, e => e.Stammkirche, (e, n) => e.Stammkirche = n);
    }

    /// <summary>Kirchen dieser Konfession (eine Kirche ohne Familie nimmt jeden auf); gibt es keine, alle Kirchen.</summary>
    private List<Betrieb> EigeneKirchen(Konfession glaube, List<Betrieb> kirchen)
    {
        var eigene = kirchen.Where(k => _w.Glaube.KonfessionVon(k) is not { } kk || kk == glaube).ToList();
        return eigene.Count > 0 ? eigene : kirchen;
    }

    /// <summary>
    /// Verteilt Einwohner als feste Quote nach der Anziehung auf Betriebe (Verfahren der größten Reste, wie bei Sitzverteilungen).
    /// So bekommt ein Betrieb mit anderthalbfacher Anziehung genau anderthalbmal so viele Einwohner – ohne Würfelglück.
    /// Wer schon dort ist oder heute schon dort war (Stamm), bleibt, solange Platz ist.
    /// Mit <paramref name="hoechstens"/> (Sitzplätze der Schänken): Was über die Plätze eines Betriebs hinausgeht, geht an die anziehendsten
    /// mit freien Plätzen; reicht es nirgends, behält, wer gerade dort sitzt, seinen Platz, dann kommen die mit der größten <paramref name="dringlichkeit"/>
    /// (wer eben keinen Platz fand, will in der nächsten Stunde umso mehr), bei Gleichstand die kleinere Nummer. Wer leer ausgeht, steht in der Rückgabe.
    /// </summary>
    private static List<Einwohner> Quote(List<Einwohner> leute, List<Betrieb> ziele, Func<Betrieb, double> anziehung, Stadtort ort,
                              Func<Einwohner, string?> stamm, Action<Einwohner, string> setzen,
                              Func<Betrieb, int>? hoechstens = null, Func<Einwohner, double>? dringlichkeit = null)
    {
        var ohnePlatz = new List<Einwohner>();
        if (ziele.Count == 0 || leute.Count == 0) return ohnePlatz;
        var werte = ziele.Select(anziehung).ToList();
        var summe = werte.Sum();
        if (summe <= 0) werte = ziele.Select(_ => 1.0).ToList();
        summe = werte.Sum();
        var soll = werte.Select(a => leute.Count * a / summe).ToList();
        var plaetze = soll.Select(x => (int)Math.Floor(x)).ToList();
        foreach (var i in Enumerable.Range(0, ziele.Count).OrderByDescending(i => soll[i] - plaetze[i]).ThenBy(i => i)
                     .Take(leute.Count - plaetze.Sum()))
            plaetze[i]++;

        var knapp = false;
        if (hoechstens is not null)
        {
            // Mehr, als Plätze da sind: Die Übrigen gehen in die anziehendsten Betriebe mit freien Plätzen (bei Gleichstand der erste).
            var grenze = ziele.Select(hoechstens).ToList();
            var uebrig = 0;
            for (var i = 0; i < ziele.Count; i++)
                if (plaetze[i] > grenze[i])
                {
                    uebrig += plaetze[i] - grenze[i];
                    plaetze[i] = grenze[i];
                }
            foreach (var i in Enumerable.Range(0, ziele.Count).OrderByDescending(i => werte[i]).ThenBy(i => i))
            {
                var dazu = Math.Min(uebrig, grenze[i] - plaetze[i]);
                plaetze[i] += dazu;
                uebrig -= dazu;
            }
            knapp = uebrig > 0;
        }

        var index = ziele.Select((b, i) => (b.Name, i)).ToDictionary(x => x.Name, x => x.i);
        var offen = new List<Einwohner>();
        // Erst die Stammgäste des Tages (wer schon da ist, zuerst), dann alle übrigen in die freien Plätze.
        // Reichen die Plätze nicht, behält nur, wer gerade dort sitzt, seinen Platz; wer heute schon einmal da war, wartet mit den anderen.
        foreach (var e in leute.OrderBy(e => e.Ort == ort ? 0 : 1).ThenBy(e => e.Nummer))
            if (stamm(e) is { } s && index.TryGetValue(s, out var i) && plaetze[i] > 0 && (!knapp || (e.Ort == ort && e.Betrieb == s))) plaetze[i]--;
            else offen.Add(e);
        // Reichen die Plätze nicht, kommt zuerst, wer am dringendsten will (ohne Knappheit bleibt die Reihenfolge wie bisher).
        if (knapp && dringlichkeit is not null)
            offen = offen.Select(e => (e, d: dringlichkeit(e))).OrderByDescending(x => x.d).ThenBy(x => x.e.Nummer).Select(x => x.e).ToList();
        foreach (var e in offen)
        {
            var i = Enumerable.Range(0, ziele.Count).OrderByDescending(j => plaetze[j]).ThenBy(j => j).First();
            if (plaetze[i] <= 0)
            {
                ohnePlatz.Add(e);
                continue;
            }
            plaetze[i]--;
            setzen(e, ziele[i].Name);
        }
        return ohnePlatz;
    }

    /// <summary>
    /// Das „Übliche“ lernen: Der erste Tag zählt nicht (die Stadt schwingt erst ein), dann der Mittelwert der ersten Tage,
    /// danach ein gleitender Mittelwert mit <see cref="KopplungDaten.Glaettung"/>. So hängt das Übliche nicht an einem
    /// einzelnen, ungewöhnlichen ersten Tag (sonst lagen die Faktoren die ersten zehn Jahre um 10 % zu hoch).
    /// </summary>
    private void Lernen(ref double erwartet, ref int tage, double wert)
    {
        if (tage == 0) { tage = 1; return; }
        var gewicht = Math.Max(Daten.Kopplung.Glaettung, 1.0 / tage);
        erwartet = tage == 1 ? wert : erwartet + gewicht * (wert - erwartet);
        tage++;
    }

    /// <summary>Wer in der Stunde, die gerade endet, in einer Kirche war (auch im Dom).</summary>
    public int Betende => _einwohner.Count(e => e.ZaehltFuerWirtschaft && e.Ort == Stadtort.Kirche);

    /// <summary>Wie viele Gebetsstunden der Einwohner bis zur Messe üblich sind (gleitender Mittelwert; 0 = noch keine Erfahrung).</summary>
    public double MesseErwartet => _messeErwartet;

    /// <summary>
    /// Faktor auf Gläubige und Kollekte der Messe (aus <see cref="Kirche.Kirchenwesen"/>): (1 − k) + k × Gebetsstunden ÷ üblich,
    /// gezählt alle Stunden des Morgens bis zur Messe (eine einzelne Stunde schwankt zu stark),
    /// begrenzt auf 1 ± spanne. Ohne Kopplung oder Einwohner genau 1. Die Verteilung auf die Kirchen bleibt beim Kirchenwesen
    /// (Konfession der Stadt, Anziehung); die Einwohner verteilen sich selbst nach derselben Anziehung.
    /// </summary>
    internal double Messefaktor()
    {
        var k = IstAktiv && _gegruendet ? Daten.Kopplung.Kirche : 0;
        if (k <= 0) return 1;
        var kd = Daten.Kopplung;
        var betende = (double)(_betendeHeute + Betende); // alle Gebetsstunden des Morgens bis zur Messe
        var erwartet = _messeErwartet;
        var faktor = erwartet > 0 ? Math.Clamp(betende / erwartet, 1 - kd.Spanne, 1 + kd.Spanne) : 1;
        Lernen(ref _messeErwartet, ref _messeTage, betende);
        _betendeHeute = 0;
        return 1 - k + k * faktor;
    }

    /// <summary>
    /// Wer in der Stunde, die gerade endet, draußen in der Stadt war – Beute für Taschendiebe: am Markt, in den Gassen
    /// oder in dieser Stunde unterwegs (nicht im Umland). Gezählt wird zur vollen Stunde, bevor die Einwohner neu planen.
    /// </summary>
    public IEnumerable<Einwohner> Passanten
    {
        get
        {
            // Gezählt wird nach dem Ort ohne Tagesplan (wer nur rastet oder Besorgungen macht, zählte vorher nicht): Der Tagesplan
            // ist nur fürs Auge und verschiebt weder die Beute der Diebe noch, wen sie bestehlen.
            if (!_passantAusAltemStand) return _einwohner.Where(e => e.PassantOhnePlan && e.ZaehltFuerWirtschaft);
            // Spielstand von vor dem Tagesplan, bis zur nächsten vollen Stunde: Alle Orte sind noch ohne Tagesplan – die alte Zählung.
            var stundenbeginn = _w.Uhr.VergangeneMinuten - 60;
            return _einwohner.Where(e => e.Ort is Stadtort.Markt or Stadtort.Gasse
                                         || e.Weg is { } w && w.Abmarsch >= stundenbeginn
                                            && w.Von.Ort != Stadtort.Umland && w.Nach.Ort != Stadtort.Umland);
        }
    }

    private bool _passantAusAltemStand; // geladen aus einem Spielstand ohne PassantOhnePlan (bis zur nächsten Planung)

    /// <summary>Wie viele Passanten zu dieser Uhrzeit üblich sind (gleitender Mittelwert; 0 = noch keine Erfahrung).</summary>
    public double PassantenErwartet(int stunde) => _passantenErwartet[stunde];

    /// <summary>
    /// Faktor auf die Beute der Taschendiebe (aus <see cref="Gauner.Diebeswesen"/>, einmal je volle Stunde):
    /// (1 − k) + k × Passanten ÷ üblich zu dieser Uhrzeit, begrenzt auf 1 ± spanne. Ohne Kopplung genau 1.
    /// </summary>
    internal double Diebesfaktor(int stunde)
    {
        var k = IstAktiv && _gegruendet ? Daten.Kopplung.Diebe : 0;
        if (k <= 0) return 1;
        var kd = Daten.Kopplung;
        var passanten = (double)Passanten.Count();
        var erwartet = _passantenErwartet[stunde];
        var faktor = erwartet > 0 ? Math.Clamp(passanten / erwartet, 1 - kd.Spanne, 1 + kd.Spanne) : 1;
        Lernen(ref _passantenErwartet[stunde], ref _passantenTage[stunde], passanten);
        return 1 - k + k * faktor;
    }

    /// <summary>
    /// Ein Taschendieb wird erwischt: Wem hat er in die Tasche gegriffen? Ein Passant dieser Stunde (eigener Zufall der Bürger),
    /// dessen Versorgung dringender wird – er muss nachkaufen. Null ohne Kopplung oder ohne Passanten.
    /// </summary>
    internal Einwohner? Bestohlen()
    {
        if (!IstAktiv || !_gegruendet || Daten.Kopplung.Diebe <= 0) return null;
        var passanten = Passanten.ToList();
        if (passanten.Count == 0) return null;
        var opfer = passanten[_zufall.Next(passanten.Count)];
        opfer.Setzen(Beduerfnis.Versorgung, opfer.Wert(Beduerfnis.Versorgung) + Daten.Kopplung.Bestohlen);
        return opfer;
    }

    /// <summary>Wer in der Stunde, die gerade endet, am Markt einkaufte.</summary>
    public int Einkaufende => _einwohner.Count(e => e.ZaehltFuerWirtschaft && e.Handlung == Handlung.Einkaufen);

    /// <summary>Einkaufsstunden der Einwohner in den letzten 19 Spielstunden (gleitend, wie das Verkaufsfenster des Marktes).</summary>
    public int EinkaeufeImFenster => _einkaeufe.Sum();

    /// <summary>Wie viele Einkaufsstunden an einem Tag üblich sind (gleitender Mittelwert; 0 = noch keine Erfahrung).</summary>
    public double EinkaufErwartet => _einkaufErwartet;

    /// <summary>
    /// Faktor auf die Nachfrage der Fertigwaren: (1 − k) + k × Einkaufsstunden der letzten 19 Stunden ÷ üblich am Tag,
    /// begrenzt auf 1 ± marktSpanne. Ohne Kopplung oder im ersten Tag genau 1.
    /// </summary>
    public double Marktfaktor => MarktfaktorMit(_einkaufErwartet);

    private double MarktfaktorMit(double erwartet)
    {
        var k = IstAktiv && _gegruendet ? Daten.Kopplung.Markt : 0;
        if (k <= 0 || erwartet <= 0) return 1;
        var s = Daten.Kopplung.MarktSpanne;
        return 1 - k + k * Math.Clamp(EinkaeufeImFenster / erwartet, 1 - s, 1 + s);
    }

    /// <summary>Jede volle Stunde: die Einkäufe der Stunde, die gerade endet, in den Ring – und den Markt nachführen.</summary>
    private void EinkaufZaehlen()
    {
        if (Daten.Kopplung.Markt <= 0) return;
        _einkaeufe[_einkaufFach] = Einkaufende;
        var korb = _korb[_einkaufFach];
        korb.Clear();
        if (Daten.Warenkorb is not null)
            foreach (var e in _einwohner.Where(e => e.ZaehltFuerWirtschaft && e.Handlung == Handlung.Einkaufen))
                foreach (var (schluessel, neigung) in Neigungen(e))
                    korb[schluessel] = korb.GetValueOrDefault(schluessel) + neigung;
        _einkaufFach = (_einkaufFach + 1) % _einkaeufe.Length;
        MarktSetzen();
    }

    /// <summary>
    /// Setzt den Faktor auf die Nachfrage aller Waren, die Einwohner kaufen (Typ aus <see cref="KopplungDaten.MarktTypen"/>).
    /// <paramref name="erwartet"/>: das Übliche, mit dem gerechnet wird (sonst das jetzige). Das Jahresende lernt das Übliche neu, gesetzt
    /// wird erst zur nächsten vollen Stunde – das Laden rechnet darum mit dem Üblichen, das gerade am Markt gilt (Gleichheitstest).
    /// </summary>
    private void MarktSetzen(double? erwartet = null)
    {
        if (!IstAktiv || Daten.Kopplung.Markt <= 0) return;
        _einkaufErwartetImMarkt = erwartet ?? _einkaufErwartet;
        var faktor = MarktfaktorMit(_einkaufErwartetImMarkt);
        var typen = Daten.Kopplung.MarktTypen;
        WarenkorbRechnen();
        var k = Daten.Kopplung.Markt;
        foreach (var stand in _w.Markt.Staende)
            if (typen.Contains(stand.Typ))
                stand.NachfrageFaktor = faktor * (1 - k + k * Warenkorbfaktor(stand.Ware));
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Warenkorb je Volk und Rolle
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Faktor des Warenkorbs auf die Nachfrage dieser Ware (1 = wie in den Daten): Wer in den letzten 19 Stunden einkaufte,
    /// verschiebt die Nachfrage zu den Gruppen seines Volkes und den Preisklassen seiner Rolle. Begrenzt auf 1 ± spanne;
    /// über alle Waren (gewichtet mit Nachfrage × Grundpreis) bleibt die Nachfrage in Gulden gleich.
    /// </summary>
    public double Warenkorbfaktor(string ware) => _warenkorbfaktor.GetValueOrDefault(ware, 1);

    /// <summary>Die Warengruppe einer Ware für die Anzeige (z. B. „Schmiedewaren“) – null, wenn sie in keinem Warenkorb liegt.</summary>
    public string? Warengruppe(string ware) =>
        IstAktiv && Daten.Warenkorb is { } wk && WarenImKorb().TryGetValue(ware, out var x) && x.Korb.Split('|')[0] is { Length: > 0 } beruf
            ? wk.Gruppen.GetValueOrDefault(beruf, beruf) : null;

    /// <summary>Die Preisklasse einer Ware im Warenkorb: „guenstig“, „mittel“ oder „teuer“.</summary>
    private string Preisklasse(double grundpreis, WarenkorbDaten wk) =>
        grundpreis < wk.GuenstigBis ? "guenstig" : grundpreis >= wk.TeuerAb ? "teuer" : "mittel";

    /// <summary>Welche Waren im Warenkorb liegen (Typ aus marktTypen), mit Gruppe (Beruf der herstellenden Betriebsart) und Preisklasse.</summary>
    private Dictionary<string, (string Korb, double Wert)> WarenImKorb()
    {
        if (_warenImKorb is not null) return _warenImKorb;
        var wk = Daten.Warenkorb!;
        var beruf = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var art in _w.Daten.Betriebsarten.Values.OrderBy(a => a.Beruf, StringComparer.Ordinal))
            foreach (var ware in art.Produkte)
                beruf.TryAdd(ware, art.Beruf);
        _warenImKorb = _w.Daten.Waren
            .Where(x => Daten.Kopplung.MarktTypen.Contains(x.Value.Typ))
            .ToDictionary(x => x.Key, x => ($"{beruf.GetValueOrDefault(x.Key, "")}|{Preisklasse(x.Value.Grundpreis, wk)}",
                                            x.Value.Nachfrage * x.Value.Grundpreis), StringComparer.Ordinal);
        return _warenImKorb;
    }

    /// <summary>Neigung eines Einwohners je Gruppe|Preisklasse: Volk × Gruppe, Rolle × Gruppe, Rolle × Preisklasse (fehlt etwas: 1).</summary>
    private Dictionary<string, double> Neigungen(Einwohner e)
    {
        if (_neigungJe.TryGetValue((e.Volk, e.Rolle), out var fertig)) return fertig;
        var wk = Daten.Warenkorb!;
        var volk = wk.Voelker.GetValueOrDefault(e.Volk);
        var rolle = wk.Rollen.GetValueOrDefault(e.Rolle);
        var neu = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (var schluessel in WarenImKorb().Values.Select(x => x.Korb).Distinct())
        {
            var teile = schluessel.Split('|');
            neu[schluessel] = (volk?.GetValueOrDefault(teile[0], 1) ?? 1) * (rolle?.GetValueOrDefault(teile[0], 1) ?? 1)
                              * (rolle?.GetValueOrDefault(teile[1], 1) ?? 1);
        }
        _neigungJe[(e.Volk, e.Rolle)] = neu;
        return neu;
    }

    /// <summary>
    /// Rechnet die Faktoren aller Waren neu: mittlere Neigung der Einkaufenden im Fenster, geteilt durch einen Maßstab M,
    /// begrenzt auf 1 ± spanne. M wird so gesucht (Halbierung), dass der mit Nachfrage × Grundpreis gewichtete Mittelwert 1 ist.
    /// </summary>
    private void WarenkorbRechnen()
    {
        _warenkorbfaktor.Clear();
        if (Daten.Warenkorb is not { } wk || !_gegruendet) return;
        var kaeufer = (double)EinkaeufeImFenster;
        if (kaeufer <= 0) return;
        var summe = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach (var fach in _korb)
            foreach (var (schluessel, x) in fach)
                summe[schluessel] = summe.GetValueOrDefault(schluessel) + x;
        var waren = WarenImKorb().Select(x => (Ware: x.Key, Roh: summe.GetValueOrDefault(x.Value.Korb, kaeufer) / kaeufer, x.Value.Wert))
            .Where(x => x.Wert > 0).ToList();
        if (waren.Count == 0) return;
        var gesamt = waren.Sum(x => x.Wert);
        double Faktor(double roh, double m) => Math.Clamp(roh / m, 1 - wk.Spanne, 1 + wk.Spanne);
        double Mittel(double m) => waren.Sum(x => x.Wert * Faktor(x.Roh, m)) / gesamt;
        // Mittel(m) fällt mit m: zwischen kleinster und größter Rohneigung liegt der Maßstab, bei dem es 1 ist.
        double unten = waren.Min(x => x.Roh), oben = waren.Max(x => x.Roh);
        for (var i = 0; i < 40; i++)
        {
            var m = (unten + oben) / 2;
            if (Mittel(m) > 1) unten = m; else oben = m;
        }
        var mass = (unten + oben) / 2;
        foreach (var x in waren) _warenkorbfaktor[x.Ware] = Faktor(x.Roh, mass);
    }

    /// <summary>Die Schänke des Tages (von <see cref="SchaenkenVerteilen"/> vergeben; sonst die anziehendste).</summary>
    private string? Schaenke(Einwohner e, List<Betrieb> schaenken)
    {
        if (schaenken.Count == 0) return null;
        if (e.Stammschaenke is { } s && schaenken.Any(b => b.Name == s)) return s;
        e.Stammschaenke = schaenken.OrderByDescending(b => _w.Gastwirtschaft.Anziehung(b)).ThenBy(b => b.Name, StringComparer.Ordinal).First().Name;
        return e.Stammschaenke;
    }

    private void Gruenden(int jahr)
    {
        var d = Daten;
        var plan = Haushaltsplan();
        var zaehlend = d.JeHaus * _w.Konten.Count;
        for (var i = 0; i < zaehlend; i++)
            _einwohner.Add(NeuerStadtbewohner(jahr, zuzug: false, zaehlt: true));
        if (plan is null)
            HaushalteBilden(null);
        else
        {
            // Wirtschaftsgewicht: Die Zählenden würfeln genau wie vor der Bürgerdichte (auch die Größen der Haushalte, als Leerwürfe),
            // die übrigen mit ihrem eigenen Generator – der Lauf der Wirtschaft bleibt so Wurf für Wurf derselbe.
            for (int i = 0, offen = 0; i < zaehlend; i++, offen--)
                if (offen == 0) offen = d.HaushaltVon + _zufall.Next(d.HaushaltBis - d.HaushaltVon + 1);
            _z = _zufallExtra;
            for (var i = zaehlend; i < plan.Sum(); i++)
                _einwohner.Add(NeuerStadtbewohner(jahr, zuzug: false, zaehlt: false));
            _z = _zufall;
            HaushalteBilden(plan);
        }

        if (d.MitRatsherren && _w.Rat.IstAktiv)
            foreach (var r in _w.Rat.Ratsherren)
            {
                var teile = r.Name.Split(' ', 2);
                var vorname = teile[0];
                var familienname = teile.Length > 1 ? teile[1] : "";
                var geschlecht = r.Geschlecht; // aus den Daten des Rats (PR #219), wie im Porträt
                // Ratsherren altern im Rat nicht – das Alter dient nur der Anzeige.
                var alter = 35 + _zufall.Next(26);
                var e = new Einwohner(_naechsteNummer++, Herkunft.Ratsherr, r.Name, vorname, familienname, r.Daten.Volk,
                                      geschlecht, jahr - alter, _w.Glaube.GlaubeVon(r), d.RolleRatsherr);
                e.Wohnhaus = NeuesHaus(Hausart.Ratsherrenhaus); // jeder Ratsherr hat sein eigenes Haus
                Ausschlafen(e);
                _einwohner.Add(e);
            }

        PlaetzeZuteilen(); // Häuserzeilen PR 3: jedes Haus auf einen Platz der Zeilen (Einwohnerschaft.Zeilen.cs)
        KandidatenAbgleichen();
        _gegruendet = true;
    }

    /// <summary>
    /// Hausplätze der Karte für Einwohner: Einwohnerplätze und Kulissenhäuser (die Darstellung stellt auf jeden ein Wohnhaus, siehe
    /// Stadtansicht.Wohnviertel.cs). Ohne Karte 0. Mit Häuserzeilen (Plan 3, PR 3) zählen stattdessen die bebauten Plätze der Zeilen, auf denen
    /// ein Einwohnerhaus stehen kann (<see cref="Zeilenhausplaetze"/>) – am Partiebeginn die bebauten Parzellen ohne die der Spieler und KI-Häuser.
    /// </summary>
    public int Hausplaetze => Zeilenhausplaetze is > 0 and var z ? z
        : _w.Karte is { } k
        ? k.GebaeudeDerArt(Bauen.Bausteinart.Einwohnerplatz).Count() + k.GebaeudeDerArt(Bauen.Bausteinart.Kulisse).Count()
        : 0;

    /// <summary>
    /// Mit Karte und <see cref="BuergerDaten.JeHausplatz"/>: ein Haushalt je freiem Hausplatz (ohne die Plätze der Ratsherren- und Bürgerhäuser,
    /// die zuerst in der Stadt stehen), jeder mit jeHausplatz − 1 bis jeHausplatz + 1 Personen. Null – also <see cref="BuergerDaten.JeHaus"/> je
    /// Haus in Haushalten zu haushaltVon–haushaltBis wie bisher –, wenn das Feld fehlt, es keine Karte gibt oder die Plätze weniger Einwohner
    /// fassen als jeHaus × Häuser (dann wächst die Vorstadt wie bisher).
    /// </summary>
    private List<int>? Haushaltsplan()
    {
        var d = Daten;
        if (d.JeHausplatz <= 0 || Hausplaetze == 0) return null;
        var gross = d.Buergerhaeuser + (d.MitRatsherren && _w.Rat.IstAktiv ? _w.Rat.Ratsherren.Count : 0);
        var frei = Hausplaetze - gross;
        if (frei * (d.JeHausplatz + 1) < d.JeHaus * _w.Konten.Count) return null; // reicht sicher nicht: wie bisher
        var plan = new List<int>(frei);
        for (var i = 0; i < frei; i++) plan.Add(Math.Max(1, d.JeHausplatz - 1 + _zufallExtra.Next(3)));
        return plan.Sum() >= d.JeHaus * _w.Konten.Count ? plan : null;
    }

    /// <summary>
    /// Wirtschaftsgewicht: Für Markt, Warenkorb, Schänke, Messe und Taschendiebe zählen von den gewöhnlichen Einwohnern nur so viele, wie es nach
    /// der alten Regel gäbe (jeHaus × Häuser). Sie entstehen und würfeln genau wie vor der Bürgerdichte; die übrigen sind echte Figuren mit
    /// demselben Tagesablauf und eigenem Generator, gehen aber in keine Zählung ein. Mit Zählung aller wurde der Spieler mit einem Betrieb in
    /// Köln 10–20 % reicher (Messung 5.11.2026, Gegenprobe jeHaus 50); so bleibt die Wirtschaft bitgleich (Test). Ratsherren und Kandidaten zählen immer.
    /// </summary>
    private Zufallsquelle Wuerfel(Einwohner e) => e.ZaehltFuerWirtschaft ? _zufall : _zufallExtra;

    /// <summary>Die Brautschau ändert sich (Heirat, Weggang, Nachrücker) – die Einwohnerliste folgt ihr.</summary>
    private void KandidatenAbgleichen()
    {
        var d = Daten;
        if (!d.MitKandidaten || !_w.Familien.IstAktiv) return;
        var kandidaten = _w.Familien.Kandidaten;
        var nummern = kandidaten.Select(k => k.Person.Nummer.ToString()).ToHashSet();
        _einwohner.RemoveAll(e => e.Herkunft == Herkunft.Kandidat && !nummern.Contains(e.Quelle));
        var vorhanden = _einwohner.Where(e => e.Herkunft == Herkunft.Kandidat).Select(e => e.Quelle).ToHashSet();
        foreach (var k in kandidaten)
        {
            var quelle = k.Person.Nummer.ToString();
            if (vorhanden.Contains(quelle)) continue;
            var p = k.Person;
            var rolle = k.Stand > 0
                ? d.RolleKandidatAbBuerger
                : Gewichtet(d.Rollen.Where(r => r.Value.Ledig && r.Value.Gewicht > 0).Select(r => (r.Key, r.Value.Gewicht)));
            var e = new Einwohner(_naechsteNummer++, Herkunft.Kandidat, quelle, p.Vorname, p.Familienname, p.Volk,
                                  p.Geschlecht, p.Geburtsjahr, p.Glaube, rolle);
            // Kandidaten wohnen bei ihren Eltern: aus Bürger- und Patrizierfamilien im Bürgerhaus, sonst in einem einfachen Haus.
            e.Wohnhaus = HausFuer(k.Stand > 0 ? Hausart.Buergerhaus : Hausart.Wohnhaus, p.Nummer);
            Ausschlafen(e);
            _einwohner.Add(e);
        }
    }

    /// <summary>Ein neuer gewöhnlicher Einwohner; würfelt mit <see cref="_z"/> (der Aufrufer wählt den Generator nach <paramref name="zaehlt"/>).</summary>
    private Einwohner NeuerStadtbewohner(int jahr, bool zuzug, bool zaehlt)
    {
        var d = Daten;
        var volk = Gewichtet(d.Voelker.Where(v => v.Value > 0).Select(v => (v.Key, v.Value)));
        var geschlecht = _z.NextDouble() < 0.5 ? Geschlecht.Mann : Geschlecht.Frau;

        var vd = _w.Familien.IstAktiv ? _w.Familien.VolkDaten(volk) : null;
        var von = vd?.Volljaehrig ?? 16;
        var sterbealter = vd?.Sterbealter ?? 64;
        // Zuzügler sind eher jung; bei Spielstart ist die Stadt durchmischt.
        var bis = von + (int)((sterbealter - von) * (zuzug ? 0.5 : 0.85));
        var alter = von + _z.Next(Math.Max(1, bis - von + 1));

        var nummer = _naechsteNummer++;
        var (vorname, familienname) = Namen(vd, geschlecht, nummer, zaehlt);
        var glaube = Glaubenswurf(volk);
        var rolle = Gewichtet(d.Rollen.Where(r => r.Value.Gewicht > 0).Select(r => (r.Key, r.Value.Gewicht)));
        var e = new Einwohner(nummer, Herkunft.Stadt, "", vorname, familienname, volk, geschlecht, jahr - alter, glaube, rolle) { ZaehltFuerWirtschaft = zaehlt };
        Ausschlafen(e);
        return e;
    }

    /// <summary>
    /// Teilt die gewöhnlichen Einwohner in Haushalte (einfache Wohnhäuser) – nach dem <paramref name="plan"/> (ein Haushalt je Hausplatz) oder zu je
    /// haushaltVon–haushaltBis Personen – und legt die Bürgerhäuser an.
    /// </summary>
    private void HaushalteBilden(List<int>? plan)
    {
        var d = Daten;
        var offen = 0;
        var haushalt = 0;
        foreach (var e in Verzahnt(_einwohner.Where(e => e.Herkunft == Herkunft.Stadt).ToList()))
        {
            if (offen == 0)
            {
                NeuesHaus(Hausart.Wohnhaus);
                offen = plan is not null ? plan[haushalt++] : d.HaushaltVon + _zufall.Next(d.HaushaltBis - d.HaushaltVon + 1);
            }
            e.Wohnhaus = _haeuser[^1].Nummer;
            e.Haus = e.Wohnhaus;
            offen--;
        }
        for (var i = 0; i < d.Buergerhaeuser; i++)
            NeuesHaus(Hausart.Buergerhaus);
    }

    /// <summary>Zählende und übrige gleichmäßig gemischt (wie Bresenham), damit in jedem Haus beide wohnen; ohne übrige die Liste selbst.</summary>
    private static IEnumerable<Einwohner> Verzahnt(List<Einwohner> stadt)
    {
        var zaehlend = stadt.Where(e => e.ZaehltFuerWirtschaft).ToList();
        var uebrig = stadt.Where(e => !e.ZaehltFuerWirtschaft).ToList();
        if (uebrig.Count == 0) return stadt;
        var reihe = new List<Einwohner>(stadt.Count);
        int z = 0, u = 0;
        for (long k = 0; k < stadt.Count; k++)
            if (z < zaehlend.Count && ((k + 1) * zaehlend.Count / stadt.Count > k * zaehlend.Count / stadt.Count || u >= uebrig.Count)) reihe.Add(zaehlend[z++]);
            else reihe.Add(uebrig[u++]);
        return reihe;
    }

    private int NeuesHaus(Hausart art)
    {
        var haus = new Stadthaus(_haeuser.Count + 1, art);
        _haeuser.Add(haus);
        return haus.Nummer;
    }

    /// <summary>Ein Haus dieser Art, fest nach einer Nummer gewählt (ohne Würfel). 0, wenn es keines gibt.</summary>
    private int HausFuer(Hausart art, int nummer)
    {
        var passend = _haeuser.Where(h => h.Art == art).ToList();
        return passend.Count == 0 ? 0 : passend[nummer % passend.Count].Nummer;
    }

    /// <summary>Wo Knechte und Mägde dienen: in einem Bürger- oder Ratsherrenhaus, fest nach ihrer Nummer.</summary>
    private int Dienstherr(Einwohner e)
    {
        var herrschaft = _haeuser.Where(h => h.Art != Hausart.Wohnhaus).ToList();
        return herrschaft.Count == 0 ? e.Wohnhaus : herrschaft[e.Nummer % herrschaft.Count].Nummer;
    }

    /// <summary>Name aus den Namenslisten des Volkes – kein ganzer Name doppelt, kein Familienname eines Hauses.</summary>
    private (string Vorname, string Familienname) Namen(VolkDaten? vd, Geschlecht geschlecht, int nummer, bool zaehlt = true)
    {
        if (vd is null) return ("Einwohner", nummer.ToString());
        var vornamen = geschlecht == Geschlecht.Frau ? vd.VornamenFrau : vd.VornamenMann;
        var haeuser = _w.Konten.Select(k => _w.Familien.Von(k)?.Nachname).Where(n => n is not null).ToHashSet();
        // Wer zählt, prüft nur gegen die Zählenden (wie vor der Bürgerdichte, sonst würfelte er anders); die übrigen gegen alle.
        var namen = _einwohner.Where(e => !zaehlt || e.ZaehltFuerWirtschaft).Select(e => e.Name).ToHashSet();
        (string, string) wahl = default;
        for (var versuch = 0; versuch < 10; versuch++)
        {
            wahl = (vornamen[_z.Next(vornamen.Count)], vd.Familiennamen[_z.Next(vd.Familiennamen.Count)]);
            if (!haeuser.Contains(wahl.Item2) && !namen.Contains($"{wahl.Item1} {wahl.Item2}")) break;
        }
        return wahl;
    }

    /// <summary>Konfession nach den Gewichten des Volkes (Abschnitt „glaube") – mit dem eigenen Generator.</summary>
    private Konfession Glaubenswurf(Volk volk)
    {
        if (_w.Daten.Glaube is not { } g || !g.Voelker.TryGetValue(volk, out var gewichte) || gewichte.Count == 0)
            return _w.Glaube.Startglaube(volk);
        return Gewichtet(gewichte.Select(x => (x.Key, x.Value)));
    }

    /// <summary>Wählt nach Gewichten. Die Liste wird sortiert, damit das Ergebnis nicht von der Reihenfolge im Wörterbuch abhängt.</summary>
    private T Gewichtet<T>(IEnumerable<(T Wert, double Gewicht)> eintraege) where T : notnull
    {
        var liste = eintraege.OrderBy(x => x.Wert.ToString(), StringComparer.Ordinal).ToList();
        var wurf = _z.NextDouble() * liste.Sum(x => x.Gewicht);
        foreach (var (wert, gewicht) in liste)
        {
            wurf -= gewicht;
            if (wurf < 0) return wert;
        }
        return liste[^1].Wert;
    }

    private void Ausschlafen(Einwohner e)
    {
        var streuung = Daten.StartStreuung;
        foreach (var b in Enum.GetValues<Beduerfnis>())
            e.Setzen(b, Daten.Beduerfnisse[b].Start + (streuung > 0 ? streuung * (2 * _z.NextDouble() - 1) : 0));
        e.Handlung = Handlung.Ruhen;
        e.Ort = Stadtort.Heim;
        e.Betrieb = null;
        e.Stelle = null;
        e.Haus = e.Wohnhaus;
        e.Weg = null; // über Nacht zu Hause
        e.PassantOhnePlan = false;
        e.Stammschaenke = null;
        e.Stammkirche = null;
    }

    // ── Die stündliche Entscheidung ─────────────────────────────────────────

    private void Planen(Spielzeit zeit)
    {
        var d = Daten;
        var stunde = zeit.UhrzeitInMinuten / 60;
        _betendeHeute += Betende; // die Stunde, die gerade endet (für die Kopplung an die Messe)
        EinkaufZaehlen();
        KandidatenAbgleichen();

        var schaenken = _w.Gastwirtschaft.IstAktiv
            ? _w.Gastwirtschaft.Schaenken.OrderBy(b => b.Name, StringComparer.Ordinal).ToList()
            : new List<Betrieb>();
        var kirchen = _w.Kirchenwesen.IstAktiv
            ? _w.Kirchenwesen.Kirchen.OrderBy(b => b.Name, StringComparer.Ordinal).ToList()
            : new List<Betrieb>();
        // Die Messe wird zur vollen Stunde MesseUm abgerechnet – für die Stunde davor (z. B. 9–10 Uhr bei Messe um 10).
        var messe = _w.Kirchenwesen.IstAktiv && stunde + 1 == _w.Kirchenwesen.Daten.MesseUm ? d.Messe : 1;

        _passantAusAltemStand = false;
        var vorherHandlung = _einwohner.Select(e => e.Handlung).ToArray(); // für den Ort der Vorstunde ohne Tagesplan
        // Die zweitbeste Handlung ohne Einkehren: Sie tut, wer in keiner Schänke mehr Platz findet (Sitzplätze, Datenversion 67).
        var ersatz = new Dictionary<Einwohner, Handlung>(ReferenceEqualityComparer.Instance);
        foreach (var e in _einwohner)
        {
            // Der Tag schreitet voran: Alle Bedürfnisse werden dringender (nach dem Volk gewichtet).
            foreach (var (b, bd) in d.Beduerfnisse)
                e.Setzen(b, e.Wert(b) + bd.Anstieg * d.Gewicht(e.Volk, b));

            var beste = Handlung.Ruhen;
            var besterNutzen = double.MinValue;
            var ohneSchaenke = Handlung.Ruhen;
            var ohneSchaenkeNutzen = double.MinValue;
            foreach (var h in Enum.GetValues<Handlung>())
            {
                if (!Moeglich(h, stunde, schaenken)) continue;
                var nutzen = Nutzen(e, h, h == Handlung.Beten ? messe : 1);
                if (h == e.Handlung) nutzen += d.Beharrung;
                if (d.Rauschen > 0) nutzen *= 1 + d.Rauschen * (2 * Wuerfel(e).NextDouble() - 1);
                if (nutzen > besterNutzen)
                {
                    beste = h;
                    besterNutzen = nutzen;
                }
                if (h != Handlung.Einkehren && nutzen > ohneSchaenkeNutzen)
                {
                    ohneSchaenke = h;
                    ohneSchaenkeNutzen = nutzen;
                }
            }
            e.Handlung = beste;
            if (beste == Handlung.Einkehren) ersatz[e] = ohneSchaenke;
        }

        // Wer einkehrt, verteilt sich nach der Anziehung auf die Schänken (Stufe, Ansehen) – ohne Würfel, als Quote.
        // Mit Sitzplätzen: Wer nirgends Platz findet, tut das Nächstbeste; sein Vergnügen bleibt ungestillt, so kommt er später wieder.
        var ohnePlatz = SchaenkenVerteilen(schaenken);
        foreach (var e in ohnePlatz) e.Handlung = ersatz[e];
        OhneSchankplatz = ohnePlatz.Count;
        KirchenVerteilen(kirchen);
        // Hafenarbeit: Wer von den Arbeitenden in dieser Stunde am Hafen trägt (nur der Ort ändert sich, siehe unten)
        var (hafenTraeger, hafenVorarbeiter) = Hafenarbeit.Waehlen(zeit, stunde, _einwohner);
        var amHafen = new HashSet<Einwohner>(hafenTraeger, ReferenceEqualityComparer.Instance);

        // Erst jetzt stillt jeder, was er tut (vorher stand noch nicht fest, wer in der Schänke Platz findet). Jeder Einwohner liest beim
        // Wählen nur seine eigenen Bedürfnisse – darum rechnet das genau wie das Stillen gleich nach der Wahl.
        foreach (var e in _einwohner)
            foreach (var (b, x) in d.Handlungen[e.Handlung].Stillt)
                e.Setzen(b, e.Wert(b) - x * (e.Handlung == Handlung.Beten ? messe : 1));

        for (var i = 0; i < _einwohner.Count; i++)
        {
            var e = _einwohner[i];
            var vorher = e.Aufenthalt;
            var beste = e.Handlung;
            // Erst der Ort ohne Tagesplan (so rechnete die Bürger-KI bis Datenversion 72) …
            var (ort, betrieb) = Ort(e, beste, schaenken, kirchen);
            var haus = ort == Stadtort.Heim ? (beste == Handlung.Arbeiten && IstDienst(e) ? Dienstherr(e) : e.Wohnhaus) : 0;
            var stelle = ort == Stadtort.Umland && d.Rollen.TryGetValue(e.Rolle, out var rolle) ? rolle.Stelle : null;
            var ohnePlan = new Aufenthalt(ort, betrieb, haus, stelle);
            var vorherOhnePlan = OhnePlan(e, vorherHandlung[i], zeit.Jahr, stunde - 1, vorher);
            // … mit seinem Weg: Er würfelt genau wie früher, damit der Generator der Bürger denselben Lauf nimmt.
            var wegOhnePlan = ohnePlan != vorherOhnePlan ? NeuerWeg(vorherOhnePlan, ohnePlan, zeit.VergangeneMinuten, Wuerfel(e)) : null;
            e.PassantOhnePlan = ort is Stadtort.Markt or Stadtort.Gasse
                                || wegOhnePlan is not null && ohnePlan.Ort != Stadtort.Umland && vorherOhnePlan.Ort != Stadtort.Umland;
            // Dann der Tagesplan: Rast oder Besorgung am Markt statt drinnen.
            var jetzt = ort == Stadtort.Heim && Draussen(e, beste, zeit.Jahr, stunde) ? new Aufenthalt(Stadtort.Markt, null, 0, null) : ohnePlan;
            // Und die Hafenarbeit: Statt am Markt trägt er am Hafen (der Weg ist fest, der Generator der Bürger bleibt unberührt).
            var vorarbeiter = ReferenceEquals(e, hafenVorarbeiter);
            if (amHafen.Contains(e)) jetzt = new Aufenthalt(Stadtort.Hafen, null, 0, Hafenarbeit.StelleTraeger);
            else if (vorarbeiter) jetzt = new Aufenthalt(Stadtort.Hafen, null, 0, Hafenarbeit.StelleVorarbeiter);
            (e.Ort, e.Betrieb, e.Haus, e.Stelle) = (jetzt.Ort, jetzt.Betrieb, jetzt.Haus, jetzt.Stelle);
            if (jetzt != vorher)
                e.Weg = wegOhnePlan is not null && wegOhnePlan.Von == vorher && wegOhnePlan.Nach == jetzt
                    ? wegOhnePlan
                    : FesterWeg(vorher, jetzt, zeit.VergangeneMinuten, e.Nummer, zeit.Jahr, stunde);
            // Der Vorarbeiter kommt vor den Trägern (bricht zur vollen Stunde auf, kürzester Weg) und geht als Letzter (nach dem spätesten Abmarsch)
            if (jetzt != vorher && e.Weg is { } hw && (vorarbeiter && vorher.Ort != Stadtort.Hafen || vorher.Stelle == Hafenarbeit.StelleVorarbeiter && vorher.Ort == Stadtort.Hafen))
            {
                var los = vorarbeiter ? zeit.VergangeneMinuten : zeit.VergangeneMinuten + d.Wege.Verzoegerung + 1;
                e.Weg = new Weg(vorher, jetzt, los, los + (vorarbeiter ? Math.Max(1, d.Wege.Stadt - d.Wege.Streuung - 1) : hw.Dauer));
            }
        }
        HafenAbloesen(zeit, hafenTraeger, hafenVorarbeiter);
    }

    /// <summary>
    /// Ablösung am Hafen mitten in der Schicht: Wer in dieser Stunde nicht mehr trägt (er geht beten oder einkehren), bricht erst auf, wenn der
    /// Letzte, der neu dazukommt, angekommen ist und er seinen letzten Gang zu Ende gebracht hat (eine Runde später) – so steht der Steg nie leer.
    /// Damit das in die Stunde passt, eilen die Neuen in dieser Stunde herbei (Abmarsch zur vollen Stunde, kürzester Stadtweg), und der Abgelöste
    /// ist vor der nächsten vollen Stunde an seinem neuen Ort (sein Weg wird notfalls kürzer). Nur die Wege ändern sich (die Darstellung); Ort und
    /// Handlung, nach denen die Wirtschaft zählt, gelten ab der vollen Stunde wie ohne Hafen.
    /// </summary>
    private void HafenAbloesen(Spielzeit zeit, IReadOnlyList<Einwohner> traeger, Einwohner? vorarbeiter)
    {
        if (traeger.Count == 0 && vorarbeiter is null) return;
        var runde = Hafenarbeit.SchichtInStunde(zeit.Jahr, zeit.UhrzeitInMinuten / 60)?.Runde ?? 0;
        var jetzt = zeit.VergangeneMinuten;
        var gehen = _einwohner.Where(e => e.Weg is { } w && w.Von.Ort == Stadtort.Hafen && w.Nach.Ort != Stadtort.Hafen && w.Abmarsch >= jetzt).ToList();
        if (gehen.Count == 0) return; // Schichtbeginn oder niemand abgelöst: Wege wie geplant
        var neu = traeger.Append(vorarbeiter).OfType<Einwohner>()
            .Where(e => e.Weg is { } w && w.Abmarsch >= jetzt && w.Von.Ort != Stadtort.Hafen).ToList();
        if (neu.Count == 0) return;
        var eilen = Math.Max(1, Daten.Wege.Stadt - Daten.Wege.Streuung - 1);
        foreach (var e in neu)
            e.Weg = new Weg(e.Weg!.Von, e.Weg.Nach, jetzt, jetzt + eilen);
        var naechsteStunde = jetzt + 60;
        var da = Math.Min(jetzt + eilen + runde + 2, naechsteStunde - 15);
        foreach (var e in gehen)
        {
            var w = e.Weg!;
            if (w.Abmarsch >= da) continue;
            e.Weg = new Weg(w.Von, w.Nach, da, da + Math.Min(w.Dauer, naechsteStunde - 1 - da));
        }
    }

    private bool IstDienst(Einwohner e) => Daten.Rollen.TryGetValue(e.Rolle, out var r) && r.Dienst;

    /// <summary>
    /// Tagesplan: Verbringt er diese Stunde draußen auf dem Markt, statt drinnen? Wer tagsüber ruht, rastet mit dem Anteil
    /// <see cref="TagesplanDaten.RastDraussen"/> am Markt; Knechte und Mägde im Dienst machen mit dem Anteil <see cref="TagesplanDaten.Besorgungen"/>
    /// Besorgungen. Wer an der Reihe ist, folgt fest aus Nummer, Tag und Doppelstunde – ohne den Generator der Bürger, gleich auf jedem Rechner.
    /// </summary>
    private bool Draussen(Einwohner e, Handlung handlung, int tag, int stunde)
    {
        if (Daten.Tagesplan is not { } t || stunde < t.Von || stunde >= t.Bis) return false;
        var anteil = handlung switch
        {
            Handlung.Ruhen => t.RastDraussen,
            Handlung.Arbeiten when IstDienst(e) => t.Besorgungen,
            _ => 0,
        };
        return anteil > 0 && Wurf(e.Nummer, tag, stunde / 2) < anteil; // je zwei Stunden ein Wurf: wer rastet, bleibt eine Weile
    }

    /// <summary>
    /// Wo er in der Vorstunde ohne Tagesplan gewesen wäre: Stand er nur nach dem Tagesplan am Markt, war er „eigentlich“ daheim bzw. im Dienst.
    /// Das folgt eindeutig aus seiner Handlung der Vorstunde (ruhen und dienen geschieht ohne Tagesplan immer im Haus).
    /// </summary>
    private Aufenthalt OhnePlan(Einwohner e, Handlung handlung, int tag, int stunde, Aufenthalt war)
    {
        // Wer am Hafen trug, wäre ohne Hafenarbeit nach seiner Handlung gewesen: arbeitend oder einkaufend am Markt (arbeitend holt die
        // Hafenarbeit nur Rollen mit Arbeitsort Markt, siehe Hafenarbeit.Frei), ruhend daheim, flanierend in den Gassen
        if (war.Ort == Stadtort.Hafen && war.Stelle is Hafenarbeit.StelleTraeger or Hafenarbeit.StelleVorarbeiter)
            return handlung switch
            {
                Handlung.Ruhen => new Aufenthalt(Stadtort.Heim, null, e.Wohnhaus, null),
                Handlung.Flanieren => new Aufenthalt(Stadtort.Gasse, null, 0, null),
                _ => new Aufenthalt(Stadtort.Markt, null, 0, null),
            };
        if (war.Ort != Stadtort.Markt || !Draussen(e, handlung, tag, stunde)) return war;
        return new Aufenthalt(Stadtort.Heim, null, handlung == Handlung.Arbeiten && IstDienst(e) ? Dienstherr(e) : e.Wohnhaus, null);
    }

    /// <summary>
    /// Ein Weg, den es nur durch den Tagesplan gibt: Abmarsch und Dauer wie bei <see cref="NeuerWeg"/>, aber fest aus Nummer, Tag und Stunde
    /// statt aus dem Generator der Bürger (der bleibt für die Wirtschaft unberührt).
    /// </summary>
    private Weg FesterWeg(Aufenthalt von, Aufenthalt nach, long stunde, int nummer, int tag, int uhr)
    {
        var w = Daten.Wege;
        var abmarsch = stunde + (int)(Wurf(nummer, tag, 100 + uhr) * (w.Verzoegerung + 1));
        int dauer;
        if (von.Ort == Stadtort.Umland || nach.Ort == Stadtort.Umland) dauer = w.Umland;
        else if (von.Ort == Stadtort.Tor || nach.Ort == Stadtort.Tor) dauer = w.Tor;
        else dauer = w.Stadt - w.Streuung + (int)(Wurf(nummer, tag, 200 + uhr) * (2 * w.Streuung + 1));
        return new Weg(von, nach, abmarsch, abmarsch + dauer);
    }

    /// <summary>Eine feste Zahl in [0, 1) aus Nummer, Tag und Stunde (ganzzahliges Mischen, kein Zufall, keine Gleitkomma-Funktion).</summary>
    internal static double Wurf(int nummer, int tag, int stunde)
    {
        unchecked
        {
            var x = (uint)nummer * 2654435761u ^ (uint)tag * 40503u ^ (uint)stunde * 2246822519u;
            x ^= x >> 15;
            x *= 2246822519u;
            x ^= x >> 13;
            x *= 3266489917u;
            x ^= x >> 16;
            return (x >> 8) / (double)(1 << 24);
        }
    }

    /// <summary>Ein Weg beginnt kurz nach der vollen Stunde (0–<c>wege.verzoegerung</c> Minuten) und dauert je nach Ziel: in der Stadt <c>stadt</c> ± <c>streuung</c>, zum Tor <c>tor</c>, ins Umland <c>umland</c> (heute 30 ± 10, 40, 50 Minuten).</summary>
    private Weg NeuerWeg(Aufenthalt von, Aufenthalt nach, long stunde, Zufallsquelle zufall)
    {
        var w = Daten.Wege;
        var abmarsch = stunde + (w.Verzoegerung > 0 ? zufall.Next(w.Verzoegerung + 1) : 0);
        int dauer;
        if (von.Ort == Stadtort.Umland || nach.Ort == Stadtort.Umland) dauer = w.Umland;
        else if (von.Ort == Stadtort.Tor || nach.Ort == Stadtort.Tor) dauer = w.Tor;
        else dauer = w.Stadt - w.Streuung + zufall.Next(2 * w.Streuung + 1);
        return new Weg(von, nach, abmarsch, abmarsch + dauer);
    }

    private bool Moeglich(Handlung h, int stunde, List<Betrieb> schaenken)
    {
        var hd = Daten.Handlungen[h];
        if (stunde < hd.Von || stunde >= hd.Bis) return false;
        return h != Handlung.Einkehren || schaenken.Count > 0;
    }

    /// <summary>Nutzen = gestillte Dringlichkeit, gewichtet nach dem Volk (mehr stillen als nötig bringt nichts).</summary>
    private double Nutzen(Einwohner e, Handlung h, double faktor)
    {
        var d = Daten;
        var summe = 0.0;
        foreach (var (b, x) in d.Handlungen[h].Stillt)
            summe += Math.Min(e.Wert(b), x * faktor) * d.Gewicht(e.Volk, b);
        return summe;
    }

    private (Stadtort, string?) Ort(Einwohner e, Handlung h, List<Betrieb> schaenken, List<Betrieb> kirchen) => h switch
    {
        Handlung.Arbeiten => Arbeitsort(e, schaenken, kirchen),
        Handlung.Einkaufen => (Stadtort.Markt, null),
        Handlung.Einkehren => (Stadtort.Schaenke, Schaenke(e, schaenken)),
        Handlung.Beten => (Stadtort.Kirche, Stammkirche(e, kirchen)),
        Handlung.Flanieren => (Stadtort.Gasse, null),
        _ => (Stadtort.Heim, null),
    };

    private (Stadtort, string?) Arbeitsort(Einwohner e, List<Betrieb> schaenken, List<Betrieb> kirchen)
    {
        var ort = Daten.Rollen.TryGetValue(e.Rolle, out var r) ? r.Arbeitsort : Stadtort.Markt;
        return ort switch
        {
            Stadtort.Kirche => (ort, Stammkirche(e, kirchen)),
            Stadtort.Schaenke when schaenken.Count > 0 => (ort, Schaenke(e, schaenken)),
            Stadtort.Schaenke => (Stadtort.Gasse, null),
            _ => (ort, null),
        };
    }

    /// <summary>Die Kirche des Tages (von <see cref="KirchenVerteilen"/> vergeben; sonst die anziehendste der eigenen Konfession; ohne Kirchen der Dom = null).</summary>
    private string? Stammkirche(Einwohner e, List<Betrieb> kirchen)
    {
        if (kirchen.Count == 0) return null;
        if (e.Stammkirche is { } s && kirchen.Any(b => b.Name == s)) return s;
        e.Stammkirche = EigeneKirchen(e.Glaube, kirchen).OrderByDescending(_w.Kirchenwesen.Anziehung)
            .ThenBy(b => b.Name, StringComparer.Ordinal).First().Name;
        return e.Stammkirche;
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Speichern
    // ═════════════════════════════════════════════════════════════════════════

    internal EinwohnerschaftStand Sichern() => new()
    {
        ZufallWuerfe = _zufall.Wuerfe,
        ZufallExtraWuerfe = _zufallExtra.Wuerfe == 0 ? null : _zufallExtra.Wuerfe,
        Gegruendet = _gegruendet,
        NaechsteNummer = _naechsteNummer,
        Verstorben = _verstorben,
        Zugezogen = _zugezogen,
        Haeuser = _haeuser.ToList(),
        EinkehrErwartet = _einkehrErwartet.ToList(),
        MesseErwartet = _messeErwartet,
        BetendeHeute = _betendeHeute,
        Einkaeufe = _einkaeufe.ToList(),
        Warenkorb = Daten.Warenkorb is null ? null : _korb.Select(k => new Dictionary<string, double>(k)).ToList(),
        EinkaufFach = _einkaufFach,
        EinkaufErwartet = _einkaufErwartet,
        EinkaufErwartetImMarkt = IstAktiv && Daten.Kopplung.Markt > 0 && _einkaufErwartetImMarkt != _einkaufErwartet ? _einkaufErwartetImMarkt : null,
        Gelernt = _einkehrTage.Append(_messeTage).Append(_einkaufTage).ToList(),
        PassantenErwartet = _passantenErwartet.ToList(),
        PassantenGelernt = _passantenTage.ToList(),
        Einwohner = _einwohner.Select(e => new EinwohnerStand
        {
            Nummer = e.Nummer,
            Herkunft = e.Herkunft,
            Quelle = e.Quelle,
            Vorname = e.Vorname,
            Familienname = e.Familienname,
            Volk = e.Volk,
            Geschlecht = e.Geschlecht,
            Geburtsjahr = e.Geburtsjahr,
            Glaube = e.Glaube,
            Rolle = e.Rolle,
            Handlung = e.Handlung,
            Ort = e.Ort,
            Betrieb = e.Betrieb,
            Haus = e.Haus,
            Stelle = e.Stelle,
            Wohnhaus = e.Wohnhaus,
            Weg = e.Weg,
            Stammschaenke = e.Stammschaenke,
            Stammkirche = e.Stammkirche,
            PassantOhnePlan = Daten.Tagesplan is null ? null : e.PassantOhnePlan, // ohne Tagesplan rechnet das Laden es wie früher aus
            Wirtschaft = e.ZaehltFuerWirtschaft ? null : false, // nur die Ausnahme steht im Spielstand
            Beduerfnisse = e.Beduerfnisse.ToList(),
        }).ToList(),
        Torwache = Torwache.Sichern(),
    };

    internal void Wiederherstellen(EinwohnerschaftStand s)
    {
        _zufall = new Zufallsquelle(_zufall.Startwert, s.ZufallWuerfe);
        _zufallExtra = new Zufallsquelle(_zufallExtra.Startwert, s.ZufallExtraWuerfe ?? 0);
        _z = _zufall;
        _gegruendet = s.Gegruendet;
        _naechsteNummer = s.NaechsteNummer;
        _verstorben = s.Verstorben;
        _zugezogen = s.Zugezogen;
        for (var i = 0; i < s.EinkehrErwartet.Count && i < _einkehrErwartet.Length; i++) _einkehrErwartet[i] = s.EinkehrErwartet[i];
        _messeErwartet = s.MesseErwartet;
        _betendeHeute = s.BetendeHeute;
        for (var i = 0; i < s.Einkaeufe.Count && i < _einkaeufe.Length; i++) _einkaeufe[i] = s.Einkaeufe[i];
        _einkaufFach = s.EinkaufFach % _einkaeufe.Length;
        // Ältere Spielstände ohne Warenkorb: Der Ring füllt sich in den nächsten 19 Stunden – bis dahin zählt nur, was schon drin ist.
        for (var i = 0; i < _korb.Length; i++)
        {
            _korb[i].Clear();
            if (s.Warenkorb is { } wk && i < wk.Count)
                foreach (var (schluessel, x) in wk[i]) _korb[i][schluessel] = x;
        }
        _einkaufErwartet = s.EinkaufErwartet;
        // Ältere Spielstände ohne Zähler: Wer schon etwas gelernt hat, gilt als eingeschwungen.
        int Tage(int i, double erwartet) => i < s.Gelernt.Count ? s.Gelernt[i] : erwartet > 0 ? 100 : 0;
        for (var i = 0; i < _einkehrTage.Length; i++) _einkehrTage[i] = Tage(i, _einkehrErwartet[i]);
        _messeTage = Tage(24, _messeErwartet);
        _einkaufTage = Tage(25, _einkaufErwartet);
        for (var i = 0; i < s.PassantenErwartet.Count && i < _passantenErwartet.Length; i++) _passantenErwartet[i] = s.PassantenErwartet[i];
        for (var i = 0; i < s.PassantenGelernt.Count && i < _passantenTage.Length; i++) _passantenTage[i] = s.PassantenGelernt[i];
        _einwohner.Clear();
        foreach (var x in s.Einwohner)
        {
            var e = new Einwohner(x.Nummer, x.Herkunft, x.Quelle, x.Vorname, x.Familienname, x.Volk, x.Geschlecht, x.Geburtsjahr, x.Glaube, x.Rolle)
            {
                Handlung = x.Handlung,
                Ort = x.Ort,
                Betrieb = x.Betrieb,
                Haus = x.Haus,
                Stelle = x.Stelle,
                Wohnhaus = x.Wohnhaus,
                Weg = x.Weg,
                Stammschaenke = x.Stammschaenke,
                Stammkirche = x.Stammkirche,
                PassantOhnePlan = x.PassantOhnePlan ?? false,
                ZaehltFuerWirtschaft = x.Wirtschaft ?? true,
            };
            if (x.PassantOhnePlan is null) _passantAusAltemStand = true;
            for (var i = 0; i < x.Beduerfnisse.Count && i < e.Beduerfnisse.Count; i++)
                e.Setzen((Beduerfnis)i, x.Beduerfnisse[i]);
            _einwohner.Add(e);
        }
        _haeuser.Clear();
        _haeuser.AddRange(s.Haeuser);
        if (_gegruendet && _haeuser.Count == 0)
            HaeuserNachruesten();
        MarktSetzen(s.EinkaufErwartetImMarkt); // der Faktor steckt nicht im Marktstand-Spielstand – aus Ring und Üblichem neu setzen
        Torwache.Wiederherstellen(s.Torwache, _gegruendet, _w.Uhr.Jahr);
        Hafenarbeit.Wiederherstellen(_w.Uhr, _einwohner);
    }

    /// <summary>Spielstand aus der Zeit vor den Wohnhäusern: Häuser jetzt verteilen (einmalig, danach wie immer).</summary>
    private void HaeuserNachruesten()
    {
        HaushalteBilden(plan: null);
        foreach (var e in _einwohner.Where(e => e.Herkunft == Herkunft.Ratsherr))
            e.Wohnhaus = NeuesHaus(Hausart.Ratsherrenhaus);
        foreach (var e in _einwohner.Where(e => e.Herkunft == Herkunft.Kandidat))
        {
            var buerger = e.Rolle == Daten.RolleKandidatAbBuerger;
            e.Wohnhaus = HausFuer(buerger ? Hausart.Buergerhaus : Hausart.Wohnhaus, int.TryParse(e.Quelle, out var n) ? n : e.Nummer);
        }
        foreach (var e in _einwohner.Where(e => e.Ort == Stadtort.Heim))
            e.Haus = e.Wohnhaus;
    }
}

/// <summary>Die Einwohnerschaft im Spielstand.</summary>
public sealed record EinwohnerschaftStand
{
    public long ZufallWuerfe { get; init; }
    /// <summary>Würfe des Generators der nicht zählenden Einwohner (Bürgerdichte; null = 0, auch in älteren Spielständen).</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public long? ZufallExtraWuerfe { get; init; }
    public bool Gegruendet { get; init; }
    public int NaechsteNummer { get; init; } = 1;
    public int Verstorben { get; init; }
    public int Zugezogen { get; init; }
    /// <summary>Wohnhäuser (leer in Spielständen von vor den Häusern – dann werden sie beim Laden verteilt).</summary>
    public List<Stadthaus> Haeuser { get; init; } = new();
    /// <summary>Üblich Einkehrende je Uhrzeit 0–23 (leer in älteren Spielständen).</summary>
    public List<double> EinkehrErwartet { get; init; } = new();
    public double MesseErwartet { get; init; }
    public int BetendeHeute { get; init; }
    /// <summary>Einkaufende je Stunde der letzten 19 Stunden (Ring) – leer in älteren Spielständen.</summary>
    public List<int> Einkaeufe { get; init; } = new();
    public int EinkaufFach { get; init; }
    /// <summary>Warenkorb je Stunde der letzten 19 Stunden (Ring, Schlüssel „Beruf|Preisklasse“) – null ohne Warenkorb oder in älteren Spielständen.</summary>
    public List<Dictionary<string, double>>? Warenkorb { get; init; }
    public double EinkaufErwartet { get; init; }
    /// <summary>
    /// Das Übliche, mit dem der Faktor am Markt gerade gerechnet ist, wenn es vom jetzigen abweicht (zwischen dem Jahresende, das neu lernt,
    /// und der nächsten vollen Stunde); sonst null, auch in älteren Spielständen.
    /// </summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public double? EinkaufErwartetImMarkt { get; init; }
    /// <summary>Wie oft das Übliche gelernt wurde: 24 Uhrzeiten der Schänke, dann Messe, dann Markt.</summary>
    public List<int> Gelernt { get; init; } = new();
    /// <summary>Üblich Passanten je Uhrzeit 0–23 und wie oft gelernt (leer in älteren Spielständen).</summary>
    public List<double> PassantenErwartet { get; init; } = new();
    public List<int> PassantenGelernt { get; init; } = new();
    public List<EinwohnerStand> Einwohner { get; init; } = new();
    /// <summary>Die Torwächter (null ohne Torwache und in Spielständen von vor der Torwache).</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public TorwacheStand? Torwache { get; init; }
}

public sealed record EinwohnerStand
{
    public int Nummer { get; init; }
    public Herkunft Herkunft { get; init; }
    public string Quelle { get; init; } = "";
    public string Vorname { get; init; } = "";
    public string Familienname { get; init; } = "";
    public Volk Volk { get; init; }
    public Geschlecht Geschlecht { get; init; }
    public int Geburtsjahr { get; init; }
    public Konfession Glaube { get; init; }
    public string Rolle { get; init; } = "";
    public Handlung Handlung { get; init; }
    public Stadtort Ort { get; init; }
    public string? Betrieb { get; init; }
    public int Haus { get; init; }
    public string? Stelle { get; init; }
    public int Wohnhaus { get; init; }
    public Weg? Weg { get; init; }
    public string? Stammschaenke { get; init; }
    public string? Stammkirche { get; init; }
    /// <summary>Passant für die Taschendiebe nach der Rechnung ohne Tagesplan (null ohne Tagesplan und in Spielständen von vor dem Tagesplan).</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public bool? PassantOhnePlan { get; init; }
    /// <summary>False, wenn er nicht für die Wirtschaft zählt (Bürgerdichte); null = zählt (auch in älteren Spielständen).</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public bool? Wirtschaft { get; init; }
    /// <summary>Dringlichkeit je Bedürfnis in der Reihenfolge von <see cref="Beduerfnis"/>.</summary>
    public List<double> Beduerfnisse { get; init; } = new();
}
