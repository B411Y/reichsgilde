using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Das Lagerfenster im Stil des Marktfensters: links alle Waren des Betriebs mit Bestand, rechts die gewählte Ware mit Zutaten und Gewinn;
/// bei der Geldleihe der Tresor, bei der Wache die Waffenkammer. Liest den Kern nur; Regale und Zurückhalten gehen als Befehle hinaus.
/// </summary>
public partial class LagerTischAnzeige : TischFenster
{
    private sealed record Zeile(TischZeile Knopf, Warenbild Bild, Label Bestand, ProgressBar Balken, Control Siegel);

    private readonly Dictionary<string, Zeile> _zeilen = new();
    private readonly HashSet<string> _zugeklappt = new();
    private Simulation? _simulation;
    private Konto? _spieler;
    private Betrieb? _betrieb;
    private bool _gebaut, _eng, _sonder;
    private string _stand = "";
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
    private Control? _mulde; // rechte Seite; ihre Hinweise gehören zur gewählten Ware
    private BoxContainer _detailKopf = null!;

    public event Action<string>? Gemeldet;
    public event Action<Betrieb, int, string, int>? KarrenSchickenGewuenscht;

    protected override string Schluessel => "Lager";
    protected override bool Gebaut => _gebaut;

    private Control _vollWarnung = null!;
    private HBoxContainer _kopf = null!;
    private VBoxContainer _spalte = null!;
    private Control _kopfRest = null!;
    private Button _schicken = null!;

    public void Verbinden(Simulation simulation, Konto spieler)
    {
        (_simulation, _spieler, _betrieb, _gebaut) = (simulation, spieler, null, false);
        Hide();
    }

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
        _stand = Stand(w, b);
        _sonder = w.Bank.IstBankbetrieb(b) || w.Wache.IstWachbetrieb(b) || Waren(b).Count == 0;
        var spalte = _spalte = new VBoxContainer();
        Rahmen.AddChild(spalte);
        spalte.AddChild(Kopfzeile(w));
        if (_sonder)
        {
            spalte.AddChild(SonderBauen(w, b));
            return;
        }
        var leib = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill };
        spalte.AddChild(leib);
        leib.AddChild(ListeBauen(w, b));
        leib.AddChild(DetailBauen(w));
        var voll = Waren(b).FirstOrDefault(x => b.ImLager(x) >= b.LagerKapazitaetJeWare);
        Waehlen(_ware is not null && _zeilen.ContainsKey(_ware) ? _ware : voll ?? (_zeilen.ContainsKey(b.Produkt) ? b.Produkt : _zeilen.Keys.First()));
    }

    /// <summary>Ändert sich dieser Stand, wird das Fenster neu gebaut (andere Waren; beim Tresor und bei der Waffenkammer jeder angezeigte Wert).</summary>
    private static string Stand(Stadtwirtschaft w, Betrieb b)
    {
        var stand = string.Join(",", Waren(b)) + "|" + b.Produkt + "|" + string.Join(",", b.Zutaten.Keys);
        if (w.Bank.IstBankbetrieb(b)) stand += $"|{Math.Round(w.Bank.Kasse(b))}|{Math.Round(w.Bank.Rahmen(b))}|{Math.Round(w.Bank.RahmenVoll(b))}";
        if (w.Bank.IstBankbetrieb(b) || w.Wache.IstWachbetrieb(b))
            stand += "|" + string.Join(",", w.Werkstaetten.Einrichtungsliste(b).Select(e => $"{e.Kennung}:{e.Gekauft}:{Math.Round(w.Baupreis(b.Konto, e.Preis))}"));
        return stand;
    }

    /// <summary>Tresor (Geldleihe), Waffenkammer (Wache) oder ein Betrieb ohne Ware: keine Liste, nur die Vertiefung mit den Angaben.</summary>
    private Control SonderBauen(Stadtwirtschaft w, Betrieb b)
    {
        var mulde = Tisch.Mulde();
        mulde.ThemeTypeVariation = "TischMuldeHandel";
        mulde.SizeFlagsVertical = SizeFlags.ExpandFill;
        var rolle = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        mulde.AddChild(rolle);
        var spalte = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, ThemeTypeVariation = "TischWarenText" };
        rolle.AddChild(spalte);

        void Zeile(string text, string art = "TischDunkelText") =>
            spalte.AddChild(new Label { Text = text, ThemeTypeVariation = art, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = SizeFlags.ExpandFill });
        var waehrung = w.Daten.Allgemein.Waehrung;
        void Stueck(string kennung, string ort)
        {
            if (w.Werkstaetten.Einrichtungsliste(b).FirstOrDefault(e => e.Kennung == kennung) is not { } s) return;
            spalte.AddChild(new HSeparator());
            Zeile(s.Name, "TischDunkelName");
            if (s.Gekauft) Zeile($"Gekauft: {s.Wirkung}", "TischDunkelLageGut");
            else Zeile($"{Zahlenformat.Ganz(w.Baupreis(b.Konto, s.Preis))} {waehrung}, {ort} unter „Einrichtung“: {s.Wirkung}");
        }

        if (w.Bank.IstBankbetrieb(b))
        {
            Zeile($"Kasse: {Zahlenformat.Ganz(w.Bank.Kasse(b))} {waehrung}", "TischDunkelName");
            Zeile($"Die Schreiber betreuen davon {Zahlenformat.Ganz(w.Bank.Rahmen(b))}, voll besetzt {Zahlenformat.Ganz(w.Bank.RahmenVoll(b))}.");
            Zeile("Einzahlen und Abheben: am Hauptbuchpult in der Wechselstube.", "TischDunkelLeise");
            foreach (var kennung in new[] { "Pfandkammer", "Kassenschrank", "Eisentuer" }) Stueck(kennung, "am Wandschrank");
        }
        else if (w.Wache.IstWachbetrieb(b))
        {
            Zeile("Hellebarden, Rüstungen und Schilde stellt die Stadt – hier lagert keine Ware.");
            Stueck("Regale", "an der Waffenwand");
        }
        else Zeile("Das Lager ist leer.");
        return mulde;
    }

    private Control Kopfzeile(Stadtwirtschaft w)
    {
        var kopf = _kopf = new HBoxContainer { CustomMinimumSize = new Vector2(0, Mass("kopf")), ThemeTypeVariation = "TischKopfReihe" };
        var b = _betrieb!;
        var titel = w.Bank.IstBankbetrieb(b) ? "Tresor" : w.Wache.IstWachbetrieb(b) ? "Waffenkammer" : "Lager";
        kopf.AddChild(new Label { Text = titel, ThemeTypeVariation = "TischTitel" });
        kopf.AddChild(Luecke("titel_luecke"));
        _ort = new Label { ThemeTypeVariation = "TischUhr", SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
        kopf.AddChild(_ort);
        _kopfRest = new Control { SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore, Visible = false };
        kopf.AddChild(_kopfRest);

        var grenze = Tisch.Plakette("Je Ware", "0");
        grenze.TooltipText = "So viele Stück jeder Ware passen ins Lager. Ist es voll, ruht die Arbeit an der Ware.";
        grenze.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _jeWare = (Label)grenze.GetChild(0).GetChild(1);
        kopf.AddChild(grenze);
        grenze.Visible = !_sonder;

        // Volle hergestellte Ware: derselbe Hinweis mit Siegel und Knopf wie am Markt, wenn dort kein Karren steht
        var warnung = new HBoxContainer { MouseFilter = MouseFilterEnum.Pass, ThemeTypeVariation = "TischWarnReihe", Visible = false,
                                          TooltipText = "Eine hergestellte Ware ist voll: An ihr ruht die Arbeit, bis der Karren etwas fortbringt." };
        _vollWarnung = warnung;
        kopf.AddChild(warnung);
        warnung.AddChild(Tisch.Siegel());
        _schicken = Tisch.NurTastenfokus(Tisch.Knopf("Karren schicken", haupt: true));
        _schicken.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _schicken.Pressed += () =>
        {
            if (_simulation?.Wirtschaft is { } welt && _spieler is { } s && _betrieb is { } mit && Marktrechnung.Fracht(welt, s, mit, _ware, out _) is { } f)
                KarrenSchickenGewuenscht?.Invoke(mit, f.Nr, f.Ware, f.Menge);
        };
        warnung.AddChild(_schicken);

        _regale = Tisch.NurTastenfokus(Tisch.Knopf("", haupt: true));
        _regale.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _regale.Visible = false; // Aktualisieren zeigt den Knopf, solange Regale zu kaufen sind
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
        KopfKnoepfe(kopf, _sonder ? "Was in diesem Haus liegt und was es schützt." : "Bestand je Ware in diesem Betrieb. Rot und Siegel: voll.", "lager");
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
        var mulde = _mulde = Tisch.Mulde();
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
        if (_ware != ware && _mulde is not null) Tooltips.SchliessenAus(_mulde); // Hinweise der alten Ware
        _ware = ware;
        neu.Knopf.ThemeTypeVariation = "TischZeileWahl";
        Aktualisieren();
    }

    protected override void FassungSetzen(bool eng, bool schmal, float hoehe)
    {
        if (eng == _eng && Mathf.IsEqualApprox(hoehe, _hoehe)) return;
        _eng = eng;
        _hoehe = hoehe;
        OrtSetzen(schmal);
        var zusatz = eng ? "_eng" : "";
        if (_sonder) return;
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

    /// <summary>Im schmalen Bild (200 %) steht der Betriebsname unter der Kopfzeile, sonst neben dem Titel.</summary>
    private void OrtSetzen(bool schmal)
    {
        _kopfRest.Visible = schmal; // hält die Knöpfe rechts, solange der Name fehlt
        var ziel = schmal ? (Node)_spalte : _kopf;
        if (_ort.GetParent() == ziel) return;
        _ort.Reparent(ziel);
        ziel.MoveChild(_ort, schmal ? 1 : _kopfRest.GetIndex());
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
        if (!_gebaut || !Visible || _simulation?.Wirtschaft is not { } w || _betrieb is not { } b || _spieler is null) return;
        if (b.Konto != _spieler || !w.Betriebe.Contains(b))
        {
            Hide(); // verkauft, vererbt oder abgerissen
            return;
        }
        if (Stand(w, b) != _stand)
        {
            Bauen(w);
            Anpassen();
        }
        NadelNachziehen();
        Setzen(_ort, b.Name);
        if (_sonder || _ware is not { } ware) return;
        var grenze = b.LagerKapazitaetJeWare;
        Setzen(_jeWare, Zahlenformat.Ganz(grenze));
        _vollWarnung.Visible = w.VerwalterhandelVerboten(_spieler) is not null && b.Artdaten.Produkte.Any(x => b.ImLager(x) >= grenze);
        var fracht = Marktrechnung.Fracht(w, _spieler, b, ware, out var keinKarren);
        _schicken.Disabled = fracht is null;
        _schicken.TooltipText = fracht is { } f ? $"Karrenfahrt zum Markt mit {Zahlenformat.Ganz(f.Menge)} × {f.Ware} vorbereiten." : keinKarren;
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
