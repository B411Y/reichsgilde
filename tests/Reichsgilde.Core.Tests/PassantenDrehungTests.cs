using static Reichsgilde.Passantenspur;

/// <summary>Fuß beim Ausweichen (G-4, 20.12.2026): begrenzte Ausweichdrehung und Drehrate der gehenden Figur.</summary>
static class PassantenDrehungTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Passanten: Ausweichwinkel höchstens etwa 10 Grad, kein Winkel im Stand", () =>
        {
            Pruefe.Ungefaehr(MathF.Atan2(0.05f, 1f), Ausweichwinkel(1f, 0.05f), 1e-6);
            Pruefe.Gleich(AusweichwinkelMax, Ausweichwinkel(1f, 0.6f));
            Pruefe.Gleich(-AusweichwinkelMax, Ausweichwinkel(1f, -0.6f));
            Pruefe.Gleich(0f, Ausweichwinkel(0f, 0.3f));
        }),
        ("Passanten: Drehrate begrenzt, kürzester Weg über ±180 Grad, kleine Wechsel sofort", () =>
        {
            Pruefe.Ungefaehr(0.05, Drehen(0f, 0.05f, 1f / 30), 1e-6);                     // klein: ganz
            Pruefe.Ungefaehr(DrehRate / 30, Drehen(0f, 1f, 1f / 30), 1e-6);               // groß: höchstens die Rate
            Pruefe.Ungefaehr(3.1f + DrehRate / 30, Drehen(3.1f, -3.1f, 1f / 30), 1e-5);   // über ±π: kurzer Weg
            Pruefe.Gleich(0.5f, Drehen(0.5f, 2f, 0f));                                    // Pause: keine Drehung
        }),
    };
}
