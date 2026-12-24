using Reichsgilde;

/// <summary>
/// Strömungsfeld beim An- und Ablegen (Stadtansicht.Stroemungsfeld.cs): Die Abkürzungen – nur Hindernisse im Band, Land aus der vorigen Rechnung – müssen Byte für Byte
/// dasselbe Bild ergeben wie die volle Rechnung mit allen Hindernissen und Bodenhöhen.
/// </summary>
static class StroemungsfeldTests
{
    /// <summary>Ein gewundener Lauf mit wechselnder Breite.</summary>
    private static List<Stroemungsfeld.Punkt> Lauf(float x, float z, float breite, int punkte, float bogen)
    {
        var liste = new List<Stroemungsfeld.Punkt>();
        for (var i = 0; i < punkte; i++)
        {
            var w = bogen * MathF.Sin(i * 0.35f);
            liste.Add(new(x, z, MathF.Sin(w), MathF.Cos(w), breite * (1f + 0.2f * MathF.Sin(i * 0.7f)), 0f));
            x += 6 * MathF.Sin(w); z += 6 * MathF.Cos(w);
        }
        return liste;
    }

    private static float Boden(float x, float z) => MathF.Sin(x * 0.21f) * MathF.Cos(z * 0.17f) > 0.93f ? 0.5f : -2f; // ein paar Inseln

    private static Stroemungsfeld Rechnen(List<Stroemungsfeld.Punkt> lauf, IReadOnlyList<Stroemungsfeld.Hindernis> hindernisse, bool[]? land = null) =>
        Stroemungsfeld.Rechnen(new Stroemungsfeld.Eingabe
        {
            Mittellinie = lauf, Tempo = 0.8f, Hindernisse = hindernisse, Zelle = 0.5f, Land = land, Boden = land is null ? Boden : null,
            Kai = (x, z) => Math.Clamp(1f - MathF.Abs(z - 40f) / 8f, 0f, 1f),
        })!;

    private static void Gleich(Stroemungsfeld a, Stroemungsfeld b, string wo)
    {
        Pruefe.Wahr(a.Breite == b.Breite && a.Hoehe == b.Hoehe && a.X0 == b.X0 && a.Z0 == b.Z0 && a.Zelle == b.Zelle && a.Skala == b.Skala, $"{wo}: Raster");
        Pruefe.Wahr(a.Bilder.AsSpan().SequenceEqual(b.Bilder), $"{wo}: Bild");
        Pruefe.Wahr(a.Zahlen == b.Zahlen, $"{wo}: Zahlen");
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Strömungsfeld: Hindernisse außerhalb des Bandes wegzulassen und das Land wiederzuverwenden ändert kein Byte", () =>
        {
            var wuerfel = new Random(4711);
            var (behalten, weggelassen) = (0, 0);
            foreach (var (breite, bogen) in new[] { (5f, 0.9f), (14f, 0.5f), (40f, 0.2f) })
            {
                var lauf = Lauf(-20, -30, breite, 30, bogen);
                var ohne = Rechnen(lauf, Array.Empty<Stroemungsfeld.Hindernis>());
                Pruefe.Wahr(breite < 14 || ohne.Land.Contains(true), "Der Test braucht Inseln");
                for (var n = 0; n < 12; n++)
                {
                    // rings um den Lauf verstreut, viele knapp neben dem Rand
                    var alle = Enumerable.Range(0, 14).Select(_ =>
                    {
                        var p = lauf[wuerfel.Next(lauf.Count)];
                        var quer = (wuerfel.NextSingle() * 2 - 1) * (breite / 2 + 14);
                        return new Stroemungsfeld.Hindernis(p.X + p.RichtungZ * quer, p.Z - p.RichtungX * quer, 0.4f + wuerfel.NextSingle() * 2, 1 + wuerfel.NextSingle() * 5);
                    }).ToList();
                    var nah = Stroemungsfeld.ImBand(lauf, 1.15f, 0.5f, alle);
                    behalten += nah.Count;
                    weggelassen += alle.Count - nah.Count;
                    var voll = Rechnen(lauf, alle);
                    Gleich(voll, Rechnen(lauf, nah), $"Breite {breite}, Lauf {n}, nur im Band");
                    Gleich(voll, Rechnen(lauf, nah, ohne.Land), $"Breite {breite}, Lauf {n}, Land wiederverwendet");
                }
            }
            Pruefe.Wahr(behalten > 50 && weggelassen > 50, $"Beides muss vorkommen ({behalten} behalten, {weggelassen} weggelassen)");
        }),

        ("Strömungsfeld: ein Kahn am Hafen zählt für den Fluss, nicht für den Bach nebenan", () =>
        {
            var fluss = Lauf(0, 0, 40, 30, 0.1f);
            var bach = Lauf(120, 0, 5, 30, 0.1f);
            var kahn = new[] { new Stroemungsfeld.Hindernis(16, 60, 1.4f, 4f) };
            Pruefe.Gleich(1, Stroemungsfeld.ImBand(fluss, 1.15f, 1f, kahn).Count);
            Pruefe.Gleich(0, Stroemungsfeld.ImBand(bach, 1.15f, 0.5f, kahn).Count);
        }),
    };
}
