namespace Reichsgilde;

/// <summary>Ein Schritt von Fuß zu Fuß. Eine volle Schleife enthält zwei Schritte.</summary>
internal readonly record struct PassantenGang(float Schritt, float Dauer, float Stuetzende,
    float Armschwung, float Neigung, float Kippen, float Hub)
{
    internal float Tempo => 2 * Schritt / Dauer;
    internal double Fortschritt(double meter, float massstab) => meter / (2 * Schritt * massstab);

    // Gleiche Nummer auch nach Neuladen und beim Wechsel der Detailstufe.
    internal static int Wahl(int nummer)
    {
        uint x = unchecked((uint)nummer * 2654435761u);
        return (int)((x ^ (x >> 16)) % 3);
    }

    // Art wie ProbeArten. Stufe 20 in Modellmetern, Ork und Oger im Arbeitsrig.
    // 0 = Bestand, 1 = gemächlich, 2 = zügig. Neigung und Kippen in Grad.
    internal static PassantenGang Profil(int art, int gang)
    {
        (float tempo, float dauer, float kurz, float weit, float last, float takt) = art switch
        {
            0 => (1.233341f, 32/30f, .78f, 1.09f, 1f, 1f),
            1 => (1.109679f, 1f, .79f, 1.10f, .95f, 1f),
            2 => (1.213f, 40/30f, .71f, .92f, 1.26f, 1.02f),
            3 => (1.258f, 40/30f, .66f, .90f, 1.42f, 1.10f),
            4 => (.671384f, 32/30f, .80f, 1.07f, 1.28f, .96f),
            5 => (.572889f, 1f, .82f, 1.09f, 1.18f, .96f),
            6 => (1.343291f, 32/30f, .84f, 1.08f, .68f, 1.02f),
            7 => (1.263831f, 1f, .83f, 1.09f, .65f, 1.02f),
            8 => (.557415f, 32/30f, .82f, 1.12f, .81f, .82f),
            9 => (.466799f, 1f, .84f, 1.13f, .79f, .82f),
            _ => throw new System.ArgumentOutOfRangeException(nameof(art))
        };
        float schritt = tempo * dauer / 2;
        return gang switch
        {
            0 => new(schritt, dauer, art is 2 or 3 ? .535f : .59f, 0, 0, 0, 0),
            1 => new(schritt * kurz, dauer * takt * 1.16f, .63f, -6, -1.5f, 1.3f * last, -.005f),
            2 => new(schritt * weit, dauer * takt * .86f, .565f, 6, 5 * last, -.8f * last, .019f / last),
            _ => throw new System.ArgumentOutOfRangeException(nameof(gang))
        };
    }

    // Gehen der großen Männer hat zwei verschieden schnelle Standbeine.
    // Bis zur nächsten Lastübernahme läuft der alte Clip etwa 4 % schneller
    // bzw. langsamer. Der mittlere Takt und sämtliche Posen bleiben erhalten.
    internal static double Abspielphase(int art, int gang, double p)
    {
        if (gang != 0 || art is not (2 or 3)) return p;
        double u = (p + .94) % 1;
        double korrektur = (.25 - System.Math.Abs(u - .5)) * (art == 2 ? .041 : .039);
        // Innerhalb jeder Stützphase verlangsamt sich das Abrollen zur Mitte.
        korrektur += (art == 2 ? .0024 : .0034) * System.Math.Sin(4 * System.Math.PI * (p - .35));
        return (p + korrektur + 1) % 1;
    }

    // Zweimal dieselbe Zeitabbildung, um einen halben Umlauf versetzt.
    // Die Stützphase endet in der Quellpose beim Abheben der Zehen.
    internal float Quellphase(float phase, float abheben)
    {
        float s = System.MathF.Sin(4 * System.MathF.PI * phase);
        float t = System.MathF.Sin(4 * System.MathF.PI * Stuetzende);
        return phase + (abheben - Stuetzende) * s / t;
    }

    // Die Weltposition bleibt unter Last konstant. Nur im Schwung wechselt
    // der Fuß weich zur nächsten Spurmarke. Die Ableitung ist an beiden Enden null.
    internal float Vorschub(float phase)
    {
        float u = System.Math.Clamp((phase - Stuetzende) / (1 - Stuetzende), 0, 1);
        return 2 * Schritt * (.28f - phase + u * u * (3 - 2 * u));
    }
}