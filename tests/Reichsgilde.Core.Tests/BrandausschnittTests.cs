using Reichsgilde;
using Band = Reichsgilde.Brandausschnitt.Band;

/// <summary>Ruß an den Häuserzeilen, soweit er ohne Godot rechnet: der Ausschnitt eines Hauses aus dem gemeinsamen Strohnetz des Abschnitts.</summary>
static class BrandausschnittTests
{
    // Drei Häuser in einem Netz, je zwei Dreiecke mit vier eigenen Ecken (0–3, 4–7, 8–11)
    static readonly int[] Zeile = { 0, 1, 2, 0, 2, 3, 4, 5, 6, 4, 6, 7, 8, 9, 10, 8, 10, 11 };

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Brandausschnitt: nur das mittlere Haus, Ecken neu ab 0, jede Ecke einmal", () =>
        {
            var (index, quelle) = Brandausschnitt.Dreiecke(Zeile, new Band(6, 6));
            Pruefe.Gleich("0,1,2,0,2,3", string.Join(",", index));
            Pruefe.Gleich("4,5,6,7", string.Join(",", quelle));
        }),
        ("Brandausschnitt: die Bänder aller Häuser ergeben zusammen genau das ganze Netz", () =>
        {
            var zurueck = new List<int>();
            foreach (var von in new[] { 0, 6, 12 })
            {
                var (index, quelle) = Brandausschnitt.Dreiecke(Zeile, new Band(von, 6));
                zurueck.AddRange(index.Select(i => quelle[i])); // auch der Umlauf der Dreiecke bleibt
            }
            Pruefe.Gleich(string.Join(",", Zeile), string.Join(",", zurueck));
        }),
        ("Brandausschnitt: ein Dreieck mit einer Fransenecke fällt weg, seine freien Ecken auch", () =>
        {
            var (index, quelle) = Brandausschnitt.Dreiecke(Zeile, new Band(6, 6), ecke => ecke == 7);
            Pruefe.Gleich("0,1,2", string.Join(",", index));
            Pruefe.Gleich("4,5,6", string.Join(",", quelle));
            Pruefe.Gleich(0, Brandausschnitt.Dreiecke(Zeile, new Band(6, 6), _ => true).Index.Length);
        }),
        ("Brandausschnitt: ohne Stroh oder außerhalb des Netzes kommt nichts, nie das Dach eines anderen Hauses", () =>
        {
            foreach (var band in new[] { new Band(0, 0), new Band(-3, 6), new Band(15, 6), new Band(18, 3), new Band(1, 3), new Band(0, 4) })
                Pruefe.Gleich(0, Brandausschnitt.Dreiecke(Zeile, band).Index.Length, band.ToString());
        }),
    };
}
