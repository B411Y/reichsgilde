using Godot;

namespace Reichsgilde;

// Die Merkmale für ZeigerRegel: Was liegt unter der Maus, tut ein Klick dort etwas, ist es gesperrt?
// Knöpfe, Regler, Reiter, Bäume, Verweise und alles mit Zeigehand erkennt diese Stelle selbst. Tafeln setzen nur Ausnahmen:
// MouseDefaultCursorShape = PointingHand (selbst gebaute Kachel) oder das Meta Wie (Beschriftung, die einen Schalter mitbedient).
public partial class Mauszeiger
{
    /// <summary>Meta: Dieses Element zählt für den Zeiger wie das hier genannte Steuerelement (Beschriftung neben einem Schalter).</summary>
    public const string Wie = "zeiger_wie";

    /// <summary>Von der Stelle unter der Maus nach oben, solange ein Element die Maus durchreicht; das erste, das etwas tut, entscheidet.</summary>
    private static (bool Klickbar, bool Gesperrt) Bedienbar(Control? unter)
    {
        for (var c = unter; c is not null; c = c.GetParentControl())
        {
            var e = c.HasMeta(Wie) && c.GetMeta(Wie).As<Control>() is { } vertreter ? vertreter : c;
            var ort = e.GetLocalMousePosition();
            switch (e)
            {
                case BaseButton knopf:
                    return (!knopf.Disabled, knopf.Disabled);
                case Slider regler:
                    return (regler.Editable, !regler.Editable);
                case ScrollBar or SpinBox:
                    return (true, false);
                case TabBar reiter when reiter.GetTabIdxAtPoint(ort) is >= 0 and var nr:
                    return (!reiter.IsTabDisabled(nr), reiter.IsTabDisabled(nr));
                case Tree baum when baum.GetItemAtPosition(ort) is not null:
                    return (true, false);
            }
            // die Form an der Mausstelle, nicht die fest gesetzte: so zählen Verweise in Texten (RichTextLabel)
            if (c.GetCursorShape(c.GetLocalMousePosition()) == Control.CursorShape.PointingHand) return (true, false);
            if (c.MouseFilter == Control.MouseFilterEnum.Stop) break;
        }
        return (false, false);
    }
}
