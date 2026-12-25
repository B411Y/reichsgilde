using System.Numerics;
using Reichsgilde;

/// <summary>
/// Gehende neben fahrenden Wagen (25.12.2026): Sie bleiben in ihrer Spur, wenn die reicht, stehen ruhig, springen nicht am Rand des Marktpflasters, und ein Sonderwagen erscheint nicht vor
/// jemandem, dessen Weg gleich in seine Bahn abbiegt. Reine Rechnung ohne Godot, fester Durchgang ohne Zufall.
/// </summary>
static class KarrenbegegnungTests
{
    const float Bild = 1f / 15;

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Karrenbegegnung: Schaltet der Raum neben ihr in einem Bild um, rückt sie hinüber, statt zu springen", () =>
        {
            foreach (var (spiel, hoechstens) in new[] { (1f, 0.11f), (4f, 0.41f) })
            {
                var (quer, weitest, bilder) = (2.4f, 0f, 0);
                for (; quer > 1f && bilder < 60; bilder++)
                {
                    var neu = Passantenspur.Gleiten(1f, quer, 1.3f * spiel, Bild);
                    (weitest, quer) = (Math.Max(weitest, quer - neu), neu);
                }
                Pruefe.Wahr(weitest <= hoechstens && bilder * Bild * spiel <= 1.1f, $"Tempo {spiel}: höchstens {weitest:0.00} m je Bild, nach {bilder} Bildern drüben");
            }
        });
    }
}
