using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;

namespace Reichsgilde;

/// <summary>
/// Der Charaktereditor beim Partiestart, Schritt 2 „Oberhaupt“ (Entscheidung 02.12.2026): links die 3D-Vorschau (<see cref="KopfVorschau"/>), rechts Reiter
/// „Gesicht“ (die Kopfform und die Gesichtsregler), „Haut“ und – von <c>Hauptmenue.Editor.cs</c> angehängt – „Porträt“. Alles Aussehen steht im Thema
/// <c>editor_thema.tres</c> (<see cref="EditorStil"/>); Regler, Köpfe und Hautgrenzen kommen aus dem Katalog (<see cref="EditorKatalog"/>).
/// Die Oberfläche liest den Kern nur: gewählt wird in <see cref="Wahl"/>, geprüft vom Kern beim Start der Partie.
/// </summary>
public partial class CharaktereditorAnzeige : VBoxContainer
{
    private readonly KopfVorschau _vorschau = new();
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
        var rahmen = EditorStil.Container<PanelContainer>(links, "EdVorschauRahmen");
        rahmen.AddChild(_vorschau);
        // Kein Kopf für dieses Volk und Geschlecht: ein klarer Hinweis statt eines leeren Bildes (die Partie lässt sich trotzdem starten)
        _kopfHinweis = EditorStil.Text(rahmen, "", "EdGruppe", "hinweis_vorschau");
        _kopfHinweis.HorizontalAlignment = HorizontalAlignment.Center;
        _kopfHinweis.VerticalAlignment = VerticalAlignment.Center;
        _kopfHinweis.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        _kopfHinweis.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _kopfHinweis.MouseFilter = MouseFilterEnum.Ignore;
        EditorStil.Text(links, "Ziehen dreht den Kopf, das Mausrad zoomt.", "EdHinweis", "vorschau_breite");
        var wuerfel = EditorStil.Container<HBoxContainer>(links, "EdZeile");
        EditorStil.Knopf(wuerfel, "Zufall", Wuerfeln, tipp: "Würfelt Gesicht und Haut innerhalb der Grenzen des Volkes. Die Kopfform bleibt.");
        EditorStil.Knopf(wuerfel, "Zurücksetzen", Zuruecksetzen, tipp: "Alles zurück auf den Vorschlag des Volkes.");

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
        VisibilityChanged += () => { if (IsVisibleInTree()) { _besucht = true; Callable.From(() => _reiter.GrabFocus()).CallDeferred(); } };
        _eingebaut = true;
        Aufbauen();
        // Passt Vorschau und Reiter nicht nebeneinander ins Bild (Hochformat, kleines Fenster), stehen sie untereinander statt waagrecht zu rollen
        TreeEntered += () => { GetViewport().SizeChanged += Anpassen; Callable.From(Anpassen).CallDeferred(); };
        TreeExited += () => { if (GetViewport() is { } v) v.SizeChanged -= Anpassen; };
    }

    private BoxContainer _reihe = null!;
    private float _tafelBreite = -1;

    /// <summary>Vorschau und Reiter nebeneinander, wenn die Oberfläche breit genug ist, sonst untereinander; die Mindestbreite der Tafel gibt dann nach, damit nichts hinausragt.</summary>
    private void Anpassen()
    {
        if (!IsInsideTree() || GetParent() is not Control tafelInhalt) return;
        if (_tafelBreite < 0) _tafelBreite = tafelInhalt.CustomMinimumSize.X;
        var logisch = GetViewportRect().Size.X;
        var bedarf = EditorStil.Mass("vorschau_breite") + EditorStil.Mass("spalte_breite") + EditorStil.Mass("spalte_abstand");
        var stapeln = logisch - EditorStil.Mass("tafel_rand") < bedarf;
        _reihe.Vertical = stapeln;
        // Untereinander ist die Tafel hoch: Vorschau und Reiter niedriger, damit die Knöpfe unten ohne Rollen im Bild stehen
        _vorschau.CustomMinimumSize = new Vector2(EditorStil.Mass("vorschau_breite"), EditorStil.Mass(stapeln ? "vorschau_hoehe_schmal" : "vorschau_hoehe"));
        _reiter.CustomMinimumSize = new Vector2(EditorStil.Mass("spalte_breite"), EditorStil.Mass(stapeln ? "blatt_hoehe_schmal" : "blatt_hoehe"));
        tafelInhalt.CustomMinimumSize = new Vector2(stapeln ? 0 : _tafelBreite, tafelInhalt.CustomMinimumSize.Y);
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
        Wahl = new EditorWahl(volk, geschlecht);
        Aufbauen();
        _hinweis.Text = hinweis ? "Volk oder Geschlecht haben sich geändert: Kopf, Gesichtsregler und Haut stehen wieder auf dem Vorschlag des Volkes." : "";
        return true;
    }

    /// <summary>Neue Partie geöffnet: Der Vorschlag ist noch nicht gesehen, ein Wechsel von Volk oder Geschlecht zählt erst nach dem ersten Besuch von Schritt 2.</summary>
    public void NeuStart()
    {
        _besucht = false;
        _hinweis.Text = "";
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
        _hinweis.Text = "";
        ReglerBauen();
        HautZeigen();
    }

    /// <summary>„Zurücksetzen“: Kopf, Gesichtsregler und Haut wieder auf den Vorschlag des Volkes.</summary>
    private void Zuruecksetzen()
    {
        Wahl = new EditorWahl(_volk, _geschlecht);
        _hinweis.Text = "";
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
                var knopf = EditorStil.Knopf(zeile, $"Kopf {kopf.Nummer}", () => KopfWaehlen(form), tipp: form.Name, breite: "");
                knopf.ToggleMode = true;
                knopf.ButtonGroup = gruppe;
                knopf.ButtonPressed = kopf.Kennung == Wahl.Kopf;
            }
        }
        else
        {
            EditorStil.Text(_kopfListe, "Für dieses Volk und Geschlecht liegt noch kein Kopf vor.", "EdHinweis", "hinweis_breite");
        }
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
                : "Dieser Kopf hat noch keine Formschlüssel für die Gesichtsregler; sie erscheinen, sobald das Kopfpaket sie liefert.", "EdHinweis", "hinweis_breite");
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
            TooltipText = $"{gen.Name}: {gen.Beschreibung}\nMitte des Volkes: {mitte.Mittel}. Ziehen oder mit den Pfeiltasten verstellen.",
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
            TooltipText = "Hebt die Grenzen des Volkes auf: ein freier Farbwähler mit dem ganzen Farbraum. Kinder erben ihre Haut weiter im Rahmen ihres Volkes.",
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
                CustomMinimumSize = new Vector2(EditorStil.Mass("regler_breite"), 0), SizeFlagsHorizontal = SizeFlags.ExpandFill, TooltipText = $"{gen.Name}, im Rahmen des Volkes: {gen.Beschreibung}",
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
            var knopf = EditorStil.Knopf(_schnellwahl, "", () => HautWaehlen(helligkeit, tonWert), tipp: "Hautton", breite: "");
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
            if (Editorgene.FirstOrDefault(g => g.Kennung == paar[0]) is not { } gen) continue;
            var (min, max) = Kopfkatalog.Spanne(gen, _volk);
            Wahl.Werte[gen.Kennung] = Math.Clamp(wert, min, max);
        }
        ReglerBauen();
        HautZeigen();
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

    public void AnsichtSetzen(float grad, int abstandCm) => _vorschau.AnsichtSetzen(grad, abstandCm);

    /// <summary>
    /// Nur für Prüfbilder (<c>--editorbart=&lt;Kennung&gt;[,&lt;Farbe&gt;]</c>, Etappe H3): zeigt diesen Bart auf dem Kopf, wenn <c>haar_baerte.json</c> Daten dafür hat. Farbe: <c>dunkelbraun</c>,
    /// <c>rot</c>, <c>blond</c>, <c>grau</c> (Farben der Werkstatt) oder <c>#rrggbb</c>; ohne Angabe Dunkelbraun. Den Reiter Bart mit Auswahl und Farbe aus den Haargenen baut H4.
    /// </summary>
    public void BartAusOption(string wert)
    {
        var teile = wert.Split(',');
        _vorschau.BartSetzen(teile[0], teile.Length > 1 ? HaarBartKopf.Farbe(teile[1]) : HaarBartKopf.Farbe("dunkelbraun"));
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (IsVisibleInTree() && e is InputEventKey { Pressed: true, Keycode: Key.Escape } && ZurueckAktion is { } zurueck)
        {
            zurueck();
            GetViewport().SetInputAsHandled();
        }
    }
}
