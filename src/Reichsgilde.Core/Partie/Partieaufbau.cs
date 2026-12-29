using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Glaube;
using Reichsgilde.Core.Ki;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde.Core.Partie;

/// <summary>Was der Spieler im Menü „Neue Partie" einstellt – zusätzlich zu den <see cref="Partieeinstellungen"/>.</summary>
/// <param name="Familienname">Name des eigenen Hauses ohne Vorsatz („Hammerschmid“) – das Spiel nennt es „Haus Hammerschmid“.
/// „Familie …“ oder „Haus …“ davor wird abgeschnitten.</param>
/// <param name="Startvermoegen">Gulden zu Beginn; null = Wert aus wirtschaft.json.</param>
/// <param name="Rivale">Charakter des KI-Rivalen.</param>
/// <param name="Volk">Volk des eigenen Hauses.</param>
/// <param name="Geschlecht">Patriarch oder Matriarchin.</param>
/// <param name="Vorname">Vorname des Oberhaupts; null = ein zufälliger Name des Volkes.</param>
/// <param name="Beruf">Startberuf: bestimmt die erste Werkstatt (Schmied → Gießerei, Tischler → Tischlerei, Steinmetz → Maurerei).</param>
/// <param name="Rivalen">Wie viele KI-Häuser mitspielen – auf einer Karte genau so viele gewürfelte (17.11.2026, <see cref="Partiebesetzung.KiHaeuser"/>);
/// ohne Karte die ersten des Ersatzes: 1 = Haus Eisenbart (Schmied), 2 = dazu Haus Eichwald (Tischler), 3 = dazu Haus Kieselbach (Steinmetz).</param>
/// <param name="Glaube">Konfession des eigenen Hauses; null = Startglaube des Volkes.</param>
/// <param name="Wappen">Wappen des eigenen Hauses; null = die erste Vorlage. Trägt ein mitspielendes Kartenhaus dasselbe, würfelt es neu (gewürfelte Aufstellung).</param>
/// <param name="Aussehen">Gesicht, Haar und Augen des Oberhaupts im Porträt; null = gewürfelt. Muss zum Volk passen
/// (<see cref="Aussehenspalette.Verboten"/>).</param>
/// <param name="Aufstellung">Gelost (wie im Spiel: Beruf, Volk und Glaube der KI-Häuser gelost, jeder Beruf einmal, <see cref="Startaufstellung"/>) oder
/// Vorgabe (jedes KI-Haus wie in der Startbelegung der Karte – nur für Tests und Vergleiche).</param>
/// <param name="KiStaerke">Stärke der KI-Gegner (11.11.2026): Leicht, Normal (wie bisher), Schwer – Startgeld und Profil (<see cref="Partiebesetzung.Profil"/>),
/// mit <paramref name="Wuerfeln"/> auch, wie nah sie zur Stadtmitte setzen (<see cref="KiStaerkeDaten.Stadtmitte"/>).</param>
/// <param name="KiVorgaben">„Erweitert“ (11.11.2026): je KI-Haus in Kontoreihenfolge, was festgelegt ist (Name, Wappen, Volk, Glaube, Beruf);
/// null oder ein null-Eintrag = alles gewürfelt. Nur mit <see cref="Aufstellungsart.Gelost"/>.</param>
/// <param name="ZugWurf">Die Persönlichkeitszüge des Spielers aus dem Startbildschirm: Wurf Nummer n (<see cref="Partiebesetzung.SpielerZuege"/>,
/// Befehl <see cref="ZuegeNeuWuerfeln"/>); null = gewürfelt wie bei jedem Erwachsenen (wie vor dem 11.11.2026).</param>
/// <param name="Startwahl">Der Spieler wählt den Platz von Wohnhaus und Werkstatt selbst (15.11.2026, „nur noch Bauzonen“): Die Partie beginnt
/// für ihn ohne beides; er setzt erst das Wohnhaus, dann die Werkstatt mit dem Baubefehl als Startform – sofort, kostenlos, einmalig
/// (<see cref="Bauwesen.StartwahlVon"/>; die Oberfläche hält dafür die Zeit an). Falsch (Messungen, Tests): gelost wie die KI-Häuser. Ohne
/// Bauwesen (keine Karte) ohne Wirkung.</param>
/// <param name="Startorte">Nur für Tests und Messungen: feste Startorte statt des Loses (<see cref="Startortlos"/>) – zuerst für die Menschen,
/// dann die KI-Häuser in ihrer Reihenfolge, genau so viele, wie Häuser beginnen. Die Flächen werden nicht geprüft (wie die Grundstücke eines
/// Spielstands). Null: gelost wie im Spiel.</param>
/// <param name="Kopf">Charaktereditor: Kopfform des Oberhaupts (<see cref="Kopfform.Kennung"/>); null = die erste seines Volkes und Geschlechts.</param>
/// <param name="Gene">Charaktereditor: sichtbare Werte einzelner Gene des Oberhaupts (<see cref="Kopfkatalog.Editorgene"/>, Grenzen
/// <see cref="Kopfkatalog.Spanne"/>); was fehlt, bleibt gewürfelt, das verdeckte Allel immer. Null = alles gewürfelt.</param>
/// <param name="Hautfarbe">Charaktereditor, Schalter „Alle Farben erlauben“: freie Hautfarbe statt der Hautgene, nur am Oberhaupt, wird nicht
/// vererbt. Null = Schalter aus. Unabhängig von allen dreien gilt <paramref name="Aussehen"/> weiter für das gemalte Porträt.</param>
/// <param name="Bart">Charaktereditor: Bart des Oberhaupts (<see cref="Bartform.Kennung"/> oder <see cref="Bartkatalog.KeinBart"/>, Regel
/// <see cref="Bartkatalog.Verboten"/>); null = aus den Genen wie bisher. Nur am Oberhaupt, wird nicht vererbt.</param>
/// <param name="Bartfarbe">Charaktereditor: Bartfarbe des Oberhaupts im Rahmen der Haargene seines Volkes; null = aus den Haargenen.</param>
/// <param name="Menschen">Mehrspieler: die Häuser aller Menschen, das erste zuerst (höchstens <see cref="Partiebesetzung.HoechstensMenschen"/>). Dann gelten die
/// Angaben zum eigenen Haus hier (Familienname, Volk, Beruf, Wappen, Züge, Kopf …) nicht. Null: ein Mensch mit genau diesen Angaben.</param>
/// <param name="Wuerfeln">Alle Häuser würfeln um die Reihenfolge und setzen Wohnhaus und Werkstatt nacheinander (23.12.2026,
/// <see cref="Startreihenfolge"/>): Die Partie beginnt für alle ohne beides, die Zeit steht, bis das letzte Haus steht. Geht vor
/// <paramref name="Startwahl"/>. Falsch: Tests, Messungen, Probepartie. Ohne Bauwesen (keine Karte) ohne Wirkung.</param>
public sealed record NeuePartie(
    string Familienname = "Hammerschmid",
    double? Startvermoegen = null,
    KiCharakter Rivale = KiCharakter.Ausgewogen,
    Volk Volk = Volk.Mensch,
    Geschlecht Geschlecht = Geschlecht.Mann,
    string? Vorname = null,
    string Beruf = "Schmied",
    int Rivalen = 3,
    Konfession? Glaube = null,
    Wappen? Wappen = null,
    Aussehen? Aussehen = null,
    Aufstellungsart Aufstellung = Aufstellungsart.Gelost,
    KiStaerke KiStaerke = KiStaerke.Normal,
    IReadOnlyList<Hausvorgabe?>? KiVorgaben = null,
    int? ZugWurf = null,
    bool Startwahl = false,
    IReadOnlyList<Startort>? Startorte = null,
    int? Kopf = null,
    IReadOnlyList<Genwert>? Gene = null,
    Hautfarbe? Hautfarbe = null,
    string? Bart = null,
    Bartfarbe? Bartfarbe = null,
    bool Wuerfeln = false,
    IReadOnlyList<Spielerhaus>? Menschen = null)
{
    /// <summary>Die Häuser der Menschen: <see cref="Menschen"/>, sonst das eine aus den Angaben dieser Partie.</summary>
    internal IReadOnlyList<Spielerhaus> Spielerhaeuser => Menschen ?? new[]
    {
        new Spielerhaus(Familienname, Volk, Geschlecht, Vorname, Beruf, Glaube, Wappen, Aussehen, ZugWurf, Kopf, Gene, Hautfarbe, Bart, Bartfarbe),
    };
}

/// <summary>Wie der KI-Rivale spielt – im Menü als Schwierigkeit wählbar.</summary>
public enum KiCharakter
{
    /// <summary>Viel Reserve, fürchtet Raub, kauft nur, was sich schnell bezahlt macht.</summary>
    Vorsichtig,
    Ausgewogen,
    /// <summary>Wenig Reserve, nimmt Risiken, expandiert früh.</summary>
    Wagemutig,
}

/// <summary>
/// Stellt eine neue Partie auf: das Haus des Spielers – oder die Häuser mehrerer Menschen (<see cref="NeuePartie.Menschen"/>) – mit der Werkstatt des Startberufs und so viele KI-Häuser, wie gewählt sind, alle von
/// der KI geführt. Auf einer Karte ist im Spiel (<see cref="Aufstellungsart.Gelost"/>) jedes KI-Haus gewürfelt (Nutzer 17.11.2026: keine
/// festen Dynastien mehr): Name, Wappen samt Hausfarbe, Geschlecht (<see cref="Partiebesetzung.KiHaeuser"/>), Volk, Glaube und Beruf
/// (<see cref="Startaufstellung"/>, jeder Beruf höchstens einmal je Partie). Ohne Karte gilt <see cref="Startbelegung.Ersatz"/>: Haus Eisenbart
/// (Zwerge, Schmiede: Gießerei und Grube), Haus Eichwald (Elben, Tischler: Tischlerei und Holzschlag) und Haus Kieselbach (Halblinge,
/// Steinmetze: Maurerei und Steinbruch) – Name, Wappen und Geschlecht bleiben dort, Volk, Glaube und Beruf werden gelost. Alle Oberhäupter beginnen ledig.
/// </summary>
public static class Partieaufbau
{
    /// <summary>Der erste KI-Rivale im Ersatz ohne Karte (die Greybox-Karte führt dieselben drei Häuser).</summary>
    public const string Rivalenname = "Haus Eisenbart";

    /// <summary>Der zweite KI-Rivale: ein Elbenhaus von Tischlern.</summary>
    public const string ZweiterRivale = "Haus Eichwald";
    public const Volk ZweiterRivaleVolk = Volk.Elb;
    public const Volk RivalenVolk = Volk.Zwerg;

    /// <summary>Der dritte KI-Rivale: ein Halblingshaus von Steinmetzen.</summary>
    public const string DritterRivale = "Haus Kieselbach";
    public const Volk DritterRivaleVolk = Volk.Halbling;

    /// <summary>Alle Namen, die schon ein Rivale trägt – im Ersatz ohne Karte (mit Karte: <see cref="Startbelegung.Rivalennamen"/>).</summary>
    public static readonly IReadOnlyList<string> Rivalennamen = new[] { Rivalenname, ZweiterRivale, DritterRivale };

    /// <summary>„Hammerschmid“, „Familie Hammerschmid“ und „Haus Hammerschmid“ → „Haus Hammerschmid“ – alle Häuser heißen gleich gebaut.</summary>
    public static string Hausname(string eingabe)
    {
        var nachname = Familie.NachnameAus((eingabe ?? "").Trim());
        return "Haus " + (nachname == "" ? "Hammerschmid" : nachname);
    }

    public static KiProfil ProfilFuer(KiCharakter charakter) => charakter switch
    {
        KiCharakter.Vorsichtig => KiProfil.Standard with { Reserve = 2500, Vorsicht = 2, MaxAmortisationJahre = 4, Gaunerei = 0 },
        KiCharakter.Wagemutig => KiProfil.Standard with { Reserve = 800, Vorsicht = 0.7, MaxAmortisationJahre = 8, Gaunerei = 2 },
        _ => KiProfil.Standard,
    };

    /// <returns>Die Simulation und das Konto des (ersten) Spielers; alle Menschen stehen in <see cref="Simulation.Menschen"/>, ihre Konten kommen zuerst.</returns>
    /// <param name="startzeit">Abweichender Startzeitpunkt (zum Testen); ohne Angabe Frühling 1400, 04:00.</param>
    /// <param name="karte">Die Karte der Stadt (game/karten/…): Belegung am Start (<see cref="Stadtkarte.Start"/>), Wohnhausplätze,
    /// Bauzonen. Ohne Karte gilt <see cref="Startbelegung.Ersatz"/>, und es wird nicht gebaut.</param>
    public static (Simulation Simulation, Konto Spieler) Erstellen(Partieeinstellungen einstellungen, Wirtschaftsdaten daten, NeuePartie neu,
        Spielzeit? startzeit = null, Stadtkarte? karte = null)
    {
        var start = karte?.Startbelegung ?? Startbelegung.Ersatz;
        var urkarte = karte; // an ihr hängen die gemerkten Stellen des Startortloses (die Aufstellung macht eine Kopie)
        var menschen = neu.Spielerhaeuser;
        if (menschen.Count != 1) MenschenzahlPruefen(menschen.Count, Partiebesetzung.HoechstensMenschen(karte, daten));
        var namen = menschen.Select(m => Hausname(m.Familienname)).ToList();
        // (auf einer Karte mit gewürfelter Aufstellung spielt kein festes Haus mit – die KI-Häuser würfeln um die Namen der Menschen herum)
        if ((karte is null || neu.Aufstellung != Aufstellungsart.Gelost) && namen.FirstOrDefault(start.Rivalennamen.Contains) is { } vergeben)
            throw new ArgumentException($"„{vergeben}“ ist schon der Name eines Rivalen.");
        var wappen = MenschenwappenVergeben(menschen, start, neu);
        if (wappen.Select(w => w.Fehler()).FirstOrDefault(f => f is not null) is { } wappenFehler)
            throw new ArgumentException(wappenFehler);
        // Bei gewürfelter Aufstellung weicht ein mitspielendes Kartenhaus aus (Partiebesetzung.KartenwappenEindeutig); sonst darf es keins tragen.
        if (neu.Aufstellung != Aufstellungsart.Gelost && start.Haeuser.Take(neu.Rivalen).Any(h => wappen.Contains(h.Wappen)))
            throw new ArgumentException("Dieses Wappen führt schon ein Rivale.");
        if (menschen.Count > 1) MenschenEindeutig(menschen, namen, wappen, daten);
        // KI-Gegner: 0 bis so viele, wie mit den Menschen in die Bauzonen im Stadtinneren passen (15.11.2026)
        var hoechstens = Partiebesetzung.HoechstensKi(karte, neu.Aufstellung, daten, menschen.Count);
        if (neu.Rivalen < 0 || neu.Rivalen > hoechstens)
            throw new ArgumentException(hoechstens == 0 ? "Hier spielt kein Rivale mit."
                : hoechstens == 1 ? "Hier spielt höchstens ein Rivale mit."
                : $"Es spielen null bis {Zahlwort(hoechstens)} Rivalen mit.");
        if (neu.KiVorgaben is { Count: > 0 } && neu.Aufstellung != Aufstellungsart.Gelost)
            throw new ArgumentException("Rivalen einzeln festlegen geht nur mit gewürfelter Aufstellung.");
        if (menschen.Any(m => m.ZugWurf is < 0)) throw new ArgumentException("Der Wurf der Züge zählt ab 0.");

        // Startaufstellung (11.11.2026): Beruf, Volk und Glaube der KI-Häuser gelost, jeder Beruf höchstens einmal je Partie.
        var rivalen = neu.Rivalen;
        IReadOnlyList<(string Name, Betriebsart Art)> freiesUmland = Array.Empty<(string, Betriebsart)>();
        string? aufstellungsmeldung = null;
        if (neu.Aufstellung == Aufstellungsart.Gelost)
        {
            var mitspielend = Partiebesetzung.KiHaeuser(karte, start, daten, rivalen, wappen, neu.KiVorgaben, einstellungen.Zufallsstartwert);
            if (neu.KiVorgaben is { } vorgaben)
                Partiebesetzung.VorgabenPruefen(daten, vorgaben, mitspielend, menschen.Select((m, i) => (namen[i], wappen[i], m.Beruf)).ToList());
            var a = Startaufstellung.Losen(karte, start, daten,
                menschen.Select((m, i) => ((string?)namen[i], m.Beruf, m.Glaube ?? daten.Glaube?.Startglaube(m.Volk) ?? Konfession.Katholisch)).ToList(),
                mitspielend, einstellungen.Zufallsstartwert, neu.KiVorgaben);
            (start, karte, freiesUmland, aufstellungsmeldung) = (a.Belegung, a.Karte ?? karte, a.Frei, a.Meldung);
            rivalen = start.Haeuser.Count;
        }

        // Hausfarbe (17.11.2026): Jedes Haus – Spieler wie KI – trägt die Palettenfarbe der ersten Farbe seines Wappens, wenn die Karte keine
        // feste nennt (ältere Karten). Die Wappen stehen hier fest; die Farben stehen ab hier in der Partiekarte und damit im Spielstand.
        start = start.MitHausfarben(wappen[0], menschen.Select((_, i) => (namen[i], wappen[i])).ToList());
        karte = karte?.MitBelegung(start, new Dictionary<string, string?>());

        // Nur noch Bauzonen (15.11.2026): Wohnhaus und Werkstatt jedes Hauses stehen auf gelosten Grundstücken in den Bauzonen im Stadtinneren
        // (Startortlos) – die ersten Lose gehören den Menschen, die weiteren den KI-Häusern in ihrer Reihenfolge. Die Partie spielt auf der
        // Partiekarte ohne Stadtplätze; die Namen der Betriebe kommen weiter aus der Karte der Aufstellung (namenskarte).
        var haeuser = Mitspielend(start, daten, rivalen);
        var namenskarte = karte;
        var alle = menschen.Count + haeuser.Count;
        var bauzonen = Startortlos.IstAktiv(urkarte, daten); // ohne Bauwesen (keine Karte, alte Daten) bleibt alles wie früher
        if (neu.Startorte is { } fest && fest.Count != alle)
            throw new ArgumentException($"Feste Startorte: {fest.Count} genannt, es beginnen {alle} Häuser.");
        var wuerfeln = neu.Wuerfeln && bauzonen;
        if (wuerfeln && neu.Startorte is not null) throw new ArgumentException("Feste Startorte und Würfeln um die Startplätze schließen sich aus.");
        var orte = !bauzonen || wuerfeln ? null : neu.Startorte ?? Startortlos.Losen(urkarte!, daten, einstellungen.Zufallsstartwert, alle);
        if (bauzonen) karte = karte!.OhneStadtplaetze();

        var simulation = new Simulation(einstellungen, startzeit, daten);
        var w = simulation.Wirtschaft!;
        if (karte is not null) w.KarteSetzen(karte);

        var startArten = menschen.Select(m => StartArtPruefen(daten, m)).ToList();
        // Die Menschen: mit Startwahl ohne Wohnhaus und Werkstatt (sie setzen beides selbst, der Betrieb entsteht mit der Werkstatt), sonst am
        // gelosten Ort – die Werkstatt heißt dann nach ihrer Straße wie ein Neubau. Ohne Bauwesen wie früher nach der Startbelegung.
        var startwahl = neu.Startwahl && bauzonen && !wuerfeln;
        var teilnehmer = wuerfeln ? new List<Startteilnehmer>() : null; // damit beginnt das Würfeln am Ende des Aufbaus
        var spieler = new List<Konto>();
        var werkstaetten = new List<Betrieb?>();
        for (var i = 0; i < menschen.Count; i++)
        {
            var (konto, startArt) = (w.KontoEroeffnen(namen[i], startvermoegen: neu.Startvermoegen), startArten[i]);
            konto.Wappen = wappen[i];
            Betrieb? werkstatt = null;
            teilnehmer?.Add(new Startteilnehmer(konto, startArt));
            if (startwahl) w.Bauen.StartwahlEroeffnen(konto, startArt);
            else if (bauzonen && !wuerfeln)
            {
                w.Bauen.StartwohnhausSetzen(konto, orte![i].Wohnhaus, orte[i].WohnhausOrt);
                werkstatt = w.BetriebEroeffnen(w.Bauen.Startwerkstattname(startArt, orte[i].Werkstatt), startArt, konto);
                w.Bauen.StartwerkstattSetzen(werkstatt.Name, startArt, orte[i].Werkstatt, orte[i].WerkstattOrt);
            }
            else if (!bauzonen)
                werkstatt = w.BetriebEroeffnen(start.Spieler.WerkstattFuer(menschen[i].Beruf).NameFuer(daten.Art(startArt).Name), startArt, konto);
            spieler.Add(konto);
            werkstaetten.Add(werkstatt);
        }
        simulation.Menschen = menschen.Select((m, i) => new Mitspieler(spieler[i], m.Spielername, m.Kennung)).ToList();

        // Orks nur, wenn das Startstatut sie im Umland erlaubt (Statut B oder C) – sonst Bergleute (bzw. die Kraft des Umlandbetriebs).
        var orks = daten.Arbeitskraefte.TryGetValue("Ork", out var ork) && ork.IstErlaubt(w.Statut, Arbeitsort.Umland);

        // Die KI-Häuser in der Reihenfolge der Karte; das erste spielt immer mit. Sein Konto entsteht noch vor den Familien der Menschen
        // (so war die Reihenfolge schon vor der Karte – die Zufallszahlen der Familien bleiben dieselben).
        var konten = new Dictionary<Starthaus, Konto>();
        Konto KontoVon(Starthaus h)
        {
            if (konten.TryGetValue(h, out var k)) return k;
            k = konten[h] = w.KontoEroeffnen(h.Name, startvermoegen: Partiebesetzung.Startgeld(daten, neu.KiStaerke));
            k.Wappen = h.Wappen;
            return k;
        }
        if (haeuser.Count > 0) KontoVon(haeuser[0]);
        for (var i = 0; i < menschen.Count && w.Familien.IstAktiv; i++)
        {
            var m = menschen[i];
            w.Familien.Gruenden(spieler[i], m.Volk, m.Geschlecht, m.Vorname, glaube: m.Glaube, aussehen: m.Aussehen,
                zuege: m.ZugWurf is { } zugWurf ? Partiebesetzung.SpielerZuege(daten, einstellungen.Zufallsstartwert, m.Volk, zugWurf, platz: i) : null);
            w.Familien.KopfWaehlen(spieler[i], m.Kopf, m.Gene, m.Hautfarbe, m.Bart, m.Bartfarbe);
        }
        // Erst nach den Familien, damit die Arbeiter das Volk des Hauses kennen (Einstellen würfelt nicht mit dem Zufall der Partie).
        // Mit „personal“ (PR #224) beginnt jedes Haus mit Anfängern (Lehrlingen), sonst mit zwei Gesellen wie früher; wie viele, sagt
        // personal.startJeBetrieb (ab Datenversion 72: einer, für Spieler und KI-Häuser gleich).
        for (var i = 0; i < menschen.Count; i++)
            if (werkstaetten[i] is { } werkstatt)
                w.Einstellen(werkstatt, w.Personal.AnfaengerFuer(startArten[i], "Geselle"), w.Personal.StartAnzahl(startArten[i], 2));
        for (var i = 0; i < haeuser.Count; i++)
            HausAufstellen(w, daten, namenskarte, haeuser[i], KontoVon(haeuser[i]), orks ? "Ork" : null, neu.Rivale, einstellungen.Schwierigkeit, neu.KiStaerke,
                bauzonen, orte?[menschen.Count + i], teilnehmer);
        // Umland-Startplätze, die bei der Aufstellung niemand bekommen hat, stehen frei zur Pacht (wie bei „Normal“ der Umlandbetrieb eines KI-Hauses)
        foreach (var (frei, art) in freiesUmland)
            w.StartbetriebFreigeben(frei, art);
        if (aufstellungsmeldung is not null) w.Melden(aufstellungsmeldung);
        if (bauzonen) w.StartbetriebeEinordnen(); // eine weitere Stadtwerkstatt eines Hauses (alte Karten, „Schwer“): die erste freie Stelle der Bauzonen
        if (teilnehmer is not null)
            Startreihenfolge.Eroeffnen(w, einstellungen.Zufallsstartwert, teilnehmer, Startortlos.DichteOrte(urkarte!, daten, teilnehmer.Count));
        w.EinwohnerZaehlen(); // die Nachfrage der Stadt nach ihren Häusern – schon vor der ersten Minute
        return (simulation, spieler[0]);
    }

    // ── Häuser der Menschen ─────────────────────────────────────────────────

    private static void MenschenzahlPruefen(int anzahl, int hoechstens)
    {
        if (anzahl >= 1 && anzahl <= hoechstens) return;
        throw new ArgumentException(anzahl < 1 ? "Eine Partie braucht mindestens einen Menschen."
            : hoechstens <= 1 ? "Hier spielt nur ein Mensch mit."
            : $"Hier spielen höchstens {Zahlwort(hoechstens)} Menschen mit.");
    }

    /// <summary>
    /// Das Wappen jedes Menschen. Wer keins wählt, bekommt die erste Vorlage, die noch niemand führt – möglichst in einer eigenen Hausfarbe. Ein einzelner
    /// Mensch bekommt immer die erste (die KI-Häuser weichen aus).
    /// </summary>
    private static List<Wappen> MenschenwappenVergeben(IReadOnlyList<Spielerhaus> menschen, Startbelegung start, NeuePartie neu)
    {
        if (menschen.Count == 1) return new List<Wappen> { menschen[0].Wappen ?? Wappen.Vorlagen[0] };
        var belegt = menschen.Select(m => m.Wappen).Concat((neu.KiVorgaben ?? Array.Empty<Hausvorgabe?>()).Select(v => v?.Wappen)).OfType<Wappen>().ToList();
        if (neu.Aufstellung != Aufstellungsart.Gelost) belegt.AddRange(start.Haeuser.Take(Math.Max(0, neu.Rivalen)).Select(h => h.Wappen));
        var ergebnis = new List<Wappen>();
        foreach (var m in menschen)
        {
            var wappen = m.Wappen;
            if (wappen is null)
            {
                var frei = Wappen.Vorlagen.Where(v => !belegt.Contains(v)).ToList();
                wappen = frei.FirstOrDefault(v => belegt.All(b => b.Hausfarbe() != v.Hausfarbe())) ?? frei.FirstOrDefault()
                    ?? throw new ArgumentException("Es ist kein Wappen der Vorlagen mehr frei.");
                belegt.Add(wappen);
            }
            ergebnis.Add(wappen);
        }
        return ergebnis;
    }

    /// <summary>Mehrere Menschen: Namen, Wappen, Berufe und Kennungen gibt es nur einmal (Berufe: Nutzer 11.11.2026, „wer zuerst wählt“).</summary>
    private static void MenschenEindeutig(IReadOnlyList<Spielerhaus> menschen, IReadOnlyList<string> namen, IReadOnlyList<Wappen> wappen, Wirtschaftsdaten daten)
    {
        var berufe = new List<string>();
        for (var i = 0; i < menschen.Count; i++)
        {
            for (var j = 0; j < i; j++)
            {
                if (namen[i] == namen[j]) throw new ArgumentException($"„{namen[i]}“ heißen zwei Häuser.");
                if (wappen[i] == wappen[j]) throw new ArgumentException($"Zwei Häuser führen dasselbe Wappen ({namen[j]} und {namen[i]}).");
                if (menschen[i].Kennung is { } kennung && kennung == menschen[j].Kennung)
                    throw new ArgumentException($"{namen[j]} und {namen[i]} gehören demselben Spieler.");
            }
            if (Startaufstellung.BerufVergeben(daten, berufe, menschen[i].Beruf) is { } grund) throw new ArgumentException(grund);
        }
    }

    /// <summary>Prüft Volk, Aussehen, Kopf und Bart dieses Menschen und nennt die Werkstatt seines Berufs.</summary>
    private static Betriebsart StartArtPruefen(Wirtschaftsdaten daten, Spielerhaus m)
    {
        if (m.Volk is Volk.Ork or Volk.Oger)
            throw new ArgumentException("Orks und Oger sind nicht spielbar.");
        if (m.Aussehen is { } aussehen && Aussehenspalette.Verboten(m.Volk, aussehen) is { } unpassend)
            throw new ArgumentException(unpassend);
        if (Kopfkatalog.Verboten(Erbgutvorlage.Standard, m.Volk, m.Geschlecht, m.Kopf, m.Gene, m.Hautfarbe) is { } kopffehler)
            throw new ArgumentException(kopffehler);
        if (Bartkatalog.Verboten(Erbgutvorlage.Standard, m.Volk, m.Geschlecht, m.Bart, m.Bartfarbe) is { } bartfehler)
            throw new ArgumentException(bartfehler);
        return daten.Berufe.TryGetValue(m.Beruf, out var startberuf) ? startberuf.Werkstatt
            : m.Beruf == "Schmied" ? Betriebsart.Giesserei // ältere Daten ohne „berufe“
            : throw new ArgumentException($"Den Beruf „{m.Beruf}“ gibt es nicht.");
    }

    /// <summary>Die KI-Häuser, die mitspielen: die ersten <paramref name="rivalen"/> der Startbelegung, deren Betriebsarten die Daten kennen.</summary>
    private static List<Starthaus> Mitspielend(Startbelegung start, Wirtschaftsdaten daten, int rivalen) =>
        start.Haeuser.Take(rivalen).Where(h => h.Betriebe.All(b => daten.KenntArt(b.Art))).ToList();

    private static string Zahlwort(int n) => n switch { 2 => "zwei", 3 => "drei", 4 => "vier", 5 => "fünf", 6 => "sechs", 7 => "sieben", 8 => "acht", _ => n.ToString() };

    /// <summary>
    /// Ein KI-Haus mit seinen Startbetrieben, ab jetzt von der KI geführt. Der Name eines Betriebs steht am Platz der Karte, ohne Karte im Ersatz.
    /// <see cref="Schwierigkeit.Normal"/>: nur die erste Werkstatt in der Stadt („Gießerei Eisenbart“ mit einem Lehrling) – wie der Spieler;
    /// die übrigen Startbetriebe stehen frei zur Pacht bzw. zum Kauf (<see cref="Stadtwirtschaft.StartbetriebFreigeben"/>).
    /// <see cref="Schwierigkeit.Schwer"/>: alle Startbetriebe, dazu „Grube Eisenbart“ mit Umlandkräften (ab Datenversion 72 auch dort eine,
    /// vorher drei). Wie viele Leute jeder Startbetrieb hat, sagt <see cref="PersonalDaten.StartJeBetrieb"/>.
    /// </summary>
    /// <param name="karte">Die Karte der Aufstellung – nur für die Namen der Betriebe an ihren Plätzen.</param>
    /// <param name="bauzonen">Stehen die Häuser auf Grundstücken (Bauwesen aktiv)?</param>
    /// <param name="ort">Der geloste Startort (null: keiner): das Wohnhaus und die Stelle der ersten Werkstatt in der Stadt.</param>
    /// <param name="teilnehmer">Würfeln um die Startplätze: Das Haus kommt in diese Liste; seine Betriebe und die KI beginnen erst, wenn es gesetzt hat.</param>
    private static void HausAufstellen(Stadtwirtschaft w, Wirtschaftsdaten daten, Stadtkarte? karte, Starthaus h, Konto konto, string? umlandKraft,
        KiCharakter charakter, Schwierigkeit schwierigkeit, KiStaerke staerke, bool bauzonen, Startort? ort,
        List<Startteilnehmer>? teilnehmer = null)
    {
        if (w.Familien.IstAktiv)
            w.Familien.Gruenden(konto, h.Volk, h.Geschlecht, glaube: h.Glaube);
        if (bauzonen && ort is not null) w.Bauen.StartwohnhausSetzen(konto, ort.Wohnhaus, ort.WohnhausOrt);
        var profil = Partiebesetzung.Profil(ProfilFuer(charakter), daten, staerke);
        var werkstattGesetzt = false;
        (string Name, Startbetrieb Betrieb)? werkstatt = null;
        var zugaben = new List<Startzugabe>();
        var startbetriebe = h.Betriebe;
        // Bei „Normal“ nur die erste Werkstatt (hat ein Haus keine in der Stadt: seinen ersten Betrieb).
        var erste = startbetriebe.FirstOrDefault(b => daten.Art(b.Art).InDerStadt) ?? startbetriebe.FirstOrDefault();
        foreach (var b in startbetriebe)
        {
            var art = daten.Art(b.Art);
            var name = karte?.GebaeudeMit(b.Platz)?.Betrieb ?? (b.ErsatzName ?? "{art} " + Familie.NachnameAus(h.Name)).Replace("{art}", art.Name);
            if (schwierigkeit == Schwierigkeit.Normal && b != erste)
            {
                w.StartbetriebFreigeben(name, b.Art);
                continue;
            }
            var (kraft, anzahl) = art.InDerStadt ? (w.Personal.AnfaengerFuer(b.Art, "Geselle"), w.Personal.StartAnzahl(b.Art, 2))
                : (umlandKraft ?? w.Personal.AnfaengerFuer(b.Art, "Altknecht"), w.Personal.StartAnzahl(b.Art, 3));
            if (teilnehmer is not null)
            {
                if (art.InDerStadt && werkstatt is null) werkstatt = (name, b);
                else zugaben.Add(new Startzugabe(name, b.Art, b.Produkt, kraft, anzahl));
                continue;
            }
            var betrieb = w.BetriebEroeffnen(name, b.Art, konto);
            if (bauzonen && ort is not null && art.InDerStadt && !werkstattGesetzt)
            {
                w.Bauen.StartwerkstattSetzen(name, b.Art, ort.Werkstatt, ort.WerkstattOrt);
                werkstattGesetzt = true;
            }
            if (b.Produkt is { } produkt) betrieb.Produkt = produkt;
            w.Einstellen(betrieb, kraft, anzahl);
        }
        if (teilnehmer is null) w.KiAnmelden(konto, profil);
        else if (werkstatt is var (werkstattname, wb))
            teilnehmer.Add(new Startteilnehmer(konto, wb.Art, profil, werkstattname, wb.Produkt, zugaben.Count == 0 ? null : zugaben, staerke));
        else throw new ArgumentException($"{h.Name} hat keine Werkstatt in der Stadt – um die Startplätze lässt sich so nicht würfeln.");
    }
}
