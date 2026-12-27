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
            // Bis zum verzögerten Aufruf kann das Blatt samt Knopf schon entfernt sein: erst dort prüfen
            if (e is InputEventMouseButton { Pressed: false })
                Callable.From(() => { if (GodotObject.IsInstanceValid(knopf) && knopf.IsInsideTree()) knopf.ReleaseFocus(); }).CallDeferred();
        };
        return knopf;
    }

    /// <summary>Quadratischer Holzknopf mit einem Zeichen („?“, „×“, „+“). Keine runden Knöpfe (Nutzer 23.12.2026).</summary>
    public static Button QuadratKnopf(string zeichen, string tooltip)
    {
        var seite = FensterStil.Mass("seite", "TischKnopfQuadrat");
        return new Button
        {
            Text = zeichen, TooltipText = tooltip, ThemeTypeVariation = "TischKnopfQuadrat", CustomMinimumSize = new Vector2(seite, seite),
            SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
        };
    }

    /// <summary>Quadratknopf mit gezeichneter Nadel zum Festhalten; gedrückt bleibt er eingedrückt.</summary>
    public static Button NadelKnopf(string tooltip)
    {
        var knopf = QuadratKnopf("", tooltip);
        knopf.ToggleMode = true;
        knopf.Draw += () =>
        {
            var farbe = knopf.GetThemeColor(knopf.ButtonPressed ? "font_pressed_color" : "font_color");
            float s = knopf.Size.X;
            var versatz = knopf.ButtonPressed ? Vector2.One : Vector2.Zero;
            var kopf = new Vector2(0.64f, 0.34f) * s + versatz;
            knopf.DrawLine(new Vector2(0.27f, 0.73f) * s + versatz, kopf, farbe, s * 0.055f, true);
            knopf.DrawCircle(kopf, s * 0.13f, farbe, true, -1, true);
        };
        return knopf;
    }

    /// <summary>Gemalte Steinplakette mit Bezeichnung und Zahl.</summary>
    public static PanelContainer Plakette(string name, string zahl)
    {
        var tafel = new PanelContainer { ThemeTypeVariation = "TischPlakette" };
        tafel.SetMeta(FensterStil.Stoff, FensterStil.Dunkel); // die Schrift bringt ihre Farbe selbst mit, keine Tinten-Umrechnung
        var zeile = new HBoxContainer();
        tafel.AddChild(zeile);
        // Wort und Zahl auf einer Grundlinie: Beide stehen unten bündig, die kleinere Schrift um den Unterschied der Unterlängen höher
        var wort = new MarginContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkEnd, MouseFilter = Control.MouseFilterEnum.Ignore };
        wort.AddThemeConstantOverride("margin_bottom", FensterStil.Mass("grundlinie", "TischPlakette"));
        zeile.AddChild(wort);
        wort.AddChild(new Label { Text = name, ThemeTypeVariation = "TischPlaketteText" });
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

    /// <summary>Wachssiegel mit Ausrufezeichen.</summary>
    public static TextureRect Siegel()
    {
        var siegel = Bild("siegel", "TischSiegel");
        var zeichen = new Label
        {
            Text = "!", ThemeTypeVariation = "TischSiegelText", HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        zeichen.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        siegel.AddChild(zeichen);
        siegel.MouseFilter = Control.MouseFilterEnum.Pass;
        return siegel;
    }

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
    private readonly string Typ;

    /// <param name="typ">Typ im Thema: „TischRahmen“ oder die schmale Fassung „TischRahmenSchmal“ (Leiste beim Setzen).</param>
    public SteinRahmen(string typ = "TischRahmen")
    {
        Typ = typ;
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
        foreach (var seite in new[] { "margin_top", "margin_bottom" }) AddThemeConstantOverride(seite, rand);
        SeitenAbstand(FensterStil.Mass("abstand_seite", Typ));
        SetMeta(FensterStil.Stoff, FensterStil.Pergament);
        Resized += QueueRedraw;
    }

    public void SeitenAbstand(int rand)
    {
        AddThemeConstantOverride("margin_left", rand);
        AddThemeConstantOverride("margin_right", rand);
    }

    public override void _Draw()
    {
        var thema = FensterStil.Thema;
        var flaeche = new Rect2(Vector2.Zero, Size);
        // Die Mitte nur innerhalb des Randes: unter den eingerollten, durchsichtigen Ecken stünden sonst eckige Stufen
        LadeZeichner.Grund(this, thema.GetIcon("mitte", Typ), flaeche.Grow(-FensterStil.Mass("breite", Typ)), FensterStil.Mass("kachel", Typ), Vector2.Zero);
        LadeZeichner.Rahmen(this, thema.GetIcon("neun", Typ), flaeche, FensterStil.Mass("quelle", Typ), FensterStil.Mass("breite", Typ), LadeFlaeche.Seiten.Alle);
    }
}

/// <summary>Marktlage: gezeichnetes Dreieck (die Schrift hat nur ein winziges) und die Prozentzahl, in der Farbe des Schrifttyps.</summary>
public partial class TischLage : HBoxContainer
{
    private readonly string _typ;
    private readonly Control _pfeil;
    private readonly Label _zahl = new() { VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
    private int _vorzeichen;

    /// <param name="typ">Anfang der Schrifttypen: „…Gut“, „…Schlecht“, „…Gleich“.</param>
    public TischLage(string typ)
    {
        _typ = typ;
        _zahl.ThemeTypeVariation = typ + "Gleich";
        MouseFilter = MouseFilterEnum.Ignore;
        var groesse = new Vector2(FensterStil.Mass("pfeil_breite", "TischFenster"), FensterStil.Mass("pfeil_hoehe", "TischFenster"));
        _pfeil = new Control { CustomMinimumSize = groesse, SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
        _pfeil.Draw += () =>
        {
            if (_vorzeichen == 0) return;
            float b = _pfeil.Size.X, h = _pfeil.Size.Y;
            var ecken = _vorzeichen > 0 ? new[] { new Vector2(b / 2, 0), new Vector2(b, h), new Vector2(0, h) }
                                        : new[] { new Vector2(0, 0), new Vector2(b, 0), new Vector2(b / 2, h) };
            _pfeil.DrawColoredPolygon(ecken, _zahl.GetThemeColor("font_color"));
        };
        AddChild(_pfeil);
        AddChild(_zahl);
    }

    public void Setzen(double preis, double grundpreis)
    {
        var text = Marktrechnung.Lage(preis, grundpreis);
        _vorzeichen = text[0] == '▲' ? 1 : text[0] == '▼' ? -1 : 0;
        if (_vorzeichen != 0) text = text[2..];
        var typ = _typ + Marktrechnung.Richtung(preis, grundpreis) switch { 1 => "Gut", -1 => "Schlecht", _ => "Gleich" };
        _pfeil.Visible = _vorzeichen != 0;
        if (_zahl.Text == text && _zahl.ThemeTypeVariation == typ) return;
        _zahl.Text = text;
        _zahl.ThemeTypeVariation = typ;
        _pfeil.QueueRedraw();
    }
}

/// <summary>
/// Weicher Auslauf am unteren Rand einer Liste auf Pergament: derselbe gekachelte Grund wie das Blatt, von durchsichtig zu deckend.
/// </summary>
public partial class PergamentAuslauf : Control
{
    private const string Typ = "TischBlatt";
    private readonly PergamentBlatt _blatt;

    public int Hoehe => FensterStil.Mass("auslauf", Typ);

    public PergamentAuslauf(PergamentBlatt blatt)
    {
        _blatt = blatt;
        MouseFilter = MouseFilterEnum.Ignore;
        TextureRepeat = TextureRepeatEnum.Enabled;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
        SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
        OffsetTop = -Hoehe;
        Resized += QueueRedraw;
    }

    public override void _Draw()
    {
        float breite = FensterStil.Mass("breite", Typ), kachel = FensterStil.Mass("kachel", Typ);
        var versatz = GlobalPosition - _blatt.GlobalPosition - new Vector2(breite, breite); // im Raster des Blatts
        var ecken = new[] { Vector2.Zero, new Vector2(Size.X, 0), Size, new Vector2(0, Size.Y) };
        var frei = new Color(1, 1, 1, 0);
        DrawPolygon(ecken, new[] { frei, frei, Colors.White, Colors.White }, ecken.Select(p => (versatz + p) / kachel).ToArray(), FensterStil.Thema.GetIcon("mitte", Typ));
    }
}
