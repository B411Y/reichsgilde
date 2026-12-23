using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Das Lagerfenster im Stil des Marktfensters (Entwurf, noch nicht im Spiel verdrahtet): links alle Waren des Betriebs mit Bestand, rechts die
/// gewählte Ware mit Zutaten und Gewinn. Liest den Kern nur; Regale und Zurückhalten gehen als Befehle hinaus.
/// </summary>
public partial class LagerTischAnzeige : TischFenster
{
    private sealed record Zeile(TischZeile Knopf, Warenbild Bild, Label Bestand, ProgressBar Balken, Control Siegel);

    private readonly Dictionary<string, Zeile> _zeilen = new();
    private readonly HashSet<string> _zugeklappt = new();
    private Simulation? _simulation;
    private Konto? _spieler;
    private Betrieb? _betrieb;
    private bool _gebaut, _eng;
    private float _hoehe;
    private string? _ware;
    private double _seit;

    private Label _ort = null!, _jeWare = null!, _name = null!, _wort = null!, _preis = null!, _bestandText = null!, _gewinn = null!;
    private Button _regale = null!, _halten = null!;
    private Label _regalePreis = null!;
    private Warenbild _bild = null!;
    private ProgressBar _bestandBalken = null!;
    private Control _zutatenTeil = null!, _gewinnTeil = null!;
    private HBoxContainer _zutaten = null!;
    private Control _liste = null!;
    private PergamentBlatt _blatt = null!;
    private BoxContainer _detailKopf = null!;

    public event Action<string>? Gemeldet;

    protected override string Schluessel => "Lager";
    protected override bool Gebaut => _gebaut;

    public void Verbinden(Simulation simulation, Konto spieler) => (_simulation, _spieler) = (simulation, spieler);

    public void Oeffnen(Betrieb betrieb)
    {
        if (_simulation?.Wirtschaft is not { } w) return;
        if (betrieb != _betrieb) _ware = null;
        _betrieb = betrieb;
        Bauen(w);
        Show();
        Anpassen();
        Aktualisieren();
    }

    private static List<string> Waren(Betrieb b) =>
        b.Zutaten.Keys.Concat(b.Artdaten.Produkte).Append(b.Produkt).Concat(b.Lager.Keys).Where(x => !string.IsNullOrEmpty(x)).Distinct().ToList();

    private void Bauen(Stadtwirtschaft w)
    {
        UiHilfe.KinderEntfernen(Rahmen);
        _zeilen.Clear();
        _gebaut = true;
        _hoehe = 0;
        var b = _betrieb!;
        var spalte = new VBoxContainer();
        Rahmen.AddChild(spalte);
        spalte.AddChild(Kopfzeile(w));
        var leib = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        spalte.AddChild(leib);
        leib.AddChild(ListeBauen(w, b));
        leib.AddChild(DetailBauen(w));
        var voll = Waren(b).FirstOrDefault(x => b.ImLager(x) >= b.LagerKapazitaetJeWare);
        Waehlen(_ware is not null && _zeilen.ContainsKey(_ware) ? _ware : voll ?? (_zeilen.ContainsKey(b.Produkt) ? b.Produkt : _zeilen.Keys.First()));
    }

    private Control Kopfzeile(Stadtwirtschaft w)
    {
        var kopf = new HBoxContainer { CustomMinimumSize = new Vector2(0, Mass("kopf")), ThemeTypeVariation = "TischKopfReihe" };
        kopf.AddChild(new Label { Text = "Lager", ThemeTypeVariation = "TischTitel" });
        kopf.AddChild(Luecke("titel_luecke"));
        _ort = new Label { ThemeTypeVariation = "TischUhr", SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
        kopf.AddChild(_ort);

        var grenze = Tisch.Plakette("Je Ware", "0");
        grenze.TooltipText = "So viele Stück jeder Ware passen ins Lager. Ist es voll, ruht die Arbeit an der Ware.";
        grenze.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _jeWare = (Label)grenze.GetChild(0).GetChild(1);
        kopf.AddChild(grenze);

        _regale = Tisch.NurTastenfokus(Tisch.Knopf("", haupt: true));
        _regale.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _regale.CustomMinimumSize = new Vector2(Mass("regale"), Mass("kopf") - 6);
        var inhalt = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        inhalt.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        inhalt.AddChild(new Label { Text = "Regale", ThemeTypeVariation = "TischDunkelText" });
        _regalePreis = new Label { ThemeTypeVariation = "TischBetrag" };
        inhalt.AddChild(_regalePreis);
        inhalt.AddChild(Tisch.Muenze());
        _regale.AddChild(inhalt);
        _regale.Pressed += () =>
        {
            if (_betrieb is { } b) Befehlen(new EinrichtungKaufen(b.Name, "Regale"));
        };
        kopf.AddChild(_regale);

        Tooltips.Unter(_regale, kopf);
        KopfKnoepfe(kopf, "Bestand je Ware in diesem Betrieb. Rot und Siegel: voll.", "lager");
        return kopf;
    }

    private Control ListeBauen(Stadtwirtschaft w, Betrieb b)
    {
        var liste = TischListe.Neu();
        _blatt = liste.Blatt;
        _liste = liste.Blatt;
        liste.Kopf.AddChild(new Control { CustomMinimumSize = new Vector2(FensterStil.Mass("klein", "Warenbild") + Mass("zeile_rand"), 0) });
        liste.Kopf.AddChild(new Label { Text = "Ware", ThemeTypeVariation = "TischSpalte", SizeFlagsHorizontal = SizeFlags.ExpandFill });
        liste.Kopf.AddChild(new Label { Text = "Bestand", ThemeTypeVariation = "TischSpalte", HorizontalAlignment = HorizontalAlignment.Right, CustomMinimumSize = new Vector2(Mass("spalte_bestand"), 0) });
        liste.Kopf.AddChild(new Control { CustomMinimumSize = new Vector2(Mass("balken_breite") + Mass("spalte_siegel") + Mass("rollbalken") + 8, 0) });

        var hergestellt = b.Artdaten.Produkte.ToList();
        var zutaten = b.Zutaten.Keys.Where(x => !hergestellt.Contains(x)).ToList();
        var sonst = Waren(b).Where(x => !hergestellt.Contains(x) && !zutaten.Contains(x)).ToList();
        foreach (var (name, waren) in new[] { ("Hergestellt", hergestellt), ("Zutaten", zutaten), ("Sonst im Lager", sonst) })
        {
            if (waren.Count == 0) continue;
            var gruppe = TischListe.Gruppe(liste, name, _zugeklappt);
            foreach (var ware in waren) gruppe.AddChild(WarenZeile(w, b, ware));
        }
        TischListe.Abschliessen(liste);
        return liste.Blatt;
    }

    private TischZeile WarenZeile(Stadtwirtschaft w, Betrieb b, string ware)
    {
        var stufe = Warenwertigkeit.Stufe(w.Daten, ware);
        var knopf = new TischZeile { Tipp = () => Tooltip(ware), ThemeTypeVariation = "TischZeile", CustomMinimumSize = new Vector2(0, Mass("zeile")), TooltipText = ware };
        Tooltips.Merken(knopf, ware, Warenbild.Farbe(stufe));
        knopf.AddToGroup("rg_pfeiltasten");
        knopf.Pressed += () => Waehlen(ware);
        knopf.FocusEntered += () => Waehlen(ware);
        var zeile = knopf.Inhalt();
        var bild = new Warenbild(ware, stufe, gross: false) { MouseFilter = MouseFilterEnum.Ignore };
        zeile.AddChild(bild);
        zeile.AddChild(new Label { Text = ware, ThemeTypeVariation = "TischName", ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis, VerticalAlignment = VerticalAlignment.Center, SizeFlagsHorizontal = SizeFlags.ExpandFill });
        if (ware == b.Produkt)
        {
            var stern = new Control { CustomMinimumSize = new Vector2(Mass("stern"), Mass("stern")), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
            stern.Draw += () => SternZeichnen(stern);
            zeile.AddChild(stern);
        }
        var bestand = new Label { ThemeTypeVariation = "TischZahl", HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, CustomMinimumSize = new Vector2(Mass("spalte_bestand"), 0) };
        zeile.AddChild(bestand);
        var balken = new ProgressBar { ThemeTypeVariation = "TischBalken", ShowPercentage = false, SizeFlagsVertical = SizeFlags.ShrinkCenter, CustomMinimumSize = new Vector2(Mass("balken_breite"), Mass("balken")), MouseFilter = MouseFilterEnum.Ignore };
        zeile.AddChild(balken);
        var platz = new Control { CustomMinimumSize = new Vector2(Mass("spalte_siegel"), Mass("spalte_siegel")), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore };
        var siegel = Tisch.Siegel();
        siegel.MouseFilter = MouseFilterEnum.Ignore;
        siegel.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        platz.AddChild(siegel);
        zeile.AddChild(platz);
        _zeilen[ware] = new Zeile(knopf, bild, bestand, balken, siegel);
        return knopf;
    }

    /// <summary>Der Stern der Hauptware (die Schrift hat keinen).</summary>
    private void SternZeichnen(Control feld)
    {
        var mitte = feld.Size / 2;
        var aussen = Mathf.Min(mitte.X, mitte.Y);
        var punkte = Enumerable.Range(0, 10).Select(i =>
        {
            var winkel = -Mathf.Pi / 2 + i * Mathf.Pi / 5;
            return mitte + new Vector2(Mathf.Cos(winkel), Mathf.Sin(winkel)) * (i % 2 == 0 ? aussen : aussen * 0.45f);
        }).ToArray();
        feld.DrawColoredPolygon(punkte, FensterStil.Farbe("stern", "TischFenster"));
    }

    private Control DetailBauen(Stadtwirtschaft w)
    {
        var mulde = Tisch.Mulde();
        mulde.ThemeTypeVariation = "TischMuldeHandel";
        mulde.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        mulde.SizeFlagsVertical = SizeFlags.ExpandFill;
        var rolle = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        mulde.AddChild(rolle);
        var spalte = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, ThemeTypeVariation = "TischWarenText" };
        rolle.AddChild(spalte);

        _detailKopf = new BoxContainer();
        spalte.AddChild(_detailKopf);
        _bild = new Warenbild(_zeilen.Keys.First(), 0, gross: true) { Tipp = () => Tooltip(_ware!) };
        _detailKopf.AddChild(_bild);
        var text = new VBoxContainer { ThemeTypeVariation = "TischWarenText" };
        _detailKopf.AddChild(text);
        _name = new Label { ThemeTypeVariation = "TischDunkelName" };
        text.AddChild(_name);
        _wort = new Label { ThemeTypeVariation = "TischDunkelWort" };
        text.AddChild(_wort);
        var preisReihe = new HBoxContainer { ThemeTypeVariation = "TischPreisReihe", TooltipText = "Preis am Markt", MouseFilter = MouseFilterEnum.Pass };
        text.AddChild(preisReihe);
        _preis = new Label { ThemeTypeVariation = "TischDunkelPreis" };
        preisReihe.AddChild(_preis);
        preisReihe.AddChild(Tisch.Muenze());

        var bestand = new HBoxContainer();
        spalte.AddChild(bestand);
        _bestandBalken = new ProgressBar { ThemeTypeVariation = "TischBalken", ShowPercentage = false, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter, CustomMinimumSize = new Vector2(0, Mass("balken")) };
        bestand.AddChild(_bestandBalken);
        _bestandText = new Label { ThemeTypeVariation = "TischDunkelText" };
        bestand.AddChild(_bestandText);

        var zutatenTeil = new VBoxContainer();
        _zutatenTeil = zutatenTeil;
        spalte.AddChild(zutatenTeil);
        zutatenTeil.AddChild(new HSeparator());
        zutatenTeil.AddChild(new Label { Text = "Zutaten je Stück", ThemeTypeVariation = "TischDunkelLeise" });
        _zutaten = new HBoxContainer();
        zutatenTeil.AddChild(_zutaten);
        var gewinnReihe = new HBoxContainer { MouseFilter = MouseFilterEnum.Pass };
        _gewinnTeil = gewinnReihe;
        spalte.AddChild(gewinnReihe);
        gewinnReihe.AddChild(new Label { Text = "Gewinn je Stück", ThemeTypeVariation = "TischDunkelText" });
        _gewinn = new Label { ThemeTypeVariation = "TischDunkelLageGut" };
        gewinnReihe.AddChild(_gewinn);
        gewinnReihe.AddChild(Tisch.Muenze());

        _halten = Tisch.NurTastenfokus(Tisch.Knopf("Zurückhalten"));
        _halten.ToggleMode = true;
        _halten.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        _halten.TooltipText = "Der Karren verkauft diese Ware nicht von selbst.";
        _halten.Toggled += an =>
        {
            if (_betrieb is { } b) Befehlen(new WareZurueckhalten(b.Name, _ware!, an));
        };
        spalte.AddChild(_halten);
        return mulde;
    }

    private void Befehlen(Befehl befehl) => UiHilfe.Befehlen(_simulation, _spieler, befehl, this, e =>
    {
        Gemeldet?.Invoke(UiHilfe.MeldungText(e));
        Aktualisieren();
    });

    private string Tooltip(string ware)
    {
        if (_simulation?.Wirtschaft is not { } w || _betrieb is not { } b) return ware;
        var text = InnenTafel.WarenTipp(w, b, ware); // erste Zeile ist der Name, der steht schon im Kopf
        return text[(text.IndexOf('\n') + 1)..];
    }

    private void Waehlen(string ware)
    {
        if (!_zeilen.TryGetValue(ware, out var neu)) return;
        if (_ware is not null && _zeilen.TryGetValue(_ware, out var alt)) alt.Knopf.ThemeTypeVariation = "TischZeile";
        _ware = ware;
        neu.Knopf.ThemeTypeVariation = "TischZeileWahl";
        Aktualisieren();
    }

    protected override void FassungSetzen(bool eng, bool schmal, float hoehe)
    {
        if (eng == _eng && Mathf.IsEqualApprox(hoehe, _hoehe)) return;
        _eng = eng;
        _hoehe = hoehe;
        var zusatz = eng ? "_eng" : "";
        _liste.CustomMinimumSize = new Vector2(Mass("liste" + zusatz), 0);
        _blatt.SeitenAbstand(FensterStil.Mass("abstand_seite" + zusatz, "TischBlatt"));
        foreach (var z in _zeilen.Values)
        {
            z.Knopf.CustomMinimumSize = new Vector2(0, Mass("zeile" + zusatz));
            z.Bild.Seite = FensterStil.Mass("klein" + zusatz, "Warenbild");
            z.Bestand.CustomMinimumSize = new Vector2(Mass("spalte_bestand" + zusatz), 0);
            z.Balken.CustomMinimumSize = new Vector2(Mass("balken_breite" + zusatz), Mass("balken"));
        }
        _bild.Seite = Mass(eng ? "bild_eng" : "bild_mit_karren");
        Aktualisieren();
    }

    public override void _Process(double delta)
    {
        if (!Visible || !_gebaut) return;
        Anpassen();
        _seit += delta;
        if (_seit >= 0.25) Aktualisieren();
    }

    private static void Setzen(Label feld, string text)
    {
        if (feld.Text != text) feld.Text = text;
    }

    private void Aktualisieren()
    {
        _seit = 0;
        if (!_gebaut || !Visible || _simulation?.Wirtschaft is not { } w || _betrieb is not { } b || _ware is not { } ware || _spieler is null) return;
        NadelNachziehen();
        var grenze = b.LagerKapazitaetJeWare;
        Setzen(_ort, b.Name);
        Setzen(_jeWare, Zahlenformat.Ganz(grenze));
        var regale = w.Werkstaetten.Baum(b).Stuecke.FirstOrDefault(e => e.Kennung == "Regale");
        var kaufbar = regale is not null && regale.Zustand != Baumzustand.Gekauft;
        _regale.Visible = kaufbar;
        if (kaufbar)
        {
            Setzen(_regalePreis, Zahlenformat.Ganz(regale!.Preis));
            _regale.Disabled = regale.Verboten is not null;
            _regale.TooltipText = regale.Verboten is { } grund ? $"Gesperrt: {grund}" : $"{regale.Name}: {regale.Wirkung}";
        }
        foreach (var (name, z) in _zeilen)
        {
            var menge = b.ImLager(name);
            var voll = menge >= grenze;
            Setzen(z.Bestand, $"{Zahlenformat.Ganz(menge)} / {Zahlenformat.Ganz(grenze)}");
            z.Balken.MaxValue = grenze;
            z.Balken.Value = Math.Min(menge, grenze);
            z.Balken.ThemeTypeVariation = voll ? "TischBalkenVoll" : "TischBalken";
            z.Siegel.Visible = voll;
        }

        var stufe = Warenwertigkeit.Stufe(w.Daten, ware);
        if (_name.Text != ware)
        {
            _bild.Zeige(ware, stufe);
            _name.Text = ware;
            _wort.Text = Warenwertigkeit.Wort(stufe).ToLowerInvariant();
        }
        var bestand = b.ImLager(ware);
        _bestandBalken.MaxValue = grenze;
        _bestandBalken.Value = Math.Min(bestand, grenze);
        _bestandBalken.ThemeTypeVariation = bestand >= grenze ? "TischBalkenVoll" : "TischBalken";
        Setzen(_bestandText, $"{Zahlenformat.Ganz(bestand)} von {Zahlenformat.Ganz(grenze)}");
        Setzen(_preis, w.Daten.Waren.ContainsKey(ware) ? Zahlenformat.Kommazahl(w.Markt[ware].Preis) : "–");

        var daten = w.Daten.Waren.GetValueOrDefault(ware);
        var erzeugt = b.Artdaten.Produkte.Contains(ware);
        _zutatenTeil.Visible = erzeugt && daten?.Zutaten.Count > 0;
        if (_zutatenTeil.Visible && _zutaten.GetMeta("ware", "").AsString() != ware)
        {
            UiHilfe.KinderEntfernen(_zutaten);
            _zutaten.SetMeta("ware", ware);
            foreach (var (zutat, stueck) in daten!.Zutaten)
            {
                _zutaten.AddChild(new Warenbild(zutat, Warenwertigkeit.Stufe(w.Daten, zutat), gross: false));
                _zutaten.AddChild(new Label { Text = $"{Zahlenformat.Ganz(stueck)}  ", ThemeTypeVariation = "TischDunkelText" });
            }
        }
        _gewinnTeil.Visible = erzeugt && b.IstWerkstatt;
        if (_gewinnTeil.Visible)
        {
            var gewinn = Kalkulation.GewinnJeStueck(w, b, ware).Gewinn;
            Setzen(_gewinn, (gewinn >= 0 ? "+" : "−") + Zahlenformat.Kommazahl(Math.Abs(gewinn)));
            _gewinn.ThemeTypeVariation = gewinn >= 0 ? "TischDunkelLageGut" : "TischDunkelLageSchlecht";
            _gewinnTeil.TooltipText = Tooltip(ware);
        }
        _halten.Visible = w.VerwalterhandelVerboten(_spieler) is null;
        _halten.SetPressedNoSignal(b.HaeltZurueck(ware));
    }
}
