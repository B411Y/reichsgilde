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
    /// <param name="zugabeCm">Mehr Bildhöhe für hohe Frisuren. Bis dahin bleibt das Gesicht in der Bildmitte.</param>
    public (float Hoehe, float Mitte) ZoomCm(float wunschCm, float ueberstandCm, (float Oben, float Unten)? figur = null, float zugabeCm = 0)
    {
        var hoehe = Math.Clamp(wunschCm, NahCm, figur is { } f ? Math.Max(FernCm, FigurhoeheCm(f)) : FernCm);
        // Mit ganzem Bart gleich viel Rand oben und unten. Beim Heranzoomen wieder auf das Gesicht zentrieren.
        var mitte = -Math.Clamp(hoehe - StartCm, 0, ueberstandCm) / 2;
        if (figur is { } g) mitte += ((g.Oben + g.Unten) / 2 - mitte) * AnteilFigur(hoehe, ueberstandCm + zugabeCm, g);
        return (hoehe, mitte);
    }

    /// <summary>
    /// Bildhöhe und Bildmitte mit einem festen Ausschnitt, falls es einen gibt: Die Büste im Porträt bleibt stehen, auch wenn Haar oder Bart wechseln.
    /// Ohne festen Ausschnitt gilt der Zoom.
    /// </summary>
    public (float Hoehe, float Mitte) BildCm((float Hoehe, float Mitte)? fest, float wunschCm, float ueberstandCm, (float Oben, float Unten)? figur = null, float zugabeCm = 0,
        float haarObenCm = 0, float verdecktOben = 0) =>
        fest is { } f ? MitHaarplatz(f, haarObenCm, verdecktOben) : ZoomCm(wunschCm, ueberstandCm, figur, zugabeCm);

    /// <summary>Luft über der Frisur im festen Ausschnitt: für Nicken, Neigen und Atmen.</summary>
    public const float HaarRandCm = .7f;

    /// <summary>
    /// Reicht der feste Ausschnitt für diese Frisur nicht, wird er nach oben weiter. Die Unterkante bleibt, so bleiben Kragen und Hausfarbe im Bild.
    /// </summary>
    /// <param name="haarObenCm">Höchste Strähne über dem Drehpunkt, 0 ohne Haar.</param>
    /// <param name="verdecktOben">Anteil der Bildhöhe, den der Rahmen oben abdeckt (Steinbogen der Leiste).</param>
    public static (float Hoehe, float Mitte) MitHaarplatz((float Hoehe, float Mitte) fest, float haarObenCm, float verdecktOben = 0)
    {
        var unten = fest.Mitte - fest.Hoehe / 2;
        var hoehe = (haarObenCm + HaarRandCm - unten) / (1 - verdecktOben);
        return haarObenCm <= 0 || hoehe <= fest.Hoehe ? fest : (hoehe, unten + hoehe / 2);
    }

    /// <summary>0 in der Kopfansicht (mit ganzem Bart und hoher Frisur, <paramref name="zusatzCm"/>), 1 bei der ganzen Figur.</summary>
    public float AnteilFigur(float hoeheCm, float zusatzCm, (float Oben, float Unten) figur) =>
        Math.Clamp((hoeheCm - StartCm - zusatzCm) / Math.Max(1, FigurhoeheCm(figur) - StartCm - zusatzCm), 0, 1);
}
