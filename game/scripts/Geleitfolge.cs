namespace Reichsgilde;

/// <summary>
/// Wie die Begleiter eines Karrens mitgehen (Bildprüfung 21.12.2026: Begleiter gerieten in engen Kurven zwischen Pferd und Holm, streiften einen Marktstand,
/// glitten im Bogen und liefen beim Rückwärtsrangieren vorwärts). Nur Rechnung ohne Godot (<c>GeleitfolgeTests</c>):
/// <list type="bullet">
/// <item><see cref="Platz"/>: Der Platz liegt neben der Deichsel (nicht neben dem Pferd), in Kurven etwas weiter außen, weil die Holme ausschwenken.</item>
/// <item>Der Platz rückt aus Marktständen, Brunnen und Kreuz heraus (<c>Marktflaeche.HerausSchieben</c> mit <see cref="Koerper"/>).</item>
/// <item><see cref="Schritt"/>: Jeder Begleiter geht selbst zu seinem Platz – Blick und Gangtakt folgen seinem eigenen Weg, nicht dem Zugpunkt. Kleine Rucke
/// (Anfahren, kurzes Zurücksetzen) gleicht er erst aus, wenn der Platz merklich weg ist; dann dreht er sich um und geht hin, statt rückwärts zu gleiten.</item>
/// </list>
/// </summary>
public static class Geleitfolge
{
    /// <summary>Zusätzlicher Seitenabstand (Meter) bei quer stehender Deichsel; dazwischen nach dem Sinus des Knickwinkels.</summary>
    public const float KurvenZuschlag = 0.45f;
    /// <summary>Halbe Körperbreite samt Rüstung und Schild (Meter): so weit bleibt die Figurenmitte von einem Stand weg.</summary>
    public const float Koerper = 0.40f;
    /// <summary>Ab diesem Abstand zum Platz (Meter) geht ein stehender Begleiter los …</summary>
    public const float Losgehen = 0.45f;
    /// <summary>… und unter diesem bleibt ein gehender stehen.</summary>
    public const float Ankommen = 0.06f;
    /// <summary>So schnell holt er auf (je Sekunde ein Anteil des Abstands), höchstens <see cref="Schritt"/>s Höchsttempo.</summary>
    public const float Nachziehen = 3.0f;
    /// <summary>Drehrate (Bogenmaß je Sekunde).</summary>
    public const float Drehrate = 5.0f;

    /// <summary>Zustand eines Begleiters: Ort, Blick (Winkel wie Atan2(x, z), vorne ist +Z), ob er gerade geht, und sein Tempo im letzten Schritt (m/s).</summary>
    public record struct Stand(float X, float Z, float Blick, bool Geht, float Tempo);

    /// <summary>
    /// Platz neben der Deichsel. <paramref name="zugX"/>/<paramref name="zugZ"/>: Zugpunkt (Deichselende am Tier); <paramref name="deichselX"/>/<paramref name="deichselZ"/>:
    /// Richtung der Deichsel vom Wagen zum Tier; <paramref name="wagenX"/>/<paramref name="wagenZ"/>: Richtung des Wagenkastens; <paramref name="seite"/> +1 rechts, −1 links;
    /// <paramref name="laengs"/>: Abstand längs der Deichsel vom Zugpunkt (negativ = zum Wagen hin).
    /// </summary>
    public static (float X, float Z) Platz(float zugX, float zugZ, float deichselX, float deichselZ, float wagenX, float wagenZ,
        int seite, float seitlich, float laengs)
    {
        var (dx, dz) = Einheit(deichselX, deichselZ, 0, 1);
        var (wx, wz) = Einheit(wagenX, wagenZ, dx, dz);
        var knick = MathF.Abs(dx * wz - dz * wx); // Sinus des Winkels zwischen Deichsel und Kasten
        var quer = seitlich + KurvenZuschlag * knick;
        // rechts von der Blickrichtung (dx, dz) ist (-dz, dx) bei Blick +Z → +X; Vorzeichen wie bisher (i == 0 → +seitlich in der Basis)
        var (qx, qz) = (dz, -dx);
        return (zugX + dx * laengs + qx * quer * seite, zugZ + dz * laengs + qz * quer * seite);
    }

    /// <summary>
    /// Ein Bild: Der Begleiter geht von <paramref name="s"/> auf seinen Platz zu, höchstens mit <paramref name="hoechstTempo"/> (m/s). Steht er, schaut er in
    /// <paramref name="ruheBlick"/> (Fahrtrichtung). Der Blick folgt seinem eigenen Weg; das zurückgegebene Tempo ist sein wirklicher Weg je Sekunde (Gangtakt).
    /// </summary>
    public static Stand Schritt(Stand s, float zielX, float zielZ, float ruheBlick, float hoechstTempo, float sekunden)
    {
        if (sekunden <= 0) return s with { Tempo = 0 };
        var (ax, az) = (zielX - s.X, zielZ - s.Z);
        var d = MathF.Sqrt(ax * ax + az * az);
        var geht = s.Geht ? d > Ankommen : d > Losgehen;
        if (!geht) return new Stand(s.X, s.Z, Drehen(s.Blick, ruheBlick, sekunden), false, 0);
        var weg = MathF.Min(d, MathF.Min(hoechstTempo, MathF.Max(0.6f, d * Nachziehen)) * sekunden);
        var blickZiel = MathF.Atan2(ax, az);
        var blick = Drehen(s.Blick, blickZiel, sekunden);
        // Erst drehen, dann gehen: steht der Weg mehr als 90° vom Blick ab (Umkehr beim Zurücksetzen), dreht er sich zuerst auf der Stelle.
        var abweichung = MathF.Abs(Winkel(blickZiel - blick));
        if (abweichung > MathF.PI / 2) weg = 0;
        else weg *= MathF.Cos(abweichung);
        return new Stand(s.X + ax / d * weg, s.Z + az / d * weg, blick, true, weg / sekunden);
    }

    private static float Drehen(float von, float nach, float sekunden)
    {
        var diff = Winkel(nach - von);
        var max = Drehrate * sekunden;
        return Winkel(von + Math.Clamp(diff, -max, max));
    }

    /// <summary>Winkel auf (−π, π].</summary>
    public static float Winkel(float w)
    {
        while (w > MathF.PI) w -= 2 * MathF.PI;
        while (w <= -MathF.PI) w += 2 * MathF.PI;
        return w;
    }

    private static (float, float) Einheit(float x, float z, float ersatzX, float ersatzZ)
    {
        var l = MathF.Sqrt(x * x + z * z);
        return l > 1e-5f ? (x / l, z / l) : (ersatzX, ersatzZ);
    }
}
