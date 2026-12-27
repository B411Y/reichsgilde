using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

public partial class MarktTischAnzeige
{
    private sealed record HandelsKnopf(Button Knopf, Label Betrag, Control Muenze);

    private BoxContainer _warenKopf = null!;
    private Warenbild _bild = null!;
    private PanelContainer _mulde = null!;
    private TischLage _lage = null!;
    private VBoxContainer _warenText = null!;
    private Label _name = null!, _wort = null!, _preis = null!, _lagerZahl = null!, _karrenZahl = null!, _meldung = null!;
    private Control _karrenPlakette = null!, _mengenReihe = null!, _knopfReihe = null!;
    private Zahlfeld _mengenFeld = null!;
    private Button _weniger = null!, _mehr = null!, _alles = null!;
    private HandelsKnopf _verkaufen = null!, _kaufen = null!;
    private int _menge = 10;
    private (string Ware, Karren? Karren) _meldungFuer;
    private bool _eng, _schmal;
    private float _hoehe;

    private Control HandelBauen(Stadtwirtschaft w)
    {
        var mulde = Tisch.Mulde();
        _mulde = mulde;
        mulde.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        mulde.SizeFlagsVertical = SizeFlags.ExpandFill;
        var spalte = new VBoxContainer();
        mulde.AddChild(spalte);

        // Oben rollt, was bei wenig Platz nicht passt; Menge und Knöpfe darunter bleiben immer sichtbar
        var rolle = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill };
        spalte.AddChild(rolle);
        var inhalt = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        rolle.AddChild(inhalt);

        _warenKopf = new BoxContainer();
        inhalt.AddChild(_warenKopf);
        _bild = new Warenbild(_zeilen.Keys.First(), 0, gross: true) { Tipp = () => Tooltip(_ware!) };
        _warenKopf.AddChild(_bild);
        _warenText = new VBoxContainer { ThemeTypeVariation = "TischWarenText" };
        _warenKopf.AddChild(_warenText);
        _name = new Label { ThemeTypeVariation = "TischDunkelName" };
        _warenText.AddChild(_name);
        _wort = new Label { ThemeTypeVariation = "TischDunkelWort" };
        _warenText.AddChild(_wort);
        var preisReihe = new HBoxContainer { ThemeTypeVariation = "TischPreisReihe" };
        _warenText.AddChild(preisReihe);
        _preis = new Label { ThemeTypeVariation = "TischDunkelPreis" };
        preisReihe.AddChild(_preis);
        preisReihe.AddChild(Tisch.Muenze());
        _lage = new TischLage("TischDunkelLage");
        preisReihe.AddChild(_lage);
        var plaketten = new HBoxContainer();
        _warenText.AddChild(plaketten);
        var lager = Tisch.Plakette("Lager", "0");
        lager.TooltipText = "In allen eigenen Lagern";
        _lagerZahl = (Label)lager.GetChild(0).GetChild(1);
        plaketten.AddChild(lager);
        var karren = Tisch.Plakette("Karren", "0");
        karren.TooltipText = "Auf dem gewählten Karren";
        _karrenPlakette = karren;
        _karrenZahl = (Label)karren.GetChild(0).GetChild(1);
        plaketten.AddChild(karren);

        inhalt.AddChild(KarrenBauen(w));

        _mengenReihe = MengeBauen();
        spalte.AddChild(_mengenReihe);
        var knoepfe = new HBoxContainer();
        _knopfReihe = knoepfe;
        spalte.AddChild(knoepfe);
        _verkaufen = HandelsKnopfBauen(knoepfe, "Verkaufen", haupt: false, () => Handeln(kaufen: false));
        _kaufen = HandelsKnopfBauen(knoepfe, "Kaufen", haupt: true, () => Handeln(kaufen: true));
        _meldung = new Label { ThemeTypeVariation = "TischBetrag", AutowrapMode = TextServer.AutowrapMode.WordSmart, ClipText = true, MouseFilter = MouseFilterEnum.Pass };
        _meldung.CustomMinimumSize = new Vector2(0, _meldung.GetLineHeight());
        _meldung.MaxLinesVisible = 2;
        spalte.AddChild(_meldung);
        return mulde;
    }

    private Control MengeBauen()
    {
        var reihe = new HBoxContainer();
        reihe.AddChild(new Label { Text = "Menge", ThemeTypeVariation = "TischDunkelText", SizeFlagsHorizontal = SizeFlags.ExpandFill });
        _weniger = Tisch.NurTastenfokus(Tisch.QuadratKnopf("−", ""));
        _weniger.Pressed += () => _mengenFeld.Value = Math.Max(0, _menge - 1);
        reihe.AddChild(_weniger);
        _mengenFeld = new Zahlfeld
        {
            Sofort = true, MinValue = 0, MaxValue = 9999, Step = 1, Value = _menge, ThemeTypeVariation = "TischMenge",
            CustomMinimumSize = new Vector2(Mass("menge"), 0), SizeFlagsVertical = SizeFlags.ShrinkCenter,
        };
        // Kein Neuaufbau: Getipptes zählt sofort für Beträge und Sperren, das Feld selbst wird nie überschrieben
        _mengenFeld.Geaendert += v => { _menge = v; Aktualisieren(); };
        _mengenFeld.GetLineEdit().ThemeTypeVariation = "TischMengeFeld";
        _mengenFeld.GetLineEdit().Alignment = HorizontalAlignment.Center;
        reihe.AddChild(_mengenFeld);
        _mehr = Tisch.NurTastenfokus(Tisch.QuadratKnopf("+", ""));
        _mehr.Pressed += () => _mengenFeld.Value = Math.Min(9999, _menge + 1);
        reihe.AddChild(_mehr);
        _alles = Tisch.NurTastenfokus(Tisch.Knopf("alles"));
        _alles.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        _alles.Pressed += () =>
        {
            if (_simulation?.Wirtschaft is { } w && Gewaehlt(w) is { } k) _mengenFeld.Value = k.Karren.Ladung.GetValueOrDefault(_ware!);
        };
        reihe.AddChild(_alles);
        return reihe;
    }

    private HandelsKnopf HandelsKnopfBauen(Container eltern, string text, bool haupt, Action gedrueckt)
    {
        var knopf = Tisch.NurTastenfokus(Tisch.Knopf("", haupt));
        knopf.CustomMinimumSize = new Vector2(0, Mass("knopf"));
        knopf.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        knopf.Pressed += gedrueckt;
        eltern.AddChild(knopf);
        var spalte = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        spalte.AddThemeConstantOverride("separation", 0);
        spalte.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        knopf.AddChild(spalte);
        spalte.AddChild(new Label { Text = text, ThemeTypeVariation = "TischKnopfText", HorizontalAlignment = HorizontalAlignment.Center });
        var reihe = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore, Alignment = BoxContainer.AlignmentMode.Center };
        spalte.AddChild(reihe);
        var betrag = new Label { ThemeTypeVariation = "TischBetrag" };
        reihe.AddChild(betrag);
        var muenze = Tisch.Muenze();
        muenze.MouseFilter = MouseFilterEnum.Ignore;
        reihe.AddChild(muenze);
        return new HandelsKnopf(knopf, betrag, muenze);
    }

    /// <summary>Wertigkeitswort und Karrenbild passen auch in die enge Fassung, solange sie hoch genug ist (150 %: die Zeitleiste bleibt frei).</summary>
    private bool ZusatzPasst => !_eng || _hoehe >= Mass("zusatz_ab");

    /// <summary>Weite oder enge Fassung, und das große Bild, solange kein Karren dasteht.</summary>
    protected override void FassungSetzen(bool eng, bool schmal, float hoehe)
    {
        if (eng == _eng && schmal == _schmal && Mathf.IsEqualApprox(hoehe, _hoehe)) return;
        _eng = eng;
        _schmal = schmal;
        _hoehe = hoehe;
        _warnText.Visible = !schmal; // das Siegel trägt den Satz dann im Tooltip
        ListeFassung(eng);
        Aktualisieren();
    }

    private void AnordnungSetzen(bool mitKarren)
    {
        // Mit Karren steht das Bild neben dem Text, ohne ihn groß darüber
        _warenKopf.Vertical = !mitKarren && !_eng;
        // Eng: kleinerer Name, ohne Wertigkeitswort (Rahmen und Tooltip nennen sie) und ohne Trennlinie, damit die Ladung zu sehen bleibt
        _name.ThemeTypeVariation = _eng ? "TischDunkelNameKlein" : "TischDunkelName";
        _wort.Visible = ZusatzPasst;
        _trennlinie.Visible = !_eng;
        // Innenabstand zum Holzrahmen und Zeilenluft, eng beides kleiner
        _mulde.ThemeTypeVariation = _eng ? "TischMuldeHandelEng" : "TischMuldeHandel";
        _warenText.ThemeTypeVariation = _eng ? "TischWarenTextEng" : "TischWarenText";
        var knopfhoehe = Mass(_eng ? "knopf_eng" : "knopf");
        _verkaufen.Knopf.CustomMinimumSize = _kaufen.Knopf.CustomMinimumSize = new Vector2(0, knopfhoehe);
        var ohne = Mathf.Min(Mass("bild_ohne_karren"), _hoehe * (_eng ? 0.35f : 0.38f));
        _bild.Seite = !mitKarren ? ohne : Mass(_eng ? "bild_eng" : "bild_mit_karren");
    }

    private void HandelAktualisieren(Stadtwirtschaft w)
    {
        if (_ware is not { } ware || _spieler is null) return;
        var stand = w.Markt[ware];
        var stufe = Warenwertigkeit.Stufe(w.Daten, ware);
        if (_name.Text != ware)
        {
            _bild.Zeige(ware, stufe);
            _name.Text = ware;
            _wort.Text = Warenwertigkeit.Wort(stufe).ToLowerInvariant();
        }
        Setzen(_preis, Zahlenformat.Kommazahl(stand.Preis));
        _lage.Setzen(stand.Preis, stand.Grundpreis);
        Setzen(_lagerZahl, Zahlenformat.Ganz(ImLager(w, ware)));

        WegfahrtPruefen();
        var gewaehlt = Gewaehlt(w);
        var mit = gewaehlt is not null;
        _karrenPlakette.Visible = _mengenReihe.Visible = _knopfReihe.Visible = mit;
        AnordnungSetzen(mit);
        KarrenAktualisieren(w, gewaehlt);
        // Eine Meldung gilt für die Ware und den Karren, mit denen gehandelt wurde
        if (_meldung.Text != "" && _meldungFuer != (ware, gewaehlt?.Karren)) _meldung.Text = _meldung.TooltipText = "";
        _meldung.Visible = mit && (!_eng || _meldung.Text != ""); // eng hält eine leere Meldungszeile keinen Platz frei
        if (gewaehlt is null) return;

        var k = gewaehlt.Karren;
        var geladen = k.Ladung.GetValueOrDefault(ware);
        Setzen(_karrenZahl, Zahlenformat.Ganz(geladen));
        _weniger.Disabled = _menge <= 0;
        _alles.Disabled = geladen == 0;
        _alles.TooltipText = geladen == 0 ? $"Auf dem Karren liegt keine Ware „{ware}“." : "";

        var zu = MarktZu(w);
        var von = w.Daten.Handel?.MarktVon ?? 0;
        var geld = w.Daten.Allgemein.Waehrung;

        // Verkaufen: höchstens das Geladene; der Betrag ist der nach Steuer, die in die Kasse kommt
        var stueck = Marktrechnung.Verkaufsmenge(k, ware, _menge);
        var erloes = w.KarrenHandelBarerloes(k, ware, stueck);
        var satz = w.SteuersatzMarkt(_spieler);
        var verboten = stueck == 0 ? (geladen == 0 ? $"Auf dem Karren liegt keine Ware „{ware}“." : "Erst eine Menge eingeben.")
            : w.KarrenHandelnVerboten(_spieler, gewaehlt.Heimat, gewaehlt.Nr, Menge(ware, stueck), Leer);
        var hinweis = $"{Zahlenformat.Ganz(stueck)} Stück nach Steuer. Steuer {Zahlenformat.Knapp(satz * 100)} %: {Zahlenformat.Kommazahl(Marktrechnung.Steuer(erloes, satz))} {geld}." +
                      (k.ZielHafen && w.HandelsortFaktor(ware, true) > 1 ? $"\nAm Hafen: Ausfuhrware +{Zahlenformat.Ganz((w.HandelsortFaktor(ware, true) - 1) * 100)} %" : "");
        if (_fort is not null) verboten = Abgefahren;
        KnopfSetzen(_verkaufen, verboten, _fort is not null ? KarrenWaehlen : zu ? Marktrechnung.Warnung(true, von, false, stueck, 0, 0, 0) : null,
            stueck > 0 ? $"+ {Zahlenformat.Kommazahl(erloes)}" : "", hinweis);

        var kosten = w.KarrenKaufpreis(ware, _menge);
        var kaufVerboten = _menge == 0 ? "Erst eine Menge eingeben."
            : w.KarrenHandelnVerboten(_spieler, gewaehlt.Heimat, gewaehlt.Nr, Leer, Menge(ware, _menge));
        var warnung = kaufVerboten is null ? null
            : Marktrechnung.Warnung(zu, von, true, _menge, Marktrechnung.Platz(k, ware), kosten, _spieler.Vermoegen, Marktrechnung.Voll(k));
        if (kaufVerboten is not null) kaufVerboten = Marktrechnung.Platzgrund(warnung, k, ware) ?? kaufVerboten;
        if (_fort is not null) (kaufVerboten, warnung) = (Abgefahren, KarrenWaehlen);
        KnopfSetzen(_kaufen, kaufVerboten, warnung, _menge > 0 ? $"− {Zahlenformat.Kommazahl(kosten)}" : "", "");
    }

    private const string KarrenWaehlen = "Karren wählen"; // kurz auf dem gesperrten Knopf
    private const string Abgefahren = "Der gewählte Karren ist fort – erst einen Karren wählen.";

    private static void KnopfSetzen(HandelsKnopf k, string? verboten, string? warnung, string betrag, string hinweis)
    {
        k.Knopf.Disabled = verboten is not null;
        k.Knopf.TooltipText = verboten ?? hinweis;
        Setzen(k.Betrag, warnung ?? betrag);
        k.Betrag.ThemeTypeVariation = warnung is null ? "TischBetrag" : "TischBetragWarnung";
        k.Muenze.Visible = warnung is null ? betrag != "" : warnung.StartsWith("Es fehlen", StringComparison.Ordinal);
    }

    private int _partie; // zählt in Verbinden hoch

    private static readonly Dictionary<string, int> Leer = new();

    private static Dictionary<string, int> Menge(string ware, int stueck) => new() { [ware] = stueck };

    /// <summary>Kaufen und Verkaufen fragen erst nach (dieselbe Rückfrage wie im Karrenfenster); gesendet wird erst mit der Bestätigung.</summary>
    private void Handeln(bool kaufen)
    {
        // Gehandelt wird nur mit dem Karren, den die Tafel zeigt – nie stillschweigend mit einem anderen
        if (_fort is not null || _simulation?.Wirtschaft is not { } w || _ware is not { } ware || _gezeigt is not { } karren) return;
        if (KarrenAmMarkt(w).All(e => e.Karren != karren)) return;
        var stueck = kaufen ? _menge : Marktrechnung.Verkaufsmenge(karren, ware, _menge);
        if (stueck <= 0) return;
        _frage!.Handel(_simulation, _spieler!, karren, ware, kaufen, stueck, befehl =>
        {
            var partie = _partie;
            UiHilfe.Befehlen(_simulation, _spieler, befehl, this, e =>
            {
                if (partie != _partie) return; // Antwort aus der alten Partie
                var text = UiHilfe.MeldungText(e);
                _meldungFuer = (ware, karren);
                _meldung.Text = _meldung.TooltipText = text;
                Gemeldet?.Invoke(text);
                Aktualisieren();
            });
        });
    }
}
