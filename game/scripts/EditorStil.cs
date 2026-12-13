using Godot;

namespace Reichsgilde;

/// <summary>
/// Die Brücke zum Thema des Charaktereditors (<c>res://scenes/editor_thema.tres</c>), nach dem Muster von <see cref="HinterzimmerStil"/>:
/// Aussehen und Maße stehen nur in der .tres-Datei, der Editor (<see cref="CharaktereditorAnzeige"/>, <c>Hauptmenue.Editor.cs</c>) kennt nur die
/// <b>Namen</b> der Typ-Varianten („EdTitel“, „EdKnopf“ …) – nie eine Farbe, Größe oder einen Rand.
/// </summary>
public static class EditorStil
{
    private static Theme? _thema;

    public static Theme Thema => _thema ??= GD.Load<Theme>("res://scenes/editor_thema.tres");

    public const string Familie = "EdFarben", Masse = "EdMasse";

    /// <summary>Nur für Prüfbilder (Startoption <c>--editorregler=alle</c>): auch Regler zeigen, für die der Kopf keinen Formschlüssel hat.</summary>
    public static bool ReglerOhneKopf { get; set; }

    public static Color Farbe(string name) => Thema.GetColor(name, Familie);

    /// <summary>
    /// Die Hautfarbe zu den zwei Hautgenen (Helligkeit wie im Gen: 0 dunkel bis 255 hell, Ton rosig 0 bis grünlich 255): VORLÄUFIGE Mischung aus vier Farben des Themas
    /// für die Vorschau des Editors, bis die Darstellung ihre Farbtafel (Gen → Farbe, derselbe Weg wie im Spiel) liefert.
    /// </summary>
    public static Color HautAusGenen(int helligkeit, int ton)
    {
        var basis = Farbe("haut_dunkel").Lerp(Farbe("haut_hell"), helligkeit / 255f);
        var tint = Farbe("haut_rosig").Lerp(Farbe("haut_gruenlich"), ton / 255f);
        return new Color(basis.R * tint.R, basis.G * tint.G, basis.B * tint.B);
    }

    public static int Mass(string name) => Thema.GetConstant(name, Masse);

    public static Label Text(Node eltern, string text, string variante = "EdName", string breite = "", string tipp = "")
    {
        var label = new Label { Text = text, ThemeTypeVariation = variante, TooltipText = tipp, MouseFilter = Control.MouseFilterEnum.Pass };
        if (breite != "")
        {
            label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            label.CustomMinimumSize = new Vector2(Mass(breite), 0); // Godot kennt beim ersten Aufbau die Breite noch nicht (siehe Hauptmenue.Text)
        }
        eltern.AddChild(label);
        return label;
    }

    /// <summary>Ein Knopf, der sich mit Tastatur und Steuerkreuz anwählen lässt (Fokus „Alle“, anders als im übrigen Hauptmenü).</summary>
    public static Button Knopf(Node eltern, string text, Action aktion, string variante = "EdKnopf", string tipp = "", string breite = "knopf_breite")
    {
        var knopf = new Button { Text = text, ThemeTypeVariation = variante, FocusMode = Control.FocusModeEnum.All, TooltipText = tipp };
        knopf.CustomMinimumSize = new Vector2(breite == "" ? 0 : Mass(breite), Mass("knopf_hoehe"));
        knopf.Pressed += aktion;
        eltern.AddChild(knopf);
        return knopf;
    }

    public static T Container<T>(Node eltern, string variante) where T : Control, new()
    {
        var c = new T { ThemeTypeVariation = variante };
        eltern.AddChild(c);
        return c;
    }

    /// <summary>
    /// Die Schrittleiste „1 Dynastie · 2 Oberhaupt“ oben auf beiden Seiten: der aktive Schritt ist gedrückt, der andere führt dorthin
    /// (freies Vor und Zurück; die Eingaben bleiben stehen).
    /// </summary>
    public static HBoxContainer Schrittleiste(Node eltern, int aktiv, Action zuSchritt1, Action zuSchritt2)
    {
        var leiste = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, Theme = Thema, ThemeTypeVariation = "EdZeile" };
        eltern.AddChild(leiste);
        var eins = Knopf(leiste, "1  Dynastie", zuSchritt1, "EdSchritt", "Name, Wappen, Volk und Glaube des Hauses", "schritt_breite");
        var zwei = Knopf(leiste, "2  Oberhaupt", zuSchritt2, "EdSchritt", "Gesicht, Haut, Haar und Bart des Oberhaupts", "schritt_breite");
        eins.ToggleMode = zwei.ToggleMode = true;
        eins.SetPressedNoSignal(aktiv == 1);
        zwei.SetPressedNoSignal(aktiv == 2);
        eins.Pressed += () => eins.SetPressedNoSignal(aktiv == 1);
        zwei.Pressed += () => zwei.SetPressedNoSignal(aktiv == 2);
        return leiste;
    }
}
