using Godot;
using Reichsgilde.Core.Partie;

namespace Reichsgilde;

/// <summary>
/// Name und Wappen über jedem während der Platzwahl gesetzten Gebäude, damit alle sehen, wo wer gesetzt hat. Die Schilder folgen der Kamera,
/// liegen unter allen Tafeln und fangen keine Klicks ab.
/// </summary>
public partial class HausschildAnzeige : Control
{
    private readonly List<(Control Schild, Vector3 Ort)> _schilder = new();

    public override void _Ready()
    {
        LadeStil.Anwenden(this);
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Hide();
    }

    public void Zuruecksetzen()
    {
        foreach (var (schild, _) in _schilder) schild.QueueFree();
        _schilder.Clear();
        Hide();
    }

    /// <summary>Jedes Bild, solange die Platzwahl läuft. <paramref name="drinnen"/>: In einer Innenansicht gibt es keine Schilder.</summary>
    public void Aktualisieren(Startreihenfolge s, bool drinnen)
    {
        if (_schilder.Count > s.Setzungen.Count) Zuruecksetzen();
        for (var i = _schilder.Count; i < s.Setzungen.Count; i++)
        {
            var setzung = s.Setzungen[i];
            var schild = LadeStil.Flaeche(this, "LadeSchild");
            schild.MouseFilter = MouseFilterEnum.Ignore;
            var reihe = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
            schild.AddChild(reihe);
            var wappen = WappenBild.Neu(setzung.Haus.Wappen, FensterStil.Mass("wappen", "WuerfelMasse"));
            wappen.MouseFilter = MouseFilterEnum.Ignore;
            reihe.AddChild(wappen);
            LadeStil.Text(reihe, setzung.Haus.Inhaber + (setzung.IstWerkstatt ? " · Betrieb" : ""));
            _schilder.Add((schild, Ort(setzung)));
        }
        Visible = !drinnen;
        if (drinnen || GetViewport().GetCamera3D() is not { } kamera) return;
        foreach (var (schild, ort) in _schilder)
        {
            var sichtbar = !kamera.IsPositionBehind(ort);
            schild.Visible = sichtbar;
            if (!sichtbar) continue;
            var bild = GetGlobalTransformWithCanvas().AffineInverse() * kamera.UnprojectPosition(ort);
            schild.ResetSize();
            schild.Position = (bild - new Vector2(schild.Size.X / 2, schild.Size.Y)).Round();
        }
    }

    /// <summary>Über der Mitte des Gebäudes (an einer schrägen Front: der schrägen Fläche).</summary>
    public static Vector3 Ort(Startsetzung setzung)
    {
        var g = setzung.Grundstueck;
        var hoehe = FensterStil.Mass("schild_hoehe_dm", "WuerfelMasse") / 10f;
        return g.Front is { } f ? new Vector3((float)f.X, hoehe, (float)f.Z) : new Vector3((float)g.Grundriss.X, hoehe, (float)g.Grundriss.Z);
    }
}
