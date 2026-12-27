using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Das Karrenfenster (Entwurf D2): Reiter „Fahren und Laden“ (links alle Karren des Hauses nach Standort, rechts Lager, Marktwaren oder die
/// Fahrt des gewählten Karrens, unten die Fahrtleiste) und „Karrenhof“. Waren werden gezogen oder über den Rechtsklick mit Menge bewegt.
/// Alles läuft über die Befehle des Kerns; Preise und Sperrgründe kommen aus dem Kern. Aufgeteilt in die Teile Liste, Waren, Ziehen,
/// Fragen (kleine Fenster), Fahrt und Hof; die Rechnungen ohne Godot stehen in <see cref="Karrenrechnung"/>.
/// </summary>
public partial class KarrenTischAnzeige : TischFenster
{
    private const string Fahren = "fahren", Hof = "hof";

    private Simulation? _simulation;
    private Konto? _spieler;
    private Betrieb? _betrieb;
    private bool _gebaut, _sofort;
    private int _partie;
    private double _seit;
    private string _reiter = Fahren, _struktur = "";
    private Vector2 _groesse;

    private VBoxContainer _leib = null!;
    private Button _reiterFahren = null!, _reiterHof = null!;
    private Label _ort = null!, _kasse = null!;

    /// <summary>Meldungen an die Meldungsecke.</summary>
    public event Action<string>? Gemeldet;

    /// <summary>„Handeln …“ bzw. „Handel am Markt …“: das Marktfenster öffnen (mit diesem Karren vorgewählt, Schlüssel „Betrieb#Nummer“).</summary>
    public event Action<Betrieb, string?>? HandelGewuenscht;

    protected override string Schluessel => "Karren";
    protected override bool Gebaut => _gebaut;

    private static int KMass(string name) => FensterStil.Mass(name, "KarrenFenster");
    private static Color KFarbe(string name) => FensterStil.Farbe(name, "KarrenFenster");

    public void Verbinden(Simulation simulation, Konto spieler)
    {
        (_simulation, _spieler, _betrieb, _karren, _struktur) = (simulation, spieler, null, null, "");
        _gewaehlt.Clear();
        (_ziel, _hafen, _eskorte, _autoHaken, _vorwahl, _frachtKarren) = (null, false, null, null, null, null);
        _merker.Fracht = null;
        _wartetVerkauf.Clear();
        _partie++; // Antworten auf Befehle der alten Partie werden verworfen
        Rueckfragefenster.OffeneSchliessen();
        FrageSchliessen();
        Hide();
    }

    /// <summary>Öffnet das Fenster für diesen Betrieb: „fahren“ (Fahren und Laden) oder „hof“ (Karrenhof).</summary>
    public void Oeffnen(Betrieb betrieb, string reiter = Fahren)
    {
        _merker.Oeffnen(); // ohne „Karren schicken“ gilt keine alte Ladung
        (_betrieb, _reiter) = (betrieb, reiter);
        if (!_gebaut) Bauen();
        FrageSchliessen();
        NadelNachziehen();
        _gezeigt = null; // beim Öffnen den gewählten Karren ins Bild rollen
        _struktur = "";
        _sofort = true;
        Show();
        Anpassen();
        Aktualisieren();
    }

    private void Bauen()
    {
        var spalte = new VBoxContainer();
        spalte.AddThemeConstantOverride("separation", KMass("luecke"));
        Rahmen.AddChild(spalte);
        var kopf = new HBoxContainer { CustomMinimumSize = new Vector2(0, Mass("kopf")), ThemeTypeVariation = "TischKopfReihe" };
        spalte.AddChild(kopf);
        kopf.AddChild(new Label { Text = "Karren", ThemeTypeVariation = "TischTitel" });
        kopf.AddChild(Luecke("titel_luecke"));
        _reiterFahren = Reiter(kopf, "Fahren und Laden", Fahren);
        _reiterHof = Reiter(kopf, "Karrenhof", Hof);
        kopf.AddChild(Luecke("knopf_luecke"));
        _ort = new Label
        {
            ThemeTypeVariation = "TischUhr", SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipText = true, VerticalAlignment = VerticalAlignment.Center,
            TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        };
        kopf.AddChild(_ort);
        var mulde = Tisch.Mulde();
        mulde.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        mulde.TooltipText = "Kasse";
        kopf.AddChild(mulde);
        var geld = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        mulde.AddChild(geld);
        geld.AddChild(Tisch.Muenze());
        _kasse = new Label { ThemeTypeVariation = "TischGeld" };
        geld.AddChild(_kasse);
        KopfKnoepfe(kopf, "Links die Karren nach Standort, rechts das Lager oder die Marktwaren dort, wo der gewählte Karren steht.\n" +
                          "Ware ziehen bewegt so viel, wie passt. Rechtsklick: Menge wählen. Das Häkchen bestimmt, wer losfährt.", "karren");
        _leib = new VBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        _leib.AddThemeConstantOverride("separation", KMass("luecke"));
        spalte.AddChild(_leib);
        FrageBauen();
        _gebaut = true;
    }

    private Button Reiter(HBoxContainer kopf, string text, string name)
    {
        var knopf = Tisch.NurTastenfokus(Tisch.Knopf(text));
        knopf.ToggleMode = true;
        knopf.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        knopf.Pressed += () =>
        {
            if (_reiter != name) Tooltips.SchliessenAus(this); // ein angehefteter Hinweis bliebe sonst über dem anderen Reiter
            (_reiter, _struktur, _sofort) = (name, "", true);
            Aktualisieren();
        };
        kopf.AddChild(knopf);
        return knopf;
    }

    protected override void FassungSetzen(bool eng, bool schmal, float hoehe)
    {
        var groesse = new Vector2(Rahmen.CustomMinimumSize.X, hoehe);
        if (groesse == _groesse) return;
        (_groesse, _struktur, _sofort) = (groesse, "", true);
    }

    public override void _Process(double delta)
    {
        if (!Visible || !_gebaut) return;
        Anpassen();
        ZugPruefen();
        FragePruefen();
        _seit += delta;
        if (_sofort || _seit >= 0.25) Aktualisieren();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationDragEnd) ZugBeendet();
        if (what == NotificationVisibilityChanged && !Visible && _gebaut) Geschlossen();
    }

    public override void _Input(InputEvent eingabe)
    {
        if (Visible && eingabe is InputEventKey { Pressed: true, Echo: false, Keycode: Key.Escape })
        {
            // Esc bricht zuerst das Ziehen ab, erst danach schließt er das Karrenfenster (ein kleines Fenster fängt Esc selbst)
            if (_zug is not null) { ZugAbbrechen(null); GetViewport().SetInputAsHandled(); return; }
        }
        base._Input(eingabe);
    }

    private void Geschlossen()
    {
        ImBildBeenden();
        if (_zug is not null) ZugAbbrechen("✗ Abgebrochen: Das Karrenfenster wurde geschlossen.");
        FrageSchliessen();
    }

    /// <summary>
    /// Das Fenster muss zu (Raumwechsel, Betrieb weg): Wird gerade gezogen oder gefragt, steht der Grund danach in einem eigenen Fenster.
    /// Danach ruft der Aufrufer <c>Hide</c>.
    /// </summary>
    public void Erzwungen(string grund)
    {
        if (!Visible || (_zug is null && !FrageOffen)) return;
        var text = (FrageOffen ? _frage.LetzterGrund : null) ?? grund;
        ZugAbbrechen(null);
        FrageSchliessen();
        Gemeldet?.Invoke("✗ Abgebrochen: " + text);
        Rueckfragefenster.Frei(this).Abbruch(_simulation?.Wirtschaft, Grund.Abgebrochen(text));
    }

    private bool Automatisch(Stadtwirtschaft w) => _spieler is not null && w.HausFaehrtAutomatisch(_spieler);

    /// <summary>Baut den Inhalt neu, wenn sich etwas Sichtbares geändert hat – nie unter einer gedrückten Maustaste oder offenen Liste.</summary>
    private void Aktualisieren()
    {
        _seit = 0;
        if (!_gebaut || !Visible || _simulation?.Wirtschaft is not { } w || _spieler is null || _betrieb is not { } b) return;
        if (!w.Betriebe.Contains(b) || b.Konto != _spieler) // verkauft: nie still zugehen, wenn gerade gezogen oder gefragt wird
        {
            Erzwungen($"{b.Name} gehört nicht mehr zum Haus.");
            Hide();
            return;
        }
        if (GetViewport().GuiIsDragging()) return; // auch nach einem Befehl nie unter einem laufenden Ziehen
        if (!_sofort && (Input.IsMouseButtonPressed(MouseButton.Left) || PopupOffen(_leib))) return;
        var automatisch = Automatisch(w);
        if (automatisch) _reiter = Hof;
        _reiterFahren.Visible = !automatisch;
        _reiterFahren.SetPressedNoSignal(_reiter == Fahren);
        _reiterFahren.ThemeTypeVariation = _reiter == Fahren ? "TischKnopfHaupt" : "TischKnopf";
        _reiterHof.SetPressedNoSignal(_reiter == Hof);
        _reiterHof.ThemeTypeVariation = _reiter == Hof ? "TischKnopfHaupt" : "TischKnopf";
        _ort.Text = _reiter == Hof ? b.Name : "";
        Setzen(_kasse, Zahlenformat.Ganz(_spieler.Vermoegen));
        if (_reiter == Fahren) Waehlen(w, b);
        var stand = Stand(w, b);
        if (stand == _struktur)
        {
            _sofort = false;
            foreach (var zeitlich in _zeitlich) zeitlich(); // Restzeiten, Sperren und Geleit ohne Neuaufbau
            return;
        }
        (_struktur, _sofort) = (stand, false);
        var pfad = Tooltips.QuellePfad(_leib);
        var rollen = (_listenRolle is { } l && IsInstanceValid(l) ? l.ScrollVertical : 0, _warenRolle is { } r && IsInstanceValid(r) ? r.ScrollVertical : 0);
        UiHilfe.KinderEntfernen(_leib);
        _zielflaechen.Clear();
        _zeitlich.Clear();
        if (_hofRolle is { } hof && IsInstanceValid(hof)) _hofStand = hof.ScrollVertical;
        (_listenRolle, _warenRolle, _geleit, _hofRolle) = (null, null, null, null);
        if (_reiter == Fahren) FahrenBauen(w, b, rollen);
        else HofBauen(w, b);
        Tooltips.QuelleWiederfinden(_leib, pfad);
    }

    private static void Setzen(Label label, string text)
    {
        if (label.Text != text) label.Text = text;
    }

    private static bool PopupOffen(Node knoten)
    {
        foreach (var kind in knoten.GetChildren(true))
            if (kind is PopupMenu { Visible: true } || PopupOffen(kind)) return true;
        return false;
    }

    /// <summary>Alles, was das Fenster zeigt, als Zeichenkette – ändert sie sich, wird neu gebaut.</summary>
    private string Stand(Stadtwirtschaft w, Betrieb b)
    {
        var teile = new List<string> { _reiter, b.Name, _groesse.ToString(), Zahlenformat.Ganz(Math.Floor(_spieler!.Vermoegen)), _wartetVerkauf.Count.ToString(), w.HausFaehrtAutomatisch(_spieler).ToString() };
        foreach (var e in Karrenrechnung.Meine(w, _spieler))
        {
            var k = e.Karren;
            teile.Add($"{e.Schluessel}:{k.Name}:{k.Zustand}:{k.Unterwegs}:{OhneZahlen(k.ZustandText(_simulation!.Zeit))}:{Karrenrechnung.Ort(w, e)}:{string.Join(",", k.Ladung.OrderBy(x => x.Key, StringComparer.Ordinal))}:{k.Eskorte}:{k.NachtsFahren}:{k.Vormerkung is not null}");
        }
        foreach (var x in w.Betriebe.Where(x => x.Konto == _spieler))
            teile.Add($"{x.Name}:{x.LagerKapazitaetJeWare}:{string.Join(",", x.Lager.OrderBy(y => y.Key, StringComparer.Ordinal))}");
        if (_karren is { Zustand: KarrenZustand.AmMarkt })
            teile.Add(MarktOffen(w) + string.Join(",", w.Markt.Staende.Select(s => Zahlenformat.Kommazahl(w.KarrenKaufpreis(s.Ware, 1)))));
        teile.Add(_karren is null ? "-" : Karrenrechnung.Meine(w, _spieler).FirstOrDefault(e => e.Karren == _karren)?.Schluessel ?? "-");
        teile.Add(string.Join(",", Karrenrechnung.Von(w, _spieler, _gewaehlt).Select(e => e.Schluessel)));
        teile.Add($"{_ziel}|{_hafen}|{_eskorte}|{_imBild}|{_merker.Fracht}|{w.Schiffahrt.KarrenZumHafen}|{w.Schiffahrt.HafenOffen}");
        teile.Add(string.Join(",", w.Daten.Logistik.Eskorten.Keys.Where(w.Wache.EskorteVerfuegbar)));
        return string.Join(";", teile);
    }

    /// <summary>Die Restminuten ändern sich laufend; neu gebaut wird nur, wenn sich sonst etwas am Zustand ändert.</summary>
    private static string OhneZahlen(string text) => new(text.Where(z => !char.IsDigit(z)).ToArray());

    /// <summary>Texte, Sperren und Vorschauen, die sich ohne Neuaufbau nachziehen (viermal je Sekunde).</summary>
    private readonly List<Action> _zeitlich = new();

    private static Label Schrift(string text, string typ, bool zentriert = false) => new()
    {
        Text = text, ThemeTypeVariation = typ, VerticalAlignment = VerticalAlignment.Center,
        HorizontalAlignment = zentriert ? HorizontalAlignment.Center : HorizontalAlignment.Left, MouseFilter = MouseFilterEnum.Pass,
    };

    private static TextureRect KarrenBildchen(Karren k, int seite) => new()
    {
        Texture = FensterStil.Thema.GetIcon(k.Daten.Sorten > 1 ? "pferdekarren" : "handkarren", "TischBild"), CustomMinimumSize = new Vector2(seite, seite),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps, SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore,
    };

    /// <summary>Befehl an den Kern; wird er abgelehnt, nennt ein kleines Fenster den Grund.</summary>
    private void Befehlen(Befehl befehl, Action? danach = null, Action? beantwortet = null)
    {
        var partie = _partie;
        UiHilfe.Befehlen(_simulation, _spieler, befehl, this, e =>
        {
            if (partie != _partie) return; // Antwort aus einer früheren Partie
            beantwortet?.Invoke();
            Gemeldet?.Invoke(UiHilfe.MeldungText(e));
            (_struktur, _sofort) = ("", true);
            if (!e.Erfolg) Abbruch(e.Meldung);
            else danach?.Invoke();
        });
    }
}
