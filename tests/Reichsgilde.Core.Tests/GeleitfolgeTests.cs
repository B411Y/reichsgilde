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

        yield return ("Geleitfolge: In der Kurve (Zugtier 60° eingeschlagen) steht der Begleiter weiter außen, quer zur Deichsel, nicht zum Tier", () =>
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

        yield return ("Geleitfolge: Ein kleiner Ruck (unter Losgehen, 15 cm) bewegt den stehenden Begleiter nicht, er schaut in Fahrtrichtung", () =>
        {
            var s = new Geleitfolge.Stand(0, 0, 0.5f, false, 0);
            var n = Geleitfolge.Schritt(s, 0, -0.15f, 0, 2f, 1f / 60);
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
            var s = new Geleitfolge.Stand(0, 0, 0, true, 1.5f);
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

        yield return ("Geleitfolge: Im Zeitraffer bleibt er so nah am Karren wie bei Tempo 1 (Prüfer 22.12.2026: 22 m Rückstand bei Tempo 8)", () =>
        {
            // Alle drei Karrenarten; das Höchsttempo kommt wie im Spiel aus dem Weg des Zugpunkts, nicht aus dem gedeckelten Tempo der Räder (Prüfer Runde 2: 17 m bei Tempo 32)
            foreach (var bilder in new[] { 60, 20 })
                foreach (var raffer in new[] { 1f, 2f, 4f, 8f, 16f, 32f })
                foreach (var art in new[] { 0.8f, 1.0f, 1.3f })
                {
                    var (s, dt, v) = (new Geleitfolge.Stand(0, 0, 0, false, 0), 1f / bilder, art * raffer);
                    var weit = 0f;
                    for (var i = 1; i <= 10 * bilder; i++)
                    {
                        s = Geleitfolge.Schritt(s, 0, v * i * dt, 0, Geleitfolge.Hoechst(v * dt, dt, raffer), dt, false, raffer);
                        weit = Math.Max(weit, v * i * dt - s.Z);
                    }
                    if (weit > 0.9f) throw new Exception($"{art} m/s, Tempo {raffer} bei {bilder} Bildern: {weit:F1} m zurück");
                    Nah(s.Tempo / raffer, art, 0.05f, $"Gangtakt bei Tempo {raffer}");
                }
        });

        yield return ("Geleitfolge: Pause (0 s) ändert nichts außer dem Tempo", () =>
        {
            var s = new Geleitfolge.Stand(1, 2, 0.3f, true, 1);
            var n = Geleitfolge.Schritt(s, 5, 5, 0, 2, 0);
            if (n != s with { Tempo = 0 }) throw new Exception("verändert");
        });

        yield return ("Geleitfolge: Neben den Holmen hält er den Seitenabstand, auch wenn er nachhängt und den Bogen abkürzt", () =>
        {
            // Deichsel nach +Z, Zugpunkt (0, 0), Holme bis 3 m zurück; rechts ist +X
            var (x, z) = Geleitfolge.Freihalten(0.6f, -1.5f, 0, 0, 0, 1, 1, 1.0f, -3f, 0.6f);
            Nah(x, 1.0f, 1e-4f, "hinausgerückt"); Nah(z, -1.5f, 1e-4f, "längs gleich");
            var (x2, _) = Geleitfolge.Freihalten(1.3f, -1.5f, 0, 0, 0, 1, 1, 1.0f, -3f, 0.6f);
            Nah(x2, 1.3f, 1e-6f, "weit genug: unverändert");
            var (x3, _) = Geleitfolge.Freihalten(0.6f, -4f, 0, 0, 0, 1, 1, 1.0f, -3f, 0.6f);
            Nah(x3, 0.6f, 1e-6f, "hinter den Holmen: unverändert");
            var (x4, _) = Geleitfolge.Freihalten(-0.6f, -1.5f, 0, 0, 0, 1, -1, 1.0f, -3f, 0.6f);
            Nah(x4, -1.0f, 1e-4f, "linke Seite");
        });

        yield return ("Geleitfolge: Anfahren ohne Temposprung (höchstens Beschleunigung × Zeit je Bild)", () =>
        {
            var s = new Geleitfolge.Stand(0, 0, 0, false, 0);
            var dt = 1f / 60;
            var alt = 0f;
            for (var i = 0; i < 120; i++)
            {
                s = Geleitfolge.Schritt(s, 0, 3, 0, 1.5f, dt);
                if (s.Tempo - alt > Geleitfolge.Beschleunigung * dt + 1e-4f) throw new Exception($"Bild {i}: {alt} → {s.Tempo}");
                alt = s.Tempo;
            }
        });

        yield return ("Geleitfolge: Holt er seinen Platz in der Kurve ein, bleibt er nicht stehen, sondern geht langsamer weiter", () =>
        {
            var s = new Geleitfolge.Stand(0, 0, 0, true, 1.2f);
            var dt = 1f / 60;
            // der Platz ist nur 4 cm voraus und läuft mit 0,8 m/s weiter
            var stand = 0;
            for (var i = 0; i < 60; i++)
            {
                s = Geleitfolge.Schritt(s, 0, s.Z + 0.04f + 0.8f * dt, 0, 1.5f, dt);
                if (!s.Geht) stand++;
            }
            if (stand > 3) throw new Exception($"{stand} Bilder stehen geblieben");
        });

        yield return ("Geleitfolge: Beim Rangieren (halten) bleibt er stehen und schaut nach vorn, auch wenn der Platz hinter ihm liegt", () =>
        {
            var s = new Geleitfolge.Stand(0, 0, 0.4f, false, 0); // steht schon (Auslaufen: eigener Test)
            for (var i = 0; i < 60; i++) s = Geleitfolge.Schritt(s, 0, -2f, 0, 1.5f, 1f / 60, halten: true);
            Nah(s.X, 0, 1e-6f, "x"); Nah(s.Z, 0, 1e-6f, "z");
            if (s.Geht) throw new Exception("geht");
            Nah(s.Blick, 0, 1e-3f, "Blick nach vorn");
        });

        yield return ("Geleitfolge: Beginnt das Rangieren im Gehen, läuft er geradeaus aus statt schlagartig zu stehen", () =>
        {
            var s = new Geleitfolge.Stand(0, 0, 0, true, 1.4f);
            var dt = 1f / 60;
            var alt = s.Tempo;
            for (var i = 0; i < 60; i++)
            {
                s = Geleitfolge.Schritt(s, 0, -2f, 0, 1.5f, dt, halten: true);
                if (alt - s.Tempo > Geleitfolge.Beschleunigung * dt + 1e-4f) throw new Exception($"Bild {i}: {alt} → {s.Tempo}");
                alt = s.Tempo;
            }
            if (s.Geht || s.Tempo > 0) throw new Exception("steht nach 1 s noch nicht");
            if (s.Z <= 0.3f) throw new Exception($"kein Auslaufen nach vorn ({s.Z} m)");
        });
    }
}
