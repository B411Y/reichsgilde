namespace Reichsgilde;

internal static class Schwarmzeit
{
    // Bezugsstunde ist schon um die Jahreszeit korrigiert.
    public static float Nacht(float stunde) =>
        Math.Clamp(Math.Max((stunde - 19.5f) / 1.5f, (6 - stunde) / 1.5f), 0, 1);

    public static float Sonne(float stunde, float regen) =>
        Math.Clamp(Math.Min(stunde - 6, 19 - stunde), 0, 1) * Math.Clamp(1 - 2 * regen, 0, 1);

    public static bool AmUfer(float abstand, bool stadt, bool wasser) =>
        !stadt && !wasser && abstand is >= 2 and <= 17;
}
