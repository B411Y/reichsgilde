using System.Numerics;
using Reichsgilde;

/// <summary>
/// Zwei enge Ecken dicht hintereinander (Wegbogen.Ausholen, KW-14): Versatz (Zickzack) und Kehre (U) mit 6 bis 14 m zwischen den Ecken werden gemeinsam
/// ausgeholt, ohne scharfen Knick und ohne zusätzliches Hin und Her (die Richtung dreht insgesamt nur so weit wie die beiden Ecken).
/// </summary>
static class WegbogenDoppelTests
{
    // Größter Knick (Grad) zwischen zwei aufeinanderfolgenden Wegstücken und die ganze Drehung (Summe der Beträge, Grad)
    static (double Groesster, double Summe) Knicke(Vector2[] weg)
    {
        double groesster = 0, summe = 0;
        Vector2? vorher = null;
        for (int i = 1; i < weg.Length; i++)
        {
            var d = weg[i] - weg[i - 1];
            if (d.Length() < 0.01f) continue;
            d = Vector2.Normalize(d);
            if (vorher is { } v)
            {
                var w = Math.Abs(Math.Atan2(v.X * d.Y - v.Y * d.X, Vector2.Dot(v, d))) * 180 / Math.PI;
                groesster = Math.Max(groesster, w);
                summe += w;
            }
            vorher = d;
        }
        return (groesster, summe);
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Wegbogen: Zwei enge Ecken dicht hintereinander (Versatz, Kehre) werden ohne Knick und ohne Zickzack ausgeholt", () =>
        {
            foreach (var abstand in new[] { 6f, 7f, 8f, 10f, 14f })
                foreach (var kehre in new[] { false, true })
                {
                    var ende = kehre ? -30f : 30f;
                    var roh = new[] { new Vector2(0, -30), new Vector2(0, 0), new Vector2(abstand, 0), new Vector2(abstand, ende) };
                    var weg = Wegbogen.Ausholen(roh, 9f, (_, _) => true);
                    var (groesster, summe) = Knicke(weg);
                    var name = $"{(kehre ? "Kehre" : "Versatz")} {abstand} m";
                    Pruefe.Wahr(groesster < 15, $"{name}: größter Knick {groesster:F1} Grad");
                    Pruefe.Wahr(summe < 180 + 10, $"{name}: Drehung insgesamt {summe:F0} Grad (zwei Ecken zu je 90 Grad)");
                }
        });
    }
}
