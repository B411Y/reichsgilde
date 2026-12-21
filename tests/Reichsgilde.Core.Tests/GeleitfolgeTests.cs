using Reichsgilde;

/// <summary>
/// Begleiter am Karren (Bildprüfung 21.12.2026, <c>Geleitfolge</c>): Platz neben der Deichsel und in Kurven weiter außen; eigener Weg mit Blick und Takt
/// danach; beim Zurücksetzen erst umdrehen, nicht rückwärts gleiten; kleine Rucke gleicht er nicht aus.
/// </summary>
static class GeleitfolgeTests
{
    static void Nah(float a, float b, float eps, string was)
    {
        if (MathF.Abs(a - b) > eps) throw new Exception($"{was}: {a} statt {b}");
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Geleitfolge: Geradeaus liegt der Platz wie bisher 1,08 m seitlich und längs an der Deichsel", () =>
        {
            var (x, z) = Geleitfolge.Platz(0, 0, 0, 1, 0, 1, 1, 1.08f, -1.5f);
            Nah(x, 1.08f, 1e-4f, "rechts x");
            Nah(z, -1.5f, 1e-4f, "längs z");
            var (lx, _) = Geleitfolge.Platz(0, 0, 0, 1, 0, 1, -1, 1.08f, -1.5f);
            Nah(lx, -1.08f, 1e-4f, "links x");
        });

        yield return ("Geleitfolge: In der Kurve (Kasten 60° geknickt) steht der Begleiter weiter außen, quer zur Deichsel, nicht zum Kasten", () =>
        {
            var w = MathF.PI / 3;
            var (x, z) = Geleitfolge.Platz(0, 0, 0, 1, MathF.Sin(w), MathF.Cos(w), 1, 1.08f, -1.5f);
            Nah(z, -1.5f, 1e-4f, "längs bleibt an der Deichsel");
            Nah(x, 1.08f + Geleitfolge.KurvenZuschlag * MathF.Sin(w), 1e-4f, "seitlich mit Zuschlag");
        });

        yield return ("Geleitfolge: Der Platz folgt der Deichselrichtung (gedreht um 90°)", () =>
        {
            var (x, z) = Geleitfolge.Platz(10, 5, 1, 0, 1, 0, 1, 1f, -2f); // Deichsel zeigt nach +X: rechts ist −Z
            Nah(x, 8f, 1e-4f, "x");
            Nah(z, 4f, 1e-4f, "z");
        });

        yield return ("Geleitfolge: Ein kleiner Ruck (unter Losgehen) bewegt den stehenden Begleiter nicht, er schaut in Fahrtrichtung", () =>
        {
            var s = new Geleitfolge.Stand(0, 0, 0.5f, false, 0);
            var n = Geleitfolge.Schritt(s, 0, -0.3f, 0, 2f, 1f / 60);
            Nah(n.X, 0, 1e-6f, "x"); Nah(n.Z, 0, 1e-6f, "z");
            if (n.Geht || n.Tempo != 0) throw new Exception("geht los");
            if (MathF.Abs(n.Blick) >= 0.5f) throw new Exception("dreht nicht zur Fahrtrichtung");
        });

        yield return ("Geleitfolge: Beim Zurücksetzen dreht er sich erst um und geht dann vorwärts hin (kein Rückwärtsgleiten)", () =>
        {
            var s = new Geleitfolge.Stand(0, 0, 0, false, 0); // schaut nach +Z
            var dt = 1f / 60;
            var erster = Geleitfolge.Schritt(s, 0, -2.85f, 0, 2f, dt);
            if (erster.Tempo != 0) throw new Exception($"gleitet rückwärts mit {erster.Tempo} m/s");
            s = erster;
            for (var i = 0; i < 600; i++)
            {
                var alt = s;
                s = Geleitfolge.Schritt(s, 0, -2.85f, 0, 2f, dt);
                if (s.Tempo > 0)
                {
                    // Bewegung höchstens 90° neben dem Blick: Er geht vorwärts.
                    var (dx, dz) = (s.X - alt.X, s.Z - alt.Z);
                    var vorwaerts = dx * MathF.Sin(s.Blick) + dz * MathF.Cos(s.Blick);
                    if (vorwaerts <= 0) throw new Exception($"Schritt {i}: geht rückwärts");
                }
            }
            Nah(s.Z, -2.85f, 0.1f, "angekommen");
        });

        yield return ("Geleitfolge: Das Tempo ist der eigene Weg je Sekunde, höchstens das Höchsttempo", () =>
        {
            var s = new Geleitfolge.Stand(0, 0, 0, true, 1);
            var n = Geleitfolge.Schritt(s, 0, 5, 0, 1.5f, 0.1f);
            Nah(n.Z, 0.15f, 1e-4f, "Weg");
            Nah(n.Tempo, 1.5f, 1e-4f, "Tempo");
        });

        yield return ("Geleitfolge: Folgt er einem gleichmäßig fahrenden Platz, geht er im Takt des Karrens (kein Gleiten)", () =>
        {
            var s = new Geleitfolge.Stand(0, 0, 0, false, 0);
            var dt = 1f / 60;
            for (var i = 1; i <= 600; i++) s = Geleitfolge.Schritt(s, 0, 1.2f * i * dt, 0, 1.8f, dt);
            Nah(s.Tempo, 1.2f, 0.02f, "Tempo wie der Karren");
            if (1.2f * 600 * dt - s.Z > 0.6f) throw new Exception($"hängt {1.2f * 600 * dt - s.Z} m zurück");
        });

        yield return ("Geleitfolge: Pause (0 s) ändert nichts außer dem Tempo", () =>
        {
            var s = new Geleitfolge.Stand(1, 2, 0.3f, true, 1);
            var n = Geleitfolge.Schritt(s, 5, 5, 0, 2, 0);
            if (n != s with { Tempo = 0 }) throw new Exception("verändert");
        });
    }
}
