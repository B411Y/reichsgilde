namespace Reichsgilde;

/// <summary>
/// Abstand der Helfer der Löschkette beim Anmarsch (G-4, 20.12.2026: Helfer 3 und 5 überlagerten sich fast vollständig, weil sie denselben Weg zur selben
/// Zeit gingen). Nur Rechnung ohne Godot (<c>KettenabstandTests</c>): Kommen sich zwei gehende Helfer näher als <see cref="Mindestabstand"/>, rücken beide
/// quer zu ihrer Gehrichtung auseinander, je zur Hälfte, weich auslaufend – stetig von Bild zu Bild, weil es nur vom Abstand abhängt.
/// </summary>
public static class Kettenabstand
{
    /// <summary>Kleinster Abstand zweier Helfer (Meter, Mitte zu Mitte; Schulterbreite etwa 0,5 m).</summary>
    public const float Mindestabstand = 0.65f;

    /// <summary>Versatz (dx, dz) je Helfer. <paramref name="lage"/>: Ort (x, z) und Gehrichtung (rx, rz, beliebige Länge) der gehenden Helfer.</summary>
    public static (float Dx, float Dz)[] Versatz(IReadOnlyList<(float X, float Z, float Rx, float Rz)> lage)
    {
        var v = new (float Dx, float Dz)[lage.Count];
        for (var i = 0; i < lage.Count; i++)
            for (var j = i + 1; j < lage.Count; j++)
            {
                var (a, b) = (lage[i], lage[j]);
                var (dx, dz) = (b.X - a.X, b.Z - a.Z);
                var d = MathF.Sqrt(dx * dx + dz * dz);
                if (d >= Mindestabstand) continue;
                // quer zur Gehrichtung von a (rechts); auf welcher Seite b liegt, sagt das Vorzeichen; deckungsgleich: nach der Reihenfolge
                var rl = MathF.Sqrt(a.Rx * a.Rx + a.Rz * a.Rz);
                var (qx, qz) = rl > 1e-5f ? (-a.Rz / rl, a.Rx / rl) : (1f, 0f);
                var seite = dx * qx + dz * qz;
                var s = MathF.Abs(seite) > 1e-4f ? MathF.Sign(seite) : 1f;
                var t = (Mindestabstand - d) / Mindestabstand;
                var schub = 0.5f * (Mindestabstand - d) * t * (3 - 2 * t) ; // weich: bei Mindestabstand 0, ganz nah fast die halbe Lücke
                v[i] = (v[i].Dx - qx * s * schub, v[i].Dz - qz * s * schub);
                v[j] = (v[j].Dx + qx * s * schub, v[j].Dz + qz * s * schub);
            }
        return v;
    }
}
