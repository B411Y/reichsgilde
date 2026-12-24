using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Mehrspieler;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Würfeln und Setzen der Startplätze über den <see cref="Befehlsbote"/>n: Solange die Häuser würfeln und setzen, vergeht keine Zeit. Das
/// Befehlsprotokoll muss sich trotzdem abspielen lassen, im Gleichschritt darf kein Befehl liegen bleiben, und Vorspulen hat nichts zu rechnen.
/// </summary>
static class StartreihenfolgeBoteTests
{
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()));
    static readonly Lazy<Stadtkarte> Karte = new(() => Stadtkarte.AusDatei(Datenpfad.Karte("greybox")));

    /// <summary>Der Partieaufbau kennt nur einen Menschen; weitere übernehmen einen Rivalen, bevor jemand gewürfelt hat.</summary>
    static Simulation Partie(int startwert, int menschen = 1)
    {
        var (sim, _) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = startwert },
            Daten.Value, new NeuePartie(Rivalen: 3, Wuerfeln: true), karte: Karte.Value);
        sim.Wirtschaft!.Startreihenfolge!.ZuMenschen(menschen - 1);
        return sim;
    }

    static Startreihenfolge Reihe(Simulation sim) => sim.Wirtschaft!.Startreihenfolge!;
    static string Stand(Simulation sim) => Speicherung.Speichern(sim, zeitpunkt: DateTime.UnixEpoch);

    static void Sofort(Simulation sim, Konto haus, Befehl befehl)
    {
        var e = sim.Bote.SofortAusfuehren(haus, befehl);
        Pruefe.Wahr(e.Erfolg, $"{befehl}: {e.Meldung}");
    }

    static void Auswuerfeln(Simulation sim)
    {
        while (Reihe(sim).Phase == Startphase.Wuerfeln)
            Sofort(sim, Reihe(sim).Haeuser.Last(k => Reihe(sim).IstMensch(k) && Reihe(sim).MussWerfen(k)), new StartWerfen());
    }

    /// <summary>Was als Nächstes gesetzt wird und wer den Befehl gibt (Rivalen: der erste Mensch).</summary>
    static (Konto Haus, Befehl Befehl) NaechsterZug(Simulation sim)
    {
        var dran = Reihe(sim).AmZug!;
        if (Reihe(sim).WirdGesetzt) return (sim.Wirtschaft!.Konten[0], new RivalSetzen());
        var orte = sim.Wirtschaft!.Bauen.Startorte(dran);
        return (dran, orte[orte.Count / 3]);
    }

    static void Aussetzen(Simulation sim, int hoechstens = int.MaxValue)
    {
        for (var i = 0; i < hoechstens && Reihe(sim).AmZug is not null; i++)
        {
            var (haus, befehl) = NaechsterZug(sim);
            Sofort(sim, haus, befehl);
        }
    }

    static void Ticken(Simulation sim, int minuten)
    {
        for (var i = 0; i < minuten; i++) sim.Tick();
    }

    static Befehlsprotokoll Protokoll(Simulation sim)
    {
        var protokoll = Befehlsprotokoll.AusJson(sim.Bote.AufzeichnungBeenden().AlsJson());
        Pruefe.Wahr(protokoll.IstVollstaendig, "unvollständig: " + protokoll.Luecke);
        return protokoll;
    }

    /// <summary>Der erste Startwert, bei dem das zweite Haus (auch ein Mensch) vor dem ersten setzt.</summary>
    static int ZweiterMenschZuerst()
    {
        for (var startwert = 1; startwert < 200; startwert++)
        {
            var sim = Partie(startwert, menschen: 2);
            Auswuerfeln(sim);
            var reihe = Reihe(sim).Reihenfolge.ToList();
            if (reihe.IndexOf(sim.Wirtschaft!.Konten[1]) < reihe.IndexOf(sim.Wirtschaft.Konten[0])) return startwert;
        }
        throw new Exception("Kein Startwert, bei dem das zweite Haus zuerst setzt.");
    }

    /// <summary>Zwei Rechner im Gleichschritt: Jeder reiht nur die Befehle seines Hauses ein, der andere empfängt sie; gerechnet wird in Zügen.</summary>
    static (Simulation Hier, Simulation Dort) Gleichschritt(int startwert, bool aufzeichnen)
    {
        var rechner = new[] { Partie(startwert, menschen: 2), Partie(startwert, menschen: 2) };
        foreach (var r in rechner)
        {
            if (aufzeichnen) r.Bote.AufzeichnungBeginnen();
            (r.Bote.Verzoegerung, r.Bote.SofortWennZeitSteht) = (2, false);
        }
        void Senden(Konto haus, Befehl befehl)
        {
            var konto = rechner[0].Wirtschaft!.Konten.ToList().IndexOf(haus); // 0 spielt hier, 1 dort
            var von = rechner[konto].Bote;
            var nummer = von.Einreihen(rechner[konto].Wirtschaft!.Konten[konto], befehl);
            rechner[1 - konto].Bote.Empfangen(von.Warteschlange.Single(e => e.Konto == konto && e.Nummer == nummer));
        }
        for (var zug = 0; rechner[0].Wirtschaft!.StartreihenfolgeOffen; zug++)
        {
            Pruefe.Wahr(zug < 40, "Die Befehle bleiben liegen: Das Würfeln und Setzen endet nicht.");
            var s = Reihe(rechner[0]);
            if (s.Phase == Startphase.Wuerfeln)
                foreach (var k in s.Haeuser.Where(s.IstMensch).Where(s.MussWerfen).Reverse().ToList()) Senden(k, new StartWerfen());
            else
            {
                var (haus, befehl) = NaechsterZug(rechner[0]);
                Senden(haus, befehl);
            }
            Pruefe.Wahr(rechner.All(r => r.Bote.Warteschlange.Count > 0), "nichts wirkt vor dem Zug");
            foreach (var r in rechner)
            {
                if (zug % 2 == 0) r.Tick();
                else r.Aktualisieren(0.1);
                Pruefe.Gleich(0, r.Bote.Warteschlange.Count, "mit dem Zug wirkt jeder Befehl");
                Pruefe.Gleich(0L, r.Zeit.VergangeneMinuten, "ohne dass Zeit vergeht");
            }
            Pruefe.Gleich(Zustandspruefsumme.Berechnen(rechner[0]), Zustandspruefsumme.Berechnen(rechner[1]), $"Zug {zug}");
        }
        return (rechner[0], rechner[1]);
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Startwürfeln im Befehlsprotokoll: Aufgezeichnet vor dem ersten Wurf und mitten im Setzen, spielt es sich gleich ab", () =>
        {
            foreach (var vorher in new[] { 0, 3 })
            {
                var sim = Partie(2);
                if (vorher > 0) { Auswuerfeln(sim); Aussetzen(sim, vorher); }
                sim.Bote.AufzeichnungBeginnen();
                Auswuerfeln(sim);
                Aussetzen(sim);
                Ticken(sim, 30);
                TestJson.Gleich(Stand(sim), Stand(Protokoll(sim).Abspielen()));
            }
        }),

        ("Startwürfeln im Befehlsprotokoll: Zwei Menschen – abgespielt wird in der Reihenfolge der Aufzeichnung, nicht nach dem Haus", () =>
        {
            var sim = Partie(ZweiterMenschZuerst(), menschen: 2);
            sim.Bote.AufzeichnungBeginnen();
            Auswuerfeln(sim);
            Aussetzen(sim);
            Ticken(sim, 30);
            TestJson.Gleich(Stand(sim), Stand(Protokoll(sim).Abspielen()));
        }),

        ("Startwürfeln im Befehlsprotokoll: Endet die Aufzeichnung mitten darin, endet das Abspielen dort auch", () =>
        {
            foreach (var gesetzt in new[] { 0, 3 })
            {
                var sim = Partie(ZweiterMenschZuerst(), menschen: 2);
                sim.Bote.AufzeichnungBeginnen();
                if (gesetzt > 0) Auswuerfeln(sim);
                else Sofort(sim, sim.Wirtschaft!.Konten[1], new StartWerfen()); // Haus 0 hat noch nicht geworfen
                Aussetzen(sim, gesetzt);
                var fertig = Protokoll(sim).Abspielen();
                Pruefe.Wahr(fertig.Wirtschaft!.StartreihenfolgeOffen, "noch mittendrin");
                TestJson.Gleich(Stand(sim), Stand(fertig));
            }
        }),

        ("Startwürfeln im Befehlsprotokoll: Fehlt ein Befehl, bricht das Abspielen mit einer Meldung ab, statt endlos zu warten", () =>
        {
            var sim = Partie(2);
            sim.Bote.AufzeichnungBeginnen();
            Auswuerfeln(sim);
            Aussetzen(sim);
            Ticken(sim, 5);
            var ganz = Protokoll(sim);
            foreach (var befehle in new[] { ganz.Befehle.Take(0), ganz.Befehle.SkipLast(1), ganz.Befehle.Skip(1) })
                Pruefe.WirftMitMeldung(() => (ganz with { Befehle = befehle.ToList() }).Abspielen(), "Startplätze");
        }),

        ("Startwürfeln im Gleichschritt: Mit Verzögerung wirkt ein Befehl mit dem nächsten Zug, ohne dass Zeit vergeht; beide Rechner bleiben gleich, das Protokoll auch", () =>
        {
            var (hier, dort) = Gleichschritt(ZweiterMenschZuerst(), aufzeichnen: true);
            foreach (var r in new[] { hier, dort }) Ticken(r, 30);
            Pruefe.Gleich(30L, hier.Zeit.VergangeneMinuten);
            Pruefe.Gleich(Zustandspruefsumme.Berechnen(hier), Zustandspruefsumme.Berechnen(dort));
            foreach (var r in new[] { hier, dort }) Pruefe.Gleich(Zustandspruefsumme.Berechnen(r), Zustandspruefsumme.Berechnen(Protokoll(r).Abspielen()));
        }),

        ("Startwürfeln: Vorspulen geht erst, wenn alle Häuser stehen", () =>
        {
            var sim = Partie(2);
            sim.EntwicklerErlaubt = true;
            void Abgelehnt(string wann)
            {
                var vorher = Stand(sim);
                foreach (var e in new[] { sim.Vorspulen(60), sim.VorspulenBisUhrzeit(12), sim.VorspulenBisJahresende(), sim.VorspulenBisRatssitzung() })
                    Pruefe.Wahr(!e.Erfolg && e.Meldung.Contains("alle Häuser stehen"), $"{wann}: {e.Meldung}");
                TestJson.Gleich(vorher, Stand(sim));
            }
            Abgelehnt("beim Würfeln");
            Auswuerfeln(sim);
            Aussetzen(sim, 3);
            Abgelehnt("beim Setzen");
            Aussetzen(sim);
            var danach = sim.Vorspulen(60);
            Pruefe.Wahr(danach.Erfolg && sim.Zeit.VergangeneMinuten == 60, danach.Meldung);
        }),
    };
}
