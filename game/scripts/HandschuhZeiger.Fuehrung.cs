using Godot;

namespace Reichsgilde;

public sealed partial class HandschuhZeiger
{
    private const double FuehrungSekunden = 0.15;

    /// <summary>
    /// Die Hand hält etwas fest, das sich nicht genau mit der Maus bewegt (der Würfelbecher, <see cref="WuerfelTisch"/>): Sie steht als Faust an dieser Stelle
    /// (Zeichenfläche des Hauptfensters) und ist <c>Groesse</c> Pixel groß (wie die Zeigergröße gezählt), gleich welche Zeigergröße eingestellt ist. Null: Die Hand folgt der Maus. Hinein und heraus weich überblendet.
    /// Die Maus selbst und alles, was unter ihr liegt, bleibt unberührt. Wer sie setzt, nimmt sie auch wieder weg.
    /// </summary>
    public static (Vector2 Ort, double Groesse)? Fuehrung { get; set; }

    /// <summary>Wie deutlich die Hand zu sehen ist, 0 bis 1 (<see cref="Mauszeiger.Deckkraft"/>).</summary>
    public static float Deckkraft { get; set; } = 1;

    private float _fuehrGewicht;
    private (Vector2 Ort, double Groesse) _fuehrLetzte = (Vector2.Zero, 48);

    private double GefuehrteGroesse => Mathf.Lerp(_groesse, _fuehrLetzte.Groesse, _fuehrGewicht);

    private Vector2 FuehrungAnwenden(Vector2 maus, double dt)
    {
        if (Fuehrung is { } f) _fuehrLetzte = f;
        _fuehrGewicht = Mathf.MoveToward(_fuehrGewicht, Fuehrung is null ? 0 : 1, (float)(dt / FuehrungSekunden));
        return maus.Lerp(_fuehrLetzte.Ort, Mathf.SmoothStep(0, 1, _fuehrGewicht));
    }
}
