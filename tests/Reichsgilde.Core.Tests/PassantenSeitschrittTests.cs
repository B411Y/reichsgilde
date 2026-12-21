using static Reichsgilde.Passantenspur;

/// <summary>
/// Seitlich ausweichen ohne Gleiten (FF-1, Nutzer 21.12.2026): Der seitliche Versatz wächst höchstens so schnell, wie die Figur unter ihrem schon gedrehten
/// Winkel schräg gehen kann (<c>Passantenspur.SeitSchritt</c>); erst drehen, dann zur Seite.
/// </summary>
static class PassantenSeitschrittTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Passanten Seitschritt: ungedreht nur der Anlauf (etwa 5°), gedreht bis zum Höchstwinkel", () =>
        {
            var dt = 1f / 60;
            Pruefe.Ungefaehr(MathF.Max(SeitKriechen, 1.3f * MathF.Tan(SeitAnlauf)) * dt, SeitSchritt(0, 1, 1.3f, 0, dt), 1e-6);
            Pruefe.Ungefaehr(1.3f * MathF.Tan(AusweichwinkelMax) * dt, SeitSchritt(0, 1, 1.3f, AusweichwinkelMax, dt), 1e-6);
            Pruefe.Ungefaehr(-1.3f * MathF.Tan(AusweichwinkelMax) * dt, SeitSchritt(0, -1, 1.3f, -AusweichwinkelMax, dt), 1e-6);
        }),
        ("Passanten Seitschritt: in die andere Richtung gedreht zählt nur der Anlauf", () =>
        {
            var dt = 1f / 60;
            Pruefe.Ungefaehr(MathF.Max(SeitKriechen, 1.3f * MathF.Tan(SeitAnlauf)) * dt, SeitSchritt(0, 1, 1.3f, -AusweichwinkelMax, dt), 1e-6);
        }),
        ("Passanten Seitschritt: fast stehend nur Trippeln, das Ziel wird nicht überschritten, Pause ändert nichts", () =>
        {
            Pruefe.Ungefaehr(SeitKriechen * 0.1f, SeitSchritt(0, 1, 0, 0, 0.1f), 1e-6);
            Pruefe.Gleich(0.01f, SeitSchritt(0, 0.01f, 1.3f, AusweichwinkelMax, 1f));
            Pruefe.Gleich(0.3f, SeitSchritt(0.3f, 1, 1.3f, 0, 0));
        }),
        ("Passanten Seitschritt: mit nachlaufender Drehung bleibt der Schräglauf unter dem Höchstwinkel (kein Seitgleiten)", () =>
        {
            // Ein Bild: Drehung folgt dem Seittempo (Drehrate), Seitversatz folgt der Drehung – wie in der Darstellung.
            var dt = 1f / 60;
            var (seitlich, winkel) = (0f, 0f);
            for (var i = 0; i < 180; i++)
            {
                var neu = SeitSchritt(seitlich, 0.6f, 1.3f, winkel, dt);
                var rate = (neu - seitlich) / dt;
                var schraeg = MathF.Atan2(rate, 1.3f);
                if (MathF.Abs(schraeg) > MathF.Max(MathF.Abs(winkel) + SeitAnlauf, MathF.Atan2(SeitKriechen, 1.3f)) + 1e-4f) throw new Exception($"Bild {i}: Weg {schraeg} gegen Blick {winkel}");
                winkel = Drehen(winkel, Ausweichwinkel(1.3f, rate), dt);
                seitlich = neu;
            }
            Pruefe.Ungefaehr(0.6, seitlich, 1e-3);
        }),
        ("Passanten Seitschritt: vor dem Karren mindestens das Notschritt-Tempo", () =>
        {
            Pruefe.Ungefaehr(KarrenSeitMindestens * 0.1f, SeitSchritt(0, 1, 1.3f, 0, 0.1f, KarrenSeitMindestens), 1e-6);
        }),
    };
}
