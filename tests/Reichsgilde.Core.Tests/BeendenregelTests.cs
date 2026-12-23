using Reichsgilde;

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
    };

    private static void Pruefe(bool ist, bool soll)
    {
        if (ist != soll) throw new Exception($"erwartet {soll}, ist {ist}");
    }
}
