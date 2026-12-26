using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;

/// <summary>Die Logik hinter der Anzeige des Würfelns (game/scripts/Wuerfeltafel.cs): Tafel, Leiste, Benennung, Tempo der Rivalen.</summary>
static class WuerfeltafelTests
{
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()));
    static readonly Lazy<Stadtkarte> Karte = new(() => Stadtkarte.AusDatei(Datenpfad.Karte("greybox")));

    static (Stadtwirtschaft W, Konto Spieler) Partie(int startwert)
    {
        var (sim, spieler) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = startwert },
            Daten.Value, new NeuePartie(Rivalen: 3, Wuerfeln: true), karte: Karte.Value);
        return (sim.Wirtschaft!, spieler);
    }

    static void Benennung()
    {
        Pruefe.Gleich("Meier", Wuerfeltafel.Benennung(new Augen(1, 2)));
        Pruefe.Gleich("Pasch", Wuerfeltafel.Benennung(new Augen(4, 4)));
        Pruefe.Gleich("6 und 3", Wuerfeltafel.Benennung(new Augen(3, 6)));
    }

    static void ZeilenErstWennDieReihenfolgeFeststeht()
    {
        for (var startwert = 1; startwert <= 40; startwert++)
        {
            var (w, spieler) = Partie(startwert);
            var s = w.Startreihenfolge!;
            Pruefe.Gleich(0, Wuerfeltafel.Leiste(s).Count);
            while (s.Phase == Startphase.Wuerfeln)
            {
                Pruefe.Gleich(0, Wuerfeltafel.Zeilen(s).Count);
                Pruefe.Wahr(w.Ausfuehren(spieler, new StartWerfen()).Erfolg, "Wurf");
            }
            var zeilen = Wuerfeltafel.Zeilen(s);
            Pruefe.Wahr(zeilen.Select(z => z.Haus).SequenceEqual(s.Reihenfolge), "Zeilen in der Reihenfolge des Kerns");
            Pruefe.Wahr(zeilen.Select((z, i) => z.Platz == i + 1).All(x => x), "Plätze ab 1");
            foreach (var z in zeilen)
            {
                Pruefe.Gleich(s.FertigeRunden, z.Wuerfe.Count);
                for (var r = 0; r < s.FertigeRunden; r++) Pruefe.Wahr(s.Wuerfe(r + 1).SingleOrDefault(x => x.Haus == z.Haus)?.Augen == z.Wuerfe[r], $"Startwert {startwert}, Runde {r + 1}: andere Augen als im Kern");
            }
        }
    }

    static void LeisteFolgtDemSetzen()
    {
        var (w, spieler) = Partie(7);
        var s = w.Startreihenfolge!;
        while (s.Phase == Startphase.Wuerfeln) w.Ausfuehren(spieler, new StartWerfen());
        for (var schritt = 0; s.AmZug is { } dran; schritt++)
        {
            Pruefe.Wahr(schritt < 8, "Das Setzen endet nicht.");
            var leiste = Wuerfeltafel.Leiste(s);
            Pruefe.Gleich(4, leiste.Count);
            Pruefe.Wahr(leiste.Single(e => e.Dran).Haus == dran, "dran ist das Haus am Zug");
            Pruefe.Wahr(leiste.TakeWhile(e => !e.Dran).All(e => e.Steht), "davor steht alles");
            var befehl = s.WirdGesetzt ? (Befehl)new RivalSetzen() : w.Bauen.Startorte(dran)[0];
            Pruefe.Wahr(w.Ausfuehren(spieler, befehl).Erfolg, "Setzen");
        }
        Pruefe.Wahr(Wuerfeltafel.Leiste(s).All(e => e.Steht && !e.Dran), "am Ende stehen alle");
    }

    static void TaktSetztNachDerPause()
    {
        var takt = new Setztakt(1.0);
        Pruefe.Wahr(!takt.Faellig(0.6, true), "noch nicht");
        Pruefe.Wahr(takt.Faellig(0.6, true), "jetzt");
        Pruefe.Wahr(!takt.Faellig(0.6, true), "Uhr beginnt von vorn");
        Pruefe.Wahr(!takt.Faellig(0.6, false), "gesperrt (Menü, Tafel, Spieler am Zug)");
        Pruefe.Wahr(!takt.Faellig(0.6, true), "nach der Sperre zählt die Pause neu");
    }

    /// <summary>
    /// Das Fenster „Die Reihenfolge“ mit acht Häusern und dreimal Stechen (829 × 537, in Godot gemessen, 25.12.2026) liegt auf jeder Bildfläche ganz im Bild,
    /// mit Rand ringsum, und wird nie größer als gezeichnet. Bildflächen: 16:9, 16:10 und 21:9 sowie 1280×800, je bei 100, 150 und 200 % Oberflächengröße.
    /// </summary>
    static void ErgebnisPasstInsBild()
    {
        const float breite = 829, hoehe = 537, seite = 80, rand = 32;
        foreach (var (b, h) in new (float, float)[] { (1920, 1080), (1920, 1200), (2560, 1080), (1280, 800) })
            foreach (var faktor in new[] { 1f, 1.5f, 2f })
            {
                var k = Wuerfeltafel.Verkleinerung(breite, hoehe, b / faktor, h / faktor, seite, rand);
                Pruefe.Wahr(k is > 0.5f and <= 1f, $"{b}×{h} bei {faktor:P0}: Faktor {k}");
                Pruefe.Wahr(breite * k <= b / faktor - 2 * seite + 0.01f && hoehe * k <= h / faktor - 2 * rand + 0.01f, $"{b}×{h} bei {faktor:P0}: das Fenster ragt hinaus");
            }
        Pruefe.Gleich(1f, Wuerfeltafel.Verkleinerung(breite, hoehe, 1920, 1080, seite, rand));
    }

    /// <summary>Läuft die Platzwahl noch (Würfeln, Setzen oder die Wahl des Spielers)?</summary>
    static bool Offen(Simulation sim, Konto spieler) => sim.Wirtschaft!.StartreihenfolgeOffen || sim.Wirtschaft.Bauen.StartwahlVon(spieler) is not null;

    /// <summary>Der nächste Schritt der Platzwahl: werfen, einen Rivalen setzen lassen oder selbst setzen.</summary>
    static void Schritt(Simulation sim, Konto spieler, string wo)
    {
        var w = sim.Wirtschaft!;
        Befehl befehl = w.Startreihenfolge is { Phase: Startphase.Wuerfeln } ? new StartWerfen() : w.Startreihenfolge is { WirdGesetzt: true } ? new RivalSetzen() : w.Bauen.Startorte(spieler)[0];
        var e = sim.Bote.SofortAusfuehren(spieler, befehl);
        Pruefe.Wahr(e.Erfolg, $"{wo}: {e.Meldung}");
    }

    /// <summary>
    /// Speichern, laden und zu Ende setzen, wie es Hauptszene tut: Das Spiel hält die Zeit während der Platzwahl mit einem Haltegrund an, die Leertaste wirkt nicht. Danach muss die
    /// Zeit von selbst laufen, sonst wartet der Einzug der Bürger auf einen Takt, der nie kommt. Geprüft vor dem Würfeln, bei den Ergebnissen, mitten im Setzen und ohne Würfeln.
    /// </summary>
    static void NachDemLadenInDerPlatzwahlLaeuftDieZeitWeiter()
    {
        const string platzwahl = "die Platzwahl";
        var einstellungen = Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = 3 };
        foreach (var (wo, wuerfeln, schritte) in new[] { ("vor dem Würfeln", true, 0), ("bei den Ergebnissen", true, -1), ("mitten im Setzen", true, 3), ("ohne Würfeln", false, 0) })
        {
            var (sim, spieler) = Partieaufbau.Erstellen(einstellungen, Daten.Value, new NeuePartie(Rivalen: 3, Startwahl: !wuerfeln, Wuerfeln: wuerfeln), karte: Karte.Value);
            while (schritte < 0 && sim.Wirtschaft!.Startreihenfolge!.Phase == Startphase.Wuerfeln) Schritt(sim, spieler, wo);
            for (var i = 0; i < schritte; i++) Schritt(sim, spieler, wo);
            Pruefe.Wahr(Offen(sim, spieler), $"{wo}: die Platzwahl läuft noch");

            var (geladen, konto) = Speicherung.Laden(Speicherung.Speichern(sim, spieler));
            (sim, spieler) = (geladen, konto!);
            Wuerfeltafel.PauseNachDemLaden(sim, spieler);
            sim.Takt.Anhalten(platzwahl);
            for (var i = 0; Offen(sim, spieler); i++)
            {
                Pruefe.Wahr(i < 40, $"{wo}: das Setzen endet nicht");
                Schritt(sim, spieler, wo);
                Pruefe.Gleich(0, sim.Aktualisieren(1), $"{wo}: während der Platzwahl vergeht keine Zeit");
            }
            Pruefe.Gleich(0, sim.Wirtschaft!.Einwohnerschaft.Wohnhaeuser.Count, $"{wo}: noch ist niemand eingezogen");
            sim.Takt.Freigeben(platzwahl);
            Pruefe.Wahr(sim.Aktualisieren(5) > 0, $"{wo}: die Zeit läuft ohne Leertaste weiter");
            Pruefe.Wahr(sim.Wirtschaft.Einwohnerschaft.Wohnhaeuser.Count > 0, $"{wo}: die Bürger ziehen ein");

            // Sonst bleibt es dabei: Nach dem Laden steht die Partie, bis der Spieler sie laufen lässt
            var (spaeter, wer) = Speicherung.Laden(Speicherung.Speichern(sim, spieler));
            Wuerfeltafel.PauseNachDemLaden(spaeter, wer!);
            Pruefe.Wahr(spaeter.Takt.Spielerpause && spaeter.Aktualisieren(5) == 0, $"{wo}: nach der Platzwahl geladen wartet die Partie auf den Spieler");
        }
    }

    /// <summary>
    /// Nach dem letzten Gebäude, vor dem ersten Takt: Hier geht das Spielmenü auf und hält die Zeit an, oder der Spieler speichert und lädt später. Die Bürger ziehen erst mit
    /// diesem Takt ein. Der Einzug lässt die Pause darum so lange ruhen, danach gilt sie wieder. Godot läuft in den Tests nicht: Die Reihenfolge in Hauptszene.Einzug.cs wird gelesen.
    /// </summary>
    static void VorDemErstenTaktRuhtDiePause()
    {
        const string einzug = "der Einzug der Bürger";
        var einstellungen = Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = 3 };
        foreach (var (wo, laden, pause) in new[] { ("Spielmenü offen", false, true), ("dort gespeichert und geladen", true, true), ("ohne Pause", false, false) })
        {
            var (sim, spieler) = Partieaufbau.Erstellen(einstellungen, Daten.Value, new NeuePartie(Rivalen: 3, Wuerfeln: true), karte: Karte.Value);
            for (var i = 0; Offen(sim, spieler); i++)
            {
                Pruefe.Wahr(i < 40, $"{wo}: das Setzen endet nicht");
                Schritt(sim, spieler, wo);
            }
            if (laden)
            {
                var (geladen, konto) = Speicherung.Laden(Speicherung.Speichern(sim, spieler));
                (sim, spieler) = (geladen, konto!);
                Wuerfeltafel.PauseNachDemLaden(sim, spieler);
            }
            else sim.Takt.IstPausiert = pause;
            Pruefe.Gleich(pause, sim.Takt.Spielerpause, $"{wo}: Pause des Spielers");
            if (pause) Pruefe.Gleich(0, sim.Aktualisieren(5), $"{wo}: in der Pause kommt kein Takt");
            var bewohner = sim.Wirtschaft!.Einwohnerschaft;
            Pruefe.Gleich(0, bewohner.Wohnhaeuser.Count, $"{wo}: noch ist niemand eingezogen");

            var ruht = Wuerfeltafel.PauseRuhenLassen(sim.Takt);
            Pruefe.Wahr(sim.Aktualisieren(5) > 0 && bewohner.Wohnhaeuser.Count > 0, $"{wo}: der erste Takt kommt, die Bürger ziehen ein");
            sim.Takt.Anhalten(einzug);
            if (ruht) sim.Takt.IstPausiert = true;
            Pruefe.Gleich(0, sim.Aktualisieren(5), $"{wo}: während die Stadt die Häuser baut, steht die Zeit");
            sim.Takt.Freigeben(einzug);
            Pruefe.Gleich(pause, sim.Aktualisieren(5) == 0, $"{wo}: danach gilt die Pause des Spielers wie vorher");
        }

        var warten = UmzugKameraTests.Methode(UmzugKameraTests.Skript("Hauptszene.Einzug.cs"), "private async Task EinzugAbwarten(Ladebildschirm lade, float von)");
        var stellen = new[] { "Wuerfeltafel.PauseRuhenLassen(_simulation.Takt)", "while (!EinwohnerHaeuserVergeben", "Takt.Anhalten(HaltegrundEinzug)", "if (pause) _simulation.Takt.IstPausiert = true;" }
            .Select(x => warten.IndexOf(x, StringComparison.Ordinal)).ToList();
        Pruefe.Wahr(stellen[0] >= 0 && stellen.Zip(stellen.Skip(1)).All(x => x.First < x.Second), "Einzug: Pause ruhen lassen, ersten Takt abwarten, Zeit anhalten, Pause wieder setzen:\n" + warten);
    }

    /// <summary>Spielt die Blende mit gegebenen Bildzeiten (ms) durch; danach läuft jedes Bild mit <paramref name="sonst"/>.</summary>
    static (Stadtblende Blende, List<(Stadtblende.Stufe Lage, float Schwarz, bool Stadt)> Verlauf, double Sekunden) Abspielen(double tisch, IReadOnlyList<double> stadt, double sonst)
    {
        var b = new Stadtblende();
        var verlauf = new List<(Stadtblende.Stufe, float, bool)>();
        var (ms, nummer, zeit) = (tisch, 0, 0.0);
        for (var i = 0; b.Lage != Stadtblende.Stufe.Fertig; i++)
        {
            Pruefe.Wahr(i < 5000, "die Blende endet nie");
            b.Schritt(ms / 1000, ms);
            zeit += ms / 1000;
            verlauf.Add((b.Lage, b.Schwaerze, b.StadtZeichnet));
            ms = !b.StadtZeichnet ? tisch : nummer < stadt.Count ? stadt[nummer++] : sonst; // was in diesem Bild gezeichnet wird, kostet im nächsten Aufruf
        }
        return (b, verlauf, zeit);
    }

    static void StadtBeginntErstImSchwarzen()
    {
        foreach (var (wer, tisch, stadt, sonst) in new (string, double, double[], double)[]
        {
            ("schneller Rechner", 16, new[] { 180.0, 60, 20 }, 16),
            ("NAS unter Last", 60, new[] { 1400.0, 700, 300, 160 }, 120),
            ("sehr langsam", 200, new[] { 3000.0, 900 }, 260),
        })
        {
            var (b, verlauf, sekunden) = Abspielen(tisch, stadt, sonst);
            var erste = verlauf.FindIndex(v => v.Stadt);
            Pruefe.Wahr(erste >= Stadtblende.SchwarzeBilder && verlauf.Skip(erste - Stadtblende.SchwarzeBilder).Take(Stadtblende.SchwarzeBilder).All(v => v.Schwarz >= 1), $"{wer}: die Stadt beginnt, bevor es schwarz zu sehen war");
            // Solange die Stadt lange Bilder hat, bleibt es schwarz: Das erste hellere Bild kommt nach allen langen
            var hell = verlauf.FindIndex(erste, v => v.Schwarz < 1);
            Pruefe.Wahr(hell - erste > stadt.Length, $"{wer}: es wird hell, während die Stadt noch ruckelt");
            Pruefe.Gleich(stadt.Max(), b.Messung.Laengstes);
            for (var i = 1; i < verlauf.Count; i++)
                Pruefe.Wahr(Math.Abs(verlauf[i].Schwarz - verlauf[i - 1].Schwarz) < 0.12f, $"{wer}: die Helligkeit springt (Bild {i})");
            Pruefe.Wahr(b.Messung.Schwarz < stadt.Sum() + 7 * Math.Max(tisch, sonst) + 50, $"{wer}: länger schwarz als nötig ({b.Messung.Schwarz:0} ms)");
            Pruefe.Gleich(0f, b.Schwaerze);
        }
    }

    static void SchwarzBleibtNieStehen()
    {
        // Jedes zweite Bild fällt aus der Reihe: Nach der Höchstzeit wird es trotzdem hell
        var b = new Stadtblende();
        var schwarz = 0.0;
        for (var i = 0; b.Lage != Stadtblende.Stufe.Fertig; i++)
        {
            Pruefe.Wahr(i < 2000, "es bleibt schwarz");
            var ms = b.StadtZeichnet && i % 2 == 0 ? 400 : 90;
            b.Schritt(ms / 1000.0, ms);
            if (b.Schwaerze >= 1) schwarz += ms;
        }
        Pruefe.Wahr(schwarz < Stadtblende.Hoechstens * 1000 + 1000, $"schwarz für {schwarz:0} ms");
    }

    /// <summary>
    /// Ein Bild dauert 9 s (Ruhezustand, langer Hänger), an jeder Stelle im Schwarzen einmal. Die Hauptszene gibt die Stadt nur im Schwarzen frei: Würde es vorher hell, bliebe
    /// sie für den Rest der Partie ohne Bild und ohne Eingabe.
    /// </summary>
    static void LangesBildImSchwarzen(int stelle)
    {
        var b = new Stadtblende();
        var (bild, frei, ruhig) = (0, false, 0);
        for (var i = 0; b.Lage != Stadtblende.Stufe.Fertig; i++)
        {
            Pruefe.Wahr(i < 2000, "es bleibt schwarz");
            var ms = b.Lage == Stadtblende.Stufe.Schwarz && ++bild == stelle ? 9000 : 16;
            if (frei && b.Lage == Stadtblende.Stufe.Schwarz) ruhig++;
            b.Schritt(ms / 1000.0, ms);
            frei |= b.Lage == Stadtblende.Stufe.Schwarz && b.StadtZeichnet; // so fragt Hauptszene.TischVerlassen
            Pruefe.Wahr(frei || b.Schwaerze >= 1 || b.Lage == Stadtblende.Stufe.Fahrt, "es wird hell, und die Stadt steht noch");
        }
        Pruefe.Wahr(bild >= stelle, "das lange Bild kam nie vor");
        // Lag es vor dem ersten Bild der Stadt, zählt es nicht als Wartezeit auf sie: Sie bekommt trotzdem ihre ruhigen Bilder
        if (stelle <= Stadtblende.SchwarzeBilder) Pruefe.Gleich(Stadtblende.RuhigeBilder, ruhig, "Bilder der Stadt im Schwarzen");
    }

    static void AmEndeDerBlendeIstDieStadtFrei()
    {
        var verlassen = UmzugKameraTests.Methode(UmzugKameraTests.Skript("Hauptszene.Wuerfeln.cs"), "private void TischVerlassen(double delta, bool verdeckt)");
        var fertig = verlassen.IndexOf("if (b.Lage != Stadtblende.Stufe.Fertig) return;", StringComparison.Ordinal);
        Pruefe.Wahr(fertig >= 0 && verlassen.IndexOf("StadtAnhalten(false);", fertig, StringComparison.Ordinal) > fertig, verlassen);
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Würfeltafel: Nach „Weiter“ beginnt die Stadt erst im Schwarzen zu zeichnen, und hell wird es, wenn sie rund läuft", StadtBeginntErstImSchwarzen);
        yield return ("Würfeltafel: Das Schwarz bleibt nie stehen", SchwarzBleibtNieStehen);
        for (var stelle = 1; stelle <= Stadtblende.SchwarzeBilder + Stadtblende.RuhigeBilder; stelle++)
        {
            var hier = stelle;
            yield return ($"Würfeltafel: Bild {hier} im Schwarzen dauert 9 s, die Stadt kommt trotzdem", () => LangesBildImSchwarzen(hier));
        }
        yield return ("Würfeltafel: Am Ende der Schwarzblende ist die Stadt in jedem Fall frei", AmEndeDerBlendeIstDieStadtFrei);
        yield return ("Würfeltafel: Mitten in der Platzwahl geladen, läuft die Zeit nach dem letzten Gebäude von selbst und die Bürger ziehen ein", NachDemLadenInDerPlatzwahlLaeuftDieZeitWeiter);
        yield return ("Würfeltafel: Nach dem letzten Gebäude, vor dem ersten Takt: Die Pause des Spielers ruht, bis die Bürger einziehen, und gilt dann wieder", VorDemErstenTaktRuhtDiePause);
        yield return ("Würfeltafel: Die Ergebnisse passen in jedes Bild", ErgebnisPasstInsBild);
        yield return ("Würfeltafel: Meier, Pasch, Augen", Benennung);
        yield return ("Würfeltafel: Würfe erst, wenn die Reihenfolge feststeht; Plätze und Augen wie der Kern", ZeilenErstWennDieReihenfolgeFeststeht);
        yield return ("Würfeltafel: Leiste folgt dem Setzen", LeisteFolgtDemSetzen);
        yield return ("Würfeltafel: Rivalen setzen nach kurzer Pause", TaktSetztNachDerPause);
    }
}
