using Reichsgilde.Core.Kartenwerkstatt;

namespace Reichsgilde.Core.Bauen;

// ═════════════════════════════════════════════════════════════════════════════
//  Wege der Karren auf Karten mit Ringfahrbahn (Marktring)
//
//  Außerhalb des Platzes gilt das Netz der Wege wie überall (Karrennetz). Über den neuen Platz führt dort keine Linie: Eine Straße endet für die Karren an der
//  Platzkante. Diese Klasse setzt die Fahrten zusammen:
//    • Handkarren: Straße bis zur Kante, Stellplatz an dieser Straße, zurück auf derselben Straße – nie über den Platz.
//    • Pferdekarren und große Wagen: je Halt die billigste Einfahrt und die billigste Ausfahrt über alle Straßen, und als Durchfahrt von Straße zu Straße.
//  In der engen Straße zählen die Meter der gerechneten Bahn statt der Straßenmitte: Die Stücke der Straße werden darauf gestreckt. So gilt der mittlere Faktor
//  von Belag, Schlamm und Steigung ohne Sonderfall in der Fahrzeit. Der Ring gehört zu keinem Weg der Karte (Faktor 1).
//
//  Hin und zurück sind hier verschiedene Fahrten. Alles hängt nur an der Karte, nicht an Zeit oder Belag, und wird nie gespeichert.
// ═════════════════════════════════════════════════════════════════════════════

/// <summary>Ein Stück einer Fahrt in einer engen Straße am neuen Platz (für die Zeitfenster der Marktbuchungen).</summary>
/// <param name="Anschluss">Welche Straße (Nummer des Anschlusses).</param>
/// <param name="Hinein">Fährt er zum Platz hin?</param>
/// <param name="StelleAussen">Meter vor der Platzkante, an denen er hereinkommt bzw. sie verlässt (das äußere Ende).</param>
/// <param name="StelleInnen">Das innere Ende: 0 an der Platzkante, der Rangierbereich am Stellplatz, sonst die Stelle, bis zu der er fährt.</param>
/// <param name="VonAussen">Fährt er über das äußere Ende der engen Straße (sonst kommt er mittendrin dazu oder verlässt sie dort)?</param>
/// <param name="VonStueck">Erstes Stück der Fahrt in der engen Straße.</param>
/// <param name="BisStueck">Das Stück nach dem letzten.</param>
/// <param name="Meter">Meter der Bahn zwischen den beiden Enden (am Stellplatz bis zum Halt).</param>
/// <param name="ImRangierbereich">Davon im Rangierbereich (0: er kommt nicht hinein).</param>
/// <param name="AnkerPunkt">Punkt der Fahrt, an dem der Zugpunkt am inneren Ende ist.</param>
/// <param name="AmHof">Beginnt oder endet dieses Stück an einem Hof an der engen Straße?</param>
public sealed record Strassenteil(int Anschluss, bool Hinein, double StelleAussen, double StelleInnen, bool VonAussen, int VonStueck, int BisStueck,
    double Meter, double ImRangierbereich, int AnkerPunkt, bool AmHof)
{
    /// <summary>Führt er zum oder vom Stellplatz (nur Handkarren)?</summary>
    public bool AmStellplatz { get; init; }

    /// <summary>Führt er über die Platzkante (Pferdewagen auf dem Weg in den Ring oder aus ihm)?</summary>
    public bool AmRing { get; init; }
}

/// <summary>Ein Stück der Fahrt auf fertigen Punkten (enge Straße vor dem Halt, Ring): Stücke [<paramref name="VonStueck"/>, <paramref name="BisStueck"/>) und die Meter auf der Bahn.</summary>
public sealed record Bahnteil(int VonStueck, int BisStueck, Ringbahn Bahn, double VonMeter, double BisMeter);

/// <summary>Eine Fahrt in einer Richtung: Stück i führt von <see cref="Punkte"/>[i] nach <see cref="Punkte"/>[i + 1].</summary>
public sealed record Platzfahrt(IReadOnlyList<Fahrtstueck> Stuecke, IReadOnlyList<Kartenort> Punkte)
{
    /// <summary>Anschluss, über den er auf den Platz bzw. zum Stellplatz kommt (−1: keiner).</summary>
    public int Von { get; init; } = -1;

    /// <summary>0 bis 3 lange Halte, ab 4 der Stellplatz je Anschluss (−1: die Fahrt beginnt und endet nicht am neuen Platz).</summary>
    public int Halt { get; init; } = -1;

    /// <summary>Anschluss, über den er den Platz bzw. den Stellplatz verlässt (−1: keiner).</summary>
    public int Nach { get; init; } = -1;

    public IReadOnlyList<Strassenteil> Teile { get; init; } = Array.Empty<Strassenteil>();
    public IReadOnlyList<Bahnteil> Bahnen { get; init; } = Array.Empty<Bahnteil>();

    /// <summary>Die Bewegung im Ring (null: Handkarren und Fahrten ohne den Ring).</summary>
    public Ringbewegung? Ring { get; init; }

    /// <summary>Punkt der Fahrt, an dem er die Platzkante erreicht (nur mit <see cref="Ring"/>; am Halt beginnende Fahrten: 0).</summary>
    public int KantePunkt { get; init; }

    /// <summary>Kosten für die Wahl des Weges (<see cref="Karrennetz.Kosten"/>).</summary>
    public double Kosten { get; } = Karrennetz.Kosten(Stuecke);

    /// <summary>Muss diese Fahrt gebucht werden (Halt, Durchfahrt oder ein Stück enge Straße)?</summary>
    public bool Buchen => Halt >= 0 || Teile.Count > 0;
}

/// <summary>Hin und zurück zu einem Halt oder Handelsort. <paramref name="Halt"/> −1: kein Halt am neuen Platz.</summary>
public sealed record Handelsweg(Kartengebaeude Ziel, int Halt, Platzfahrt Hin, Platzfahrt Zurueck)
{
    public double Kosten => Hin.Kosten + Zurueck.Kosten;
}

/// <summary>Wo eine Fahrt beginnt oder endet: an einem Hof, an einem Handelsort (alter Markt, Hafen) oder an einem Halt des neuen Platzes.</summary>
public readonly record struct Fahrort
{
    public Kartenort Anker { get; private init; }
    public Kartenort Hof { get; private init; }

    /// <summary>Der Handelsort (null: ein Hof oder ein Halt am neuen Platz).</summary>
    public Kartengebaeude? Ort { get; private init; }

    /// <summary>Wo der Karren am Handelsort steht (null: dort, wo die Fahrt den Platz erreicht).</summary>
    public Kartenort? Steht { get; private init; }

    /// <summary>Halt am neuen Platz + 1 (0: keiner).</summary>
    private int HaltPlusEins { get; init; }
    public int Halt => HaltPlusEins - 1;

    public static Fahrort VomHof((Kartenort Anker, Kartenort Hof) start) => new() { Anker = start.Anker, Hof = start.Hof };
    public static Fahrort Handelsort(Kartengebaeude ort, Kartenort? steht = null) => new() { Ort = ort, Steht = steht };
    public static Fahrort AmHalt(int halt) => new() { HaltPlusEins = halt + 1 };
}

/// <summary>Setzt die Fahrten auf einer Karte mit Ringfahrbahn zusammen (siehe Kopf der Datei).</summary>
public sealed class Marktwege
{
    /// <summary>So nah an der Straßenmitte liegt ein Punkt einer Fahrt in der engen Straße.</summary>
    private const double AufDerStrasse = 0.6;

    private readonly Stadtkarte _karte;
    private readonly Karrennetz _netz;
    public Marktring Ring { get; }

    /// <summary>Die Märkte ohne den neuen Platz, in der Reihenfolge der Karte.</summary>
    public IReadOnlyList<Kartengebaeude> AndereMaerkte { get; }

    public Marktwege(Stadtkarte karte, Karrennetz netz, Marktring ring)
    {
        (_karte, _netz, Ring) = (karte, netz, ring);
        AndereMaerkte = karte.Marktplaetze.Where(m => m.Katalog != Stadtkarte.MarktringKatalog).ToList();
    }

    /// <summary>Die Wege einer Karte mit Ringfahrbahn, sonst null.</summary>
    public static Marktwege? Fuer(Stadtkarte? karte, Karrennetz? netz) =>
        karte is not null && netz is not null && Marktring.Fuer(karte) is { } ring ? new Marktwege(karte, netz, ring) : null;

    private static Kartenort Mitte(Kartengebaeude g) => new(g.Punkt[0], g.Punkt[1]);

    // ── Auswahl ─────────────────────────────────────────────────────────────

    /// <summary>Alle Halte am neuen Platz, die ein Karren dieser Art von diesem Hof aus erreicht, in der festen Reihenfolge der Halte.</summary>
    public IReadOnlyList<Handelsweg> Halte((Kartenort Anker, Kartenort Hof) start, Karrenklasse art)
    {
        var hof = Fahrort.VomHof(start);
        var liste = new List<Handelsweg>();
        var (von, bis) = art == Karrenklasse.Handkarren ? (Marktring.LangeHalte, Marktring.LangeHalte + Ring.Anschluesse.Count) : (0, Marktring.LangeHalte);
        for (var h = von; h < bis; h++)
            if (Fahrt(hof, Fahrort.AmHalt(h), art) is { } hin && Fahrt(Fahrort.AmHalt(h), hof, art) is { } zurueck)
                liste.Add(new Handelsweg(Ring.Platz, h, hin, zurueck));
        return liste;
    }

    /// <summary>Der Weg zu einem Handelsort außerhalb des neuen Platzes und zurück (null ohne Weg).</summary>
    public Handelsweg? Zu(Kartengebaeude ort, (Kartenort Anker, Kartenort Hof) start, Karrenklasse art)
    {
        var hof = Fahrort.VomHof(start);
        if (Fahrt(hof, Fahrort.Handelsort(ort), art) is not { } hin) return null;
        return Fahrt(Fahrort.Handelsort(ort, hin.Punkte[^1]), hof, art) is { } zurueck ? new Handelsweg(ort, -1, hin, zurueck) : null;
    }

    /// <summary>Der nächste andere Markt (kürzester Rundweg, bei Gleichstand der erste der Karte) – null ohne Weg.</summary>
    public Handelsweg? AndererMarkt((Kartenort Anker, Kartenort Hof) start, Karrenklasse art)
    {
        // Liegt der Hof näher am Pflaster eines alten Platzes als am nächsten Weg, fährt der Karren gerade dorthin (wie auf Karten ohne Ringfahrbahn).
        if (Karrenweg.UeberDasPflaster(start.Anker, start.Hof, AndereMaerkte, _netz.AbstandZumWeg(start.Hof), _karte.Gelaendeform) is var (gerade, nah))
        {
            var hin = new Platzfahrt(gerade.Stuecke, gerade.Punkte);
            return new Handelsweg(nah, -1, hin, Umgekehrt(hin));
        }
        return Bester(AndereMaerkte.Select(m => Zu(m, start, art)));
    }

    /// <summary>Welcher Markt: der mit dem kürzesten Rundweg samt Ring – null, wenn keiner erreichbar ist.</summary>
    public Handelsweg? Markt((Kartenort Anker, Kartenort Hof) start, Karrenklasse art)
    {
        var amPlatz = Bester(Halte(start, art));
        var anderer = AndererMarkt(start, art);
        if (amPlatz is null) return anderer;
        if (anderer is null) return amPlatz;
        // bei Gleichstand der erste der Karte
        var platzZuerst = _karte.Marktplaetze.TakeWhile(m => m.Katalog != Stadtkarte.MarktringKatalog).All(m => !ReferenceEquals(m, anderer.Ziel));
        return platzZuerst ? Bester(new[] { amPlatz, anderer }) : Bester(new[] { anderer, amPlatz });
    }

    /// <summary>Der nächste der Häfen (kürzester Rundweg).</summary>
    public Handelsweg? Hafen(IReadOnlyList<Kartengebaeude> haefen, (Kartenort Anker, Kartenort Hof) start, Karrenklasse art) =>
        Bester(haefen.Select(h => Zu(h, start, art)));

    private static Handelsweg? Bester(IEnumerable<Handelsweg?> wege)
    {
        Handelsweg? best = null;
        foreach (var w in wege)
            if (w is not null && (best is null || w.Kosten < best.Kosten - 1e-9)) best = w;
        return best;
    }

    /// <summary>
    /// Der Hinweg von einer Haustür zum nächsten Markt (für alle Häuser gleich ein Handkarren; nur der Hinweg zählt, dort fährt kein Karren). An der engen
    /// Straße gibt es keine eigene Bahn: der Zubringer, die Meter der Straße und das, was die Bahn von außen länger ist als die Straße.
    /// </summary>
    internal IReadOnlyList<Fahrtstueck> VonDerHaustuer(Kartenort tuer)
    {
        if (Karrenweg.UeberDasPflaster(tuer, tuer, AndereMaerkte, _netz.AbstandZumWeg(tuer), _karte.Gelaendeform) is var (gerade, _)) return gerade.Stuecke;
        (IReadOnlyList<Fahrtstueck> Stuecke, double Kosten) best = (Array.Empty<Fahrtstueck>(), double.MaxValue);
        void Pruefen(IReadOnlyList<Fahrtstueck>? stuecke)
        {
            if (stuecke is { Count: > 0 } && Karrennetz.Kosten(stuecke) is var kosten && kosten < best.Kosten - 1e-9) best = (stuecke, kosten);
        }
        foreach (var m in _karte.Marktplaetze)
        {
            if (m.Katalog == Stadtkarte.MarktringKatalog)
                for (var i = 0; i < Ring.Anschluesse.Count; i++)
                    Pruefen(ZurKante(Zubringer(_netz.FahrtVomZielGesucht(tuer, Ring.Kantenpunkt(i)), tuer, tuer), tuer, i, Karrenklasse.Handkarren, hinaus: false, haustuer: true)?.Stuecke);
            else
                Pruefen(Karrenweg.BisZumHalt(Zubringer(_netz.FahrtVomZielGesucht(tuer, Mitte(m)), tuer, tuer), Karrenweg.Halt(m)).Stuecke);
        }
        return best.Stuecke;
    }

    // ── Eine Fahrt ──────────────────────────────────────────────────────────

    /// <summary>Die billigste Fahrt von <paramref name="von"/> nach <paramref name="nach"/> (null: kein Weg).</summary>
    public Platzfahrt? Fahrt(Fahrort von, Fahrort nach, Karrenklasse art)
    {
        var hand = art == Karrenklasse.Handkarren;
        var n = Ring.Anschluesse.Count;
        Platzfahrt? best = null;
        void Pruefen(Platzfahrt? f)
        {
            if (f is not null && (best is null || f.Kosten < best.Kosten - 1e-9)) best = f;
        }
        // die übrigen engen Straßen erst an der gewählten Fahrt: An den Kosten ändern sie nichts
        Platzfahrt? Fertig() => best is null ? null : MitTeilstuecken(best, von, nach);
        if (nach.Halt >= 0)
        {
            if (von.Halt >= 0) return null;
            for (var i = 0; i < n; i++)
                if (!hand || i == nach.Halt - Marktring.LangeHalte) Pruefen(Hinein(von, i, nach.Halt, art));
            return Fertig();
        }
        if (von.Halt >= 0)
        {
            for (var j = 0; j < n; j++)
                if (!hand || j == von.Halt - Marktring.LangeHalte) Pruefen(Hinaus(von.Halt, j, nach, art));
            return Fertig();
        }
        Pruefen(Direkt(von, nach));
        if (hand) return Fertig(); // nie über den Platz
        for (var i = 0; i < n; i++)
            for (var j = 0; j < n; j++)
                if (i != j) Pruefen(Durch(von, i, j, nach, art));
        return Fertig();
    }

    /// <summary>Über das Netz, ohne den neuen Platz.</summary>
    private Platzfahrt? Direkt(Fahrort von, Fahrort nach)
    {
        Netzfahrt f;
        if (von.Ort is null && nach.Ort is { } ziel)
            f = Karrenweg.BisZumHalt(Zubringer(_netz.FahrtMitVerlauf(von.Hof, Mitte(ziel)), von.Anker, von.Hof), Karrenweg.Halt(ziel));
        else if (von.Ort is { } ab && nach.Ort is null)
        {
            // wie der Hinweg, nur rückwärts – steht der Karren woanders (er kam über den neuen Platz), ab dort
            f = Umgekehrt(Karrenweg.BisZumHalt(Zubringer(_netz.FahrtMitVerlauf(nach.Hof, Mitte(ab)), nach.Anker, nach.Hof), Karrenweg.Halt(ab)));
            if (von.Steht is { } steht && f.Punkte.Count > 0 && f.Punkte[0].Abstand(steht) > 0.01)
                f = MitHofAmEnde(_netz.FahrtMitVerlauf(steht, nach.Hof), nach);
        }
        else if (von.Ort is { } a && nach.Ort is { } b)
        {
            // am Markt ab bzw. bis zum Halt (die Mitte ist der Brunnen), am Hafen der Weg vor seiner Mitte – wie auf Karten ohne Ringfahrbahn
            Kartenort Stelle(Kartengebaeude ort, Kartenort? steht) => Stadtkarte.IstMarkt(ort.Katalog) ? steht ?? Mitte(ort) : Mitte(ort);
            f = _netz.FahrtMitVerlauf(Stelle(a, von.Steht), Stelle(b, nach.Steht));
        }
        else
            f = MitHofAmEnde(Zubringer(_netz.FahrtMitVerlauf(von.Hof, nach.Hof), von.Anker, von.Hof), nach);
        return f.Stuecke.Count == 0 ? null : new Platzfahrt(f.Stuecke, f.Punkte);
    }

    private Netzfahrt MitHofAmEnde(Netzfahrt f, Fahrort nach)
    {
        if (f.Stuecke.Count == 0) return f;
        var ende = Karrenweg.Gerade(new[] { f.Punkte[^1], nach.Hof, nach.Anker }, _karte.Gelaendeform);
        return new Netzfahrt(f.Stuecke.Concat(ende.Stuecke).ToList(), f.Punkte.Concat(ende.Punkte.Skip(1)).ToList());
    }

    private Netzfahrt Zubringer(Netzfahrt f, Kartenort anker, Kartenort hof) => Karrenweg.MitZubringer(f, anker, hof, _karte.Gelaendeform);

    /// <summary>Vom Ort bis zur Platzkante eines Anschlusses – in dieser Richtung gerechnet, auch für den Weg hinaus.</summary>
    private Kantenfahrt? BisZurKante(Fahrort ort, int anschluss, Karrenklasse art, bool hinaus)
    {
        // jeder der vier Halte und jede Durchfahrt fragt nach denselben Wegen
        lock (_kanten)
        {
            if (_kanten.TryGetValue((ort, anschluss, art, hinaus), out var k)) return k;
            if (_kanten.Count >= 64) _kanten.Clear();
            return _kanten[(ort, anschluss, art, hinaus)] = BisZurKanteRechnen(ort, anschluss, art, hinaus);
        }
    }

    private readonly Dictionary<(Fahrort, int, Karrenklasse, bool), Kantenfahrt?> _kanten = new();

    private Kantenfahrt? BisZurKanteRechnen(Fahrort ort, int anschluss, Karrenklasse art, bool hinaus)
    {
        var kante = Ring.Kantenpunkt(anschluss);
        if (ort.Ort is null) return ZurKante(Zubringer(_netz.FahrtMitVerlauf(ort.Hof, kante), ort.Anker, ort.Hof), ort.Hof, anschluss, art, hinaus, haustuer: false);
        var f = ort.Steht is { } steht ? _netz.FahrtMitVerlauf(steht, kante)
            : Umgekehrt(Karrenweg.BisZumHalt(_netz.FahrtMitVerlauf(kante, Mitte(ort.Ort)), Karrenweg.Halt(ort.Ort)));
        return ZurKante(f, null, anschluss, art, hinaus, haustuer: false);
    }

    /// <summary>Eine Fahrt bis zur Platzkante bzw. zum Stellplatz: Stücke, Punkte und ab welchem Stück sie auf der Bahn in der engen Straße fährt.</summary>
    private sealed record Kantenfahrt(IReadOnlyList<Fahrtstueck> Stuecke, IReadOnlyList<Kartenort> Punkte, int Ab, double Tiefe, bool VonAussen, double Meter,
        double ImRangierbereich, Ringbahn? Bahn, double BahnVon, double BahnBis, Kartenort? Hof);

    /// <summary>
    /// Ersetzt das letzte Stück einer Fahrt, das in der engen Straße liegt, durch die Bahn (die Stücke auf deren Meter gestreckt). Null, wenn die Fahrt nicht
    /// über diese Straße kommt oder ein Handkarren hier keine Bahn hat (Hof oder Seitenstraße ohne Eintrag).
    /// </summary>
    private Kantenfahrt? ZurKante(Netzfahrt f, Kartenort? hof, int anschluss, Karrenklasse art, bool hinaus, bool haustuer)
    {
        var p = f.Punkte;
        if (p.Count < 2) return null;
        var tiefe = Ring.Tiefe(anschluss);
        var achse = Ring.Strassenachse(anschluss);
        (double Tiefe, double Rechts) Ort(int i) => Ring.InStrasse(anschluss, p[i].X, p[i].Z);
        bool AufStrasse(int i) => Math.Abs(Ort(i).Rechts - achse) <= AufDerStrasse;
        if (!AufStrasse(p.Count - 1) || Math.Abs(Ort(p.Count - 1).Tiefe) > 0.5) return null;

        // rückwärts von der Kante, solange die Fahrt auf der Straßenmitte liegt
        var k = p.Count - 1;
        while (k > 0 && Ort(k).Tiefe < tiefe - 0.01 && AufStrasse(k - 1) && Ort(k - 1).Tiefe > Ort(k).Tiefe) k--;
        var stuecke = f.Stuecke.ToList();
        var punkte = p.ToList();
        var beginn = Ort(k).Tiefe;
        if (beginn > tiefe + 0.01)
        {
            // das Stück teilen, wo die enge Straße beginnt
            var t = (beginn - tiefe) / (beginn - Ort(k + 1).Tiefe);
            Teilen(stuecke, punkte, k, t);
            (k, beginn) = (k + 1, tiefe);
        }
        var vonAussen = beginn >= tiefe - 0.01;
        if (vonAussen) beginn = tiefe;
        var amHof = !vonAussen && hof is { } h0 && k > 0 && punkte[k - 1].Abstand(h0) < 1e-6;
        var platz = Ring.Stellplatz(anschluss);

        if (art == Karrenklasse.Handkarren)
        {
            Stellplatzbahn? bahn = null;
            if (vonAussen) bahn = hinaus ? platz.Hinaus : platz.Hinein;
            else if (amHof && !haustuer)
            {
                var eintrag = platz.Hoefe.FirstOrDefault(e => Math.Abs(e.Hof.X - hof!.Value.X) <= Marktring.Hofspielraum && Math.Abs(e.Hof.Z - hof.Value.Z) <= Marktring.Hofspielraum);
                bahn = hinaus ? eintrag?.Hinaus : eintrag?.Hinein;
                k--;
            }
            else if (!amHof && platz.Seitenstrasse is { } seite && Math.Abs(seite.Hinein.Tiefe - beginn) <= 0.5 && BisZurAchse(stuecke, punkte, ref k, seite.Achse))
                bahn = hinaus ? seite.Hinaus : seite.Hinein;
            if (bahn is null)
            {
                if (!haustuer) return null;
                // Haustür an der engen Straße: der Zubringer wie heute, die Straße bis zur Kante und der Zuschlag der Bahn von außen
                Strecken(stuecke, k, beginn + platz.Hinein.Laenge - platz.Hinein.Tiefe);
                return new Kantenfahrt(stuecke, punkte, k, beginn, false, beginn, 0, null, 0, 0, null);
            }
            WieDieStrasse(stuecke, k);
            Strecken(stuecke, k, bahn.Laenge);
            punkte[^1] = platz.Punkt;
            return new Kantenfahrt(stuecke, punkte, k, beginn, vonAussen, bahn.Laenge, bahn.ImRangierbereich, bahn.Bahn, 0, bahn.Laenge, amHof ? hof : null);
        }

        // Pferdewagen: die Meter der Bahn vom Beginn (Straßenende, Einmündung, Hof) bis zur Kante; aus Seitenstraßen eckig wie überall
        var hofpunkt = amHof ? hof : null;
        if (amHof) k--;
        var b = hinaus ? Pferdebewegung(art, -1, 0, anschluss, null, hofpunkt) : Pferdebewegung(art, anschluss, 0, -1, hofpunkt, null);
        var r = Ring.Rangierbereich(anschluss);
        double von, bis, rangier;
        if (hinaus)
        {
            (von, bis) = (b.KanteHinaus, amHof ? b.Ganz.Laenge : Ring.MeterInTiefe(b.Ganz, anschluss, beginn, hinein: false));
            rangier = Math.Min(bis, Ring.MeterInTiefe(b.Ganz, anschluss, r, hinein: false)) - von;
        }
        else
        {
            (von, bis) = (amHof ? 0 : Ring.MeterInTiefe(b.Ganz, anschluss, beginn, hinein: true), b.KanteHinein);
            rangier = bis - Math.Max(von, Ring.MeterInTiefe(b.Ganz, anschluss, r, hinein: true));
        }
        if (amHof) WieDieStrasse(stuecke, k);
        Strecken(stuecke, k, bis - von);
        return new Kantenfahrt(stuecke, punkte, k, beginn, vonAussen, bis - von, rangier, null, 0, 0, hofpunkt);
    }

    private Ringbewegung Pferdebewegung(Karrenklasse art, int von, int halt, int nach, Kartenort? hofVon, Kartenort? hofNach) =>
        hofVon is null && hofNach is null ? Ring.Bewegung(art, von, halt, nach) : Ring.Hofbewegung(art, von, halt, nach, hofVon, hofNach);

    /// <summary>Teilt Stück <paramref name="i"/> beim Anteil <paramref name="t"/>.</summary>
    private static void Teilen(List<Fahrtstueck> stuecke, List<Kartenort> punkte, int i, double t)
    {
        var s = stuecke[i];
        var (a, b) = (punkte[i], punkte[i + 1]);
        stuecke[i] = s with { Laenge = s.Laenge * t, Anstieg = s.Anstieg * t };
        stuecke.Insert(i + 1, s with { Laenge = s.Laenge * (1 - t), Anstieg = s.Anstieg * (1 - t) });
        punkte.Insert(i + 1, new Kartenort(a.X + (b.X - a.X) * t, a.Z + (b.Z - a.Z) * t));
    }

    /// <summary>Beginnt die Bahn neben der engen Straße (Hof, Seitenstraße), gilt auch auf dem ersten Stück deren Belag.</summary>
    private static void WieDieStrasse(List<Fahrtstueck> stuecke, int ab)
    {
        if (ab + 1 < stuecke.Count && stuecke[ab].Weg != stuecke[ab + 1].Weg) stuecke[ab] = stuecke[ab + 1] with { Laenge = stuecke[ab].Laenge, Anstieg = stuecke[ab].Anstieg };
    }

    /// <summary>Streckt die Stücke ab <paramref name="ab"/> auf zusammen so viele Meter (die Steigung bleibt).</summary>
    private static void Strecken(List<Fahrtstueck> stuecke, int ab, double meter)
    {
        var alt = 0.0;
        for (var i = ab; i < stuecke.Count; i++) alt += stuecke[i].Laenge;
        var f = alt > 0 ? meter / alt : 1;
        for (var i = ab; i < stuecke.Count; i++) stuecke[i] = stuecke[i] with { Laenge = stuecke[i].Laenge * f, Anstieg = stuecke[i].Anstieg * f };
    }

    /// <summary>
    /// Die Bahn aus der Seitenstraße beginnt an ihrem Rand (<paramref name="achse"/>), nicht erst auf der Mitte der engen Straße: teilt die Fahrt dort und setzt
    /// <paramref name="k"/> auf diesen Punkt. False, wenn sie nicht dort entlangkommt.
    /// </summary>
    private static bool BisZurAchse(List<Fahrtstueck> stuecke, List<Kartenort> punkte, ref int k, Kartenort achse)
    {
        for (var i = k - 1; i >= 0; i--)
        {
            var (a, b) = (punkte[i], punkte[i + 1]);
            var (dx, dz) = (b.X - a.X, b.Z - a.Z);
            var l2 = dx * dx + dz * dz;
            if (l2 <= 1e-12) continue;
            var t = ((achse.X - a.X) * dx + (achse.Z - a.Z) * dz) / l2;
            if (t is >= -1e-6 and <= 1 + 1e-6 && new Kartenort(a.X + dx * t, a.Z + dz * t).Abstand(achse) <= 0.3)
            {
                if (t <= 1e-6) k = i;
                else if (t >= 1 - 1e-6) k = i + 1;
                else
                {
                    Teilen(stuecke, punkte, i, t);
                    k = i + 1;
                }
                return true;
            }
            if (b.Abstand(punkte[k]) > 6) return false;
        }
        return false;
    }

    // ── Zusammensetzen ──────────────────────────────────────────────────────

    /// <summary>Die Bewegung im Ring als Stücke von etwa zwei Metern (sie gehören zu keinem Weg der Karte).</summary>
    private static (List<Fahrtstueck> Stuecke, List<Kartenort> Punkte) Ringstuecke(Ringbewegung b)
    {
        var (stuecke, punkte) = (new List<Fahrtstueck>(), new List<Kartenort> { new(b.Punkte[0].X, b.Punkte[0].Z) });
        var vorher = 0.0;
        for (var i = 1; i < b.Punkte.Count; i++)
        {
            if (i % 8 != 0 && i != b.Punkte.Count - 1) continue;
            stuecke.Add(new Fahrtstueck(b.Punkte[i].Meter - vorher, 0));
            punkte.Add(new Kartenort(b.Punkte[i].X, b.Punkte[i].Z));
            vorher = b.Punkte[i].Meter;
        }
        return (stuecke, punkte);
    }

    private Platzfahrt? Hinein(Fahrort von, int i, int halt, Karrenklasse art)
    {
        if (BisZurKante(von, i, art, hinaus: false) is not { } k) return null;
        var (stuecke, punkte) = (k.Stuecke.ToList(), k.Punkte.ToList());
        var kante = punkte.Count - 1;
        var teil = EngeStrasse(k, i, hinein: true, art, versatz: 0);
        if (art == Karrenklasse.Handkarren)
            return new Platzfahrt(stuecke, punkte)
            {
                Von = i, Halt = halt, Teile = new[] { teil }, Bahnen = new[] { new Bahnteil(k.Ab, stuecke.Count, k.Bahn!, k.BahnVon, k.BahnBis) },
            };
        var b = Pferdebewegung(art, i, halt, -1, k.Hof, null);
        var ring = Ringstuecke(b);
        stuecke.AddRange(ring.Stuecke);
        punkte.AddRange(ring.Punkte.Skip(1));
        return new Platzfahrt(stuecke, punkte)
        {
            Von = i, Halt = halt, Teile = new[] { teil }, Ring = Ring.Bewegung(art, i, halt, -1), KantePunkt = kante,
            Bahnen = new[] { new Bahnteil(k.Ab, kante, b.Ganz, b.KanteHinein - k.Meter, b.KanteHinein), new Bahnteil(kante, stuecke.Count, b.Ganz, b.KanteHinein, b.Ganz.Laenge) },
        };
    }

    private Platzfahrt? Hinaus(int halt, int j, Fahrort nach, Karrenklasse art)
    {
        if (BisZurKante(nach, j, art, hinaus: true) is not { } k) return null;
        var weg = Umgekehrt(new Netzfahrt(k.Stuecke, k.Punkte));
        var bis = k.Stuecke.Count - k.Ab; // so viele Stücke liegen in der engen Straße
        if (art == Karrenklasse.Handkarren)
            return new Platzfahrt(weg.Stuecke, weg.Punkte)
            {
                Halt = halt, Nach = j, Teile = new[] { EngeStrasse(k, j, hinein: false, art, versatz: 0) },
                Bahnen = new[] { new Bahnteil(0, bis, k.Bahn!, k.BahnVon, k.BahnBis) },
            };
        var b = Pferdebewegung(art, -1, halt, j, null, k.Hof);
        var (stuecke, punkte) = Ringstuecke(b);
        var kante = stuecke.Count;
        stuecke.AddRange(weg.Stuecke);
        punkte.AddRange(weg.Punkte.Skip(1));
        return new Platzfahrt(stuecke, punkte)
        {
            Halt = halt, Nach = j, Teile = new[] { EngeStrasse(k, j, hinein: false, art, versatz: kante) }, Ring = Ring.Bewegung(art, -1, halt, j), KantePunkt = 0,
            Bahnen = new[] { new Bahnteil(0, kante, b.Ganz, 0, b.KanteHinaus), new Bahnteil(kante, kante + bis, b.Ganz, b.KanteHinaus, b.KanteHinaus + k.Meter) },
        };
    }

    private Platzfahrt? Durch(Fahrort von, int i, int j, Fahrort nach, Karrenklasse art)
    {
        if (BisZurKante(von, i, art, hinaus: false) is not { } ein || BisZurKante(nach, j, art, hinaus: true) is not { } aus) return null;
        var b = Pferdebewegung(art, i, -1, j, ein.Hof, aus.Hof);
        var (stuecke, punkte) = (ein.Stuecke.ToList(), ein.Punkte.ToList());
        var kanteEin = stuecke.Count;
        var ring = Ringstuecke(b);
        stuecke.AddRange(ring.Stuecke);
        punkte.AddRange(ring.Punkte.Skip(1));
        var kanteAus = stuecke.Count;
        var weg = Umgekehrt(new Netzfahrt(aus.Stuecke, aus.Punkte));
        stuecke.AddRange(weg.Stuecke);
        punkte.AddRange(weg.Punkte.Skip(1));
        var bis = kanteAus + aus.Stuecke.Count - aus.Ab;
        return new Platzfahrt(stuecke, punkte)
        {
            Von = i, Nach = j, Ring = Ring.Bewegung(art, i, -1, j), KantePunkt = kanteEin,
            Teile = new[] { EngeStrasse(ein, i, hinein: true, art, versatz: 0), EngeStrasse(aus, j, hinein: false, art, versatz: kanteAus) },
            Bahnen = new[]
            {
                new Bahnteil(ein.Ab, kanteEin, b.Ganz, b.KanteHinein - ein.Meter, b.KanteHinein),
                new Bahnteil(kanteEin, kanteAus, b.Ganz, b.KanteHinein, b.KanteHinaus),
                new Bahnteil(kanteAus, bis, b.Ganz, b.KanteHinaus, b.KanteHinaus + aus.Meter),
            },
        };
    }

    /// <summary>Das Stück enge Straße vor der Platzkante bzw. am Stellplatz.</summary>
    private Strassenteil EngeStrasse(Kantenfahrt k, int anschluss, bool hinein, Karrenklasse art, int versatz)
    {
        var hand = art == Karrenklasse.Handkarren;
        var n = k.Stuecke.Count - k.Ab;
        var (von, bis) = hinein ? (k.Ab, k.Stuecke.Count) : (versatz, versatz + n);
        return new Strassenteil(anschluss, hinein, k.Tiefe, hand ? Ring.Rangierbereich(anschluss) : 0, k.VonAussen, von, bis, k.Meter, k.ImRangierbereich, hinein ? bis : von, k.Hof is not null)
        {
            AmStellplatz = hand, AmRing = !hand,
        };
    }

    /// <summary>
    /// Trägt die übrigen Stücke enger Straßen nach, die diese Fahrt nur ein Stück weit benutzt (Regel „jede Fahrt gegen alle engen Straßen prüfen“). Beginnt
    /// oder endet sie an einem Hof an der engen Straße, zählt sie ab bzw. bis zum Hofpunkt.
    /// </summary>
    private Platzfahrt MitTeilstuecken(Platzfahrt f, Fahrort? von, Fahrort? nach)
    {
        var (stuecke, punkte) = (f.Stuecke.ToList(), f.Punkte.ToList());
        var (teile, bahnen, kante) = (f.Teile.ToList(), f.Bahnen.ToList(), f.KantePunkt);
        var neu = new List<Strassenteil>();
        for (var a = 0; a < Ring.Anschluesse.Count; a++)
        {
            var (tiefe, achse) = (Ring.Tiefe(a), Ring.Strassenachse(a));
            (double Tiefe, double Rechts) Ort(int i) => Ring.InStrasse(a, punkte[i].X, punkte[i].Z);
            bool Frei(int i) => teile.All(t => i < t.VonStueck || i >= t.BisStueck) && bahnen.All(t => i < t.VonStueck || i >= t.BisStueck);
            bool InStrasse(int i)
            {
                if (!Frei(i)) return false;
                var ((t0, r0), (t1, r1)) = (Ort(i), Ort(i + 1));
                return Math.Abs(r0 - achse) <= AufDerStrasse && Math.Abs(r1 - achse) <= AufDerStrasse && Math.Abs(t0 - t1) > 0.01
                       && Math.Min(t0, t1) < tiefe - 0.01 && Math.Max(t0, t1) > -0.01;
            }
            // Stücke, die über das äußere Ende laufen, dort teilen
            for (var i = 0; i < stuecke.Count; i++)
            {
                if (!InStrasse(i)) continue;
                var (t0, t1) = (Ort(i).Tiefe, Ort(i + 1).Tiefe);
                if (Math.Max(t0, t1) <= tiefe + 0.01) continue;
                Teilen(stuecke, punkte, i, (tiefe - t0) / (t1 - t0));
                Verschieben(i);
            }
            for (var i = 0; i < stuecke.Count; i++)
            {
                if (!InStrasse(i)) continue;
                var hinein = Ort(i + 1).Tiefe < Ort(i).Tiefe;
                var bis = i + 1;
                while (bis < stuecke.Count && InStrasse(bis) && (Ort(bis + 1).Tiefe < Ort(bis).Tiefe) == hinein) bis++;
                var (anfang, ende) = (Ort(i).Tiefe, Ort(bis).Tiefe);
                var (aussen, innen) = hinein ? (anfang, ende) : (ende, anfang);
                var laenge = 0.0;
                for (var s = i; s < bis; s++) laenge += stuecke[s].Laenge;
                // am Hof an der engen Straße: der Zubringer gehört zum Hofpunkt
                var hofVorn = i > 0 && von is { Ort: null, Halt: < 0 } v && punkte[i - 1].Abstand(v.Hof) < 1e-6 && Frei(i - 1);
                var hofHinten = bis < stuecke.Count && nach is { Ort: null, Halt: < 0 } z && punkte[bis + 1].Abstand(z.Hof) < 1e-6;
                var anker = hinein ? (hofHinten ? bis + 1 : bis) : (hofVorn ? i - 1 : i);
                neu.Add(new Strassenteil(a, hinein, aussen, innen, aussen >= tiefe - 0.01, i, bis, laenge, Math.Max(0, Ring.Rangierbereich(a) - innen), anker, hofVorn || hofHinten));
                i = bis - 1;
            }
        }
        return f with { Stuecke = stuecke, Punkte = punkte, Teile = teile.Concat(neu).OrderBy(t => t.VonStueck).ToList(), Bahnen = bahnen, KantePunkt = kante };

        void Verschieben(int nachStueck)
        {
            Strassenteil Teil(Strassenteil t) => t.VonStueck > nachStueck
                ? t with { VonStueck = t.VonStueck + 1, BisStueck = t.BisStueck + 1, AnkerPunkt = t.AnkerPunkt + 1 }
                : t.AnkerPunkt > nachStueck ? t with { AnkerPunkt = t.AnkerPunkt + 1 } : t;
            for (var n = 0; n < teile.Count; n++) teile[n] = Teil(teile[n]);
            for (var n = 0; n < neu.Count; n++) neu[n] = Teil(neu[n]);
            for (var n = 0; n < bahnen.Count; n++)
                if (bahnen[n].VonStueck > nachStueck) bahnen[n] = bahnen[n] with { VonStueck = bahnen[n].VonStueck + 1, BisStueck = bahnen[n].BisStueck + 1 };
            if (kante > nachStueck) kante++;
        }
    }

    private static Netzfahrt Umgekehrt(Netzfahrt f) =>
        f.Stuecke.Count == 0 ? Netzfahrt.Leer : new Netzfahrt(Karrenweg.Umgekehrt(f.Stuecke), f.Punkte.Reverse().ToList());

    private static Platzfahrt Umgekehrt(Platzfahrt f) => new(Karrenweg.Umgekehrt(f.Stuecke), f.Punkte.Reverse().ToList());
}
