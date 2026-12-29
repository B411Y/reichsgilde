using Godot;
using Reichsgilde.Core.Wirtschaft;
using Vektor = System.Numerics.Vector2;

namespace Reichsgilde;

/// <summary>
/// Gebuchte Fahrten am Platz mit Ringfahrbahn (Teil der <c>partial class Stadtansicht</c>): Wer eine Buchung hat und losgefahren ist, steht im Bild zu jeder Minute dort, wo die
/// Karrenbahn des Kerns ihn hat (<see cref="Stadtwirtschaft.Karrenbahn"/>) – Straße, enge Straße, Ring, Halt und Heimfahrt. Eigenes Tempo, Aufholen, Kolonne, Startsperre und
/// Marktschlange gelten für ihn nicht; ungebuchte Karren halten hinter ihm Abstand wie hinter jedem Wagen (<see cref="KolonnenGrenze"/>). Gerechnet wird in
/// <see cref="Buchungsfahrt"/>, ohne Godot und mit Tests.
/// </summary>
public partial class Stadtansicht
{
    /// <summary>Eine gebuchte Fahrt im Bild: die Bahn, aus der sie gerechnet ist, und was die übrigen Teile der Stadtansicht von ihr lesen.</summary>
    private sealed class Buchungsbild
    {
        public required IReadOnlyList<Bahnpunkt> Bahn { get; init; }
        public required Buchungsfahrt Fahrt { get; init; }
        /// <summary>Der Weg je Abschnitt (hin, heim).</summary>
        public required Vector3[][] Wege { get; init; }
        /// <summary>Die Wege seiner Höfe, deren Ecken beim Rechnen noch nicht ausgeholt waren. Ist einer davon fertig, wird sie neu gerechnet, solange er verborgen ist oder das Spiel lädt.</summary>
        public required Vector3[][] Offen { get; init; }
        /// <summary>Beim Rechnen fehlte noch eine Torspur (<see cref="BuchungsTorspur"/>); sobald sie da ist, wird neu gerechnet, wenn der Wagen dabei nicht springt.</summary>
        public bool TorOffen { get; set; }
        /// <summary>Wo er in diesem Bild steht (Meter der ganzen Fahrt).</summary>
        public float Meter { get; set; }
    }

    /// <summary>Zeigt den Karren auf seiner gebuchten Fahrt; false: Er hat keine (mehr), es gilt die gewohnte Darstellung.</summary>
    private bool KarrenGebuchtBewegen(Karren karren, BetriebsAnsicht ansicht, KarrenAnsicht gezeigt, double jetztGenau, double delta, bool neu)
    {
        if (_wirtschaft is not { } w || _simulation is not { } sim) return false;
        var buchung = w.BuchungVon(karren) is { Losgefahren: true } b ? b : null;
        var bahn = buchung is null ? null : w.Karrenbahn(karren);
        if (bahn is { Count: < 2 }) bahn = null;
        var bild = gezeigt.Gebucht;
        if (bahn is null && bild is null) return false;
        var imBild = KarrenImBild(gezeigt.Wurzel.GlobalPosition);
        var verborgen = neu || gezeigt.Deckkraft <= 0f || !imBild;

        if (bahn is not null && bild is null && !verborgen)
        {
            // Er ist noch zu sehen (parkt am Alten Markt oder fährt eine Fahrt ohne Buchung zu Ende): erst dort ausblenden, dann beginnt die gebuchte Fahrt
            gezeigt.Fahrt = gezeigt.Fahrt with { Deckkraft = Karrenblende.Schritt(gezeigt.Deckkraft, false, Buchungsfahrt.Uebergabe(delta, sim.Takt.IstPausiert ? 0 : sim.Takt.Tempo), false) };
            gezeigt.Geschwindigkeit = 0f;
            KarrenDeckkraftSetzen(gezeigt);
            KarrenAnimieren(karren, gezeigt, 0f, delta);
            MarktbildMelden(karren, gezeigt);
            return true;
        }
        // Eine neue Buchung: gleich, wenn die alte Fahrt nur weitergeht (die Ausfahrt vom Halt ist dazugekommen) oder ihn keiner sieht; sonst blendet die alte erst zu Ende
        if (bahn is not null && (bild is null || !ReferenceEquals(bild.Bahn, bahn) && (verborgen || bahn[0] == bild.Bahn[0])
                || ReferenceEquals(bild.Bahn, bahn) && (WegeLaden || verborgen) && Array.Exists(bild.Offen, roh => _karrenAusgeholt.TryGetValue(roh, out _))))
        {
            var alt = verborgen || WegeLaden ? null : bild?.Fahrt;
            var fahrt = BuchungsfahrtRechnen(karren, ansicht, gezeigt, buchung!, bahn, true, out var offen, out var torOffen);
            // Die Torspur ist inzwischen da und läge woanders als dort, wo man ihn gerade sieht: Er bleibt noch auf der alten Spur
            if (alt is not null && !fahrt.OhneSprung(alt, jetztGenau) && BuchungsfahrtRechnen(karren, ansicht, gezeigt, buchung!, bahn, false, out offen, out _) is var ohneTor && ohneTor.OhneSprung(alt, jetztGenau))
                (fahrt, torOffen) = (ohneTor, true);
            Uebernehmen(fahrt, offen, torOffen);
        }
        else if (bahn is not null && bild is { TorOffen: true } && ReferenceEquals(bild.Bahn, bahn) && _buchungstore?.Offen != true)
        {
            var fahrt = BuchungsfahrtRechnen(karren, ansicht, gezeigt, buchung!, bahn, true, out var offen, out var torOffen);
            if (verborgen || fahrt.OhneSprung(bild.Fahrt, jetztGenau)) Uebernehmen(fahrt, offen, torOffen);
            else bild.TorOffen = false; // zu spät: Diese Fahrt bringt er auf der alten Spur zu Ende
        }
        void Uebernehmen(Buchungsfahrt fahrt, Vector3[][] offen, bool torOffen)
        {
            gezeigt.Gebucht = bild = new()
            {
                Bahn = bahn, Fahrt = fahrt, Offen = offen, TorOffen = torOffen,
                Wege = fahrt.Abschnitte.Select(a => Array.ConvertAll(fahrt.Linie(a), p => new Vector3(p.X, 0, p.Y))).ToArray(),
            };
            gezeigt.SonderNummer++;
        }
        if (bahn is null && verborgen || bild!.Fahrt.Leer)
        {
            // Zu Ende: Er steht verborgen am Ziel und geht auf die gewohnte Darstellung über wie nach einer Sonderfahrt (KarrenBewegen, „ausSonder“)
            gezeigt.Gebucht = null;
            gezeigt.Rueckwaerts = false;
            (gezeigt.Sonder, gezeigt.SonderWeg, gezeigt.SonderSchluessel) = (true, null, null);
            gezeigt.Fahrt = new(Karrenphase.Hof, -1, 0f, 0f);
            KarrenDeckkraftSetzen(gezeigt);
            return false;
        }

        var f = bild.Fahrt;
        var meter = f.Gezeigt(jetztGenau);
        var vorher = bild.Meter;
        var gefahren = Math.Abs(meter - vorher);
        bild.Meter = meter;
        var zeigen = bahn is not null && ReferenceEquals(bild.Bahn, bahn) && f.Sichtbar(jetztGenau)
            && (gezeigt.Deckkraft > 0f || _marktsteuerung.Values.All(s => s.GebuchterErscheint(karren, jetztGenau))); // am Alten Markt parkt noch einer aus
        var deck = Karrenblende.Schritt(gezeigt.Deckkraft, zeigen, (float)delta, verborgen && (neu || !BuchungImBild(f, meter)));
        var (teil, amHalt) = f.Abschnitt(meter);

        // Für die übrigen Teile (Kolonne, Ausweichen, Klang) ist es eine Sonderfahrt auf seiner eigenen Bahn
        (gezeigt.Sonder, gezeigt.SonderSchluessel, gezeigt.WegRef, gezeigt.Parken) = (true, null, null, null);
        (gezeigt.AufWeg, gezeigt.SonderAb, gezeigt.WegZumHafen) = (false, false, false);
        (gezeigt.Schlange.Kehrt, gezeigt.Schlange.Seit, gezeigt.Schlange.Aus) = (false, null, false);
        gezeigt.Spur = KarrenSpurVon(ansicht);
        gezeigt.SonderWeg = bild.Wege[teil];
        gezeigt.Bereich = (0f, f.Abschnitte[teil].Bis - f.Abschnitte[teil].Von);
        gezeigt.Fahrt = new(amHalt ? Karrenphase.Halt : Karrenphase.Hin, gezeigt.SonderNummer, meter - f.Abschnitte[teil].Von, deck);
        gezeigt.Rueckwaerts = f.Zurueck(neu ? meter : vorher, meter);
        var steht = sim.Takt.IstPausiert || delta <= 0 || neu;
        gezeigt.Geschwindigkeit = deck > 0f && !steht ? Math.Min(gefahren / (float)delta, KarrenMaxTempo) : 0f;
        if (!steht && gezeigt.Geschwindigkeit > 0.05f) (gezeigt.Tempo, gezeigt.TempoTakt) = (gezeigt.Geschwindigkeit, sim.Takt.TicksProSekunde);
        KarrenDeckkraftSetzen(gezeigt);
        BuchungsposeSetzen(gezeigt, f, meter);
        if (zeigen || deck <= 0f) KarrenLadungZeigen(karren, gezeigt);
        MarktbildMelden(karren, gezeigt);
        KarrenAnimieren(karren, gezeigt, gezeigt.Geschwindigkeit, delta);
        return true;
    }

    /// <summary>
    /// Einmal je Bild vor allen Karren: Gebuchte Fahrten melden sich am Stadttor an, damit die übrigen warten (<see cref="Torvorfahrt{T}.Gebucht"/>). Gleich nach dem Laden gibt es sie im Bild
    /// noch nicht; käme ein ungebuchter zuerst dran, stünde er schon im Tor.
    /// </summary>
    private void GebuchteAmTorMelden(Stadtwirtschaft w, double jetzt)
    {
        if (_stadttore.Count == 0) return;
        foreach (var k in _gebuchtVoraus.Keys.Where(k => w.BuchungVon(k) is null).ToList()) _gebuchtVoraus.Remove(k);
        foreach (var (betrieb, ansicht) in _betriebe)
            foreach (var k in betrieb.Karren)
            {
                if (w.BuchungVon(k) is not { } b || w.Karrenbahn(k) is not { Count: >= 2 } bahn) continue;
                Buchungsfahrt fahrt;
                if (_karren.TryGetValue(k, out var gezeigt) && gezeigt.Gebucht is { } bild && ReferenceEquals(bild.Bahn, bahn)) fahrt = bild.Fahrt;
                else if (_gebuchtVoraus.TryGetValue(k, out var voraus) && ReferenceEquals(voraus.Bahn, bahn) && (!voraus.TorOffen || _buchungstore?.Offen == true)) fahrt = voraus.Fahrt;
                else
                {
                    // Schon vor der Abfahrt: Steht sein Hof nah am Tor, käme die Anmeldung sonst zu spät; und die Torspur ist gerechnet, wenn er losfährt
                    fahrt = BuchungsfahrtRechnen(k, ansicht, gezeigt, b, bahn, true, out _, out var torOffen);
                    _gebuchtVoraus[k] = (bahn, fahrt, torOffen);
                }
                if (fahrt.AmTor(jetzt) is var (tor, gefahren, nah, platz, ein)) _torvorfahrt.Gebucht(k, tor, gefahren, platz, ein, nah && b.Losgefahren && fahrt.Sichtbar(jetzt));
            }
    }

    private readonly Dictionary<Karren, (IReadOnlyList<Bahnpunkt> Bahn, Buchungsfahrt Fahrt, bool TorOffen)> _gebuchtVoraus = new();

    private bool BuchungImBild(Buchungsfahrt f, float meter) => f.Bahn(meter).Zug is var ort && KarrenImBild(ToGlobal(AufFuss(new Vector3(ort.X, 0, ort.Y))));

    private void BuchungsposeSetzen(KarrenAnsicht gezeigt, Buchungsfahrt f, float meter)
    {
        (gezeigt.Bahn, gezeigt.BahnMeter) = (f.Bahn, meter);
        if (gezeigt.Lauf is { } lauf)
        {
            f.Stellen(lauf, meter);
            KarrenLaufZeigen(gezeigt, lauf);
            return;
        }
        var (ort, kurs) = f.Bahn(meter); // ohne Modell: der Karren steht am Zugpunkt
        gezeigt.Wurzel.Position = AufFuss(new Vector3(ort.X, 0, ort.Y), waten: false);
        gezeigt.Wurzel.Rotation = new Vector3(0, Mathf.Atan2(kurs.X, kurs.Y), 0);
        KarrenAusbringen(gezeigt);
    }

    private (Reichsgilde.Core.Bauen.Stadtkarte Karte, Func<Vektor, float> Bei)? _spurAufStrassen;

    private Buchungsfahrt BuchungsfahrtRechnen(Karren karren, BetriebsAnsicht ansicht, KarrenAnsicht? gezeigt, Marktbuchung b, IReadOnlyList<Bahnpunkt> bahn, bool durchTore, out Vector3[][] offen, out bool torOffen)
    {
        var torFehlt = false;
        var fehlend = new List<Vector3[]>();
        // An den Höfen und engen Ecken draußen gelten die Bögen, die für die Wege der Betriebe schon gerechnet sind (KarrenWegAusholen)
        var hoefe = new List<(Vektor[] Roh, Vektor[] Geholt)>();
        foreach (var name in new[] { b.Start, b.Ziel }.Where(z => z.Art == Fahrzielart.Betrieb).Select(z => z.Name).Append(karren.Heimat.Name).Distinct())
        {
            if (_betriebe.Values.FirstOrDefault(a => a.Betrieb.Name == name) is not { } hof) continue;
            foreach (var hafen in new[] { false, true })
                if (!hafen || HafenWeg(hof) is not null)
                {
                    var roh = KarrenWegRoh(hof, hafen);
                    if (!_karrenAusgeholt.TryGetValue(roh, out _)) fehlend.Add(roh);
                    hoefe.Add((KarrenWeg2D(roh), KarrenWeg2D(KarrenWeg(hof, hafen))));
                }
        }
        offen = fehlend.ToArray();
        if (KarrenMessung)
            foreach (var (roh, geholt) in hoefe)
                GD.Print(System.FormattableString.Invariant($"[karren] Buchungsweg {karren.Heimat.Name}, {karren.Typ}: roh {string.Join(' ', roh.Select(p => System.FormattableString.Invariant($"{p.X:0.###}/{p.Y:0.###}")))} geholt {string.Join(' ', geholt.Select(p => System.FormattableString.Invariant($"{p.X:0.###}/{p.Y:0.###}")))}"));
        static Fahrtende Art(Fahrziel z) => z.Art == Fahrzielart.Betrieb ? Fahrtende.Hof : Fahrtende.Handelsort;
        // Ziel ist bei einem Halt mit Ausfahrt, wohin er vom Halt fährt; ohne Ende hört die Bahn am Halt auf
        var spur = KarrenSpurVon(ansicht);
        // Auf den 5 m breiten Straßen weiter rechts, damit sich zwei Pferdewagen dort nicht streifen
        if (_wirtschaft?.Karte is { } karte && !ReferenceEquals(_spurAufStrassen?.Karte, karte)) _spurAufStrassen = (karte, Buchungsfahrt.SpurAuf(karte.Wege, KarrenSpur));
        var fahrt = new Buchungsfahrt(bahn, karren.Typ, gezeigt?.Lauf ?? Wegbogen.Gespann(karren.Typ), spur, Art(b.Start), b.OhneEnde ? Fahrtende.Halt : Art(b.Ziel),
            b.TorVon is { } von && b.TorBis is { } bis ? (von, bis) : null, Buchungsfahrt.Hofwege(hoefe), spur > 0 ? _spurAufStrassen?.Bei : null,
            linie =>
            {
                if (!durchTore) return (null, 0f);
                var (tor, versatz, offen) = BuchungsTorspur(linie, karren.Typ, spur);
                torFehlt |= offen;
                return (tor, versatz);
            });
        torOffen = torFehlt;
        if (durchTore && !torFehlt) fahrt.Merken(_torBoegen, Wegbogen.Gespann(karren.Typ));
        // Die Messzeile „Profil“ (KarrenfahrtMelden) gilt für Fahrten ohne Buchung; hier dieselbe Prüfung an der Fahrt, die das Bild wirklich zeigt
        if (KarrenMessung && b.Halt is { } halt && fahrt.AnkunftAmHalt() is { } an)
            GD.Print(System.FormattableString.Invariant($"[karren] Buchung: {karren.Heimat.Name} {karren.Typ} -> Halt {halt}: im Bild {an - b.Abfahrt:0.0} min, Kern {b.Ankunft - b.Abfahrt} min, Unterschied {an - b.Ankunft:+0.0;-0.0;0.0} min"));
        return fahrt;
    }

    // ── Karren an einem anderen Marktplatz als dem ihres Betriebs ────────────

    private readonly Dictionary<(Betrieb, string Markt), BetriebsAnsicht> _karrenMarktansichten = new();

    /// <summary>
    /// War am Platz mit Ringfahrbahn kein Halt frei, fährt der Karren zu einem anderen Marktplatz (<see cref="Karren.MarktKennung"/>). Für seine Fahrten ohne Buchung und das Parken dort
    /// gilt dieselbe Darstellung wie für Betriebe, die immer dorthin fahren: der Betrieb mit dem Weg und dem Platz dieses Karrens.
    /// </summary>
    private BetriebsAnsicht MarktansichtVon(Karren karren, BetriebsAnsicht ansicht)
    {
        if (karren.MarktKennung is not { } kennung || _wirtschaft?.Marktring is null || ansicht.Markt is not { } platz || platz.Gebaeude.Kennung == kennung) return ansicht;
        if (_karrenMarktansichten.TryGetValue((karren.Heimat, kennung), out var bekannt) && bekannt.Hof == ansicht.Hof) return bekannt;
        // Auch auf der Fahrt von dort zum Hafen: Nach dem Laden kennt das Bild den Platz sonst noch nicht, und sie begänne am Platz des Betriebs
        if (_maerkte.FirstOrDefault(m => m.Gebaeude.Kennung == kennung) is not { } markt || _wirtschaft.KarrenverlaufZumMarkt(karren) is not { Count: >= 2 } punkte) return ansicht;
        return _karrenMarktansichten[(karren.Heimat, kennung)] = new BetriebsAnsicht
        {
            Betrieb = ansicht.Betrieb, Mitte = ansicht.Mitte, Hof = ansicht.Hof, Markt = markt, WegVomKern = true, KarrenReihe = ansicht.KarrenReihe, Farbe = ansicht.Farbe, Spieler = ansicht.Spieler,
            WegZumMarkt = punkte.Select(p => new Vector3((float)p.X, 0, (float)p.Z)).ToArray(),
        };
    }
}
