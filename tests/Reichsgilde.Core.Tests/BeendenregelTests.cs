using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Zeit;

/// <summary>Wann beim Beenden nicht mehr gewartet wird (Beendenregel.cs).</summary>
static class BeendenregelTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Beenden: ohne laufende Arbeit sofort", () => Pruefe(Beendenregel.Jetzt(0, false, false, false), true)),
        ("Beenden: während des Ladens wird gewartet, höchstens 15 s", () =>
        {
            Pruefe(Beendenregel.Jetzt(14.9, true, false, true), false);
            Pruefe(Beendenregel.Jetzt(15, true, true, true), true);
        }),
        ("Beenden: Nachbacken hält im laufenden Spiel nur kurz auf (unter 0,5 s)", () =>
        {
            Pruefe(Beendenregel.Jetzt(0.3, false, true, false), false);
            Pruefe(Beendenregel.Jetzt(0.4, false, true, false), true);
            Pruefe(Beendenregel.Jetzt(10, false, true, true), false); // Wunsch beim Laden: das Nachbacken wird abgewartet
            Pruefe(Beendenregel.Nachbacken < 0.5, true);
        }),
        ("Beenden: Nach dem Wunsch steht die Zeit auch über den Jahreswechsel, der automatische Spielstand bleibt", () =>
        {
            Pruefe(JahreswechselGespeichert(wunschVor: int.MaxValue, einzug: false), true); // ohne Wunsch: gespeichert
            Pruefe(JahreswechselGespeichert(wunschVor: 3, einzug: false), false);
            Pruefe(JahreswechselGespeichert(wunschVor: 0, einzug: true), false); // der Einzug rechnet weiter, gespeichert wird trotzdem nicht
            Pruefe(Beendenregel.BildRechnen(true, false, false), false);
            Pruefe(Beendenregel.BildRechnen(true, false, true), true); // das Nachbacken wird abgewartet, also muss es auch weitergehen
            Pruefe(Beendenregel.ZeitLaeuft(true, true), true); // sonst bliebe das Laden auf dem ersten Takt stehen
        }),
    };

    /// <summary>Echte Partie, 10 Takte vor dem Jahresende gestartet und wie in Hauptszene mit den Regeln gefragt: Wurde beim Jahreswechsel gespeichert?</summary>
    private static bool JahreswechselGespeichert(int wunschVor, bool einzug)
    {
        var sim = new Simulation(zeit: new Spielzeit(Spielzeit.MinutenProTag - 10));
        var (takt, gespeichert) = (0, false);
        sim.JahrBeendet += _ => gespeichert |= Beendenregel.AutomatischSpeichern(false, false, takt >= wunschVor);
        for (; takt < 40; takt++)
            if (Beendenregel.ZeitLaeuft(takt >= wunschVor, einzug)) sim.Tick();
        return gespeichert;
    }

    private static void Pruefe(bool ist, bool soll)
    {
        if (ist != soll) throw new Exception($"erwartet {soll}, ist {ist}");
    }
}
