using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;

namespace Reichsgilde;

/// <summary>
/// Der Charaktereditor beim Partiestart, Schritt 2 „Oberhaupt“ (Entscheidung 02.12.2026): links die 3D-Vorschau (<see cref="KopfVorschau"/>), rechts Reiter
/// „Gesicht“ (die Kopfform und die Gesichtsregler), „Haut“, „Bart“ und – von <c>Hauptmenue.Editor.cs</c> angehängt – „Porträt“. Alles Aussehen steht im Thema
/// <c>editor_thema.tres</c> (<see cref="EditorStil"/>); Regler, Köpfe und Hautgrenzen kommen aus dem Katalog (<see cref="EditorKatalog"/>).
/// Die Oberfläche liest den Kern nur: gewählt wird in <see cref="Wahl"/>, geprüft vom Kern beim Start der Partie.
/// </summary>
public partial class CharaktereditorAnzeige : VBoxContainer
{
    private readonly KopfVorschau _vorschau = new() { MitFigur = true };
    private Button _ansichtKopf = null!, _ansichtFigur = null!;
    private CheckBox _leinen = null!;
    private Label _ladeHinweis = null!;
    private readonly TabContainer _reiter = new();
    private readonly VBoxContainer _gesichtSeite = new();
    private readonly VBoxContainer _hautSeite = new();
    private readonly Label _hinweis;
    private Label _kopfHinweis = null!;
    private VBoxContainer _kopfListe = null!;
    private VBoxContainer _reglerListe = null!;
    private Control _hautRaster = null!;
    private ColorRect _hautMuster = null!;
    private readonly Dictionary<string, HSlider> _hautRegler = new();
    private ColorPicker _farbwaehler = null!;
    private CheckBox _alleFarben = null!;
    private HBoxContainer _schnellwahl = null!;
    private bool _eingebaut, _ladeHaut, _besucht;

    private Volk _volk = Volk.Mensch;
    private Geschlecht _geschlecht = Geschlecht.Mann;
    private bool _gesetzt;

    private static IReadOnlyList<GenVorlage> Editorgene => Kopfkatalog.Editorgene(Erbgutvorlage.Standard);

    internal Texture2D KopfBild => _vorschau.Bild;
    public EditorWahl Wahl { get; private set; } = new(Volk.Mensch, Geschlecht.Mann);

    /// <summary>Der Reiter-Container, damit der Hauptmenü-Teil den Reiter „Porträt“ anhängen kann.</summary>
    public TabContainer Reiter => _reiter;

    /// <summary>Esc auf dieser Seite (zurück zu Schritt 1).</summary>
    public Action? ZurueckAktion { get; set; }

    public CharaktereditorAnzeige()
    {
        Theme = EditorStil.Thema;
        ThemeTypeVariation = "EdSpalte";
        _hinweis = EditorStil.Text(this, "", "EdHinweis", "hinweis_breite");

        // Ein BoxContainer statt HBoxContainer: nur er lässt sich auf „untereinander“ umstellen (Vertical)
        var reihe = _reihe = new BoxContainer();
        reihe.AddThemeConstantOverride("separation", EditorStil.Mass("spalte_abstand"));
        AddChild(reihe);
        var links = EditorStil.Container<VBoxContainer>(reihe, "EdSpalte");
        _vorschauSpalte = links;
        var rahmen = EditorStil.Container<PanelContainer>(links, "EdVorschauRahmen");
        rahmen.AddChild(_vorschau);
        // Kein Kopf für dieses Volk und Geschlecht: ein klarer Hinweis statt eines leeren Bildes (die Partie lässt sich trotzdem starten)
        _kopfHinweis = EditorStil.Text(rahmen, "", "EdGruppe", "hinweis_vorschau");
        _kopfHinweis.HorizontalAlignment = HorizontalAlignment.Center;
        _kopfHinweis.VerticalAlignment = VerticalAlignment.Center;
        _kopfHinweis.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        _kopfHinweis.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _kopfHinweis.MouseFilter = MouseFilterEnum.Ignore;
        _ladeHinweis = EditorStil.Text(rahmen, "Figur wird geladen …", "EdName");
        _ladeHinweis.HorizontalAlignment = HorizontalAlignment.Center;
        _ladeHinweis.SizeFlagsVertical = SizeFlags.ShrinkEnd;
        _ladeHinweis.MouseFilter = MouseFilterEnum.Ignore;
        var bedienung = EditorStil.Text(links, "Ziehen dreht, das Mausrad zoomt.", "EdHinweis", "vorschau_breite");
        Entbehrlich(_hinweis, nurLeer: true);
        Entbehrlich(bedienung, nurLeer: false);
        AnsichtBauen(links);
        var wuerfel = EditorStil.Container<HBoxContainer>(links, "EdZeile");
        EditorStil.Knopf(wuerfel, "Zufall", Wuerfeln);
        EditorStil.Knopf(wuerfel, "Zurücksetzen", Zuruecksetzen);

        _reiter.ThemeTypeVariation = "EdReiter";
        _reiter.CustomMinimumSize = new Vector2(EditorStil.Mass("spalte_breite"), EditorStil.Mass("blatt_hoehe"));
        _reiter.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _reiter.FocusMode = FocusModeEnum.All;
        reihe.AddChild(_reiter);
        _gesichtSeite.Name = "Gesicht";
        _hautSeite.Name = "Haut";
        _reiter.AddChild(_gesichtSeite);
        var hautScroll = new ScrollContainer { Name = "Haut", HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _hautSeite.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        hautScroll.AddChild(_hautSeite);
        _reiter.AddChild(hautScroll);
        GesichtBauen();
        HautBauen();
        _reiter.AddChild(_bartSeite);
        VisibilityChanged += () => { if (IsVisibleInTree()) { _besucht = true; Anpassen(); Callable.From(() => _reiter.GrabFocus()).CallDeferred(); } };
        _eingebaut = true;
        Aufbauen();
        // Passt Vorschau und Reiter nicht nebeneinander ins Bild (Hochformat, kleines Fenster), stehen sie untereinander statt waagrecht zu rollen
        TreeEntered += () => { GetViewport().SizeChanged += Anpassen; Callable.From(Anpassen).CallDeferred(); };
        TreeExiting += () => { if (GetViewport() is { } v) v.SizeChanged -= Anpassen; }; // nicht TreeExited: Dann gibt es kein Fenster mehr, und beim Umhängen hinge Anpassen doppelt daran
    }

    /// <summary>„Kopf“ und „Ganze Figur“ springen zu den Enden des Zooms, dazwischen ist keiner gedrückt. „Leinenwäsche“ zeigt den Körper ohne Stadtkleidung.</summary>
    private void AnsichtBauen(Control links)
    {
        var zeile = EditorStil.Container<HBoxContainer>(links, "EdZeile");
        _ansichtKopf = EditorStil.Knopf(zeile, "Kopf", _vorschau.KopfAnsicht, breite: "");
        _ansichtFigur = EditorStil.Knopf(zeile, "Ganze Figur", _vorschau.FigurAnsicht, breite: "");
        _ansichtKopf.ToggleMode = _ansichtFigur.ToggleMode = true;
        _leinen = new CheckBox { Text = "Leinenwäsche", ThemeTypeVariation = "EdHaken", FocusMode = FocusModeEnum.All };
        _leinen.Toggled += an => _vorschau.Stadtkleid = !an;
        zeile.AddChild(_leinen);
        _vorschau.AnsichtGeaendert += AnsichtZeigen;
        _vorschau.FigurGeladen += () =>
        {
            BartZeigen(); // der Hinweis unter dem Bart steht erst jetzt fest
            _optionAnsicht?.Invoke();
            _optionAnsicht = null;
        };
        AnsichtZeigen();
    }

    /// <summary>Die Stadtkleidung trägt die Farben des Wappens aus Schritt 1.</summary>
    public void WappenSetzen(Wappen wappen) => _vorschau.Hauswappen = wappen;

    /// <summary>Der Reiter „Porträt“ ist offen: Er zeigt dasselbe Bild wie die Vorschau, darum immer den Kopf in Stadtkleidung.</summary>
    public void PortraetZeigen(bool offen) => _vorschau.Portraetmodus = offen;

    private void AnsichtZeigen()
    {
        _ladeHinweis.Visible = _vorschau.FigurLaedt;
        _ansichtFigur.SetPressedNoSignal(_vorschau.GanzGewaehlt);
        _ansichtKopf.SetPressedNoSignal(!_vorschau.GanzGewaehlt && _vorschau.Figuranteil < .02f);
        var grund = _vorschau.Portraetmodus ? "Der Reiter „Porträt“ zeigt den Kopf in Stadtkleidung." : _vorschau.FigurFehlt;
        _ansichtFigur.Disabled = _leinen.Disabled = grund.Length > 0;
        _ansichtFigur.TooltipText = _leinen.TooltipText = grund;
    }

    private BoxContainer _reihe = null!;
    private Control _vorschauSpalte = null!;
    private readonly List<(Label Zeile, bool NurLeer)> _entbehrlich = [];
    private float _tafelBreite = -1;

    /// <summary>Diese Zeile der Tafel fällt weg, wenn die Höhe knapp ist. Mit <paramref name="nurLeer"/> nur, solange nichts darin steht.</summary>
    internal void Entbehrlich(Label zeile, bool nurLeer) => _entbehrlich.Add((zeile, nurLeer));

    private void HinweisZeigen(string text)
    {
        _hinweis.Text = text;
        Anpassen();
    }

    /// <summary>
    /// Vorschau und Reiter nebeneinander, wenn die Oberfläche breit genug ist, sonst untereinander; die Mindestbreite der Tafel gibt dann nach, damit nichts hinausragt.
    /// Nebeneinander richtet sich die Höhe der Vorschau nach dem Fenster: Figur und Knöpfe stehen zusammen im Bild (große Oberfläche, niedriges Fenster).
    /// </summary>
    internal void Anpassen()
    {
        if (!IsInsideTree() || GetParent() is not Control tafelInhalt) return;
        if (_tafelBreite < 0) _tafelBreite = tafelInhalt.CustomMinimumSize.X;
        var logisch = GetViewportRect().Size;
        var bedarf = EditorStil.Mass("vorschau_breite") + EditorStil.Mass("spalte_breite") + EditorStil.Mass("spalte_abstand");
        var stapeln = logisch.X - EditorStil.Mass("tafel_rand") < bedarf;
        _reihe.Vertical = stapeln;
        tafelInhalt.CustomMinimumSize = new Vector2(stapeln ? 0 : _tafelBreite, tafelInhalt.CustomMinimumSize.Y);
        float vorschau = EditorStil.Mass(stapeln ? "vorschau_hoehe_schmal" : "vorschau_hoehe"), blatt = EditorStil.Mass(stapeln ? "blatt_hoehe_schmal" : "blatt_hoehe");
        void Setzen(float hoehe, float reiter)
        {
            _vorschau.CustomMinimumSize = new Vector2(EditorStil.Mass("vorschau_breite"), hoehe);
            _reiter.CustomMinimumSize = new Vector2(EditorStil.Mass("spalte_breite"), reiter);
        }
        // Wie hoch die Vorschau sein darf, damit die Tafel ohne Rollen ins Fenster passt. In der Reihe zählt nur die linke Spalte: Die Reiter rollen selbst, und
        // ein frisch gebauter Hinweis darin hat noch keine Breite. Er gälte als viele Zeilen hoch, und Titel und Hinweise verschwänden ohne Grund.
        float Frei(bool knapp)
        {
            foreach (var (zeile, nurLeer) in _entbehrlich) zeile.Visible = !knapp || nurLeer && zeile.Text.Length > 0;
            Setzen(vorschau, 0);
            var platz = logisch.Y - 2 * Rollbereich.StandardAbstand - EditorStil.Thema.GetStylebox("panel", "EdTafel").GetMinimumSize().Y;
            var uebrig = tafelInhalt.GetCombinedMinimumSize().Y - _reihe.GetCombinedMinimumSize().Y + _vorschauSpalte.GetCombinedMinimumSize().Y;
            return platz - (uebrig - vorschau);
        }
        var frei = Frei(false);
        if (stapeln)
        {
            Setzen(vorschau, blatt);
            return;
        }
        if (frei < EditorStil.Mass("vorschau_hoehe_knapp")) frei = Frei(true);
        vorschau = Mathf.Clamp(Mathf.Floor(frei), EditorStil.Mass("vorschau_hoehe_min"), vorschau);
        Setzen(vorschau, 0);
        Setzen(vorschau, Mathf.Min(blatt, _vorschauSpalte.GetCombinedMinimumSize().Y));
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Volk und Geschlecht
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Volk und Geschlecht kommen aus Schritt 1 und der Wahl rechts oben. Ändert sich eines, springen Kopf, Regler und Haut auf den Vorschlag des Volkes zurück
    /// (die Spannen sind je Volk anders) und ein Hinweis sagt es. Gibt zurück, ob zurückgesetzt wurde.
    /// </summary>
    public bool Setzen(Volk volk, Geschlecht geschlecht)
    {
        if (_gesetzt && volk == _volk && geschlecht == _geschlecht) return false;
        var hinweis = _gesetzt && _besucht; // nur nach einem echten Wechsel, nicht beim ersten Öffnen der Seite
        _volk = volk;
        _geschlecht = geschlecht;
        _gesetzt = true;
        _frisur = "";
        Wahl = new EditorWahl(volk, geschlecht);
        Aufbauen();
        HinweisZeigen(hinweis ? "Volk oder Geschlecht geändert: alles auf dem Vorschlag des Volkes." : "");
        return true;
    }

    /// <summary>Neue Partie geöffnet: Der Vorschlag ist noch nicht gesehen, ein Wechsel von Volk oder Geschlecht zählt erst nach dem ersten Besuch von Schritt 2.</summary>
    public void NeuStart()
    {
        _besucht = false;
        if (_frisur.Length > 0)
        {
            _frisur = "";
            BartSeiteBauen();
            FrisurZeigen();
        }
        HinweisZeigen("");
    }

    /// <summary>
    /// „Zufall“: würfelt alle Gesichtsregler und die Hautgene im Rahmen des Volkes (Kopfform bleibt, freie Hautfarbe fällt weg). Nur Oberflächenzufall vor Partiebeginn:
    /// Der Kern bekommt später fertige Werte. Eine verbotene Mischung (<see cref="EditorWahl.Fehler"/>) wird neu gewürfelt.
    /// </summary>
    private void Wuerfeln()
    {
        var zufall = new RandomNumberGenerator();
        zufall.Randomize();
        var gene = Editorgene.Where(g => Kopfkatalog.IstGesichtsgen(g) || g.Kennung is Kopfkatalog.HautHelligkeit or Kopfkatalog.HautTon).ToList();
        for (var versuch = 0; versuch < 20; versuch++)
        {
            foreach (var gen in gene)
            {
                var (min, max) = Kopfkatalog.Spanne(gen, _volk);
                Wahl.Werte[gen.Kennung] = zufall.RandiRange(min, max);
            }
            Wahl.FreieHaut = null;
            if (Wahl.Fehler(_volk, _geschlecht) is null) break;
        }
        HinweisZeigen("");
        ReglerBauen();
        HautZeigen();
    }

    /// <summary>„Zurücksetzen“: Kopf, Gesichtsregler und Haut wieder auf den Vorschlag des Volkes.</summary>
    private void Zuruecksetzen()
    {
        _frisur = "";
        Wahl = new EditorWahl(_volk, _geschlecht);
        HinweisZeigen("");
        Aufbauen();
    }

    public string? Fehler() => Wahl.Fehler(_volk, _geschlecht);

    // ═════════════════════════════════════════════════════════════════════════
    //  Reiter „Gesicht“
    // ═════════════════════════════════════════════════════════════════════════

    private void GesichtBauen()
    {
        EditorStil.Text(_gesichtSeite, "Grundform", "EdGruppe");
        _kopfListe = EditorStil.Container<VBoxContainer>(_gesichtSeite, "EdSpalte");
        var scroll = new ScrollContainer { SizeFlagsVertical = SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _gesichtSeite.AddChild(scroll);
        _reglerListe = EditorStil.Container<VBoxContainer>(scroll, "EdSpalte");
        _reglerListe.SizeFlagsHorizontal = SizeFlags.ExpandFill;
    }

    private void Aufbauen()
    {
        if (!_eingebaut) return;
        // Kopfformen des Volkes: nur die, zu denen es ein Modell gibt (weniger als vier oder keine sind möglich)
        UiHilfe.KinderEntfernen(_kopfListe);
        var koepfe = Kopfkatalog.KoepfeFuer(_volk, _geschlecht).Where(k => EditorKoepfe.Vorhanden(k.Name)).ToList();
        if (koepfe.Count > 0 && koepfe.All(k => k.Kennung != Wahl.Kopf)) Wahl.Kopf = koepfe[0].Kennung;
        if (koepfe.Count > 0)
        {
            var zeile = EditorStil.Container<HBoxContainer>(_kopfListe, "EdZeile");
            var gruppe = new ButtonGroup();
            foreach (var kopf in koepfe)
            {
                var form = kopf;
                var knopf = EditorStil.Knopf(zeile, $"Kopf {kopf.Nummer}", () => KopfWaehlen(form), breite: "");
                knopf.ToggleMode = true;
                knopf.ButtonGroup = gruppe;
                knopf.ButtonPressed = kopf.Kennung == Wahl.Kopf;
            }
        }
        else
        {
            EditorStil.Text(_kopfListe, "Für dieses Volk und Geschlecht liegt noch kein Kopf vor.", "EdHinweis", "hinweis_breite");
        }
        BartSeiteBauen();
        KopfZeigen(koepfe.FirstOrDefault(k => k.Kennung == Wahl.Kopf));
        HautZeigen();
    }

    private void KopfWaehlen(Kopfform kopf)
    {
        Wahl.Kopf = kopf.Kennung;
        KopfZeigen(kopf);
    }

    private void KopfZeigen(Kopfform? kopf)
    {
        var da = kopf is not null && _vorschau.KopfLaden(kopf.Name);
        if (kopf is null) _vorschau.KopfLaden("");
        _kopfHinweis.Text = da || EditorStil.ReglerOhneKopf ? "" : $"Für {_volk.Einzahl()} ({(_geschlecht == Geschlecht.Mann ? "Mann" : "Frau")}) gibt es noch keinen Kopf. Die Partie lässt sich trotzdem starten.";
        BartZeigen();
        FrisurZeigen();
        ReglerBauen(); // der neue Kopf kann andere Formschlüssel haben
    }

    /// <summary>Die Gesichtsregler: nur die, für die der Kopf einen Formschlüssel hat (außer mit <c>--editorregler=alle</c>), nach Gruppen geordnet; Name und Tooltip aus der Vorlage.</summary>
    private void ReglerBauen()
    {
        UiHilfe.KinderEntfernen(_reglerListe);
        var gesicht = Editorgene.Where(Kopfkatalog.IstGesichtsgen).ToList();
        var sichtbar = gesicht.Where(g => EditorKoepfe.Form(g.Kennung) is { } f && (EditorStil.ReglerOhneKopf || _vorschau.HatFormschluessel(f.Formschluessel))).ToList();
        if (sichtbar.Count == 0)
        {
            EditorStil.Text(_reglerListe, _kopfHinweis.Text != ""
                ? "Ohne Kopf gibt es keine Gesichtsregler."
                : "Für diesen Kopf gibt es noch keine Gesichtsregler.", "EdHinweis", "hinweis_breite");
            return;
        }
        foreach (var (name, gene) in EditorGruppen.Ordnen(sichtbar))
        {
            EditorStil.Text(_reglerListe, name, "EdGruppe");
            foreach (var gen in gene) ReglerZeile(gen);
        }
        foreach (var gen in sichtbar) FormZeigen(gen);
    }

    private void ReglerZeile(GenVorlage gen)
    {
        var (min, max) = Kopfkatalog.Spanne(gen, _volk);
        var mitte = gen.Grenzen(_volk);
        var zeile = EditorStil.Container<HBoxContainer>(_reglerListe, "EdZeile");
        zeile.CustomMinimumSize = new Vector2(0, EditorStil.Mass("zeile_hoehe"));
        var label = EditorStil.Text(zeile, gen.Name, "EdName", tipp: gen.Beschreibung);
        label.CustomMinimumSize = new Vector2(EditorStil.Mass("name_breite"), 0);
        var schieber = new HSlider
        {
            ThemeTypeVariation = "EdRegler", MinValue = min, MaxValue = max, Step = EditorStil.Mass("regler_schritt"),
            Value = Wahl.Werte[gen.Kennung], FocusMode = FocusModeEnum.All, SizeFlagsVertical = SizeFlags.ShrinkCenter,
            CustomMinimumSize = new Vector2(EditorStil.Mass("regler_breite"), 0), SizeFlagsHorizontal = SizeFlags.ExpandFill,

        };
        schieber.SetMeta(Tooltips.NichtFesthalten, true);
        schieber.SetMeta(Tooltips.NaheMeta, true); // Tooltip direkt am Regler; Ziehen darf ihn nicht festheften (NichtFesthalten)
        schieber.ValueChanged += wert =>
        {
            Wahl.Werte[gen.Kennung] = (int)wert;
            FormZeigen(gen);
        };
        zeile.AddChild(schieber);
    }

    /// <summary>Gen 0–255 → Formschlüssel −1…1: Volksmittel = 0, die Enden des Wertebereichs = ±1 (je Seite linear), mal der Grenze des Reglers (<c>editor_formschluessel.json</c>).</summary>
    private void FormZeigen(GenVorlage gen)
    {
        if (EditorKoepfe.Form(gen.Kennung) is not { } zeile) return;
        var mittel = gen.Grenzen(_volk).Mittel;
        var wert = Wahl.Werte[gen.Kennung];
        var form = wert >= mittel ? (mittel >= 255 ? 0f : (wert - mittel) / (255f - mittel)) : (mittel <= 0 ? 0f : (wert - mittel) / (float)mittel);
        _vorschau.FormSetzen(zeile.Formschluessel, form * zeile.Grenze);
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Reiter „Haut“
    // ═════════════════════════════════════════════════════════════════════════

    private void HautBauen()
    {
        _alleFarben = new CheckBox
        {
            Text = "Alle Farben erlauben", ThemeTypeVariation = "EdHaken", FocusMode = FocusModeEnum.All,
            TooltipText = "Hebt die Grenzen des Volkes auf: freie Farbwahl. Kinder erben ihre Haut weiter im Rahmen ihres Volkes.",
        };
        _alleFarben.Toggled += an =>
        {
            Wahl.FreieHaut = an ? FarbeAlsHaut(HautAusGenen()) : null;
            HautZeigen();
        };
        _hautSeite.AddChild(_alleFarben);

        var oben = EditorStil.Container<HBoxContainer>(_hautSeite, "EdZeile");
        oben.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _hautMuster = new ColorRect { CustomMinimumSize = new Vector2(EditorStil.Mass("farbfeld"), EditorStil.Mass("farbfeld")), SizeFlagsVertical = SizeFlags.ShrinkBegin };
        oben.AddChild(_hautMuster);
        var regler = EditorStil.Container<VBoxContainer>(oben, "EdSpalte");
        _hautRaster = regler;
        regler.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        foreach (var gen in Editorgene.Where(g => g.Kennung is Kopfkatalog.HautHelligkeit or Kopfkatalog.HautTon))
        {
            var zeile = EditorStil.Container<HBoxContainer>(regler, "EdZeile");
            zeile.CustomMinimumSize = new Vector2(0, EditorStil.Mass("zeile_hoehe"));
            var label = EditorStil.Text(zeile, gen.Name, "EdName", tipp: gen.Beschreibung);
            label.CustomMinimumSize = new Vector2(EditorStil.Mass("name_breite"), 0);
            var kennung = gen.Kennung;
            var schieber = new HSlider
            {
                ThemeTypeVariation = "EdRegler", Step = EditorStil.Mass("regler_schritt"), FocusMode = FocusModeEnum.All, SizeFlagsVertical = SizeFlags.ShrinkCenter,
                CustomMinimumSize = new Vector2(EditorStil.Mass("regler_breite"), 0), SizeFlagsHorizontal = SizeFlags.ExpandFill
            };
            schieber.SetMeta(Tooltips.NichtFesthalten, true);
            schieber.SetMeta(Tooltips.NaheMeta, true);
            schieber.ValueChanged += wert =>
            {
                if (_ladeHaut) return;
                Wahl.Werte[kennung] = (int)wert;
                HautMusterZeigen();
            };
            _hautRegler[kennung] = schieber;
            zeile.AddChild(schieber);
        }

        _farbwaehler = new ColorPicker
        {
            EditAlpha = false, HexVisible = false, PresetsVisible = false, SamplerVisible = false, ColorModesVisible = false, CanAddSwatches = false,
            Visible = false, Theme = EditorStil.Thema,
        };
        _farbwaehler.ColorChanged += farbe =>
        {
            Wahl.FreieHaut = FarbeAlsHaut(farbe);
            HautMusterZeigen();
        };
        _hautSeite.AddChild(_farbwaehler);

        EditorStil.Text(_hautSeite, "Schnellwahl im Rahmen des Volkes", "EdGruppe");
        _schnellwahl = EditorStil.Container<HBoxContainer>(_hautSeite, "EdZeile");
    }

    private static Hautfarbe FarbeAlsHaut(Color f) => new(f.R8, f.G8, f.B8);

    private Color HautAusGenen() => EditorStil.HautAusGenen(Wahl.Werte[Kopfkatalog.HautHelligkeit], Wahl.Werte[Kopfkatalog.HautTon]);

    /// <summary>Zeigt die Grenzen des Volkes an den Hautreglern (oder den freien Farbwähler) und die Schnellwahl.</summary>
    private void HautZeigen()
    {
        _ladeHaut = true;
        _alleFarben.SetPressedNoSignal(Wahl.FreieHaut is not null);
        foreach (var gen in Editorgene.Where(g => _hautRegler.ContainsKey(g.Kennung)))
        {
            var (min, max) = Kopfkatalog.Spanne(gen, _volk);
            var regler = _hautRegler[gen.Kennung];
            regler.MinValue = min;
            regler.MaxValue = max;
            regler.Value = Math.Clamp(Wahl.Werte[gen.Kennung], min, max);
            regler.Editable = max > min;
        }
        _ladeHaut = false;
        _hautRaster.Visible = Wahl.FreieHaut is null;
        _farbwaehler.Visible = Wahl.FreieHaut is not null;
        if (Wahl.FreieHaut is { } frei) _farbwaehler.Color = Color.Color8((byte)frei.Rot, (byte)frei.Gruen, (byte)frei.Blau);
        UiHilfe.KinderEntfernen(_schnellwahl);
        var hell = Editorgene.First(g => g.Kennung == Kopfkatalog.HautHelligkeit);
        var ton = Editorgene.First(g => g.Kennung == Kopfkatalog.HautTon);
        var (hMin, hMax) = Kopfkatalog.Spanne(hell, _volk);
        for (var i = 0; i < 5; i++)
        {
            var helligkeit = (int)Math.Round(Mathf.Lerp(hMax, hMin, i / 4f)); // hell bis dunkel (Gen: 255 = hell), der Ton bleibt in der Mitte des Volkes
            var tonWert = ton.Grenzen(_volk).Mittel;
            var knopf = EditorStil.Knopf(_schnellwahl, "", () => HautWaehlen(helligkeit, tonWert), breite: "");
            knopf.CustomMinimumSize = new Vector2(EditorStil.Mass("schnellfeld"), EditorStil.Mass("schnellfeld"));
            var muster = new ColorRect { Color = EditorStil.HautAusGenen(helligkeit, tonWert), MouseFilter = MouseFilterEnum.Ignore };
            knopf.AddChild(muster);
            muster.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect, LayoutPresetMode.KeepSize, 6);
        }
        HautMusterZeigen();
    }

    private void HautWaehlen(int helligkeit, int ton)
    {
        Wahl.Werte[Kopfkatalog.HautHelligkeit] = helligkeit;
        Wahl.Werte[Kopfkatalog.HautTon] = ton;
        Wahl.FreieHaut = null;
        HautZeigen();
    }

    private void HautMusterZeigen()
    {
        var farbe = Wahl.FreieHaut is { } f ? Color.Color8((byte)f.Rot, (byte)f.Gruen, (byte)f.Blau) : HautAusGenen();
        _hautMuster.Color = farbe;
        _vorschau.HautSetzen(farbe);
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Startoptionen und Tasten
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Für Bilder: Regler aus <c>kennung:wert,…</c> setzen (Gen-Kennung aus <c>erbgut.json</c>, Wert 0–255; nur Gene des Editors, im Rahmen ihrer Spanne).</summary>
    public void ReglerAusOption(string liste)
    {
        foreach (var teil in liste.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var paar = teil.Split(':');
            if (paar.Length != 2 || !int.TryParse(paar[1], out var wert)) continue;
            if (!Wahl.Werte.ContainsKey(paar[0]) || Erbgutvorlage.Standard.Gen(paar[0]) is not { } gen) continue;
            var (min, max) = Kopfkatalog.Spanne(gen, _volk);
            Wahl.Werte[gen.Kennung] = Math.Clamp(wert, min, max);
        }
        ReglerBauen();
        HautZeigen();
        BartSeiteBauen();
        BartZeigen();
        FrisurZeigen();
    }

    /// <summary>Für Bilder (<c>--editorkopf=1..4</c>): wählt das Gesicht mit dieser Nummer, wenn es für Volk und Geschlecht ein Modell gibt.</summary>
    public void KopfAusOption(int nummer)
    {
        if (Kopfkatalog.KoepfeFuer(_volk, _geschlecht).FirstOrDefault(k => k.Nummer == nummer && EditorKoepfe.Vorhanden(k.Name)) is not { } kopf) return;
        Wahl.Kopf = kopf.Kennung;
        Aufbauen();
    }

    public void AlleFarbenSetzen(bool an)
    {
        Wahl.FreieHaut = an ? FarbeAlsHaut(HautAusGenen()) : null;
        HautZeigen();
    }

    /// <summary>Für Bilder: <c>--editoransicht=kopf|figur</c> und <c>--editorkleid=stadt|leinen</c>.</summary>
    public void AnsichtAusOption(string? ansicht, string? kleid)
    {
        if (kleid != null) _leinen.ButtonPressed = kleid == "leinen";
        if (ansicht == "figur") (_optionAnsicht += _vorschau.FigurAnsicht)();
    }

    // Ein Prüfbild fragt die Ansicht ab, bevor der Körper geladen ist, danach noch einmal.
    private Action? _optionAnsicht;

    public void AnsichtSetzen(float grad, int bildhoeheCm) => (_optionAnsicht += () => _vorschau.AnsichtSetzen(grad, bildhoeheCm))();

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (IsVisibleInTree() && e is InputEventKey { Pressed: true, Keycode: Key.Escape } && ZurueckAktion is { } zurueck)
        {
            zurueck();
            GetViewport().SetInputAsHandled();
        }
    }
}
