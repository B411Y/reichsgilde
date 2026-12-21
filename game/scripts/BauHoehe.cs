namespace Reichsgilde;

internal static class BauHoehe
{
    public static float Anteil(long jetzt, long fertig, double dauer) =>
        (float)Math.Clamp(1 - (fertig - jetzt) / Math.Max(1, dauer), 0, 1);

    // Deck und Staub folgen derselben Schnittkante. Ein Sockel bleibt am ersten Tag stehen.
    public static float Schnitt(float anteil, float giebel) =>
        0.3f + Math.Clamp(anteil, 0, 1) * (giebel - 0.3f);
}
