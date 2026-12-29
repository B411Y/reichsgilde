using System.Text.Json.Nodes;
using Reichsgilde.Core.Bauen;

namespace Reichsgilde.Core.Kartenwerkstatt;

// ═════════════════════════════════════════════════════════════════════════════
//  Das Gelände im Kartenentwurf (Kartenwerkstatt, Schritt 5b)
//
//  Das Höhenraster (Hoehenraster, Feld „hoehen“) ändern nur die Pinsel (Gelaendepinsel) und die Rampe – jeder Strich ist ein Schritt mit
//  Rückgängig, und der Schritt merkt sich nur die Kacheln (128 × 128 m), die der Strich berührt hat. Beim Ziehen ändert sich das Raster
//  sofort (die Darstellung zeichnet mit); erst „Beenden“ legt den Schritt in die Geschichte. Jede Änderung wird als Kartenteil „Gelände“
//  mit ihrem Rechteck gemeldet, damit die Darstellung nur dort neu zeichnet.
//  Größe und Rand der Karte ändern das Raster nicht: Es ist am Boden verankert. Geschrieben werden nur Kacheln mit Punkten in der Karte.
// ═════════════════════════════════════════════════════════════════════════════

/// <summary>Das Gelände als Teil der Karte – nur für die Meldung <see cref="Kartenaenderung"/> (das Rechteck steht in ihrem Bereich).</summary>
public sealed class EntwurfGelaende : EntwurfTeil
{
    public override Kartenteil Teil => Kartenteil.Gelaende;
    public override string Bezeichnung => "Gelände";

    private static InvalidOperationException Kacheln() => new("Das Gelände ändert sich kachelweise (Kartenentwurf.Gelaende.cs), nicht als Teil.");
    internal override EntwurfTeil KopieTeil() => throw Kacheln();
    internal override void UebernimmTeil(EntwurfTeil werte) => throw Kacheln();
    internal override bool GleicheWerte(EntwurfTeil anderer) => ReferenceEquals(this, anderer);
    internal override JsonObject AlsJson() => throw Kacheln();
}

/// <summary>
/// Kacheln des Höhenrasters vorher und nachher – ein Pinselstrich oder eine Rampe als Schritt. Die Kacheln liegen gepackt im Speicher (wie in
/// der Datei, meist ein Achtel der 8 KB): 200 Schritte mit großen Pinseln sollen nicht Hunderte Megabyte halten.
/// </summary>
internal sealed class GelaendeAendern : IKartenbefehl
{
    private readonly string _beschreibung;
    private readonly List<((int I, int J) Kachel, string? Vorher, string? Nachher)> _kacheln;
    private readonly Kartenrechteck _bereich;

    public GelaendeAendern(string beschreibung, IEnumerable<((int I, int J) Kachel, short[]? Vorher, short[]? Nachher)> kacheln, Kartenrechteck bereich)
    {
        (_beschreibung, _bereich) = (beschreibung, bereich);
        _kacheln = kacheln.Select(k => (k.Kachel, Packen(k.Vorher), Packen(k.Nachher))).ToList();
    }

    public string Beschreibung => _beschreibung;
    public void Ausfuehren(Kartenentwurf entwurf) => entwurf.KachelnSetzen(_kacheln.Select(k => (k.Kachel, Entpacken(k.Nachher))), _bereich);
    public void Zuruecknehmen(Kartenentwurf entwurf) => entwurf.KachelnSetzen(_kacheln.Select(k => (k.Kachel, Entpacken(k.Vorher))), _bereich);

    private static string? Packen(short[]? w) => w is null ? null : Hoehenraster.Packen(w);
    private static short[]? Entpacken(string? text) => text is null ? null : Hoehenraster.Entpacken(text);
}

public sealed partial class Kartenentwurf
{
    /// <summary>
    /// Das wirksame Höhenraster: ohne Stücke mit eigenem Hang das gespeicherte (Feld <c>hoehen</c>), sonst die Grundhöhe mit der Hang-Schicht
    /// (P4a, <see cref="Grundhoehen"/>, Kartenentwurf.Felsschicht.cs). Nur lesen – ändern über die Pinsel.
    /// </summary>
    public Hoehenraster Hoehen => _hoehen;

    /// <summary>
    /// Das Gelände, wie die Darstellung es zeichnet: Höhe des Bodens mit dem Bett der Wege und Mauern, Profile, Fundamente, Hangneigung
    /// (<see cref="Bauen.Gelaendeform"/>). Folgt jeder Änderung von selbst.
    /// </summary>
    public Gelaendeform Gelaendeform => _gelaende;

    /// <summary>Der Teil, mit dem Änderungen am Gelände gemeldet werden.</summary>
    public EntwurfGelaende GelaendeTeil => _gelaendeTeil;

    /// <summary>Wege (Verlauf, Breite) und Mauern (Linie, 4 m), unter denen das Gelände eingeebnet wird.</summary>
    private IReadOnlyList<Bettlinie> Bettlinien() =>
        _wege.Where(w => w.Punkte.Count >= 2).Select(w => new Bettlinie(w.Verlauf, w.BreiteWirksam))
            .Concat(_mauern.Where(m => m.Ecken.Count >= 2).Select(m => new Bettlinie(m.Ecken, Gelaendeform.Mauerbett, m.Geschlossen))).ToList();

    /// <summary>Die Grundflächen, unter denen das Gelände eingeebnet wird, wenn es flach genug ist (<see cref="Gelaendeform.WirdEingeebnet"/>).</summary>
    private IReadOnlyList<IReadOnlyList<Kartenort>> Bauflaechen() =>
        _gebaeude.Where(g => Gelaendeform.WirdEingeebnet(g.Baustein)).Select(g => g.Ecken()).Where(e => e.Count >= 3).ToList();

    /// <summary>Die Kaimauern der Häfen (Gebäude am Ufer): Vor ihnen hebt das Gelände ein Hafenbecken aus (<see cref="Wasserform"/>).</summary>
    private IReadOnlyList<Kaimauer> Kaimauern() =>
        _gebaeude.Where(g => g.Baustein?.AmUfer == true && g.Groesse is not null)
            .Select(g => Kaimauer.Von(g.Name, g.X, g.Z, g.Drehung, g.Groesse!.Value.Breite, g.Groesse.Value.Tiefe)).ToList();

    // ── Pinsel ───────────────────────────────────────────────────────────────

    private Gelaendestrich? _strich;

    /// <summary>Läuft gerade ein Pinselstrich (zwischen <see cref="GelaendeStrichBeginnen"/> und <see cref="GelaendeStrichBeenden"/>)?</summary>
    public bool StrichLaeuft => _strich is not null;

    /// <summary>
    /// Läuft irgendein Pinselstrich (Gelände, Boden oder Fels)? Die Darstellung schiebt dann auf, was erst nach dem Strich gebraucht wird (die volle
    /// Prüfung <see cref="Befunde"/>, die Fehlerliste, Gras und Natur) – die Karte ändert sich davon nicht.
    /// </summary>
    public bool PinselstrichLaeuft => _strich is not null || BodenStrichLaeuft || FelsStrichLaeuft;

    /// <summary>Beendet jeden laufenden Strich (Gelände, Boden, Fels) als Schritt – vor Rückgängig, Wiederholen und Speichern (<see cref="Kartengeschichte"/>).</summary>
    internal void StricheBeenden()
    {
        GelaendeStrichBeenden();
        BodenStrichBeenden();
        FelsStrichBeenden();
    }

    /// <summary>Beginnt einen Pinselstrich (ein laufender wird vorher beendet). Danach <see cref="GelaendeStrichWeiter"/> je Mausbewegung.</summary>
    public void GelaendeStrichBeginnen(Pinsel pinsel)
    {
        GelaendeStrichBeenden();
        _strich = Gelaendepinsel.Beginnen(Grundraster, pinsel, Kartengrenzen.Aussen, _boden); // P4a: die Werkzeuge formen die Grundhöhe
    }

    /// <summary>
    /// Führt den Strich bis zu diesem Punkt weiter (der erste Punkt setzt den ersten Tupfer). Das Raster ändert sich sofort; gemeldet wird
    /// das geänderte Rechteck (Kartenteil Gelände). Gibt es zurück – null: nichts geändert.
    /// </summary>
    /// <exception cref="InvalidOperationException">Ohne <see cref="GelaendeStrichBeginnen"/>.</exception>
    public Kartenrechteck? GelaendeStrichWeiter(Kartenort p)
    {
        var strich = _strich ?? throw new InvalidOperationException("Es läuft kein Pinselstrich (erst GelaendeStrichBeginnen).");
        var bereich = strich.Weiter(p);
        if (bereich is { } b)
        {
            GrundGeaendert(b);
            MeldungenAusloesen();
        }
        return bereich;
    }

    /// <summary>Beendet den Strich: Er wird ein Schritt in der Geschichte (Rückgängig nimmt den ganzen Strich zurück). False: es lief keiner oder er änderte nichts.</summary>
    public bool GelaendeStrichBeenden()
    {
        if (_strich is not { } strich) return false;
        _strich = null;
        return Eintragen(PinselText(strich.Pinsel), strich.Aenderung);
    }

    /// <summary>Ein ganzer Strich in einem Aufruf (Kartenskript, Tests): Beginnen, alle Punkte, Beenden – ein Schritt.</summary>
    public bool GelaendePinseln(Pinsel pinsel, IReadOnlyList<Kartenort> strich)
    {
        GelaendeStrichBeginnen(pinsel);
        foreach (var p in strich) GelaendeStrichWeiter(p);
        return GelaendeStrichBeenden();
    }

    /// <summary>
    /// Eine Rampe von <paramref name="von"/> nach <paramref name="nach"/>: ein Band von <paramref name="breite"/> Metern mit gleichmäßigem
    /// Gefälle von der Höhe unter dem ersten zur Höhe unter dem zweiten Punkt, die Seiten laufen über <paramref name="kante"/> Meter weich
    /// ins Gelände aus. Ein Schritt; false, wenn sich nichts ändert.
    /// </summary>
    public bool Rampe(Kartenort von, Kartenort nach, double breite, double kante = 4)
    {
        GelaendeStrichBeenden();
        return Eintragen("Rampe angelegt", Gelaendepinsel.Rampe(Grundraster, von, nach, breite, kante, Kartengrenzen.Aussen));
    }

    /// <summary>
    /// Liest eine Höhenkarte ein (<see cref="Hoehenkarte"/>, Terrain3D-Übernahme Etappe 2): Rasterpunkte in der Karte unter dem Bild bekommen
    /// ihre Höhe, alle anderen bleiben. Ein Schritt mit Rückgängig („Höhenkarte eingelesen“), wenn sich etwas ändert; der Bericht nennt, was
    /// abgedeckt, geändert und abgeschnitten wurde.
    /// </summary>
    /// <exception cref="ArgumentException">Wenn die Lage nicht stimmt oder die Zahl der Werte nicht zu ihr passt.</exception>
    public Hoehenkartenbericht HoehenkarteEinlesen(ushort[] werte, Hoehenkartenlage lage)
    {
        GelaendeStrichBeenden();
        var bericht = Hoehenkarte.Einlesen(Grundraster, werte, lage, Kartengrenzen.Aussen, out var aenderung);
        Eintragen("Höhenkarte eingelesen", aenderung);
        return bericht;
    }

    /// <summary>
    /// Das Raster der ganzen Karte (Spielfeld und Rand) als Höhenkarte, ein Pixel je Rasterpunkt (2 m); ohne Angabe von unten/oben (cm) die
    /// tiefste und höchste Höhe. <c>Begrenzt</c> zählt Punkte außerhalb von unten … oben.
    /// </summary>
    public (ushort[] Werte, Hoehenkartenlage Lage, int Begrenzt) HoehenkarteAusgeben(int? untenCm = null, int? obenCm = null) =>
        Hoehenkarte.Ausgeben(Grundraster, Kartengrenzen.Aussen, untenCm, obenCm); // P4a: die Grundhöhe (wieder eingelesen, gäbe es sonst den Hang doppelt)

    /// <summary>Eine Kachel, in der überall 0 steht (zum Vergleichen; nicht ändern).</summary>
    private static readonly short[] LeereKachel = new short[Hoehenraster.Kachel * Hoehenraster.Kachel];

    private static string PinselText(Pinsel p) => p.Art switch
    {
        Pinselart.Heben => p.NurAusgleich ? "Mulden gehoben" : "Gelände gehoben",
        Pinselart.Senken => p.NurAusgleich ? "Spitzen gekappt" : "Gelände gesenkt",
        Pinselart.Glaetten => "Gelände geglättet",
        Pinselart.Ebnen => p.Zielhoehe is { } z ? $"Gelände auf {Kartenschreiber.Zahl(z).Replace('.', ',')} m geebnet" : "Gelände geebnet",
        Pinselart.Terrassen => "Terrassen angelegt",
        _ => "Gelände aufgeraut",
    };

    /// <summary>Legt die Änderung als Schritt in die Geschichte (Kacheln, die gleich blieben, fallen weg).</summary>
    private bool Eintragen(string beschreibung, Gelaendeaenderung aenderung)
    {
        var kacheln = aenderung.Kacheln().Where(k => !Gleich(k.Vorher, k.Nachher)).ToList();
        if (kacheln.Count == 0 || aenderung.Bereich is not { } bereich) return false;
        Geschichte.Ausfuehren(new GelaendeAendern(beschreibung, kacheln, bereich));
        return true;

        static bool Gleich(short[]? a, short[]? b) => (a ?? LeereKachel).AsSpan().SequenceEqual(b ?? LeereKachel);
    }

    /// <summary>Setzt Kacheln des Rasters (für den Befehl) und meldet das Rechteck.</summary>
    internal void KachelnSetzen(IEnumerable<((int I, int J) Kachel, short[]? Werte)> kacheln, Kartenrechteck bereich)
    {
        foreach (var (k, w) in kacheln) Grundraster.KachelSetzen(k, w);
        GrundGeaendert(bereich);
    }

    private void GelaendeGeaendert(Kartenrechteck bereich)
    {
        _gelaende.Veraltet(bereich);
        Vormerken(new Kartenaenderung(Aenderungsart.Geaendert, _gelaendeTeil, bereich));
    }

    // ── Abfragen für die Darstellung ─────────────────────────────────────────

    /// <summary>Das Fundament eines Gebäudes (ganze Grundfläche mit Vorplatz): Höhe des Bodens im Haus und Tiefe des Sockels; ein Marktplatz hat nie einen Sockel.</summary>
    public Fundament Fundament(EntwurfGebaeude g) => Stadtkarte.IstMarkt(g.Katalog) ? _gelaende.Platzboden(g.Ecken()) : _gelaende.Fundament(g.Ecken());

    /// <summary>
    /// Der Entwurf von jetzt als kleine Karte nur aus Marktplätzen und Wegen – mehr braucht der Boden der Plätze nicht (<see cref="Marktmitte"/>).
    /// Passen die Straßen nicht mehr zum versetzten Platz, bleiben sie weg: Seine Mitte folgt dann allein aus seinen eigenen Anschlüssen.
    /// null, solange der Entwurf sich so nicht lesen lässt.
    /// </summary>
    public Stadtkarte? Marktkarte()
    {
        var knoten = ZuJsonKnoten();
        foreach (var teil in new[] { "hoehen", "boden", "natur", "bauzonen", "restflaechen", "mauern", "wasser", "uebergaenge", "start", "vorkommen", "fiktion", "felsen" }) knoten.Remove(teil);
        if (knoten["gebaeude"] is JsonArray alle)
            for (var i = alle.Count - 1; i >= 0; i--)
                if (!Stadtkarte.IstMarkt((string?)alle[i]?["katalog"] ?? "")) alle.RemoveAt(i);
        foreach (var mitWegen in new[] { true, false })
        {
            if (!mitWegen) knoten["wege"] = new JsonArray();
            try
            {
                var karte = Stadtkarte.AusJson(knoten.ToJsonString(), Katalog);
                Marktmitte.Fuer(karte); // rechnet die Fahrbahn; gemerkt, das Bild fragt gleich danach
                return karte;
            }
            catch (KartenFehler) { }
        }
        return null;
    }

    /// <summary>Das Höhenprofil eines Weges an den Punkten seines Verlaufs (<see cref="EntwurfWeg.Verlauf"/>).</summary>
    public double[] Profil(EntwurfWeg w) => _gelaende.Profil(w.Verlauf);

    /// <summary>Das Längsprofil eines Weges höchstens alle 1 m (<see cref="Gelaendeform.Profillinie"/>) – darauf liegt das Wegband.</summary>
    public IReadOnlyList<(Kartenort Ort, double Hoehe)> Profillinie(EntwurfWeg w) => _gelaende.Profillinie(w.Verlauf);

    /// <summary>Das Höhenprofil einer Mauer an ihren Ecken (ein Ring ohne den ersten Punkt am Schluss).</summary>
    public double[] Profil(EntwurfMauer m) => _gelaende.Profil(m.Ecken, m.Geschlossen);
}
