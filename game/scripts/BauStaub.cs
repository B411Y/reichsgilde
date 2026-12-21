namespace Reichsgilde;

// Reine Darstellung. Jeder Platz im Vorrat startet alle acht Sekunden eine neue Wolke,
// die Plätze sind gleichmäßig versetzt. Nur die Baustellennummer, der Platz und der
// Durchgang bestimmen die Bahn; der Kern wird nicht gelesen.
internal static class BauStaub
{
    public const double Dauer = 8;

    public readonly record struct Flug(int Runde, float X, float Y, float Z, float Radius, float Deckung);

    public static Flug Bahn(int nummer, int platz, int anzahl, double sekunden, float breite, float tiefe)
    {
        double zeit = sekunden / Dauer + (double)platz / anzahl + (nummer * 0.61803398875 % 1);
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

        // Start irgendwo über der Gerüstfläche, Zugrichtung frei gewürfelt. Die Wolke treibt
        // erst schnell, dann langsamer, pendelt dabei seitlich hin und her und löst sich auf.
        float sx = (Wurf() - 0.5f) * breite * 0.8f, sz = (Wurf() - 0.5f) * tiefe * 0.8f;
        float winkel = Wurf() * MathF.Tau;
        float x = MathF.Cos(winkel), z = MathF.Sin(winkel);
        float t = Math.Min(1, alter / (0.9f + 0.08f * Wurf()));
        float lauf = 1 - (1 - t) * (1 - t);
        float weg = (2.2f + 3.0f * Wurf()) * lauf;
        float phase = Wurf() * MathF.Tau;
        float pendel = (0.8f + 1.1f * Wurf()) * MathF.Sin(phase + t * (2.2f + 1.6f * Wurf()) * MathF.PI);
        float aufstieg = 1.0f + (0.8f + 1.5f * Wurf()) * lauf;
        float radius = 0.55f + (0.85f + 0.7f * Wurf()) * lauf;
        // Schnell sichtbar, lange dicht, dann langsam aufgelöst.
        float aus = Math.Clamp((t - 0.3f) / 0.7f, 0, 1);
        float deckung = Math.Min(1, 6 * t) * (1 - aus * aus * (3 - 2 * aus));
        return new(runde, sx + x * weg - z * pendel, aufstieg, sz + z * weg + x * pendel, radius, deckung);
    }
}
