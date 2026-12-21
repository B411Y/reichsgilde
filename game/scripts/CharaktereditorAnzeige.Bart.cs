using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;

namespace Reichsgilde;

public partial class CharaktereditorAnzeige
{
    private readonly VBoxContainer _bartSeite = new() { Name = "Bart", ThemeTypeVariation = "EdSpalte" };
    private readonly List<(Button Knopf, string Kennung)> _bartKnoepfe = new();
    private Label _bartHinweis = null!;
    private ColorRect _haarMuster = null!;
    private ColorRect? _bartMuster;
    private Button? _bartWieHaar;
    private HSlider? _bartHell, _bartRot;
    private Color? _prueffarbe;

    private string _frisur = "";
    private readonly Dictionary<string, Button> _frisurKnoepfe = new();
    private Label? _frisurHinweis, _frisurTitel;

    private void FrisurenBauen(Node liste)
    {
        _frisurKnoepfe.Clear();
        _frisurHinweis = null;
        _reiter.SetTabTitle(_bartSeite.GetIndex(), Wahl.Bartwuchs is null ? "Haar" : "Haar und Bart");

        _frisurTitel = EditorStil.Text(liste, "Frisur", "EdGruppe");
        _frisurTitel.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var raster = BartRaster(liste);
        var gruppe = new ButtonGroup();
        void Knopf(string id, string name)
        {
            var knopf = EditorStil.Knopf(raster, name, () =>
            {
                _frisur = id;
                FrisurZeigen();
            }, "EdBartKnopf", name, breite: "");
            knopf.ToggleMode = true;
            knopf.ButtonGroup = gruppe;
            knopf.ButtonPressed = id == _frisur;
            _frisurKnoepfe[id] = knopf;
            knopf.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            knopf.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        }
        Knopf("", "Ohne Haar");
        string herkunft = "";
        foreach (var (id, name) in KopfVorschau.Auswahl(KopfVorschau.Haargruppe(_volk, _geschlecht)))
        {
            if (id[..^2] != herkunft)
            {
                herkunft = id[..^2];
                var titel = herkunft switch
                {
                    "m" or "f" => "Menschen", "zm" or "zw" => "Zwerge",
                    "em" or "ew" => "Elben", _ => "Halblinge"
                };
                EditorStil.Text(liste, titel + (herkunft is "f" or "zw" or "ew" or "hw" ? " · Frauen" : " · Männer"), "EdGruppe");
                raster = BartRaster(liste);
            }
            Knopf(id, name);
        }
        _frisurHinweis = EditorStil.Text(liste, "", "EdHinweis");
        _frisurHinweis.AutowrapMode = TextServer.AutowrapMode.WordSmart;
    }

    /// <summary><c>--editorfrisur=&lt;Kennung&gt;</c> (z. B. <c>f01</c>, <c>m02</c>): wählt die Frisur für Prüfbilder.</summary>
    public void FrisurAusOption(string id)
    {
        if (!_frisurKnoepfe.ContainsKey(id.ToLowerInvariant())) return;
        _frisur = id.ToLowerInvariant();
        if (_frisurKnoepfe.TryGetValue(_frisur, out var knopf)) knopf.ButtonPressed = true;
        FrisurZeigen();
    }

    /// <summary><c>--editorbewegung</c>: siehe <see cref="KopfVorschau.BewegungSetzen"/>.</summary>
    public void BewegungAusOption(string art) => _vorschau.BewegungSetzen(art.ToLowerInvariant());

    private void FrisurZeigen()
    {
        Wahl.Frisur = Frisurwahl.Gen(KopfVorschau.Haargruppe(_volk, _geschlecht), _frisur);
        if (_frisurTitel != null && _frisurKnoepfe.TryGetValue(_frisur, out var knopf))
            _frisurTitel.Text = _frisur == "" ? "Frisur" : $"{_frisur.ToUpperInvariant()} · {knopf.Text}";
        var ok = _vorschau.FrisurSetzen(_frisur, HaarFarbe.AusWerten(Wahl.Haarfarbe));
        if (_frisurHinweis is null) return;
        _frisurHinweis.Visible = !ok;
        _frisurHinweis.Text = ok ? "" : "Für die Haarvorschau werden Kopfdaten und TressFX benötigt.";
    }

    private void BartSeiteBauen()
    {
        UiHilfe.KinderEntfernen(_bartSeite);
        _bartKnoepfe.Clear();
        _bartMuster = null;
        _bartWieHaar = null;
        _bartHell = _bartRot = null;
        _prueffarbe = null;
        _bartHinweis = EditorStil.Text(_bartSeite, "", "EdHinweis");
        _bartHinweis.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var scroll = new ScrollContainer
        {
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsVertical = SizeFlags.ExpandFill, FollowFocus = true,
        };
        _bartSeite.AddChild(scroll);
        var liste = EditorStil.Container<VBoxContainer>(scroll, "EdSpalte");
        liste.SizeFlagsHorizontal = SizeFlags.ExpandFill;

        FrisurenBauen(liste);
        if (Wahl.Bartwuchs is null)
        {
            _bartHinweis.Visible = false;
            _haarMuster = Farbgruppe(liste, bart: false);
            return;
        }
        EditorStil.Text(liste, $"Startauswahl · {_volk.Mehrzahl()}", "EdGruppe");
        var start = BartRaster(liste);
        BartKnopf(start, Bartkatalog.KeinBart, "Kein Bart");
        foreach (var bart in Wahl.Startbaerte) BartKnopf(start, bart.Kennung, bart.Name);

        EditorStil.Text(liste, "Alle Bärte", "EdGruppe");
        var alle = BartRaster(liste);
        foreach (var bart in Bartkatalog.Baerte)
            if (!bart.NurZwergin || BartVerbot(bart.Kennung) is null)
                BartKnopf(alle, bart.Kennung, bart.Name);

        if (Wahl.Bartwuchs is { } wuchs)
        {
            var gen = Erbgutvorlage.Standard.Gen(wuchs)!;
            HaarRegler(liste, "Bartwuchs", Kopfkatalog.Spanne(gen, _volk), Wahl.Werte[wuchs],
                "Der Bartwuchs wird vererbt. Die gewählte Form bleibt in der Vorschau gleich.", wert => Wahl.Werte[wuchs] = wert);
        }
        _haarMuster = Farbgruppe(liste, bart: false);
        if (Wahl.Bartwuchs != null) _bartMuster = Farbgruppe(liste, bart: true);
    }

    private static GridContainer BartRaster(Node eltern)
    {
        var raster = EditorStil.Container<GridContainer>(eltern, "EdBartListe");
        raster.Columns = EditorStil.Mass("bart_spalten");
        return raster;
    }

    private string? BartVerbot(string kennung) =>
        Bartkatalog.Verboten(Erbgutvorlage.Standard, _volk, _geschlecht, kennung, null);

    private void BartKnopf(Node eltern, string kennung, string name)
    {
        var grund = BartVerbot(kennung);
        var knopf = EditorStil.Knopf(eltern, name, () =>
        {
            Wahl.Bart = kennung;
            _prueffarbe = null;
            BartZeigen();
        }, "EdBartKnopf", grund ?? name, breite: "");
        knopf.ToggleMode = true;
        knopf.Disabled = grund != null;
        knopf.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        knopf.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _bartKnoepfe.Add((knopf, kennung));
    }

    /// <summary>Die Kernregel entscheidet über die Wahl. Fehlende Kopfdaten betreffen nur die Vorschau.</summary>
    private void BartZeigen()
    {
        foreach (var (knopf, kennung) in _bartKnoepfe) knopf.SetPressedNoSignal(kennung == Wahl.Bart);
        var form = Bartkatalog.Bart(Wahl.Bart);
        var zeigen = Wahl.Bartwuchs != null && form != null && BartVerbot(Wahl.Bart) is null;
        _vorschau.BartSetzen(zeigen ? Wahl.Bart : "", BartFarbmuster());
        if (form is null)
        {
            // Der Grund bleibt auch ohne Maus und bei ausgegrauten Knöpfen lesbar.
            _bartHinweis.Text = _bartKnoepfe.FirstOrDefault(k => k.Knopf.Disabled).Knopf?.TooltipText ?? "Kein Bart";
        }
        else
        {
            _bartHinweis.Text = _vorschau.Bart?.Kennung == Wahl.Bart ? form.Name + (_vorschau.Bart.Ruhebild ? " · Ruheform" : "")
                : $"{form.Name} gewählt. Für diesen Kopf ist keine Vorschau verfügbar.";
        }
    }

    private ColorRect Farbgruppe(Node eltern, bool bart)
    {
        var titel = EditorStil.Container<HBoxContainer>(eltern, "EdZeile");
        var muster = new ColorRect { CustomMinimumSize = Vector2.One * EditorStil.Mass("bart_farbfeld") };
        titel.AddChild(muster);
        EditorStil.Text(titel, bart ? "Bartfarbe" : "Haarfarbe", "EdGruppe");
        var (hell, rot) = Bartkatalog.Farbspanne(Erbgutvorlage.Standard, _volk);
        var ton = bart ? Wahl.Bartton : Wahl.Haarfarbe;
        var h = HaarRegler(eltern, "Helligkeit", hell, ton.Helligkeit, "Von dunkel bis hell.", wert =>
        {
            if (bart) Wahl.EigeneBartfarbe = Wahl.Bartton with { Helligkeit = wert };
            else Wahl.Werte[Bartkatalog.HaarHelligkeit] = wert;
            HaarfarbenZeigen();
        });
        var r = HaarRegler(eltern, "Rotanteil", rot, ton.Rot, "Von aschig bis kupferrot.", wert =>
        {
            if (bart) Wahl.EigeneBartfarbe = Wahl.Bartton with { Rot = wert };
            else Wahl.Werte[Bartkatalog.HaarRot] = wert;
            HaarfarbenZeigen();
        });
        if (bart)
        {
            (_bartHell, _bartRot) = (h, r);
            _bartWieHaar = EditorStil.Knopf(titel, "Bart wie Haar", () =>
            {
                Wahl.BartWieHaar();
                HaarfarbenZeigen();
            }, "EdBartKnopf", "Der Bart folgt wieder der Haarfarbe. Alle anderen Einstellungen bleiben erhalten.", breite: "");
            EditorStil.Text(eltern, "Die Bartfarbe folgt der Haarfarbe, bis ihr sie selbst ändert.", "EdHinweis")
                .AutowrapMode = TextServer.AutowrapMode.WordSmart;
        }
        return muster;
    }

    private static HSlider HaarRegler(Node eltern, string name, (int Min, int Max) spanne, int wert, string tipp, Action<int> setzen)
    {
        var zeile = EditorStil.Container<HBoxContainer>(eltern, "EdZeile");
        zeile.CustomMinimumSize = new Vector2(0, EditorStil.Mass("zeile_hoehe"));
        EditorStil.Text(zeile, name, "EdName", tipp: tipp).CustomMinimumSize = new Vector2(EditorStil.Mass("name_breite"), 0);
        var regler = new HSlider
        {
            ThemeTypeVariation = "EdRegler", MaxValue = spanne.Max, MinValue = spanne.Min, Step = EditorStil.Mass("bart_schritt"),
            Value = wert, Editable = spanne.Max > spanne.Min, FocusMode = FocusModeEnum.All, TooltipText = tipp,
            CustomMinimumSize = new Vector2(EditorStil.Mass("regler_breite"), 0),
            SizeFlagsVertical = SizeFlags.ShrinkCenter, SizeFlagsHorizontal = SizeFlags.ExpandFill,
        };
        regler.SetMeta(Tooltips.NichtFesthalten, true);
        regler.SetMeta(Tooltips.NaheMeta, true);
        regler.ValueChanged += w => setzen((int)w);
        zeile.AddChild(regler);
        return regler;
    }

    private void HaarfarbenZeigen()
    {
        _prueffarbe = null;
        _vorschau.BartFarbeSetzen(BartFarbmuster());
    }

    private Color BartFarbmuster()
    {
        _haarMuster.Color = HaarFarbe.AusWerten(Wahl.Haarfarbe);
        _vorschau.HaarfarbeSetzen(_haarMuster.Color);
        var ton = Wahl.Bartton;
        var farbe = _prueffarbe ?? HaarFarbe.AusWerten(ton);
        if (_bartMuster != null) _bartMuster.Color = farbe;
        if (_bartWieHaar != null) _bartWieHaar.Disabled = Wahl.EigeneBartfarbe is null && _prueffarbe is null;
        _bartHell?.SetValueNoSignal(ton.Helligkeit);
        _bartRot?.SetValueNoSignal(ton.Rot);
        return farbe;
    }

    /// <summary>Prüfbilder mit derselben Auswahl wie per Klick. Grau und RGB bleiben reine Vorschaufarben.</summary>
    public void BartAusOption(string wert)
    {
        var teile = wert.Split(',', StringSplitOptions.TrimEntries);
        var kennung = teile[0] == "" ? Bartkatalog.KeinBart : teile[0];
        if (BartVerbot(kennung) != null) return;
        Wahl.Bart = kennung;
        _prueffarbe = null;
        if (kennung != Bartkatalog.KeinBart && teile.Length > 1)
        {
            var name = teile[1].ToLowerInvariant();
            if (name == "grau") _prueffarbe = HaarFarbe.Grau;
            else if (name.StartsWith('#')) _prueffarbe = Color.FromString(name, HaarFarbe.AusWerten(Wahl.Bartton));
            else
            {
                var ton = name switch
                {
                    "rot" => HaarFarbe.Rot,
                    "blond" => HaarFarbe.Blond,
                    _ => HaarFarbe.Dunkelbraun,
                };
                var (h, r) = Bartkatalog.Farbspanne(Erbgutvorlage.Standard, _volk);
                Wahl.EigeneBartfarbe = new Bartfarbe(Math.Clamp(ton.Helligkeit, h.Min, h.Max), Math.Clamp(ton.Rot, r.Min, r.Max));
            }
        }
        BartZeigen();
    }
}
