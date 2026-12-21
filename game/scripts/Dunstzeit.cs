namespace Reichsgilde;

internal static class Dunstzeit
{
    // Höhe relativ zum 20-m-Ring. Nur unmittelbar am Wasser darf auch ebenes Land Dunst tragen.
    public static float Ortsanteil(float uferabstand, float tieferAlsUmfeld)
    {
        if (uferabstand <= 0) return 1f;
        if (uferabstand >= 20) return 0f;

        static float Weich(float wert)
        {
            float t = Math.Clamp(wert, 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        float ufer = 1f - Weich(uferabstand / 9f);
        float senke = Weich((tieferAlsUmfeld - 0.1f) / 0.8f) * (1f - Weich(uferabstand / 20f));
        float kuppe = Weich(-tieferAlsUmfeld / 0.65f);
        return Math.Max(ufer, senke) * (1f - kuppe);
    }

    // Bezugstag der Beleuchtung, unabhängig von der Länge des Spieltags.
    public static float Anteil(float stunde, float ruhe, float? vorgabe)
    {
        float morgen = Math.Clamp(Math.Min(stunde - 5, (9.5f - stunde) / 2), 0, 1);
        float abend = Math.Clamp(Math.Min((stunde - 16) / 1.5f, 20 - stunde), 0, 1);
        return Math.Max(morgen, abend) * Math.Clamp(ruhe, 0, 1) * Math.Clamp(vorgabe ?? 1, 0, 1);
    }
}
