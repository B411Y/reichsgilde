using Godot;

namespace Reichsgilde;

/// <summary>
/// Gemaltes Warenbild im Stahlrahmen der Wertigkeit, mit gemaltem Schatten und auf Wunsch Punkten. Maße und Farben stehen im Fenster-Thema unter
/// „Warenbild“. Der Tooltip (Name und Wertigkeit, Rahmen in ihrer Farbe) ist gleich gesetzt; weitere Zeilen hängt der Aufrufer an <see cref="Control.TooltipText"/>.
/// </summary>
public partial class Warenbild : Control
{
    private const string Typ = "Warenbild";
    private readonly Texture2D _bild;
    private readonly int _stufe;
    private readonly bool _gross;

    public static Color Farbe(int stufe) => FensterStil.Farbe($"wertigkeit_{stufe}", Typ);

    public Warenbild(string ware, int stufe, bool gross)
    {
        _bild = GD.Load<Texture2D>("res://assets/oberflaeche/waren/" + Warenwertigkeit.Dateiname(ware));
        _stufe = stufe;
        _gross = gross;
        var seite = FensterStil.Mass(gross ? "gross" : "klein", Typ);
        CustomMinimumSize = new Vector2(seite, seite);
        SizeFlagsHorizontal = SizeFlagsVertical = SizeFlags.ShrinkCenter;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        MouseFilter = MouseFilterEnum.Pass;
        TooltipText = Warenwertigkeit.Wort(stufe);
        Tooltips.Merken(this, ware, Farbe(stufe));
    }

    public override void _EnterTree() => Fenster.WertigkeitPunkteGeaendert += QueueRedraw;
    public override void _ExitTree() => Fenster.WertigkeitPunkteGeaendert -= QueueRedraw;

    public override void _Draw()
    {
        var seite = Mathf.Min(Size.X, Size.Y);
        var rahmen = new Rect2((Size - new Vector2(seite, seite)) / 2, new Vector2(seite, seite));
        float Anteil(string name) => seite * FensterStil.Mass(name, Typ) / 1000f;
        var thema = FensterStil.Thema;
        DrawTextureRect(thema.GetIcon("schatten", Typ), rahmen.Grow((Anteil("schatten") - seite) / 2), false);
        DrawTextureRect(_bild, rahmen.Grow(-Anteil(_gross ? "einzug_gross" : "einzug_klein")), false);
        DrawTextureRect(thema.GetIcon($"{(_gross ? "rahmen" : "rahmen_klein")}_{_stufe}", Typ), rahmen, false);
        if (Fenster.WertigkeitPunkte && _stufe > 0) PunkteZeichnen(rahmen);
    }

    /// <summary>Ein bis drei Punkte auf dunklem Grund unten rechts im Bild – für alle, denen die Rahmenfarbe nicht reicht.</summary>
    private void PunkteZeichnen(Rect2 rahmen)
    {
        float punkt = FensterStil.Mass("punkt", Typ), abstand = FensterStil.Mass("punkt_abstand", Typ);
        var groesse = new Vector2(_stufe * punkt + (_stufe + 1) * abstand, punkt + 2 * abstand);
        var ecke = rahmen.End - groesse - new Vector2(abstand, abstand) * 2;
        DrawRect(new Rect2(ecke, groesse), FensterStil.Farbe("punkt_grund", Typ));
        for (var i = 0; i < _stufe; i++)
            DrawCircle(ecke + new Vector2(abstand + punkt / 2 + i * (punkt + abstand), abstand + punkt / 2), punkt / 2, Farbe(_stufe), true, -1, true);
    }
}
