using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;

namespace Reichsgilde;

/// <summary>
/// „Neue Partie“, Schritt 2 „Oberhaupt“ (Charaktereditor, Entscheidung 02.12.2026): Geschlecht und Vorname, links der 3D-Kopf, rechts die Reiter
/// „Gesicht“, „Haut“, „Bart“ (<see cref="CharaktereditorAnzeige"/>) und „Porträt“ (die bisherige Wahl fürs gemalte 2D-Porträt: fünf Gesichter, Haar- und Augenfarbe –
/// sie bleibt, bis es 3D-Porträts gibt). „Partie beginnen“ liegt hier. Aussehen und Maße stehen im Thema <c>editor_thema.tres</c> (<see cref="EditorStil"/>).
/// </summary>
public partial class Hauptmenue
{
    private CharaktereditorAnzeige _editor = null!;
    private Label _editorFehler = null!;

    private void SchrittZweiOeffnen()
    {
        _fehler.Text = _editorFehler.Text = "";
        AussehenZeigen();
        Zeigen(_oberhaupt);
    }

    private PanelContainer OberhauptTafel()
    {
        var tafel = new PanelContainer { Theme = EditorStil.Thema, ThemeTypeVariation = "EdTafel", CustomMinimumSize = new Vector2(EditorStil.Mass("tafel_breite"), 0) };
        var spalte = EditorStil.Container<VBoxContainer>(tafel, "EdSpalte");
        var titel = EditorStil.Text(spalte, "Neue Partie", "EdTitel");
        titel.HorizontalAlignment = HorizontalAlignment.Center;
        EditorStil.Schrittleiste(spalte, 2, () => Zeigen(_neu), () => Zeigen(_oberhaupt));

        var oberhaupt = EditorStil.Container<HBoxContainer>(spalte, "EdZeile");
        EditorStil.Text(oberhaupt, "Oberhaupt", "EdGruppe");
        _geschlecht = new OptionButton { FocusMode = Control.FocusModeEnum.All };
        _geschlecht.AddItem("Patriarch", (int)Geschlecht.Mann);
        _geschlecht.AddItem("Matriarchin", (int)Geschlecht.Frau);
        _geschlecht.ItemSelected += _ => AussehenZeigen();
        oberhaupt.AddChild(_geschlecht);
        _vorname = new LineEdit { PlaceholderText = "Vorname (zufällig)", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        oberhaupt.AddChild(_vorname);

        _editor = new CharaktereditorAnzeige { ZurueckAktion = () => Zeigen(_neu) };
        _editor.WappenSetzen(_wappen);
        spalte.AddChild(_editor);
        var portraetScroll = new ScrollContainer { Name = "Porträt", HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        portraetScroll.AddChild(PortraetReiter());
        _editor.Reiter.AddChild(portraetScroll); // jede Seite im festen Rahmen der Reiter, notfalls rollt sie (die Tafel springt beim Reiterwechsel nicht)

        _editor.Reiter.TabChanged += _ => _editor.PortraetZeigen(_editor.Reiter.GetCurrentTabControl() == portraetScroll);
        _editor.Reiter.MoveChild(portraetScroll, 2); // Porträt behält seine bisherige Nummer für --editorreiter=2
        _editorFehler = EditorStil.Text(spalte, "", "EdFehler", "hinweis_breite");
        var knoepfe = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, Theme = EditorStil.Thema, ThemeTypeVariation = "EdZeile" };
        spalte.AddChild(knoepfe);
        EditorStil.Knopf(knoepfe, "Zurück", () => Zeigen(_neu));
        EditorStil.Knopf(knoepfe, "Partie beginnen", NeuePartieBeginnen);
        var tasten = EditorStil.Text(spalte, "Tab: Feld · Pfeile: Regler · Esc: zurück", "EdHinweis", "hinweis_breite");
        tasten.HorizontalAlignment = HorizontalAlignment.Center;
        _editor.Entbehrlich(titel, nurLeer: false);
        _editor.Entbehrlich(_editorFehler, nurLeer: true);
        _editor.Entbehrlich(tasten, nurLeer: false);
        AussehenZeigen();
        Rollbereich.Einhuellen(tafel);
        return tafel;
    }

    /// <summary>Der Reiter „Porträt“: die bisherige Wahl fürs gemalte Porträt – Gesicht (fünf zur Wahl), Haar und Augen – mit großem Bild.</summary>
    private Control PortraetReiter()
    {
        // Die fünf Gesichter stehen über die ganze Breite, darunter Bild und Farben: So bleibt der Reiter so schmal wie die übrigen
        var seite = new VBoxContainer { Name = "Porträt", ThemeTypeVariation = "EdSpalte", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        EditorStil.Text(seite, "Gemaltes Ersatzporträt", "EdHinweis", "hinweis_schmal");
        EditorStil.Text(seite, "Gesicht", "EdGruppe");
        var gesichter = EditorStil.Container<HBoxContainer>(seite, "EdZeile");
        var gruppe = new ButtonGroup();
        for (var i = 0; i < Aussehenspalette.Gesichter; i++)
        {
            var nummer = i;
            var knopf = new Button
            {
                ThemeTypeVariation = "EdKnopf", ToggleMode = true, ButtonGroup = gruppe, FocusMode = Control.FocusModeEnum.All, ButtonPressed = i == _gesicht,
                CustomMinimumSize = new Vector2(PortraetAnzeige.Klein + 8, PortraetAnzeige.Klein + 8),
            };
            var bild = PortraetAnzeige.Neu(PortraetAnzeige.Klein, lebendig: false);
            bild.Name = "EditorPortraet";
            bild.MouseFilter = Control.MouseFilterEnum.Ignore;
            bild.CustomMinimumSize = Vector2.Zero;
            knopf.AddChild(bild);
            bild.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect, Control.LayoutPresetMode.KeepSize, 4);
            knopf.Pressed += () => { _gesicht = nummer; AussehenZeigen(); };
            gesichter.AddChild(knopf);
            _gesichter.Add((knopf, bild));
        }
        var reihe = EditorStil.Container<HBoxContainer>(seite, "EdZeile");
        var links = EditorStil.Container<VBoxContainer>(reihe, "EdSpalte");
        _portraet = PortraetAnzeige.Neu(PortraetAnzeige.Gross);
        _portraet.Name = "EditorPortraet";
        links.AddChild(_portraet);
        _aussehenText = EditorStil.Text(links, "", "EdHinweis", "portraet_breite", "Die Vorschau zeigt Kopf, Haar und Bart. Die gemalten Bilder bleiben als Rückfall erhalten.");
        _aussehenText.HorizontalAlignment = HorizontalAlignment.Center;
        var rechts = EditorStil.Container<VBoxContainer>(reihe, "EdSpalte");
        rechts.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        EditorStil.Text(rechts, "Haar", "EdGruppe");
        _haarWahl = EditorStil.Container<HFlowContainer>(rechts, "EdZeile");
        EditorStil.Text(rechts, "Augen", "EdGruppe");
        _augenWahl = EditorStil.Container<HFlowContainer>(rechts, "EdZeile");
        PaletteFuellen();
        return seite;
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Startoptionen (docs/STARTOPTIONEN.md)
    // ═════════════════════════════════════════════════════════════════════════

    private static string? EditorOption(string name) =>
        OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith($"--{name}="))?[(name.Length + 3)..];

    /// <summary><c>--charaktereditor=1|2</c>: 0 = nicht angefordert.</summary>
    private static int EditorSchrittOption() => EditorOption("charaktereditor") switch { "1" => 1, "2" => 2, _ => 0 };

    /// <summary><c>--editorregler=alle</c> (auch in einer Liste <c>kennung:wert,alle</c>): Regler ohne Formschlüssel mitzeigen, nur für Prüfbilder.</summary>
    private static bool EditorReglerAlle() => EditorOption("editorregler") is { } w && w.Split(',').Contains("alle");

    private void EditorOptionenAnwenden()
    {
        if (EditorOption("editorkopf") is { } kopfNummer && int.TryParse(kopfNummer, out var nummer)) _editor.KopfAusOption(nummer);
        if (EditorOption("editorregler") is { } regler) _editor.ReglerAusOption(regler);
        if (EditorOption("editorfarben") == "alle") _editor.AlleFarbenSetzen(true);
        if (EditorOption("editorbart") is { } bart) _editor.BartAusOption(bart);
        if (EditorOption("editorbewegung") is { } bewegung) _editor.BewegungAusOption(bewegung);
        if (EditorOption("editorreiter") is { } reiter)
        {
            var index = reiter.ToLowerInvariant() switch { "gesicht" => 0, "haut" => 1, "porträt" or "portraet" => 2, "bart" => 3, _ => int.TryParse(reiter, out var n) ? n : 0 };
            _editor.Reiter.CurrentTab = Math.Clamp(index, 0, _editor.Reiter.GetTabCount() - 1);
        }
        if (EditorOption("editordrehung") is { } drehung)
        {
            var teile = drehung.Split(':');
            float.TryParse(teile[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var grad);
            var zoom = teile.Length > 1 && int.TryParse(teile[1], out var cm) ? cm : 0;
            _editor.AnsichtSetzen(grad, zoom);
        }
        if (EditorOption("editorwappen")?.Split(',') is [var eins, var zwei] && Enum.TryParse<Tinktur>(eins, true, out var farbe1) && Enum.TryParse<Tinktur>(zwei, true, out var farbe2))
        {
            _wappen = _wappen with { Farbe1 = farbe1, Farbe2 = farbe2 };
            WappenZeigen();
        }
        _editor.AnsichtAusOption(EditorOption("editoransicht"), EditorOption("editorkleid"));
        if (EditorOption("editorprobe") is { } probe) _editor.ProbeStarten(probe);
        SchrittZweiOeffnen();
    }
}
