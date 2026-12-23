namespace Reichsgilde;

/// <summary>Orthografischer Bildausschnitt in Zentimetern um den Drehpunkt des Kopfes.</summary>
internal readonly record struct KopfAusschnitt(float KopfhoeheCm, float StartCm, float NahCm, float FernCm)
{
    public float UeberstandCm(float? bartUntenCm) =>
        bartUntenCm is { } y ? Math.Max(0, -KopfhoeheCm / 2 - y) : 0;

    /// <summary>Sichtbare Höhe der ganzen Figur: Scheitel bis Sohle mit etwas Rand für hohe Frisuren.</summary>
    public static float FigurhoeheCm((float Oben, float Unten) figur) => (figur.Oben - figur.Unten) * 1.09f;

    /// <param name="figur">Scheitel und Sohle, wenn ein Körper unter dem Kopf steht. Dann reicht der Zoom bis zu den Füßen, und die Bildmitte
    /// wandert auf dem Weg dorthin gleichmäßig vom Gesicht zur Körpermitte.</param>
    public (float Hoehe, float Mitte) ZoomCm(float wunschCm, float ueberstandCm, (float Oben, float Unten)? figur = null)
    {
        var hoehe = Math.Clamp(wunschCm, NahCm, figur is { } f ? Math.Max(FernCm, FigurhoeheCm(f)) : FernCm);
        // Mit ganzem Bart gleich viel Rand oben und unten. Beim Heranzoomen wieder auf das Gesicht zentrieren.
        var mitte = -Math.Clamp(hoehe - StartCm, 0, ueberstandCm) / 2;
        if (figur is { } g) mitte += ((g.Oben + g.Unten) / 2 - mitte) * AnteilFigur(hoehe, ueberstandCm, g);
        return (hoehe, mitte);
    }

    /// <summary>0 in der Kopfansicht (mit ganzem Bart), 1 bei der ganzen Figur.</summary>
    public float AnteilFigur(float hoeheCm, float ueberstandCm, (float Oben, float Unten) figur) =>
        Math.Clamp((hoeheCm - StartCm - ueberstandCm) / Math.Max(1, FigurhoeheCm(figur) - StartCm - ueberstandCm), 0, 1);
}
