using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde.Core.Gefahren;

/// <summary>
/// Ein Gebäude, in das der Blitz einschlagen kann: ein Bau der Karte (<see cref="Kartengebaeude"/>) oder ein Neubau (<see cref="Grundstueck"/>).
/// </summary>
/// <param name="Kennung">Kennung des Gebäudes in der Karte, bei Neubauten „grundstueck:&lt;Nummer&gt;“, bei Häusern der Zeilen „zeile:&lt;Nummer des Platzes&gt;“.</param>
/// <param name="Name">Für die Meldung: „Rathaus“, „die Schmiede am Markt“, „ein Bürgerhaus“ …</param>
/// <param name="X">Mitte der Grundfläche (Meter, wie die Karte).</param>
/// <param name="Z">Mitte der Grundfläche (Meter, wie die Karte).</param>
/// <param name="Hoehe">Höhe des Gebäudes (Meter, <see cref="BlitzDaten.Hoehen"/>).</param>
/// <param name="Boden">Höhe des Bodens dort (Meter).</param>
/// <param name="Betrieb">Werkstatt oder Umlandbetrieb: der Betrieb darin (sonst null).</param>
/// <param name="Bewohner">Wohnhaus eines Hauses: wer darin wohnt (sonst null).</param>
public sealed record Blitzziel(string Kennung, string Name, double X, double Z, double Hoehe, double Boden, Betrieb? Betrieb, Konto? Bewohner)
{
    /// <summary>Wem das Gebäude gehört (Werkstatt: dem Haus des Betriebs; Wohnhaus: dem Bewohner) – sonst null.</summary>
    public Konto? Besitzer => Betrieb?.Konto ?? Bewohner;

    /// <summary>Ein Bau der Stadt aus <c>blitz.stadtbau</c> (Dom, Rathaus): Die Stadtkasse zahlt die Reparatur – sonst null.</summary>
    public Stadtbauart? Stadtbau { get; init; }

    /// <summary>Halbe Ausdehnung der Grundfläche in x bzw. z (Meter, achsparallel; 0 = unbekannt) – für die Nachbarn beim Überspringen.</summary>
    public double HalbX { get; init; }

    /// <summary>Siehe <see cref="HalbX"/>.</summary>
    public double HalbZ { get; init; }

    /// <summary>Abstand der Grundflächen (Kante zu Kante, achsparallel; 0, wenn sie sich berühren) im Quadrat.</summary>
    public double AbstandImQuadrat(Blitzziel b)
    {
        var dx = Math.Max(0, Math.Abs(X - b.X) - HalbX - b.HalbX);
        var dz = Math.Max(0, Math.Abs(Z - b.Z) - HalbZ - b.HalbZ);
        return dx * dx + dz * dz;
    }
}

/// <summary>Woher ein Feuer kommt: Blitzschlag oder vom brennenden Nachbarhaus übergesprungen.</summary>
public enum Brandursache { Blitz, Uebersprung }

/// <summary>Ein Blitzeinschlag (oder ein übergesprungenes Feuer): wann, wo, bis wann es brennt und wie schwer.</summary>
/// <param name="Minute">Spielminute des Einschlags bzw. des Übersprungs.</param>
/// <param name="BrandEnde">Ab dieser Spielminute brennt es nicht mehr (gelöscht oder ausgebrannt).</param>
public sealed record Blitzeinschlag(long Minute, long BrandEnde, Blitzziel Ziel)
{
    internal Loeschplan? Kette { get; init; }

    /// <summary>Wie schwer (0 = leicht … 1 = schwer): aus der gewürfelten Brenndauer, mit Wächter kleiner (<see cref="Blitzwesen.Schwere"/>).</summary>
    public double Schwere { get; init; }

    /// <summary>Blitzschlag oder Übersprung.</summary>
    public Brandursache Ursache { get; init; }

    /// <summary>Übersprung: Name des Gebäudes, von dem das Feuer kam (sonst null).</summary>
    public string? Von { get; init; }

    /// <summary>Ist das Feuer vom Nachbarhaus übergesprungen (kein Blitz, keine Glocke, keine eigene Löschkette)?</summary>
    public bool IstUebersprung => Ursache == Brandursache.Uebersprung;

    /// <summary>Brennt es zur Spielminute <paramref name="minute"/>?</summary>
    public bool BrenntUm(long minute) => minute >= Minute && minute < BrandEnde;
}

/// <summary>
/// Blitzschlag im Gewitter (Wunsch des Nutzers vom 2.11.2026, Festlegungen des Teamleiters): Mitten in jedem Gewitter – wenn es über der Stadt
/// steht (<see cref="Wetterabschnitt.Mitte"/>) – schlägt der Blitz mit <see cref="BlitzDaten.Chance"/> in ein Gebäude der Stadt ein. Jedes
/// Gebäude kann es treffen, hohe und solche auf Anhöhen öfter (<see cref="BlitzDaten.Hoehen"/>), die Häuser der Spieler eingeschlossen. Das
/// Gebäude brennt bis zu drei Spielstunden (<see cref="BlitzDaten.DauerMinuten"/>). Die Eimerkette und Wächter verkürzen die Zeit.
///
/// <b>Schaden (Variante B, Nutzer 3.11.2026):</b> Eine Werkstatt repariert ab dem Einschlag statt zu arbeiten (<see cref="Betrieb.SabotageMinuten"/>,
/// wie nach einer Sabotage), zahlt eine Reparatur nach ihrem Bauwert und verliert einen Teil ihres Lagers; ein Wohnhaus verliert bis zur
/// Instandsetzung sein Ansehen (<see cref="Konto.WohnhausInstandBis"/>) und zahlt eine Reparatur nach der Formel der Brandstiftung. Wie schwer,
/// folgt aus der schon gewürfelten Brenndauer (<see cref="Schwere"/>, kein neuer Wurf). Wächter und Hauswächter löschen mit (Feuer kürzer und
/// leichter), das Löschfass bzw. die Brandschutz-Einrichtung (<see cref="Betrieb.BrandFaktor"/>) senkt den Schaden. Kein Ausbrennen. Eine Kirche
/// (Betrieb) hält keine Messe, solange sie brennt und still steht; Dom und Rathaus (<see cref="BlitzDaten.Stadtbau"/>) repariert die Stadtkasse,
/// bis zur Instandsetzung fällt die Dommesse bzw. fallen die Anträge der Ratssitzung aus (Nutzer 22.11.2026). Auch die Reparatur von Werkstatt und
/// Wohnhaus eines Hauses zahlt die Stadtkasse, soweit ihr Stand reicht – den Rest das Haus; das verbrannte Lager trägt das Haus (Nutzer 22.11.2026,
/// dafür die <see cref="BlitzDaten.Feuersteuer"/>). Einwohner- und Kulissenhäuser brennen nur im Bild.
///
/// <b>Überspringen</b> (<see cref="BlitzDaten.Sprung"/>): Je volle Spielstunde des Feuers kann es auf jedes Nachbarhaus überspringen (Grundflächen
/// höchstens <see cref="BlitzSprungDaten.Abstand"/> auseinander); ein übergesprungenes Feuer brennt kürzer, ist leichter und springt nicht weiter.
/// Ob und wann, wird beim Einschlag gewürfelt; der Sprung wartet bis zu seiner Minute (<see cref="Anstehend"/>).
///
/// <b>Zufall und Spielstand:</b> Jeder Wurf kommt aus einer <see cref="Zufallsquelle"/>, deren Startwert aus dem Startwert der Partie und der
/// Minute des Gewitters folgt (wie der <see cref="Wetterplan"/>). So verbraucht der Blitz keinen Wurf eines anderen Generators. Die Einschläge und
/// die anstehenden Sprünge stehen im Spielstand (<see cref="BlitzStand"/>) und werden beim Laden übernommen. Nur Spielstände mit Daten 68 bis 70 ohne
/// dieses Feld rechnen sie wie früher aus dem Wetterplan nach; ältere beginnen ohne Einschläge.
/// </summary>
public sealed class Blitzwesen
{
    private readonly Stadtwirtschaft _w;
    private readonly int _startwert;
    private readonly Wetterplan _plan;
    private readonly List<Blitzeinschlag> _einschlaege = new();

    /// <summary>Gewürfelte Sprünge, die erst noch kommen – nach Minute, bei gleicher Minute in der Reihenfolge des Würfelns.</summary>
    private readonly List<Blitzeinschlag> _anstehend = new();

    /// <summary>Schalter: −1 = noch nicht nachgerechnet (neu oder nach dem Laden), sonst die Minute nach dem letzten Lauf von <see cref="Minute"/>.</summary>
    private long _bekanntBis = -1;

    internal Blitzwesen(Stadtwirtschaft w, BlitzDaten? daten, int startwert)
    {
        _w = w;
        Daten = daten;
        _startwert = startwert;
        _plan = new Wetterplan(startwert);
    }

    public BlitzDaten? Daten { get; }

    /// <summary>Schlägt der Blitz ein? Dafür braucht es den Abschnitt „blitz“ und die Karte (sonst weiß der Kern nicht, wo Gebäude stehen).</summary>
    public bool IstAktiv => Daten is not null && _w.Karte is not null;

    /// <summary>Der Wetterplan der Partie (derselbe wie in der Darstellung).</summary>
    public Wetterplan Wetter => _plan;

    /// <summary>
    /// Die Einschläge des laufenden Jahres und noch brennende des Vorjahres (ältere fallen zum Jahreswechsel weg), samt übergesprungener Feuer,
    /// der jüngste zuletzt. Stehen im Spielstand.
    /// </summary>
    public IReadOnlyList<Blitzeinschlag> Einschlaege
    {
        get
        {
            Nachrechnen(_w.Uhr.VergangeneMinuten);
            return _einschlaege;
        }
    }

    /// <summary>Sprünge, die schon gewürfelt sind, aber erst noch kommen (für Tests; das Bild zeigt sie erst, wenn sie in <see cref="Einschlaege"/> stehen).</summary>
    public IReadOnlyList<Blitzeinschlag> Anstehend => _anstehend;

    /// <summary>Spielminute des Sturmläutens, auch ohne Wasserweg. Für alte Daten die bisherige Wartezeit bei Standardtempo.</summary>
    public long? Alarmminute(Blitzeinschlag e)
    {
        if (e.IstUebersprung) return null;
        if (e.Kette?.Hilfe is { } hilfe) return hilfe.Alarmminute;
        return e.Minute + (Daten?.Eimerkette?.Alarm?.Verzug(e.Minute)
            ?? (int)Math.Ceiling((5 + e.Minute % 5) / Taktgeber.SekundenJeSpielminute));
    }

    /// <summary>Aktive Ketten einschließlich Abbau. Die Darstellung liest nur, die Spielminute bestimmt die Phase.</summary>
    public IEnumerable<Eimerkette> Eimerketten
    {
        get
        {
            var jetzt = _w.Uhr.VergangeneMinuten;
            foreach (var e in Einschlaege)
                if (e.Kette is { } kette && jetzt >= e.Minute && jetzt < e.BrandEnde + kette.Daten.AbbauMinuten)
                    yield return kette.Lesen(e, jetzt);
        }
    }

    /// <summary>
    /// Alle Feuer, die gerade brennen – ohne <see cref="Nachrechnen"/>, also ohne Nebenwirkung, wenn nur eine Bauvorschau fragt. Im Lauf der Partie
    /// ist die Liste nach jeder Spielminute und nach dem Laden vollständig.
    /// </summary>
    internal IEnumerable<Blitzeinschlag> Brennende()
    {
        var jetzt = _w.Uhr.VergangeneMinuten;
        return _einschlaege.Where(e => e.BrenntUm(jetzt));
    }

    /// <summary>Flächen von Häusern, die während ihres Brands abgerissen wurden, mit dessen Ende (BS-5). Stehen im Spielstand.</summary>
    private readonly List<(Rechteck Flaeche, long Ende)> _abrissbraende = new();

    /// <summary>Vor dem Abriss eines Grundstücks: Brennt es, bleibt seine Grundfläche bis zum Ende des Feuers gesperrt.</summary>
    internal void Abgerissen(int grundstueck, Rechteck flaeche)
    {
        var kennung = "grundstueck:" + Zahlenformat.Ganz(grundstueck);
        var ende = 0L;
        foreach (var e in Brennende())
            if (e.Ziel.Kennung == kennung || flaeche.Enthaelt(e.Ziel.X, e.Ziel.Z)) ende = Math.Max(ende, e.BrandEnde);
        if (ende > 0) _abrissbraende.Add((flaeche, ende));
    }

    /// <summary>Überdeckt die Fläche ein abgerissenes Haus, an dessen Stelle es noch brennt?</summary>
    internal bool BrenntAufAbrissflaeche(Rechteck flaeche) =>
        _abrissbraende.Any(a => _w.Uhr.VergangeneMinuten < a.Ende && a.Flaeche.Ueberlappt(flaeche));

    /// <summary>Brennt das Haus auf diesem Platz der Zeile oder liegt er in der Fläche eines gerade brennend abgerissenen? (BS-6: kein Einzug.)</summary>
    internal bool BrenntPlatz(Zeilenplatz p)
    {
        var kennung = "zeile:" + Zahlenformat.Ganz(p.Nummer);
        return BrenntAufAbrissflaeche(p.Rechteck) || Brennende().Any(e => e.Ziel.Kennung == kennung);
    }

    /// <summary>Brennt das Haus auf diesem Grundstück? (BS-6: ein brennender Leerstand wird weder gekauft noch abgerissen.)</summary>
    internal bool BrenntGrundstueck(Grundstueck g)
    {
        var kennung = "grundstueck:" + Zahlenformat.Ganz(g.Nummer);
        var flaeche = Bauwesen.RechteckVon(g);
        return Brennende().Any(e => e.Ziel.Kennung == kennung || flaeche.Enthaelt(e.Ziel.X, e.Ziel.Z));
    }

    /// <summary>Geht in dieser Spielminute ein Feuer aus? Dann suchen wartende Haushalte neu.</summary>
    internal bool BrandEndet(long minute) => _einschlaege.Any(e => e.BrandEnde == minute) || _abrissbraende.Any(a => a.Ende == minute);

    /// <summary>
    /// Brennt es dort, wo dieser Betrieb oder diese freie Liegenschaft steht? Gefragt wird nach dem Platz (Grundstück bzw. Kartenplatz), nicht nach
    /// <see cref="Blitzziel.Betrieb"/>: Nach Verkauf und Rückkauf ist das ein anderes Objekt, im geladenen Spielstand fehlt es ganz (BS-6).
    /// </summary>
    internal bool BrenntStandort(string betrieb)
    {
        if (_w.Bauen.PlatzVon(betrieb) is not { } p) return false;
        var kennung = p.Gebaeude?.Kennung ?? p.Grundstueck!.Kennung ?? "grundstueck:" + p.Grundstueck.Nummer; // wie in Ziele()
        return Brennende().Any(e => e.Ziel.Kennung == kennung);
    }

    /// <summary>Brennt das Wohnhaus, in dem dieses Haus jetzt wohnt? (Nicht das alte, aus dem es schon ausgezogen ist.)</summary>
    internal bool BrenntWohnhaus(Konto k)
    {
        var haus = _w.Bauen.Wohnhaus(k);
        return Brennende().Any(e => e.Ziel.Bewohner == k && (haus is null || Bauwesen.RechteckVon(haus).Enthaelt(e.Ziel.X, e.Ziel.Z)));
    }

    /// <summary>Das Feuer, das gerade in diesem Gebäude brennt (Kennung wie <see cref="Blitzziel.Kennung"/>) – oder null.</summary>
    public Blitzeinschlag? Brand(string kennung) =>
        Einschlaege.LastOrDefault(e => e.Ziel.Kennung == kennung && e.BrenntUm(_w.Uhr.VergangeneMinuten));

    /// <summary>
    /// Das Feuer (Blitz oder Übersprung), nach dem das Wohnhaus dieses Hauses gerade instand gesetzt wird – oder null (dann war es eine
    /// Brandstiftung oder ist vorbei). Für das Bild: Brandbeginn statt aus der Dauer zu raten.
    /// </summary>
    public Blitzeinschlag? WohnhausBrand(Konto k) =>
        k.WohnhausInstandBis is { } bis && Daten is { } d
            ? Einschlaege.LastOrDefault(e => e.Ziel.Bewohner == k && e.BrandEnde + d.InstandMinuten == bis)
            : null;

    /// <summary>
    /// Wie schwer ein Feuer mit dieser gewürfelten Dauer ist: 0 beim kürzesten (<see cref="BlitzDaten.DauerMinuten"/>[0]) … 1 beim längsten.
    /// Kein eigener Wurf – die Dauer ist ohnehin gewürfelt.
    /// </summary>
    public double Schwere(int dauer)
    {
        var d = Daten!.DauerMinuten;
        return d[1] > d[0] ? Math.Clamp((dauer - d[0]) / (double)(d[1] - d[0]), 0, 1) : 1;
    }

    /// <summary>Wert zwischen [leicht, schwer] nach der Schwere.</summary>
    internal static double Anteil(double[] paar, double schwere) => paar[0] + (paar[1] - paar[0]) * schwere;

    /// <summary>
    /// Die Minuten dieses Jahres, zu denen ein Gewitter über der Stadt steht und der Blitz einschlagen kann (Spielminuten seit Spielbeginn).
    /// Für Tests und die Messung.
    /// </summary>
    public IEnumerable<long> Gewitterminuten(int jahr)
    {
        foreach (var a in _plan.Abschnitte(jahr))
            if (a.Lage == Wetterlage.Gewitter)
                yield return (long)jahr * Spielzeit.MinutenProTag + a.Mitte;
    }

    /// <summary>Jede Spielminute: Einschlag mitten im Gewitter, Meldung, wenn ein Feuer aus ist.</summary>
    internal void Minute(Spielzeit zeit)
    {
        if (!IstAktiv) return;
        var jetzt = zeit.VergangeneMinuten;
        Nachrechnen(jetzt);
        foreach (var e in _einschlaege)
            if (e.BrandEnde == jetzt)
            {
                var besitzer = Aufgegeben(e.Ziel) ? null : e.Ziel.Besitzer; // inzwischen verkauft: wie nach dem Laden ohne Haus
                _w.Melden($"{Gross(_w.AktuellerName(e.Ziel.Name))}{(besitzer is { } b ? $" ({b.Inhaber})" : "")} brennt nicht mehr – {(besitzer is not null ? "es bleiben Ruß und Schaden" : "es bleibt Ruß")}.");
            }
        while (_anstehend.Count > 0 && _anstehend[0].Minute <= jetzt)
        {
            var sprung = _anstehend[0];
            _anstehend.RemoveAt(0);
            if (sprung.Minute == jetzt) Ueberspringen(sprung, jetzt);
        }
        if (IstGewitterminute(jetzt) && Wurf(jetzt, out var ziel, out var dauer, out var zufall))
            Einschlagen(ziel, jetzt, dauer, zufall, wirken: true);
        _bekanntBis = jetzt + 1;
    }

    /// <summary>
    /// Entwicklerfenster und Startoption <c>--blitzschlag</c>: Der Blitz schlägt sofort ein – in das Gebäude mit dieser Kennung (oder den Betrieb
    /// mit diesem Namen, oder das Wohnhaus dieses Hauses) bzw. bei null in eines nach den Gewichten. Ohne Gewitter.
    /// </summary>
    internal Befehlsergebnis Entwicklerblitz(string? gebaeude, Konto? haus)
    {
        if (!IstAktiv) return Befehlsergebnis.Abgelehnt("In dieser Stadt schlägt kein Blitz ein (Abschnitt „blitz“ oder Karte fehlt).");
        var jetzt = _w.Uhr.VergangeneMinuten;
        Nachrechnen(jetzt);
        var ziele = Ziele();
        Blitzziel? ziel;
        var zufall = new Zufallsquelle(Saat(jetzt) ^ 0x5bd1e995);
        if (gebaeude is null)
            ziel = Waehlen(ziele, zufall.NextDouble());
        else
            ziel = ziele.FirstOrDefault(z => z.Kennung == gebaeude)
                   ?? ziele.FirstOrDefault(z => z.Betrieb?.Name == gebaeude)
                   ?? (gebaeude == "haus" && haus is not null ? ziele.FirstOrDefault(z => z.Bewohner == haus) : null)
                   ?? (gebaeude == "werkstatt" && haus is not null ? ziele.FirstOrDefault(z => z.Betrieb is { IstWerkstatt: true } b && b.Konto == haus) : null);
        if (ziel is null) return Befehlsergebnis.Abgelehnt($"Ein Gebäude „{gebaeude}“ gibt es hier nicht.");
        if (Einschlaege.Any(e => e.Ziel.Kennung == ziel.Kennung && e.BrenntUm(jetzt)))
            return Befehlsergebnis.Abgelehnt($"{_w.AktuellerName(ziel.Name)} brennt schon.");
        var d = Daten!.DauerMinuten;
        var e = Einschlagen(ziel, jetzt, d[0] + zufall.Next(d[1] - d[0] + 1), zufall, wirken: true);
        return Befehlsergebnis.Ok($"Blitzschlag: {Gross(ziel.Name)} – es brennt {Zahlenformat.Knapp((e.BrandEnde - e.Minute) / 60.0)} Stunden.");
    }

    // ── Würfeln ─────────────────────────────────────────────────────────────

    private bool IstGewitterminute(long minute)
    {
        var (abschnitte, i, imTag) = _plan.Stelle(minute);
        return abschnitte[i].Lage == Wetterlage.Gewitter && abschnitte[i].Mitte == imTag;
    }

    /// <summary>Startwert des Zufalls für das Gewitter zu dieser Minute: aus dem Startwert der Partie und der Minute, sonst nichts.</summary>
    /// Gut durchmischt (<see cref="Dynastie.Zugwuerfel.Mischen"/>): Benachbarte Startwerte entscheiden sonst oft gleich (Befund der Prüfung).
    private int Saat(long minute) => Dynastie.Zugwuerfel.Mischen(_startwert, (int)minute, 0x426C69);

    /// <summary>
    /// Würfelt für das Gewitter zur Minute <paramref name="minute"/>: Schlägt es ein, wo, und wie lange brennt es (gewürfelte Dauer, ohne Wächter)?
    /// <paramref name="zufall"/> würfelt danach die Sprünge – hinter Chance, Ziel und Dauer, so ändern sich die alten Würfe nicht.
    /// </summary>
    private bool Wurf(long minute, out Blitzziel ziel, out int dauer, out Zufallsquelle zufall)
    {
        ziel = null!;
        dauer = 0;
        var d = Daten!;
        zufall = new Zufallsquelle(Saat(minute));
        if (zufall.NextDouble() >= d.Chance) return false;
        if (Waehlen(Ziele(), zufall.NextDouble()) is not { } z) return false;
        ziel = z;
        dauer = d.DauerMinuten[0] + zufall.Next(d.DauerMinuten[1] - d.DauerMinuten[0] + 1);
        return true;
    }

    /// <summary>Ein Gebäude nach Gewicht (Höhe über dem mittleren Boden der Stadt); <paramref name="wurf"/> 0 … 1.</summary>
    internal static Blitzziel? Waehlen(IReadOnlyList<Blitzziel> ziele, double wurf)
    {
        if (ziele.Count == 0) return null;
        var mittel = 0.0;
        foreach (var z in ziele) mittel += z.Boden;
        mittel /= ziele.Count;
        var gewichte = new double[ziele.Count];
        var summe = 0.0;
        for (var i = 0; i < ziele.Count; i++)
            summe += gewichte[i] = Gewicht(ziele[i], mittel);
        var rest = wurf * summe;
        for (var i = 0; i < ziele.Count; i++)
            if ((rest -= gewichte[i]) < 0) return ziele[i];
        return ziele[^1];
    }

    /// <summary>
    /// Gewicht eines Gebäudes: Höhe + Höhe des Bodens über dem Mittel der Stadt, mindestens 1 – hohe Bauten und Anhöhen trifft es öfter. Linear
    /// (Teamleiter 2.11.2026): Zum Quadrat bekamen Kirchen und Dom zwei Drittel aller Einschläge, die Häuser der Spieler fast nie einen.
    /// </summary>
    internal static double Gewicht(Blitzziel ziel, double mittlererBoden)
    {
        return Math.Max(1, ziel.Hoehe + ziel.Boden - mittlererBoden);
    }

    // ── Ziele ───────────────────────────────────────────────────────────────

    /// <summary>
    /// Alle Gebäude, die es treffen kann, in fester Reihenfolge (erst die Karte in ihrer Reihenfolge, dann die Häuser der Zeilen entlang der Fronten, dann die Neubauten nach Nummer): Werkstätten
    /// und Umlandbetriebe, bewohnte und leere Wohnhäuser, Einwohner- und Kulissenhäuser, Rathaus, Kirchen und die übrigen Sonderbauten. Nicht:
    /// Marktplatz (Höhe 0), Felsberge, Weiden, Felder, Wald, Bauplätze und Baustellen.
    /// Die Häuser der Zeilen folgen der laufenden Belegung (<see cref="Bauwesen.Zeilenplaetze"/>): Ihre Kennung <c>zeile:Nummer</c> gilt, solange
    /// der Platz steht (der Rest einer angeschnittenen Kulisse behält sie), und verschwindet mit ihm; freie Plätze und Lücken sind keine Ziele.
    /// Die Liste wird bei jedem Aufruf neu gerechnet (in Köln gut 250 Häuser) – nur bei Einschlag und Übersprung aufrufen, nicht je Minute.
    /// </summary>
    public IReadOnlyList<Blitzziel> Ziele()
    {
        var liste = new List<Blitzziel>();
        if (_w.Karte is not { } karte || Daten is not { } d) return liste;
        var katalog = karte.Katalog;
        var bau = _w.Bauen;
        var betriebeAufPlaetzen = new Dictionary<string, Betrieb>();
        // über das Bauwesen: Eine Werkstatt auf einem Werkstattplatz der Karte (alter Spielstand) steht auf dem Platz der Karte
        foreach (var b in _w.Betriebe)
            if ((bau.IstAktiv ? bau.PlatzVon(b.Name)?.Gebaeude : karte.PlatzVon(b.Name)) is { } platz && !betriebeAufPlaetzen.ContainsKey(platz.Kennung))
                betriebeAufPlaetzen[platz.Kennung] = b;
        var grundstueckNachKennung = new Dictionary<string, Grundstueck>();
        foreach (var g in bau.Grundstuecke)
            if (g.Kennung is { } k) grundstueckNachKennung[k] = g;

        double Hoehe(string? kennung) => kennung is not null && d.Hoehen.TryGetValue(kennung, out var h) ? h : d.Standardhoehe;
        double Boden(double x, double z) => karte.Hoehen?.Hoehe(x, z) ?? 0;
        string WerkstattName(Betrieb b) => b.Name;
        string? WerkstattModell(Betrieb b) => katalog?.Werkstatt(b.Artdaten.Beruf)?.Kennung;

        foreach (var g in karte.Gebaeude)
        {
            // Auch mit älteren Blitzdaten ohne Höhenangabe sind Brunnen niemals Ziele.
            if (Stadtkarte.IstMarkt(g.Katalog) || g.Katalog == Loeschweg.Ziehbrunnen) continue;
            var (x, z) = (g.Punkt[0], g.Punkt[1]);
            switch (g.Art)
            {
                case Bausteinart.Werkstattplatz:
                case Bausteinart.Umlandbetrieb:
                {
                    // eine Baustelle auf einem Werkstattplatz (alter Spielstand) brennt nicht
                    if (grundstueckNachKennung.TryGetValue(g.Kennung, out var frei) && (frei.Art == Grundstuecksart.Bauplatz || frei.Arbeit is not null)) continue;
                    var b = betriebeAufPlaetzen.GetValueOrDefault(g.Kennung);
                    // Ein Werkstattplatz ohne Betrieb und ohne Namen ist ein freier Platz einer alten Karte: Dort steht nichts (15.11.2026, „nur noch Bauzonen“).
                    if (g.Art == Bausteinart.Werkstattplatz && b is null && string.IsNullOrEmpty(g.Betrieb)) continue;
                    var h = g.Art == Bausteinart.Umlandbetrieb ? Hoehe(g.Katalog) : b is null ? Hoehe(g.Katalog) : Hoehe(WerkstattModell(b));
                    if (h <= 0) continue;
                    var name = b is not null ? WerkstattName(b) : g.Name != "" ? g.Name : "eine leere Werkstatt";
                    liste.Add(Flaeche(new Blitzziel(g.Kennung, name, x, z, h, Boden(x, z), b, null), g.Grundriss));
                    break;
                }
                case Bausteinart.Wohnhausplatz:
                {
                    // Der Platz zählt nur, wenn ein Haus darauf steht (bewohnt oder leer, keine Baustelle und kein Bauplatz)
                    if (!grundstueckNachKennung.TryGetValue(g.Kennung, out var gs) || gs.Art != Grundstuecksart.Wohnhaus || gs.Arbeit is not null) continue;
                    if (WohnhausZiel(gs, g.Kennung, katalog, d) is { } ziel) liste.Add(Flaeche(ziel with { Boden = Boden(ziel.X, ziel.Z) }, g.Grundriss ?? gs.Grundriss));
                    break;
                }
                case Bausteinart.Einwohnerplatz:
                case Bausteinart.Kulisse:
                case Bausteinart.Sonderbau:
                {
                    var h = Hoehe(g.Katalog);
                    if (h <= 0) continue;
                    var name = g.Art switch
                    {
                        Bausteinart.Sonderbau => g.Name != "" ? g.Name : g.Baustein?.Anzeigename ?? g.Kennung,
                        _ => "ein Bürgerhaus",
                    };
                    var stadtbau = g.Art == Bausteinart.Sonderbau && g.Katalog is { } kat && d.Stadtbau.TryGetValue(kat, out var sb) ? sb.Art : (Stadtbauart?)null;
                    liste.Add(Flaeche(new Blitzziel(g.Kennung, name, x, z, h, Boden(x, z), null, null) { Stadtbau = stadtbau }, g.Grundriss));
                    break;
                }
            }
        }
        // Die Häuser der Zeilen (Kulissen und Einwohnerhäuser; bis Datenversion 101 Gebäude der Karte) – Höhe wie die früheren Einwohner- und Kulissenhäuser
        foreach (var p in bau.Zeilenplaetze)
        {
            if (p.Zustand == Zeilenzustand.Frei) continue;
            var r = p.Rechteck;
            var h = Hoehe(p.Parzelle.Lage switch { Lage.Kern => "kulisse_buergerhaus", Lage.Mauerring => "einwohnerplatz_ring", _ => "einwohnerplatz_vorstadt" });
            if (h <= 0) continue;
            var (x0, z0, x1, z1) = r.Rahmen();
            liste.Add(new Blitzziel("zeile:" + Zahlenformat.Ganz(p.Nummer), "ein Bürgerhaus", r.X, r.Z, h, Boden(r.X, r.Z), null, null)
                { HalbX = (x1 - x0) / 2, HalbZ = (z1 - z0) / 2 });
        }
        foreach (var gs in bau.Grundstuecke.OrderBy(g => g.Nummer))
        {
            if (gs.Kennung is not null || gs.Arbeit is not null) continue; // Startplätze stehen oben; Baustellen brennen nicht
            var kennung = "grundstueck:" + gs.Nummer;
            var (x, z) = (gs.Grundriss.X, gs.Grundriss.Z);
            if (gs.Art == Grundstuecksart.Werkstatt && gs.Betrieb is { } name && _w.Betriebe.FirstOrDefault(b => b.Name == name) is { } b)
                liste.Add(Flaeche(new Blitzziel(kennung, WerkstattName(b), x, z, Hoehe(WerkstattModell(b)), Boden(x, z), b, null), gs.Grundriss));
            else if (gs.Art == Grundstuecksart.Wohnhaus && WohnhausZiel(gs, kennung, katalog, d) is { } ziel)
                liste.Add(Flaeche(ziel with { Boden = Boden(x, z) }, gs.Grundriss));
        }
        return liste;
    }

    private static Blitzziel Flaeche(Blitzziel ziel, Grundriss? g) => g is { } r ? ziel with { HalbX = r.HalbX, HalbZ = r.HalbZ } : ziel;

    private Blitzziel? WohnhausZiel(Grundstueck gs, string kennung, Gebaeudekatalog? katalog, BlitzDaten d)
    {
        var bewohner = gs.Besitzer;
        var modell = katalog?.Wohnhaus(gs.Stufe)?.Kennung;
        var h = modell is not null && d.Hoehen.TryGetValue(modell, out var m) ? m : d.Standardhoehe;
        if (h <= 0) return null;
        var stufe = bewohner is not null ? _w.Wohnen.Stufe(bewohner)?.Name : null;
        var name = bewohner is { IstAktiv: true } ? $"{(stufe is null ? "das Wohnhaus" : "das " + stufe)} von {bewohner.Inhaber}" : "ein leeres Wohnhaus";
        return new Blitzziel(kennung, name, gs.Grundriss.X, gs.Grundriss.Z, h, 0, null, bewohner is { IstAktiv: true } ? bewohner : null);
    }

    // ── Einschlagen ─────────────────────────────────────────────────────────

    /// <summary>Löscht hier ein Wächter (Werkstatt) bzw. Hauswächter (Wohnhaus) mit?</summary>
    private static bool Bewacht(Blitzziel ziel) => ziel.Betrieb?.Waechter == true || ziel.Bewohner?.Hauswaechter == true;

    /// <summary>Wie lange es brennt: gewürfelte Dauer, mit Wächter kürzer (mindestens 1 Minute).</summary>
    private int Brenndauer(Blitzziel ziel, double dauer) =>
        Math.Max(1, (int)Math.Round(dauer * (Bewacht(ziel) ? Daten!.WaechterFaktor : 1)));

    /// <summary>
    /// Der Blitz schlägt ein. Mit <paramref name="wirken"/> (im Lauf der Partie) bekommt das Gebäude seinen Schaden und es gibt eine Meldung;
    /// ohne (beim Nachrechnen für Spielstände mit Daten 68 bis 70) wird der Einschlag nur gemerkt – der Schaden steht dann schon im Spielstand.
    /// <paramref name="dauer"/> ist die gewürfelte Dauer (ohne Wächter); <paramref name="zufall"/> würfelt danach die Sprünge.
    /// </summary>
    private Blitzeinschlag Einschlagen(Blitzziel ziel, long minute, int dauer, Zufallsquelle zufall, bool wirken, long nachrechnenBis = 0)
    {
        // Schaden und Sprünge werden sofort gebucht bzw. gewürfelt. Darum den Nachschub
        // einmal vorab ausrechnen, unabhängig von Bildern, Spielerzahl und Spieltempo.
        var kette = Daten!.Eimerkette is { } daten ? Loeschweg.Planen(_w, ziel, minute, daten, _einschlaege) : null;
        if (kette is not null) dauer = kette.Loeschdauer(dauer, Daten!.DauerMinuten[0]);
        var bewacht = Bewacht(ziel) ? Daten!.WaechterFaktor : 1;
        var e = new Blitzeinschlag(minute, minute + Brenndauer(ziel, dauer), ziel) { Schwere = Schwere(dauer) * bewacht, Kette = kette };
        _einschlaege.Add(e);
        if (Daten!.Sprung is { } sprung)
            foreach (var j in SpruengeWuerfeln(e, dauer, zufall, sprung))
                if (wirken || j.Minute >= nachrechnenBis) Einreihen(j);
                else _einschlaege.Add(j);
        if (!wirken) return e;
        var wem = ziel.Betrieb is { } bb ? $" ({bb.Konto.Inhaber})" : "";
        _w.Melden(Meldungsart.Feuer, $"Blitzschlag! {Gross(ziel.Name)}{wem} brennt.{Wirken(e)}", gebaeude: ziel);
        return e;
    }

    /// <summary>Ein gewürfelter Sprung ist dran: Das Nachbarhaus fängt Feuer – wenn es nicht schon brennt, noch steht und dasselbe Gebäude ist.</summary>
    private void Ueberspringen(Blitzeinschlag j, long jetzt)
    {
        if (_einschlaege.Any(e => e.Ziel.Kennung == j.Ziel.Kennung && e.BrenntUm(jetzt))) return;
        if (Aufgegeben(j.Ziel) || j.Ziel.Betrieb is { Konto.IstAktiv: false }) return; // verkauft oder aufgegeben: das Ziel stimmt nicht mehr
        if (j.Ziel.Bewohner is { IstAktiv: false }) return;
        if (Ziele().All(z => z.Kennung != j.Ziel.Kennung)) return; // seit dem Einschlag abgerissen oder überbaut: Dort steht nichts mehr, das brennen kann
        _einschlaege.Add(j);
        var wem = j.Ziel.Betrieb is { } bb ? $" ({bb.Konto.Inhaber})" : "";
        _w.Melden(Meldungsart.Feuer, $"Funkenflug! Das Feuer springt von {_w.AktuellerName(j.Von)} auf {_w.AktuellerName(j.Ziel.Name)}{wem} über.{Wirken(j)}", gebaeude: j.Ziel);
    }

    /// <summary>Gehört der Betrieb dieses Ziels niemandem mehr (verkauft, Bankrott)? Kauft ihn wieder jemand, ist es ein neuer Betrieb.</summary>
    private bool Aufgegeben(Blitzziel ziel) => ziel.Betrieb is { } b && !_w.Betriebe.Contains(b);

    private void Einreihen(Blitzeinschlag j)
    {
        var i = _anstehend.FindLastIndex(x => x.Minute <= j.Minute) + 1;
        _anstehend.Insert(i, j);
    }

    /// <summary>
    /// Würfelt beim Einschlag, ob und wann das Feuer überspringt: je volle Spielstunde des Feuers je Nachbar (nach Kennung, ordinal) ein Wurf,
    /// solange er nicht schon getroffen ist – Wurf k fällt <see cref="BlitzSprungDaten.WurfMinute"/> nach dem Einschlag (erster Wurf plus
    /// k Wurfabstände plus Zuschlag je Meter Abstand; Brandsprung später, 10.12.2026), nur solange das Feuer brennt. Chance mal Brandschutz des
    /// Nachbarn (Löschfass, Einrichtung) und mal <see cref="BlitzSprungDaten.WaechterFaktor"/>, wenn er einen Wächter hat. Das übergesprungene
    /// Feuer springt nicht weiter. Die Sprünge kommen nach Minute geordnet zurück (bei gleicher Minute nach Kennung).
    /// </summary>
    private List<Blitzeinschlag> SpruengeWuerfeln(Blitzeinschlag e, int dauer, Zufallsquelle zufall, BlitzSprungDaten sp)
    {
        var spruenge = new List<Blitzeinschlag>();
        var stunden = (int)((e.BrandEnde - e.Minute) / 60);
        if (stunden == 0 || sp.ChanceJeStunde <= 0) return spruenge;
        var grenze = sp.Abstand * sp.Abstand;
        var nachbarn = Ziele().Where(z => z.Kennung != e.Ziel.Kennung && e.Ziel.AbstandImQuadrat(z) <= grenze)
            .OrderBy(z => z.Kennung, StringComparer.Ordinal).ToList();
        if (nachbarn.Count == 0) return spruenge;
        var getroffen = new bool[nachbarn.Count];
        var meter = nachbarn.Select(n => Math.Sqrt(e.Ziel.AbstandImQuadrat(n))).ToArray();
        for (var stunde = 0; stunde < stunden; stunde++)
        {
            for (var i = 0; i < nachbarn.Count; i++)
            {
                if (getroffen[i]) continue;
                var um = e.Minute + sp.WurfMinute(stunde, meter[i]);
                if (um >= e.BrandEnde) continue; // das Feuer ist schon aus: kein Wurf
                var n = nachbarn[i];
                var chance = sp.ChanceJeStunde * Brandschutz(n) * (Bewacht(n) ? sp.WaechterFaktor : 1);
                if (zufall.NextDouble() >= chance) continue;
                getroffen[i] = true;
                var bewacht = Bewacht(n) ? Daten!.WaechterFaktor : 1;
                spruenge.Add(new Blitzeinschlag(um, um + Brenndauer(n, dauer * sp.DauerFaktor), n)
                {
                    Schwere = Schwere(dauer) * sp.SchwereFaktor * bewacht, Ursache = Brandursache.Uebersprung, Von = e.Ziel.Name,
                });
            }
        }
        return spruenge.OrderBy(j => j.Minute).ThenBy(j => j.Ziel.Kennung, StringComparer.Ordinal).ToList();
    }

    /// <summary>Brandschutz des Gebäudes: Löschfass der Werkstatt bzw. Brandschutz-Einrichtung des Wohnhauses (1 = keiner, kleiner = besser).</summary>
    private double Brandschutz(Blitzziel ziel) =>
        ziel.Betrieb?.BrandFaktor ?? (ziel.Bewohner is { } k && _w.Wohnen.Daten is not null ? _w.Wohnen.BrandFaktor(k) : 1);

    /// <summary>Für die Messpartie einmal beim Ausbruch, mit bezahlter Reparatur und Wert der verbrannten Ware.</summary>
    internal event Action<Blitzeinschlag, double>? Brandschaden;

    /// <summary>
    /// Der Schaden eines Feuers (Blitz oder Übersprung), gebucht in der Minute, in der es ausbricht; gibt den Satz für die Meldung zurück.
    /// Werkstatt: Stillstand, Reparatur nach Bauwert, Lager verbrennt anteilig. Wohnhaus: Ansehen fehlt bis zur Instandsetzung, Reparatur.
    /// </summary>
    private string Wirken(Blitzeinschlag e)
    {
        var d = Daten!;
        var waehrung = _w.Daten.Allgemein.Waehrung;
        if (e.Ziel.Betrieb is { } b)
        {
            b.Sabotieren(d.StillstandMinuten);
            var schutz = b.BrandFaktor;
            var reparatur = Math.Round(Math.Max(d.Reparatur, Anteil(d.ReparaturAnteil, e.Schwere) * _w.Bauwert(b)) * schutz);
            var verbrannt = LagerVerbrennen(b, Anteil(d.LagerAnteil, e.Schwere) * schutz, out var warenwert);
            var stadt = 0.0;
            if (reparatur > 0 && b.Konto.IstAktiv)
            {
                stadt = StadtkasseZahlt(reparatur);
                if (reparatur > stadt) b.SchadenBuchen(reparatur - stadt);
            }
            else reparatur = 0;
            if (reparatur + warenwert > 0) b.BrandBuchen(reparatur + warenwert);
            if (d.OhneMesse && _w.Kirchenwesen.IstKirche(b)) // die Kirche hält keine Messe, solange sie brennt und still steht
                InstandSetzen(KircheSchluessel(b), e.BrandEnde + d.InstandMinuten);
            Brandschaden?.Invoke(e, reparatur + warenwert);
            return $" {d.StillstandMinuten / 60} Arbeitsstunden steht die Arbeit still" +
                   (reparatur > 0 ? $", Reparatur {Zahlenformat.Ganz(reparatur)} {waehrung}{Bezahlt(reparatur, stadt, waehrung)}" : "") +
                   (verbrannt.Count > 0 ? $"; verbrannt: {string.Join(", ", verbrannt.Select(v => $"{Zahlenformat.Ganz(v.Stueck)} {v.Ware}"))}" : "") + ".";
        }
        if (e.Ziel.Bewohner is { } k && _w.Wohnen.Daten is not null)
        {
            var bis = e.BrandEnde + d.InstandMinuten;
            _w.Wohnen.Brand(k, Math.Max(k.WohnhausInstandBis ?? 0, bis));
            var grund = _w.Gauner.IstAktiv && _w.Gauner.Daten.Wohnhaus is not null ? _w.Gauner.Brandschaden(k) : 0;
            var reparatur = Math.Round(Math.Max(d.WohnhausReparatur, Anteil(d.WohnhausAnteil, e.Schwere) * grund) * _w.Wohnen.BrandFaktor(k));
            var stadt = reparatur > 0 ? StadtkasseZahlt(reparatur) : 0;
            if (reparatur > stadt) k.Schaden(reparatur - stadt);
            _w.Familien.ZugAnlass(k, "blitz"); // Brand durch Blitz: Narbe, vielleicht entstellt (Versehrungen; eigener Anlass, damit ältere Daten ohne ihn bleiben, wie sie waren)
            Brandschaden?.Invoke(e, reparatur);
            return " Bis es instand gesetzt ist, fehlt das Ansehen des Hauses." +
                   (reparatur > 0 ? $" Reparatur {Zahlenformat.Ganz(reparatur)} {waehrung}{Bezahlt(reparatur, stadt, waehrung)}." : "");
        }
        if (e.Ziel.Stadtbau is { } art && e.Ziel.Kennung is var kennung && FindeStadtbau(kennung, art) is { } bau)
            return StadtbauWirken(e, art, bau);
        Brandschaden?.Invoke(e, 0);
        return "";
    }

    /// <summary>
    /// Die Stadtkasse zahlt eine Reparatur (Posten „Brandschaden“), soweit ihr Stand reicht – nie unter 0 (Nutzer 22.11.2026, D1). Gibt den
    /// gezahlten Betrag zurück; ohne Stadtkasse 0.
    /// </summary>
    private double StadtkasseZahlt(double reparatur)
    {
        var kasse = _w.Kasse;
        var gezahlt = kasse.IstAktiv ? Math.Min(reparatur, Math.Max(0, Math.Floor(kasse.Stand))) : 0;
        if (gezahlt > 0) kasse.Buchen(Politik.Kassenposten.Brandschaden, gezahlt);
        return gezahlt;
    }

    /// <summary>Wer die Reparatur eines Hauses zahlt (Satzende der Meldung); ohne Stadtkasse leer – das Haus zahlt alles wie früher.</summary>
    private string Bezahlt(double reparatur, double stadt, string waehrung) =>
        !_w.Kasse.IstAktiv ? ""
        : stadt >= reparatur ? " (zahlt die Stadtkasse)"
        : stadt > 0 ? $" (die Stadtkasse zahlt {Zahlenformat.Ganz(stadt)} {waehrung}, mehr hat sie nicht)"
        : " (die Stadtkasse ist leer – das Haus zahlt)";

    /// <summary>Die Daten des Stadtbaus: über das Ziel der Karte (Katalogkennung des Bausteins).</summary>
    private StadtbauDaten? FindeStadtbau(string kennung, Stadtbauart art)
    {
        var g = _w.Karte?.Gebaeude.FirstOrDefault(x => x.Kennung == kennung);
        return g?.Katalog is { } kat && Daten!.Stadtbau.TryGetValue(kat, out var bau) && bau.Art == art ? bau : null;
    }

    /// <summary>
    /// Dom bzw. Rathaus brennt (Nutzer 22.11.2026, B1/C1/D1): Die Stadtkasse zahlt die Reparatur, soweit ihr Stand reicht (nicht unter 0, der Rest
    /// entfällt). Bis zur Instandsetzung (<see cref="BlitzDaten.InstandMinuten"/> nach dem Feuer) fällt die Dommesse aus bzw. – steht das Rathaus
    /// am Jahresende noch nicht wieder – fallen die Anträge der Ratssitzung aus.
    /// </summary>
    private string StadtbauWirken(Blitzeinschlag e, Stadtbauart art, StadtbauDaten bau)
    {
        var d = Daten!;
        var waehrung = _w.Daten.Allgemein.Waehrung;
        InstandSetzen(art == Stadtbauart.Dom ? DomSchluessel : RathausSchluessel, e.BrandEnde + d.InstandMinuten);
        var reparatur = Math.Round(Anteil(bau.Reparatur, e.Schwere));
        var kasse = _w.Kasse;
        var gezahlt = StadtkasseZahlt(reparatur);
        Brandschaden?.Invoke(e, gezahlt);
        var folge = art == Stadtbauart.Dom
            ? (d.OhneMesse ? " Bis er instand gesetzt ist, fällt die Messe im Dom aus." : "")
            : " Steht es zur Ratssitzung nicht wieder, tagt der Rat im Ausweichquartier, und die Anträge entfallen.";
        var zahlung = !kasse.IstAktiv || reparatur <= 0 ? ""
            : gezahlt >= reparatur ? $" Die Stadtkasse zahlt die Reparatur ({Zahlenformat.Ganz(gezahlt)} {waehrung})."
            : $" Die Reparatur kostet {Zahlenformat.Ganz(reparatur)} {waehrung}; die Stadtkasse hat nur {Zahlenformat.Ganz(gezahlt)} {waehrung}.";
        return folge + zahlung;
    }

    // ── Instandsetzung (Messe, Ratssitzung) ─────────────────────────────────

    private const string DomSchluessel = "dom";
    private const string RathausSchluessel = "rathaus";
    /// <summary>Ein Betrieb heißt seit dem Ausbau anders: Die Einträge nach Namen ziehen mit.</summary>
    internal void BetriebUmbenannt(string alt, string neu)
    {
        Stadtwirtschaft.Umschluesseln(_instandBis, KircheSchluessel(alt), KircheSchluessel(neu));
    }

    private static string KircheSchluessel(Betrieb b) => KircheSchluessel(b.Name);

    private static string KircheSchluessel(string name) => "kirche:" + name;

    /// <summary>Bis zu welcher Minute (Spielminuten seit Beginn) Dom, Rathaus bzw. eine Kirche instand gesetzt wird – Schlüssel siehe oben.</summary>
    private readonly Dictionary<string, long> _instandBis = new();

    private void InstandSetzen(string schluessel, long bis) =>
        _instandBis[schluessel] = Math.Max(_instandBis.GetValueOrDefault(schluessel), bis);

    private bool InInstandsetzung(string schluessel) =>
        _instandBis.TryGetValue(schluessel, out var bis) && _w.Uhr.VergangeneMinuten < bis;

    /// <summary>Hält diese Kirche (Betrieb) gerade keine Messe? Solange sie nach einem Feuer brennt und still steht (nur mit <see cref="BlitzDaten.OhneMesse"/>).</summary>
    public bool KircheOhneMesse(Betrieb b) =>
        IstAktiv && Daten!.OhneMesse && InInstandsetzung(KircheSchluessel(b)) && (b.SabotageMinuten > 0 || Brandherd(b));

    private bool Brandherd(Betrieb b)
    {
        var jetzt = _w.Uhr.VergangeneMinuten;
        return Einschlaege.Any(e => e.Ziel.Betrieb == b && e.BrenntUm(jetzt));
    }

    /// <summary>Fällt die Messe im Dom aus? Bis zur Instandsetzung nach einem Feuer (nur mit <see cref="BlitzDaten.OhneMesse"/>).</summary>
    public bool DomOhneMesse => IstAktiv && Daten!.OhneMesse && InInstandsetzung(DomSchluessel);

    /// <summary>Wird das Rathaus nach einem Feuer noch instand gesetzt? Dann entfallen die Anträge der Ratssitzung.</summary>
    public bool RathausAbgebrannt => IstAktiv && InInstandsetzung(RathausSchluessel);

    /// <summary>
    /// Von jeder Ware im Lager verbrennt dieser Anteil (ganze Stück, abgerundet), in fester Reihenfolge (Warenname, ordinal). Gibt die
    /// verbrannten Waren zurück, <paramref name="wert"/> ist ihr Marktwert (für den Wert des Löschfasses).
    /// </summary>
    private List<(string Ware, int Stueck)> LagerVerbrennen(Betrieb b, double anteil, out double wert)
    {
        var liste = new List<(string, int)>();
        wert = 0;
        if (anteil <= 0) return liste;
        foreach (var ware in b.Lager.Keys.Order(StringComparer.Ordinal).ToList())
        {
            var stueck = (int)Math.Floor(b.ImLager(ware) * Math.Min(1, anteil));
            if (stueck <= 0) continue;
            stueck = b.Auslagern(ware, stueck);
            liste.Add((ware, stueck));
            if (_w.Markt.Staende.FirstOrDefault(m => m.Ware == ware) is { } stand) wert += stueck * stand.Preis;
        }
        return liste;
    }

    private static string Gross(string text) => text.Length == 0 ? text : char.ToUpperInvariant(text[0]) + text[1..];

    /// <summary>
    /// Nach dem Laden (oder beim ersten Blick): die Einschläge des laufenden Jahres bis vor <paramref name="bis"/> aus dem Wetterplan nachrechnen,
    /// ohne Schaden (der steht im Spielstand). Zum Jahreswechsel fallen die alten weg.
    /// </summary>
    private void Nachrechnen(long bis)
    {
        var jahresbeginn = bis / Spielzeit.MinutenProTag * Spielzeit.MinutenProTag;
        if (_einschlaege.Count > 0 && _einschlaege[0].Minute < jahresbeginn)
            _einschlaege.RemoveAll(e => e.Minute < jahresbeginn && e.BrandEnde < bis && (e.Kette is null || e.BrandEnde + e.Kette.Daten.AbbauMinuten <= bis));
        if (_bekanntBis >= 0 || !IstAktiv) return;
        _bekanntBis = bis;
        // auch das Vorjahr: ein Feuer vom späten Abend brennt über den Jahreswechsel (23 → 4 Uhr) hinaus (Befund der Prüfung, gut ein Viertel der Einschläge)
        var jahr = (int)(bis / Spielzeit.MinutenProTag);
        if (jahr > 0)
            foreach (var minute in Gewitterminuten(jahr - 1))
                if (Wurf(minute, out var ziel, out var dauer, out var zufall) && minute + Brenndauer(ziel, dauer) >= bis)
                    Einschlagen(ziel, minute, dauer, zufall, wirken: false, nachrechnenBis: bis);
        foreach (var minute in Gewitterminuten(jahr))
            if (minute < bis && Wurf(minute, out var ziel, out var dauer, out var zufall))
                Einschlagen(ziel, minute, dauer, zufall, wirken: false, nachrechnenBis: bis);
    }

    // ── Spielstand ──────────────────────────────────────────────────────────

    internal BlitzStand Sichern(Func<Konto, int> nummer)
    {
        BlitzeinschlagStand Stand(Blitzeinschlag e) => new()
        {
            Minute = e.Minute, BrandEnde = e.BrandEnde, Kennung = e.Ziel.Kennung, Name = e.Ziel.Name, X = e.Ziel.X, Z = e.Ziel.Z,
            Hoehe = e.Ziel.Hoehe, Boden = e.Ziel.Boden, Betrieb = Aufgegeben(e.Ziel) ? null : e.Ziel.Betrieb?.Name,
            Bewohner = e.Ziel.Bewohner is { } k ? nummer(k) : null, Schwere = e.Schwere, Ursache = e.Ursache, Von = e.Von, Stadtbau = e.Ziel.Stadtbau,
            Kette = e.Kette?.Sichern(),
        };
        var jetzt = _w.Uhr.VergangeneMinuten;
        var instand = _instandBis.Where(x => x.Value > jetzt).OrderBy(x => x.Key, StringComparer.Ordinal).ToDictionary(x => x.Key, x => x.Value);
        return new BlitzStand
        {
            Einschlaege = Einschlaege.Select(Stand).ToList(), Spruenge = _anstehend.Where(j => !Aufgegeben(j.Ziel)).Select(Stand).ToList(), // auf Verkauftes springt nichts mehr
            Instand = instand.Count > 0 ? instand : null,
            Abrissbraende = _abrissbraende.Any(a => a.Ende > jetzt)
                ? _abrissbraende.Where(a => a.Ende > jetzt).Select(a => new AbrissbrandStand(a.Ende, a.Flaeche.Ax, a.Flaeche.Az, a.Flaeche.Rx, a.Flaeche.Rz,
                    a.Flaeche.Tx, a.Flaeche.Tz, a.Flaeche.Breite, a.Flaeche.Tiefe)).ToList()
                : null,
        };
    }

    /// <summary>
    /// Nach dem Laden (nach Konten und Betrieben): die gespeicherten Einschläge übernehmen. Ohne Feld: Daten 68 oder neuer (Spielstände aus der
    /// Zeit von PR #288) rechnen wie bisher aus dem Wetterplan nach; ältere beginnen ohne Einschläge (keine Feuer, wo nie ein Blitz einschlug).
    /// </summary>
    internal void Wiederherstellen(BlitzStand? s, IReadOnlyList<Konto> konten)
    {
        _einschlaege.Clear();
        _anstehend.Clear();
        _instandBis.Clear();
        _abrissbraende.Clear();
        if (s is null)
        {
            if (_w.Daten.Version < 68) _bekanntBis = _w.Uhr.VergangeneMinuten;
            return;
        }
        Blitzeinschlag Einschlag(BlitzeinschlagStand x)
        {
            var betrieb = x.Betrieb is { } name ? _w.Betriebe.FirstOrDefault(b => b.Name == name) : null;
            var bewohner = x.Bewohner is int i && i >= 0 && i < konten.Count ? konten[i] : null;
            return new Blitzeinschlag(x.Minute, x.BrandEnde, new Blitzziel(x.Kennung, x.Name, x.X, x.Z, x.Hoehe, x.Boden, betrieb, bewohner) { Stadtbau = x.Stadtbau })
            {
                Schwere = x.Schwere, Ursache = x.Ursache, Von = x.Von,
                Kette = x.Kette is { } plan && Daten?.Eimerkette is { } daten ? Loeschplan.Laden(plan, daten) : null,
            };
        }
        _einschlaege.AddRange(s.Einschlaege.Select(Einschlag));
        _anstehend.AddRange(s.Spruenge.Select(Einschlag));
        if (s.Instand is { } instand)
            foreach (var (schluessel, bis) in instand) _instandBis[schluessel] = bis;
        if (s.Abrissbraende is { } abrisse)
            _abrissbraende.AddRange(abrisse.Select(a => (new Rechteck(a.Ax, a.Az, a.Rx, a.Rz, a.Tx, a.Tz, a.Breite, a.Tiefe), a.Ende)));
        _bekanntBis = _w.Uhr.VergangeneMinuten;
    }
}
