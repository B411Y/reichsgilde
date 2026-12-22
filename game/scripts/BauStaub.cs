namespace Reichsgilde;

// Reine Darstellung. Jeder Platz im Vorrat startet alle 24 Sekunden eine neue Wolke, die
// Plätze sind gleichmäßig versetzt. Die Wolke entsteht oben (an der Bauhöhe, die die
// Stadtansicht beim Start vorgibt), bleibt dort, treibt langsam, sinkt leicht und löst sich
// über den Rest ihres Lebens auf. Nur Baustellennummer, Platz und Durchgang bestimmen die
// Bahn; der Kern wird nicht gelesen.
//
// S2-8: Zwei Drittel der Plätze gehören fest zu einer Teilfläche (Raster von etwa 3 m samt
// Ecken und Vorderkante) und treiben nur kurz; so bleibt jede Stelle der Baustelle bedeckt.
// Das übrige Drittel zieht frei in alle Richtungen.
internal static class BauStaub
{
    public const double Dauer = 24;

    // Grundplätze nach Fläche samt Gerüst (A in m²): Hoch max(32, ⌈0,60·A⌉), Ultra max(44, ⌈0,82·A⌉), ohne Obergrenze.
    public const int MindestHoch = 32;
    public const int MindestUltra = 44;
    public const double JeQuadratmeterHoch = 0.60;
    public const double JeQuadratmeterUltra = 0.82;

    public static int Plaetze(bool ultra, float breite, float tiefe)
    {
        double flaeche = (double)breite * tiefe;
        // Runden vor dem Aufrunden: 0,6·120 darf nicht durch Gleitkomma zu 73 werden.
        int n = (int)Math.Ceiling(Math.Round((ultra ? JeQuadratmeterUltra : JeQuadratmeterHoch) * flaeche, 4));
        return Math.Max(ultra ? MindestUltra : MindestHoch, n);
    }

    // Frühphase: 20 % zusätzliche Plätze bis 25 % Baufortschritt, bis 35 % weich zurückgenommen.
    // Die Grundplätze behalten ihre Phasen; der Zuschlag hat eigene.
    public static int Zuschlag(int plaetze) => (int)Math.Ceiling(plaetze * 0.2);

    public static float ZuschlagStaerke(float anteil)
    {
        float t = Math.Clamp((anteil - 0.25f) / 0.10f, 0, 1);
        return 1 - t * t * (3 - 2 * t);
    }

    // Kantenlänge einer Teilfläche in Metern.
    public const float Zelle = 3.0f;

    // Das Raster reicht über die Fläche hinaus: In der Schrägsicht decken Wolken über dem Rand die Vorderkante,
    // gleich aus welcher der vier Blickrichtungen.
    public const float Rand = 1.2f;

    // Zahl der Zellen nach der Fläche selbst; die Zellen werden um den Rand breiter.
    public static (int X, int Z) Raster(float breite, float tiefe) =>
        (Math.Max(1, (int)MathF.Round(breite / Zelle)), Math.Max(1, (int)MathF.Round(tiefe / Zelle)));

    // Mitte der Teilfläche eines Gruppenplatzes und Kantenlängen der Zelle.
    public static (float X, float Z, float Breite, float Tiefe) ZellMitte(int platz, float breite, float tiefe)
    {
        var (nx, nz) = Raster(breite, tiefe);
        int zelle = Teilflaeche(platz, breite, tiefe);
        float zx = (breite + 2 * Rand) / nx, zz = (tiefe + 2 * Rand) / nz;
        return (-breite / 2 - Rand + zx * (zelle % nx + 0.5f), -tiefe / 2 - Rand + zz * (zelle / nx + 0.5f), zx, zz);
    }

    // Gehört der Platz zu einer Teilfläche (zwei von drei)?
    public static bool Gruppe(int platz) => platz % 3 != 2;

    // Teilfläche fest je Platz: die Gruppenplätze laufen der Reihe nach durch das Raster.
    public static int Teilflaeche(int platz, float breite, float tiefe)
    {
        var (nx, nz) = Raster(breite, tiefe);
        int g = platz / 3 * 2 + platz % 3;
        return g % (nx * nz);
    }

    // Y ist der Abstand zur Bauhöhe bei der Entstehung. Hell: Helligkeit der Wolke (±12 %).
    public readonly record struct Flug(int Runde, float X, float Y, float Z, float Radius, float Deckung, float Hell);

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

        float sx, sz, wegMass, pendelMass, anfang;
        bool gruppe = Gruppe(platz);
        if (gruppe)
        {
            // Teilfläche: Start in der eigenen Zelle, kurze Drift, dicht über dem Schnitt. Die Wolken einer Zelle
            // wechseln reihum durch ihre vier Viertel (Glied der Zelle plus Durchgang), gestreut innerhalb des Viertels.
            var (mx, mz, zx, zz) = ZellMitte(platz, breite, tiefe);
            var (nx, nz) = Raster(breite, tiefe);
            int glied = (platz / 3 * 2 + platz % 3) / (nx * nz);
            int viertel = (glied + runde) & 3;
            sx = mx + ((viertel & 1) - 0.5f) * zx * 0.5f + (Wurf() - 0.5f) * zx * 0.5f;
            sz = mz + ((viertel >> 1) - 0.5f) * zz * 0.5f + (Wurf() - 0.5f) * zz * 0.5f;
            wegMass = 0.3f + 0.6f * Wurf();
            pendelMass = 0.2f + 0.3f * Wurf();
            anfang = 0.4f + 0.5f * Wurf();
        }
        else
        {
            // Start irgendwo über der Fläche, Zugrichtung frei gewürfelt, kurzes Pendeln.
            sx = (Wurf() - 0.5f) * breite * 0.9f;
            sz = (Wurf() - 0.5f) * tiefe * 0.9f;
            wegMass = 1.2f + 2.2f * Wurf();
            pendelMass = 0.4f + 0.7f * Wurf();
            anfang = 1.0f + 0.6f * Wurf();
        }
        float winkel = Wurf() * MathF.Tau;
        float x = MathF.Cos(winkel), z = MathF.Sin(winkel);
        float lauf = 1 - (1 - t) * (1 - t);
        float weg = wegMass * lauf;
        float pendel = pendelMass * MathF.Sin(Wurf() * MathF.Tau + t * 2.5f * MathF.PI);
        // Kurz nach dem Entstehen noch ein Stück hoch, dann sinkt die Wolke langsam.
        float steigt = 0.7f * Math.Clamp(t / 0.25f, 0, 1);
        float hoehe = anfang + steigt - (0.9f + 0.8f * Wurf()) * t * t;
        float radius = (gruppe ? 1.3f : 0.9f) + (0.7f + 0.6f * Wurf()) * lauf;
        // Entsteht schnell, bleibt eine Weile dicht und löst sich dann sehr langsam auf.
        float aus = Math.Clamp((t - 0.25f) / 0.75f, 0, 1);
        float deckung = Math.Min(1, 12 * t) * (1 - aus * aus * (3 - 2 * aus));
        float hell = (Wurf() - 0.5f) * 0.24f;
        return new(runde, sx + x * weg - z * pendel, hoehe, sz + z * weg + x * pendel, radius, deckung, hell);
    }
}
