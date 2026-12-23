using Reichsgilde;

/// <summary>Achselglättung der Stadtkleidung (game/scripts/KleiderGlaettung.cs) an einem Tuch aus zwei Flächen mit geteilten Nahtecken.</summary>
static class KleiderGlaettungTests
{
    private const int Knochen = 6, Kopf = 3, Breite = 4;

    private static void Wahr(bool ok, string was) { if (!ok) throw new Exception(was); }

    private sealed record Tuch(int[][] Punkt, float[][] Wert, float[] Anteil, int[][] Nachbarn, SortedSet<int> Rand);

    // Zwei Gitter aus 5 x 5 Ecken teilen sich die Spalte x = 4, ihre Ecken dort liegen doppelt.
    private static Tuch Bauen()
    {
        var lage = new (float X, float Y, float Z)[2][];
        var index = new int[2][];
        for (int i = 0; i < 2; i++)
        {
            lage[i] = Enumerable.Range(0, 25).Select(j => ((i * 4 + j % 5) * .01f, j / 5 * .01f, (j * 7 + i * 3) % 5 * (j % 5 is 0 or 4 ? 0 : .002f))).ToArray();
            index[i] = Enumerable.Range(0, 16).SelectMany(q => { int e = q / 4 * 5 + q % 4; return new[] { e, e + 1, e + 5, e + 1, e + 6, e + 5 }; }).ToArray();
        }
        var (punkt, erste) = KleiderGlaettung.Verschmelzen(lage);
        var (nachbarn, rand) = KleiderGlaettung.Nachbarschaft(erste.Count, punkt, index);
        var wert = erste.Select((e, p) =>
        {
            var (x, y, z) = lage[e.Flaeche][e.Ecke];
            var w = new float[Kopf + Knochen];
            (w[0], w[1], w[2]) = (x, y, z);
            w[Kopf + p % Knochen] = .7f;
            w[Kopf + (p + 2) % Knochen] = .3f;
            return w;
        }).ToArray();
        var anteil = erste.Select(e => lage[e.Flaeche][e.Ecke].X is > .015f and < .065f ? 1f : 0f).ToArray();
        return new(punkt, wert, anteil, nachbarn, rand);
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Achselglättung: Gewichte ergeben je Ecke eins, auch bei mehr Knochen als Plätzen", () =>
        {
            var t = Bauen();
            KleiderGlaettung.Mitteln(t.Wert, t.Nachbarn, t.Anteil, 4);
            Wahr(t.Wert.Any(w => w.Skip(Kopf).Count(g => g > 0) > Breite), "Probe mischt nicht genug Knochen");
            foreach (var w in t.Wert)
            {
                var (knochen, gewichte) = KleiderGlaettung.Binden(w, Kopf, Breite);
                Wahr(knochen.Length == Breite && gewichte.Length == Breite, "Falsche Zahl von Gewichten");
                Wahr(Math.Abs(gewichte.Sum() - 1) < 1e-5, $"Gewichtssumme {gewichte.Sum()}");
                Wahr(gewichte.All(g => g >= 0), "Negatives Gewicht");
            }
        }),
        ("Achselglättung: geteilte Nahtecken bleiben ein Punkt, der Stoff reißt nicht auf", () =>
        {
            var t = Bauen();
            Wahr(t.Wert.Length == 45, $"{t.Wert.Length} Punkte statt 45");
            for (int z = 0; z < 5; z++)
            {
                int p = t.Punkt[0][z * 5 + 4];
                Wahr(p == t.Punkt[1][z * 5], $"Naht in Zeile {z} nicht zusammengefasst");
                Wahr(t.Nachbarn[p].Any(q => t.Punkt[0].Contains(q) && !t.Punkt[1].Contains(q))
                    && t.Nachbarn[p].Any(q => t.Punkt[1].Contains(q) && !t.Punkt[0].Contains(q)), "Nahtpunkt sieht nur eine Seite");
                Wahr(t.Rand.Contains(p) == z is 0 or 4, "Innere Naht gilt als offener Rand");
            }
        }),
        ("Achselglättung: Falten werden flacher, Punkte ohne Anteil bleiben liegen", () =>
        {
            var t = Bauen();
            var vorher = t.Wert.Select(w => (float[])w.Clone()).ToArray();
            double Falten(float[][] wert) => Enumerable.Range(0, wert.Length).Where(p => t.Anteil[p] > 0)
                .Sum(p => Math.Abs(wert[p][2] - t.Nachbarn[p].Average(q => wert[q][2])));
            double alt = Falten(t.Wert);
            KleiderGlaettung.Mitteln(t.Wert, t.Nachbarn, t.Anteil, 4);
            Wahr(Falten(t.Wert) < .5 * alt, $"Falten {Falten(t.Wert)} statt unter {.5 * alt}");
            for (int p = 0; p < vorher.Length; p++)
                if (t.Anteil[p] == 0) Wahr(vorher[p].SequenceEqual(t.Wert[p]), $"Punkt {p} ohne Anteil verschoben");
        }),
    };
}
