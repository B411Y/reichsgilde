namespace Reichsgilde;

/// <summary>Ein Schritt von Fuß zu Fuß. Eine volle Schleife enthält zwei Schritte.</summary>
internal readonly record struct PassantenGang(float Schritt, float Dauer, float Stuetzende,
    float Armschwung, float Neigung, float Kippen, float Hub, float Wiegen, float Kopf, float Abrollen)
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
    /// <summary>So viele gesunde Gangarten gibt es je Körper.</summary>
    internal const int Zahl = 3;

    internal static PassantenGang Profil(int art, int gang)
    {
        (float tempo, float dauer, float kurz, float weit, float last, float takt) = art switch
        {
            0 => (1.233341f, 32/30f, .78f, 1.09f, 1f, 1f),
            1 => (1.109679f, 1f, .79f, 1.10f, .95f, 1f),
            2 => (1.213f, 40/30f, .64f, .91f, 1.26f, .95f),
            3 => (1.258f, 40/30f, .60f, .88f, 1.42f, .98f),
            4 => (.671384f, 32/30f, .74f, 1.12f, 1.28f, .96f),
            5 => (.572889f, 1f, .76f, 1.13f, 1.18f, .96f),
            6 => (1.343291f, 32/30f, .77f, 1.12f, .68f, 1.02f),
            7 => (1.263831f, 1f, .76f, 1.12f, .65f, 1.02f),
            8 => (.557415f, 32/30f, .76f, 1.15f, .81f, .82f),
            9 => (.466799f, 1f, .77f, 1.16f, .79f, .82f),
            _ => throw new System.ArgumentOutOfRangeException(nameof(art))
        };
        float schritt = tempo * dauer / 2;
        // Wiegen in Modellmetern, Kopfneigung in Grad, Abrollen als
        // Faktor auf Fersenwinkel und Zehenabstoß. Menschen behalten ihre Profile.
        bool gross = art is 2 or 3;
        float seite = art switch
        {
            2 => .034f, 3 => .041f, 4 or 5 => .024f,
            6 or 7 => .016f, 8 or 9 => .018f, _ => 0
        };
        return gang switch
        {
            0 => new(schritt, dauer, art is 2 or 3 ? .535f : .59f, 0, 0, 0, 0, 0, 0, 1),
            1 when art < 2 => new(schritt * kurz, dauer * takt * 1.16f, .63f, -6, -1.5f, 1.3f * last, -.005f, 0, 0, 1),
            2 when art < 2 => new(schritt * weit, dauer * takt * .86f, .565f, 6, 5 * last, -.8f * last, .019f / last, 0, 0, 1),
            1 => new(schritt * kurz, dauer * takt * 1.16f, .63f, gross ? -7 : -9,
                gross ? -8 : -5, 2.8f * last, -.009f, seite, gross ? -6 : -4, .58f),
            2 => new(schritt * weit, dauer * takt * .86f, .565f, gross ? 15 : 12,
                gross ? 12 : 9, -1.6f * last, .021f / last, -.52f * seite, gross ? 7 : 5, 1.26f),
            _ => throw new System.ArgumentOutOfRangeException(nameof(gang))
        };
    }

    // Gehen der großen Männer hat zwei verschieden schnelle Standbeine.
    // Bis zur nächsten Lastübernahme läuft der alte Clip etwa 4 % schneller
    // bzw. langsamer. Der mittlere Takt und sämtliche Posen bleiben erhalten.
    internal static double Bestandsphase(int art, double p)
    {
        double u = (p + .94) % 1;
        double korrektur = (.25 - System.Math.Abs(u - .5)) * (art == 2 ? .041 : .039);
        // Innerhalb jeder Stützphase verlangsamt sich das Abrollen zur Mitte.
        korrektur += (art == 2 ? .0024 : .0034) * System.Math.Sin(4 * System.Math.PI * (p - .35));
        return (p + korrektur + 1) % 1;
    }

    // Vom gemessenen Ballenort bei einem Viertel der Schleife aus.
    internal float Standweg(float phase) => (.25f - phase) * 2 * Schritt;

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