using Godot;

namespace Reichsgilde;

/// <summary>
/// Die Pergamentliste der neuen Fenster: Spaltenköpfe über einem rollenden Feld, das unten weich ausläuft, mit zuklappbaren Gruppen.
/// </summary>
public static class TischListe
{
    public sealed record Teile(PergamentBlatt Blatt, HBoxContainer Kopf, VBoxContainer Zeilen, PergamentAuslauf Auslauf);

    public static Teile Neu()
    {
        var blatt = new PergamentBlatt { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        var spalte = new VBoxContainer();
        blatt.AddChild(spalte);
        var kopf = new HBoxContainer(); // Spaltenköpfe über den Zahlen, außerhalb des Rollbereichs
        spalte.AddChild(kopf);
        var feld = new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill, ClipContents = true };
        spalte.AddChild(feld);
        var rolle = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true };
        rolle.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        feld.AddChild(rolle);
        var auslauf = new PergamentAuslauf(blatt);
        feld.AddChild(auslauf); // unten läuft die Liste weich ins Pergament aus, statt eine Zeile hart zu schneiden
        var zeilen = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        zeilen.AddThemeConstantOverride("separation", 0);
        rolle.AddChild(zeilen);
        return new Teile(blatt, kopf, zeilen, auslauf);
    }

    /// <summary>Eine Gruppe mit Zwischenzeile; ein Klick klappt sie zu und auf. Die Zwischenzeilen rollen mit. Zeilen kommen in das Ergebnis.</summary>
    public static VBoxContainer Gruppe(Teile liste, string name, HashSet<string> zugeklappt)
    {
        var kopfzeile = Tisch.NurTastenfokus(new Button { ThemeTypeVariation = "TischGruppenZeile", Alignment = HorizontalAlignment.Left });
        kopfzeile.AddToGroup("rg_pfeiltasten");
        liste.Zeilen.AddChild(kopfzeile);
        var inhalt = new VBoxContainer();
        inhalt.AddThemeConstantOverride("separation", 0);
        liste.Zeilen.AddChild(inhalt);
        void Zeigen()
        {
            var zu = zugeklappt.Contains(name);
            inhalt.Visible = !zu;
            kopfzeile.Text = $"{(zu ? "▶" : "▼")}  {name.ToUpperInvariant()}";
        }
        kopfzeile.Pressed += () =>
        {
            if (!zugeklappt.Remove(name)) zugeklappt.Add(name);
            Zeigen();
        };
        Zeigen();
        return inhalt;
    }

    /// <summary>Nach der letzten Gruppe: Platz, damit die letzte Zeile frei über dem Auslauf steht.</summary>
    public static void Abschliessen(Teile liste) =>
        liste.Zeilen.AddChild(new Control { CustomMinimumSize = new Vector2(0, liste.Auslauf.Hoehe), MouseFilter = Control.MouseFilterEnum.Ignore });
}
