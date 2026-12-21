namespace Reichsgilde.Core.Tests;

static class BauStaubTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Arbeitsstaub steigt am Gerüst auf, wächst und verfliegt vor dem nächsten Start", () =>
        {
            BauStaub.Flug Bei(double s) => BauStaub.Bahn(0, 0, 3, s, 8, 10);
            var anfang = Bei(0);
            Pruefe.Gleich(true, Math.Abs(Math.Max(Math.Abs(anfang.X / 8), Math.Abs(anfang.Z / 10)) - 0.49f) < 0.001f);
            Pruefe.Gleich(0f, anfang.Deckung);
            Pruefe.Gleich(true, Bei(1).Deckung > Bei(4).Deckung && Bei(4).Deckung > 0);
            Pruefe.Gleich(true, Bei(4).Y > Bei(1).Y && Bei(4).Radius > Bei(1).Radius);
            Pruefe.Gleich(0f, Bei(5.9).Deckung);
            Pruefe.Gleich(0f, Bei(6).Deckung);
            Pruefe.Gleich(1, Bei(6).Runde);
        });
        yield return ("Arbeitsstaub hängt an der Baustelle und zieht in alle vier Quadranten", () =>
        {
            var a = BauStaub.Bahn(9, 0, 4, 1, 8, 10);
            Pruefe.Gleich(true, a != BauStaub.Bahn(7, 0, 4, 1, 8, 10));
            Pruefe.Gleich(true, a != BauStaub.Bahn(9, 1, 4, 1, 8, 10));
            var richtungen = new HashSet<(int, int)>();
            for (int i = 0; i < 64; i++)
            {
                var b = BauStaub.Bahn(9, 0, 4, 1 + 6 * i, 8, 10);
                richtungen.Add((Math.Sign(b.X), Math.Sign(b.Z)));
            }
            Pruefe.Gleich(4, richtungen.Count);
            Pruefe.Gleich(a, BauStaub.Bahn(9, 0, 4, 1, 8, 10));
        });
    }
}
