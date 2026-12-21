namespace Reichsgilde;

/// <summary>
/// Abstand der Helfer der Löschkette beim Anmarsch (G-4, 20.12.2026: Helfer 3 und 5 überlagerten sich fast vollständig, weil sie denselben Weg zur selben
/// Zeit gingen). Nur Rechnung ohne Godot (<c>KettenabstandTests</c>): Kommen sich zwei gehende Helfer näher als <see cref="Mindestabstand"/>, rücken beide
/// quer zu ihrer Gehrichtung auseinander, je zur Hälfte, weich auslaufend; ein Gehender weicht einem Stehenden ganz aus. Der gezeigte Versatz folgt
/// dem Ziel nur mit <see cref="Folgetempo"/>, und die Seite eines Paares bleibt beim Kreuzen (<see cref="Seitenhalt"/>) – kein Sprung.
/// </summary>
public static class Kettenabstand
{
    /// <summary>Kleinster Abstand zweier Helfer (Meter, Mitte zu Mitte; Schulterbreite etwa 0,5 m).</summary>
    public const float Mindestabstand = 0.65f;

    /// <summary>So schnell (Meter je Sekunde) folgt der gezeigte Versatz seinem Ziel (<see cref="Folgen"/>) – kein Sprung von einem Bild zum nächsten.</summary>
    public const float Folgetempo = 1.5f; // 0,6 m/s war beim schnellen Anlauf zu langsam (Prüfung Runde 2)

    /// <summary>Liegt der andere quer höchstens so weit (Meter) neben der eigenen Linie, bleibt die einmal gewählte Seite (sonst kippte sie beim Kreuzen).</summary>
    public const float Seitenhalt = 0.2f;

    /// <summary>Versatz (dx, dz) je Helfer. <paramref name="lage"/>: Ort (x, z) und Gehrichtung (rx, rz, beliebige Länge) der gehenden Helfer.</summary>
    public static (float Dx, float Dz)[] Versatz(IReadOnlyList<(float X, float Z, float Rx, float Rz)> lage) =>
        Versatz(lage.Select(l => (l.X, l.Z, l.Rx, l.Rz, false, 0)).ToList(), null);

    /// <summary>
    /// Versatz (dx, dz) je Helfer (Bildprüfung 21.12.2026: ein Gehender lief durch einen Stehenden, Seiten kippten beim Kreuzen). <paramref name="lage"/>: Ort,
    /// Gehrichtung, <c>Fest</c> (steht an seinem Platz bzw. trägt: wird nicht verschoben, ist nur Hindernis – der andere weicht ganz aus) und eine feste
    /// <c>Nummer</c>. <paramref name="seiten"/> merkt je Paar die gewählte Seite (null: ohne Gedächtnis).
    /// </summary>
    public static (float Dx, float Dz)[] Versatz(IReadOnlyList<(float X, float Z, float Rx, float Rz, bool Fest, int Nummer)> lage,
        Dictionary<(int, int), float>? seiten)
    {
        var v = new (float Dx, float Dz)[lage.Count];
        for (var i = 0; i < lage.Count; i++)
            for (var j = i + 1; j < lage.Count; j++)
            {
                var (a, b) = (lage[i], lage[j]);
                if (a.Fest && b.Fest) continue;
                var (dx, dz) = (b.X - a.X, b.Z - a.Z);
                var d = MathF.Sqrt(dx * dx + dz * dz);
                if (d >= Mindestabstand) continue;
                // quer zur Gehrichtung des Gehenden (rechts); auf welcher Seite der andere liegt, sagt das Vorzeichen; deckungsgleich: nach der Reihenfolge
                var r = a.Fest ? b : a;
                var rl = MathF.Sqrt(r.Rx * r.Rx + r.Rz * r.Rz);
                var (qx, qz) = rl > 1e-5f ? (-r.Rz / rl, r.Rx / rl) : (1f, 0f);
                var seite = dx * qx + dz * qz;
                var paar = (Math.Min(a.Nummer, b.Nummer), Math.Max(a.Nummer, b.Nummer));
                var vorzeichen = a.Nummer <= b.Nummer ? 1f : -1f; // gemerkt wird aus Sicht der kleineren Nummer
                float s;
                if (seiten is not null && MathF.Abs(seite) < Seitenhalt && seiten.TryGetValue(paar, out var alt)) s = alt * vorzeichen;
                else s = MathF.Abs(seite) > 1e-4f ? MathF.Sign(seite) : 1f;
                if (seiten is not null) seiten[paar] = s * vorzeichen;
                var t = (Mindestabstand - d) / Mindestabstand;
                var schub = 0.5f * (Mindestabstand - d) * t * (3 - 2 * t); // weich: bei Mindestabstand 0, ganz nah fast die halbe Lücke
                // steht einer fest, weicht der andere ganz aus
                var (anteilA, anteilB) = a.Fest ? (0f, 2f) : b.Fest ? (2f, 0f) : (1f, 1f);
                v[i] = (v[i].Dx - qx * s * schub * anteilA, v[i].Dz - qz * s * schub * anteilA);
                v[j] = (v[j].Dx + qx * s * schub * anteilB, v[j].Dz + qz * s * schub * anteilB);
            }
        return v;
    }

    /// <summary>Der gezeigte Versatz folgt dem Ziel höchstens mit <see cref="Folgetempo"/> (Meter je Sekunde) – weich statt sprunghaft.</summary>
    public static (float Dx, float Dz) Folgen((float Dx, float Dz) jetzt, (float Dx, float Dz) ziel, float sekunden)
    {
        var (ex, ez) = (ziel.Dx - jetzt.Dx, ziel.Dz - jetzt.Dz);
        var l = MathF.Sqrt(ex * ex + ez * ez);
        var max = Folgetempo * MathF.Max(sekunden, 0);
        if (l <= max || l < 1e-6f) return ziel;
        return (jetzt.Dx + ex / l * max, jetzt.Dz + ez / l * max);
    }
}
