using System.Numerics;
using System.Runtime.InteropServices;

namespace Reichsgilde;

/// <summary>
/// Um so viel wurde der Hals eines Stadtkörpers gekürzt (Menschenfrau 16,4 mm, Elbin 11,8 mm, 27.12.2026), hier im Kopfraum der Frisuren.
/// Der Kopf sitzt dadurch tiefer, Schultern und Rücken nicht. Frisuren sind für den alten Hals geschnitten: Unterhalb des Kinns muss ihr Haar um
/// dasselbe Maß nach oben, sonst stecken Zöpfe und Längen in der Schulter. Einzige Stelle für Maße und Rechnung.
/// </summary>
/// <param name="Koerper">Name des Stadtkörpers, trennt auch den Zwischenspeicher des Haars.</param>
/// <param name="Oben">Kinnhöhe: darüber bleibt das Haar, wie es ist.</param>
/// <param name="Unten">Kragenhöhe: ab hier gilt der ganze Hub.</param>
internal readonly record struct Halskuerzung(string Koerper, float Hub, float Oben, float Unten)
{
    /// <summary>Anteil des Wegs, auf dem der Verlauf an beiden Enden weich anläuft.</summary>
    private const float Anlauf = .25f;

    internal static Halskuerzung? Fuer(string koerper) => koerper switch
    {
        "m_w1" => new(koerper, .01689f, -.0666f, -.1863f),
        "e_w1" => new(koerper, .01088f, -.0659f, -.1807f),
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

    /// <summary>Hals, Nacken, Schulter, Rücken und Brust eines Kopfs (Kapseln aus haar_frisuren.json) auf den gekürzten Hals setzen.</summary>
    internal HaarKapsel[] KapselnAnheben(HaarKapsel[] kapseln)
    {
        var hals = this;
        return Array.ConvertAll(kapseln, k => k with { A = hals.Anheben(k.A), B = hals.Anheben(k.B) });
    }

    /// <summary>
    /// Kragenkapseln eines Kleids (KleiderKatalog, am langen Hals gemessen). Der Kragen sitzt am Rumpf und rückt um das ganze Maß an den Kopf heran,
    /// die Kapsel unter der Leinenhaube hängt am Kopf und bleibt.
    /// </summary>
    internal HaarKapsel[] KragenAnheben(string kleid, HaarKapsel[] kapseln)
    {
        if (kleid is not ("wollkittel" or "arbeitskleid")) return kapseln;
        var hub = new Vector3(0, Hub, 0);
        return Array.ConvertAll(kapseln, k => k with { A = k.A + hub, B = k.B + hub });
    }

    /// <summary>Alle Punkte der Leitsträhnen einer entpackten TFX-Datei (Aufbau wie in <see cref="HaarAnpassung.Einpassen"/>). Die Wurzeln liegen über dem Kinn und bleiben.</summary>
    internal void StraehnenAnheben(byte[] tfx)
    {
        foreach (ref var p in MemoryMarshal.Cast<byte, Vector4>(tfx.AsSpan(160, BitConverter.ToInt32(tfx, 4) * 512)))
            p.Y = Anheben(new Vector3(p.X, p.Y, p.Z)).Y;
    }
}
