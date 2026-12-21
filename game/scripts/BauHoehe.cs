namespace Reichsgilde;

internal static class BauHoehe
{
    public static float Anteil(long jetzt, long fertig, double dauer) =>
        (float)Math.Clamp(1 - (fertig - jetzt) / Math.Max(1, dauer), 0, 1);

    // Nach dem Dach bleibt ein kurzer Blick auf das ganze Gerüst, dann beginnt der Abbau.
    public const float DachFertig = 0.86f;
    private const float AbbauBeginn = 0.90f;

    public static float GeruestRest(float anteil) =>
        anteil < DachFertig ? 0f : Math.Clamp((1f - anteil) / (1f - AbbauBeginn), 0f, 1f);

    // Ein Sockel bleibt am ersten Tag stehen. Beim Abbau bleibt das Haus vollständig.
    public static float Schnitt(float anteil, float giebel) =>
        0.3f + Math.Clamp(anteil / DachFertig, 0, 1) * (giebel - 0.3f);
}
