namespace Reichsgilde;

/// <summary>Orthografischer Bildausschnitt in Zentimetern um den Drehpunkt des Kopfes.</summary>
internal readonly record struct KopfAusschnitt(float KopfhoeheCm, float StartCm, float NahCm, float FernCm)
{
    public float UeberstandCm(float? bartUntenCm) =>
        bartUntenCm is { } y ? Math.Max(0, -KopfhoeheCm / 2 - y) : 0;

    public (float Hoehe, float Mitte) ZoomCm(float wunschCm, float ueberstandCm)
    {
        var hoehe = Math.Clamp(wunschCm, NahCm, FernCm);
        // Mit ganzem Bart gleich viel Rand oben und unten. Beim Heranzoomen wieder auf das Gesicht zentrieren.
        var mitte = -Math.Clamp(hoehe - StartCm, 0, ueberstandCm) / 2;
        return (hoehe, mitte);
    }
}
