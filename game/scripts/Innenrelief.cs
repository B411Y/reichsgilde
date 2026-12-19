namespace Reichsgilde;

/// <summary>Nur Ultra hat acht POM-Schritte. Die Vergleichsansicht behält die Steinmaterialien ohne Nahnetz.</summary>
internal readonly record struct Innenrelief(int Parallax, bool Pixel, bool NurPom)
{
    public const float Nah = 2.2f, Fern = 4f;
    public bool Stein => Parallax == 8 && !Pixel;
    public bool Verschieben => Stein && !NurPom;

    // Eine starre Auflage überbrückt Vertiefungen. Nur Erhebungen können sie anheben.
    public float Auflagehub(float hoehe, float tiefe, float abstand)
    {
        if (!Verschieben || hoehe <= 0.5f || abstand >= Fern) return 0;
        float t = Math.Clamp((abstand - Nah) / (Fern - Nah), 0, 1);
        return (hoehe - 0.5f) * tiefe * (1 - t * t * (3 - 2 * t));
    }
}
