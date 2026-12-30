using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Gauner;
using Reichsgilde.Core.Gesundheit;
using Reichsgilde.Core.Justiz;
using Reichsgilde.Core.Politik;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Ki;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Die Wirtschaft der Reichsstadt: Markt, Betriebe, Konten und das geltende Fronstatut.
///
/// Ablauf:
///   • jede Spielminute während der Arbeitszeit (Standard 08:00–20:00) arbeiten alle Betriebe,
///   • jede Spielminute fahren die Karren (auch nachts – ins Umland aber nur, wenn erlaubt),
///   • jede volle Spielstunde rückt das Markt-Fenster weiter,
///   • am Jahresende werden Löhne, Unterhalt und Pacht fällig, und Unfreie können ausbrechen.
///
/// Alle Zufallsereignisse kommen aus EINEM Zufallsgenerator mit festem Startwert.
/// Gleicher Startwert + gleiche Eingaben = exakt gleicher Spielverlauf.
/// Das ist die Voraussetzung für Multiplayer und für reproduzierbare Tests.
/// </summary>
public sealed partial class Stadtwirtschaft
{
    private readonly List<Betrieb> _betriebe = new();
    private readonly List<Konto> _konten = new();
    private Zufallsquelle _zufall;
    private Zufallsquelle _reihenfolge;
    private readonly List<Karren> _alleKarren = new();
    private readonly List<KiRivale> _rivalen = new();

    /// <summary>Der eine Zufallsgenerator der Wirtschaft (nur intern, damit niemand die Reihenfolge stört).</summary>
    internal Zufallsquelle Zufall => _zufall;

    /// <summary>Fehler der Zuhörer unserer Ereignisse: aufgefangen, bis die Minute bzw. der Befehl zu Ende gerechnet ist.</summary>
    internal Mehrspieler.Zuhoererfehler Zuhoerer { get; } = new();

    /// <summary>Eine Meldung ohne Art (die Stelle meldet noch nur Text): <see cref="Meldungsart.Sonstiges"/>.</summary>
    internal void Melden(string meldung) => Melden(new Meldung(Meldungsart.Sonstiges, meldung));

    /// <summary>
    /// Eine Meldung mit Art, Betroffenem und Ort. <paramref name="haus"/> fehlt, wird das Haus des <paramref name="betrieb"/>s genommen.
    /// Ort: der Betrieb, sonst das Gebäude der Karte (<paramref name="gebaeude"/>, mit Lage), sonst mit <paramref name="wohnhaus"/> das Wohnhaus des Hauses.
    /// <paramref name="geheimnis"/>: die Art des Geheimnisses, von dem die Meldung handelt (<see cref="Wirtschaft.Meldung.GeheimnisArt"/>).
    /// </summary>
    internal void Melden(Meldungsart art, string text, Konto? haus = null, Dynastie.Person? person = null, Betrieb? betrieb = null,
        bool wohnhaus = false, Meldungswichtigkeit? wichtigkeit = null, bool vertraulich = false, Gefahren.Blitzziel? gebaeude = null,
        Geheimnisse.Geheimnisart? geheimnis = null)
    {
        haus ??= betrieb?.Konto ?? gebaeude?.Betrieb?.Konto ?? gebaeude?.Bewohner;
        betrieb ??= gebaeude?.Betrieb;
        var nummer = haus is null ? -1 : _konten.IndexOf(haus);
        Melden(new Meldung(art, text)
        {
            Wichtigkeit = wichtigkeit ?? Wirtschaft.Meldung.Vorgabe(art),
            Haus = nummer >= 0 ? nummer : null,
            Person = person?.Nummer,
            Ort = betrieb is not null ? Meldungsort.Betrieb : gebaeude is not null ? Meldungsort.Gebaeude : wohnhaus && nummer >= 0 ? Meldungsort.Wohnhaus : Meldungsort.Keiner,
            Ortsname = betrieb?.Name ?? gebaeude?.Kennung,
            X = gebaeude?.X,
            Z = gebaeude?.Z,
            Vertraulich = vertraulich && nummer >= 0,
            GeheimnisArt = geheimnis,
        });
    }

    /// <summary>Stempelt die Spielminute, legt die Meldung in den <see cref="Meldungsverlauf"/> und meldet sie (<see cref="Gemeldet"/>, dann <see cref="Meldung"/>).</summary>
    private void Melden(Meldung m)
    {
        m = m with { Minute = Uhr.VergangeneMinuten };
        _meldungsverlauf.Add(m);
        if (_meldungsverlauf.Count > MeldungsverlaufLaenge) _meldungsverlauf.RemoveAt(0);
        Zuhoerer.Rufen(Gemeldet, m);
        Zuhoerer.Rufen(Meldung, m.Text);
        Familien?.StressNachMeldung(m); // Stress (Teil 3b): Diebstahl, Feuer, Überfall gegen das Haus stehen hier schon mit Art und Haus
        Familien?.ChronikNachMeldung(m); // Hauschronik: ein Brand, der das Haus trifft (alles andere tragen die Stellen selbst ein)
    }

    /// <summary>So viele Meldungen behält der <see cref="Meldungsverlauf"/> (und der Spielstand): gut drei Spieljahre in Köln.</summary>
    public const int MeldungsverlaufLaenge = 500;

    private readonly List<Meldung> _meldungsverlauf = new();

    /// <summary>Für <see cref="Betrieb.Arbeitsminute"/>: ohne neue Hülle je Minute.</summary>
    private readonly Action<Betrieb, Meldungsart, string> _stillstandMelden;

    /// <summary>Die letzten <see cref="MeldungsverlaufLaenge"/> Meldungen aller Häuser, die älteste zuerst – mit dem Spielstand gespeichert.</summary>
    public IReadOnlyList<Meldung> Meldungsverlauf => _meldungsverlauf;

    /// <summary>Der Verlauf für den Spielstand (null, solange nichts gemeldet ist).</summary>
    internal List<MeldungStand>? MeldungenSichern() => _meldungsverlauf.Count == 0 ? null : _meldungsverlauf.Select(m => new MeldungStand
    {
        Art = m.Art, Text = m.Text, Minute = m.Minute, Wichtigkeit = m.Wichtigkeit, Haus = m.Haus, Person = m.Person, Ort = m.Ort, Ortsname = m.Ortsname,
        X = m.X, Z = m.Z, Vertraulich = m.Vertraulich, GeheimnisArt = m.GeheimnisArt,
    }).ToList();

    /// <summary>Stellt den Verlauf aus dem Spielstand her (nach den Konten). Unbekannte Kontonummern werden zu „kein Haus“; mehr als die Länge: die neuesten.</summary>
    internal void MeldungenWiederherstellen(IReadOnlyList<MeldungStand>? stand)
    {
        _meldungsverlauf.Clear();
        if (stand is null) return;
        foreach (var s in stand.Skip(Math.Max(0, stand.Count - MeldungsverlaufLaenge)))
            _meldungsverlauf.Add(new Meldung(s.Art, s.Text ?? "")
            {
                Minute = s.Minute, Wichtigkeit = s.Wichtigkeit, Haus = s.Haus is int h && h >= 0 && h < _konten.Count ? h : null, Person = s.Person,
                Ort = s.Ort, Ortsname = s.Ortsname, X = s.X, Z = s.Z, Vertraulich = s.Vertraulich, GeheimnisArt = s.GeheimnisArt,
            });
    }

    /// <summary>Nach dem Laden des Verlaufs: Spielstände von vor der Hauschronik ergänzen sie aus ihm (soweit er reicht).</summary>
    internal void ChronikNachDemLaden() => Familien.ChronikAusVerlaufErgaenzen();

    /// <summary>Das betroffene Haus einer Meldung (null: keines oder unbekannt).</summary>
    public Konto? HausVon(Meldung m) => m.Haus is int i && i >= 0 && i < _konten.Count ? _konten[i] : null;

    /// <summary>Die betroffene Person einer Meldung (null: keine, oder sie steht nicht mehr im Familienbuch).</summary>
    public Dynastie.Person? PersonVon(Meldung m) => m.Person is int n ? Familien.PersonNummer(n) : null;

    public Wirtschaftsdaten Daten { get; }
    public Markt Markt { get; }
    public Fronstatut Statut { get; private set; }
    public IReadOnlyList<Betrieb> Betriebe => _betriebe;
    public IReadOnlyList<Konto> Konten => _konten;

    /// <summary>Der Stadtrat mit Ämtern, Wahlen und Abstimmungen.</summary>
    public Stadtrat Rat { get; }

    /// <summary>Die Stadtkasse: Stand, Einnahmen und Ausgaben, Steuersatz (PR #200).</summary>
    public Politik.Stadtkasse Kasse { get; }

    /// <summary>Anträge zu Steuer, Bau und Fest; Bauvorhaben und Fest der Stadt (PR #200).</summary>
    public Politik.Ratsantraege Ratsantraege { get; }

    /// <summary>Die Befugnisse der Ämter (PR #200).</summary>
    public Politik.Amtsbefugnisse Befugnisse { get; }

    /// <summary>
    /// Der geltende Steuersatz auf alle Umsätze (0,05 = 5 %) samt Feuersteuer (<see cref="Politik.Stadtkasse.Feuersteuer"/>) – ohne Stadtkasse
    /// <c>allgemein.umsatzsteuer</c>.
    /// </summary>
    public double Umsatzsteuer => Kasse.Umsatzsteuer + Kasse.Feuersteuer;

    /// <summary>Steuersatz auf Verkäufe dieses Hauses am Markt (der Marktmeister zahlt weniger).</summary>
    public double SteuersatzMarkt(Konto konto) => Befugnisse.SteuersatzMarkt(konto);

    /// <summary>Familien der Häuser und die Heiratskandidaten der Stadt.</summary>
    public Familienbuch Familien { get; }

    /// <summary>Was die wichtigen Personen voneinander halten, und die Aktivitäten (Charaktersystem Teil 2, PR #231).</summary>
    public Meinungswesen Meinungen { get; }

    /// <summary>Geheimnisse (Charaktersystem Teil 3c): Ehebruch, Ketzerei, Schulden, Mord – entdecken, erpressen, anzeigen, bloßstellen.</summary>
    public Geheimnisse.Geheimniswesen Geheimnisse { get; }

    /// <summary>Das Stadtgericht: Spuren, Spitzel, Beweise und Anklagen.</summary>
    public Stadtgericht Justiz { get; }

    /// <summary>Die Unterwelt: Hinterzimmer, Hinterhalte, Erpresserbriefe.</summary>
    public Unterwelt Gauner { get; }

    /// <summary>Taschendiebe, Einbruch, Auskundschaften, Schutzgeld und Entführung – die Leute des Diebes.</summary>
    public Diebeswesen Diebe { get; }

    /// <summary>Sold, Patrouille, Wachturm, Razzia, Kopfgeld und Geleitschutz – die Wache des Gardisten.</summary>
    public Ordnung.Wachwesen Wache { get; }

    /// <summary>Kasse, Wechsel und Kredite der Geldleiher.</summary>
    public Bank.Bankwesen Bank { get; }

    /// <summary>Düfte mit Wirkung (Moschus, Zwietracht, Heiligenduft) und Giftdolche – Waren des Parfumeurs.</summary>
    public Duft.Duftwesen Duft { get; }

    /// <summary>Konfessionen, Glaubensnähe im Rat, Bekehrung und Stadtglaube.</summary>
    public Glaube.Glaubenswesen Glaube { get; }

    /// <summary>Wohnhäuser der Häuser (Stufe, Ausbau, Unterhalt, Pflicht für den Stand).</summary>
    public Wohnen.Wohnungswesen Wohnen { get; }

    /// <summary>Grundstücke, Leerstand kaufen und abreißen, Neubau von Wohnhäusern und Werkstätten (braucht die <see cref="Karte"/>).</summary>
    public Bauen.Bauwesen Bauen { get; }

    /// <summary>Das Würfeln um die Startplätze und das Setzen reihum (null: ohne Würfeln begonnen, oder nach dem Setzen geladen).</summary>
    public Partie.Startreihenfolge? Startreihenfolge { get; internal set; }

    /// <summary>Würfeln oder setzen die Häuser noch? Dann läuft keine Zeit.</summary>
    public bool StartreihenfolgeOffen => Startreihenfolge is { Phase: not Partie.Startphase.Fertig };

    /// <summary>Belag der Wege: Austritt, Verfall, Bauaufträge, Pflaster des Stadtrats (braucht die <see cref="Karte"/> und „wegebau“).</summary>
    public Bauen.Wegebau Wegebau { get; }

    /// <summary>Schiffe der Häuser, ihre Fahrten zu den fernen Städten am Fluss und deren Märkte (braucht die <see cref="Karte"/> mit Hafen und „schiffshandel“).</summary>
    public Schiffahrt Schiffahrt { get; }

    /// <summary>Folgen der Jahreszeit: Winter, Eis auf dem Fluss, Ernte, Schlamm, Festmärkte (Abschnitt „jahreszeiten“, Datenversion 69).</summary>
    public Jahreszeitenwesen Jahreszeiten { get; }

    /// <summary>Erntejahr und Teuerung: Güte jeder Ernte, Ansage ein Jahr vorher, Preis der Getreidewaren (Abschnitt „ernte“, Datenversion 91).</summary>
    public Erntewesen Ernte { get; }

    /// <summary>Lagen aller Rohstoffquellen, die Ernte zuerst: Preis der Waren, Ertrag der eigenen Umlandbetriebe (Abschnitt „lagen“, Datenversion 92).</summary>
    public Lagenwesen Lagen { get; }

    /// <summary>„Härte der Zeit“ der Partie (aus den <see cref="Partie.Partieeinstellungen"/>): wie oft und wie stark gute und schlechte Ernten kommen.</summary>
    public HaerteDerZeit HaerteDerZeit { get; init; } = HaerteDerZeit.Ueberliefert;

    /// <summary>Die Klappbrücke über den Rhein: offen für das Zierschiff, Karren darüber warten (Abschnitt „logistik.klappbruecke“, Datenversion 90).</summary>
    public Klappbruecke Klappbruecke { get; }

    /// <summary>Die Karte der Stadt: Wege, Bauzonen, feste Bauten, Wohnhausplätze (null: ohne Karte – dann wird nicht gebaut).</summary>
    public Bauen.Stadtkarte? Karte { get; private set; }

    /// <summary>
    /// Legt die Karte der Stadt fest (einmal, gleich nach dem Erzeugen). Wo die Häuser wohnen und arbeiten, sagt die Karte nicht mehr
    /// (15.11.2026, „nur noch Bauzonen“): Das lost der Aufbau der Partie in den Bauzonen (<see cref="Partie.Startortlos"/>).
    /// </summary>
    public void KarteSetzen(Bauen.Stadtkarte karte)
    {
        if (Karte is not null) throw new InvalidOperationException("Die Karte der Stadt steht schon fest.");
        Karte = karte;
        karte.KlappbrueckeSetzen(Daten.Logistik.Klappbruecke?.Gewaesser);
        // Einebnung unter gebauten Häusern (nur Darstellung), dazu die Häuser der Zeilen: Kulissen und Einwohnerhäuser standen bis Datenversion 101 in der Karte
        karte.BauflaechenSetzen(() => Bauen.Grundstuecke.Select(g => Bauen.Flaeche(g).Ecken())
            .Concat(Bauen.Zeilenplaetze.Where(p => p.Zustand != Reichsgilde.Core.Bauen.Zeilenzustand.Frei).Select(p => p.Flaeche.Ecken())));
        Kasse.KarteGesetzt(karte.Kennung);
    }

    /// <summary>Völkerbonus als Faktor auf die Leistung: 1 + Bonus des Berufs für das Volk des Oberhaupts (1 ohne Familie).</summary>
    public double VolksFaktor(Konto konto, string beruf) => 1 + VolksBonus(konto, beruf);

    /// <summary>Völkerbonus (0,05 = +5 %) für das Volk des Oberhaupts in diesem Beruf.</summary>
    public double VolksBonus(Konto konto, string beruf) =>
        Familien.Von(konto) is { } f && Daten.Berufe.TryGetValue(beruf, out var b) ? b.Voelker.GetValueOrDefault(f.Oberhaupt.Volk) : 0;

    /// <summary>Was eine Arbeitsminute in einem Betrieb ohne Ware wert ist (Dieb: Beute, Gardist: Sold nach Steuer).</summary>
    public double WertOhneWare(BetriebsartDaten d) =>
        Diebe.IstAktiv && d.Beruf == Diebe.Daten.Beruf ? Diebe.WertJeMinute(d.Stufe)
        : Wache.IstAktiv && d.Beruf == Wache.Daten.Beruf ? Wache.WertJeMinute(d.Stufe)
        : Bank.IstAktiv && d.Beruf == Bank.Daten.Beruf ? Bank.WertJeMinute(d.Stufe)
        : 0;

    /// <summary>Krankheiten, Pest, Medicus und Hausapotheke.</summary>
    public Gesundheitswesen Gesundheit { get; }

    /// <summary>Das Entwicklerfenster: Sperre, Kennzeichen „mit Entwicklerhilfe“ und die <see cref="Entwickler.EntwicklerBefehl"/>e.</summary>
    public Entwickler.Entwicklerhilfe Entwicklerhilfe { get; }

    /// <summary>Gäste und Ausschank der Wirtshäuser, Barde, Würfeltisch, Stammtisch.</summary>
    public Gastwirtschaft Gastwirtschaft { get; }

    /// <summary>Werkstatt wie in Gilde 1: Arbeiter mit eigener Ware, Lohnstufen, Prämie, Laune, Unfälle, Beförderung und Einrichtung.</summary>
    public Werkstattwesen Werkstaetten { get; }

    /// <summary>Personal wie in Gilde 1 (PR #224): Laufbahnen, Beförderung, Vorarbeiter mit Eigenschaft, Name und Aussehen der Arbeiter.</summary>
    public Personalwesen Personal { get; }

    /// <summary>Messe und Kollekte, Ablass, Beichte, Lehr- und Hetzschriften.</summary>
    public Kirche.Kirchenwesen Kirchenwesen { get; }

    /// <summary>Der Stadt-Dom als Amt auf Zeit: der Domprediger (Datenversion 86; ohne <c>kirche.dom</c> kein Amt).</summary>
    public Kirche.Domamt Domamt { get; }

    /// <summary>Die Einwohner der Stadt – Bürger-KI (Bereich Spiel-KI). Ohne Abschnitt „buerger" leer.</summary>
    public Buerger.Einwohnerschaft Einwohnerschaft { get; }

    /// <summary>Blitzschlag im Gewitter: Einschlag, Brand, Übersprung und Schaden (braucht die <see cref="Karte"/> und „blitz“).</summary>
    public Gefahren.Blitzwesen Blitz { get; }

    /// <summary>Entscheidungen (Benachrichtigungen Stufe 3): offene Fragen an die Häuser der Menschen mit Frist und Voreinstellung.</summary>
    public Entscheidungen.Entscheidungswesen Entscheidungen { get; }

    /// <summary>Das laufende Spieljahr (das Jahr der laufenden Jahresrechnung).</summary>
    public int Jahr => _konten.Count > 0 ? _konten[0].Laufend.Jahr : Spielzeit.StartJahr;

    /// <summary>Konten, die von der KI geführt werden.</summary>
    public IReadOnlyList<KiRivale> Rivalen => _rivalen;

    /// <summary>Meldungen für den Spieler (Ausbrüche, Entlassungen …) – nur der Text; mit Art, Haus und Ort: <see cref="Gemeldet"/>.</summary>
    public event Action<string>? Meldung;

    /// <summary>Jede Meldung mit Art, Betroffenem und Ort (Benachrichtigungen Stufe 2) – kommt unmittelbar vor <see cref="Meldung"/> mit demselben Text.</summary>
    public event Action<Meldung>? Gemeldet;

    /// <summary>Ein Konto ist bankrott gegangen (nach der Jahresabrechnung).</summary>
    public event Action<Konto>? Bankrott;

    /// <summary>
    /// Ruft der Kern direkt auf (kein Ereignis der Oberfläche), gleich nachdem ein Haus bankrott ging oder erlosch: Die <see cref="Simulation"/> prüft,
    /// ob die Partie damit endet (<see cref="Simulation.EndetOhneMenschen"/>).
    /// </summary>
    internal Action<Konto>? Ausgeschieden { get; set; }

    /// <summary>Ein Konto hat eine Werkstatt gekauft oder eine Grube gepachtet (Gegenstück: <see cref="BetriebAbgegeben"/>).</summary>
    public event Action<Betrieb>? BetriebErworben;

    /// <summary>Ein Konto ist in einen höheren Stand aufgestiegen.</summary>
    public event Action<Konto, StandDaten>? Aufgestiegen;

    // ── Stände ──────────────────────────────────────────────────────────────

    /// <summary>Der aktuelle Stand eines Kontos.</summary>
    public StandDaten StandVon(Konto konto) => Daten.Staende[Math.Clamp(konto.Stand, 0, Daten.Staende.Count - 1)];

    /// <summary>Der nächsthöhere Stand oder null, wenn das Konto ganz oben ist.</summary>
    public StandDaten? NaechsterStand(Konto konto) =>
        konto.Stand + 1 < Daten.Staende.Count ? Daten.Staende[konto.Stand + 1] : null;

    /// <summary>
    /// Rangliste: höherer Stand vor niedrigerem, innerhalb eines Standes nach Reinvermögen.
    /// Bankrotte und erloschene Häuser stehen am Ende.
    /// </summary>
    public IReadOnlyList<Konto> Rangliste => _konten
        .OrderBy(k => !k.IstAktiv)
        .ThenByDescending(k => k.Stand)
        .ThenByDescending(k => k.Reinvermoegen)
        .ThenBy(k => k.Inhaber, StringComparer.Ordinal)
        .ToList();

    /// <summary>Die Uhr der Simulation (für Befehle, die von der Uhrzeit abhängen – etwa die Marktzeiten).</summary>
    public Spielzeit Uhr { get; internal set; } = new();

    // ── Handel von Hand ─────────────────────────────────────────────────────

    /// <summary>Faktor auf den Marktpreis beim Einkauf von Hand: Händlerspanne × Verhandeln.</summary>
    public double HandKaufFaktor(Konto konto) => (1 + (Daten.Handel?.Aufschlag ?? 0)) * Familien.EinkaufsFaktor(konto);

    /// <summary>Was ein Einkauf von Hand jetzt kosten würde (jedes Stück hebt den Preis).</summary>
    public double HandKaufpreis(Konto konto, string ware, int stueck, double anteil = 1) => Markt[ware].HandKaufpreis(stueck, HandKaufFaktor(konto), anteil: anteil);

    /// <summary>
    /// Wann käme dieser Karren am Markt an, wenn er jetzt losführe? (Uhrzeit in Minuten nach Mitternacht; die Fahrzeit hängt an seiner Art und
    /// daran, ob er jetzt zum Hafen führe, <see cref="FahrzeitBeiAbfahrt"/>)
    /// </summary>
    public int AnkunftAmMarkt(Karren karren) => Uhr.UhrzeitInMinuten + FahrzeitBeiAbfahrt(karren);

    /// <summary>Was dieser Karren beim Verkauf bringt: Kaufpreis × <c>logistik.karrenVerkaufAnteil</c> (PR #205); der Startkarren (<see cref="Karren.Startkarren"/>) nichts.</summary>
    public double KarrenErloes(Karren karren) => karren.Startkarren ? 0 : karren.Daten.Preis * Daten.Logistik.KarrenVerkaufAnteil;

    /// <summary>
    /// Warum dieser Betrieb keinen weiteren Karren bekommt – oder null: Er hat schon so viele, wie sein Arbeitsort erlaubt
    /// (<see cref="LogistikDaten.HoechstKarren"/>, Datenversion 66: Werkstatt 3, Umland 5). Das Geld prüft der Kauf selbst.
    /// </summary>
    public string? KarrenKaufVerboten(Betrieb betrieb) =>
        Daten.Logistik.HoechstKarren(betrieb.Ort) is { } n && betrieb.Karren.Count >= n
            ? $"{betrieb.Name} hat schon {Zahlenformat.Ganz(betrieb.Karren.Count)} Karren – mehr als {Zahlenformat.Ganz(n)} sind {(betrieb.Ort == Arbeitsort.Umland ? "im Umland" : "in der Stadt")} nicht erlaubt."
            : null;

    /// <summary>Warum dieses Haus den Karren Nr. <paramref name="karrenNr"/> (ab 0) dieses Betriebs nicht verkaufen kann – oder null.</summary>
    public string? KarrenVerkaufVerboten(Konto konto, Betrieb betrieb, int karrenNr)
    {
        if (betrieb.Konto != konto) return $"{betrieb.Name} gehört nicht {konto.Inhaber}.";
        if (karrenNr < 0 || karrenNr >= betrieb.Karren.Count) return $"{betrieb.Name} hat keinen Karren Nr. {karrenNr + 1}.";
        var karren = betrieb.Karren[karrenNr];
        if (karren.Zustand != KarrenZustand.AmBetrieb)
            return $"{karren.Name} {WoIstKarren(karren)} – verkaufen geht erst, wenn er wieder am Betrieb steht.";
        // Die Ladung kommt ins Lager, und dort muss sie hineinpassen (KF-10): Ein verkaufter Karren kann keinen Rest behalten.
        var lager = karren.StandortVon(this) ?? betrieb;
        if (karren.OhneLagerplatz(lager) is { Count: > 0 } rest)
            return $"Erst Platz im Lager von {lager.Name} schaffen: {WarenText(rest)} von {karren.Name} passen nicht hinein.";
        return null;
    }

    /// <summary>Für Ablehnungen: Wo ist ein Karren, der nicht am Betrieb steht? Am Handelsort wie auf der Karte, sonst unterwegs.</summary>
    private string WoIstKarren(Karren karren) => karren.Verweilt(Uhr) ? $"lädt am {karren.Handelsort}"
        : karren.Zustand == KarrenZustand.AmMarkt ? $"steht am {karren.Handelsort}" : "ist unterwegs";

    /// <summary>
    /// Die Posten eines Handelsauftrags (Menge über 0), ordinal nach der Ware: Welcher Fehler zuerst gemeldet wird und die Geldsummen (letzte Stelle)
    /// hängen so nicht an der Reihenfolge, in der die Oberfläche oder das Netz die Waren einträgt.
    /// </summary>
    private static List<KeyValuePair<string, int>> Auftragsposten(IReadOnlyDictionary<string, int> waren) =>
        waren.Where(x => x.Value > 0).OrderBy(x => x.Key, StringComparer.Ordinal).ToList();

    /// <summary>Warum dieser Handelsauftrag nicht geht – oder null.</summary>
    /// <param name="vormerken">Für einen Karren, der unterwegs ist: Zustand und Marktzeit werden erst beim Start geprüft.</param>
    public string? HandelsauftragVerboten(Betrieb betrieb, int karrenNr, IReadOnlyDictionary<string, int> verkauf, IReadOnlyDictionary<string, int> kauf,
        bool vormerken = false)
    {
        if (Daten.Handel is not { } h) return "In dieser Stadt wird nicht von Hand gehandelt.";
        if (karrenNr < 0 || karrenNr >= betrieb.Karren.Count) return $"{betrieb.Name} hat keinen Karren Nr. {karrenNr + 1}.";
        var karren = betrieb.Karren[karrenNr];
        if (VerwalterhandelVerboten(betrieb.Konto) is { } selbst) return selbst;
        if ((karren.Zustand != KarrenZustand.AmBetrieb || karren.Buchung is not null) && !vormerken) return $"{karren.Name} {WoIstKarren(karren)} – erst wenn er wieder am Betrieb steht.";
        // Er lädt am Heimatbetrieb: Von einem anderen Betrieb aus spränge er samt Ladung ohne Fahrt heim
        if (karren.StandortBetrieb is { } dort) return $"{karren.Name} steht an {dort} – erst wenn er wieder an {betrieb.Name} steht.";
        var verkaufen = Auftragsposten(verkauf);
        var kaufen = Auftragsposten(kauf);
        if (verkaufen.Count == 0 && kaufen.Count == 0) return "Der Auftrag ist leer.";
        if (verkauf.Concat(kauf).Any(x => x.Value < 0)) return "Mengen dürfen nicht negativ sein.";
        foreach (var (ware, stueck) in verkaufen)
            if (betrieb.ImLager(ware) < stueck) return $"Im Lager liegen nur {betrieb.ImLager(ware)} {ware}.";
        foreach (var (ware, _) in kaufen)
            if (Markt.Staende.All(s => s.Ware != ware)) return $"Auf dem Markt gibt es keine Ware „{ware}“.";
        // als long: Eine riesige Menge darf nicht überlaufen, sonst käme sie bis zur Preisrechnung (Stück für Stück)
        long Flaechen(IEnumerable<KeyValuePair<string, int>> teil) => teil.Sum(x => (x.Value - 1L) / karren.Daten.KapazitaetJeSorte + 1);
        var fasst = $"{karren.Name} fasst {karren.Daten.Sorten} × {karren.Daten.KapazitaetJeSorte} Stück (je Ladefläche eine Ware).";
        if (Flaechen(verkaufen) > karren.Daten.Sorten) return "Zu viel zum Verkaufen: " + fasst;
        if (Flaechen(kaufen) > karren.Daten.Sorten) return "Zu viel zum Einkaufen: " + fasst;
        // Liegt noch ein Rest auf dem Karren, für den das Lager keinen Platz hat, fährt er hin und zurück mit (KF-10): Verkauft wird nur, was bestellt ist.
        // Beim Vormerken ist die Ladung noch offen; geprüft wird sie beim Start.
        if (!vormerken && karren.OhneLagerplatz(betrieb) is { Count: > 0 } rest)
        {
            long MitRest(IEnumerable<KeyValuePair<string, int>> teil) => Flaechen(rest.Concat(teil).GroupBy(x => x.Key, StringComparer.Ordinal)
                .Select(x => new KeyValuePair<string, int>(x.Key, (int)Math.Min(int.MaxValue, x.Sum(y => (long)y.Value)))));
            if (MitRest(verkaufen) > karren.Daten.Sorten || MitRest(kaufen) > karren.Daten.Sorten) return $"{karren.Name} hat noch {WarenText(rest)} geladen, für die im Lager kein Platz ist. {fasst}";
        }
        foreach (var (ware, stueck) in kaufen)
        {
            var danach = (long)betrieb.ImLager(ware) + (vormerken ? 0 : karren.Ladung.GetValueOrDefault(ware)) - verkauf.GetValueOrDefault(ware) + stueck;
            if (danach > betrieb.LagerKapazitaetJeWare)
                return $"Das Lager fasst nur {betrieb.LagerKapazitaetJeWare} {ware} – danach wären es {danach}.";
        }
        if (!vormerken && HinfahrtBrauchtBuchung(karren))
        {
            // Karte mit Ringfahrbahn: Es zählt die gebuchte Ankunft, sie muss in der Marktzeit desselben Tages liegen.
            if (HinfahrtSuchen(karren, Uhr.VergangeneMinuten) is not var (hinZiel, suche)) return $"Für {karren.Name} ist an keinem Markt ein Halt frei.";
            var an = suche.Buchung?.Ankunft ?? Uhr.VergangeneMinuten + (WegOhneHalt(karren, Fahrziel.Betrieb(betrieb), hinZiel) is { } w ? Reisezeit(w, karren) : 0);
            var um = new Spielzeit(an).UhrzeitInMinuten;
            if (an / Spielzeit.MinutenProTag != Uhr.VergangeneMinuten / Spielzeit.MinutenProTag || um < h.MarktVon * 60 || um > h.MarktBis * 60)
                return $"Der Markt hat von {Zahlenformat.Ganz(h.MarktVon)} bis {Zahlenformat.Ganz(h.MarktBis)} Uhr offen – der Karren käme {UmText(an, Uhr.VergangeneMinuten)} an.";
            vormerken = true; // die Marktzeit ist damit geprüft
        }
        var ankunft = AnkunftAmMarkt(karren);
        if (!vormerken && (ankunft < h.MarktVon * 60 || ankunft > h.MarktBis * 60))
            return $"Der Markt hat von {h.MarktVon} bis {h.MarktBis} Uhr offen – der Karren käme um {ankunft / 60:00}:{ankunft % 60:00} an.";
        var kosten = kaufen.Sum(x => HandKaufpreis(betrieb.Konto, x.Key, x.Value));
        var konto = betrieb.Konto;
        var erloes = verkaufen.Sum(x => Markt[x.Key].Preis * x.Value);
        if (!konto.Deckt(kosten, erloes))
            return $"Die Einkäufe kosten etwa {Zahlenformat.Ganz(kosten)} {Daten.Allgemein.Waehrung} – so viel habt ihr nicht.";
        if (konto.Vermoegen + erloes < 0 && verkaufen.Count > 0)
        {
            // Bleibt nach dem Verkauf eine Schuld (nur ohne Zukauf erlaubt), muss der Erlös dieser Fahrt ihr Geleit decken (SV-1). Alles andere gilt wie bisher.
            var geleit = Wache.EskorteVerfuegbar(karren.Eskorte) ? Daten.Logistik.Eskorten[karren.Eskorte].KostenJeFahrt : 0;
            var netto = verkaufen.Sum(x => KarrenErloes(karren, x.Key, x.Value)) * (1 - SteuersatzMarkt(konto));
            if (geleit > netto) return FahrtLohntNicht("Das Geleit kostet", geleit, netto);
        }
        return null;
    }

    /// <summary>Warum eine Verkaufsfahrt bei Schulden nicht geht: Sie brächte weniger ein, als sie kostet.</summary>
    internal string FahrtLohntNicht(string was, double kosten, double erloes) =>
        $"{was} etwa {Zahlenformat.Ganz(kosten)} {Daten.Allgemein.Waehrung}, der Erlös dieser Fahrt bringt nur etwa {Zahlenformat.Ganz(erloes)} – mit Schulden geht das nicht.";

    private Befehlsergebnis HandelsauftragAusfuehren(Betrieb betrieb, Handelsauftrag befehl)
    {
        // Ist der Karren unterwegs, wird der Auftrag vorgemerkt: Er startet, sobald der Karren zurück ist.
        var unterwegs = befehl.Karren >= 0 && befehl.Karren < betrieb.Karren.Count
            && (betrieb.Karren[befehl.Karren].Zustand != KarrenZustand.AmBetrieb || betrieb.Karren[befehl.Karren].Buchung is not null); // auch, wer auf seine Abfahrt wartet
        if (HandelsauftragVerboten(betrieb, befehl.Karren, befehl.Verkauf, befehl.Kauf, vormerken: unterwegs) is { } grund)
            return Befehlsergebnis.Abgelehnt(grund);
        var karren = betrieb.Karren[befehl.Karren];
        if (unterwegs)
        {
            var zurueck = karren.ZurueckEtwa(this);
            karren.Vormerkung = new Vormerkung(new Dictionary<string, int>(befehl.Verkauf), new Dictionary<string, int>(befehl.Kauf));
            return Befehlsergebnis.Ok($"{karren.Name} ist unterwegs – der Auftrag ist vorgemerkt und startet, sobald er zurück ist (etwa {AnText(zurueck, Uhr.VergangeneMinuten)}).");
        }
        return HandelsauftragStarten(betrieb, karren, befehl.Verkauf, befehl.Kauf);
    }

    /// <summary>Der Karren ist zurück: den vorgemerkten Auftrag starten – oder melden, warum er verfällt.</summary>
    internal bool VorgemerktenAuftragStarten(Karren karren, Vormerkung v)
    {
        var betrieb = karren.Heimat;
        var nr = betrieb.Karren.ToList().IndexOf(karren);
        if (!betrieb.Konto.IstAktiv) return false;
        if (HandelsauftragVerboten(betrieb, nr, v.Verkauf, v.Kauf) is { } grund)
        {
            Melden($"{karren.Name} ({betrieb.Name}): Der vorgemerkte Handelsauftrag verfällt – {grund}");
            return false;
        }
        Melden(HandelsauftragStarten(betrieb, karren, v.Verkauf, v.Kauf).Meldung);
        return true;
    }

    private Befehlsergebnis HandelsauftragStarten(Betrieb betrieb, Karren karren, IReadOnlyDictionary<string, int> verkauf, IReadOnlyDictionary<string, int> kauf)
    {
        var waehrung = Daten.Allgemein.Waehrung;
        // Was man kauft und nicht selbst verarbeitet, soll der Karren nicht gleich wieder verkaufen.
        var kaufen = Auftragsposten(kauf);
        var gehalten = kaufen.Where(x => !betrieb.Zutaten.ContainsKey(x.Key) && !betrieb.HaeltZurueck(x.Key)).Select(x => x.Key).ToList();
        foreach (var ware in gehalten) betrieb.Zurueckhalten(ware, true);
        var schaetzung = kaufen.Sum(x => HandKaufpreis(betrieb.Konto, x.Key, x.Value));
        karren.AuftragAnnehmen(verkauf, kauf, Uhr, this);
        var ankunft = karren.Buchung?.Ankunft ?? karren.Ankunft;
        var wartet = karren.Buchung is { Losgefahren: false } b ? $"wartet und fährt {UmText(b.Abfahrt, Uhr.VergangeneMinuten)}" : "fährt";
        return Befehlsergebnis.Ok($"{karren.Name} {wartet} mit dem Auftrag zum Markt (an {AnText(ankunft, Uhr.VergangeneMinuten)})." +
                                  (schaetzung > 0 ? $" Einkauf heute etwa {Zahlenformat.Ganz(schaetzung)} {waehrung}." : "") +
                                  (gehalten.Count > 0 ? $" {string.Join(", ", gehalten)} {(gehalten.Count == 1 ? "wird" : "werden")} im Lager zurückgehalten." : ""));
    }

    /// <summary>Arbeitsbeginn in Minuten nach Mitternacht (08:00).</summary>
    public const int Arbeitsbeginn = 8 * 60;

    public Stadtwirtschaft(Wirtschaftsdaten daten, Fronstatut statut, int zufallsstartwert)
    {
        Daten = daten;
        Statut = statut;
        _stillstandMelden = (b, art, text) => Melden(art, text, betrieb: b);
        Markt = new Markt(daten);
        _zufall = new Zufallsquelle(zufallsstartwert);
        // Eigener Generator nur für die Reihenfolge – so bleiben die Ereignis-Würfel unabhängig
        // davon, wie viele Karren es gibt.
        _reihenfolge = new Zufallsquelle(unchecked(zufallsstartwert * 31 + 7));
        Rat = new Stadtrat(this, daten.Politik);
        Kasse = new Politik.Stadtkasse(this, daten.Politik.Kasse);
        Ratsantraege = new Politik.Ratsantraege(this, daten.Politik);
        Befugnisse = new Politik.Amtsbefugnisse(this, daten.Politik.Befugnisse);
        Familien = new Familienbuch(this, daten.Dynastie, zufallsstartwert);
        Familien.LebenswirkungGeaendert += konto => { foreach (var b in _betriebe.Where(b => b.Konto == konto)) b.HauswirkungNeu(); };
        Entwicklerhilfe = new Entwickler.Entwicklerhilfe(this);
        Meinungen = new Meinungswesen(this, daten.Meinungen, zufallsstartwert);
        Geheimnisse = new Geheimnisse.Geheimniswesen(this, daten.Geheimnisse, zufallsstartwert); // nach Rat und Familien: Geheimnisse der Ratsherren zu Partiebeginn
        Justiz = new Stadtgericht(this, daten.Justiz, zufallsstartwert);
        Gauner = new Unterwelt(this, daten.Gauner, zufallsstartwert);
        Diebe = new Diebeswesen(this, daten.Dieb, zufallsstartwert);
        Wache = new Ordnung.Wachwesen(this, daten.Wache, zufallsstartwert);
        Bank = new Bank.Bankwesen(this, daten.Geldleiher, zufallsstartwert);
        Duft = new Duft.Duftwesen(this, daten.Parfum, zufallsstartwert);
        Glaube = new Glaube.Glaubenswesen(this, daten.Glaube, zufallsstartwert);
        Wohnen = new Wohnen.Wohnungswesen(this, daten.Wohnen);
        Bauen = new Bauen.Bauwesen(this, daten.Bauen);
        Wegebau = new Bauen.Wegebau(this, daten.Wegebau);
        Schiffahrt = new Schiffahrt(this, daten.Schiffshandel);
        Jahreszeiten = new Jahreszeitenwesen(this, daten.Jahreszeiten, zufallsstartwert);
        Ernte = new Erntewesen(this, daten.Ernte, daten.Lagen, zufallsstartwert);
        Lagen = new Lagenwesen(this, daten.Lagen, Ernte, zufallsstartwert);
        Klappbruecke = new Klappbruecke(this);
        Gesundheit = new Gesundheitswesen(this, daten.Gesundheit, zufallsstartwert);
        Gastwirtschaft = new Gastwirtschaft(this, daten.Gastwirtschaft);
        Werkstaetten = new Werkstattwesen(this, daten.Werkstatt, zufallsstartwert);
        Personal = new Personalwesen(this, daten.Personal);
        Kirchenwesen = new Kirche.Kirchenwesen(this, daten.Kirche, zufallsstartwert);
        Domamt = new Kirche.Domamt(this, daten.Kirche?.Dom);
        Einwohnerschaft = new Buerger.Einwohnerschaft(this, daten.Buerger, zufallsstartwert);
        Blitz = new Gefahren.Blitzwesen(this, daten.Blitz, zufallsstartwert);
        Entscheidungen = new Entscheidungen.Entscheidungswesen(this, daten.Entscheidungen);
    }

    // ── Einwohner und Nachfrage (PR #177) ───────────────────────────────────

    /// <summary>Häuser, die in der Stadt wirtschaften: im Spiel und mit mindestens einem Arbeiter.</summary>
    public int WirtschaftendeHaeuser => _konten.Count(k => k.IstAktiv && _betriebe.Any(b => b.Konto == k && b.Belegt > 0));

    /// <summary>Einwohner der Stadt nach <see cref="StadtDaten"/> (0 ohne Abschnitt „stadt“).</summary>
    public double Einwohner => Daten.Stadt?.Einwohner(WirtschaftendeHaeuser) ?? 0;

    /// <summary>
    /// Setzt den <see cref="Markt.Einwohnerfaktor"/> und die übrigen Marktfaktoren – sobald die Uhr auf einer neuen Minute steht (Ende von
    /// <see cref="Simulation.Tick"/>), nach dem Laden, nach einem Befehl zwischen zwei Minuten, der die Zahl der Häuser ändert (<see cref="Ausfuehren"/>:
    /// Entlässt eines die letzte Kraft, wohnen gleich weniger Leute in der Stadt), und noch einmal im Tick. So rechnen Befehle zwischen zwei Ticks in einer geladenen
    /// Partie wie im Original, auch in der ersten Minute des Jahres.
    /// </summary>
    internal void EinwohnerZaehlen()
    {
        Markt.Einwohnerfaktor = Daten.Stadt?.Faktor(WirtschaftendeHaeuser) ?? 1;
        Markt.Ratsfaktor = Ratsantraege.Nachfragefaktor; // größerer Marktplatz, Fest (PR #200)
        Jahreszeiten.MarktSetzen(); // Winter, Ernte, Festmarkt (Datenversion 69)
        Lagen.MarktSetzen(); // Lagen aller Rohstoffquellen auf ihre Waren, die Ernte zuerst (Datenversion 91/92)
        Schiffahrt.MarktSetzen(); // Landhandel, solange der Schiffshandel ruht (Datenversion 70)
    }

    /// <summary>
    /// Rechnet die Stadt gerade selbst (eine Minute, das Jahresende, die ersten Züge einer KI)? Dann zählt der Kern die Einwohner nicht
    /// nach den Befehlen der KI neu: Alle Häuser handeln in dieser Minute mit denselben Faktoren, und danach wird ohnehin gezählt. Zwischen zwei Minuten immer
    /// falsch, darum nicht im Spielstand.
    /// </summary>
    private bool _rechnetSelbst;

    /// <summary>Legt ein Konto an – mit dem Startvermögen aus den Daten oder einem eigenen (z. B. Schwierigkeitsgrad).</summary>
    /// <exception cref="ArgumentException">Wenn schon ein Haus so heißt: Befehle nennen Häuser beim Namen, bei zweien träfen sie immer das erste.</exception>
    public Konto KontoEroeffnen(string inhaber, int startjahr = Spielzeit.StartJahr, double? startvermoegen = null)
    {
        if (_konten.Any(k => k.Inhaber == inhaber)) throw new ArgumentException($"„{inhaber}“ heißt schon ein Haus dieser Stadt.");
        var konto = new Konto(inhaber, startvermoegen ?? Daten.Allgemein.Startvermoegen, startjahr) { Stadtkasse = Kasse.Buchen, FeuersteuerAnteil = () => Kasse.FeuersteuerAnteil };
        if (HatAktionspunkte)
            konto.Aktionspunkte.NeueRunde(AktionspunkteJeRunde, hoechstens: Daten.Aktionspunkte!.Hoechstens);
        _konten.Add(konto);
        return konto;
    }

    // ── Aktionspunkte ────────────────────────────────────────────────────────

    /// <summary>Gibt es in dieser Stadt Aktionspunkte? (Abschnitt „aktionspunkte" in wirtschaft.json)</summary>
    public bool HatAktionspunkte => Daten.Aktionspunkte is not null;

    /// <summary>Neue AP je Runde (= je Spieljahr) – aus den Partie-Einstellungen, von der Simulation gesetzt.</summary>
    public int AktionspunkteJeRunde { get; internal set; } = 4;

    /// <summary>Was ein Befehl an Aktionspunkten kostet (0 = frei) – ohne Ansehen des Hauses.</summary>
    public int ApKosten(Befehl befehl) =>
        Daten.Aktionspunkte is null ? 0 : befehl is Aktivitaet a ? Meinungen.ApKosten(a.Art)
        : befehl is GeheimnisNutzen g ? Geheimnisse.ApKosten(g.Nutzung) // je Nutzung aus "geheimnisse.ap" (Teil 3c)
        : Daten.Aktionspunkte.KostenFuer(befehl);

    /// <summary>
    /// Was ein Befehl dieses Haus kostet. Fast immer wie <see cref="ApKosten(Befehl)"/>; nur das Üben hängt
    /// davon ab, wie gut das Oberhaupt das Talent schon beherrscht.
    /// </summary>
    public int ApKosten(Konto konto, Befehl befehl)
    {
        if (befehl is TalentTrainieren t && Daten.Aktionspunkte is { } d && Familien.Von(konto) is { } f)
            return Familien.TrainingVerboten(konto, t.Talent) is null ? d.TrainingKostenFuer(f.Oberhaupt.TalentOhneZuege(t.Talent)) : 0; // abgelehnt wird es ohnehin – mit dem richtigen Grund
        if (befehl is MeisterpruefungAblegen m)
            return HatAktionspunkte && MeisterpruefungVerboten(konto, m.Beruf) is null ? NaechstePruefung(konto, m.Beruf)!.Ap : 0;
        if (befehl is BauBefehl && Bauen.StartwahlVon(konto) is not null) return 0; // Startform (Platz von Wohnhaus und Werkstatt wählen): kostenlos
        if (Befugnisse.OhneAktionspunkte(konto, befehl)) return 0; // Kämmerer: Steuersatz; Bürgermeister: ein Antrag im Jahr
        if (befehl is Aktivitaet aktivitaet && HatAktionspunkte) return Meinungen.ApKosten(konto, aktivitaet.Art); // Jagdgesellschaft (Lebensweise)
        return ApKosten(befehl);
    }

    /// <summary>Kann das Haus sich diesen Befehl an Aktionspunkten leisten?</summary>
    /// <summary>
    /// Wird der Befehl wegen fehlender Aktionspunkte abgelehnt? Genau die Sperre aus <see cref="Ausfuehren"/>: nur mit Kosten,
    /// nur für aktive Häuser, nicht im Kerker. <paramref name="kosten"/> = was der Befehl dieses Haus kostet.
    /// </summary>
    internal bool ApFehlen(Konto konto, Befehl befehl, out int kosten)
    {
        kosten = ApKosten(konto, befehl);
        return kosten > 0 && konto.IstAktiv && !konto.Aktionspunkte.Reicht(kosten)
               && !(Justiz.IstAktiv && Justiz.ImKerker(konto));
    }

    public bool ApReichen(Konto konto, Befehl befehl) => konto.Aktionspunkte.Reicht(ApKosten(konto, befehl));

    /// <summary>Neue Runde: Jedes Haus bekommt seine AP, höchstens bis zum Vorrat aus den Daten – der Rest verfällt.</summary>
    private void AktionspunkteVerteilen()
    {
        if (Daten.Aktionspunkte is not { } d) return;
        foreach (var konto in _konten.Where(k => k.IstAktiv))
            konto.Aktionspunkte.NeueRunde(AktionspunkteJeRunde, ApBonus(konto), d.Hoechstens);
    }

    /// <summary>So viele AP verfallen in der nächsten Runde, wenn das Haus bis dahin keine mehr ausgibt (Vorrat + neue über dem Höchstvorrat).</summary>
    public int VerfallendeAktionspunkte(Konto konto) =>
        Daten.Aktionspunkte is { } d && konto.IstAktiv
            ? Math.Max(0, konto.Aktionspunkte.Vorrat + Math.Max(0, AktionspunkteJeRunde + ApBonus(konto)) - d.Hoechstens) : 0;

    /// <summary>Zusätzliche AP je Runde – ein Meister des höchsten Grades hat mehr Zeit für Persönliches.</summary>
    public int ApBonus(Konto konto) =>
        (Daten.Meistergrade is { } m && konto.HoechsterMeistergrad >= m.ApBonusAbGrad ? m.ApBonus : 0) + Bank.ApBonus(konto);

    // ── Meistergrade und Gebäudestufen ───────────────────────────────────────

    /// <summary>Die Prüfung zum nächsten Grad in diesem Beruf (null = höchster Grad erreicht, Beruf unbekannt oder keine Meistergrade).</summary>
    public Meisterpruefung? NaechstePruefung(Konto konto, string beruf) =>
        Daten.Meistergrade?.PruefungFuer(konto.Meistergrad(beruf) + 1);

    /// <summary>Warum das Haus die nächste Meisterprüfung nicht ablegen darf (null = es darf).</summary>
    public string? MeisterpruefungVerboten(Konto konto, string beruf)
    {
        if (Daten.Meistergrade is not { } m) return "In dieser Stadt gibt es keine Meisterprüfungen.";
        if (!Daten.Berufe.ContainsKey(beruf)) return $"Einen Beruf „{beruf}“ gibt es nicht.";
        if (!konto.Beherrscht(beruf)) return $"{konto.Inhaber} beherrscht den Beruf {beruf} nicht.";
        var grad = konto.Meistergrad(beruf);
        if (m.PruefungFuer(grad + 1) is not { } p) return $"{konto.Inhaber} ist bereits {beruf} im höchsten Meistergrad ({grad}).";
        var erfahrung = konto.Erfahrung(beruf);
        if (erfahrung < p.Erfahrung)
            return $"Für den {grad + 1}. Meistergrad braucht es {Zahlenformat.Ganz(p.Erfahrung)} Stunden Erfahrung als {beruf} – " +
                   $"es sind erst {Zahlenformat.Ganz(Math.Floor(erfahrung))}.";
        if (konto.Vermoegen < p.Gebuehr)
            return $"Die Prüfungsgebühr beträgt {Zahlenformat.Ganz(p.Gebuehr)} {Daten.Allgemein.Waehrung}.";
        return null;
    }

    /// <summary>Warum dieser Betrieb (noch) nicht ausgebaut werden kann (null = es geht).</summary>
    public string? AusbauVerboten(Konto konto, Betrieb betrieb)
    {
        if (Daten.Meistergrade is not { } m) return "In dieser Stadt gibt es keine Gebäudestufen.";
        if (betrieb.Artdaten.Ausbau is not { } ziel) return $"{betrieb.Name} ist schon auf der höchsten Stufe.";
        if (Blitz.BrenntStandort(betrieb.Name)) return "Hier brennt es noch."; // BS-5
        if (betrieb.UmbauMinuten > 0) return $"{betrieb.Name} wird gerade umgebaut.";
        var neu = Daten.Art(ziel);
        var beruf = betrieb.Artdaten.Beruf;
        var noetig = m.GradFuerStufe(neu.Stufe);
        if (konto.Meistergrad(beruf) < noetig)
            return $"Für Stufe {neu.Stufe} ({neu.Name}) braucht es {beruf} im {noetig}. Meistergrad – {konto.Inhaber} ist im {konto.Meistergrad(beruf)}.";
        var ausbau = Baupreis(konto, betrieb.Artdaten.AusbauKosten);
        if (konto.Vermoegen < ausbau + neu.Fixkosten)
            return $"Der Ausbau ({neu.Name}) kostet {Zahlenformat.Ganz(ausbau)} {Daten.Allgemein.Waehrung}, " +
                   $"dazu ein Jahr Unterhalt ({Zahlenformat.Ganz(neu.Fixkosten)}).";
        return null;
    }

    /// <summary>
    /// Eröffnet einen Betrieb mit Startausstattung: Eine Gießerei bekommt einen Handkarren,
    /// eine Mine einen Pferdekarren (mit einem Handkarren käme sie mit dem Abtransport nicht nach).
    /// </summary>
    /// <param name="startkarren">Anderer Karrentyp als Startausstattung oder "" für keinen.</param>
    internal Betrieb BetriebEroeffnen(string name, Betriebsart art, Konto konto, string? startkarren = null)
    {
        if (!_konten.Contains(konto))
            throw new ArgumentException("Das Konto gehört nicht zu dieser Stadtwirtschaft.", nameof(konto));
        // Befehle nennen Betriebe beim Namen – deshalb muss er eindeutig sein.
        if (_betriebe.Any(b => b.Name == name) || IstFruehererName(name))
            throw new ArgumentException($"Einen Betrieb „{name}“ gibt es schon.", nameof(name));
        var betrieb = new Betrieb(name, art, konto, Daten, ganzjaehrig: Uhr.MinuteImTag == 0, jetzt: () => Uhr.VergangeneMinuten, // zum Jahresbeginn: ganzes Jahr
            steckbrief: Personal.Steckbrief, hauswirkung: Hauswirkung) { LohnjahrOffen = _lohnjahrOffen, NeueKarrenkennung = NeueKarrenkennung };
        _betriebe.Add(betrieb);
        if (Bank.IstAktiv) Bank.BetriebErworben(betrieb); // neue Kundschaft bei jedem neuen Besitzer (Datenversion 101)
        konto.BerufLernen(betrieb.Artdaten.Beruf); // wer einen Betrieb führt, beherrscht sein Handwerk

        startkarren ??= betrieb.Artdaten.Startkarren;
        if (startkarren != "")
            KarrenMitNummer(betrieb.KarrenHinzufuegen(startkarren)).Startkarren = true; // geschenkt: beim Verkauf ohne Erlös
        return betrieb;
    }

    /// <summary>Was Bau, Ausbau oder Einrichtung dieses Haus kostet: Preis × Baumeister (Lebensweise).</summary>
    public double Baupreis(Konto konto, double preis) => preis * Familien.Lebenswirkung(konto).BauFaktor;

    /// <summary>Werkstatt-Wirkungen der Lebensweise (Knoten des Oberhaupts), die in einem Betrieb wie Einrichtung zählen.</summary>
    private IEnumerable<EinrichtungWirkung> Hauswirkung(Betrieb b) => Familien.Werkstattwirkungen(b.Konto, b.Stufe);

    /// <summary>
    /// Übergibt ein Konto samt seinen Betrieben an die KI. Sie trifft sofort erste Entscheidungen
    /// und danach jede volle Stunde sowie zum Jahresende.
    /// </summary>
    internal KiRivale KiAnmelden(Konto konto, KiProfil? profil = null)
    {
        if (!_konten.Contains(konto))
            throw new ArgumentException("Das Konto gehört nicht zu dieser Stadtwirtschaft.", nameof(konto));
        if (_rivalen.Any(r => r.Konto == konto))
            throw new InvalidOperationException($"{konto.Inhaber} wird bereits von der KI geführt.");
        var rivale = new KiRivale(konto, profil ?? KiProfil.Standard, this);
        _rivalen.Add(rivale);
        var vorher = _rechnetSelbst; // auch mitten in einem Befehl (das letzte Haus setzt seinen Startplatz) oder in der Minute
        _rechnetSelbst = true;
        try { rivale.Stunde(); }
        finally { _rechnetSelbst = vorher; }
        return rivale;
    }

    /// <summary>Ist zu dieser Uhrzeit die übliche Arbeitszeit (8–20 Uhr; Markt, Rathaus, Kontor)?</summary>
    public bool IstArbeitszeit(Spielzeit zeit)
    {
        var uhr = zeit.UhrzeitInMinuten;
        return uhr >= Arbeitsbeginn && uhr < Arbeitsbeginn + Daten.Allgemein.Arbeitsminuten;
    }

    /// <summary>Ist zu dieser Uhrzeit Arbeitszeit in diesem Betrieb? Im Wirtshaus bis 22 Uhr (<see cref="Betrieb.Arbeitsende"/>).</summary>
    public bool IstArbeitszeit(Betrieb betrieb, Spielzeit zeit) => betrieb.IstArbeitszeit(zeit.UhrzeitInMinuten);

    /// <summary>Eine Spielminute. Wird von der Simulation VOR dem Weiterstellen der Uhr aufgerufen.</summary>
    internal void Tick(Spielzeit zeit)
    {
        _rechnetSelbst = true;
        try { MinuteRechnen(zeit); }
        finally { _rechnetSelbst = false; }
    }

    private void MinuteRechnen(Spielzeit zeit)
    {
        Entscheidungen.Minute(zeit); // am Tickanfang, nach den Befehlen dieser Minute: Fragen abgleichen, Fristen ablaufen lassen
        EinwohnerZaehlen();
        Jahreszeiten.Minute(zeit); // Meldungen zur Jahreszeit; im Eis ruhen die Schiffe (vor Karren und Schiffen dieser Minute)
        Ernte.Minute(zeit); // Ansage der Ernte (Sommerjahr) bzw. die Ernte selbst (Herbstjahr)
        Lagen.Minute(zeit); // Ansage bzw. Beginn der Lagen der anderen Rohstoffquellen (Datenversion 92)
        if (zeit.MinuteImTag % 60 == 0 && zeit.VergangeneMinuten > 0)
            Markt.NeueStunde();
        else if (zeit.VergangeneMinuten > 0)
            Markt.NeueMinute();

        // Jede volle Stunde im Tag (die letzte Stunde des Jahres rechnet die Jahresrechnung ab, bevor sie beginnt).
        if (zeit.MinuteImTag % 60 == 0 && zeit.MinuteImTag > 0)
            StundeVorbei(zeit);

        // Jeder Betrieb in seiner Arbeitszeit (im Wirtshaus bis 22 Uhr).
        // Handwerkskunst des Oberhaupts; im Pestjahr fehlt ein Teil der Arbeitskräfte
        foreach (var betrieb in _betriebe)
            if (IstArbeitszeit(betrieb, zeit))
            {
                var volk = VolksFaktor(betrieb.Konto, betrieb.Artdaten.Beruf); // Zwerge schmieden besser, Elben predigen besser …
                betrieb.Arbeitsminute(_stillstandMelden, Familien.LeistungsFaktor(betrieb.Konto) * volk * (1 - Gesundheit.Krankenstand) * Jahreszeiten.Arbeitsfaktor(betrieb)
                    * Lagen.Ertragsfaktor(betrieb), volk);
            }

        // Bei Nacht und Nebel: Die Banden aus dem Hinterzimmer ziehen los – um 20 Uhr und, mit gauner.nachtVersuche, zu jeder vollen
        // Stunde danach noch einmal (23 Uhr: in der Jahresrechnung).
        if (Gauner.VersuchUm(zeit.MinuteImTag) is { } versuch)
            Nachtversuch(zeit, versuch);

        // Fairness: Wer in derselben Minute am Markt ankommt, ist in zufälliger Reihenfolge dran.
        // Sonst hätte immer der zuerst eröffnete Betrieb den besseren Preis (im Multiplayer: wer zuerst beitritt).
        KarrennummernGeben();
        _alleKarren.Clear();
        foreach (var betrieb in _betriebe)
        {
            if (!betrieb.Konto.IstAktiv) continue; // Bankrotte und erloschene Häuser fahren nicht mehr
            var karrenDesBetriebs = betrieb.Karren;
            for (var k = 0; k < karrenDesBetriebs.Count; k++) // einzeln statt AddRange: läuft jede Minute, meist ist es ein Karren
                _alleKarren.Add(karrenDesBetriebs[k]);
        }
        for (var i = _alleKarren.Count - 1; i > 0; i--)
        {
            var j = _reihenfolge.Next(i + 1);
            (_alleKarren[i], _alleKarren[j]) = (_alleKarren[j], _alleKarren[i]);
        }
        foreach (var karren in _alleKarren)
            karren.Tick(zeit, this);
        AnfragenBuchen(zeit); // Karten mit Ringfahrbahn: erst alle Karren, dann buchen (die Mischung oben entscheidet dort nicht)
        Schiffahrt.Minute(zeit); // Schiffe legen ab, kommen an, kehren heim

        Wohnen.Minute(zeit); // fertige Ausbauten der Wohnhäuser
        Bauen.Minute(zeit);  // fertige Baustellen: Umzug, neue Werkstätten, Bauplätze
        Wegebau.Minute(zeit); // fertig ausgebaute Wege
        Ratsantraege.Minute(zeit); // fertige Bauvorhaben der Stadt
        Blitz.Minute(zeit); // mitten im Gewitter: Blitzschlag (eigener Zufall aus Startwert und Minute), Sprünge aufs Nachbarhaus

        // Bürger-KI: Die Einwohner planen jede volle Stunde ihren Tag (lesen nur, eigener Zufall).
        Einwohnerschaft.Minute(zeit);

        ToteBetriebeFreigeben(); // wer in dieser Minute erlosch (Giftanschlag), dessen Werkstätten stehen nun zum Verkauf
    }

    /// <summary>Ein Versuch der Nacht (0 = 20 Uhr): Banden aus dem Hinterzimmer, dann die eigenen Leute der Diebe; Giftanschläge nur um 20 Uhr.</summary>
    private void Nachtversuch(Spielzeit zeit, int versuch)
    {
        Gauner.Nacht(zeit, versuch);
        Diebe.Nacht(versuch); // die eigenen Leute der Diebe nach den angeheuerten Banden
        if (versuch == 0) Duft.Nacht(); // Giftanschläge
    }

    /// <summary>
    /// Eine volle Stunde ist vorbei: Gäste, Messe, Taschendiebe, Sold, Zinsen und Wechsel dieser Stunde –
    /// dann überlegt die KI, mit den Marktpreisen dieser Stunde.
    /// </summary>
    private void StundeVorbei(Spielzeit zeit)
    {
        Gastwirtschaft.Stunde(zeit);
        Kirchenwesen.Stunde(zeit); // zur Messe wird gespendet
        Diebe.Stunde(zeit);        // die Taschendiebe der vergangenen Stunde
        Wache.Stunde(zeit);        // Sold für die Wachleute
        Bank.Stunde(zeit);         // Zinsen der Stadtkunden, Wechsel; Kreditzinsen laufen auf
        Werkstaetten.Stunde(zeit); // Unfälle, Laune und Kündigungen in den Werkstätten
        Schiffahrt.Stunde();       // die Märkte der fernen Städte erholen sich
        foreach (var rivale in _rivalen)
            rivale.Stunde(jahreswechsel: zeit.MinuteImTag == 0); // bankrotte Rivalen tun nichts mehr
    }

    /// <summary>
    /// Rechnet gerade die Jahresrechnung das alte Jahr ab (bis die neue Runde beginnt)? Die Uhr steht dann schon auf dem neuen Jahr. Nicht im
    /// Spielstand: Die Jahresrechnung läuft in einem Zug.
    /// </summary>
    internal bool RechnetAltesJahrAb { get; private set; }

    /// <summary>Jahresende für alle Betriebe und Konten.</summary>
    /// <param name="zeit">Die Uhr steht schon auf dem neuen Jahr (04:00) – zuerst wird noch die letzte Stunde (22–23 Uhr) abgerechnet.</param>
    /// <remarks>Die Ratssitzung läuft immer in einem Zug (seit der Stimmrunde, Ratssitzung PR 8; der frühere Halt vor der Sitzung ist entfernt).</remarks>
    internal void Jahresabrechnung(int neuesJahr, Spielzeit zeit)
    {
        _rechnetSelbst = true;
        try { JahrAbrechnen(neuesJahr, zeit); }
        finally { _rechnetSelbst = false; }
    }

    private void JahrAbrechnen(int neuesJahr, Spielzeit zeit)
    {
        RechnetAltesJahrAb = true;
        Jahreszeiten.Jahreswechsel(); // neue Jahreszeit: Fahrzeiten neu (Schlamm), bevor jemand mit ihnen rechnet
        LohnjahrOffenSetzen(true); // bis zur Abrechnung zählen Löhne noch ins alte Jahr
        StundeVorbei(zeit);
        if (Gauner.VersuchUm(Spielzeit.MinutenProTag) is { } versuch) // Gaunerei je Nachtstunde: der Versuch um 23 Uhr
            Nachtversuch(zeit, versuch);
        foreach (var betrieb in _betriebe.Where(b => b.Konto.IstAktiv))
            betrieb.Jahresabrechnung(_zufall, Melden);
        Rat.ProtokollBeginnen();
        Justiz.Gerichtstag(); // vor dem Amtseinkommen: Wer verurteilt wird, verliert Amt und Einkommen
        Rat.EinkommenZahlen();
        Familien.UnterhaltZahlen();
        Wohnen.UnterhaltZahlen(); // Unterhalt der Wohnhäuser, mit den Haushaltskosten
        LohnjahrOffenSetzen(false); // auch die Hauswächter sind bezahlt
        Glaube.AbgabenZahlen(); // Glaubenszins der Andersgläubigen – noch ins alte Jahr
        Bank.Jahresende(); // Ausfälle, Zins und Rate der Kredite – noch in die alte Jahresrechnung
        Schiffahrt.Jahresende(); // Unterhalt der Schiffe – noch ins alte Jahr
        foreach (var konto in _konten)
            konto.JahrAbschliessen(neuesJahr);
        foreach (var betrieb in _betriebe)
            betrieb.JahrAbschliessen(neuesJahr);
        SchuldenPruefen();
        Wegebau.Jahresende(); // Verkehr des Jahres: Austritt, Verfall, Wegekasse – vor der Ratssitzung
        Gesundheit.Jahresende();  // Kranke sterben oder genesen – mit dem alten Jahr
        Familien.Jahreswechsel(); // Tod und Erbfall vor der Ratssitzung: Ein verwaistes Amt wird gleich neu besetzt
        Geheimnisse.Jahreswechsel(); // Geheimnisse (Teil 3c): Tote hüten keine mehr, neue entstehen, Gerede, Beichte, der Ehepartner
        Gesundheit.NeuesJahr();   // Pest und neue Krankheiten
        Gastwirtschaft.Jahresende(); // Stammtisch-Gunst vor der Ratssitzung (Wahlen)
        Glaube.Jahresende();        // Ketzerkirchen (mit dem Kirchenbuch des Jahres), Anteile kehren zurück
        Kirchenwesen.Jahresende();  // die Beichten des Jahres, neues Kirchenbuch
        Domamt.Jahresende();        // Gunst für den Domprediger vor der Ratssitzung, neues Kirchenbuch des Doms
        Rat.Sitzung(_zufall, neuesJahr - 1);
        JahresabrechnungAbschliessen(neuesJahr);
    }

    /// <summary>
    /// Sind die Löhne des alten Jahres noch offen (<see cref="Betrieb.LohnjahrOffen"/>)? Nur mitten in <see cref="Jahresabrechnung"/> wahr:
    /// Die Uhr steht schon auf dem neuen Jahr, die letzte Stunde des alten läuft noch. Darum nicht im Spielstand.
    /// </summary>
    private bool _lohnjahrOffen;

    /// <summary>Das Jahr, dessen Hauswächterlöhne offen sind.</summary>
    internal Lohnjahr Lohnjahr => new(Uhr.VergangeneMinuten, _lohnjahrOffen);

    private void LohnjahrOffenSetzen(bool offen)
    {
        _lohnjahrOffen = offen;
        foreach (var betrieb in _betriebe)
            betrieb.LohnjahrOffen = offen;
    }

    /// <summary>Der Rest der Jahresabrechnung nach der Ratssitzung.</summary>
    private void JahresabrechnungAbschliessen(int neuesJahr)
    {
        Kasse.JahrAbschliessen(neuesJahr); // nach der Sitzung: Bau und Fest stehen noch im alten Jahr
        Geheimnisse.Jahresende(); // nach der Sitzung: abgelaufene Schande
        Meinungen.Jahresende(); // nach der Sitzung (wie früher die Gunst): Streit im Haus, die Gründe aus Taten verblassen
        Gauner.Jahresende();
        Diebe.Jahresende(); // unbeantwortete Forderungen: Feuer oder die Geisel wird verkauft
        Wache.Jahresende();
        Duft.Jahresende();
        RechnetAltesJahrAb = false;
        AktionspunkteVerteilen(); // die neue Runde beginnt
        foreach (var rivale in _rivalen.Where(r => r.Konto.IstAktiv))
            rivale.Jahresende();
        Einwohnerschaft.Jahresende(neuesJahr); // Bürger-KI: altern, sterben, zuziehen, ausschlafen
        ToteBetriebeFreigeben(); // Betriebe der Häuser, die bankrott gingen oder erloschen, stehen zum Verkauf
    }

    /// <summary>
    /// Schulden haben Folgen: Beim ersten Jahresabschluss im Minus warnt der Kämmerer,
    /// nach <see cref="SchuldenDaten.JahreBisBankrott"/> Jahren in Folge ist das Konto bankrott.
    /// Ein bankrotter Betrieb entlässt alle Arbeitskräfte und nimmt keine Befehle mehr an.
    /// </summary>
    private void SchuldenPruefen()
    {
        var grenze = Daten.Schulden.JahreBisBankrott;
        foreach (var konto in _konten.Where(k => k.IstAktiv && k.Schuldenjahre > 0))
        {
            if (konto.Schuldenjahre >= grenze)
            {
                konto.IstBankrott = true;
                Stilllegen(konto);
                Melden(Meldungsart.Schulden, $"{konto.Inhaber} ist bankrott! Die Betriebe stehen nun zum Verkauf.", haus: konto,
                    wichtigkeit: Meldungswichtigkeit.Dringend);
                Zuhoerer.Rufen(Bankrott, konto);
                Ausgeschieden?.Invoke(konto);
            }
            else
            {
                var rest = grenze - konto.Schuldenjahre;
                Melden(Meldungsart.Schulden, $"Der Kämmerer mahnt {konto.Inhaber}: {Zahlenformat.Ganz(-konto.Reinvermoegen)} {Daten.Allgemein.Waehrung} Schulden. " +
                       $"Noch {rest} {(rest == 1 ? "Jahresabschluss" : "Jahresabschlüsse")} im Minus, dann droht der Bankrott.", haus: konto);
            }
        }
    }

    /// <summary>Ein Haus scheidet aus (bankrott oder erloschen): Alle Arbeitskräfte gehen, Amt und Bewerbung sind verloren, das Wohnhaus steht leer.</summary>
    internal void Stilllegen(Konto konto)
    {
        Bauen.LeerstandBeginnt(konto);
        foreach (var betrieb in _betriebe.Where(b => b.Konto == konto))
            foreach (var kraft in betrieb.Belegung.Keys.ToList())
                betrieb.Einstellen(kraft, 0, Statut);
        Rat.Ausscheiden(konto, konto.IstErloschen ? "Haus erloschen" : "Bankrott");
        Gauner.Ausscheiden(konto); // Erpresserbriefe, Schutz- und Lösegeld: hinfällig
        Diebe.Ausscheiden(konto);
    }

    /// <summary>
    /// Der Stadtrat ändert das Fron- und Sklavenstatut. Arbeitskräfte, die nun verboten sind,
    /// werden sofort entlassen (später: Verstoß → Anklage vor Gericht).
    /// </summary>
    internal void StatutAendern(Fronstatut neu)
    {
        if (neu == Statut) return;
        Statut = neu;
        Melden($"Der Rat hat ein neues Statut beschlossen: {neu.Kuerzel()} – {neu.Name()}.");
        foreach (var betrieb in _betriebe)
            foreach (var (kraft, anzahl) in betrieb.UnerlaubteEntlassen(neu))
                Melden($"{betrieb.Name}: {anzahl}× {kraft} {(anzahl == 1 ? "musste" : "mussten")} unter dem neuen Statut entlassen werden.");
    }

    /// <summary>Hilfsfunktion: Einstellen unter dem aktuell geltenden Statut.</summary>
    internal void Einstellen(Betrieb betrieb, string arbeitskraft, int anzahl) =>
        betrieb.Einstellen(arbeitskraft, anzahl, Statut);

    // ═════════════════════════════════════════════════════════════════════════
    //  Befehle
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Prüft einen Befehl und führt ihn aus. Wirft nie – Fehler kommen als abgelehntes Ergebnis
    /// mit verständlicher Begründung zurück, damit die Oberfläche sie einfach anzeigen kann.
    /// </summary>
    /// <param name="absender">Wessen Befehl ist es? Nur eigene Betriebe dürfen verändert werden.</param>
    public Befehlsergebnis Ausfuehren(Konto absender, Befehl befehl)
    {
        if (_rechnetSelbst) return Pruefen(absender, befehl);
        var haeuser = WirtschaftendeHaeuser;
        var ergebnis = Pruefen(absender, befehl);
        if (WirtschaftendeHaeuser != haeuser) EinwohnerZaehlen(); // wie nach dem Laden: Der nächste Befehl dieser Minute rechnet schon damit
        return ergebnis;
    }

    private Befehlsergebnis Pruefen(Konto absender, Befehl befehl)
    {
        if (Befehlswerte.Verboten(befehl) is { } unbekannt) // vor allen Regeln: auch die Kosten lesen schon das Talent
            return Befehlsergebnis.Abgelehnt(unbekannt);
        befehl = MitAktuellemNamen(befehl); // ein Befehl von vor dem Ausbau nennt den alten Namen
        // Entwicklerbefehle gehen an den Regeln vorbei: eigene Sperre, keine Aktionspunkte, auch für bankrotte Häuser.
        if (befehl is Entwickler.EntwicklerBefehl entwickler)
            return Entwicklerhilfe.Ausfuehren(absender, entwickler);
        // Aktionspunkte: erst prüfen, nur bei Erfolg abbuchen – ein abgelehnter Befehl kostet nichts.
        if (ApFehlen(absender, befehl, out var kosten))
            return Befehlsergebnis.Abgelehnt($"Nicht genug Aktionspunkte: Das kostet {kosten} AP, {absender.Inhaber} hat noch {absender.Aktionspunkte.Vorrat}.");
        var frei = Politik.Amtsbefugnisse.IstAntrag(befehl) && Befugnisse.OhneAktionspunkte(absender, befehl);
        var startform = befehl is BauBefehl && Bauen.StartwahlVon(absender) is not null; // die Platzwahl am Start ist keine Tat (kein Stress)
        var stress = Familien.StressVorschau(absender, befehl); // vorher: was der Befehl bewirkt, hängt am Stand davor (Ausbau zum …)
        var ergebnis = Bearbeiten(absender, befehl);
        if (ergebnis.Erfolg && kosten > 0)
        {
            absender.Aktionspunkte.Ausgeben(kosten);
            Familien.TatGebucht(absender, befehl, kosten); // Lebensweise: Taten des aktiven Pfads
        }
        if (ergebnis.Erfolg && stress.Count > 0 && !startform)
            Familien.StressBuchen(stress); // Stress (Teil 3b): Taten gegen den Charakter, Ventile
        if (ergebnis.Erfolg && frei)
            Befugnisse.AntragGestellt(absender, befehl);
        if (ergebnis.Erfolg)
            Entscheidungen.NachBefehl(absender, befehl); // Antwort auf eine Forderung (Gauner-Tafel oder Entscheidung): Die Frage ist erledigt
        return ergebnis;
    }

    private const string RatssitzungLaeuft = "Die Ratssitzung läuft – jetzt wird nur abgestimmt.";

    private Befehlsergebnis Bearbeiten(Konto absender, Befehl befehl)
    {
        if (Rat.LaufendeSitzung is not null && befehl is not (WahlStimme or StatutStimme or StadtglaubeStimme or PflasterStimme or RatsantragStimme or DomStimme))
            return Befehlsergebnis.Abgelehnt(RatssitzungLaeuft);
        if (absender.IstBankrott)
            return Befehlsergebnis.Abgelehnt($"{absender.Inhaber} ist bankrott und kann nichts mehr unternehmen.");
        if (absender.IstErloschen)
            return Befehlsergebnis.Abgelehnt($"Das Haus {absender.Inhaber} ist erloschen.");
        if (Justiz.IstAktiv && Justiz.ImKerker(absender) && befehl is not (BetriebsBefehl or ErbenBestimmen or LebenswegWaehlen or KnotenWaehlen or ErpressungBeantworten or DiebesforderungBeantworten or EntscheidungTreffen or AusbildungWaehlen or KreditTilgen
                                                                     or MedicusRufen or SchnapsKaufen or SchnapsGeben or GegengiftGeben or HauswaechterSetzen
                                                                     or SchiffahrtBefehl))
            return Befehlsergebnis.Abgelehnt($"Das Oberhaupt von {absender.Inhaber} sitzt bis Ende {Justiz.KerkerBis(absender)} im Kerker. " +
                                             "Nur die Betriebe laufen weiter.");
        if (befehl is KarrenFahrbefehl && Justiz.IstAktiv && Justiz.ImKerker(absender)) // selbst fahren: nicht aus dem Kerker (Teamleiter 23.11.2026)
            return Befehlsergebnis.Abgelehnt($"Das Oberhaupt von {absender.Inhaber} sitzt bis Ende {Justiz.KerkerBis(absender)} im Kerker – " +
                                             "die Karren stehen, bis es frei ist.");
        if (Wohnen.BefehlOhneRaum(absender, befehl) is { } ohneRaum) // Räume je Stufe: z. B. Banden nur mit Hinterzimmer
            return Befehlsergebnis.Abgelehnt(ohneRaum);
        if (befehl is EntscheidungTreffen entscheidung)
            return Entscheidungen.Treffen(absender, entscheidung.Nummer, entscheidung.Wahl);
        if (befehl is StandErwerben)
            return StandErwerbenAusfuehren(absender);
        if (befehl is WohnhausAusbauen)
            return Wohnen.Ausbauen(absender, Uhr);
        if (befehl is HauswaechterSetzen hauswaechter)
            return Wohnen.HauswaechterSetzen(absender, hauswaechter.Angestellt);
        if (befehl is WohnhausEinrichtungKaufen wohnEinrichtung)
            return Wohnen.EinrichtungKaufen(absender, wohnEinrichtung.Kennung);
        if (befehl is RaumAnbauen raum)
            return Wohnen.RaumAnbauen(absender, raum.Raum);
        if (befehl is LiegenschaftErwerben liegenschaft)
            return LiegenschaftErwerbenAusfuehren(absender, liegenschaft.Name);
        if (befehl is Startbefehl start)
            return Partie.Startreihenfolge.Ausfuehren(Startreihenfolge, absender, start);
        if (befehl is BauBefehl bau)
            return Bauen.Bauen(absender, bau, Uhr);
        if (befehl is WegAusbauen ausbau)
            return Wegebau.Ausbauen(absender, ausbau.Weg, ausbau.Von, ausbau.Bis, ausbau.Stufe, Uhr);
        if (befehl is WegPflasterBeantragen pflaster)
            return Wegebau.Beantragen(absender, pflaster.Weg, pflaster.Von, pflaster.Bis);
        if (befehl is LeerstandKaufen or LeerstandAbreissen)
        {
            var hausName = befehl is LeerstandKaufen lk ? lk.Haus : ((LeerstandAbreissen)befehl).Haus;
            if (_konten.FirstOrDefault(k => k.Inhaber == hausName) is not { } leer)
                return Befehlsergebnis.Abgelehnt($"Ein Haus „{hausName}“ gibt es nicht.");
            return befehl is LeerstandKaufen ? Bauen.LeerstandKaufen(absender, leer, Uhr) : Bauen.LeerstandAbreissen(absender, leer, Uhr);
        }
        if (befehl is AblassKaufen or BeichtgeheimnisBrechen or LehrschriftLesen or HetzschriftVerbreiten && !Kirchenwesen.IstAktiv)
            return Befehlsergebnis.Abgelehnt("In dieser Stadt gibt es keine Kirchen.");
        if (befehl is AblassKaufen ablass)
            return _betriebe.FirstOrDefault(b => b.Name == ablass.Kirche) is { } kirche
                ? Kirchenwesen.AblassKaufen(absender, kirche)
                : Befehlsergebnis.Abgelehnt($"Eine Kirche „{ablass.Kirche}“ gibt es nicht.");
        if (befehl is BeichtgeheimnisBrechen { Haus: var beichteZiel } && beichteZiel.StartsWith("R:", StringComparison.Ordinal)) // ein Ratsherr: nur Geheimnisse (Teil 3c)
            return Rat.RatsherrNamens(beichteZiel[2..]) is { } beichtRatsherr
                ? Kirchenwesen.BeichtgeheimnisBrechen(absender, beichtRatsherr)
                : Befehlsergebnis.Abgelehnt($"Einen Ratsherrn „{beichteZiel[2..]}“ gibt es nicht.");
        if (befehl is BeichtgeheimnisBrechen beichte)
            return _konten.FirstOrDefault(k => k.Inhaber == beichte.Haus) is { } beichtHaus
                ? Kirchenwesen.BeichtgeheimnisBrechen(absender, beichtHaus)
                : Befehlsergebnis.Abgelehnt($"Ein Haus „{beichte.Haus}“ gibt es nicht.");
        if (befehl is LehrschriftLesen lesen)
            return Kirchenwesen.LehrschriftLesen(absender, lesen.Talent);
        if (befehl is HetzschriftVerbreiten hetze)
            return _konten.FirstOrDefault(k => k.Inhaber == hetze.Haus) is { } hetzZiel
                ? Kirchenwesen.HetzschriftVerbreiten(absender, hetzZiel)
                : Befehlsergebnis.Abgelehnt($"Ein Haus „{hetze.Haus}“ gibt es nicht.");
        if (befehl is BerufErlernen lehre)
            return BerufErlernenAusfuehren(absender, lehre.Beruf);
        if (befehl is MeisterpruefungAblegen pruefung)
            return MeisterpruefungAusfuehren(absender, pruefung.Beruf);
        if (befehl is AmtBewerben or BewerbungZurueckziehen or Schenken or StatutBeantragen or WahlStimme or StatutStimme && !Rat.IstAktiv)
            return Befehlsergebnis.Abgelehnt("In dieser Stadt gibt es keinen Stadtrat.");
        if (befehl is AmtBewerben bewerbung)
            return Rat.Bewerben(absender, bewerbung.Amt);
        if (befehl is BewerbungZurueckziehen zurueck)
            return Rat.BewerbungZurueckziehen(absender, zurueck.Amt);
        if (befehl is Schenken geschenk)
            return Rat.Schenken(absender, geschenk.Ratsherr, geschenk.Betrag);
        if (befehl is StatutBeantragen antrag)
            return Rat.Beantragen(absender, antrag.Statut);
        if (befehl is WahlStimme wahlStimme)
            return Rat.WahlStimmeFestlegen(absender, wahlStimme.Amt, wahlStimme.Kandidat);
        if (befehl is StatutStimme statutStimme)
            return Rat.StatutStimmeFestlegen(absender, statutStimme.Ja);
        if (befehl is SteuersatzBeantragen steuer)
            return Ratsantraege.Beantragen(new Politik.Ratsantrag(Politik.Antragsart.Steuersatz, absender, Prozent: steuer.Prozent));
        if (befehl is BauvorhabenBeantragen bauvorhaben)
            return Ratsantraege.Beantragen(new Politik.Ratsantrag(Politik.Antragsart.Bauvorhaben, absender, Bauvorhaben: bauvorhaben.Kennung));
        if (befehl is FestBeantragen)
            return Ratsantraege.Beantragen(new Politik.Ratsantrag(Politik.Antragsart.Fest, absender));
        if (befehl is PflasterStimme pflasterStimme)
            return Wegebau.StimmeFestlegen(absender, pflasterStimme.Ja);
        if (befehl is RatsantragStimme ratsStimme)
            return Ratsantraege.StimmeFestlegen(absender, ratsStimme.Art, ratsStimme.Ja);
        if (befehl is StrafmassSetzen strafmass)
            return Befugnisse.StrafmassSetzen(absender, strafmass.Anklaeger, strafmass.Beklagter, strafmass.Prozent);
        if (befehl is StreifeVerlegen streife)
            return Befugnisse.StreifeVerlegen(absender, streife.Viertel);
        if (befehl is GefangenenFreilassen freilassen)
            return Befugnisse.GefangenenFreilassen(absender, freilassen.Haus);
        if (befehl is GeheimnisNutzen nutzen)
            return Geheimnisse.Nutzen(absender, nutzen.Geheimnis, nutzen.Nutzung, nutzen.Betrag);
        if (befehl is SpitzelAnsetzen or Anklagen)
        {
            if (!Justiz.IstAktiv)
                return Befehlsergebnis.Abgelehnt("In dieser Stadt gibt es kein Gericht.");
            if (befehl is SpitzelAnsetzen { Haus: var spitzelZiel } && spitzelZiel.StartsWith("R:", StringComparison.Ordinal))
                return Geheimnisse.RatsspitzelAnsetzen(absender, spitzelZiel[2..]); // auf einen Ratsherrn: nur Geheimnisse (Teil 3c)
            var haus = befehl is SpitzelAnsetzen s ? s.Haus : ((Anklagen)befehl).Haus;
            if (_konten.FirstOrDefault(k => k.Inhaber == haus) is not { } ziel)
                return Befehlsergebnis.Abgelehnt($"Ein Haus „{haus}“ gibt es nicht.");
            return befehl is SpitzelAnsetzen ? Justiz.SpitzelAnsetzen(absender, ziel) : Justiz.Anklagen(absender, ziel);
        }
        if (befehl is Beauftragen or Erpressen or ErpressungBeantworten)
        {
            if (!Gauner.IstAktiv)
                return Befehlsergebnis.Abgelehnt("In dieser Stadt gibt es keine Unterwelt.");
            var hausName = befehl switch { Beauftragen b => b.Haus, Erpressen e => e.Haus, ErpressungBeantworten a => a.Erpresser, _ => "" };
            if (_konten.FirstOrDefault(k => k.Inhaber == hausName) is not { } haus)
                return Befehlsergebnis.Abgelehnt($"Ein Haus „{hausName}“ gibt es nicht.");
            return befehl switch
            {
                Beauftragen b => Gauner.Beauftragen(absender, haus, b.Art, b.Betrieb),
                Erpressen e => Gauner.Erpressen(absender, haus, e.Betrag),
                ErpressungBeantworten a => Gauner.ErpressungBeantworten(absender, haus, a.Zahlen),
                _ => Befehlsergebnis.Abgelehnt("Unbekannter Befehl."),
            };
        }
        if (befehl is KreditAufnehmen kredit)
            return _konten.FirstOrDefault(k => k.Inhaber == kredit.Geldleiher) is { } geber
                ? Bank.KreditAufnehmen(absender, geber, kredit.Betrag, kredit.Jahre)
                : Befehlsergebnis.Abgelehnt($"Ein Haus „{kredit.Geldleiher}“ gibt es nicht.");
        if (befehl is KreditTilgen)
            return Bank.IstAktiv ? Bank.KreditTilgen(absender) : Befehlsergebnis.Abgelehnt("In dieser Stadt gibt es keine Geldleiher.");
        if (befehl is MoschusSchenken or MoschusRatsherr or ZwietrachtSaeen or HeiligenduftStiften or Giftanschlag && !Duft.IstAktiv)
            return Befehlsergebnis.Abgelehnt("In dieser Stadt gibt es keine Düfte.");
        if (befehl is MoschusSchenken moschus)
            return Duft.MoschusSchenken(absender, moschus.Kandidat);
        if (befehl is MoschusRatsherr moschusRat)
            return Duft.MoschusRatsherr(absender, moschusRat.Ratsherr);
        if (befehl is HeiligenduftStiften)
            return Duft.HeiligenduftStiften(absender);
        if (befehl is ZwietrachtSaeen zwietracht)
            return _konten.FirstOrDefault(k => k.Inhaber == zwietracht.Haus) is { } zwietrachtZiel
                ? Duft.ZwietrachtSaeen(absender, zwietracht.Ratsherr, zwietrachtZiel)
                : Befehlsergebnis.Abgelehnt($"Ein Haus „{zwietracht.Haus}“ gibt es nicht.");
        if (befehl is Giftanschlag gift)
            return _konten.FirstOrDefault(k => k.Inhaber == gift.Haus) is { } giftZiel
                ? Duft.Giftanschlag(absender, giftZiel, gift.Dolch)
                : Befehlsergebnis.Abgelehnt($"Ein Haus „{gift.Haus}“ gibt es nicht.");
        if (befehl is Konvertieren konvertieren)
            return Glaube.Konvertieren(absender, konvertieren.Ziel);
        if (befehl is Bekehrungspredigt)
            return Glaube.Bekehrungspredigt(absender);
        if (befehl is StadtglaubeBeantragen glaubensantrag)
            return Glaube.Beantragen(absender, glaubensantrag.Glaube);
        if (befehl is StadtglaubeStimme glaubensStimme)
            return Glaube.StimmeFestlegen(absender, glaubensStimme.Ja);
        if (befehl is DomBewerben)
            return Domamt.Bewerben(absender);
        if (befehl is DomStimme domStimme)
            return Domamt.StimmeFestlegen(absender, domStimme.Kandidat);
        if (befehl is GegengiftGeben gegengift)
            return Gesundheit.IstAktiv ? Gesundheit.GegengiftGeben(absender, gegengift.Person) : Befehlsergebnis.Abgelehnt("In dieser Stadt wird niemand krank.");
        if (befehl is Razzia razzia)
            return _konten.FirstOrDefault(k => k.Inhaber == razzia.Haus) is { } durchsucht
                ? Wache.Razzia(absender, durchsucht)
                : Befehlsergebnis.Abgelehnt($"Ein Haus „{razzia.Haus}“ gibt es nicht.");
        if (befehl is Einbrechen or Auskundschaften or SchutzgeldFordern or Entfuehren or DiebesforderungBeantworten)
        {
            if (!Diebe.IstAktiv)
                return Befehlsergebnis.Abgelehnt("In dieser Stadt gibt es keine Diebe.");
            var hausName = befehl switch
            {
                Einbrechen e => e.Haus, Auskundschaften a => a.Haus, SchutzgeldFordern s => s.Haus, Entfuehren e => e.Haus,
                DiebesforderungBeantworten d => d.Dieb, _ => "",
            };
            if (_konten.FirstOrDefault(k => k.Inhaber == hausName) is not { } haus)
                return Befehlsergebnis.Abgelehnt($"Ein Haus „{hausName}“ gibt es nicht.");
            return befehl switch
            {
                Einbrechen e => Diebe.Einbrechen(absender, haus, e.Betrieb),
                Auskundschaften => Diebe.Auskundschaften(absender, haus),
                SchutzgeldFordern s => Diebe.SchutzgeldFordern(absender, haus, s.Betrag),
                Entfuehren e => Diebe.Entfuehren(absender, haus, e.Person, e.Betrag),
                DiebesforderungBeantworten d => Diebe.Beantworten(absender, haus, d.Art, d.Zahlen),
                _ => Befehlsergebnis.Abgelehnt("Unbekannter Befehl."),
            };
        }
        if (befehl is AusbildungWaehlen ausbildung)
            return Familien.AusbildungWaehlen(absender, ausbildung.Kind, ausbildung.Weg);
        if (befehl is TalentTrainieren training)
            return Familien.TalentTrainieren(absender, training.Talent);
        if (befehl is MedicusRufen medicus)
            return Gesundheit.MedicusRufen(absender, medicus.Person);
        if (befehl is SchnapsKaufen kauf)
            return Gesundheit.SchnapsKaufen(absender, kauf.Stueck);
        if (befehl is SchnapsGeben gabe)
            return Gesundheit.SchnapsGeben(absender, gabe.Person);
        if (befehl is Aktivitaet aktivitaet)
            return Meinungen.Ausfuehren(absender, aktivitaet.Art, aktivitaet.Mit, aktivitaet.Betrag);
        if (befehl is Werben or Heiraten or ErbenBestimmen && Familien.Von(absender) is null)
            return Befehlsergebnis.Abgelehnt($"{absender.Inhaber} hat keine Familie.");
        if (befehl is Werben werben)
            return Familien.Werben(absender, werben.Kandidat, werben.Betrag);
        if (befehl is Heiraten heirat)
            return Familien.Heiraten(absender, heirat.Kandidat);
        if (befehl is ErbenBestimmen testament)
            return Familien.ErbenBestimmen(absender, testament.Person);
        if (befehl is LebenswegWaehlen lebensweg)
            return Familien.PfadWaehlen(absender, lebensweg.Person, lebensweg.Pfad);
        if (befehl is KnotenWaehlen knoten)
            return Familien.KnotenNehmen(absender, knoten.Person, knoten.Knoten);
        if (befehl is SchiffahrtBefehl schiffahrt)
            return Schiffahrt.Ausfuehren(absender, schiffahrt);
        if (befehl is not BetriebsBefehl betriebsBefehl)
            return Befehlsergebnis.Abgelehnt($"Unbekannter Befehl: {befehl.GetType().Name}");

        var betrieb = _betriebe.FirstOrDefault(b => b.Name == betriebsBefehl.Betrieb);
        if (betrieb is null)
            return Befehlsergebnis.Abgelehnt($"Einen Betrieb „{betriebsBefehl.Betrieb}“ gibt es nicht.");
        if (betrieb.Konto != absender)
            return Befehlsergebnis.Abgelehnt($"{betrieb.Name} gehört nicht {absender.Inhaber}, sondern {betrieb.Konto.Inhaber}.");
        var (gemeint, fehlt) = MitKarrennummern(betrieb, betriebsBefehl); // nennt er Karren mit Kennung: die Nummern von jetzt
        if (gemeint is null) return Befehlsergebnis.Abgelehnt(fehlt);

        try
        {
            return gemeint switch
            {
                ProduktWaehlen p => ProduktWaehlenAusfuehren(betrieb, p),
                ArbeiterZuteilen z => Werkstaetten.Zuteilen(betrieb, z),
                ArbeiterEinstellen e => Werkstaetten.Einstellen(betrieb, e),
                ArbeiterEntlassen e => Werkstaetten.Entlassen(betrieb, e),
                ArbeiterBefoerdern f => Personal.Befoerdern(betrieb, f),
                EigenschaftWaehlen e => Personal.EigenschaftWaehlen(betrieb, e),
                LohnstufeSetzen l => Werkstaetten.LohnstufeSetzen(betrieb, l),
                PraemieZahlen p => Werkstaetten.PraemieZahlen(betrieb, p),
                EinrichtungKaufen e => Werkstaetten.EinrichtungKaufen(betrieb, e),
                FoerderungAufteilen f => FoerderungAusfuehren(betrieb, f),
                PersonalSetzen p => PersonalAusfuehren(betrieb, p),
                KarrenKaufen k => KarrenKaufenAusfuehren(betrieb, k),
                KarrenVerkaufen v => KarrenVerkaufenAusfuehren(betrieb, v),
                EskorteWaehlen e => EskorteAusfuehren(betrieb, e),
                NachtfahrtErlauben n => NachtfahrtAusfuehren(betrieb, n),
                WaechterSetzen s => WaechterAusfuehren(betrieb, s),
                BetriebAusbauen => AusbauenAusfuehren(betrieb),
                BetriebVerkaufen => VerkaufenAusfuehren(betrieb),
                BardeEinladen => Gastwirtschaft.BardeEinladen(betrieb),
                WuerfeltischAufstellen t => Gastwirtschaft.WuerfeltischAufstellen(betrieb, t.Aufstellen),
                KasseEinlegen e => Bank.KasseEinlegen(betrieb, e.Betrag),
                KasseAbheben a => Bank.KasseAbheben(betrieb, a.Betrag),
                ZinsSetzen z => Bank.ZinsSetzen(betrieb, z.Satz),
                Handelsauftrag h => HandelsauftragAusfuehren(betrieb, h),
                WareZurueckhalten z => z.Zurueckhalten && VerwalterhandelVerboten(betrieb.Konto) is { } selbst
                    ? Befehlsergebnis.Abgelehnt(selbst) : ZurueckhaltenAusfuehren(betrieb, z),
                HandelsauftragVerwerfen v => VormerkungVerwerfen(betrieb, v.Karren),
                KarrenLosschicken l => KarrenLosschickenAusfuehren(betrieb, l.Karren, l.ZielBetrieb, l.Eskorte, l.Hafen),
                KarrenZurueck z => KarrenLosschickenAusfuehren(betrieb, z.Karren, betrieb.Name, z.Eskorte),
                KarrenBeladen l => KarrenBeladenAusfuehren(betrieb, l),
                KarrenAbladen a => KarrenAbladenAusfuehren(betrieb, a),
                KarrenHandeln h => KarrenHandelnAusfuehren(betrieb, h),
                _ => Befehlsergebnis.Abgelehnt($"Unbekannter Befehl: {befehl.GetType().Name}"),
            };
        }
        catch (Exception fehler) when (fehler is ArgumentException or InvalidOperationException)
        {
            // Die Regeln selbst stehen in Betrieb (z. B. Statut und Arbeitsplätze) – hier wird nur übersetzt.
            return Befehlsergebnis.Abgelehnt(fehler.Message);
        }
    }

    private Befehlsergebnis StandErwerbenAusfuehren(Konto konto)
    {
        var neu = NaechsterStand(konto);
        var waehrung = Daten.Allgemein.Waehrung;
        if (neu is null)
            return Befehlsergebnis.Abgelehnt($"{konto.Inhaber} steht bereits im höchsten Stand ({StandVon(konto).Name}).");
        if (konto.Reinvermoegen < neu.Schwelle)
            return Befehlsergebnis.Abgelehnt(
                $"Für den Stand {neu.Name} braucht es {Zahlenformat.Ganz(neu.Schwelle)} {waehrung} Vermögen – " +
                $"es fehlen noch {Zahlenformat.Ganz(neu.Schwelle - konto.Reinvermoegen)} {waehrung}.");
        if (Wohnen.StandVerboten(konto, konto.Stand + 1) is { } ohneHaus)
            return Befehlsergebnis.Abgelehnt(ohneHaus);
        if (konto.Vermoegen < neu.Gebuehr) // das Reinvermögen zählt auch Häuser und Waren, die Gebühr braucht Geld in der Truhe
            return Befehlsergebnis.Abgelehnt($"Die Gebühr für den Stand {neu.Name} beträgt {Zahlenformat.Ganz(neu.Gebuehr)} {waehrung} – so viel Geld ist nicht da.");

        konto.Standesgebuehr(neu.Gebuehr); // geht an den Landesherrn, nicht in die Stadtkasse (PR #200)
        konto.Stand++;
        Melden(Meldungsart.StandAufstieg, $"{konto.Inhaber} ist nun {neu.Name}! (Gebühr {Zahlenformat.Ganz(neu.Gebuehr)} {waehrung})", haus: konto);
        if (Familien.Von(konto) is { } familie)
            Familien.ChronikEintragen(konto, Dynastie.Chronikart.Amt, $"Das Haus {familie.Nachname} steigt in den Stand {neu.Name} auf.", familie.Oberhaupt);
        Zuhoerer.Rufen(Aufgestiegen, konto, neu);
        return Befehlsergebnis.Ok($"{konto.Inhaber} steigt in den Stand {neu.Name} auf.");
    }

    private Befehlsergebnis BerufErlernenAusfuehren(Konto konto, string beruf)
    {
        if (!Daten.Berufe.TryGetValue(beruf, out var b))
            return Befehlsergebnis.Abgelehnt($"Einen Beruf „{beruf}“ gibt es nicht.");
        if (konto.Beherrscht(beruf))
            return Befehlsergebnis.Abgelehnt($"{konto.Inhaber} beherrscht den Beruf {beruf} schon.");
        var waehrung = Daten.Allgemein.Waehrung;
        if (konto.Vermoegen < b.Lehrgeld)
            return Befehlsergebnis.Abgelehnt($"Lehrgeld und Werkzeug kosten {Zahlenformat.Ganz(b.Lehrgeld)} {waehrung}.");
        konto.Investition(b.Lehrgeld);
        konto.BerufLernen(beruf);
        Melden($"{konto.Inhaber} erlernt den Beruf {beruf}.");
        return Befehlsergebnis.Ok($"{konto.Inhaber} beherrscht jetzt den Beruf {beruf} ({Zahlenformat.Ganz(b.Lehrgeld)} {waehrung} Lehrgeld). " +
                                  $"Werkstätten dieses Berufs lassen sich nun erwerben.");
    }

    private Befehlsergebnis MeisterpruefungAusfuehren(Konto konto, string beruf)
    {
        if (MeisterpruefungVerboten(konto, beruf) is { } grund)
            return Befehlsergebnis.Abgelehnt(grund);
        var grad = konto.Meistergrad(beruf) + 1;
        var p = Daten.Meistergrade!.PruefungFuer(grad)!;
        konto.Investition(p.Gebuehr); // wie das Lehrgeld: kein laufender Betriebsaufwand
        konto.GradSetzen(beruf, grad);
        var m = Daten.Meistergrade;
        var freigeschaltet = Daten.Betriebsarten.Values.FirstOrDefault(a => a.Beruf == beruf && m.GradFuerStufe(a.Stufe) == grad && a.Stufe > 1);
        var zusatz = freigeschaltet is not null ? $" Nun dürfen die Werkstätten auf Stufe {freigeschaltet.Stufe} ausgebaut werden ({freigeschaltet.Name})."
                   : grad == m.ApBonusAbGrad ? $" Höchster Meister: {m.ApBonus} Aktionspunkt mehr im Jahr." : "";
        Melden(Meldungsart.Meisterpruefung, $"{konto.Inhaber} legt die Meisterprüfung ab: {beruf} im {grad}. Grad.", haus: konto);
        return Befehlsergebnis.Ok($"{konto.Inhaber} ist nun {beruf} im {grad}. Meistergrad ({Zahlenformat.Ganz(p.Gebuehr)} {Daten.Allgemein.Waehrung} Gebühr).{zusatz}");
    }

    private Befehlsergebnis AusbauenAusfuehren(Betrieb betrieb)
    {
        if (AusbauVerboten(betrieb.Konto, betrieb) is { } grund)
            return Befehlsergebnis.Abgelehnt(grund);
        var kosten = Baupreis(betrieb.Konto, betrieb.Artdaten.AusbauKosten); // Baumeister (Lebensweise)
        var neu = Daten.Art(betrieb.Artdaten.Ausbau!.Value);
        betrieb.Konto.Investition(kosten);
        betrieb.Ausbauen(betrieb.Artdaten.Ausbau.Value, Daten.Meistergrade!.UmbauMinuten);
        var alt = betrieb.Name;
        BetriebUmbenennen(betrieb, NameNachAusbau(betrieb, betrieb.Art)); // „Gießerei an der Ostgasse“ → „Schmiede an der Ostgasse“
        var name = betrieb.Name == alt ? "" : $" Der Betrieb heißt nun {betrieb.Name}.";
        // Befehl und Stadt melden denselben Satz: So zeigt die Oberfläche nur den einen Brief „Vom Bau“ (Klicktest 23.12.2026)
        var text = $"{betrieb.Konto.Inhaber} baut {alt} aus: Stufe {neu.Stufe}, {neu.Name} ({Zahlenformat.Ganz(kosten)} {Daten.Allgemein.Waehrung}). " +
                   $"{neu.Plaetze} Arbeitsplätze, neue Waren: {string.Join(", ", NeueWaren(betrieb))}.{name}";
        Melden(text);
        return Befehlsergebnis.Ok(text);
    }

    /// <summary>Was eine Werkstatt nach dem Ausbau zusätzlich herstellen kann (bzw. gerade dazubekommen hat).</summary>
    private IEnumerable<string> NeueWaren(Betrieb betrieb)
    {
        var vorher = Daten.Betriebsarten.Values.FirstOrDefault(a => a.Ausbau == betrieb.Art)?.Produkte ?? new List<string>();
        return betrieb.Artdaten.Produkte.Where(p => !vorher.Contains(p));
    }

    private Befehlsergebnis ProduktWaehlenAusfuehren(Betrieb betrieb, ProduktWaehlen befehl)
    {
        if (!betrieb.IstWerkstatt)
            return Befehlsergebnis.Abgelehnt($"{betrieb.Name} ist keine Werkstatt und stellt nichts her.");
        if (!betrieb.Artdaten.Produkte.Contains(befehl.Ware))
            return Befehlsergebnis.Abgelehnt($"{befehl.Ware} kann eine {betrieb.Artdaten.Name} nicht herstellen.");
        if (betrieb.Produkt == befehl.Ware && betrieb.Arbeiter.All(a => a.Ware is null))
            return Befehlsergebnis.Ok($"{betrieb.Name} stellt bereits {befehl.Ware} her.");
        betrieb.Produkt = befehl.Ware;
        return Befehlsergebnis.Ok($"{betrieb.Name} stellt nun {befehl.Ware} her.");
    }

    private Befehlsergebnis FoerderungAusfuehren(Betrieb betrieb, FoerderungAufteilen befehl)
    {
        if (betrieb.Rohstoffe.Count < 2)
            return Befehlsergebnis.Abgelehnt($"{betrieb.Name} fördert nur eine Ware – da gibt es nichts aufzuteilen.");
        var zweiter = betrieb.Rohstoffe[1];
        if (befehl.Silberanteil is < 0 or > 1 || double.IsNaN(befehl.Silberanteil))
            return Befehlsergebnis.Abgelehnt($"Der Anteil für {zweiter} muss zwischen 0 % und 100 % liegen.");
        betrieb.Silberanteil = befehl.Silberanteil;
        return Befehlsergebnis.Ok($"{betrieb.Name} fördert nun zu {Zahlenformat.Ganz(befehl.Silberanteil * 100)} % {zweiter}.");
    }

    private Befehlsergebnis PersonalAusfuehren(Betrieb betrieb, PersonalSetzen befehl)
    {
        var vorher = betrieb.Belegung.GetValueOrDefault(befehl.Arbeitskraft);
        if (befehl.Anzahl > vorher && (Personal.EinstellenVerboten(betrieb, befehl.Arbeitskraft)
                                       ?? Personal.HandgeldFehlt(betrieb, befehl.Arbeitskraft, befehl.Anzahl - vorher)) is { } nurAnfaenger)
            return Befehlsergebnis.Abgelehnt(nurAnfaenger); // entlassen geht immer
        var lohn = betrieb.LohnBisHeute(betrieb.ZuletztEingestellte(befehl.Arbeitskraft, vorher - Math.Max(0, befehl.Anzahl))); // vor dem Entlassen gerechnet
        betrieb.Einstellen(befehl.Arbeitskraft, befehl.Anzahl, Statut); // prüft Statut, Plätze und Namen
        if (lohn > 0) betrieb.PersonalBuchen(lohn);
        var diff = befehl.Anzahl - vorher;
        var handgeld = diff > 0 ? Personal.HandgeldZahlen(betrieb, befehl.Arbeitskraft, diff) : 0; // erst nach dem Einstellen (Datenversion 73)
        return Befehlsergebnis.Ok(diff switch
        {
            > 0 when handgeld > 0 => $"{betrieb.Name}: {diff}× {befehl.Arbeitskraft} eingestellt (Handgeld {Zahlenformat.Ganz(handgeld)} {Daten.Allgemein.Waehrung}).",
            > 0 => $"{betrieb.Name}: {diff}× {befehl.Arbeitskraft} eingestellt.",
            < 0 => $"{betrieb.Name}: {-diff}× {befehl.Arbeitskraft} entlassen{LohnText(lohn)}.",
            _ => $"{betrieb.Name}: Belegung unverändert.",
        });
    }

    private Befehlsergebnis KarrenKaufenAusfuehren(Betrieb betrieb, KarrenKaufen befehl)
    {
        if (KarrenKaufVerboten(betrieb.Konto, betrieb, befehl.Typ) is { } grund) return Befehlsergebnis.Abgelehnt(grund);
        var karren = KarrenMitNummer(betrieb.KarrenKaufen(LogistikDaten.Karrenart(befehl.Typ))); // auch alte Namen der Arten
        return Befehlsergebnis.Ok($"{karren.Name} für {betrieb.Name} gekauft ({Zahlenformat.Ganz(karren.Daten.Preis)} {Daten.Allgemein.Waehrung}).");
    }

    private Befehlsergebnis KarrenVerkaufenAusfuehren(Betrieb betrieb, KarrenVerkaufen befehl)
    {
        if (KarrenVerkaufVerboten(betrieb.Konto, betrieb, befehl.Karren) is { } grund)
            return Befehlsergebnis.Abgelehnt(grund);
        var karren = betrieb.Karren[befehl.Karren];
        if (PreisbedingungVerletzt(KarrenErloes(karren), befehl.Mindesterloes, 0, null) is { } preis) return Befehlsergebnis.Abgelehnt(preis);
        var waehrung = Daten.Allgemein.Waehrung;
        var vorgemerkt = karren.Vormerkung is not null;
        var abgeladen = karren.Abladen(karren.StandortVon(this) ?? betrieb); // ins Lager wie bei jeder Heimkehr; dass alles hineinpasst, ist geprüft
        var erloes = KarrenErloes(karren);
        if (erloes > 0) betrieb.Konto.Verkauf(erloes);
        Marktbuchungen.Freigeben(karren);
        betrieb.KarrenEntfernen(karren);
        var zusatz = (abgeladen.Count > 0 ? $" Die Ladung ({string.Join(", ", abgeladen.Select(x => $"{x.Value} {x.Key}"))}) liegt im Lager." : "") +
                     (vorgemerkt ? " Der vorgemerkte Handelsauftrag verfällt." : "");
        return Befehlsergebnis.Ok(karren.Startkarren
            ? $"{karren.Name} von {betrieb.Name} ist abgegeben – er gehörte zur Startausstattung und bringt nichts.{zusatz}"
            : $"{karren.Name} von {betrieb.Name} ist verkauft ({Zahlenformat.Ganz(erloes)} {waehrung}).{zusatz}");
    }

    private static Befehlsergebnis VormerkungVerwerfen(Betrieb betrieb, int nr)
    {
        if (nr < 0 || nr >= betrieb.Karren.Count) return Befehlsergebnis.Abgelehnt($"{betrieb.Name} hat keinen Karren Nr. {nr + 1}.");
        var karren = betrieb.Karren[nr];
        if (karren.Vormerkung is null) return Befehlsergebnis.Abgelehnt($"Für {karren.Name} ist nichts vorgemerkt.");
        karren.Vormerkung = null;
        return Befehlsergebnis.Ok($"Der vorgemerkte Auftrag für {karren.Name} ist verworfen.");
    }

    private Befehlsergebnis ZurueckhaltenAusfuehren(Betrieb betrieb, WareZurueckhalten befehl)
    {
        if (!Daten.Waren.ContainsKey(befehl.Ware) && !betrieb.HaeltZurueck(befehl.Ware)) // (was ein alter Spielstand schon zurückhält, lässt sich lösen)
            return Befehlsergebnis.Abgelehnt($"Eine Ware „{befehl.Ware}“ gibt es nicht.");
        betrieb.Zurueckhalten(befehl.Ware, befehl.Zurueckhalten);
        return Befehlsergebnis.Ok(befehl.Zurueckhalten
            ? $"{befehl.Ware} bleibt im Lager von {betrieb.Name} – der Karren verkauft es nicht mehr von selbst."
            : $"{befehl.Ware} darf wieder zum Markt.");
    }

    private Befehlsergebnis EskorteAusfuehren(Betrieb betrieb, EskorteWaehlen befehl)
    {
        if (befehl.Karren < 0 || befehl.Karren >= betrieb.Karren.Count)
            return Befehlsergebnis.Abgelehnt($"{betrieb.Name} hat keinen Karren Nr. {befehl.Karren + 1}.");
        if (!Daten.Logistik.Eskorten.ContainsKey(befehl.Eskorte))
            return Befehlsergebnis.Abgelehnt($"Das Geleit „{befehl.Eskorte}“ gibt es nicht.");
        if (!Wache.EskorteVerfuegbar(befehl.Eskorte))
            return Befehlsergebnis.Abgelehnt($"{befehl.Eskorte}: nur, solange ein Haus ein Wachhaus mit Leuten führt.");
        var karren = betrieb.Karren[befehl.Karren];
        karren.Eskorte = befehl.Eskorte;
        return Befehlsergebnis.Ok($"{karren.Name} von {betrieb.Name} fährt nun " + (befehl.Eskorte == "Keine" ? "ohne Geleit." : $"mit Geleit „{befehl.Eskorte}“."));
    }

    private Befehlsergebnis WaechterAusfuehren(Betrieb betrieb, WaechterSetzen befehl)
    {
        if (Daten.Gauner is not { } g)
            return Befehlsergebnis.Abgelehnt("Ohne Unterwelt braucht es keine Wächter.");
        if (betrieb.Waechter == befehl.Angestellt)
            return Befehlsergebnis.Ok($"{betrieb.Name} hat {(befehl.Angestellt ? "schon einen" : "keinen")} Wächter.");
        var lohn = betrieb.WaechterlohnBisHeute; // vor dem Entlassen gerechnet; beim Einstellen ist noch keiner da
        betrieb.WaechterSetzen(befehl.Angestellt);
        if (lohn > 0) betrieb.PersonalBuchen(lohn);
        return Befehlsergebnis.Ok(befehl.Angestellt
            ? $"{betrieb.Name} stellt einen Wächter ein ({Zahlenformat.Ganz(g.WaechterKosten)} {Daten.Allgemein.Waehrung} im Jahr)."
            : $"{betrieb.Name} entlässt den Wächter{LohnText(lohn)}.");
    }

    private Befehlsergebnis NachtfahrtAusfuehren(Betrieb betrieb, NachtfahrtErlauben befehl)
    {
        if (befehl.Karren < 0 || befehl.Karren >= betrieb.Karren.Count)
            return Befehlsergebnis.Abgelehnt($"{betrieb.Name} hat keinen Karren Nr. {befehl.Karren + 1}.");
        var karren = betrieb.Karren[befehl.Karren];
        karren.NachtsFahren = befehl.Erlaubt;
        return Befehlsergebnis.Ok($"{karren.Name} von {betrieb.Name} fährt {(befehl.Erlaubt ? "nun auch" : "nicht mehr")} nachts.");
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Speichern
    // ═════════════════════════════════════════════════════════════════════════

    internal WirtschaftStand Sichern() => new()
    {
        Statut = Statut,
        ZufallWuerfe = _zufall.Wuerfe,
        ReihenfolgeWuerfe = _reihenfolge.Wuerfe,
        Konten = _konten.Select(k => k.Sichern()).ToList(),
        Betriebe = _betriebe.Select(b => b.Sichern(_konten.IndexOf(b.Konto), Uhr.VergangeneMinuten / Spielzeit.MinutenProTag)).ToList(),
        Markt = Markt.Staende.ToDictionary(s => s.Ware, s => s.Sichern()),
        Rivalen = _rivalen.Select(r => r.Sichern(_konten.IndexOf(r.Konto))).ToList(),
        KarrenAutomatisch = KarrenAutomatisch ? null : false,
        LetzteKarrenkennung = _letzteKarrenkennung,
        Rat = Rat.Sichern(k => _konten.IndexOf(k)),
        Familien = Familien.IstAktiv ? Familien.Sichern(k => _konten.IndexOf(k)) : null,
        Justiz = Justiz.IstAktiv ? Justiz.Sichern(k => _konten.IndexOf(k)) : null,
        Gauner = Gauner.IstAktiv ? Gauner.Sichern(k => _konten.IndexOf(k)) : null,
        Gesundheit = Gesundheit.IstAktiv ? Gesundheit.Sichern(k => _konten.IndexOf(k)) : null,
        Gastwirtschaft = Gastwirtschaft.IstAktiv ? Gastwirtschaft.Sichern() : null,
        Kirche = Kirchenwesen.IstAktiv ? Kirchenwesen.Sichern(k => _konten.IndexOf(k)) : null,
        Diebe = Diebe.IstAktiv ? Diebe.Sichern(k => _konten.IndexOf(k)) : null,
        Wache = Wache.IstAktiv ? Wache.Sichern(k => _konten.IndexOf(k)) : null,
        Bank = Bank.IstAktiv ? Bank.Sichern(k => _konten.IndexOf(k)) : null,
        Parfum = Duft.IstAktiv ? Duft.Sichern(k => _konten.IndexOf(k)) : null,
        Glaube = Glaube.IstAktiv ? Glaube.Sichern(k => _konten.IndexOf(k)) : null,
        Einwohner = Einwohnerschaft.IstAktiv ? Einwohnerschaft.Sichern() : null,
        Abgegeben = AbgegebeneSichern(),
        FruehereNamen = _fruehereNamen.Count > 0 ? _fruehereNamen.ToList() : null,
        Bauen = Bauen.Sichern(k => _konten.IndexOf(k)),
        Startreihenfolge = Startreihenfolge?.Sichern(k => _konten.IndexOf(k)),
        WerkstattWuerfe = Werkstaetten.Wuerfe,
        Wegebau = Wegebau.Sichern(k => _konten.IndexOf(k)),
        Schiffahrt = Schiffahrt.Sichern(k => _konten.IndexOf(k)),
        Marktbuchungen = Marktring is null ? null : Marktbuchungen.Sichern(),
        Stadtkasse = Kasse.Sichern(),
        Ratsantraege = Kasse.IstAktiv ? Ratsantraege.Sichern(k => _konten.IndexOf(k)) : null,
        Befugnisse = Kasse.IstAktiv ? Befugnisse.Sichern(k => _konten.IndexOf(k)) : null,
        Meinungen = Meinungen.Sichern(k => _konten.IndexOf(k)),
        Blitz = Blitz.IstAktiv ? Blitz.Sichern(k => _konten.IndexOf(k)) : null,
        Geheimnisse = Geheimnisse.IstAktiv ? Geheimnisse.Sichern(k => _konten.IndexOf(k)) : null,
        Entscheidungen = Entscheidungen.Sichern(k => _konten.IndexOf(k)),
    };

    /// <summary>
    /// Stellt den gespeicherten Zustand her. Wird direkt nach dem Erzeugen aufgerufen,
    /// solange die Stadtwirtschaft noch leer ist. Die Reihenfolge der Listen bleibt erhalten –
    /// sie bestimmt z. B., in welcher Reihenfolge die Karren gemischt werden.
    /// </summary>
    internal void Wiederherstellen(WirtschaftStand s)
    {
        if (_konten.Count > 0 || _betriebe.Count > 0)
            throw new InvalidOperationException("Wiederherstellen geht nur in eine leere Stadtwirtschaft.");

        Statut = s.Statut;
        KarrenAutomatisch = s.KarrenAutomatisch ?? true;
        _zufall = new Zufallsquelle(_zufall.Startwert, s.ZufallWuerfe);
        _reihenfolge = new Zufallsquelle(_reihenfolge.Startwert, s.ReihenfolgeWuerfe);

        _konten.AddRange(s.Konten.Select(Konto.Wiederherstellen));
        foreach (var k in _konten) { k.Stadtkasse = Kasse.Buchen; k.FeuersteuerAnteil = () => Kasse.FeuersteuerAnteil; }
        Wohnen.AlteStaendeErgaenzen(_konten.Where((_, i) => s.Konten[i].WohnhausStufe is null));
        if (s.FruehereNamen is { } fruehere) _fruehereNamen.AddRange(fruehere); // zuerst: Steckbriefe und Plätze fragen danach
        Bauen.Wiederherstellen(s.Bauen, _konten); // vor den Hauswerten: Ein laufender Umzug zählt schon
        Wohnen.HauswerteNachDemLaden(_konten);
        foreach (var bs in s.Betriebe)
        {
            var betrieb = new Betrieb(bs.Name, bs.Art, _konten[bs.Konto], Daten, jetzt: () => Uhr.VergangeneMinuten, steckbrief: Personal.Steckbrief,
                hauswirkung: Hauswirkung) { NeueKarrenkennung = NeueKarrenkennung };
            betrieb.Wiederherstellen(bs);
            _betriebe.Add(betrieb);
        }
        KarrenkennungenNachDemLaden(s.LetzteKarrenkennung);
        AbgegebeneWiederherstellen(s.Abgegeben);
        foreach (var (ware, stand) in s.Markt)
            if (Markt.Staende.Any(x => x.Ware == ware))
                Markt[ware].Wiederherstellen(stand);
        foreach (var b in _betriebe) // alte Spielstände kennen keine Berufe: Wer einen Betrieb hat, beherrscht ihn
            b.Konto.BerufLernen(b.Artdaten.Beruf);
        foreach (var rs in s.Rivalen)
        {
            var rivale = new KiRivale(_konten[rs.Konto], rs.Profil, this);
            rivale.Wiederherstellen(rs);
            _rivalen.Add(rivale);
        }
        if (s.Rat is { } rat)
            Rat.Wiederherstellen(rat, _konten);
        if (s.Familien is { } familien && Familien.IstAktiv)
        {
            Familien.Wiederherstellen(familien, _konten);
            foreach (var b in _betriebe) b.HauswirkungNeu(); // Knoten der Lebensweise kennt der Betrieb erst jetzt
        }
        if (s.Justiz is { } justiz && Justiz.IstAktiv)
            Justiz.Wiederherstellen(justiz, _konten);
        if (s.Gauner is { } gauner && Gauner.IstAktiv)
            Gauner.Wiederherstellen(gauner, _konten);
        if (s.Gesundheit is { } gesundheit && Gesundheit.IstAktiv)
            Gesundheit.Wiederherstellen(gesundheit, _konten);
        if (s.Gastwirtschaft is { } gast && Gastwirtschaft.IstAktiv)
            Gastwirtschaft.Wiederherstellen(gast);
        if (s.Kirche is { } kirchenStand && Kirchenwesen.IstAktiv)
            Kirchenwesen.Wiederherstellen(kirchenStand, _konten);
        if (s.Diebe is { } diebeStand && Diebe.IstAktiv)
            Diebe.Wiederherstellen(diebeStand, _konten);
        if (s.Wache is { } wacheStand && Wache.IstAktiv)
            Wache.Wiederherstellen(wacheStand, _konten);
        if (s.Bank is { } bankStand && Bank.IstAktiv)
            Bank.Wiederherstellen(bankStand, _konten);
        if (s.Parfum is { } parfumStand && Duft.IstAktiv)
            Duft.Wiederherstellen(parfumStand, _konten);
        if (s.Glaube is { } glaubeStand && Glaube.IstAktiv)
            Glaube.Wiederherstellen(glaubeStand, _konten);
        Meinungen.Wiederherstellen(s.Meinungen, s.Rat?.Gunst, _konten); // nach Rat und Familien: alte Gunst → Grund „Geschenke“
        if (Geheimnisse.IstAktiv) Geheimnisse.Wiederherstellen(s.Geheimnisse, _konten); // nach Rat und Familien (Kennungen der Inhaber)
        if (s.Einwohner is { } einwohnerStand && Einwohnerschaft.IstAktiv)
            Einwohnerschaft.Wiederherstellen(einwohnerStand);
        Werkstaetten.Wiederherstellen(s.WerkstattWuerfe);
        Wegebau.Wiederherstellen(s.Wegebau, _konten);
        Schiffahrt.Wiederherstellen(s.Schiffahrt, _konten);
        Marktbuchungen.Wiederherstellen(s.Marktbuchungen); // nach Betrieben, Karren und Plätzen
        Kasse.Wiederherstellen(s.Stadtkasse); // alte Spielstände: Startbestand der Karte, Steuersatz aus den Daten
        Ratsantraege.Wiederherstellen(s.Ratsantraege, _konten);
        Befugnisse.Wiederherstellen(s.Befugnisse, _konten);
        Blitz.Wiederherstellen(s.Blitz, _konten); // nach Konten und Betrieben: Ziele per Name und Kontonummer
        Entscheidungen.Wiederherstellen(s.Entscheidungen, _konten); // alte Spielstände: leer, der Abgleich der ersten Minute legt sie neu an
        Startreihenfolge = Partie.Startreihenfolge.Wiederherstellen(this, s.Startreihenfolge); // nach Konten und Grundstücken
        ToteBetriebeFreigeben(); // alte Spielstände: Betriebe toter Häuser standen still – nun stehen sie zum Verkauf
        EinwohnerZaehlen();
    }

    /// <summary>Das größte Reinvermögen der Häuser im Spiel (ohne bankrotte und erloschene; 0, wenn keines mehr spielt) – für das Zielvermögen.</summary>
    public double HoechstesVermoegen => _konten.Where(k => k.IstAktiv).Select(k => k.Reinvermoegen).DefaultIfEmpty(0).Max();
}
