using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;
using Zuordnung = Reichsgilde.Werkstattrechnung;

namespace Reichsgilde;

/// <summary>
/// Das Werkstattfenster (Produktion und Lager in einem; Nutzer 25.12.2026, Entwurf A, Kästen je Ware): je Ware ein Kasten mit Bild, Zutaten,
/// Bestand, Gewinn, Stern und Fortschritt, die Arbeiter sitzen darunter; unten das Lager mit den Zutaten und allem Übrigen. Zuteilen wie in
/// „Die Gilde“: erst die Arbeiter anklicken, dann die Ware. Im Code heißt ein Kasten samt Arbeitern „Werkbank“. Liest den Kern nur, alles Ändern
/// geht als Befehl hinaus.
///
/// Neu gebaut wird nur, wenn sich die Aufteilung ändert (Waren, Arbeiter und ihre Waren, Lagerkacheln, Fenstergröße); Zahlen, Farben und Balken
/// werden viermal je Sekunde an Ort und Stelle nachgezogen. Maße und Farben stehen im Fenster-Thema („Werkbank“, „Tisch…“).
/// Teile: Kästen (WerkstattTischAnzeige.Bank.cs), Lagerleiste (WerkstattTischAnzeige.Lager.cs), Rechnungen (Werkstattrechnung.cs).
/// </summary>
public partial class WerkstattTischAnzeige : TischFenster
{
    private Simulation? _simulation;
    private Konto? _spieler;
    private Betrieb? _betrieb;
    private bool _gebaut, _schmal, _sofort;
    private double _seit;
    private Vector2 _groesse; // Fenstergröße, für die der Leib gebaut ist
    private string _struktur = "";
    private readonly HashSet<int> _gewaehlt = new();
    private Zuordnung.Warnung? _warnung;

    private VBoxContainer _spalte = null!;
    private HBoxContainer _kopf = null!;
    private Label _titel = null!, _ort = null!, _warnText = null!;
    private Control _warnReihe = null!, _kopfRest = null!;
    private Button _warnKnopf = null!;
    private Control? _leib;

    /// <summary>Ergebnis eines Befehls (für das Protokoll).</summary>
    public event Action<string>? Gemeldet;

    /// <summary>„Karren schicken“: Betrieb, Karren und bei voller Ware die vorgeschlagene Ladung (sonst null: er fährt, wie er ist).</summary>
    public event Action<Betrieb, int, string?, int>? KarrenSchickenGewuenscht;

    /// <summary>„Niemand arbeitet hier“: das Personalbuch öffnen.</summary>
    public event Action? PersonalGewuenscht;

    /// <summary>Über welches Fach der Lade das Fenster geöffnet ist („produktion“ oder „lager“): Es bleibt eingedrückt.</summary>
    public string Fach { get; private set; } = "produktion";

    protected override string Schluessel => "Werkstatt";
    protected override bool Gebaut => _gebaut;

    private static int WMass(string name) => FensterStil.Mass(name, "Werkbank");
    private static Color WFarbe(string name) => FensterStil.Farbe(name, "Werkbank");

    public override void _Ready()
    {
        base._Ready();
        VisibilityChanged += () => { if (!Visible) _gewaehlt.Clear(); };
    }

    public void Verbinden(Simulation simulation, Konto spieler)
    {
        (_simulation, _spieler, _betrieb, _struktur) = (simulation, spieler, null, "");
        _gewaehlt.Clear();
        Hide();
    }

    /// <summary>Öffnet das Fenster dieser Werkstatt; <paramref name="vorwahl"/>: die im Raum gewählten Arbeiter.</summary>
    public void Oeffnen(Betrieb betrieb, string fach, IReadOnlyCollection<int>? vorwahl = null)
    {
        if (_simulation?.Wirtschaft is null) return;
        if (betrieb != _betrieb) _gewaehlt.Clear();
        if (vorwahl is { Count: > 0 })
        {
            _gewaehlt.Clear();
            _gewaehlt.UnionWith(vorwahl);
        }
        (_betrieb, Fach, _struktur) = (betrieb, fach, "");
        if (!_gebaut) Bauen();
        Show();
        Anpassen();
        Aktualisieren();
    }

    /// <summary>Kopfzeile, einmal; darunter kommt der Leib (<see cref="LeibBauen"/>).</summary>
    private void Bauen()
    {
        _spalte = new VBoxContainer();
        _spalte.AddThemeConstantOverride("separation", WMass("luecke"));
        Rahmen.AddChild(_spalte);
        var kopf = _kopf = new HBoxContainer { CustomMinimumSize = new Vector2(0, Mass("kopf")), ThemeTypeVariation = "TischKopfReihe" };
        _spalte.AddChild(kopf);
        _titel = new Label { Text = "Werkstatt", ThemeTypeVariation = "TischTitel" };
        kopf.AddChild(_titel);
        kopf.AddChild(Luecke("titel_luecke"));
        _ort = new Label
        {
            ThemeTypeVariation = "TischUhr", SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        };
        kopf.AddChild(_ort);
        _kopfRest = new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore, Visible = false };
        kopf.AddChild(_kopfRest);

        var warnung = new HBoxContainer { MouseFilter = MouseFilterEnum.Pass, ThemeTypeVariation = "TischWarnReihe", Visible = false };
        _warnReihe = warnung;
        kopf.AddChild(warnung);
        warnung.AddChild(Tisch.Siegel());
        _warnText = new Label { ThemeTypeVariation = "TischUhr", VerticalAlignment = VerticalAlignment.Center };
        warnung.AddChild(_warnText);
        _warnKnopf = Tisch.NurTastenfokus(Tisch.Knopf("", haupt: true));
        _warnKnopf.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _warnKnopf.Pressed += WarnKnopfGedrueckt;
        warnung.AddChild(_warnKnopf);

        KopfKnoepfe(kopf, "Arbeiter anklicken, dann eine Ware. Stern: Hauptware, daran arbeitet, wem nichts zugeteilt ist.\nRot: Die Arbeit steht oder etwas fehlt.", "produktion");
        Tooltips.Unter(_warnReihe, kopf);
        _gebaut = true;
    }

    protected override void FassungSetzen(bool eng, bool schmal, float hoehe)
    {
        var groesse = new Vector2(Rahmen.CustomMinimumSize.X, hoehe);
        if (groesse == _groesse && schmal == _schmal) return;
        (_groesse, _schmal, _struktur, _sofort) = (groesse, schmal, "", true);
    }

    public override void _Process(double delta)
    {
        if (!Visible || !_gebaut) return;
        Anpassen();
        ZielNachziehen();
        _seit += delta;
        if (_sofort || _seit >= 0.25) Aktualisieren();
    }

    private void Aktualisieren()
    {
        (_seit, _sofort) = (0, false);
        if (!_gebaut || !Visible || _simulation?.Wirtschaft is not { } w || _betrieb is not { } b || _spieler is null) return;
        if (b.Konto != _spieler || !w.Betriebe.Contains(b))
        {
            Hide(); // verkauft, vererbt oder abgerissen
            return;
        }
        NadelNachziehen();
        var arbeiter = w.Werkstaetten.Arbeiterliste(b);
        _gewaehlt.IntersectWith(arbeiter.Select(z => z.Nummer)); // entlassen oder gekündigt
        var (zutaten, sonst) = Zuordnung.Lagerkacheln(b.Artdaten.Produkte, ware => w.Daten.Waren[ware].Zutaten.Keys, b.Lager);
        var verwalter = w.VerwalterhandelVerboten(_spieler) is null;
        var stand = b.Artdaten.Produkte.Select(ware => new Zuordnung.Warenstand(ware, arbeiter.Count(z => z.Ware == ware),
            w.Daten.Waren[ware].Zutaten.Where(z => b.ImLager(z.Key) < z.Value).Select(z => z.Key).FirstOrDefault(),
            b.ImLager(ware) >= b.LagerKapazitaetJeWare)).ToList();
        KopfAktualisieren(w, b, arbeiter.Count, stand, verwalter); // vor dem Leib: Die Warnung bestimmt die Höhe der Kopfzeile
        var struktur = $"{b.Name}|{string.Join(",", b.Artdaten.Produkte)}|{string.Join(",", zutaten)}|{string.Join(",", sonst)}|{verwalter}|{_groesse}|{_schmal}|"
            + $"{_kopf.GetCombinedMinimumSize().Y}|" + string.Join(";", arbeiter.Select(z => $"{z.Nummer}:{z.Ware}:{z.Name}:{z.Arbeitskraft}"));
        if (struktur != _struktur)
        {
            _struktur = struktur;
            LeibBauen(w, b, arbeiter, zutaten, sonst, verwalter);
        }
        BaenkeAktualisieren(w, b, arbeiter, stand);
        LagerAktualisieren(w, b, stand);
    }

    private void KopfAktualisieren(Stadtwirtschaft w, Betrieb b, int anzahl, IReadOnlyList<Zuordnung.Warenstand> stand, bool verwalter)
    {
        Setzen(_ort, b.Name);
        _titel.ThemeTypeVariation = _schmal ? "WerkstattTitelEng" : "TischTitel";
        _warnung = Zuordnung.Wichtigste(stand, anzahl, b.Produkt, !verwalter);
        _warnReihe.Visible = _warnung is not null;
        // Schmal: Der Name weicht der Warnung, die dann auf zwei Zeilen steht
        _ort.Visible = !(_schmal && _warnung is not null);
        _kopfRest.Visible = !_ort.Visible;
        _warnText.ThemeTypeVariation = _schmal ? "WerkstattWarnungEng" : "TischUhr";
        if (_warnung is not { } warnung) return;

        var trenner = _schmal ? "\n" : ": ";
        var (text, tipp) = warnung.Art switch
        {
            Zuordnung.Warnart.Niemand => ("Niemand arbeitet hier", "Ohne Arbeiter entsteht nichts."),
            Zuordnung.Warnart.Fehlt => ($"Es fehlt {warnung.Zutat}{trenner}{warnung.Ware}", $"Ohne {warnung.Zutat} ruht die Arbeit an {warnung.Ware}."),
            _ => ($"Lager voll{trenner}{warnung.Ware}", "An einer vollen Ware ruht die Arbeit, bis der Karren etwas fortbringt."),
        };
        Setzen(_warnText, text);
        _warnReihe.TooltipText = tipp;

        _warnKnopf.Visible = warnung.Art == Zuordnung.Warnart.Niemand || !verwalter; // fährt ein Verwalter, gibt es nichts zu schicken
        if (!_warnKnopf.Visible) return;
        string knopf, grund, hinweis;
        switch (warnung.Art)
        {
            case Zuordnung.Warnart.Niemand:
                (knopf, grund, hinweis) = ("Personalbuch", "", ""); // sagt selbst, was er tut
                break;
            case Zuordnung.Warnart.Fehlt:
                Marktrechnung.FreierKarren(w, _spieler!, b, out grund);
                (knopf, hinweis) = ("Karren schicken", $"Karrenfahrt zum Markt vorbereiten, um {warnung.Zutat} zu kaufen.");
                break;
            default:
                var fracht = Marktrechnung.Fracht(w, _spieler!, b, warnung.Ware, out grund);
                knopf = "Karren schicken";
                hinweis = fracht is { } f ? $"Karrenfahrt zum Markt mit {Zahlenformat.Ganz(f.Menge)} × {f.Ware} vorbereiten." : "";
                break;
        }
        if (_warnKnopf.Text != knopf) _warnKnopf.Text = knopf;
        _warnKnopf.Disabled = grund != "";
        _warnKnopf.TooltipText = grund != "" ? grund : hinweis;
    }

    private void WarnKnopfGedrueckt()
    {
        if (_warnung is not { } warnung || _simulation?.Wirtschaft is not { } w || _spieler is not { } s || _betrieb is not { } b) return;
        if (warnung.Art == Zuordnung.Warnart.Niemand) PersonalGewuenscht?.Invoke();
        else if (warnung.Art == Zuordnung.Warnart.Fehlt)
        {
            if (Marktrechnung.FreierKarren(w, s, b, out _) is { } nr) KarrenSchickenGewuenscht?.Invoke(b, nr, null, 0);
        }
        else if (Marktrechnung.Fracht(w, s, b, warnung.Ware, out _) is { } f) KarrenSchickenGewuenscht?.Invoke(b, f.Nr, f.Ware, f.Menge);
    }

    private void Befehlen(Befehl befehl) => UiHilfe.Befehlen(_simulation, _spieler, befehl, this, e =>
    {
        Gemeldet?.Invoke(UiHilfe.MeldungText(e));
        _sofort = true;
    });

    /// <summary>Preis, Bestand, Zeit, Zutaten und Gewinn einer Ware (die erste Zeile ist der Name, der steht schon im Kopf des Hinweises).</summary>
    private string Tooltip(string ware)
    {
        if (_simulation?.Wirtschaft is not { } w || _betrieb is not { } b) return ware;
        var text = InnenTafel.WarenTipp(w, b, ware);
        return text[(text.IndexOf('\n') + 1)..];
    }

    private static void Setzen(Label feld, string text)
    {
        if (feld.Text != text) feld.Text = text;
    }

    private static void Art(Control feld, string art)
    {
        if (feld.ThemeTypeVariation != art) feld.ThemeTypeVariation = art;
    }
}
