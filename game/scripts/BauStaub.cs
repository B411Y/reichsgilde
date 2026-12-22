namespace Reichsgilde;

// Reine Darstellung. Jeder Platz im Vorrat startet alle 24 Sekunden eine neue Wolke, die
// Plätze sind gleichmäßig versetzt. Die Wolke entsteht oben (an der Bauhöhe, die die
// Stadtansicht beim Start vorgibt), bleibt dort, treibt langsam, sinkt leicht und löst sich
// über den Rest ihres Lebens auf. Nur Baustellennummer, Platz und Durchgang bestimmen die
// Bahn; der Kern wird nicht gelesen.
internal static class BauStaub
{
    public const double Dauer = 24;
    public const int PlaetzeHoch = 44;
    public const int PlaetzeUltra = 60;

    // Die Dichte bleibt wie beim Wohnhaus der Runde 7 (Fläche samt Gerüst etwa 8,5 x 10,5 m, 44 bzw. 60 Wolken):
    // größere Gebäude bekommen entsprechend mehr Wolken, kleinere höchstens etwas weniger.
    public const float BezugFlaeche = 88f;
    public const float FaktorMin = 0.6f;
    public const float FaktorMax = 2.0f;

    public static int Plaetze(bool ultra, float breite, float tiefe) =>
        (int)MathF.Round((ultra ? PlaetzeUltra : PlaetzeHoch) * Math.Clamp(breite * tiefe / BezugFlaeche, FaktorMin, FaktorMax));

    // Y ist der Abstand zur Bauhöhe bei der Entstehung.
    public readonly record struct Flug(int Runde, float X, float Y, float Z, float Radius, float Deckung);

    public static Flug Bahn(int nummer, int platz, int anzahl, double sekunden, float breite, float tiefe)
    {
        double zeit = sekunden / Dauer + (double)platz / anzahl + (nummer * 0.61803398875 % 1);
        int runde = (int)Math.Floor(zeit);
        float t = (float)(zeit - runde);
        uint wert = unchecked((uint)nummer * 2654435761u + (uint)platz * 2246822519u + (uint)runde * 3266489917u);
        // Benachbarte Plätze und Runden dürfen keine festen Winkel zueinander haben.
        wert = unchecked((wert ^ (wert >> 16)) * 0x7feb352du);
        wert ^= wert >> 15;
        float Wurf()
        {
            wert = unchecked(wert * 1664525u + 1013904223u);
            return (wert >> 8) / 16777216f;
        }

        // Start irgendwo über der Fläche, Zugrichtung frei gewürfelt, kurzes Pendeln.
        float sx = (Wurf() - 0.5f) * breite * 0.9f, sz = (Wurf() - 0.5f) * tiefe * 0.9f;
        float winkel = Wurf() * MathF.Tau;
        float x = MathF.Cos(winkel), z = MathF.Sin(winkel);
        float lauf = 1 - (1 - t) * (1 - t);
        float weg = (1.2f + 2.2f * Wurf()) * lauf;
        float pendel = (0.4f + 0.7f * Wurf()) * MathF.Sin(Wurf() * MathF.Tau + t * 2.5f * MathF.PI);
        // Kurz nach dem Entstehen noch ein Stück hoch, dann sinkt die Wolke langsam.
        float steigt = 0.7f * Math.Clamp(t / 0.25f, 0, 1);
        float hoehe = 1.0f + 0.6f * Wurf() + steigt - (0.9f + 0.8f * Wurf()) * t * t;
        float radius = 0.9f + (0.7f + 0.6f * Wurf()) * lauf;
        // Entsteht schnell, bleibt eine Weile dicht und löst sich dann sehr langsam auf.
        float aus = Math.Clamp((t - 0.25f) / 0.75f, 0, 1);
        float deckung = Math.Min(1, 12 * t) * (1 - aus * aus * (3 - 2 * aus));
        return new(runde, sx + x * weg - z * pendel, hoehe, sz + z * weg + x * pendel, radius, deckung);
    }
}
