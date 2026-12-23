using Godot;

namespace Reichsgilde;

/// <summary>
/// Bausteine des neuen Marktfensters („Verkaufstisch“). Alles Aussehen steht im Fenster-Thema (Typen <c>Tisch…</c>); hier wird nur zusammengesetzt.
/// </summary>
public static class Tisch
{
    public static Button Knopf(string text, bool haupt = false) => new() { Text = text, ThemeTypeVariation = haupt ? "TischKnopfHaupt" : "TischKnopf" };

    /// <summary>
    /// Fokus nur über die Tastatur: Nach einem Mausklick gibt der Knopf ihn wieder ab, damit die Leertaste die Pause bleibt.
    /// </summary>
    public static T NurTastenfokus<T>(T knopf) where T : BaseButton
    {
        knopf.GuiInput += e =>
        {
            if (e is InputEventMouseButton { Pressed: false }) knopf.CallDeferred(Control.MethodName.ReleaseFocus);
        };
        return knopf;
    }

    /// <summary>Runder Steinknopf mit einem Zeichen („?“, „✕“).</summary>
    public static Button SteinKnopf(string zeichen, string tooltip)
    {
        var seite = FensterStil.Mass("seite", "TischSteinKnopf");
        return new Button
        {
            Text = zeichen, TooltipText = tooltip, ThemeTypeVariation = "TischSteinKnopf", CustomMinimumSize = new Vector2(seite, seite),
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
        };
    }

    /// <summary>Gemalte Steinplakette mit Bezeichnung und Zahl.</summary>
    public static PanelContainer Plakette(string name, string zahl)
    {
        var tafel = new PanelContainer { ThemeTypeVariation = "TischPlakette" };
        tafel.SetMeta(FensterStil.Stoff, FensterStil.Dunkel); // die Schrift bringt ihre Farbe selbst mit, keine Tinten-Umrechnung
        var zeile = new HBoxContainer();
        tafel.AddChild(zeile);
        zeile.AddChild(new Label { Text = name, ThemeTypeVariation = "TischPlaketteText", SizeFlagsVertical = Control.SizeFlags.ShrinkEnd });
        zeile.AddChild(new Label { Text = zahl, ThemeTypeVariation = "TischPlaketteZahl", SizeFlagsVertical = Control.SizeFlags.ShrinkEnd });
        return tafel;
    }

    /// <summary>Holzvertiefung; Inhalt als Kind.</summary>
    public static PanelContainer Mulde()
    {
        var tafel = new PanelContainer { ThemeTypeVariation = "TischMulde" };
        tafel.SetMeta(FensterStil.Stoff, FensterStil.Dunkel);
        return tafel;
    }

    public static TextureRect Siegel() => Bild("siegel", "TischSiegel");

    public static TextureRect Muenze() => Bild("muenze", "TischMuenze");

    private static TextureRect Bild(string name, string typ)
    {
        var seite = FensterStil.Mass("seite", typ);
        return new TextureRect
        {
            Texture = FensterStil.Thema.GetIcon(name, typ), CustomMinimumSize = new Vector2(seite, seite), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
    }
}

/// <summary>
/// Fensterrahmen aus Bruchstein um einen Grund aus Eichenbrettern, in jeder Größe: die vier Ecken fest, die Kanten gekachelt (nie gedehnt),
/// das letzte Stück abgeschnitten. Der Inhalt liegt als Kind innen. Nicht zu verwechseln mit <see cref="Fensterrahmen"/> (Schließen und Ziehen).
/// </summary>
public partial class SteinRahmen : MarginContainer
{
    private const string Typ = "TischRahmen";

    public SteinRahmen()
    {
        Theme = FensterStil.Thema;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        TextureRepeat = TextureRepeatEnum.Enabled;
        var rand = FensterStil.Mass("breite", Typ) + FensterStil.Mass("abstand", Typ);
        foreach (var seite in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" }) AddThemeConstantOverride(seite, rand);
        SetMeta(FensterStil.Stoff, FensterStil.Dunkel);
        Resized += QueueRedraw;
    }

    public override void _Draw()
    {
        var thema = FensterStil.Thema;
        float b = FensterStil.Mass("breite", Typ);
        // Grund: die Eiche kachelt im eigenen Seitenverhältnis
        var mass = FensterStil.Mass("grund_mass", Typ) / 1000f;
        DrawSetTransform(Vector2.Zero, 0, new Vector2(mass, mass));
        DrawTextureRect(thema.GetIcon("grund", Typ), new Rect2(Vector2.Zero, Size / mass), true);
        DrawSetTransform(Vector2.Zero);

        void Kante(string name, Rect2 ziel, bool quer)
        {
            var bild = thema.GetIcon(name, Typ);
            var je = quer ? bild.GetHeight() / b : bild.GetWidth() / b; // Texturpixel je Einheit
            var stueck = (quer ? bild.GetWidth() : bild.GetHeight()) / je;
            for (float weg = 0, lang = quer ? ziel.Size.X : ziel.Size.Y; weg < lang; weg += stueck)
            {
                var teil = Mathf.Min(stueck, lang - weg);
                var groesse = quer ? new Vector2(teil, b) : new Vector2(b, teil);
                DrawTextureRectRegion(bild, new Rect2(ziel.Position + (quer ? new Vector2(weg, 0) : new Vector2(0, weg)), groesse), new Rect2(Vector2.Zero, groesse * je));
            }
        }
        float breit = Size.X, hoch = Size.Y;
        Kante("kante_o", new Rect2(b, 0, breit - 2 * b, b), quer: true);
        Kante("kante_u", new Rect2(b, hoch - b, breit - 2 * b, b), quer: true);
        Kante("kante_l", new Rect2(0, b, b, hoch - 2 * b), quer: false);
        Kante("kante_r", new Rect2(breit - b, b, b, hoch - 2 * b), quer: false);
        var ecke = new Vector2(b, b);
        DrawTextureRect(thema.GetIcon("ecke_ol", Typ), new Rect2(Vector2.Zero, ecke), false);
        DrawTextureRect(thema.GetIcon("ecke_or", Typ), new Rect2(new Vector2(breit - b, 0), ecke), false);
        DrawTextureRect(thema.GetIcon("ecke_ul", Typ), new Rect2(new Vector2(0, hoch - b), ecke), false);
        DrawTextureRect(thema.GetIcon("ecke_ur", Typ), new Rect2(Size - ecke, ecke), false);
    }
}

/// <summary>
/// Pergamentblatt mit eingerollten Ecken (neun Felder, Kanten und Mitte gekachelt). Der Inhalt liegt als Kind innen und schreibt in dunkler Tinte.
/// </summary>
public partial class PergamentBlatt : MarginContainer
{
    private const string Typ = "TischBlatt";

    public PergamentBlatt()
    {
        Theme = FensterStil.Thema;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        var rand = FensterStil.Mass("abstand", Typ);
        foreach (var seite in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" }) AddThemeConstantOverride(seite, rand);
        SetMeta(FensterStil.Stoff, FensterStil.Pergament);
        Resized += QueueRedraw;
    }

    public override void _Draw()
    {
        var thema = FensterStil.Thema;
        var flaeche = new Rect2(Vector2.Zero, Size);
        // Die Mitte reicht nicht unter die durchsichtigen, eingerollten Ecken
        LadeZeichner.Grund(this, thema.GetIcon("mitte", Typ), flaeche.Grow(-FensterStil.Mass("einzug", Typ)), FensterStil.Mass("kachel", Typ), Vector2.Zero);
        LadeZeichner.Rahmen(this, thema.GetIcon("neun", Typ), flaeche, FensterStil.Mass("quelle", Typ), FensterStil.Mass("breite", Typ), LadeFlaeche.Seiten.Alle);
    }
}
