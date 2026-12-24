using Godot;

namespace Reichsgilde;

/// <summary>Ein kleiner Würfel mit seinen Punkten für die Ergebnistafel. Farben und Größe aus dem Thema der Fenster (<c>WuerfelFarben</c>, <c>WuerfelMasse</c>).</summary>
public sealed partial class WuerfelAugenBild : Control
{
    private readonly int _augen;

    public WuerfelAugenBild() { }

    public WuerfelAugenBild(int augen, bool eng = false)
    {
        _augen = augen;
        var kante = FensterStil.Mass(eng ? "wuerfel_eng" : "wuerfel", "WuerfelMasse");
        CustomMinimumSize = new Vector2(kante, kante);
        SizeFlagsVertical = SizeFlags.ShrinkCenter;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        var k = MathF.Min(Size.X, Size.Y);
        var feld = new Rect2((Size - new Vector2(k, k)) / 2, new Vector2(k, k)).Grow(-1);
        DrawRect(feld, FensterStil.Farbe("flaeche", "WuerfelFarben"));
        DrawRect(feld, FensterStil.Farbe("rand", "WuerfelFarben"), filled: false, width: 2);
        var auge = FensterStil.Farbe("auge", "WuerfelFarben");
        // Punkte im 3×3-Raster (0 = links/oben)
        (int X, int Y)[] punkte = _augen switch
        {
            1 => [(1, 1)],
            2 => [(0, 0), (2, 2)],
            3 => [(0, 0), (1, 1), (2, 2)],
            4 => [(0, 0), (2, 0), (0, 2), (2, 2)],
            5 => [(0, 0), (2, 0), (1, 1), (0, 2), (2, 2)],
            6 => [(0, 0), (2, 0), (0, 1), (2, 1), (0, 2), (2, 2)],
            _ => [],
        };
        foreach (var (x, y) in punkte)
            DrawCircle(feld.Position + new Vector2(0.25f + 0.25f * x, 0.25f + 0.25f * y) * feld.Size, k * 0.085f, auge);
    }
}
