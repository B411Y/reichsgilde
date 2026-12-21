using Reichsgilde;

static class SchildpendelTests
{
    static bool Nah(float a, float b) => Math.Abs(a - b) < 0.001f;

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Schildpendel: Windstille und leichter Wind lassen das Schild ruhig", () =>
        {
            Pruefe.Wahr(Schildpendel.Ausschlag(0f) == 0f, "Windstille");
            Pruefe.Wahr(Schildpendel.Ausschlag(0.2f) == 0f, "leichter Wind");
            Pruefe.Wahr(Schildpendel.Winkel(0.1f, 1f) == 0f, "Winkel ruhig");
        }),
        ("Schildpendel: windig etwa ±4 Grad, Sturm etwa ±8 Grad", () =>
        {
            Pruefe.Wahr(Nah(Schildpendel.Ausschlag(0.5f), 4f), "windig");
            Pruefe.Wahr(Nah(Schildpendel.Ausschlag(1f), 8f), "Sturm");
            Pruefe.Wahr(Nah(Schildpendel.Ausschlag(0.75f), 6f), "Gewitter dazwischen");
            Pruefe.Wahr(Nah(Schildpendel.Winkel(1f, -1f), -8f), "Gegenrichtung");
        }),
        ("Schildpendel: wächst mit dem Wind, begrenzt, Schwingung wird gekappt", () =>
        {
            var davor = -1f;
            for (var w = 0f; w <= 1.001f; w += 0.05f)
            {
                var a = Schildpendel.Ausschlag(w);
                Pruefe.Wahr(a >= davor, "nie fallend");
                davor = a;
            }
            Pruefe.Wahr(Schildpendel.Ausschlag(3f) == 8f, "über 1 gedeckelt");
            Pruefe.Wahr(Schildpendel.Winkel(1f, 5f) == 8f, "Schwingung gekappt");
        }),
    };
}
