using Godot;

namespace Reichsgilde;

/// <summary>
/// Schauseite nur für Entwickler (<c>--bausteine=1</c>): alle Bausteine des neuen Marktfensters und alle Waren auf einem Bild, für den Klicktest.
/// Steht im Spiel nirgends als Knopf; ✕ beendet das Programm.
/// </summary>
public partial class BausteinSchauAnzeige : CanvasLayer
{
    public static bool Angefordert => OS.GetCmdlineUserArgs().Contains("--bausteine=1");

    public override void _Ready()
    {
        Layer = 100; // über dem Menü, unter den Tooltips
        var rahmen = new SteinRahmen { MouseFilter = Control.MouseFilterEnum.Stop };
        rahmen.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        AddChild(rahmen);
        var spalte = new VBoxContainer();
        rahmen.AddChild(spalte);

        var kopf = new HBoxContainer();
        spalte.AddChild(kopf);
        kopf.AddChild(Tisch.Plakette("Uhr", "10:30"));
        var kasse = Tisch.Plakette("Kasse", "4.000");
        kasse.GetChild(0).AddChild(Tisch.Muenze());
        kopf.AddChild(kasse);
        kopf.AddChild(new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
        kopf.AddChild(Tisch.SteinKnopf("?", "Runder Steinknopf"));
        var zu = Tisch.SteinKnopf("✕", "Schauseite beenden");
        zu.Pressed += () => GetTree().Quit();
        kopf.AddChild(zu);

        var mulde = Tisch.Mulde();
        spalte.AddChild(mulde);
        var knoepfe = new HBoxContainer();
        mulde.AddChild(knoepfe);
        knoepfe.AddChild(Tisch.Knopf("Kaufen", haupt: true));
        knoepfe.AddChild(Tisch.Knopf("Verkaufen"));
        var gesperrt = Tisch.Knopf("Gesperrt");
        gesperrt.Disabled = true;
        knoepfe.AddChild(gesperrt);
        knoepfe.AddChild(Tisch.Siegel());
        knoepfe.AddChild(Tisch.Muenze());
        var punkte = Tisch.Knopf("Punkte an/aus");
        punkte.Pressed += () => Fenster.WertigkeitPunkteSetzen(!Fenster.WertigkeitPunkte, speichern: false);
        knoepfe.AddChild(punkte);

        var blatt = new PergamentBlatt { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        spalte.AddChild(blatt);
        var rollen = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        blatt.AddChild(rollen);
        var inhalt = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        rollen.AddChild(inhalt);

        if (Datenvorrat.Lesekopie() is not { } daten)
        {
            inhalt.AddChild(new Label { Text = "wirtschaft.json ist nicht lesbar." });
            return;
        }
        var waren = daten.Waren.Keys.Select(ware => (Name: ware, Stufe: Warenwertigkeit.Stufe(daten, ware))).ToList();

        var gross = new HBoxContainer();
        inhalt.AddChild(gross);
        foreach (var name in new[] { "Eisen", "Dolch", "Werkzeug", "Goldkette", "Gold" })
            gross.AddChild(new Warenbild(name, Warenwertigkeit.Stufe(daten, name), gross: true));

        foreach (var gruppe in waren.GroupBy(w => w.Stufe).OrderBy(g => g.Key))
        {
            inhalt.AddChild(new Label { Text = $"{Warenwertigkeit.Wort(gruppe.Key)} ({gruppe.Count()})" });
            var raster = new GridContainer { Columns = 7, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            inhalt.AddChild(raster);
            foreach (var (name, stufe) in gruppe)
            {
                var zelle = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                raster.AddChild(zelle);
                zelle.AddChild(new Warenbild(name, stufe, gross: false));
                zelle.AddChild(new Label { Text = name });
            }
        }
    }
}
