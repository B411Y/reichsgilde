using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

public partial class MarktTischAnzeige
{
    private sealed record AmMarktKarren(Betrieb Heimat, int Nr, Karren Karren)
    {
        public string Schluessel => $"{Heimat.Name}#{Nr}";
    }

    private sealed record Ladefeld(Control Reihe, Warenbild Bild, ProgressBar Balken, Label Zahl)
    {
        public string? Ware { get; set; }
    }

    private VBoxContainer _karrenTeil = null!;
    private HSeparator _trennlinie = null!;
    private Warenbild _karrenBild = null!;
    private Button _zurueck = null!, _vor = null!, _karrenName = null!;
    private Label _hafen = null!;
    private readonly List<Ladefeld> _ladefelder = new();
    private Karren? _karren;  // die Wahl: der Karren selbst, nicht seine Nummer – die rückt nach, wenn ein anderer verkauft wird
    private Karren? _gezeigt; // mit ihm rechnet die Tafel gerade, nur mit ihm handeln die Knöpfe
    private Karren? _fort;    // der gezeigte ist abgefahren: kein Handel, bis der Spieler selbst wählt oder er zurück ist
    private Betrieb? _wunsch; // mit diesem Betrieb geöffnet – steht ein fremder Karren da, nennt die Tafel dessen Heimat
    private Label _heimat = null!;
    private PanelContainer? _menue;
    private string _menueStand = "";

    private bool MenueOffen => _menue is not null;

    private List<AmMarktKarren> KarrenAmMarkt(Stadtwirtschaft w) =>
        w.Betriebe.Where(b => b.Konto == _spieler)
            .SelectMany(b => b.Karren.Select((k, i) => new AmMarktKarren(b, i, k)))
            .Where(e => e.Karren.Zustand == KarrenZustand.AmMarkt).ToList();

    private AmMarktKarren? Gewaehlt(Stadtwirtschaft w)
    {
        var am = KarrenAmMarkt(w);
        return am.FirstOrDefault(e => e.Karren == _karren) ?? am.FirstOrDefault();
    }

    /// <summary>
    /// Fährt der gezeigte Karren weg (oder ist er verkauft), sind die Handelsknöpfe sofort gesperrt und bleiben es, bis der Spieler selbst einen
    /// Karren wählt – sonst träfe ein später Klick den nächsten in der Reihe. Kommt derselbe zurück, ist er wieder gewählt.
    /// </summary>
    private void WegfahrtPruefen()
    {
        if (_simulation?.Wirtschaft is not { } w || _gezeigt is null && _fort is null) return;
        var am = KarrenAmMarkt(w);
        if (_gezeigt is { } k && !am.Any(e => e.Karren == k))
        {
            _fort ??= k; // solange gesperrt ist, zählt der zuerst abgefahrene
            _gezeigt = _karren = null;
            _verkaufen.Knopf.Disabled = _kaufen.Knopf.Disabled = true;
            MenueSchliessen();
            _seit = 0; // erst der nächste Takt zeigt die neue Lage
        }
        else if (_fort is { } zurueck && am.Any(e => e.Karren == zurueck))
        {
            _karren = zurueck;
            _fort = null;
        }
    }

    /// <summary>Der Spieler hat selbst gewählt: Der Handel ist wieder frei.</summary>
    private void Gewaehltes(Karren karren)
    {
        _karren = karren;
        _fort = null;
        _wunsch = null;
        MenueSchliessen();
        Aktualisieren();
    }

    private static Texture2D KarrenTextur(Karren k) =>
        FensterStil.Thema.GetIcon(k.Daten.Sorten > 1 ? "pferdekarren" : "handkarren", "TischBild");

    private Control KarrenBauen(Stadtwirtschaft w)
    {
        _ladefelder.Clear();
        _karrenTeil = new VBoxContainer();
        _trennlinie = new HSeparator();
        _karrenTeil.AddChild(_trennlinie);
        var reihe = new HBoxContainer();
        _karrenTeil.AddChild(reihe);
        _zurueck = Tisch.NurTastenfokus(Tisch.QuadratKnopf("◀", ""));
        _zurueck.Pressed += () => Blaettern(-1);
        reihe.AddChild(_zurueck);
        _karrenBild = Warenbild.MitBild(FensterStil.Thema.GetIcon("handkarren", "TischBild"), gross: false);
        reihe.AddChild(_karrenBild);
        _karrenName = Tisch.NurTastenfokus(Tisch.Knopf(""));
        _karrenName.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _karrenName.Pressed += () =>
        {
            if (_fort is not null && _simulation?.Wirtschaft is { } welt && KarrenAmMarkt(welt) is [var einziger]) Gewaehltes(einziger.Karren);
            else if (MenueOffen) MenueSchliessen();
            else MenueOeffnen();
        };
        reihe.AddChild(_karrenName);
        _hafen = new Label { Text = "Hafen", ThemeTypeVariation = "TischDunkelLeise", MouseFilter = MouseFilterEnum.Pass, TooltipText = "Am Hafen: Ausfuhrware bringt mehr." };
        reihe.AddChild(_hafen);
        // Füllt die Zeile; nennt die Heimat nur, wenn ein Karren eines anderen Betriebs dasteht als des gewünschten
        _heimat = new Label
        {
            ThemeTypeVariation = "TischDunkelLeise", SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipText = true,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, MouseFilter = MouseFilterEnum.Pass,
        };
        reihe.AddChild(_heimat);
        Tooltips.Unter(_heimat, reihe);
        _vor = Tisch.NurTastenfokus(Tisch.QuadratKnopf("▶", ""));
        _vor.Pressed += () => Blaettern(1);
        reihe.AddChild(_vor);
        Tooltips.Unter(_karrenName, reihe); // „Heimat“ steht unter der Zeile, nie auf dem Pfeil
        Tooltips.Unter(_hafen, reihe);

        // Ein Feld je Ladefläche; so viele, wie der größte Karren hat
        for (var i = 0; i < w.Daten.Logistik.Karren.Values.Max(k => k.Sorten); i++)
        {
            var zeile = new HBoxContainer();
            _karrenTeil.AddChild(zeile);
            var bild = new Warenbild(_zeilen.Keys.First(), 0, gross: false) { Seite = Mass("bild_menue") };
            zeile.AddChild(bild);
            var balken = new ProgressBar
            {
                ThemeTypeVariation = "TischBalken", ShowPercentage = false, SizeFlagsHorizontal = SizeFlags.ExpandFill,
                SizeFlagsVertical = SizeFlags.ShrinkCenter, CustomMinimumSize = new Vector2(0, Mass("balken")), MouseFilter = MouseFilterEnum.Ignore,
            };
            zeile.AddChild(balken);
            var zahl = new Label { ThemeTypeVariation = "TischBetrag" };
            zeile.AddChild(zahl);
            var feld = new Ladefeld(zeile, bild, balken, zahl);
            bild.GuiInput += e =>
            {
                if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } && feld.Ware is { } ware) Waehlen(ware);
            };
            _ladefelder.Add(feld);
        }
        return _karrenTeil;
    }

    private void Blaettern(int schritt)
    {
        if (_simulation?.Wirtschaft is not { } w) return;
        var am = KarrenAmMarkt(w);
        if (am.Count == 0) return;
        var jetzt = Math.Max(0, am.FindIndex(e => e.Karren == _karren));
        Gewaehltes(am[((jetzt + schritt) % am.Count + am.Count) % am.Count].Karren);
    }

    private void KarrenAktualisieren(Stadtwirtschaft w, AmMarktKarren? gewaehlt)
    {
        _karrenTeil.Visible = gewaehlt is not null;
        _gezeigt = gewaehlt?.Karren;
        if (gewaehlt is null)
        {
            MenueSchliessen();
            return;
        }
        // Die Wahl bleibt auch dann bei diesem Karren, wenn ein anderer dazukommt
        _karren = gewaehlt.Karren;
        var am = KarrenAmMarkt(w);
        var k = gewaehlt.Karren;
        var mehrere = am.Count > 1;
        _zurueck.Visible = _vor.Visible = mehrere;
        _karrenBild.Visible = ZusatzPasst;
        _karrenBild.BildSetzen(KarrenTextur(k));
        var name = mehrere ? $"{k.Name}  {am.FindIndex(e => e.Karren == gewaehlt.Karren) + 1}/{am.Count}  ▼" : k.Name;
        if (_fort is not null) name = $"{k.Name} wählen" + (mehrere ? "  ▼" : "");
        if (_karrenName.Text != name) _karrenName.Text = name;
        _karrenName.Disabled = !mehrere && _fort is null;
        var fremd = _wunsch is not null && gewaehlt.Heimat != _wunsch;
        Setzen(_heimat, fremd ? gewaehlt.Heimat.Name : "");
        _heimat.TooltipText = fremd ? $"Karren von {gewaehlt.Heimat.Name}, nicht von {_wunsch!.Name}." : "";
        _karrenName.TooltipText = $"Heimat: {gewaehlt.Heimat.Name}";
        _hafen.Visible = k.ZielHafen;

        var flaechen = Marktrechnung.Ladeflaechen(k);
        for (var i = 0; i < _ladefelder.Count; i++)
        {
            var feld = _ladefelder[i];
            feld.Reihe.Visible = i < flaechen.Count;
            if (i >= flaechen.Count) continue;
            var (ware, stueck) = flaechen[i];
            if (ware != feld.Ware && ware is not null) feld.Bild.Zeige(ware, Warenwertigkeit.Stufe(w.Daten, ware));
            feld.Ware = ware;
            feld.Bild.Modulate = ware is null ? Colors.Transparent : Colors.White; // der Platz bleibt, damit die Balken bündig stehen
            feld.Bild.MouseFilter = ware is null ? MouseFilterEnum.Ignore : MouseFilterEnum.Pass;
            feld.Balken.MaxValue = k.Daten.KapazitaetJeSorte;
            feld.Balken.Value = stueck;
            Setzen(feld.Zahl, $"{Zahlenformat.Ganz(stueck)}/{Zahlenformat.Ganz(k.Daten.KapazitaetJeSorte)}");
        }

        if (!MenueOffen) return;
        if (MenueStand(am) != _menueStand && !Input.IsMouseButtonPressed(MouseButton.Left))
        {
            MenueSchliessen();
            if (mehrere) MenueOeffnen();
        }
    }

    private static string MenueStand(List<AmMarktKarren> am) =>
        string.Join(";", am.Select(e => $"{e.Schluessel}:{string.Join(",", e.Karren.Ladung.Select(l => $"{l.Key}:{l.Value}"))}"));

    /// <summary>Das Aufklappmenü der Karren: Bild, Name, Betrieb, Ladung. Liegt über dem Fenster.</summary>
    private void MenueOeffnen()
    {
        if (_simulation?.Wirtschaft is not { } w) return;
        var am = KarrenAmMarkt(w);
        if (am.Count < 2) return;
        _menueStand = MenueStand(am);
        Tooltips.VerweilteSchliessen(); // sie lägen sonst auf den Zeilen des Menüs
        _menue = new PanelContainer { TopLevel = true, Theme = FensterStil.Thema, ThemeTypeVariation = "TischAufklapp" };
        _menue.SetMeta(FensterStil.Stoff, FensterStil.Pergament);
        var zeilen = new VBoxContainer();
        zeilen.AddThemeConstantOverride("separation", 0);
        _menue.AddChild(zeilen);
        foreach (var e in am)
        {
            var knopf = Tisch.NurTastenfokus(new TischZeile
            {
                ThemeTypeVariation = e.Karren == _karren ? "TischZeileWahl" : "TischZeile",
                CustomMinimumSize = new Vector2(Mass("menue"), Mass("zeile")),
            });
            var karren = e.Karren;
            knopf.Pressed += () => Gewaehltes(karren);
            zeilen.AddChild(knopf);
            var zeile = knopf.Inhalt();
            var bild = Warenbild.MitBild(KarrenTextur(e.Karren), gross: false);
            bild.Seite = Mass("bild_menue");
            bild.MouseFilter = MouseFilterEnum.Ignore;
            zeile.AddChild(bild);
            var text = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = MouseFilterEnum.Ignore };
            text.AddThemeConstantOverride("separation", 0);
            zeile.AddChild(text);
            text.AddChild(new Label { Text = e.Karren.Name, ThemeTypeVariation = "TischZahl" });
            text.AddChild(new Label { Text = e.Heimat.Name + (e.Karren.ZielHafen ? " · Hafen" : ""), ThemeTypeVariation = "TischZahlLeise" });
            foreach (var (ware, stueck) in Marktrechnung.Ladeflaechen(e.Karren).Where(x => x.Ware is not null))
            {
                var last = new Warenbild(ware!, Warenwertigkeit.Stufe(w.Daten, ware!), gross: false) { Seite = Mass("bild_menue"), MouseFilter = MouseFilterEnum.Ignore };
                zeile.AddChild(last);
                zeile.AddChild(new Label { Text = Zahlenformat.Ganz(stueck), ThemeTypeVariation = "TischZahl", VerticalAlignment = VerticalAlignment.Center });
            }
        }
        AddChild(_menue);
        var unter = _karrenName.GetGlobalRect();
        _menue.Size = _menue.GetCombinedMinimumSize();
        var rand = GetViewportRect().Size - _menue.Size;
        _menue.GlobalPosition = new Vector2(Mathf.Clamp(_zurueck.GetGlobalRect().Position.X, 0, Mathf.Max(0, rand.X)),
            unter.End.Y <= rand.Y ? unter.End.Y : Mathf.Max(0, unter.Position.Y - _menue.Size.Y));
    }

    private void MenueSchliessen()
    {
        if (_menue is null) return;
        _menue.QueueFree();
        _menue = null;
    }
}
