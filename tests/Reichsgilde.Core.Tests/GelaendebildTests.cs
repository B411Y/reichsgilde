using Reichsgilde;

static class GelaendebildTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Böschung: beide Dreiecke, Diagonale, Außenkante und höherer Boden", () =>
        {
            var n = new Gelaendebild.Boeschung(-5, 2, new float[,] { { 1, 5 }, { 3, 9 } });
            Pruefe.Gleich(4f, n.Hoehe(-4.25f, 2.25f, 0));
            Pruefe.Gleich(5f, n.Hoehe(-4.75f, 2.75f, 0));
            Pruefe.Gleich(5f, n.Hoehe(-4.5f, 2.5f, 0));
            Pruefe.Gleich(7f, n.Hoehe(-4.5f, 2.5f, 7));
            Pruefe.Gleich(-2f, n.Hoehe(-4, 2.5f, -2));
            Pruefe.Gleich(-2f, n.Hoehe(-5.01f, 2, -2));
        }),
        ("Fundament: gedrehte Platte, stetiger Tritt vor Kante und Ecke", () =>
        {
            var f = new Gelaendebild.Fundament(0, 0, 2, 4, 1, 0, 1);
            Pruefe.Gleich(1f, f.Tritt(4, 2, 0));
            Pruefe.Ungefaehr(0.5, f.Tritt(0, -2.4f, 0), 1e-5);
            Pruefe.Ungefaehr(0.5, f.Tritt(4.24f, 2.32f, 0), 1e-5);
            Pruefe.Gleich(0f, f.Tritt(0, 3, 0));
            Pruefe.Gleich(2f, f.Tritt(0, 0, 2));
            for (int k = 0; k < 100; k++)
            {
                float x = 3.9f + k * 0.01f;
                float ab = f.Tritt(x, 0, 0) - f.Tritt(x + 0.01f, 0, 0);
                Pruefe.Wahr(ab is >= 0 and < 0.019f, "kein Sprung am Rand");
            }
        }),
        ("Hangweg: Ebene ohne Tabelle, Anstieg, Gefälle und Schritttakt", () =>
        {
            Hangweg? weg = null;
            Hangweg.Anfuegen(ref weg, 0, 10, 0);
            Pruefe.Wahr(weg is null, "ebener Weg");
            Hangweg.Anfuegen(ref weg, 10, 20, 2);
            Hangweg.Anfuegen(ref weg, 20, 30, -2);
            Hangweg.Anfuegen(ref weg, 30, 30, 1);
            Pruefe.Ungefaehr(34.2, weg!.Dauer, 1e-5);
            Pruefe.Ungefaehr(10, weg.Bei(10 / weg.Dauer).Anteil * 30, 1e-5);
            Pruefe.Ungefaehr(20, weg.Bei(23 / weg.Dauer).Anteil * 30, 1e-5);
            Pruefe.Gleich(1f, weg.Bei(1).Anteil);
            foreach (var (zeit, faktor) in new[] { (5, 1.0), (15, 1 / 1.3), (25, 1 / 1.12) })
            {
                var hier = weg.Bei(zeit / weg.Dauer);
                var dann = weg.Bei((zeit + 1) / weg.Dauer);
                Pruefe.Ungefaehr(faktor, (dann.Anteil - hier.Anteil) * 30, 1e-5);
                Pruefe.Ungefaehr(faktor, hier.Tempo * 30 / weg.Dauer, 1e-5);
            }
            Hangweg.Anfuegen(ref weg, 30, 31, 5);
            Pruefe.Ungefaehr(36.2, weg!.Dauer, 1e-5);
        }),
        ("Grasbüschel: nur jenseits der Randsteine, gemaltes Pflaster aussparen", () =>
        {
            foreach (float d in new[] { -0.32f, 0, 0.18f, 0.71f }) Pruefe.Gleich(0f, Gelaendebild.PflasterChance(d));
            Pruefe.Gleich(0.9f, Gelaendebild.PflasterChance(0.45f));
            Pruefe.Wahr(Gelaendebild.Wiesensaum(0.4f, 0), "gemalte Naturböden");
            Pruefe.Wahr(!Gelaendebild.Wiesensaum(0.4f, 0.6f), "Pflasterfläche");
        }),
        ("Kartenrand: positive und negative Höhen in alle vier Ecken fortsetzen, Innenwerte erhalten", () =>
        {
            var h = new float[36];
            h[14] = -12; h[15] = 4; h[20] = 6; h[21] = 58;
            Gelaendebild.RandFortsetzen(h, 6, 2, 2, 3, 3);
            for (int j = 0; j < 6; j++)
                for (int i = 0; i < 6; i++)
                    Pruefe.Gleich(j < 3 ? (i < 3 ? -12f : 4f) : (i < 3 ? 6f : 58f), h[j * 6 + i]);
        }),
    };
}
