namespace Reichsgilde;

// Reine Darstellung. Ein Platz im Vorrat startet alle sechs Sekunden eine neue
// Wolke. Nur die Baustellennummer, der Platz und der Durchgang bestimmen die Bahn.
internal static class BauStaub
{
    public readonly record struct Flug(int Runde, float X, float Y, float Z, float Radius, float Deckung);

    public static Flug Bahn(int nummer, int platz, int anzahl, double sekunden, float breite, float tiefe)
    {
        double zeit = sekunden / 6 + (double)platz / anzahl + (nummer * 0.61803398875 % 1);
        int runde = (int)Math.Floor(zeit);
        float alter = (float)(zeit - runde);
        uint wert = unchecked((uint)nummer * 2654435761u + (uint)platz * 2246822519u + (uint)runde * 3266489917u);
        // Benachbarte Plätze und Runden dürfen keine festen Winkel zueinander haben.
        wert = unchecked((wert ^ (wert >> 16)) * 0x7feb352du);
        wert ^= wert >> 15;
        float Wurf()
        {
            wert = unchecked(wert * 1664525u + 1013904223u);
            return (wert >> 8) / 16777216f;
        }

        // Vom Gerüstrand nach außen, auch diagonal. Die seitliche Bewegung
        // klingt mit der Wolke ab. Vor dem nächsten Start bleibt eine kurze Pause.
        float winkel = Wurf() * MathF.Tau;
        float x = MathF.Cos(winkel), z = MathF.Sin(winkel);
        float rand = 0.49f / Math.Max(Math.Abs(x), Math.Abs(z));
        float t = Math.Min(1, alter / (0.75f + 0.2f * Wurf()));
        float weg = (2.8f + 2.4f * Wurf()) * t;
        float quer = (Wurf() - 0.5f) * 2.8f * MathF.Sin(MathF.PI * t);
        float aufstieg = (1.8f + 1.8f * Wurf()) * t;
        float radius = 0.28f + (0.95f + 0.7f * Wurf()) * t;
        float deckung = Math.Min(1, 7 * t) * (1 - t * t * (3 - 2 * t));
        return new(runde, x * (breite * rand + weg) - z * quer, aufstieg,
            z * (tiefe * rand + weg) + x * quer, radius, deckung);
    }
}
