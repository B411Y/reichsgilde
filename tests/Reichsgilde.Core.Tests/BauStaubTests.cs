namespace Reichsgilde.Core.Tests;

static class BauStaubTests
{
    // Nummer 0 und Platz 0: der Durchgang beginnt bei Sekunde 0, die Phase ist 0.
    static BauStaub.Flug Bei(double s) => BauStaub.Bahn(0, 0, BauStaub.PlaetzeHoch, s, 8, 10);

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Arbeitsstaub entsteht: unsichtbar am Anfang, nach wenigen Sekunden dicht, über der Bauhöhe", () =>
        {
            Pruefe.Gleich(0f, Bei(0).Deckung);
            Pruefe.Gleich(true, Bei(0.1 * BauStaub.Dauer).Deckung > 0.9f);
            for (int i = 0; i < 20; i++)
                Pruefe.Gleich(true, BauStaub.Bahn(3, i, 28, 5 + i * 1.3, 8, 10).Y > -0.5f);
            Pruefe.Gleich(true, Bei(0.1 * BauStaub.Dauer).Y > 0.9f);
        });
        yield return ("Arbeitsstaub altert: wird größer, sinkt langsam und treibt weiter", () =>
        {
            var jung = Bei(0.1 * BauStaub.Dauer);
            var alt = Bei(0.8 * BauStaub.Dauer);
            Pruefe.Gleich(true, alt.Radius > jung.Radius);
            Pruefe.Gleich(true, alt.Y < jung.Y);
            Pruefe.Gleich(true, Math.Abs(alt.X - jung.X) + Math.Abs(alt.Z - jung.Z) > 0.5f);
            // Sinken statt Schweben: der Abstand wird kleiner, nie schlagartig.
            Pruefe.Gleich(true, Bei(0.5 * BauStaub.Dauer).Y > alt.Y);
        });
        yield return ("Arbeitsstaub löst sich über den Rest des Lebens langsam auf und ist vor dem Neustart weg", () =>
        {
            float vorher = Bei(0.25 * BauStaub.Dauer).Deckung;
            for (double a = 0.3; a < 1; a += 0.05)
            {
                float jetzt = Bei(a * BauStaub.Dauer).Deckung;
                Pruefe.Gleich(true, jetzt <= vorher + 0.0001f);
                // Jeder Schritt ändert die Deckung nur um einen kleinen Teil.
                Pruefe.Gleich(true, vorher - jetzt < 0.25f);
                vorher = jetzt;
            }
            Pruefe.Gleich(true, Bei(BauStaub.Dauer - 0.01).Deckung < 0.001f);
            Pruefe.Gleich(0f, Bei(BauStaub.Dauer).Deckung);
            Pruefe.Gleich(1, Bei(BauStaub.Dauer).Runde);
        });
        yield return ("Arbeitsstaub: Hoch hat mindestens 15 Wolken zugleich, Ultra mehr", () =>
        {
            int Sichtbar(int anzahl, double s)
            {
                int n = 0;
                for (int i = 0; i < anzahl; i++)
                    if (BauStaub.Bahn(3, i, anzahl, s, 8, 10).Deckung > 0.15f) n++;
                return n;
            }
            for (int s = 0; s < 120; s++)
            {
                int hoch = Sichtbar(BauStaub.PlaetzeHoch, s * 1.7);
                int ultra = Sichtbar(BauStaub.PlaetzeUltra, s * 1.7);
                Pruefe.Gleich(true, hoch >= 15 && hoch <= BauStaub.PlaetzeHoch);
                Pruefe.Gleich(true, ultra > hoch);
            }
        });
        yield return ("Arbeitsstaub hängt an der Baustelle und zieht in alle vier Quadranten", () =>
        {
            var a = BauStaub.Bahn(9, 0, 28, 3, 8, 10);
            Pruefe.Gleich(true, a != BauStaub.Bahn(7, 0, 28, 3, 8, 10));
            Pruefe.Gleich(true, a != BauStaub.Bahn(9, 1, 28, 3, 8, 10));
            var richtungen = new HashSet<(int, int)>();
            for (int i = 0; i < 64; i++)
            {
                var b = BauStaub.Bahn(9, 0, 28, 3 + BauStaub.Dauer * i, 8, 10);
                richtungen.Add((Math.Sign(b.X), Math.Sign(b.Z)));
            }
            Pruefe.Gleich(4, richtungen.Count);
            Pruefe.Gleich(a, BauStaub.Bahn(9, 0, 28, 3, 8, 10));
            // Der Anfang liegt über der Fläche.
            var anfang = Bei(0.2);
            Pruefe.Gleich(true, Math.Abs(anfang.X) < 8 * 0.5f && Math.Abs(anfang.Z) < 10 * 0.5f);
        });
    }
}
