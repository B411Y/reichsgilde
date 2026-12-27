using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;

namespace Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Fahrzeit der Karren nach Weglänge und Karrenart (Abschnitt <c>logistik.weglaenge</c>, Datenversion 65; Entscheidung des Nutzers vom 31.10.2026).
///
///   • Hat die Karte Wege, sucht der Kern einmal je Betrieb den Weg der Karren zum Markt (<see cref="Karrennetz"/>, Hin- und Rückweg als Stücke
///     mit Länge, Anstieg, Fahrbahn und Belag). Mit Datenversion 65 ist das dieselbe Strecke, die das Bild fährt (<see cref="Karrenweg"/>,
///     <see cref="Karrenverlauf"/>): vom Halteplatz am Modell über den Hof und den Zubringer zum nächsten Weg, über alle Wege (Gassen und Fußwege
///     teurer) bis zum Halt 3,5 m vor dem Pflaster, zurück denselben Weg. Vorher (alte Daten) vom nächsten Punkt einer Karrenstraße zur Mitte des
///     Platzes, nur über Karrenstraßen. Hat die Stadt mehrere Marktplätze (ein Stadtmarkt mit gemeinsamen Preisen und gemeinsamem Bestand), fährt
///     der Karren zum nächsten (<see cref="MarktplatzVon"/>).
///   • Ein Karren fährt so schnell wie seine Art (<see cref="KarrenDaten.Tempo"/>: Pferdekarren 0,88, Handkarren 1,1, Großer Pferdekarren 1,43 Meter je Sekunde bei
///     Tempo 1, umgerechnet in Meter je Spielminute über <see cref="Zeit.Taktgeber.SekundenJeSpielminute"/>, fest mit der Standard-Rundendauer)
///     – bei 15 Minuten je Runde genau so schnell, wie man ihn im Bild fahren sieht. Jedes Stück dauert Länge ÷ Tempo × <see cref="Zeitfaktor"/>:
///       – Steigung (Kartenwerkstatt, Schritt 5b, <c>logistik.steigung</c>): bergauf ab 6 % länger, bergab und eben wie auf ebenem Weg;
///       – Belag (Schritt 5d, <c>wegebau</c>): auf dem Fahrweg (Bezug) wie angegeben, auf Kies und Pflaster schneller (höchstens 15 %,
///         <c>wegebau.ausbauHoechstens</c>), auf Trampelpfaden langsamer.
///     Furten und Fähren (Schritt 5c, <c>logistik.wasser</c>) kosten ihre Minuten dazu (<see cref="WasserDaten.Aufschlag"/>), Brücken nichts.
///     Die Summe auf ganze Minuten, mindestens <see cref="WeglaengeDaten.MindestMinuten"/>, höchstens <see cref="WeglaengeDaten.HoechstMinuten"/>
///     (eine gekappte Fahrt dauert im Bild länger: Der Karren fährt dort in seinem Tempo weiter und kehrt am Markt sofort um).
///   • Keine Karte, kein Platz oder kein Weg zum Markt: die feste Fahrzeit des Arbeitsorts (<c>logistik.fahrzeiten</c>: Werkstatt 30, Umland 120).
///   • Alte Daten ohne <c>logistik.weglaenge</c> (vor Datenversion 65): die feste Fahrzeit, mit Steigung und Belag nach Länge gemittelt
///     malgenommen, dazu Furten und Fähren – für alle Karrenarten gleich, wie bis PR #182.
///   • Hafen als Handelsort (Datenversion 73, <see cref="SchiffshandelDaten.KarrenZumHafen"/>; Nutzer, 08.11.2026): Hat die Karte einen Hafen,
///     rechnet der Kern je Betrieb auch die Strecke zum nächsten Hafen (dieselbe Wegwahl wie zum Marktplatz, Halt 3,5 m vor der Fläche des
///     Hafens; <see cref="FahrtenZumHafen"/>). Ein Karren, der zum Handeln aufbricht, fährt zum Hafen, wenn der offen ist
///     (<see cref="Schiffahrt.HafenOffen"/>: nicht im Winter, nicht im Eis) und Hin- und Rückfahrt dorthin kürzer dauern als zum Marktplatz
///     (<see cref="FaehrtZumHafen"/>); bei Gleichstand zum Marktplatz. Er merkt sich das Ziel für die ganze Fahrt (<see cref="Karren.ZielHafen"/>,
///     im Spielstand) – schließt der Hafen unterwegs, fährt er die Fahrt trotzdem zu Ende. Gehandelt wird am Hafen mit demselben Markt.
///   • Der Belag ändert sich zum Jahreswechsel und wenn ein Ausbau fertig ist; dann rechnet der Kern die Fahrzeiten neu
///     (<see cref="FahrzeitenVeraltet"/>). Nichts davon steht im Spielstand: Karte und Daten sind dieselben, also auch die Strecken; der Belag
///     steht im Stand des Wegebaus, die Ankunft jedes Karrens als Spielminute.
/// </summary>
public sealed partial class Stadtwirtschaft
{
    private Karrennetz? _karrennetz;

    /// <summary>Gerechnete Fahrzeiten je Betrieb und Karrenart (hin, zurück).</summary>
    private readonly Dictionary<Betrieb, Dictionary<string, (int Hin, int Zurueck)>> _fahrzeiten = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// Strecke je Betrieb (hin, zurück), der Marktplatz, zu dem sie führt (null: die Karte hat keinen, dann der Ursprung), und ihr Verlauf (nur mit
    /// Datenversion 65 und einem Weg, sonst null).
    /// </summary>
    private readonly Dictionary<Betrieb, (IReadOnlyList<Fahrtstueck> Hin, IReadOnlyList<Fahrtstueck> Zurueck, Kartengebaeude? Markt, IReadOnlyList<Kartenort>? Punkte)> _strecken =
        new(ReferenceEqualityComparer.Instance);

    /// <summary>Gerechnete Fahrzeiten zum Hafen je Betrieb und Karrenart (hin, zurück; Datenversion 73).</summary>
    private readonly Dictionary<Betrieb, Dictionary<string, (int Hin, int Zurueck)>> _fahrzeitenHafen = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// Strecke je Betrieb zum nächsten Hafen (hin, zurück, der Hafen, der Verlauf) – null: kein Weg zum Hafen (Datenversion 73,
    /// <see cref="FahrtenZumHafen"/>).
    /// </summary>
    private readonly Dictionary<Betrieb, (IReadOnlyList<Fahrtstueck> Hin, IReadOnlyList<Fahrtstueck> Zurueck, Kartengebaeude Hafen, IReadOnlyList<Kartenort>? Punkte)?> _streckenHafen =
        new(ReferenceEqualityComparer.Instance);

    /// <summary>Der Belag hat sich geändert: Die Fahrzeiten werden beim nächsten Mal neu gerechnet (die Strecken bleiben).</summary>
    internal void FahrzeitenVeraltet()
    {
        _fahrzeiten.Clear();
        _fahrzeitenHafen.Clear();
    }

    /// <summary>
    /// Für welche Lage die gemerkten Fahrzeiten gelten: Jahreszeit (Schlamm) und Eis auf dem Fluss (Fähre). Ändert sie sich, gelten sie nicht mehr –
    /// gleich in der ersten Minute, auch für Befehle vor dem Takt dieser Minute und unabhängig davon, ob die Oberfläche vorher gefragt hat (Befund der Prüfung).
    /// </summary>
    private (Zeit.Jahreszeit, bool)? _fahrzeitenLage;

    /// <summary>
    /// Das Netz der Wege der Karte, auf denen Karren fahren (null ohne Karte) – einmal gebaut, die Karte einer Partie ändert sich nicht. Mit der
    /// Fahrzeit nach Weglänge (<c>logistik.weglaenge</c>, Datenversion 65) sind Marktplätze Kreuzungen (<see cref="Karrennetz.Marktlinien"/>) und
    /// Gassen, Fußwege und Leinpfade gehören dazu (teurer für die Wahl des Weges, <see cref="Karrennetz.Wegkosten"/>); vorher nur die Karrenstraßen.
    /// Ein alter Spielstand bringt seine alten Daten mit und fährt auf dem Netz, mit dem er gespeichert wurde.
    /// </summary>
    public Karrennetz? Karrennetz => Karte is { } k ? _karrennetz ??= k.KarrennetzGemerkt(marktlinien: NachWeglaengeGerechnet, alleWege: NachWeglaengeGerechnet) : null;

    /// <summary>
    /// Die Werte für Furten und Fähren (<c>logistik.wasser</c>), wenn auf der Karte etwas Karren aufhalten kann – sonst null (Furten und Fähren kosten
    /// dann nichts, wie bis Schritt 5c). Bis Datenversion 64 eine Furt an einer Karrenstraße oder eine Fähre (<see cref="Wasserplan.HaeltAuf"/>), mit
    /// dem Netz aller Wege auch eine Furt an einer Gasse, einem Fußweg oder Leinpfad (Befund der Prüfung). Die Darstellung nimmt dieselben Werte.
    /// Solange der Fluss zugefroren ist (strenger Winter, Datenversion 69), kostet eine Fähre <see cref="StrengerWinterDaten.FaehreMinuten"/>.
    /// </summary>
    public WasserDaten? Wasserhalt => Jahreszeiten.MitEis(Daten.Logistik.Wasser is { } w && Karte is { } k
        && (k.Wasserplan.HaeltAuf || (NachWeglaengeGerechnet && k.Wasserplan.Querungen.Any(q => q.Art == Uebergangsart.Furt))) ? w : null);

    /// <summary>
    /// Die feste Fahrzeit des Arbeitsorts (<c>logistik.fahrzeiten</c>), aus dem Umland im Frühling mal <see cref="Jahreszeitenwesen.SchlammUmland"/>
    /// (Landwege ohne Strecke auf der Karte; Datenversion 69).
    /// </summary>
    private int FesteFahrzeit(Arbeitsort ort)
    {
        var basis = Daten.Logistik.FahrzeitAb(ort);
        return ort == Arbeitsort.Umland && Jahreszeiten.SchlammUmland is var f && f != 1 ? Minuten(basis * f) : basis;
    }

    /// <summary>Rechnet der Kern die Fahrzeit nach Weglänge (Abschnitt <c>logistik.weglaenge</c>, Datenversion 65)? Dann auch auf derselben Strecke wie das Bild.</summary>
    private bool NachWeglaengeGerechnet => Daten.Logistik.Weglaenge is not null;

    /// <summary>Die Daten dieser Karrenart, wenn der Kern ihre Fahrzeit nach der Weglänge rechnet (Abschnitt <c>logistik.weglaenge</c> und ein Tempo).</summary>
    private KarrenDaten? NachWeglaenge(string karrenTyp) =>
        Daten.Logistik.Weglaenge is not null && Daten.Logistik.Karren.TryGetValue(karrenTyp, out var k) && k.Tempo > 0 ? k : null;

    /// <summary>
    /// Wie lange dieser Karren fährt (Spielminuten): <paramref name="zumMarkt"/> zum Handelsort seiner Fahrt, sonst zurück zu seinem Betrieb.
    /// Der Handelsort ist der Marktplatz oder – wenn er dorthin aufgebrochen ist (<see cref="Karren.ZielHafen"/>) – der Hafen.
    /// </summary>
    public int Fahrzeit(Karren karren, bool zumMarkt) =>
        karren.ZielHafen && FahrzeitZumHafen(karren.Heimat, karren.Typ, zumMarkt) is { } hafen ? hafen
        : Gewohnt(karren) ? Fahrzeit(karren.Heimat, karren.Typ, zumMarkt)
        : MinutenAuf(Marktweg(karren) is { } weg ? zumMarkt ? weg.Hin : weg.Zurueck : null, karren.Typ, FesteFahrzeit(karren.Heimat.Ort));

    /// <summary>Fährt er zum gewohnten Markt seines Betriebs (oder steht dort)? Nein nur, wenn er am neuen Platz keinen Halt fand oder der Spieler ihn von einem anderen Betrieb schickte.</summary>
    internal bool Gewohnt(Karren karren) =>
        karren.MarktKennung is not { } kennung || MarktwegVon(karren.Heimat, karren.Typ)?.Ziel.Kennung is not { } nah || nah == kennung;

    /// <summary>Der Weg dieses Karrens zu seinem Markt und zurück (nur Karten mit Ringfahrbahn).</summary>
    private Handelsweg? Marktweg(Karren karren) => MarktwegVon(karren.Heimat, karren.Typ, karren.MarktKennung);

    /// <summary>
    /// Wie lange dieser Karren zum Handeln führe, wenn er jetzt aufbräche (Spielminuten): zum Hafen, wenn er jetzt dorthin führe
    /// (<see cref="FaehrtZumHafen"/>), sonst zum Marktplatz.
    /// </summary>
    public int FahrzeitBeiAbfahrt(Karren karren) =>
        FaehrtZumHafen(karren.Heimat, karren.Typ) && FahrzeitZumHafen(karren.Heimat, karren.Typ, true) is { } hafen
            ? hafen : Fahrzeit(karren.Heimat, karren.Typ, zumMarkt: true);

    /// <summary>
    /// Führe ein Karren der Art <paramref name="karrenTyp"/> von diesem Betrieb jetzt zum Hafen statt zum Marktplatz (Datenversion 73)? Ja, wenn
    /// Karren zum Hafen fahren (<see cref="Schiffahrt.KarrenZumHafen"/>), der Hafen offen ist (<see cref="Schiffahrt.HafenOffen"/>: nicht im
    /// Winter, nicht im Eis), es einen Weg dorthin gibt und Hin- und Rückfahrt zum Hafen kürzer dauern als zum Marktplatz. Bei Gleichstand
    /// der Marktplatz.
    /// </summary>
    public bool FaehrtZumHafen(Betrieb betrieb, string karrenTyp)
    {
        if (!Schiffahrt.KarrenZumHafen || !Schiffahrt.HafenOffen) return false;
        if (FahrzeitZumHafen(betrieb, karrenTyp, true) is not { } hin || FahrzeitZumHafen(betrieb, karrenTyp, false) is not { } zurueck) return false;
        return hin + zurueck < Fahrzeit(betrieb, karrenTyp, zumMarkt: true) + Fahrzeit(betrieb, karrenTyp, zumMarkt: false);
    }

    /// <summary>
    /// Wie lange ein Karren der Art <paramref name="karrenTyp"/> von diesem Betrieb zum nächsten Hafen fährt (<paramref name="hin"/>) bzw. von
    /// dort zurück (Spielminuten; Datenversion 73) – dieselbe Rechnung wie zum Marktplatz (<see cref="Fahrzeit(Betrieb, string, bool)"/>: Weglänge,
    /// Tempo der Art, Steigung, Belag, Schlamm, Furten und Fähren, Mindest- und Höchstdauer). Null, wenn die Karren nicht zum Hafen fahren
    /// (<see cref="Schiffahrt.KarrenZumHafen"/>), es keinen Weg dorthin gibt oder die Art ohne Tempo fährt. Ob der Hafen offen ist, spielt
    /// hier keine Rolle.
    /// </summary>
    public int? FahrzeitZumHafen(Betrieb betrieb, string karrenTyp, bool hin)
    {
        if (NachWeglaenge(karrenTyp) is null || StreckeZumHafen(betrieb, karrenTyp) is not var (wegHin, wegZurueck, _, _)) return null;
        LageAbgleichen();
        if (!_fahrzeitenHafen.TryGetValue(betrieb, out var jeArt))
            _fahrzeitenHafen[betrieb] = jeArt = new Dictionary<string, (int, int)>(StringComparer.Ordinal);
        if (!jeArt.TryGetValue(karrenTyp, out var zeiten))
            jeArt[karrenTyp] = zeiten = Zeiten(wegHin, wegZurueck, karrenTyp, FesteFahrzeit(betrieb.Ort));
        return hin ? zeiten.Hin : zeiten.Zurueck;
    }

    /// <summary>
    /// Gelten die gemerkten Fahrzeiten noch? Ändert sich die Lage (Jahreszeit für den Schlamm, Eis für die Fähre), vergessen der Weg zum
    /// Marktplatz und der zum Hafen ihre Zeiten.
    /// </summary>
    private void LageAbgleichen()
    {
        if (Jahreszeiten.IstAktiv && (Uhr.Jahreszeit, Jahreszeiten.FlussZugefroren) is var lage && lage != _fahrzeitenLage)
        {
            _fahrzeiten.Clear();
            _fahrzeitenHafen.Clear();
            _fahrzeitenLage = lage;
        }
    }

    /// <summary>
    /// Wie lange ein Karren der Art <paramref name="karrenTyp"/> von diesem Betrieb fährt (Spielminuten): <paramref name="zumMarkt"/> zum Markt,
    /// sonst zurück. Nach Weglänge und Tempo der Art (siehe oben); die Darstellung fährt den Karren bei der Standard-Rundendauer in dieser Zeit
    /// (bis auf die Rundung auf ganze Minuten) – nur eine Fahrt, die die Höchstdauer kappt, dauert im Bild länger, und eine unter der Mindestdauer
    /// (ein Betrieb direkt am Platz) kürzer: Dann wartet der Karren am Markt (das Tempo bleibt fest).
    /// </summary>
    public int Fahrzeit(Betrieb betrieb, string karrenTyp, bool zumMarkt)
    {
        var basis = FesteFahrzeit(betrieb.Ort);
        if (!NachStrecke(karrenTyp)) return basis;
        LageAbgleichen();
        if (!_fahrzeiten.TryGetValue(betrieb, out var jeArt))
            _fahrzeiten[betrieb] = jeArt = new Dictionary<string, (int, int)>(StringComparer.Ordinal);
        if (!jeArt.TryGetValue(karrenTyp, out var zeiten))
        {
            if (Fahrten(betrieb, karrenTyp) is not var (hin, zurueck)) return basis; // noch kein Platz: nicht merken, er kann noch kommen
            jeArt[karrenTyp] = zeiten = Zeiten(hin, zurueck, karrenTyp, basis);
        }
        return zumMarkt ? zeiten.Hin : zeiten.Zurueck;
    }

    /// <summary>
    /// Wie lange ein Karren der Art <paramref name="karrenTyp"/> führe (Spielminuten, <paramref name="zumMarkt"/> hin, sonst zurück), wenn an diesem
    /// Bauort die Werkstatt aus <paramref name="ort"/> stünde (Lage, Drehung, Betriebsart): dieselbe Rechnung wie <see cref="Fahrzeit(Betrieb, string, bool)"/>
    /// nach dem Bau – Strecke wie im Bild vom Halteplatz des Modells zum nächsten Marktplatz, Belag von jetzt. Null ohne Karte, ohne Bauwesen oder
    /// wenn die Betriebsart keine Werkstatt in der Stadt ist; die feste Zeit, wenn der Kern sie auch für den gebauten Betrieb nähme (kein Weg,
    /// keine Fahrzeit nach Weglänge, Steigung, Wasser oder Belag). Ändert nichts – für Messungen (Ausbau) und die Wahl eines Bauplatzes.
    /// </summary>
    public int? FahrzeitAmBauort(WerkstattBauen ort, string karrenTyp, bool zumMarkt = true)
    {
        if (Karte is not { } karte || Karrennetz is not { } netz || !Bauen.IstAktiv || !Daten.Betriebsarten.TryGetValue(ort.Art, out var artDaten)
            || !artDaten.InDerStadt)
            return null;
        var basis = FesteFahrzeit(artDaten.Ort);
        if (!NachStrecke(karrenTyp)) return basis;
        var (hin, zurueck) = StreckeAmBauort(ort, artDaten, karte, netz, karrenTyp);
        var zeiten = Zeiten(hin, zurueck, karrenTyp, basis);
        return zumMarkt ? zeiten.Hin : zeiten.Zurueck;
    }

    /// <summary>
    /// Wie <see cref="FahrzeitAmBauort"/>, aber zum nächsten Hafen (Datenversion 73; wie <see cref="FahrzeitZumHafen"/> nach dem Bau). Null, wenn
    /// die Karren nicht zum Hafen fahren, ohne Weg dorthin, ohne Tempo der Art oder wenn die Betriebsart keine Werkstatt in der Stadt ist. Ändert nichts.
    /// </summary>
    public int? FahrzeitZumHafenAmBauort(WerkstattBauen ort, string karrenTyp, bool hin = true)
    {
        if (!NachWeglaengeGerechnet || NachWeglaenge(karrenTyp) is null || !Schiffahrt.KarrenZumHafen || Karte is not { } karte
            || Karrennetz is not { } netz || !Bauen.IstAktiv || !Daten.Betriebsarten.TryGetValue(ort.Art, out var artDaten) || !artDaten.InDerStadt)
            return null;
        var platz = Bauen.PlatzAmBauort(ort);
        var (wegHin, wegZurueck, hafen, _) = StreckeAb(Karrenweg.Start(platz, ort.Art, artDaten, karte.Katalog), karrenTyp, zumHafen: true);
        if (wegHin.Count == 0 || hafen is null) return null;
        var zeiten = Zeiten(wegHin, wegZurueck, karrenTyp, FesteFahrzeit(artDaten.Ort));
        return hin ? zeiten.Hin : zeiten.Zurueck;
    }

    /// <summary>
    /// Wie weit es von einem Gebäude auf dieser Fläche zur Stadtmitte ist: So viele Spielminuten fährt ein Handkarren zum nächsten Marktplatz – Strecke und
    /// Rechnung wie in <see cref="FahrzeitAmBauort"/>, nur für jedes Gebäude und jeden Beruf gleich (auch für Gardist und Geldleiher, die keinen Karren
    /// haben) und von der Vorderkante statt vom Halteplatz. Ohne Weg zum Markt die Höchstdauer. Null ohne Karte oder ohne Fahrzeit nach Weglänge
    /// (alte Daten): Dann ist keine Stelle näher als eine andere. Schnell genug für alle Startstellen auf einmal (<see cref="Partie.Startreihenfolge"/>).
    /// </summary>
    internal int? MinutenZurStadtmitte(Hausflaeche gebaeude)
    {
        if (Karte is not { } karte || Karrennetz is not { } netz || NachWeglaenge("Handkarren") is not { } handkarren) return null;
        var (x, z) = gebaeude.Eingang;
        var tuer = new Kartenort(x, z);
        if (Marktwege is { } wege) return NachLaenge(netz.Marktweg(tuer, () => wege.VonDerHaustuer(tuer)), handkarren, Daten.Logistik.Weglaenge!.HoechstMinuten);
        return NachLaenge(netz.Marktweg(tuer, () => StreckeWieImBild((tuer, tuer), karte, netz, vomZielGesucht: true).Hin), handkarren, Daten.Logistik.Weglaenge!.HoechstMinuten);
    }

    /// <summary>Die Strecke (hin, zurück), die eine Werkstatt an diesem Bauort hätte – wie <see cref="Fahrten"/> nach dem Bau (für Tests auch mit alten Daten).</summary>
    internal (IReadOnlyList<Fahrtstueck> Hin, IReadOnlyList<Fahrtstueck> Zurueck) StreckeAmBauort(WerkstattBauen ort, BetriebsartDaten artDaten, Stadtkarte karte, Karrennetz netz, string karrenTyp = "Handkarren")
    {
        var platz = Bauen.PlatzAmBauort(ort);
        var (hin, zurueck, _, _) = NachWeglaengeGerechnet
            ? StreckeAb(Karrenweg.Start(platz, ort.Art, artDaten, karte.Katalog), karrenTyp)
            : StreckeAlt(platz, karte, netz);
        return (hin, zurueck);
    }

    /// <summary>Rechnet der Kern die Fahrzeit dieser Karrenart aus der Strecke (Weglänge, Steigung, Wasser oder Belag)? Sonst gilt die feste Zeit.</summary>
    private bool NachStrecke(string karrenTyp) =>
        Karte is { } karte && (NachWeglaenge(karrenTyp) is not null || karte.Gelaendeform.HatHoehen && Daten.Logistik.Steigung is not null
                               || Wasserhalt is not null || Wegebau.IstAktiv);

    /// <summary>
    /// Die Fahrzeiten hin und zurück aus den Stücken: nach Weglänge und Tempo der Art (<see cref="NachLaenge"/>) oder mit alten Daten die feste Zeit
    /// <paramref name="basis"/> mal dem Mittel der Faktoren über die Strecke, dazu Furten und Fähren.
    /// </summary>
    private (int Hin, int Zurueck) Zeiten(IReadOnlyList<Fahrtstueck> hin, IReadOnlyList<Fahrtstueck> zurueck, string karrenTyp, int basis)
    {
        if (NachWeglaenge(karrenTyp) is { } art) return (NachLaenge(hin, art, basis), NachLaenge(zurueck, art, basis));
        var steigung = Karte!.Gelaendeform.HatHoehen ? Daten.Logistik.Steigung : null;
        var wasser = Wasserhalt;
        var belag = Wegebau.IstAktiv ? Wegebau : null;
        return (Minuten(FestMalFaktor(hin)), Minuten(FestMalFaktor(zurueck)));

        // alte Daten (vor Datenversion 65): die feste Zeit mal dem Mittel der Faktoren über die Strecke, dazu Furten und Fähren
        double FestMalFaktor(IReadOnlyList<Fahrtstueck> fahrt)
        {
            double faktor;
            if (belag is null) faktor = steigung?.Faktor(fahrt) ?? 1;
            else
            {
                var laenge = fahrt.Sum(s => s.Laenge);
                faktor = laenge <= 0 ? 1 : fahrt.Sum(s => s.Laenge * Zeitfaktor(s)) / laenge;
            }
            return basis * faktor + (wasser?.Aufschlag(fahrt) ?? 0);
        }
    }

    /// <summary>
    /// Die Fahrzeit einer Fahrt nach Weglänge: <see cref="Fahrminuten"/> auf ganze Minuten, zwischen Mindest- und Höchstdauer (ein Stück der Länge 0:
    /// Betrieb und Markt hängen an derselben Stelle des Netzes – die Mindestdauer). Ohne Stücke (Betrieb und Markt nicht verbunden, oder sie
    /// hängen am selben Knoten, das unterscheidet <see cref="Karrennetz.Fahrt"/> nicht) die feste Fahrzeit <paramref name="fest"/>.
    /// </summary>
    private int NachLaenge(IReadOnlyList<Fahrtstueck> fahrt, KarrenDaten art, int fest)
    {
        if (fahrt.Count == 0) return fest;
        var grenzen = Daten.Logistik.Weglaenge!;
        return Math.Clamp(Minuten(Fahrminuten(fahrt, art.MeterJeMinute)), grenzen.MindestMinuten, grenzen.HoechstMinuten);
    }

    /// <summary>
    /// Wie viele Spielminuten eine Fahrt mit <paramref name="meterJeMinute"/> (auf ebenem Bezugsbelag) dauert, ungerundet und ohne Mindest- und
    /// Höchstdauer: jedes Stück Länge ÷ Tempo × <see cref="Zeitfaktor"/>, dazu Furten und Fähren.
    /// </summary>
    public double Fahrminuten(IReadOnlyList<Fahrtstueck> fahrt, double meterJeMinute)
    {
        var wasser = Wasserhalt;
        return fahrt.Sum(s => s.Laenge * Zeitfaktor(s)) / Math.Max(meterJeMinute, 1e-9) + (wasser?.Aufschlag(fahrt) ?? 0);
    }

    /// <summary>
    /// Wie viel mal so lang ein Stück einer Fahrt dauert wie auf ebenem Fahrweg (dem Bezugsbelag): Steigung (nur auf Karten mit Höhen,
    /// <see cref="SteigungDaten.Faktor(double)"/>) mal Belag (<see cref="Bauen.Wegebau.Faktor"/>, ein Ausbau höchstens 15 % schneller) mal Schlamm
    /// der Jahreszeit auf Trampelpfad und Fahrweg (<see cref="Jahreszeitenwesen.Schlamm(Fahrtstueck)"/>, Datenversion 69). 1 ohne Karte. Die
    /// Darstellung rechnet mit demselben Faktor (sichtbares Tempo = Tempo der Art ÷ Faktor).
    /// </summary>
    public double Zeitfaktor(Fahrtstueck s)
    {
        if (Karte is not { } karte) return 1;
        var steigung = karte.Gelaendeform.HatHoehen ? Daten.Logistik.Steigung : null;
        return (steigung?.Faktor(s.Steigung) ?? 1) * (Wegebau.IstAktiv ? Wegebau.Faktor(s) : 1) * Jahreszeiten.Schlamm(s);
    }

    /// <summary>
    /// Wie viele Spielminuten eine Fahrt der Karren dieses Betriebs kürzer würde, wenn sie <paramref name="gespartMeter"/> Meter ebenen Fahrweg
    /// weniger dauerte (für einen Ausbau, <see cref="Bauen.Wegebau.ErsparteMinutenJeJahr"/>). Nach Weglänge: je Karren des Betriebs die Fahrzeit vorher
    /// minus nachher, beide wie im Spiel auf ganze Minuten zwischen Mindest- und Höchstdauer (bleibt die Fahrt auch nach dem Ausbau an der
    /// Höchstdauer, spart er nichts), gemittelt über die Karren. Sonst (alte Daten, kein Karren mit Tempo) die feste Fahrzeit auf die Länge der
    /// Strecke verteilt, wie bis Datenversion 64.
    /// </summary>
    /// <param name="art">Nur Karren dieser Art fahren diesen Weg (Karten mit Ringfahrbahn; null: alle).</param>
    internal double GesparteMinuten(Betrieb betrieb, IReadOnlyList<Fahrtstueck> fahrt, double gespartMeter, Karrenklasse? art = null)
    {
        var karren = betrieb.Karren.Where(k => art is null || Karrenmasse.Klasse(k.Typ) == art).ToList();
        var arten = (karren.Count > 0 ? karren : betrieb.Karren).Select(k => NachWeglaenge(k.Typ)).OfType<KarrenDaten>().ToList();
        if (arten.Count > 0 && Daten.Logistik.Weglaenge is { } grenzen && fahrt.Count > 0)
        {
            int Begrenzt(double minuten) => Math.Clamp(Minuten(minuten), grenzen.MindestMinuten, grenzen.HoechstMinuten);
            return arten.Average(k =>
            {
                var vorher = Fahrminuten(fahrt, k.MeterJeMinute);
                return Begrenzt(vorher) - Begrenzt(vorher - gespartMeter / k.MeterJeMinute);
            });
        }
        var laenge = fahrt.Sum(s => s.Laenge);
        return laenge <= 0 ? 0 : gespartMeter * Daten.Logistik.FahrzeitAb(betrieb.Ort) / laenge;
    }

    private static int Minuten(double x) => Math.Max(1, (int)Math.Round(x, MidpointRounding.AwayFromZero));

    /// <summary>
    /// Die Fahrt eines Betriebs zum Markt und zurück (Stücke mit Länge und Anstieg; ab Datenversion 65 die Strecke, die das Bild fährt, siehe
    /// <see cref="Karrenweg"/>, vorher über die Karrenstraßen vom Platz zur Mitte des Marktplatzes) – null, wenn der Betrieb (noch)
    /// keinen Platz in der Karte hat. Leere Fahrten: kein Weg (dann gilt die feste Fahrzeit). Einmal gerechnet je Betrieb (der Platz eines
    /// Betriebs ändert sich nicht).
    /// Hat die Stadt mehrere Marktplätze (<see cref="Stadtkarte.Marktplaetze"/>), fährt der Karren zum nächsten: dem mit dem kürzesten Hinweg nach
    /// den Kosten der Wegwahl (<see cref="Karrennetz.Kosten"/>: Länge, Furt und Fähre teurer), bei Gleichstand dem ersten der Karte. Gewählt wird
    /// wie der Weg nach der Strecke, nicht nach dem Belag – so bleibt der Platz eines Betriebs fest, auch wenn ein Weg ausgebaut wird.
    /// Ohne Marktplatz in der Karte gilt der Ursprung (wie bis Oktober 2026).
    /// </summary>
    public (IReadOnlyList<Fahrtstueck> Hin, IReadOnlyList<Fahrtstueck> Zurueck)? Fahrten(Betrieb betrieb) =>
        Fahrten(betrieb, ErsterKarrentyp(betrieb));

    /// <summary>
    /// Wie <see cref="Fahrten(Betrieb)"/> für eine Karrenart: Auf Karten mit Ringfahrbahn (<see cref="Marktwege"/>) fahren Handkarren und Pferdewagen
    /// verschiedene Wege, und der Rückweg ist nicht der umgekehrte Hinweg. Sonst für alle Arten dieselbe Strecke.
    /// </summary>
    public (IReadOnlyList<Fahrtstueck> Hin, IReadOnlyList<Fahrtstueck> Zurueck)? Fahrten(Betrieb betrieb, string karrenTyp) =>
        Strecke(betrieb, karrenTyp) is var (hin, zurueck, _, _) ? (hin, zurueck) : null;

    /// <summary>Für Fragen ohne Karren: die Art des ersten Karrens dieses Betriebs, sonst Handkarren.</summary>
    private static string ErsterKarrentyp(Betrieb betrieb) => betrieb.Karren.Count > 0 ? betrieb.Karren[0].Typ : "Handkarren";

    /// <summary>
    /// Wo die Karren dieses Betriebs fahren (Datenversion 65, <see cref="Karrenweg"/>): die Punkte vom Halteplatz am Modell über Hof, Zubringer
    /// und Wege bis zum Halt am Marktplatz (Stück i der Hinfahrt <see cref="Fahrten"/> führt von Punkt i nach Punkt i + 1; zurück dieselben
    /// rückwärts). Für die Darstellung: Sie fährt den Karren hier, so stimmen Strecke und Fahrzeit mit dem Kern überein. Null ohne Weg (feste
    /// Fahrzeit) und mit alten Daten (dann sucht die Darstellung den Weg selbst).
    /// </summary>
    public IReadOnlyList<Kartenort>? Karrenverlauf(Betrieb betrieb) => Strecke(betrieb, ErsterKarrentyp(betrieb))?.Punkte;

    /// <summary>Wie <see cref="Karrenverlauf(Betrieb)"/> für eine Karrenart (Karten mit Ringfahrbahn: die Punkte der Hinfahrt).</summary>
    public IReadOnlyList<Kartenort>? Karrenverlauf(Betrieb betrieb, string karrenTyp) => Strecke(betrieb, karrenTyp)?.Punkte;

    /// <summary>
    /// Der Marktplatz, zu dem die Karren dieses Betriebs fahren (siehe <see cref="Fahrten"/>) – null ohne Karte, ohne Platz des Betriebs oder ohne
    /// Marktplatz in der Karte. Ist keiner über die Karrenstraßen erreichbar, der erste der Karte (die Fahrt dauert dann die feste Zeit). Für die
    /// Darstellung (der Karren fährt im Bild dorthin) und die Oberfläche.
    /// </summary>
    public Kartengebaeude? MarktplatzVon(Betrieb betrieb) => Strecke(betrieb, ErsterKarrentyp(betrieb))?.Markt;

    /// <summary>Wie <see cref="MarktplatzVon(Betrieb)"/> für eine Karrenart (auf Karten mit Ringfahrbahn der mit dem kürzesten Rundweg samt Ring).</summary>
    public Kartengebaeude? MarktplatzVon(Betrieb betrieb, string karrenTyp) => Strecke(betrieb, karrenTyp)?.Markt;

    /// <summary>
    /// Die Fahrt eines Betriebs zum nächsten Hafen und zurück (Datenversion 73; wie <see cref="Fahrten"/>, nur mit dem Hafen als Ziel) – null,
    /// wenn die Karren nicht zum Hafen fahren (<see cref="Schiffahrt.KarrenZumHafen"/>), der Betrieb keinen Platz hat oder kein Weg zum Hafen führt.
    /// </summary>
    public (IReadOnlyList<Fahrtstueck> Hin, IReadOnlyList<Fahrtstueck> Zurueck)? FahrtenZumHafen(Betrieb betrieb, string? karrenTyp = null) =>
        StreckeZumHafen(betrieb, karrenTyp ?? ErsterKarrentyp(betrieb)) is var (hin, zurueck, _, _) ? (hin, zurueck) : null;

    /// <summary>Wo die Karren dieses Betriebs zum Hafen fahren (wie <see cref="Karrenverlauf(Betrieb)"/>); null ohne Weg zum Hafen.</summary>
    public IReadOnlyList<Kartenort>? KarrenverlaufZumHafen(Betrieb betrieb, string? karrenTyp = null) => StreckeZumHafen(betrieb, karrenTyp ?? ErsterKarrentyp(betrieb))?.Punkte;

    /// <summary>Der Hafen, zu dem die Karren dieses Betriebs fahren, wenn sie zum Hafen fahren (null ohne Weg zum Hafen).</summary>
    public Kartengebaeude? HafenVon(Betrieb betrieb) => StreckeZumHafen(betrieb, ErsterKarrentyp(betrieb))?.Hafen;

    /// <summary>
    /// Wo dieser Karren auf seiner Fahrt fährt: zum Hafen (<see cref="Karren.ZielHafen"/>, mit Weg dorthin) oder zum Marktplatz seines Betriebs.
    /// Für die Darstellung; null wie <see cref="Karrenverlauf(Betrieb)"/>.
    /// </summary>
    public IReadOnlyList<Kartenort>? Karrenverlauf(Karren karren) =>
        karren.ZielHafen && KarrenverlaufZumHafen(karren.Heimat, karren.Typ) is { } hafen ? hafen
            : KarrenverlaufZumMarkt(karren);

    /// <summary>Wie oben, immer zum Marktplatz dieses Karrens (<see cref="Karren.MarktKennung"/>), auch während er zum Hafen fährt: Dort beginnt seine Fahrt vom Markt zum Hafen.</summary>
    public IReadOnlyList<Kartenort>? KarrenverlaufZumMarkt(Karren karren) =>
        Gewohnt(karren) ? Karrenverlauf(karren.Heimat, karren.Typ) : Marktweg(karren)?.Hin.Punkte;

    /// <summary>Die Stücke der Fahrt dieses Karrens (hin, zurück): zum Hafen oder zum Marktplatz, wie <see cref="Karrenverlauf(Karren)"/>.</summary>
    public (IReadOnlyList<Fahrtstueck> Hin, IReadOnlyList<Fahrtstueck> Zurueck)? Fahrten(Karren karren) =>
        karren.ZielHafen && FahrtenZumHafen(karren.Heimat, karren.Typ) is { } hafen ? hafen
            : Gewohnt(karren) ? Fahrten(karren.Heimat, karren.Typ) : Marktweg(karren) is { } weg ? (weg.Hin.Stuecke, weg.Zurueck.Stuecke) : null;

    /// <summary>Wohin dieser Karren zum Handeln fährt bzw. zuletzt fuhr: der Hafen oder der Marktplatz seines Betriebs (null wie <see cref="MarktplatzVon"/>).</summary>
    public Kartengebaeude? HandelsortVon(Karren karren) =>
        karren.ZielHafen && HafenVon(karren.Heimat) is { } hafen ? hafen
            : Gewohnt(karren) ? MarktplatzVon(karren.Heimat, karren.Typ) : Karte?.GebaeudeMit(karren.MarktKennung!);

    private (IReadOnlyList<Fahrtstueck> Hin, IReadOnlyList<Fahrtstueck> Zurueck, Kartengebaeude Hafen, IReadOnlyList<Kartenort>? Punkte)? StreckeZumHafen(Betrieb betrieb, string karrenTyp)
    {
        if (Marktwege is not null) return HafenwegVon(betrieb, karrenTyp) is { } weg ? (weg.Hin.Stuecke, weg.Zurueck.Stuecke, weg.Ziel, weg.Hin.Punkte) : null;
        if (_streckenHafen.TryGetValue(betrieb, out var bekannt)) return bekannt;
        if (!NachWeglaengeGerechnet || !Schiffahrt.KarrenZumHafen || Karte is not { } karte || Karrennetz is not { } netz
            || Bauen.PlatzVon(betrieb.Name) is not { } platz)
            return null; // (ohne Platz nicht merken: er kann noch kommen)
        var haefen = Schiffahrt.Hafengebaeude;
        if (haefen.Count == 0) return _streckenHafen[betrieb] = null;
        var (hin, zurueck, hafen, punkte) = StreckeWieImBild(Karrenweg.Start(platz, betrieb, karte.Katalog), karte, netz, haefen);
        return _streckenHafen[betrieb] = hin.Count > 0 && hafen is not null ? (hin, zurueck, hafen, punkte) : null;
    }

    private (IReadOnlyList<Fahrtstueck> Hin, IReadOnlyList<Fahrtstueck> Zurueck, Kartengebaeude? Markt, IReadOnlyList<Kartenort>? Punkte)? Strecke(Betrieb betrieb, string karrenTyp)
    {
        if (Marktwege is not null)
            return WegeVon(betrieb, Karrenmasse.Klasse(karrenTyp)) is { } wege ? AlsStrecke(wege.Markt, Karte!.Marktplaetze) : null;
        if (_strecken.TryGetValue(betrieb, out var bekannt)) return bekannt;
        if (Karte is not { } karte || Karrennetz is not { } netz || Bauen.PlatzVon(betrieb.Name) is not { } platz) return null;
        return _strecken[betrieb] = NachWeglaengeGerechnet
            ? StreckeWieImBild(Karrenweg.Start(platz, betrieb, karte.Katalog), karte, netz)
            : StreckeAlt(platz, karte, netz);
    }

    /// <summary>Die Strecke mit alten Daten (vor Datenversion 65): vom Platz über die Karrenstraßen zur Mitte des nächsten Marktplatzes, ohne Verlauf.</summary>
    private static (IReadOnlyList<Fahrtstueck> Hin, IReadOnlyList<Fahrtstueck> Zurueck, Kartengebaeude? Markt, IReadOnlyList<Kartenort>? Punkte) StreckeAlt(
        Betriebsplatz platz, Stadtkarte karte, Karrennetz netz)
    {
        var ort = new Kartenort(platz.Punkt.X, platz.Punkt.Z);
        var maerkte = karte.Marktplaetze;
        if (maerkte.Count == 0) return (netz.Fahrt(ort, default), netz.Fahrt(default, ort), null, null);
        (IReadOnlyList<Fahrtstueck> Hin, Kartengebaeude? Markt, double Kosten) best = (Array.Empty<Fahrtstueck>(), null, double.MaxValue);
        foreach (var m in maerkte)
        {
            var hin = netz.Fahrt(ort, Mitte(m));
            if (hin.Count > 0 && Karrennetz.Kosten(hin) is var kosten && kosten < best.Kosten) best = (hin, m, kosten);
        }
        // Kein Platz erreichbar: wie bisher die (leeren) Fahrten zum ersten – es gilt die feste Fahrzeit.
        var markt = best.Markt ?? maerkte[0];
        return (best.Markt is null ? netz.Fahrt(ort, Mitte(markt)) : best.Hin, netz.Fahrt(Mitte(markt), ort), markt, null);
    }

    private static Kartenort Mitte(Kartengebaeude g) => new(g.Punkt[0], g.Punkt[1]);

    /// <summary>
    /// Die Strecke ab Datenversion 65 (<see cref="Karrenweg"/>): vom Halteplatz über Hof und Zubringer und das Netz aller Wege bis zum Halt am
    /// Marktplatz, zurück dieselbe rückwärts. Unter mehreren Plätzen der mit den kleinsten Kosten der Wegwahl bis zum Halt (bei Gleichstand der
    /// erste der Karte); ist keiner erreichbar, der erste ohne Stücke (feste Fahrzeit). Ohne Marktplatz in der Karte zum Ursprung, ohne Halt.
    /// </summary>
    /// <param name="ziele">Statt der Marktplätze diese Ziele (die Häfen, Datenversion 73): dieselbe Wahl, derselbe Halt vor ihrer Fläche.</param>
    /// <param name="vomZielGesucht">Für viele Starts schneller, bei zwei gleich kurzen Wegen vielleicht der andere (<see cref="Karrennetz.FahrtVomZielGesucht"/>).</param>
    internal static (IReadOnlyList<Fahrtstueck> Hin, IReadOnlyList<Fahrtstueck> Zurueck, Kartengebaeude? Markt, IReadOnlyList<Kartenort>? Punkte) StreckeWieImBild(
        (Kartenort Anker, Kartenort Hof) start, Stadtkarte karte, Karrennetz netz, IReadOnlyList<Kartengebaeude>? ziele = null, bool vomZielGesucht = false)
    {
        var (anker, hof) = start;
        Netzfahrt Zum(Kartenort ziel) =>
            Karrenweg.MitZubringer(vomZielGesucht ? netz.FahrtVomZielGesucht(hof, ziel) : netz.FahrtMitVerlauf(hof, ziel), anker, hof, karte.Gelaendeform);
        var maerkte = ziele ?? karte.Marktplaetze;
        (Netzfahrt Fahrt, Kartengebaeude? Markt, double Kosten) best = (Netzfahrt.Leer, null, double.MaxValue);
        if (maerkte.Count == 0) best = (Zum(default), null, 0);
        // Wie im Bild (AnWegAnschliessen): Liegt der Hof näher am Pflaster eines Platzes als am nächsten Weg, führt der Zubringer gerade zur Mitte des
        // nächsten Platzes und endet an dessen Halt – der Karren fährt dorthin, nicht erst zum Weg und außen herum (Befund der Prüfung).
        if (Karrenweg.UeberDasPflaster(anker, hof, maerkte, netz.AbstandZumWeg(hof), karte.Gelaendeform) is var (gerade, nah))
            return (gerade.Stuecke, Karrenweg.Umgekehrt(gerade.Stuecke), nah, gerade.Punkte);
        foreach (var m in maerkte)
        {
            var fahrt = Karrenweg.BisZumHalt(Zum(Mitte(m)), Karrenweg.Halt(m));
            // (gleich weit bis auf die Rundung: der erste – der Halt wird durch Halbieren gefunden, das soll den Gleichstand nicht entscheiden)
            if (fahrt.Stuecke.Count > 0 && Karrennetz.Kosten(fahrt.Stuecke) is var kosten && kosten < best.Kosten - 1e-9) best = (fahrt, m, kosten);
        }
        if (best.Fahrt.Stuecke.Count == 0) return (Array.Empty<Fahrtstueck>(), Array.Empty<Fahrtstueck>(), maerkte.Count > 0 ? maerkte[0] : null, null);
        return (best.Fahrt.Stuecke, Karrenweg.Umgekehrt(best.Fahrt.Stuecke), best.Markt, best.Fahrt.Punkte);
    }
}
