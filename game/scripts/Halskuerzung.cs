using System.Numerics;

namespace Reichsgilde;

/// <summary>
/// Um so viel wurde der Hals eines Stadtkörpers gekürzt (Menschenfrau 16,4 mm, Elbin 11,8 mm, 27.12.2026), hier im Kopfraum der Frisuren.
/// Der Kopf sitzt dadurch tiefer, Schultern und Rücken nicht. Frisuren sind für den alten Hals geschnitten: Unterhalb des Kinns muss ihr Haar um
/// dasselbe Maß nach oben, sonst stecken Zöpfe und Längen in der Schulter. Einzige Stelle für Maße und Rechnung.
/// </summary>
/// <param name="Oben">Kinnhöhe: darüber bleibt das Haar, wie es ist.</param>
/// <param name="Unten">Kragenhöhe: ab hier gilt der ganze Hub.</param>
internal readonly record struct Halskuerzung(float Hub, float Oben, float Unten)
{
    /// <summary>Anteil des Wegs, auf dem der Verlauf an beiden Enden weich anläuft.</summary>
    private const float Anlauf = .25f;

    internal static Halskuerzung? Fuer(string koerper) => koerper switch
    {
        "m_w1" => new(.01689f, -.0666f, -.1863f),
        "e_w1" => new(.01088f, -.0659f, -.1807f),
        _ => null,
    };

    /// <summary>Hebt einen Haarpunkt (Kopfraum der Frisuren) auf die Höhe, die er vor der Kürzung über Schulter und Rücken hatte.</summary>
    internal Vector3 Anheben(Vector3 p)
    {
        float t = Math.Clamp((Oben - p.Y) / (Oben - Unten), 0, 1);
        const float a = Anlauf, n = 2 * a * (1 - a);
        float s = t < a ? t * t / n : t > 1 - a ? 1 - (1 - t) * (1 - t) / n : (t - a / 2) / (1 - a);
        return p with { Y = p.Y + Hub * s };
    }
}
