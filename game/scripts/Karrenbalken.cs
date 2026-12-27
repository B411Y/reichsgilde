using Godot;

namespace Reichsgilde;

/// <summary>
/// Der Balken neben einem Warenplatz: von unten gefüllt, grün solange Platz ist, rot wenn voll, mit Schraffur in einer Holznut.
/// Farben im Fenster-Thema unter „KarrenFenster“, Wert aus <see cref="Karrenrechnung.Balken"/>.
/// </summary>
public partial class Karrenbalken : Control
{
    private readonly float _anteil;
    private readonly bool _voll;

    public Karrenbalken(int menge, int hoechst, int breite, int hoehe)
    {
        (_anteil, _voll) = Karrenrechnung.Balken(menge, hoechst);
        CustomMinimumSize = new Vector2(breite, hoehe);
        SizeFlagsVertical = SizeFlags.ShrinkBegin;
        MouseFilter = MouseFilterEnum.Ignore;
    }

    private static Color Farbe(string name) => FensterStil.Farbe(name, "KarrenFenster");

    public override void _Draw()
    {
        var nut = new Rect2(Vector2.Zero, Size);
        DrawRect(nut, Farbe("nut"));
        var innen = nut.Grow(-1);
        var fuellung = new Rect2(innen.Position.X, innen.End.Y - innen.Size.Y * _anteil, innen.Size.X, innen.Size.Y * _anteil);
        if (fuellung.Size.Y > 0)
        {
            DrawRect(fuellung, Farbe(_voll ? "voll" : "platz"));
            var strich = Farbe("schraffur");
            for (var y = fuellung.Position.Y + 3; y < fuellung.End.Y; y += 4)
            {
                var oben = Math.Max(fuellung.Position.Y, y - fuellung.Size.X);
                DrawLine(new Vector2(fuellung.Position.X, y), new Vector2(fuellung.Position.X + (y - oben), oben), strich, 1, true);
            }
        }
        DrawRect(nut, Farbe("kante"), false, 1);
    }
}
