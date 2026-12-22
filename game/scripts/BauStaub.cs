namespace Reichsgilde;

// Reine Darstellung. Jeder Platz im Vorrat startet alle 24 Sekunden eine neue Wolke, die
// Plätze sind gleichmäßig versetzt. Die Wolke entsteht oben (an der Bauhöhe, die die
// Stadtansicht beim Start vorgibt), bleibt dort, treibt langsam, sinkt leicht und löst sich
// über den Rest ihres Lebens auf. Nur Baustellennummer, Platz und Durchgang bestimmen die
// Bahn; der Kern wird nicht gelesen.
//
// S2-8: Zwei Drittel der Plätze gehören fest zu einer Teilfläche (Raster von etwa 3 m samt
// Ecken und Vorderkante) und treiben nur kurz; so bleibt jede Stelle der Baustelle bedeckt.
// Vom übrigen Drittel zieht die Hälfte frei in alle Richtungen, die andere füllt den Rohbau und die Flanken
// unter der Schnittkante (Runde 10). Die Teilflächen bilden Kuppen und Täler (Kuppe).
internal static class BauStaub
{
    public const double Dauer = 24;

    // Grundplätze nach Fläche samt Gerüst (A in m²): Hoch max(32, ⌈0,60·A⌉), Ultra max(44, ⌈0,82·A⌉), ohne Obergrenze.
    public const int MindestHoch = 32;
    public const int MindestUltra = 44;
    public const double JeQuadratmeterHoch = 0.60;
    public const double JeQuadratmeterUltra = 0.82;

    // S2-13: Staub schon ab Niedrig. Stufe 0 Niedrig, 1 Mittel, 2 Hoch, 3 Ultra. Unter Hoch weniger, dafür größere Wolken
    // und gröbere Teilflächen; die Deckung bleibt (Fläche je Wolke wächst mit dem Quadrat der Größe).
    public const int MindestNiedrig = 18;
    public const int MindestMittel = 24;
    public const double JeQuadratmeterNiedrig = 0.30;
    public const double JeQuadratmeterMittel = 0.42;

    private static double Faktor(int stufe) => stufe switch
    {
        <= 0 => JeQuadratmeterNiedrig, 1 => JeQuadratmeterMittel, 2 => JeQuadratmeterHoch, _ => JeQuadratmeterUltra
    };

    public static int Plaetze(bool ultra, float breite, float tiefe) => Plaetze(ultra ? 3 : 2, breite, tiefe);

    public static int Plaetze(int stufe, float breite, float tiefe)
    {
        double flaeche = (double)breite * tiefe;
        // Runden vor dem Aufrunden: 0,6·120 darf nicht durch Gleitkomma zu 73 werden.
        int n = (int)Math.Ceiling(Math.Round(Faktor(stufe) * flaeche, 4));
        int mindest = stufe switch { <= 0 => MindestNiedrig, 1 => MindestMittel, 2 => MindestHoch, _ => MindestUltra };
        return Math.Max(mindest, n);
    }

    // Größe der Wolken und Teilflächen je Stufe: ab Hoch 1, darunter so viel größer, wie die Zahl kleiner ist.
    public static float Groesse(int stufe) => stufe >= 2 ? 1f : (float)Math.Sqrt(JeQuadratmeterHoch / Faktor(stufe));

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
    public static (int X, int Z) Raster(float breite, float tiefe, int stufe = 2) =>
        (Math.Max(1, (int)MathF.Round(breite / (Zelle * Groesse(stufe)))), Math.Max(1, (int)MathF.Round(tiefe / (Zelle * Groesse(stufe)))));

    // Mitte der Teilfläche eines Gruppenplatzes und Kantenlängen der Zelle.
    public static (float X, float Z, float Breite, float Tiefe) ZellMitte(int platz, float breite, float tiefe, int stufe = 2)
    {
        var (nx, nz) = Raster(breite, tiefe, stufe);
        int zelle = Teilflaeche(platz, breite, tiefe, stufe);
        float zx = (breite + 2 * Rand) / nx, zz = (tiefe + 2 * Rand) / nz;
        return (-breite / 2 - Rand + zx * (zelle % nx + 0.5f), -tiefe / 2 - Rand + zz * (zelle / nx + 0.5f), zx, zz);
    }

    // Gehört der Platz zu einer Teilfläche (zwei von drei)?
    public static bool Gruppe(int platz) => platz % 3 != 2;

    // Teilfläche fest je Platz: die Gruppenplätze laufen der Reihe nach durch das Raster.
    public static int Teilflaeche(int platz, float breite, float tiefe, int stufe = 2)
    {
        var (nx, nz) = Raster(breite, tiefe, stufe);
        int g = platz / 3 * 2 + platz % 3;
        return g % (nx * nz);
    }

    // S2-8 Runde 10: Jeder sechste Platz füllt den Rohbau unter der Schnittkante und die Flanken (Füllung),
    // statt nur eine Schicht über dem Gerüst zu bilden.
    public static bool Fuellung(int platz) => platz % 6 == 5;

    // Randzellen schieben ihre Wolken bis so weit nach außen: unregelmäßiger Umriss statt Rechteck.
    public const float AussenSchub = 0.8f;

    // Kuppenfeld: Jede Teilfläche hebt und senkt ihre neuen Wolken langsam (Periode in Sekunden), Nachbarn versetzt.
    // So entstehen Kuppen und Täler statt einer glatten Oberseite.
    public const double KuppenPeriode = 70;

    public static float Kuppe(int nummer, int zelle, double sekunden)
    {
        uint w = unchecked((uint)nummer * 0x9E3779B1u + (uint)zelle * 0x85EBCA77u);
        w = unchecked((w ^ (w >> 15)) * 0x2C1B3C6Du);
        w ^= w >> 12;
        float phase = (w >> 8) / 16777216f * MathF.Tau;
        return 0.5f + 0.5f * MathF.Sin(phase + (float)(sekunden % KuppenPeriode / KuppenPeriode) * MathF.Tau);
    }

    // Y ist der Abstand zur Bauhöhe bei der Entstehung (bei Füllung negativ, unter dem Schnitt). Hell: Helligkeit der Wolke
    // (±18 %, Täler dunkler). Unten: Füllwolke, die Ansicht hebt sie über den Boden.
    public readonly record struct Flug(int Runde, float X, float Y, float Z, float Radius, float Deckung, float Hell, bool Unten = false);

    public static Flug Bahn(int nummer, int platz, int anzahl, double sekunden, float breite, float tiefe, int stufe = 2)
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

        float g = Groesse(stufe);
        float sx, sz, wegMass, pendelMass, anfang, grund, wachsen, hebt, hell;
        bool gruppe = Gruppe(platz), unten = !gruppe && Fuellung(platz);
        if (gruppe)
        {
            // Teilfläche: Start in der eigenen Zelle, kurze Drift. Die Wolken einer Zelle wechseln reihum durch ihre vier
            // Viertel. Die Höhe folgt dem Kuppenfeld zur Geburt: Kuppen hoch und groß, Täler tief, kleiner und dunkler.
            var (mx, mz, zx, zz) = ZellMitte(platz, breite, tiefe, stufe);
            var (nx, nz) = Raster(breite, tiefe, stufe);
            int zelle = Teilflaeche(platz, breite, tiefe, stufe);
            int glied = (platz / 3 * 2 + platz % 3) / (nx * nz);
            int viertel = (glied + runde) & 3;
            sx = mx + ((viertel & 1) - 0.5f) * zx * 0.5f + (Wurf() - 0.5f) * zx * 0.5f;
            sz = mz + ((viertel >> 1) - 0.5f) * zz * 0.5f + (Wurf() - 0.5f) * zz * 0.5f;
            // Randzellen ragen unterschiedlich weit hinaus.
            int ix = zelle % nx, iz = zelle / nx;
            float schub = AussenSchub * Wurf();
            if (ix == 0) sx -= schub; else if (ix == nx - 1) sx += schub;
            if (iz == 0) sz -= schub; else if (iz == nz - 1) sz += schub;
            // Geburtszeit exakt aus der Runde (fest je Durchgang, ohne Rundungsfehler über t).
            float k = Kuppe(nummer, zelle, (runde - (double)platz / anzahl - (nummer * 0.61803398875 % 1)) * Dauer);
            // Am Rand eher Kuppen: der Staub verdeckt dort Pfosten und Laufsteg des Gerüsts, statt dass sie vor ihm stehen.
            if (ix == 0 || iz == 0 || ix == nx - 1 || iz == nz - 1) k = 0.45f + 0.55f * k;
            wegMass = 0.3f + 0.5f * Wurf();
            pendelMass = 0.2f + 0.3f * Wurf();
            // Täler bleiben dicht über dem Schnitt (Deckung vor Relief; Messung Runde 10), die Tiefe zeigt die Farbe.
            anfang = 0.4f + 1.3f * k + 0.3f * Wurf();
            grund = 1.2f + 0.5f * k;
            wachsen = 0.6f + 0.5f * Wurf();
            hebt = 0.7f;
            hell = (Wurf() - 0.5f) * 0.20f + (k - 0.5f) * 0.16f;
        }
        else if (unten)
        {
            // Füllung: an den Flanken vor der Wand oder im Inneren, unter der Schnittkante; kaum Drift.
            float seite = Wurf();
            if (seite < 0.55f)
            {
                // Zwischen Wand und Gerüst (die Fläche schließt das Gerüst ein): vor der Fassade, nicht hinter ihr.
                float laengs = Wurf() - 0.5f, ein = -0.3f + 0.8f * Wurf();
                int s4 = (int)(seite / 0.55f * 4) & 3;
                sx = s4 < 2 ? laengs * breite * 0.9f : (s4 == 2 ? -1 : 1) * (breite / 2 - ein);
                sz = s4 >= 2 ? laengs * tiefe * 0.9f : (s4 == 0 ? -1 : 1) * (tiefe / 2 - ein);
            }
            else
            {
                sx = (Wurf() - 0.5f) * breite * 0.7f;
                sz = (Wurf() - 0.5f) * tiefe * 0.7f;
            }
            wegMass = 0.2f + 0.3f * Wurf();
            pendelMass = 0.15f + 0.2f * Wurf();
            anfang = -(0.3f + 2.0f * Wurf());
            grund = 1.0f + 0.4f * Wurf();
            wachsen = 0.3f;
            hebt = 0.3f;
            hell = (Wurf() - 0.5f) * 0.20f - 0.06f;
        }
        else
        {
            // Start irgendwo über der Fläche, Zugrichtung frei gewürfelt, kurzes Pendeln.
            sx = (Wurf() - 0.5f) * breite * 0.9f;
            sz = (Wurf() - 0.5f) * tiefe * 0.9f;
            wegMass = 1.2f + 2.2f * Wurf();
            pendelMass = 0.4f + 0.7f * Wurf();
            anfang = 1.0f + 0.6f * Wurf();
            grund = 0.9f;
            wachsen = 0.7f + 0.6f * Wurf();
            hebt = 0.7f;
            hell = (Wurf() - 0.5f) * 0.24f;
        }
        float winkel = Wurf() * MathF.Tau;
        float x = MathF.Cos(winkel), z = MathF.Sin(winkel);
        float lauf = 1 - (1 - t) * (1 - t);
        float weg = wegMass * lauf;
        float pendel = pendelMass * MathF.Sin(Wurf() * MathF.Tau + t * 2.5f * MathF.PI);
        // Kurz nach dem Entstehen noch ein Stück hoch, dann sinkt die Wolke langsam.
        float steigt = hebt * Math.Clamp(t / 0.25f, 0, 1);
        float hoehe = anfang + steigt - (0.9f + 0.8f * Wurf()) * t * t;
        float radius = (grund + wachsen * lauf) * g;
        // Entsteht schnell, bleibt eine Weile dicht und löst sich dann sehr langsam auf.
        float aus = Math.Clamp((t - 0.25f) / 0.75f, 0, 1);
        float deckung = Math.Min(1, 12 * t) * (1 - aus * aus * (3 - 2 * aus));
        return new(runde, sx + x * weg - z * pendel, hoehe, sz + z * weg + x * pendel, radius, deckung, Math.Clamp(hell, -0.18f, 0.18f), unten);
    }
}
