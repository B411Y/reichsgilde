using Reichsgilde;

/// <summary>
/// Suchraster der Dachsuche (Stadtansicht.Voegel.cs): Es darf keine Kiste übersehen, die eine Stelle enthält, sonst säßen Vögel unter einem Dach.
/// Verglichen wird mit dem Durchsuchen aller Kisten (so rechnete die Suche vorher).
/// </summary>
static class SuchrasterTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Suchraster: findet dieselben Kisten wie das Durchsuchen aller, auch auf Rändern und bei negativen Koordinaten", () =>
        {
            var wuerfel = new Random(4711);
            var kisten = new List<(float X0, float Z0, float X1, float Z1)>();
            var raster = new Suchraster(8f);
            for (var i = 0; i < 400; i++)
            {
                var (x, z) = (wuerfel.NextSingle() * 200 - 100, wuerfel.NextSingle() * 200 - 100);
                if (i % 5 == 0) (x, z) = (MathF.Floor(x / 8) * 8, MathF.Floor(z / 8) * 8); // genau auf der Zellgrenze
                var kiste = (x, z, x + wuerfel.NextSingle() * 30, z + wuerfel.NextSingle() * 30);
                raster.Eintragen(i, kiste.Item1, kiste.Item2, kiste.Item3, kiste.Item4);
                kisten.Add(kiste);
            }
            bool Drin(int i, float x, float z) => x >= kisten[i].X0 && x <= kisten[i].X1 && z >= kisten[i].Z0 && z <= kisten[i].Z1;
            var stellen = Enumerable.Range(0, 3000).Select(_ => (X: wuerfel.NextSingle() * 260 - 130, Z: wuerfel.NextSingle() * 260 - 130))
                .Concat(kisten.Select(k => (X: k.X0, Z: k.Z0))).Concat(kisten.Select(k => (X: k.X1, Z: k.Z1)));
            foreach (var (x, z) in stellen)
            {
                var alle = Enumerable.Range(0, kisten.Count).Where(i => Drin(i, x, z)).ToList();
                var gefunden = raster.Bei(x, z).Where(i => Drin(i, x, z)).ToList();
                Pruefe.Wahr(alle.SequenceEqual(gefunden), $"Stelle {x}, {z}: {alle.Count} erwartet, {gefunden.Count} gefunden");
            }
        }),

        ("Suchraster: leer und weit weg gibt es nichts", () =>
        {
            var raster = new Suchraster(4f);
            Pruefe.Wahr(raster.Bei(0, 0).Count == 0, "leeres Raster");
            raster.Eintragen(7, 0, 0, 1, 1);
            Pruefe.Wahr(raster.Bei(0.5f, 0.5f).SequenceEqual(new[] { 7 }), "eingetragen");
            Pruefe.Wahr(raster.Bei(500, 500).Count == 0, "weit weg");
        }),
    };
}
