namespace Reichsgilde;

internal static class Dunstzeit
{
    // Bezugstag der Beleuchtung, unabhängig von der Länge des Spieltags.
    public static float Anteil(float stunde, float ruhe, float? vorgabe)
    {
        float morgen = Math.Clamp(Math.Min(stunde - 5, (9.5f - stunde) / 2), 0, 1);
        float abend = Math.Clamp(Math.Min((stunde - 16) / 1.5f, 20 - stunde), 0, 1);
        return Math.Max(morgen, abend) * Math.Clamp(ruhe, 0, 1) * Math.Clamp(vorgabe ?? 1, 0, 1);
    }
}
