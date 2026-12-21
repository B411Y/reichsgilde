namespace Reichsgilde.Core.Tests;

static class BauStaubTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Arbeitsstaub steigt auf, wächst und verfliegt vor dem nächsten Start", () =>
        {
            BauStaub.Flug Bei(double s) => BauStaub.Bahn(0, 0, 9, s, 8, 10);
            Pruefe.Gleich(0f, Bei(0).Deckung);
            Pruefe.Gleich(true, Bei(1).Deckung > Bei(4).Deckung && Bei(4).Deckung > 0);
            Pruefe.Gleich(true, Bei(4).Y > Bei(1).Y && Bei(4).Radius > Bei(1).Radius);
            Pruefe.Gleich(0f, Bei(BauStaub.Dauer - 0.01).Deckung);
            Pruefe.Gleich(0f, Bei(BauStaub.Dauer).Deckung);
            Pruefe.Gleich(1, Bei(BauStaub.Dauer).Runde);
        });
        yield return ("Arbeitsstaub: auf Hoch sind sechs bis neun Wolken zugleich sichtbar, auf Ultra mehr", () =>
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
                int hoch = Sichtbar(9, s * 0.77);
                Pruefe.Gleich(true, hoch >= 6 && hoch <= 9);
                Pruefe.Gleich(true, Sichtbar(12, s * 0.77) >= 8);
            }
        });
        yield return ("Arbeitsstaub hängt an der Baustelle, startet über der Fläche und zieht in alle vier Quadranten", () =>
        {
            var a = BauStaub.Bahn(9, 0, 9, 3, 8, 10);
            Pruefe.Gleich(true, a != BauStaub.Bahn(7, 0, 9, 3, 8, 10));
            Pruefe.Gleich(true, a != BauStaub.Bahn(9, 1, 9, 3, 8, 10));
            var richtungen = new HashSet<(int, int)>();
            for (int i = 0; i < 64; i++)
            {
                var b = BauStaub.Bahn(9, 0, 9, 3 + BauStaub.Dauer * i, 8, 10);
                richtungen.Add((Math.Sign(b.X), Math.Sign(b.Z)));
            }
            Pruefe.Gleich(4, richtungen.Count);
            Pruefe.Gleich(a, BauStaub.Bahn(9, 0, 9, 3, 8, 10));
            // Der Anfang liegt über der Gerüstfläche.
            var anfang = BauStaub.Bahn(0, 0, 9, 0.2, 8, 10);
            Pruefe.Gleich(true, Math.Abs(anfang.X) < 8 * 0.5f && Math.Abs(anfang.Z) < 10 * 0.5f);
        });
    }
}
