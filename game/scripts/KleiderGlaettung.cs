namespace Reichsgilde;

/// <summary>Rechenteil der Achselglättung ohne Godot, damit die Tests ihn prüfen können. Angewandt wird er in KleiderAchsel.cs.</summary>
internal static class KleiderGlaettung
{
    /// <summary>Fasst geteilte Ecken an UV- und Materialnähten nach der Lage (1/50 mm) zu gemeinsamen Punkten zusammen.</summary>
    /// <returns>Je Fläche und Ecke die Punktnummer und je Punkt seine erste Ecke.</returns>
    internal static (int[][] Punkt, List<(int Flaeche, int Ecke)> Erste) Verschmelzen((float X, float Y, float Z)[][] lage)
    {
        var platz = new Dictionary<(int, int, int), int>();
        var erste = new List<(int, int)>();
        var punkt = new int[lage.Length][];
        for (int i = 0; i < lage.Length; i++)
        {
            punkt[i] = new int[lage[i].Length];
            for (int j = 0; j < lage[i].Length; j++)
            {
                var (x, y, z) = lage[i][j];
                var s = ((int)MathF.Round(x * 50000), (int)MathF.Round(y * 50000), (int)MathF.Round(z * 50000));
                if (!platz.TryGetValue(s, out int n))
                {
                    platz[s] = n = erste.Count;
                    erste.Add((i, j));
                }
                punkt[i][j] = n;
            }
        }
        return (punkt, erste);
    }

    /// <summary>Nachbarn je Punkt in fester Reihenfolge und die Punkte an offenen Kanten.</summary>
    internal static (int[][] Nachbarn, SortedSet<int> Rand) Nachbarschaft(int punkte, int[][] punkt, int[][] index)
    {
        var nachbarn = new SortedSet<int>?[punkte];
        var kanten = new Dictionary<(int, int), int>();
        for (int i = 0; i < index.Length; i++)
            for (int d = 0; d + 2 < index[i].Length; d += 3)
                for (int j = 0; j < 3; j++)
                {
                    int p = punkt[i][index[i][d + j]], q = punkt[i][index[i][d + (j + 1) % 3]];
                    if (p == q) continue;
                    var k = (Math.Min(p, q), Math.Max(p, q));
                    kanten[k] = kanten.GetValueOrDefault(k) + 1;
                    (nachbarn[p] ??= []).Add(q);
                    (nachbarn[q] ??= []).Add(p);
                }
        var rand = new SortedSet<int>();
        foreach (var (k, zahl) in kanten)
            if (zahl == 1) { rand.Add(k.Item1); rand.Add(k.Item2); }
        return (nachbarn.Select(n => n?.ToArray() ?? []).ToArray(), rand);
    }

    /// <summary>Zieht jeden Punkt mit Anteil über null zum Mittel seiner Nachbarn. Punkte ohne Anteil bleiben unberührt.</summary>
    internal static void Mitteln(float[][] wert, int[][] nachbarn, float[] anteil, int runden)
    {
        var ziele = Enumerable.Range(0, wert.Length).Where(p => anteil[p] > 0 && nachbarn[p].Length > 0).ToArray();
        for (int runde = 0; runde < runden; runde++)
        {
            var neu = ziele.Select(p =>
            {
                var w = (float[])wert[p].Clone();
                float menge = .6f * anteil[p];
                for (int k = 0; k < w.Length; k++)
                {
                    float summe = 0;
                    foreach (int q in nachbarn[p]) summe += wert[q][k];
                    w[k] += menge * (summe / nachbarn[p].Length - w[k]);
                }
                return w;
            }).ToArray();
            for (int j = 0; j < ziele.Length; j++) wert[ziele[j]] = neu[j];
        }
    }

    /// <summary>Die stärksten Knochen eines Punkts mit Gewichten, die zusammen eins ergeben.</summary>
    internal static (int[] Knochen, float[] Gewichte) Binden(float[] wert, int ab, int breite)
    {
        var beste = Enumerable.Range(0, wert.Length - ab).OrderByDescending(b => wert[ab + b]).ThenBy(b => b).Take(breite).ToArray();
        float summe = beste.Sum(b => wert[ab + b]);
        var gewichte = beste.Select(b => wert[ab + b] / summe).ToArray();
        return (beste.Select((b, k) => gewichte[k] > 0 ? b : 0).ToArray(), gewichte);
    }
}
