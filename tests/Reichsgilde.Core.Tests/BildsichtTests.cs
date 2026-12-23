using Reichsgilde;

/// <summary>
/// Bildsicht (game/scripts/Bildsicht.cs): Figuren dicht vor der freien Kamera lagen außerhalb des Sichtkastens der nachgezogenen Spielkamera und
/// verschwanden (versehrte Figuren der Prüfhilfe-Reihe in der VAT-Stufe und im Skelett). Außerdem die Sichtlinien-Prüfung für die Standortwahl.
/// </summary>
static class BildsichtTests
{
    // Kasten der Spielkamera: nur die Fläche z in [-10, 10], alle anderen Richtungen weit offen (genügt für den Fall).
    static readonly Sichtebene[] Kasten =
    {
        new(0, 0, 1, 10), new(0, 0, -1, 10), new(1, 0, 0, 500), new(-1, 0, 0, 500), new(0, 1, 0, 500), new(0, -1, 0, 500),
    };

    // Kegel der freien Kamera, etwa um (0, 1, 30): z in [28, 32]
    static readonly Sichtebene[] Frei =
    {
        new(0, 0, 1, 32), new(0, 0, -1, -28), new(1, 0, 0, 500), new(-1, 0, 0, 500), new(0, 1, 0, 500), new(0, -1, 0, 500),
    };

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Bildsicht: Figur außerhalb des Spielkamera-Kastens, aber im Kegel der freien Kamera, ist im Bild", () =>
        {
            Pruefe.Wahr(!Bildsicht.Innen(Kasten, 0, 0, 30, 2f), "der Kasten allein verwirft die Figur (das war der Fehler)");
            Pruefe.Wahr(Bildsicht.ImBild(Kasten, Frei, 0, 0, 30, 2f), "mit dem Kegel der freien Kamera bleibt sie im Bild");
        });
        yield return ("Bildsicht: ohne freie Kamera zählt nur der Kasten (nie mehr als vorher, nie weniger)", () =>
        {
            Pruefe.Wahr(Bildsicht.ImBild(Kasten, ReadOnlySpan<Sichtebene>.Empty, 0, 0, 5, 2f), "im Kasten");
            Pruefe.Wahr(!Bildsicht.ImBild(Kasten, ReadOnlySpan<Sichtebene>.Empty, 0, 0, 30, 2f), "außerhalb, keine freie Kamera");
            Pruefe.Wahr(!Bildsicht.ImBild(Kasten, Frei, 0, 0, 100, 2f), "weder noch");
        });
        yield return ("Sichtlinie: Haus, Zaun und Pfosten stören, Beet und niedriges Zeug nicht", () =>
        {
            var haus = new SichtHindernis(5, 0, 1, 0, 0, 1, 2, 2, 0, 7);            // 7 m hoch bei x = 5
            var zaun = new SichtHindernis(0, 3, 1, 0, 0, 1, 1, 0.05f, 0, 1.0f);     // 1 m hoch bei z = 3
            var pfosten = new SichtHindernis(-3, 0, 1, 0, 0, 1, 0.15f, 0.15f, 0, 3, true);
            var beet = new SichtHindernis(0, -3, 1, 0, 0, 1, 1, 1, 0, 0.2f);
            // Kamera 1,3 m hoch bei (10, 0) blickt zu den Füßen bei (0, 0, 0,1): das Haus steht auf der Linie
            Pruefe.Gleich(0, Bildsicht.ErstesHindernis(new[] { haus }, (10, 1.3f, 0), (0, 0.1f, 0), 0.5f), "Haus auf der Linie");
            // Kamera 8 m hoch über dem 7-m-Haus: die Linie läuft darüber und trifft es erst bei den Füßen nicht
            Pruefe.Gleich(-1, Bildsicht.ErstesHindernis(new[] { haus }, (9, 8f, 0), (9, 0.1f, 0), 0.5f), "Sichtlinie neben dem Haus, nicht darüber");
            // Zaun vor den Beinen: von (0, 1,3, 8) zu den Füßen bei (0, 0,1, 0), der Zaun bei z = 3 ist höher als die Linie dort (0,5 m)
            Pruefe.Gleich(0, Bildsicht.ErstesHindernis(new[] { zaun }, (0, 1.3f, 8), (0, 0.1f, 0), 0.3f), "Zaun vor den Beinen");
            Pruefe.Gleich(0, Bildsicht.ErstesHindernis(new[] { pfosten }, (-3, 1.3f, 8), (-3, 0.9f, 0), 0.3f), "Pfosten auf der Linie");
            Pruefe.Gleich(-1, Bildsicht.ErstesHindernis(new[] { beet }, (0, 1.3f, -8), (0, 0.1f, 0), 0.3f), "Beet verdeckt nichts");
        });
        yield return ("Sichtlinie: seitlicher Abstand zählt (Pfosten knapp neben der Linie stört, weit daneben nicht)", () =>
        {
            var pfosten = new SichtHindernis(1.0f, 0, 1, 0, 0, 1, 0.15f, 0.15f, 0, 3, true);
            Pruefe.Gleich(0, Bildsicht.ErstesHindernis(new[] { pfosten }, (0, 1.3f, 8), (0, 0.9f, -2), 1.0f), "1 m daneben bei 1 m Abstand verlangt");
            Pruefe.Gleich(-1, Bildsicht.ErstesHindernis(new[] { pfosten }, (0, 1.3f, 8), (0, 0.9f, -2), 0.5f), "mit nur 0,5 m verlangt frei");
        });
    }
}
