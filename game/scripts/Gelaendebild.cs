using Reichsgilde.Core.Bauen;

namespace Reichsgilde;

/// <summary>Höhen der Stadtansicht in Weltmetern. Die Simulation behält ihr eigenes Gelände.</summary>
internal static class Gelaendebild
{
    // 0,25-m-Texel der Wegeschicht: bis zu 18 cm bis zur Ecke, dazu 2 cm Rundung.
    // Randsteine liegen innerhalb der Pflasterkante. Der Schwerpunkt liegt 45 cm außerhalb.
    public static float PflasterChance(float abstand) =>
        0.9f * MathF.Max(0, 1 - MathF.Abs(abstand - 0.45f) / 0.25f);

    // Alle übrigen gemalten Nachbarn sind erlaubt. Die elf Anteile ergeben zusammen eins.
    public static bool Wiesensaum(float wiese, float pflaster) => pflaster <= 0.4f * (1 - wiese);

    /// <summary>Wo die Karte mitten in einer Kachel endet, die letzte Rasterzeile bis zur Naht fortsetzen.
    /// Auch die Punkte für die Normalen mitnehmen, ohne den Höhenvorrat der Karte zu verändern.</summary>
    public static void RandFortsetzen(float[] h, int n, int links, int oben, int rechts, int unten)
    {
        if (links <= 0 && oben <= 0 && rechts >= n - 1 && unten >= n - 1) return;
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
                if (i < links || j < oben || i > rechts || j > unten)
                    h[j * n + i] = h[Math.Clamp(j, oben, unten) * n + Math.Clamp(i, links, rechts)];
    }

    // Diagonale von links oben nach rechts unten, a/b/c/d im Uhrzeigersinn.
    public static float Dreieck(float a, float b, float c, float d, float x, float z) =>
        x >= z ? a + (b - a) * x + (c - b) * z : a + (c - d) * x + (d - a) * z;

    /// <summary>Das gezeichnete 1-m-Netz eines Erdsockels. Die Erde kann unter dem Gelände enden.</summary>
    internal sealed record Boeschung(int X, int Z, float[,] Punkte)
    {
        public int Breite => Punkte.GetLength(0);
        public int Tiefe => Punkte.GetLength(1);

        public float Hoehe(float x, float z, float boden)
        {
            x -= X;
            z -= Z;
            if (x < 0 || z < 0 || x >= Breite - 1 || z >= Tiefe - 1) return boden;
            int i = (int)x, j = (int)z;
            return MathF.Max(boden, Dreieck(Punkte[i, j], Punkte[i + 1, j], Punkte[i + 1, j + 1], Punkte[i, j + 1], x - i, z - j));
        }
    }

    /// <summary>Die Trittfläche eines Gebäudes der Karte. Ein Marktplatz am Hang hat keine: Das Pflaster liegt auf dem Gelände, alles darauf folgt ihm.</summary>
    internal static Fundament? Platte(Stadtkarte? karte, Kartengebaeude g, float halbX, float halbZ, float drehung, float hoehe, float tiefe) =>
        karte?.FolgtDemBoden(g) == true || hoehe == 0 && tiefe == 0 ? null
        : new Fundament((float)g.Punkt[0], (float)g.Punkt[1], halbX, halbZ, MathF.Sin(drehung), MathF.Cos(drehung), hoehe);

    /// <summary>Die Höhe, auf der Figuren und Karren stehen: der Boden oder die höchste Trittfläche darüber.</summary>
    internal static float FussHoehe(float x, float z, float boden, List<Fundament>? platten)
    {
        var h = boden;
        if (platten is not null)
            foreach (var platte in platten) h = MathF.Max(h, platte.Tritt(x, z, boden));
        return h;
    }

    /// <summary>Abstand zum gedrehten Rechteck. Die letzte Schrittlänge vor der Sockelkante überbrückt den Absatz.</summary>
    internal readonly record struct Fundament(float X, float Z, float HalbX, float HalbZ, float Sinus, float Kosinus, float Hoehe)
    {
        public const float Schritt = 0.8f;

        public float Tritt(float x, float z, float boden)
        {
            x -= X;
            z -= Z;
            float dx = MathF.Max(0, MathF.Abs(x * Kosinus - z * Sinus) - HalbX);
            float dz = MathF.Max(0, MathF.Abs(x * Sinus + z * Kosinus) - HalbZ);
            float d2 = dx * dx + dz * dz;
            if (d2 >= Schritt * Schritt || Hoehe <= boden) return boden;
            if (d2 == 0) return Hoehe;
            float t = MathF.Sqrt(d2) / Schritt;
            return Hoehe + (boden - Hoehe) * (t * t * (3 - 2 * t));
        }
    }
}

/// <summary>Gehzeit entlang des Pfads in Metern bei ebenem Grundtempo. Ebene Wege brauchen keine Tabelle.</summary>
internal sealed class Hangweg
{
    private Hangweg() { }

    private readonly List<(float Meter, float Zeit)> _punkte = new() { (0, 0) };
    public float Dauer => _punkte[^1].Zeit;
    public float Laenge => _punkte[^1].Meter;

    // Bergauf je Höhenmeter 1,5 zusätzliche Wegmeter, bergab 0,6. Maximal doppelte Dauer (auch an hohen Absätzen).
    public static void Anfuegen(ref Hangweg? weg, float von, float bis, float anstieg)
    {
        if (bis <= von) return;
        var zusatz = MathF.Min(bis - von, anstieg > 0 ? 1.5f * anstieg : -0.6f * anstieg);
        if (weg is null)
        {
            if (zusatz == 0) return;
            weg = new Hangweg();
            if (von > 0) weg._punkte.Add((von, von));
        }
        var dauer = weg.Dauer + (bis - von) + zusatz;
        if (dauer > weg.Dauer) weg._punkte.Add((bis, dauer));
    }

    /// <summary>Weganteil und örtliches Tempo relativ zum Mittel. Bewegung und Schritttakt lesen dasselbe Stück.</summary>
    public (float Anteil, float Tempo) Bei(float zeitanteil)
    {
        var zeit = Math.Clamp(zeitanteil, 0, 1) * Dauer;
        int a = 0, b = _punkte.Count - 1;
        while (b - a > 1)
        {
            int m = (a + b) / 2;
            if (_punkte[m].Zeit <= zeit) a = m;
            else b = m;
        }
        var (x, t) = _punkte[a];
        var (y, u) = _punkte[b];
        var tempo = (y - x) / (u - t);
        return (zeit >= Dauer ? 1 : (x + (zeit - t) * tempo) / Laenge, tempo * Dauer / Laenge);
    }
}
