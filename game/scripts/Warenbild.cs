using Godot;

namespace Reichsgilde;

/// <summary>
/// Gemaltes Warenbild im Stahlrahmen der Wertigkeit, mit gemaltem Schatten und auf Wunsch Punkten. Maße und Farben stehen im Fenster-Thema unter
/// „Warenbild“. Der Tooltip (Name und Wertigkeit, Rahmen in ihrer Farbe) ist gleich gesetzt; weitere Zeilen hängt der Aufrufer an <see cref="Control.TooltipText"/>.
/// </summary>
public partial class Warenbild : Control
{
    private const string Typ = "Warenbild";
    private Texture2D? _bild;
    private string _anfang = "";
    private int _stufe;
    private readonly bool _gross;

    /// <summary>Längerer Tooltip, erst beim Zeigen gebaut; ohne ihn gilt <see cref="Control.TooltipText"/>.</summary>
    public Func<string>? Tipp { get; set; }

    public override string _GetTooltip(Vector2 atPosition) => Tipp?.Invoke() ?? TooltipText;

    public static Color Farbe(int stufe) => FensterStil.Farbe($"wertigkeit_{stufe}", Typ);

    public Warenbild(string ware, int stufe, bool gross)
        : this(gross)
    {
        Zeige(ware, stufe);
    }

    private Warenbild(bool gross)
    {
        _gross = gross;
        Seite = FensterStil.Mass(gross ? "gross" : "klein", Typ);
        SizeFlagsHorizontal = SizeFlagsVertical = SizeFlags.ShrinkCenter;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        MouseFilter = MouseFilterEnum.Pass;
    }

    /// <summary>Ein anderes Bild im schlichten Rahmen (Karren), ohne Tooltip.</summary>
    public static Warenbild MitBild(Texture2D bild, bool gross)
    {
        var rahmen = new Warenbild(gross);
        rahmen.BildSetzen(bild);
        return rahmen;
    }

    public static string Pfad(string ware) => "res://assets/oberflaeche/waren/" + Warenwertigkeit.Dateiname(ware);

    /// <summary>
    /// Das gemalte Bild; fehlt es (neue oder umbenannte Ware), das alte Warensymbol ohne seinen Rahmen, sonst null (dann steht der Anfangsbuchstabe).
    /// </summary>
    private static Texture2D? Laden(string ware)
    {
        if (ResourceLoader.Exists(Pfad(ware))) return Vorladen.Laden<Texture2D>(Pfad(ware));
        if (WarenIcons.Icon(ware) is not { } alt) return null;
        var rand = alt.GetSize() * (FensterStil.Mass("ersatz_rand", Typ) / 1000f);
        return new AtlasTexture { Atlas = alt, Region = new Rect2(rand, alt.GetSize() - 2 * rand) };
    }

    /// <summary>Kantenlänge in Einheiten.</summary>
    public float Seite
    {
        get => CustomMinimumSize.X;
        set => CustomMinimumSize = new Vector2(value, value);
    }

    /// <summary>Wechselt die Ware, ohne das Steuerelement neu zu bauen.</summary>
    public void Zeige(string ware, int stufe)
    {
        _bild = Laden(ware);
        _anfang = ware.Length > 0 ? ware[..1] : "?";
        _stufe = stufe;
        TooltipText = Warenwertigkeit.Wort(stufe);
        Tooltips.Merken(this, ware, Farbe(stufe));
        QueueRedraw();
    }

    public void BildSetzen(Texture2D bild)
    {
        if (_bild == bild) return;
        _bild = bild;
        QueueRedraw();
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
        var innen = rahmen.Grow(-Anteil(_gross ? "einzug_gross" : "einzug_klein"));
        if (_bild is not null) DrawTextureRect(_bild, innen, false);
        else BuchstabeZeichnen(innen);
        DrawTextureRect(thema.GetIcon($"{(_gross ? "rahmen" : "rahmen_klein")}_{_stufe}", Typ), rahmen, false);
        if (Fenster.WertigkeitPunkte && _stufe > 0) PunkteZeichnen(rahmen);
    }

    private void BuchstabeZeichnen(Rect2 innen)
    {
        DrawRect(innen, FensterStil.Farbe("punkt_grund", Typ));
        var schrift = Schriften.Text;
        var groesse = (int)(innen.Size.Y * 0.6f);
        var grundlinie = innen.Position.Y + (innen.Size.Y + schrift.GetAscent(groesse) - schrift.GetDescent(groesse)) / 2;
        DrawString(schrift, new Vector2(innen.Position.X, grundlinie), _anfang, HorizontalAlignment.Center, innen.Size.X, groesse, Farbe(_stufe));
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
