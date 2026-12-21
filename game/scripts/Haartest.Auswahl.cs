using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;

namespace Reichsgilde;

// Der Farbvergleich bleibt unter --haartest erreichbar. Der Einzelkopf nutzt
// Kamera, Beleuchtung, Haut, Haaransatz und Bewegung des Charaktereditors.
public partial class Haartest
{
    private static readonly Volk[] Voelker = [Volk.Mensch, Volk.Zwerg, Volk.Elb, Volk.Halbling, Volk.Ork, Volk.Oger];
    private readonly List<OptionButton> _felder = new();
    private KopfVorschau _ansicht = null!;
    private Label _befund = null!;
    private CheckButton _tress = null!, _drehen = null!;
    private string _geladen = "";
    private string[] _koepfe = [], _haare = [], _baerte = [];
    private static readonly Color[] Toene = [HaarFarbe.AusWerten(HaarFarbe.Dunkelbraun),
        HaarFarbe.AusWerten(HaarFarbe.Rot), HaarFarbe.AusWerten(HaarFarbe.Blond), HaarFarbe.Grau, new Color("261d19")];

    private void Pruefszene()
    {
        var flaeche = new HBoxContainer();
        AddChild(flaeche);
        flaeche.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        _ansicht = new KopfVorschau { Name = "Vorschau", CustomMinimumSize = Vector2.Zero,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        flaeche.AddChild(_ansicht);
        var tafel = new PanelContainer { CustomMinimumSize = new Vector2(410, 0) };
        tafel.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = new Color("20262a"),
            ContentMarginLeft = 24, ContentMarginRight = 24, ContentMarginTop = 18, ContentMarginBottom = 18 });
        flaeche.AddChild(tafel);
        var rollen = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true };
        tafel.AddChild(rollen);
        var liste = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        liste.AddThemeConstantOverride("separation", 6);
        rollen.AddChild(liste);
        Label Text(string wert, int groesse = 16)
        {
            var label = new Label { Text = wert, AutowrapMode = TextServer.AutowrapMode.WordSmart };
            label.AddThemeFontSizeOverride("font_size", groesse);
            label.AddThemeColorOverride("font_color", new Color(groesse > 16 ? "efd5a1" : "dddcd4"));
            liste.AddChild(label);
            return label;
        }
        Text("Haar und Bart", 28);
        foreach (var titel in new[] { "Volk   ·   V", "Geschlecht   ·   G", "Kopf   ·   K", "Frisur   ·   F", "Bart   ·   B", "Farbe   ·   C" })
        {
            Text(titel);
            var reihe = new HBoxContainer();
            liste.AddChild(reihe);
            int i = _felder.Count;
            void Pfeil(int schritt)
            {
                var taste = new Button { Text = schritt < 0 ? "‹" : "›", CustomMinimumSize = new Vector2(40, 36) };
                taste.Pressed += () => Weiter(i, schritt);
                reihe.AddChild(taste);
            }
            Pfeil(-1);
            var feld = new OptionButton { FitToLongestItem = false, ClipText = true, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            feld.GetPopup().MaxSize = new Vector2I(0, 480);
            feld.ItemSelected += _ => Wechsel(i);
            reihe.AddChild(feld);
            _felder.Add(feld);
            Pfeil(1);
        }
        Fuellen(0, Voelker.Select(v => v.ToString()), 1);
        Fuellen(5, ["Dunkelbraun", "Kupferrot", "Blond", "Grau", "Schwarz"], 1);
        _tress = new CheckButton { Text = "TressFX   ·   T", Disabled = !HaarBartKopf.TressfxDa, ButtonPressed = HaarBartKopf.TressfxDa };
        _drehen = new CheckButton { Text = "Kopfdrehung   ·   Leertaste" };
        liste.AddChild(_tress);
        liste.AddChild(_drehen);
        _tress.Toggled += _ => Wechsel(6);
        _drehen.Toggled += an => _ansicht.BewegungSetzen(an ? "pruefen" : "");
        liste.AddChild(new HSeparator());
        Text("Ziehen oder ← → zum Drehen\nMausrad oder + / − zum Zoomen\nUmschalt + Buchstabe geht zurück\nEsc beendet die Prüfung");
        _befund = Text("", 17);
        Wechsel(0);
        _ansicht.GrabFocus();
    }

    private void Fuellen(int nr, IEnumerable<string> namen, int auswahl)
    {
        var feld = _felder[nr];
        feld.Clear();
        foreach (var name in namen) feld.AddItem(name);
        feld.Select(Math.Clamp(auswahl, 0, feld.ItemCount - 1));
        feld.Disabled = feld.ItemCount < 2;
        foreach (var knopf in feld.GetParent().GetChildren().OfType<Button>())
            knopf.Disabled = feld.Disabled;
    }

    private void Weiter(int nr, int schritt)
    {
        var feld = _felder[nr];
        if (feld.Disabled) return;
        feld.Select((feld.Selected + feld.ItemCount + schritt) % feld.ItemCount);
        Wechsel(nr);
    }

    private void Wechsel(int nr)
    {
        int Wahl(int i) => _felder[i].Selected;
        var volk = Voelker[Wahl(0)];
        bool kahl = volk is Volk.Ork or Volk.Oger;
        if (nr == 0) Fuellen(1, kahl ? ["Mann"] : ["Mann", "Frau"], Wahl(1));
        var art = Wahl(1) == 1 ? Geschlecht.Frau : Geschlecht.Mann;
        var gruppe = KopfVorschau.Haargruppe(volk, art);
        if (nr < 2)
        {
            string? haar = _haare.ElementAtOrDefault(Wahl(3)), bart = _baerte.ElementAtOrDefault(Wahl(4));
            _koepfe = Enumerable.Range(1, kahl ? 2 : 4)
                .Select(i => $"{volk.ToString().ToLowerInvariant()}_{(art == Geschlecht.Frau ? "w" : "m")}{i}").ToArray();
            Fuellen(2, _koepfe.Select((_, i) => $"Kopf {i+1}"), Wahl(2));
            var formen = KopfVorschau.Auswahl(gruppe).ToList();
            _haare = ["", .. formen.Select(f => f.Id)];
            Fuellen(3, formen.Select(f => f.Id.ToUpperInvariant() + " · " + f.Name).Prepend("Ohne Haar"),
                Array.IndexOf(_haare, haar ?? "zm09"));
            var baerte = Bartkatalog.BaerteFuer(volk, art);
            _baerte = ["", .. baerte.Select(b => b.Kennung)];
            Fuellen(4, baerte.Select(b => b.Name).Prepend("Kein Bart"), Array.IndexOf(_baerte, bart ?? "kurzbart9"));
        }
        var kopf = _koepfe[Wahl(2)];
        if (kopf != _geladen || nr == 6)
        {
            _ansicht.Ruheform = !_tress.ButtonPressed;
            if (!_ansicht.KopfLaden(kopf)) { _geladen = ""; _befund.Text = "Kopf fehlt · " + kopf; return; }
            _geladen = kopf;
            int Gen(string id) => Erbgutvorlage.Standard.Gen(id)!.Grenzen(volk).Mittel;
            _ansicht.HautSetzen(kahl ? new Color("96856a") : EditorStil.HautAusGenen(Gen(Kopfkatalog.HautHelligkeit), Gen(Kopfkatalog.HautTon)));
        }
        var farbe = Toene[Wahl(5)];
        var id = _baerte[Wahl(4)];
        var ok = _ansicht.FrisurSetzen(_haare[Wahl(3)], farbe);
        _ansicht.BartSetzen(id, farbe);
        _befund.Text = !ok ? "Haar konnte nicht geladen werden" :
            id != "" && _ansicht.Bart?.Kennung != id ? "Bart konnte nicht geladen werden" :
            kahl ? "Dieser Kopf bleibt kahl" :
            _ansicht.Bart?.Ruhebild == true ? "Bart in Ruheform" :
            _tress.Disabled ? "TressFX fehlt · Ruheform" : $"{_haare.Length - 1} Frisuren · {_baerte.Length - 1} Bärte";
    }

    public override void _Input(InputEvent e)
    {
        if (_felder.Count == 0 || e is not InputEventKey { Pressed: true } k || _felder.Any(f => f.GetPopup().Visible)) return;
        int nr = Array.IndexOf(new[] { Key.V, Key.G, Key.K, Key.F, Key.B, Key.C }, k.Keycode);
        if (nr >= 0 && !k.Echo) Weiter(nr, k.ShiftPressed ? -1 : 1);
        else if (k.Keycode == Key.T && !_tress.Disabled && !k.Echo) _tress.ButtonPressed = !_tress.ButtonPressed;
        else if (k.Keycode == Key.Space && !k.Echo) _drehen.ButtonPressed = !_drehen.ButtonPressed;
        else if (k.Keycode is Key.Left or Key.Right or Key.Plus or Key.Minus or Key.Equal or Key.KpAdd or Key.KpSubtract)
            _ansicht._GuiInput(k);
        else return;
        GetViewport().SetInputAsHandled();
    }
}
