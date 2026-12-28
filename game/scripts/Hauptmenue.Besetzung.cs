using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Glaube;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde;

/// <summary>
/// „Neue Partie“, zweiter Teil (Entscheidung 11.11.2026): der gewürfelte Vorschlag für den Spieler, seine drei Persönlichkeitszüge, die KI-Gegner
/// und der aufklappbare Bereich „Erweitert“ (jede KI einzeln, KI-Häuser mit Umland und die übrigen Einstellungen). Gewürfelt wird nur vom Kern
/// (<see cref="Partiebesetzung"/>); die Oberfläche zeigt und reicht weiter.
/// </summary>
public partial class Hauptmenue
{
    private HFlowContainer _zuegeReihe = null!;
    private Button _zuegeNeu = null!;
    private Control _zuegeZeile = null!;
    private Label _kiStaerkeHinweis = null!;
    private Button _erweitertKnopf = null!;
    private VBoxContainer _erweitert = null!;
    private VBoxContainer _kiListe = null!;
    private Label _kiListeKopf = null!;
    private readonly List<KiZeile> _kiZeilen = new();

    /// <summary>Welcher Wurf der Persönlichkeitszüge gerade gezeigt wird (0, 1, 2, … – „Neu würfeln“ zählt hoch).</summary>
    private int _zugWurf;

    private sealed class KiZeile
    {
        public required VBoxContainer Wurzel { get; init; }
        public required LineEdit Name { get; init; }
        public required OptionButton Wappen { get; init; }
        public required OptionButton Volk { get; init; }
        public required OptionButton Glaube { get; init; }
        public required OptionButton Beruf { get; init; }
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Öffnen und Vorschlag
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Richtet die Seite auf die gewählte Karte ein: höchstens so viele KI-Gegner, wie Häuser in die Bauzonen passen (minus der Spieler), die Liste für „Erweitert“, und
    /// einen frischen gewürfelten Vorschlag (neuer Zufallsstartwert, Züge ab Wurf 0).
    /// </summary>
    private void NeuePartieOeffnen()
    {
        _fehler.Text = "";
        _zugWurf = 0;
        _startwert.Value = GD.RandRange(0, 999_999);
        var hoechstens = Partiebesetzung.HoechstensKi(Stadtkarten.Startkarte, daten: DatenLesekopie()); // mit Daten: was in die Bauzonen passt (15.11.2026)
        _kiAnzahl.MaxValue = hoechstens;
        _kiAnzahl.Value = Math.Min(3, hoechstens);
        BerufFuellen(_beruf, false);
        KiZeilenBauen(hoechstens);
        _editor.NeuStart(); // der Vorschlag für Schritt 2 ist noch nicht gesehen: kein Hinweis „Volk geändert“
        VorschlagAnwenden();
    }

    /// <summary>Der gewürfelte Vorschlag des Kerns für Name, Wappen, Volk, Glaube und Beruf des Spielers – steht danach in den Feldern und ist frei änderbar.</summary>
    private void VorschlagAnwenden()
    {
        if (DatenLesekopie() is { } daten)
        {
            try
            {
                var b = Partiebesetzung.SpielerWuerfeln(daten, Stadtkarten.Startkarte, (int)_startwert.Value);
                _familie.Text = b.Familienname;
                _wappen = b.Wappen;
                for (var i = 0; i < _vorlagenKnoepfe.Count; i++)
                    _vorlagenKnoepfe[i].SetPressedNoSignal(Wappen.Vorlagen[i] == _wappen);
                WappenZeigen();
                _volk.Select(Math.Max(0, _volk.GetItemIndex((int)b.Volk)));
                GlaubeFuellen(b.Glaube);
                BerufWaehlen(_beruf, b.Beruf);
            }
            catch (ArgumentException fehler)
            {
                GD.PushWarning($"[neue partie] Kein Vorschlag: {fehler.Message}");
            }
        }
        VolkHinweisZeigen();
        PaletteFuellen();
        AussehenZeigen();
        ZuegeZeigen();
    }

    private static Wirtschaftsdaten? DatenLesekopie() => Datenvorrat.Lesekopie();

    /// <summary>Halbsatz zur „Härte der Zeit“: so viele Winter sind streng (aus <c>jahreszeiten.strengerWinter</c>; leer, wenn die Daten ihn nicht kennen).</summary>
    private static string StrengeWinterHinweis(HaerteDerZeit h) =>
        DatenLesekopie()?.Jahreszeiten?.StrengerWinter is { } s && s.Von(h).Chance > 0
            ? $" Strenge Winter: {Zahlenformat.Ganz(s.Von(h).Chance * 100)} % der Winter." : "";

    /// <summary>Glaubensnamen wie in der Oberfläche überall (klein geschrieben).</summary>
    private static string GlaubeName(Konfession k) => k switch
    {
        Konfession.Katholisch => "katholisch",
        Konfession.Evangelisch => "evangelisch",
        Konfession.Naturglaube => "Naturglaube",
        Konfession.Altahtnisch => "altahtnisch",
        Konfession.Neuahtnisch => "neuahtnisch",
        _ => k.ToString(),
    };

    /// <summary>Ob und warum ein Volk mit diesem Glauben nicht beginnen kann (Kern, <see cref="GlaubeDaten.StartglaubeVerboten"/>); null = erlaubt.</summary>
    private static string? StartglaubeGrund(Volk volk, Konfession g) =>
        DatenLesekopie()?.Glaube is { } gd ? gd.StartglaubeVerboten(volk, g) : Startaufstellung.Startglauben(volk).Contains(g) ? null : "Dieses Bekenntnis nimmt das Volk nicht auf.";

    /// <summary>
    /// Die Glauben des gewählten Volkes: Orks und Oger den Naturglauben, alle anderen die vier Bekenntnisse, wobei nicht erlaubte (z. B. altahtnisch bei Menschen)
    /// ausgegraut sind und den Grund im Tooltip nennen. Die bisherige (oder die übergebene) Wahl bleibt, wenn sie dazu passt.
    /// </summary>
    private void GlaubeFuellen(Konfession? wahl = null)
    {
        var bisher = wahl is { } w ? (int)w : _glaube.ItemCount > 0 ? _glaube.GetSelectedId() : -1;
        var volk = (Volk)_volk.GetSelectedId();
        _glaube.Clear();
        var liste = volk is Volk.Ork or Volk.Oger ? Startaufstellung.Startglauben(volk) : KonfessionTexte.Kirchliche;
        foreach (var g in liste)
        {
            _glaube.AddItem(GlaubeName(g), (int)g);
            if (StartglaubeGrund(volk, g) is { } grund)
            {
                _glaube.SetItemDisabled(_glaube.ItemCount - 1, true);
                _glaube.SetItemTooltip(_glaube.ItemCount - 1, grund);
            }
        }
        var index = _glaube.GetItemIndex(bisher);
        if (index < 0 || _glaube.IsItemDisabled(index)) index = Enumerable.Range(0, _glaube.ItemCount).FirstOrDefault(i => !_glaube.IsItemDisabled(i));
        _glaube.Select(index);
    }

    /// <summary>
    /// Im Glaubensfeld einer KI-Zeile sind die Bekenntnisse ausgegraut, mit denen das gewählte Volk nicht beginnen kann (Tooltip: der Grund);
    /// war so eines gewählt, springt das Feld auf „zufällig“. Bei „Volk: zufällig“ ist alles frei – der Kern würfelt dann ein passendes Volk.
    /// </summary>
    private static void KiGlaubeSperren(KiZeile z)
    {
        var volk = Gewaehlt(z.Volk) is { } v ? (Volk?)(Volk)v : null;
        for (var i = 0; i < z.Glaube.ItemCount; i++)
        {
            if (z.Glaube.GetItemId(i) == Zufaellig) continue;
            var grund = volk is { } vk ? StartglaubeGrund(vk, (Konfession)z.Glaube.GetItemId(i)) : null;
            z.Glaube.SetItemDisabled(i, grund is not null);
            z.Glaube.SetItemTooltip(i, grund ?? "");
        }
        if (z.Glaube.Selected >= 0 && z.Glaube.IsItemDisabled(z.Glaube.Selected)) z.Glaube.Select(0);
    }

    /// <summary>Alle Berufe, mit denen ein Haus beginnen kann, aus den Daten (<see cref="Startaufstellung.FreieBerufe"/>), mit der Werkstatt in Klammern; „zufällig“ davor für die KI.</summary>
    private static void BerufFuellen(OptionButton wahl, bool mitZufall)
    {
        var bisher = GewaehlterBeruf(wahl);
        wahl.Clear();
        if (mitZufall)
        {
            wahl.AddItem("zufällig");
            wahl.SetItemMetadata(0, "");
        }
        if (DatenLesekopie() is { } daten)
            foreach (var b in Startaufstellung.FreieBerufe(daten, Array.Empty<string>()))
            {
                wahl.AddItem($"{b} ({daten.Art(daten.Berufe[b].Werkstatt).Name})");
                wahl.SetItemMetadata(wahl.ItemCount - 1, b);
            }
        BerufWaehlen(wahl, bisher);
    }

    private static string? GewaehlterBeruf(OptionButton wahl)
    {
        if (wahl.ItemCount == 0 || wahl.Selected < 0) return null;
        var name = wahl.GetItemMetadata(wahl.Selected).AsString();
        return name == "" ? null : name;
    }

    private static void BerufWaehlen(OptionButton wahl, string? beruf)
    {
        for (var i = 0; i < wahl.ItemCount; i++)
            if (wahl.GetItemMetadata(i).AsString() == (beruf ?? ""))
            {
                wahl.Select(i);
                return;
            }
        if (wahl.ItemCount > 0) wahl.Select(0);
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Persönlichkeitszüge
    // ═════════════════════════════════════════════════════════════════════════

    /// <summary>Zeigt die drei Persönlichkeitszüge des Oberhaupts (Kern: Startwert, Volk und Wurf bestimmen sie); ohne Charakterzüge in den Daten verschwindet die Zeile.</summary>
    private void ZuegeZeigen()
    {
        UiHilfe.KinderEntfernen(_zuegeReihe);
        var zuege = DatenLesekopie() is { } daten
            ? Partiebesetzung.SpielerZuege(daten, (int)_startwert.Value, (Volk)_volk.GetSelectedId(), _zugWurf)
            : Array.Empty<Charakterzug>();
        ZeileZeigen(_zuegeZeile, zuege.Count > 0);
        foreach (var z in zuege)
        {
            var tipp = $"{z.Name} ({z.Artname})";
            if (z.Beschreibung != "") tipp += "\n" + z.Beschreibung;
            if (z.Wirkungstext != "") tipp += "\nWirkung: " + z.Wirkungstext;
            if (z.Meinungstext != "") tipp += "\nMeinung: " + z.Meinungstext;
            _zuegeReihe.AddChild(new CharakterAnzeige.ZugIcon(z, tipp));
        }
    }

    /// <summary>„Neu würfeln“: der Kern zählt den Wurf hoch (<see cref="ZuegeNeuWuerfeln"/>), die Oberfläche zeigt die neuen Züge.</summary>
    private void ZuegeWuerfelnKlick()
    {
        var neu = Partiebesetzung.Ausfuehren(new NeuePartie(ZugWurf: _zugWurf), new ZuegeNeuWuerfeln());
        _zugWurf = neu.ZugWurf ?? 0;
        ZuegeZeigen();
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  KI-Gegner
    // ═════════════════════════════════════════════════════════════════════════

    private void KiStaerkeHinweisZeigen() =>
        _kiStaerkeHinweis.Text = (KiStaerke)_kiStaerke.GetSelectedId() switch
        {
            KiStaerke.Leicht => "Weniger Gulden, vorsichtiger. Starten irgendwo, sichern ihr Lager selten.",
            KiStaerke.Schwer => "Mehr Gulden, schneller. Starten oft nah am Markt, sichern ihr Lager meistens.",
            _ => "Starten etwas öfter nah am Markt, sichern ihr Lager manchmal.",
        };

    /// <summary>Eine Zeile je möglichem KI-Haus für „Erweitert“; gezeigt werden so viele, wie KI-Gegner gewählt sind.</summary>
    private void KiZeilenBauen(int anzahl)
    {
        UiHilfe.KinderEntfernen(_kiListe);
        _kiZeilen.Clear();
        for (var i = 0; i < anzahl; i++)
        {
            var wurzel = new VBoxContainer();
            wurzel.AddThemeConstantOverride("separation", 4);
            Text(wurzel, $"Rivale {i + 1}", 14, Gold);

            var oben = new HBoxContainer();
            oben.AddThemeConstantOverride("separation", 6);
            oben.AddChild(new Label { Text = "Haus" });
            var name = new LineEdit { PlaceholderText = "zufällig", CustomMinimumSize = new Vector2(150, 0) };
            oben.AddChild(name);
            oben.AddChild(new Label { Text = "Wappen" });
            // FitToLongestItem aus: sonst bestimmt die längste Wappenbeschreibung die Mindestbreite (trotz ClipText) und „Erweitert“ machte die Tafel breiter.
            var wappen = new OptionButton { FocusMode = Control.FocusModeEnum.None, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, ClipText = true, FitToLongestItem = false, CustomMinimumSize = new Vector2(120, 0) };
            wappen.AddItem("zufällig", Zufaellig);
            for (var w = 0; w < Wappen.Vorlagen.Count; w++)
                wappen.AddItem(Wappen.Vorlagen[w].Beschreibung(), w);
            wappen.ItemSelected += _ => KiWappenSperren();
            oben.AddChild(wappen);
            wurzel.AddChild(oben);

            var unten = new HBoxContainer();
            unten.AddThemeConstantOverride("separation", 6);
            var volk = new OptionButton { FocusMode = Control.FocusModeEnum.None, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, ClipText = true, CustomMinimumSize = new Vector2(120, 0) };
            volk.AddItem("Volk: zufällig", Zufaellig);
            foreach (var v in Startaufstellung.KiVoelker) volk.AddItem(v.Mehrzahl(), (int)v);
            var glaube = new OptionButton { FocusMode = Control.FocusModeEnum.None, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, ClipText = true, CustomMinimumSize = new Vector2(120, 0) };
            glaube.AddItem("Glaube: zufällig", Zufaellig);
            foreach (var g in KonfessionTexte.Kirchliche) glaube.AddItem(GlaubeName(g), (int)g);
            var beruf = new OptionButton { FocusMode = Control.FocusModeEnum.None, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, ClipText = true, CustomMinimumSize = new Vector2(120, 0) };
            BerufFuellen(beruf, true);
            unten.AddChild(volk);
            unten.AddChild(glaube);
            unten.AddChild(beruf);
            wurzel.AddChild(unten);

            _kiListe.AddChild(wurzel);
            var zeile = new KiZeile { Wurzel = wurzel, Name = name, Wappen = wappen, Volk = volk, Glaube = glaube, Beruf = beruf };
            volk.ItemSelected += _ => KiGlaubeSperren(zeile);
            _kiZeilen.Add(zeile);
        }
        KiZeilenZeigen();
    }

    /// <summary>
    /// Kennung des Eintrags „zufällig“ in den Feldern einer KI-Zeile. Nicht -1: Godot vergibt bei <c>AddItem(text, -1)</c> den Index als Kennung,
    /// „zufällig“ hatte so die 0 und galt als erste Vorlage (Wappen), Mensch (Volk) bzw. katholisch (Glaube) – alle KI-Häuser trugen dasselbe Wappen.
    /// </summary>
    private const int Zufaellig = 1_000_000;

    /// <summary>Die gewählte Kennung eines Feldes der KI-Zeile, null bei „zufällig“ (oder ohne Wahl).</summary>
    private static int? Gewaehlt(OptionButton feld) => feld.Selected < 0 || feld.GetSelectedId() == Zufaellig ? null : feld.GetSelectedId();

    /// <summary>Das gewählte Wappen je KI-Zeile (null = zufällig); nur die gezeigten Zeilen.</summary>
    private List<Wappen?> KiWappenWahl() =>
        _kiZeilen.Take((int)_kiAnzahl.Value).Select(z => Gewaehlt(z.Wappen) is { } w ? Wappen.Vorlagen[w] : null).ToList();

    /// <summary>Welche Wappen für die Zeile (-1 = Spieler) schon vergeben sind (Kern, nur lesend).</summary>
    private IReadOnlyList<(Wappen Wappen, string Haus)> VergebeneWappenLesen(int zeile) =>
        Partiebesetzung.VergebeneWappen(Stadtkarten.Startkarte?.Startbelegung ?? Startbelegung.Ersatz, (int)_kiAnzahl.Value, _wappen,
            Partieaufbau.Hausname(_familie.Text), KiWappenWahl(), zeile);

    /// <summary>
    /// Im Wappenfeld jeder KI-Zeile sind die Vorlagen ausgegraut, die schon ein Haus der Karte, ein anderes Haus der Partie oder der Spieler trägt (Tooltip
    /// „Schon vergeben an …“). Wird bei jeder Wahl, jeder Änderung der KI-Zahl und jedem Wappen des Spielers neu gesetzt.
    /// </summary>
    private void KiWappenSperren()
    {
        if (_kiZeilen.Count == 0 || _kiAnzahl is null) return;
        for (var i = 0; i < _kiZeilen.Count && i < (int)_kiAnzahl.Value; i++)
        {
            var vergeben = VergebeneWappenLesen(i);
            var feld = _kiZeilen[i].Wappen;
            for (var w = 0; w < Wappen.Vorlagen.Count; w++)
            {
                var index = feld.GetItemIndex(w);
                var haus = vergeben.FirstOrDefault(x => x.Wappen == Wappen.Vorlagen[w]);
                feld.SetItemDisabled(index, haus.Haus is not null);
                feld.SetItemTooltip(index, haus.Haus is not null ? $"Schon vergeben an {haus.Haus}" : "");
            }
        }
    }

    /// <summary>Nur so viele Zeilen zeigen, wie KI-Gegner gewählt sind.</summary>
    private void KiZeilenZeigen()
    {
        var n = (int)_kiAnzahl.Value;
        for (var i = 0; i < _kiZeilen.Count; i++) _kiZeilen[i].Wurzel.Visible = i < n;
        _kiListeKopf.Visible = n > 0;
        KiWappenSperren();
    }

    /// <summary>Die einzeln festgelegten KI-Häuser (je Feld null = gewürfelt); null, wenn nichts festgelegt ist.</summary>
    private IReadOnlyList<Hausvorgabe?>? KiVorgabenLesen()
    {
        var liste = new List<Hausvorgabe?>();
        for (var i = 0; i < (int)_kiAnzahl.Value && i < _kiZeilen.Count; i++)
        {
            var z = _kiZeilen[i];
            var name = z.Name.Text.Trim();
            var v = new Hausvorgabe(
                Name: name == "" ? null : name,
                Wappen: Gewaehlt(z.Wappen) is { } w ? Wappen.Vorlagen[w] : null,
                Volk: Gewaehlt(z.Volk) is { } vk ? (Volk)vk : null,
                Glaube: Gewaehlt(z.Glaube) is { } g ? (Konfession)g : null,
                Beruf: GewaehlterBeruf(z.Beruf));
            liste.Add(v == new Hausvorgabe(null, null, null, null, null) ? null : v);
        }
        return liste.All(v => v is null) ? null : liste;
    }

    /// <summary>
    /// Vorab-Prüfung der Besetzung, damit der Fehler hier steht und nicht erst beim Aufbau der Stadt: Namen, Wappen und Berufe dürfen nicht doppelt
    /// vorkommen (der Spieler zählt mit), und was der Spieler festlegt, muss der Kern würfeln können (Glaube zum Volk, Beruf frei).
    /// </summary>
    private string? BesetzungProblem(int startwert, IReadOnlyList<Hausvorgabe?>? vorgaben)
    {
        var fehler = new List<string>();
        var kis = (vorgaben ?? Array.Empty<Hausvorgabe?>()).OfType<Hausvorgabe>().ToList();
        var namen = kis.Select(v => v.Name).OfType<string>().Select(Partieaufbau.Hausname).Prepend(Partieaufbau.Hausname(_familie.Text)).ToList();
        if (namen.GroupBy(n => n).FirstOrDefault(g => g.Count() > 1) is { } doppelt)
            fehler.Add($"„{doppelt.Key}“ heißen zwei Häuser.");
        var wappen = kis.Select(v => v.Wappen).OfType<Wappen>().Prepend(_wappen).ToList();
        if (wappen.Count != wappen.Distinct().Count())
            fehler.Add("Zwei Häuser führen dasselbe Wappen."); // nur selbst gewählte; Häuser der Karte weichen dem Spieler aus (Kern)
        var berufe = kis.Select(v => v.Beruf).OfType<string>().Prepend(GewaehlterBeruf(_beruf) ?? "").ToList();
        if (berufe.GroupBy(b => b).FirstOrDefault(g => g.Count() > 1) is { } doppelterBeruf)
            fehler.Add($"Den Beruf „{doppelterBeruf.Key}“ hat nur ein Haus – jeder Beruf kommt einmal vor.");
        if (fehler.Count == 0 && DatenLesekopie() is { } daten)
        {
            try
            {
                Partiebesetzung.SpielerWuerfeln(daten, Stadtkarten.Startkarte, startwert,
                    new Hausvorgabe(Partieaufbau.Hausname(_familie.Text), _wappen, (Volk)_volk.GetSelectedId(), (Konfession)_glaube.GetSelectedId(), GewaehlterBeruf(_beruf)), vorgaben);
            }
            catch (ArgumentException e)
            {
                fehler.Add(e.Message);
            }
        }
        return fehler.Count == 0 ? null : string.Join("\n", fehler);
    }

    // ═════════════════════════════════════════════════════════════════════════
    //  Erweitert
    // ═════════════════════════════════════════════════════════════════════════

    private void ErweitertUmschalten()
    {
        _erweitert.Visible = !_erweitert.Visible;
        _erweitertKnopf.Text = _erweitert.Visible ? "Erweitert verbergen" : "Erweitert anzeigen";
    }

    /// <summary>
    /// Der aufklappbare Bereich: jede KI einzeln (Name, Wappen, Volk, Glaube, Beruf; leer = zufällig), „KI-Häuser mit Umland“ (die bisherige
    /// Schwierigkeit) und die übrigen Einstellungen der Partie – Siegbedingung, Dauer, Statut, Startvermögen, Aktionspunkte, Zufallsstartwert.
    /// </summary>
    private VBoxContainer ErweitertBauen()
    {
        var wurzel = new VBoxContainer();
        wurzel.AddThemeConstantOverride("separation", 10);
        wurzel.AddChild(new HSeparator());

        _kiListeKopf = Text(wurzel, "Rivalen einzeln festlegen", 14, Gold).MitTipp("Leer oder „zufällig“ lässt würfeln.");
        _kiListe = new VBoxContainer();
        _kiListe.AddThemeConstantOverride("separation", 8);
        wurzel.AddChild(_kiListe);
        wurzel.AddChild(new HSeparator());

        var raster = new GridContainer { Columns = 2 };
        raster.AddThemeConstantOverride("h_separation", 16);
        raster.AddThemeConstantOverride("v_separation", 8);
        wurzel.AddChild(raster);

        _schwierigkeit = new OptionButton { FocusMode = Control.FocusModeEnum.None };
        _schwierigkeit.AddItem("Nein", (int)Schwierigkeit.Normal);
        _schwierigkeit.AddItem("Ja", (int)Schwierigkeit.Schwer);
        _schwierigkeit.ItemSelected += _ => SchwierigkeitHinweisZeigen();
        Zeile(raster, "Rivalen mit Umland", _schwierigkeit);
        _schwierigkeitHinweis = new Label { CustomMinimumSize = new Vector2(330, 0), AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _schwierigkeitHinweis.AddThemeFontSizeOverride("font_size", 12);
        _schwierigkeitHinweis.AddThemeColorOverride("font_color", new Color(0.72f, 0.72f, 0.72f));
        Zeile(raster, "", _schwierigkeitHinweis);
        SchwierigkeitHinweisZeigen();

        _rivale = new OptionButton { FocusMode = Control.FocusModeEnum.None };
        _rivale.AddItem("Vorsichtig (leichter)", (int)KiCharakter.Vorsichtig);
        _rivale.AddItem("Ausgewogen", (int)KiCharakter.Ausgewogen);
        _rivale.AddItem("Wagemutig (schwerer)", (int)KiCharakter.Wagemutig);
        _rivale.Select(1);
        Zeile(raster, "Die Rivalen spielen", _rivale);

        _sieg = new OptionButton { FocusMode = Control.FocusModeEnum.None };
        foreach (var (text, wert) in new[] { ("Partie endet in einem Jahr", Siegbedingung.Endjahr), ("Zielvermögen erreichen", Siegbedingung.Zielvermoegen),
                                             ("Letzte Dynastie gewinnt", Siegbedingung.LetzteDynastie), ("Endlos spielen", Siegbedingung.Endlos) })
            _sieg.AddItem(text, (int)wert);
        _sieg.ItemSelected += _ => SiegFelderZeigen();
        Zeile(raster, "Siegbedingung", _sieg);

        _endjahr = Zahl(Spielzeit.StartJahr + 1, 2000, 1, 1600);
        _endjahrZeile = Zeile(raster, "Endjahr", _endjahr);
        _zielvermoegen = Zahl(10_000, 10_000_000, 10_000, 200_000, " Gulden");
        _zielZeile = Zeile(raster, "Zielvermögen", _zielvermoegen);

        _haerte = new OptionButton { FocusMode = Control.FocusModeEnum.None };
        foreach (var h in Partieeinstellungen.HaertenZurWahl)
        {
            _haerte.AddItem(Partieeinstellungen.HaerteText(h), (int)h);
            _haerte.SetItemTooltip(_haerte.ItemCount - 1, h switch
            {
                HaerteDerZeit.Mild => "Missernten sind selten und schwach.",
                HaerteDerZeit.Hart => "Missernten sind häufiger und stärker.",
                _ => "Häufigkeit und Stärke nach der Überlieferung.",
            } + StrengeWinterHinweis(h));
        }
        _haerte.Select(_haerte.GetItemIndex((int)Partieeinstellungen.Standard.HaerteDerZeit));
        _haerte.TooltipText = "Wie oft und wie stark gute und schlechte Ernten und strenge Winter kommen. Der Preis der Getreidewaren folgt der Ernte; eine Ansage vorab gibt es nicht.";
        Zeile(raster, "Härte der Zeit", _haerte);

        _dauer = Zahl(1, 120, 1, 15, " Min.");
        Zeile(raster, "Dauer eines Spieljahres", _dauer);

        _statut = new OptionButton { FocusMode = Control.FocusModeEnum.None };
        foreach (var statut in Enum.GetValues<Fronstatut>())
            _statut.AddItem($"{statut.Kuerzel()} – {statut.Name()}", (int)statut);
        _statut.Select(_statut.GetItemIndex((int)Fronstatut.Bestienfron));
        Zeile(raster, "Fron- und Sklavenstatut", _statut);

        _startvermoegen = Zahl(1000, 50_000, 500, 4000, " Gulden");
        Zeile(raster, "Startvermögen", _startvermoegen);

        _aktionspunkte = Zahl(Partieeinstellungen.MinAktionspunkte, Partieeinstellungen.MaxAktionspunkte, 1, Partieeinstellungen.Standard.AktionspunkteProRunde, " AP");
        Zeile(raster, "Aktionspunkte je Jahr", _aktionspunkte);

        var startwertZeile = new HBoxContainer();
        _startwert = Zahl(0, 999_999, 1, 1400);
        _startwert.ValueChanged += _ => ZuegeZeigen(); // die Züge hängen am Startwert
        startwertZeile.AddChild(_startwert);
        var wuerfeln = new Button { Text = "Würfeln", FocusMode = Control.FocusModeEnum.None };
        wuerfeln.Pressed += () => _startwert.Value = GD.RandRange(0, 999_999);
        startwertZeile.AddChild(wuerfeln);
        Zeile(raster, "Zufallsstartwert", startwertZeile);

        Text(wurzel, "Gleicher Startwert, gleiche Partie.", 12,
            new Color(0.65f, 0.65f, 0.65f), umbruchBreite: 600).MitTipp("Gleicher Startwert und gleiche Entscheidungen ergeben dieselbe Partie. Der Vorschlag oben und die Persönlichkeitszüge hängen am Startwert.");
        SiegFelderZeigen();
        return wurzel;
    }
}
