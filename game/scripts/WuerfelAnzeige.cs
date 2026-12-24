using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Das Fenster „Um die Reihenfolge“ (Würfeln um die Startplätze), aus den Bausteinen des Marktfensters: Steinrand um dunkles Holz, in der Mitte der
/// Würfeltisch (<see cref="WuerfelTisch"/>), die Liste auf Pergament, „Weiter“ aus blauem Stahl. Erklärt wird im Hinweis am „?“. Nach dem eigenen Wurf
/// bleiben die Würfel kurz liegen, erst dann springt die Tafel um – die Liste steht neben dem Brett, nie darüber. Größe und Platz folgen dem Bild
/// (<see cref="Wuerfeltafel.Fassung"/>): Bei großer Oberfläche legt sich das Fenster über Zeitleiste und Lade, statt zu rollen. Maße im Fenster-Thema
/// (<c>WuerfelMasse</c>). Wann es offen ist, entscheidet <c>Hauptszene.Wuerfeln.cs</c>; es liest den Kern nur und wirft über <see cref="StartWerfen"/>.
/// </summary>
public partial class WuerfelAnzeige : PanelContainer
{
    private SteinRahmen _rahmen = null!;
    private Fensterrahmen _fenster = null!;
    private Control _kopf = null!;
    private Label _titel = null!, _zeile = null!;
    private HBoxContainer _leib = null!;
    private VBoxContainer _spalte = null!, _buehne = null!;
    private PergamentBlatt _blatt = null!;
    private GridContainer _liste = null!;
    private Button _weiter = null!;
    private WuerfelTisch? _tisch; // nur in Partien, die würfeln (die Bühne lädt Modelle und rechnet Würfe vor)
    private Simulation? _simulation;
    private Konto? _spieler;
    private string _plan = "";
    /// <summary>Sekunden, die der eigene Wurf noch liegen bleibt, bevor die Tafel umspringt.</summary>
    private double _liegen;
    private bool _ungueltig, _mitListe;

    /// <summary>„Weiter“ auf der Ergebnistafel: Jetzt wird gesetzt.</summary>
    public event Action? Weiter;

    /// <summary>Meldungen des Kerns zum Wurf (Protokoll).</summary>
    public event Action<string>? Gemeldet;

    /// <summary>Der Becher wirft von selbst (Klicktest <c>--wurfauto=1</c>).</summary>
    public bool Selbst { get; set; }

    /// <summary>Nur solche Bahnen (Klicktest <c>--wurfbahn=</c>).</summary>
    public Wurflage? NurLage { get; set; }

    /// <summary>Liegen die Würfel noch (dann drückt der Klicktest nicht „Weiter“)?</summary>
    public bool Liegen => _liegen > 0;

    /// <summary>Hat die Bühne genug Würfe vorgerechnet (auch ohne Bühne)?</summary>
    public bool Bereit => _tisch?.Buehne.Bereit ?? true;

    private static int Mass(string name) => FensterStil.Mass(name, "WuerfelMasse");

    public override void _Ready()
    {
        Theme = FensterStil.Thema;
        ThemeTypeVariation = "TischTafel";
        _rahmen = new SteinRahmen();
        AddChild(_rahmen);
        _spalte = new VBoxContainer();
        _rahmen.AddChild(_spalte);

        var kopf = new HBoxContainer { ThemeTypeVariation = "TischKopfReihe" };
        _kopf = kopf;
        _spalte.AddChild(kopf);
        _titel = new Label { ThemeTypeVariation = "TischTitel", SizeFlagsHorizontal = SizeFlags.ExpandFill };
        kopf.AddChild(_titel);
        var hilfe = Tisch.NurTastenfokus(Tisch.QuadratKnopf("?",
            "Becher halten, schütteln, loslassen (oder Leertaste).\nMeier (2 und 1) schlägt alles, dann die Pasche. Wer besser wirft, setzt zuerst."));
        kopf.AddChild(hilfe);
        Tooltips.Unter(hilfe, kopf);

        _leib = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        _leib.AddThemeConstantOverride("separation", Mass("abstand"));
        _spalte.AddChild(_leib);
        _buehne = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        _leib.AddChild(_buehne);
        _zeile = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center, ThemeTypeVariation = "TischDunkelWort", ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
        };
        _buehne.AddChild(_zeile);

        _blatt = new PergamentBlatt { SizeFlagsVertical = SizeFlags.ShrinkCenter, SizeFlagsHorizontal = SizeFlags.ExpandFill };
        _leib.AddChild(_blatt);
        _liste = new GridContainer { SizeFlagsHorizontal = SizeFlags.ShrinkCenter }; // mittig auf dem Blatt, nicht am linken Rand
        _blatt.AddChild(_liste);

        _weiter = Tisch.NurTastenfokus(Tisch.Knopf("Weiter", haupt: true));
        _weiter.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        _weiter.CustomMinimumSize = new Vector2(Mass("knopf_breite"), 0);
        _weiter.Pressed += () => Weiter?.Invoke();
        _spalte.AddChild(_weiter);

        Rollbereich.Einhuellen(this);
        _fenster = Fensterrahmen.Anmelden(this, "Wuerfel", schliessbar: false, eigenesKleid: true);
        _fenster.FuerEsc = false;
        _fenster.GriffOben = Mass("kopf") + Mass("abstand") + FensterStil.Mass("breite", "TischRahmen");
        Hide();
    }

    public void Verbinden(Simulation simulation, Konto spieler)
    {
        (_simulation, _spieler) = (simulation, spieler);
        _plan = "";
        _liegen = 0;
        _ungueltig = false;
        Hide();
        TischWegraeumen();
        if (simulation.Wirtschaft?.Startreihenfolge is { Phase: Startphase.Wuerfeln }) TischAnlegen();
    }

    private void TischAnlegen()
    {
        if (_tisch is not null) return;
        _tisch = new WuerfelTisch { Name = "Tisch", SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        _tisch.Augen = () => _liegen > 0 || _spieler is null ? null : _simulation?.Wirtschaft?.Startreihenfolge?.VorgemerkteAugen(_spieler);
        _tisch.Gewuerfelt += Werfen;
        _tisch.Ungueltig += () =>
        {
            _ungueltig = true;
            _plan = ""; // die Zeile unter dem Brett sagt es …
        };
        _tisch.Genommen += () => _ungueltig = false; // … bis zum nächsten Griff zum Becher
        _buehne.AddChild(_tisch);
        _buehne.MoveChild(_tisch, 0);
    }

    /// <summary>Nach dem Würfeln geht der Tisch ganz: Er gibt dabei den Handschuh frei, stellt den Physiktakt zurück und rechnet nichts mehr.</summary>
    private void TischWegraeumen()
    {
        if (_tisch is null) return;
        _tisch.Visible = false;
        _tisch.QueueFree();
        _tisch = null;
    }

    /// <summary>Hinter dem Ladebild: die ersten Würfe vorrechnen.</summary>
    public void Vorbereiten()
    {
        if (_tisch is null) return;
        _tisch.Buehne.Vorrat.NurLage = NurLage;
        _tisch.Buehne.Vorbereiten();
    }

    /// <summary>Jedes Bild, solange das Fenster offen sein soll. Neu gebaut wird nur die Liste und nur bei Änderungen (sonst gingen Klicks verloren).</summary>
    public void Aktualisieren(double delta)
    {
        if (_simulation?.Wirtschaft?.Startreihenfolge is not { } s || _spieler is null) return;
        if (_liegen > 0)
        {
            if (_tisch?.Buehne.Abgekuerzt == true) _liegen = Math.Min(_liegen, Mass("liegen_kurz_ms") / 1000.0); // Kamerafahrt abgekürzt: noch kurz ansehen
            _liegen -= delta;
            if (_tisch?.Buehne.FahrtLaeuft == true) _liegen = Math.Max(_liegen, 0.001); // erst wenn die Kamera zurück ist
        }
        var liegt = _liegen > 0;
        // Stechen auf derselben Bühne. In jedem Bild geprüft: Werfen mehrere Menschen, endet die Runde oft erst, wenn die eigenen Würfel längst liegen
        if (!liegt && _tisch?.Buehne is { Lage: Buehnenlage.Liegt, WurfGilt: true } && s.MussWerfen(_spieler)) _tisch.NaechsterWurf();
        var bild = GetViewportRect().Size;
        var eng = Wuerfeltafel.Eng(bild.X, bild.Y, Masse);
        var plan = $"{s.Phase}|{s.Runde}|{s.FertigeRunden}|{s.MussWerfen(_spieler)}|{_ungueltig}|{eng}";
        if (!liegt && plan != _plan) // während die Würfel liegen, bleibt alles stehen; nur die Größe folgt dem Bild
        {
            _plan = plan;
            if (s.Phase == Startphase.Wuerfeln) TischAnlegen();
            else TischWegraeumen();
            Aufbauen(s, eng);
        }
        Anpassen(bild, eng);
    }

    /// <summary>Größe des Bretts und Platz des Fensters nach dem Bild. Gemessen wird am gebauten Fenster: Wie breit die Liste ist, bestimmen Namen, Schrift und Runden.</summary>
    private void Anpassen(Vector2 bild, bool eng)
    {
        var leisten = Rollbereich.KopfHoehe + Rollbereich.LeistenHoehe + Rollbereich.EckeHoehe;
        if (_tisch is not null)
        {
            var rand = 2 * _rahmen.GetThemeConstant("margin_left");
            var drumherum = rand + _kopf.GetCombinedMinimumSize().Y + _spalte.GetThemeConstant("separation") + _buehne.GetCombinedMinimumSize().Y - _tisch.CustomMinimumSize.Y;
            var liste = _mitListe ? _blatt.GetCombinedMinimumSize().X + _leib.GetThemeConstant("separation") : 0;
            var fassung = Wuerfeltafel.Fassung(bild.X, bild.Y, leisten, rand, drumherum, liste, Masse);
            _blatt.Visible = fassung.ListeDaneben;
            var groesse = new Vector2(fassung.TischBreite, fassung.TischHoehe);
            if (_tisch.CustomMinimumSize != groesse)
            {
                _tisch.CustomMinimumSize = groesse;
                _zeile.CustomMinimumSize = new Vector2(groesse.X, 0);
            }
            // Der Fensterrahmen hängt die Tafel um, dabei hält der Wurfvorrat an: wieder anstoßen (läuft er schon, geschieht nichts)
            _tisch.Selbst = Selbst;
            if (!_tisch.Buehne.Bereit) Vorbereiten();
        }

        // Passt das Fenster nicht zwischen Zeitleiste und Lade, legt es sich darüber
        var rolle = GetNode<Rollbereich>("Rollbereich");
        var ueber = _rahmen.GetCombinedMinimumSize().Y > bild.Y - leisten;
        rolle.Abstand = (ueber || eng ? Mass("rand_eng") : Mass("rand")) / 2f;
        rolle.ObenFrei = ueber ? 0 : Rollbereich.KopfHoehe - rolle.Abstand;
        rolle.UntenFrei = ueber ? 0 : Rollbereich.LeistenHoehe - rolle.Abstand;
    }

    private static WuerfelMasse Masse => new(Mass("tisch_breite"), Mass("tisch_hoehe"), Mass("rand"), Mass("rand_eng"), Mass("eng_hoehe"), Mass("eng_breite"));

    /// <summary>Nur für den Klicktest (<c>--wurfauto=1</c>).</summary>
    public void SelbstWeiter() => Weiter?.Invoke();

    private void Werfen()
    {
        _ungueltig = false;
        _liegen = Mass("liegen_ms") / 1000.0;
        UiHilfe.Befehlen(_simulation, _spieler, new StartWerfen(), this, e => Gemeldet?.Invoke(UiHilfe.MeldungText(e)));
    }

    private void Aufbauen(Startreihenfolge s, bool eng)
    {
        var wuerfelt = s.Phase == Startphase.Wuerfeln;
        _titel.Text = wuerfelt ? "Um die Reihenfolge" : "Die Reihenfolge";
        _titel.ThemeTypeVariation = eng ? "TischDunkelText" : "TischTitel";
        _kopf.CustomMinimumSize = new Vector2(0, Mass(eng ? "kopf_eng" : "kopf"));
        _spalte.AddThemeConstantOverride("separation", Mass(eng ? "abstand_eng" : "abstand"));
        var rand = FensterStil.Mass("breite", "TischRahmen") + (eng ? 2 : FensterStil.Mass("abstand", "TischRahmen"));
        foreach (var seite in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" }) _rahmen.AddThemeConstantOverride(seite, rand);

        _buehne.Visible = wuerfelt;
        _weiter.Visible = !wuerfelt;
        if (wuerfelt)
        {
            var muss = s.MussWerfen(_spieler!);
            var stechen = s.Runde > 1
                ? "Stechen: " + string.Join(", ", s.Haeuser.Where(h => s.MussWerfen(h) || s.EigenerWurf(h, s.Runde) is not null).Select(h => h == _spieler ? "Ihr" : h.Inhaber))
                : null;
            _zeile.Text = _ungueltig ? "Der Wurf gilt nicht. Noch einmal." : !muss ? "Die anderen würfeln noch." : stechen ?? "Becher halten, schütteln, loslassen.";
            _zeile.ThemeTypeVariation = _ungueltig || (muss && stechen is not null) ? "TischBetragWarnung" : "TischDunkelWort";
        }

        _mitListe = !wuerfelt || s.FertigeRunden > 0; // beim Werfen erst im Stechen, und nur, wenn daneben Platz ist (Anpassen)
        _blatt.Visible = _mitListe;
        if (!_mitListe) return;
        var innen = Mass(eng ? "blatt_eng" : "blatt");
        foreach (var seite in new[] { "margin_top", "margin_bottom" }) _blatt.AddThemeConstantOverride(seite, innen);
        _blatt.SeitenAbstand(Mass(eng ? "blatt_seite_eng" : "blatt")); // knapp ist nur die Höhe; seitlich bleibt der Text neben den eingerollten Ecken
        ListeFuellen(s, eng);
    }

    private void ListeFuellen(Startreihenfolge s, bool eng)
    {
        UiHilfe.KinderEntfernen(_liste);
        var zusatz = eng ? "_eng" : "";
        var zeilen = Wuerfeltafel.Zeilen(s);
        var runden = s.FertigeRunden;
        var laeuft = s.Phase == Startphase.Wuerfeln; // die laufende Runde hat eine eigene Spalte, fremde Würfe bleiben verdeckt
        _liste.Columns = 2 + runden + (laeuft ? 1 : 0);
        _liste.AddThemeConstantOverride("h_separation", Mass("spalten_abstand" + zusatz));
        _liste.AddThemeConstantOverride("v_separation", Mass("zeilen_abstand" + zusatz));

        Feld("", "TischSpalte", eng);
        Feld("Haus", "TischSpalte", eng);
        for (var r = 1; r <= runden + (laeuft ? 1 : 0); r++) Feld(r == 1 ? "Wurf" : $"Stechen {r - 1}", "TischSpalte", eng);

        foreach (var zeile in zeilen)
        {
            var eigen = zeile.Haus == _spieler;
            Feld(zeile.Platz > 0 ? zeile.Platz + "." : "", "TischZahlLeise", eng);
            var haus = new HBoxContainer();
            _liste.AddChild(haus);
            var wappen = WappenBild.Neu(zeile.Haus.Wappen, Mass("wappen" + zusatz));
            haus.AddChild(wappen);
            Feld(eigen ? zeile.Haus.Inhaber + " (ihr)" : zeile.Haus.Inhaber, eigen ? "TischName" : "TischZahl", eng, haus);
            for (var r = 0; r < runden; r++) Zelle(zeile.Wuerfe[r], eng);
            if (!laeuft) continue;
            if (eigen && s.EigenerWurf(zeile.Haus, s.Runde) is { } wurf) Zelle(wurf.Augen, eng);
            else Feld(s.MussWerfen(zeile.Haus) || s.EigenerWurf(zeile.Haus, s.Runde) is not null ? "würfelt" : "", "TischZahlLeise", eng);
        }
    }

    private void Feld(string text, string typ, bool eng, Container? eltern = null)
    {
        var feld = new Label { Text = text, ThemeTypeVariation = typ, VerticalAlignment = VerticalAlignment.Center };
        if (eng) feld.AddThemeFontSizeOverride("font_size", Mass("schrift_eng"));
        (eltern ?? _liste).AddChild(feld);
    }

    /// <summary>Die beiden Würfel; ein Wort nur bei Meier und Pasch.</summary>
    private void Zelle(Augen? augen, bool eng)
    {
        var zelle = new HBoxContainer();
        _liste.AddChild(zelle);
        if (augen is not { } a) return;
        zelle.AddThemeConstantOverride("separation", Mass("wuerfel_abstand"));
        zelle.AddChild(new WuerfelAugenBild(a.Hoch, eng));
        zelle.AddChild(new WuerfelAugenBild(a.Tief, eng));
        if (a.IstMeier || a.IstPasch) Feld(Wuerfeltafel.Benennung(a), "TischName", eng, zelle);
    }
}
