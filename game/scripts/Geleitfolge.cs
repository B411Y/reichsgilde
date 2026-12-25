namespace Reichsgilde;

/// <summary>
/// Wie die Begleiter eines Karrens mitgehen. Nur Rechnung ohne Godot (<c>GeleitfolgeTests</c>).
/// Bildprüfungen 21.12.2026: (1) Begleiter gerieten in Kurven zwischen Pferd und Holm, streiften einen Stand, glitten im Bogen und liefen beim
/// Rückwärtsrangieren vorwärts; (2) nach der ersten Korrektur schnitt der Hintermann noch den Holm (er hing nach und kürzte den Bogen ab), blieb mitten
/// in der Kurve stehen, startete ruckartig und drehte beim Rangieren mehrmals um.
/// <list type="bullet">
/// <item><see cref="Platz"/>: neben der Deichsel, weiter außen, je mehr das Zugtier gegen die Deichsel einschlägt.</item>
/// <item><see cref="Freihalten"/>: Wo er auch geht – neben den Holmen hält er mindestens den Seitenabstand.</item>
/// <item><see cref="Schritt"/>: Jeder geht selbst zu seinem Platz, mit Anfahren und Abbremsen statt Tempo­sprung; Blick und Gangtakt nach dem eigenen Weg.
/// Beim Rangieren (<c>halten</c>) bleibt er stehen und schaut nach vorn, statt hin und her zu drehen.</item>
/// <item>Der Platz rückt aus Marktständen, Brunnen und Kreuz heraus (<c>Marktflaeche.HerausSchieben</c> mit <see cref="Koerper"/>).</item>
/// </list>
/// </summary>
public static class Geleitfolge
{
    /// <summary>Zusätzlicher Seitenabstand (Meter), wenn das Zugtier quer zur Deichsel stünde; dazwischen nach dem Sinus des Einschlags.</summary>
    public const float KurvenZuschlag = 0.45f;
    /// <summary>Halbe Körperbreite samt Rüstung und Schild (Meter): so weit bleibt die Figurenmitte von einem Stand weg.</summary>
    public const float Koerper = 0.40f;
    /// <summary>Ab diesem Abstand zum Platz (Meter) geht ein stehender Begleiter los …</summary>
    public const float Losgehen = 0.20f;
    /// <summary>… und unter diesem (bei fast null Tempo) bleibt ein gehender stehen.</summary>
    public const float Ankommen = 0.05f;
    /// <summary>Wunschtempo je Meter Abstand zum Platz (1/s), höchstens das Höchsttempo.</summary>
    public const float Nachziehen = 2.5f;
    /// <summary>Anfahren und Abbremsen (m/s²): kein Sprung von 0 auf 1,3 m/s.</summary>
    public const float Beschleunigung = 2.5f;
    /// <summary>Er geht erst, wenn sein Blick höchstens so weit (Bogenmaß, etwa 35°) vom Weg abweicht; sonst dreht er sich zuerst.</summary>
    public const float GehWinkel = 0.6f;
    /// <summary>Drehrate (Bogenmaß je Sekunde).</summary>
    public const float Drehrate = 5.0f;

    /// <summary>Zustand eines Begleiters: Ort, Blick (Winkel wie Atan2(x, z), vorne ist +Z), ob er gerade geht, und sein Tempo (m/s).</summary>
    public record struct Stand(float X, float Z, float Blick, bool Geht, float Tempo);

    /// <summary>
    /// Platz neben der Deichsel. <paramref name="zugX"/>/<paramref name="zugZ"/>: Zugpunkt (Deichselende am Tier); <paramref name="deichselX"/>/<paramref name="deichselZ"/>:
    /// Richtung der Deichsel vom Wagen zum Tier; <paramref name="tierX"/>/<paramref name="tierZ"/>: Blick des Zugtiers (schlägt in Kurven ein); <paramref name="seite"/>
    /// +1 rechts, −1 links; <paramref name="laengs"/>: Abstand längs der Deichsel vom Zugpunkt (negativ = zum Wagen hin).
    /// </summary>
    public static (float X, float Z) Platz(float zugX, float zugZ, float deichselX, float deichselZ, float tierX, float tierZ,
        int seite, float seitlich, float laengs)
    {
        var (dx, dz) = Einheit(deichselX, deichselZ, 0, 1);
        var (tx, tz) = Einheit(tierX, tierZ, dx, dz);
        var einschlag = MathF.Abs(dx * tz - dz * tx); // Sinus des Winkels zwischen Deichsel und Zugtier
        var quer = seitlich + KurvenZuschlag * einschlag;
        // rechts von der Blickrichtung (dx, dz) ist (dz, -dx); Vorzeichen wie bisher (i == 0 → +seitlich in der Basis)
        var (qx, qz) = (dz, -dx);
        return (zugX + dx * laengs + qx * quer * seite, zugZ + dz * laengs + qz * quer * seite);
    }

    /// <summary>
    /// Hält einen Begleiter neben den Holmen: Liegt er längs zwischen <paramref name="hinten"/> (negativ, zum Wagen) und <paramref name="vorn"/> vor dem Zugpunkt
    /// und auf seiner <paramref name="seite"/> näher als <paramref name="mindest"/> an der Deichselachse, rückt er quer hinaus. Sonst unverändert.
    /// </summary>
    public static (float X, float Z) Freihalten(float x, float z, float zugX, float zugZ, float deichselX, float deichselZ, int seite,
        float mindest, float hinten, float vorn)
    {
        var (dx, dz) = Einheit(deichselX, deichselZ, 0, 1);
        var (qx, qz) = (dz * seite, -dx * seite);
        var (ax, az) = (x - zugX, z - zugZ);
        var laengs = ax * dx + az * dz;
        var quer = ax * qx + az * qz;
        if (laengs < hinten || laengs > vorn || quer >= mindest) return (x, z);
        var schub = mindest - quer;
        return (x + qx * schub, z + qz * schub);
    }

    /// <summary>
    /// Ein Bild: Der Begleiter geht von <paramref name="s"/> auf seinen Platz zu, höchstens mit <paramref name="hoechstTempo"/> (m/s), mit Anfahren und Bremsen.
    /// Steht er oder <paramref name="halten"/> (der Karren setzt zurück), schaut er in <paramref name="ruheBlick"/> (Fahrtrichtung). Das zurückgegebene Tempo ist
    /// sein wirklicher Weg je Sekunde (Gangtakt).
    /// <paramref name="raffer"/>: Im Zeitraffer fährt der Karren so viel mal schneller. Der Begleiter lebt dann in derselben gerafften Zeit – er geht genau den Weg
    /// wie bei Tempo 1, nur schneller, und fällt nicht hinter den Wagen zurück (Prüfer 22.12.2026: 22 m bei Tempo 8).
    /// </summary>
    public static Stand Schritt(Stand s, float zielX, float zielZ, float ruheBlick, float hoechstTempo, float sekunden, bool halten = false, float raffer = 1f)
    {
        if (sekunden <= 0) return s with { Tempo = 0 };
        if (raffer > 1f)
        {
            // In kurzen Teilschritten, damit auch Tempo 32 bei wenigen Bildern je Sekunde ruhig bleibt
            var gerafft = sekunden * raffer;
            var n = Math.Clamp((int)MathF.Ceiling(gerafft / 0.05f), 1, 40);
            var (vonX, vonZ) = (s.X, s.Z);
            s = s with { Tempo = s.Tempo / raffer };
            for (var i = 0; i < n; i++) s = Schritt(s, zielX, zielZ, ruheBlick, hoechstTempo / raffer, gerafft / n, halten);
            var weit = MathF.Sqrt((s.X - vonX) * (s.X - vonX) + (s.Z - vonZ) * (s.Z - vonZ));
            return s with { Tempo = weit / sekunden };
        }
        var (ax, az) = (zielX - s.X, zielZ - s.Z);
        var d = MathF.Sqrt(ax * ax + az * az);
        if (halten && s.Geht && s.Tempo > 0.01f)
        {
            // Rangieren beginnt: nicht schlagartig stehen, sondern geradeaus auslaufen
            var aus = MoveToward(s.Tempo, 0, Beschleunigung * sekunden);
            var w = aus * sekunden;
            return new Stand(s.X + MathF.Sin(s.Blick) * w, s.Z + MathF.Cos(s.Blick) * w, s.Blick, aus > 0.01f, aus);
        }
        // Genau auf dem Platz (d = 0) gibt es keine Richtung: stehen bleiben statt durch null zu teilen (sonst NaN, KW-9 Köln Bauernhof)
        var geht = !halten && d > 1e-4f && (s.Geht ? d > Ankommen || s.Tempo > 0.3f : d > Losgehen);
        if (!geht) return new Stand(s.X, s.Z, Drehen(s.Blick, ruheBlick, sekunden), false, 0);
        var blickZiel = MathF.Atan2(ax, az);
        var blick = Drehen(s.Blick, blickZiel, sekunden);
        var abweichung = MathF.Abs(Winkel(blickZiel - blick));
        // Erst drehen, dann gehen: weicht der Weg weiter als GehWinkel vom Blick ab, bremst er bzw. bleibt stehen, bis er sich gedreht hat.
        var wunsch = abweichung > GehWinkel ? 0f : MathF.Min(hoechstTempo, d * Nachziehen) * MathF.Cos(abweichung);
        var tempo = MoveToward(s.Tempo, wunsch, Beschleunigung * sekunden);
        var weg = MathF.Min(d, tempo * sekunden);
        return new Stand(s.X + ax / d * weg, s.Z + az / d * weg, blick, true, weg / sekunden);
    }

    /// <summary>
    /// Höchsttempo eines Begleiters (m/s): anderthalbmal so schnell, wie der Zugpunkt in diesem Bild wirklich gefahren ist, mindestens Schrittempo in geraffter Zeit.
    /// Nicht das Tempo, nach dem der Karren Räder und Pferde bewegt: Das ist gedeckelt, und bei Tempo 16 und 32 liefen sie dem Wagen sonst bis 17 m hinterher (Prüfer 22.12.2026).
    /// </summary>
    public static float Hoechst(float zugMeter, float sekunden, float raffer) =>
        MathF.Max(1.4f * raffer, sekunden > 0 ? 1.5f * zugMeter / sekunden : 0f);

    private static float MoveToward(float von, float nach, float schritt) =>
        von < nach ? MathF.Min(nach, von + schritt) : MathF.Max(nach, von - schritt);

    /// <summary>Dreht <paramref name="von"/> zu <paramref name="nach"/> (Bogenmaß), höchstens <see cref="Drehrate"/> × <paramref name="sekunden"/>.</summary>
    public static float Drehen(float von, float nach, float sekunden)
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
