using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Das Würfeln um die Startplätze als eigene Ansicht (Nutzer 25.12.2026): Der Würfeltisch (<see cref="WuerfelTisch"/>) füllt das ganze Bild und deckt Stadt und Leisten
/// ab, das Brett liegt genau in der Mitte. Auf dem Tisch stehen nur ein Titel, eine Zeile und das „?“; wer gegen wen sticht, sagt die Zeile. Steht die Reihenfolge fest,
/// liegt darüber das Fenster „Die Reihenfolge“ aus den Bausteinen des Marktfensters: alle Häuser mit ihren Würfen und „Weiter“. Passt es nicht ins Bild (große
/// Oberfläche), wird es als Ganzes kleiner, nichts rollt. Maße und Schrift im Fenster-Thema (<c>WuerfelMasse</c>, <c>WuerfelTitel</c>, <c>WuerfelZeile</c>). Wann die
/// Ansicht offen ist, entscheidet <c>Hauptszene.Wuerfeln.cs</c>; sie liest den Kern nur und wirft über <see cref="StartWerfen"/>.
///
/// Am Anfang liegt der Tisch im Dunkeln, dann geht die Kerze an (WU-24). Unter dem Brett liegt der Plan der Stadt (<see cref="PlanZeichnen"/>); nach „Weiter“ fährt die
/// Kamera auf ihn zu, und das Bild wird schwarz (<see cref="ZumPlan"/>, <see cref="Schwaerzen"/>, WU-25).
/// </summary>
public partial class WuerfelAnzeige : Control
{
    private Label _titel = null!, _zeile = null!;
    private Button _hilfe = null!;
    private SteinRahmen _ergebnis = null!;
    private GridContainer _liste = null!;
    private WuerfelTisch? _tisch; // nur solange die Ansicht gebraucht wird (die Bühne lädt Modelle und rechnet Würfe vor)
    private Simulation? _simulation;
    private Konto? _spieler;
    private string _plan = "";
    /// <summary>Sekunden, die der eigene Wurf noch liegen bleibt, bevor es weitergeht.</summary>
    private double _liegen;
    private bool _ungueltig;
    private bool _mausNeu;
    private ColorRect _schwarz = null!;
    private StadtplanBild? _stadtplan;

    /// <summary>„Weiter“ im Fenster „Die Reihenfolge“: Jetzt wird gesetzt.</summary>
    public event Action? Weiter;

    /// <summary>Meldungen des Kerns zum Wurf (Protokoll).</summary>
    public event Action<string>? Gemeldet;

    /// <summary>Der Becher wirft von selbst (Klicktest <c>--wurfauto=1</c>).</summary>
    public bool Selbst { get; set; }

    /// <summary>Nur solche Bahnen (Klicktest <c>--wurfbahn=</c>).</summary>
    public Wurflage? NurLage { get; set; }

    /// <summary>Über dem Tisch steht ein Menü: Der Becher bleibt stehen.</summary>
    public bool Gesperrt { get; set; }

    /// <summary>Liegen die Würfel noch (dann drückt der Klicktest nicht „Weiter“)?</summary>
    public bool Liegen => _liegen > 0;

    /// <summary>Brennt die Kerze schon, wenn der Tisch zum ersten Mal zu sehen ist (geladener Spielstand)? Sonst geht sie erst nach dem Laden an.</summary>
    public bool KerzeBrennt { get; set; }

    /// <summary>Hat die Bühne genug Würfe vorgerechnet (auch ohne Bühne), und liegt der Stadtplan gezeichnet da?</summary>
    public bool Bereit => (_tisch?.Buehne.Bereit ?? true) && PlanFertig;

    /// <summary>Ist der Stadtplan gezeichnet (oder keiner bestellt)?</summary>
    public bool PlanFertig => _stadtplan?.Fertig ?? true;

    private static int Mass(string name) => FensterStil.Mass(name, "WuerfelMasse");

    public override void _Ready()
    {
        Theme = FensterStil.Thema;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop; // die Stadt darunter bekommt keine Klicks
        _titel = new Label { Text = "Um die Reihenfolge", ThemeTypeVariation = "WuerfelTitel", HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_titel);
        _zeile = new Label { HorizontalAlignment = HorizontalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        AddChild(_zeile);
        _hilfe = Tisch.NurTastenfokus(Tisch.QuadratKnopf("?",
            "Becher halten, schütteln, loslassen (oder Leertaste).\nMeier (2 und 1) schlägt alles, dann die Pasche. Wer besser wirft, setzt zuerst."));
        AddChild(_hilfe);
        ErgebnisBauen();
        _schwarz = new ColorRect { Color = Colors.Black, Visible = false, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_schwarz); // zuletzt: deckt alles hier ab, Fenster und Spielmenü liegen darüber
        _schwarz.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Hide();
    }

    private void ErgebnisBauen()
    {
        _ergebnis = new SteinRahmen { Visible = false };
        AddChild(_ergebnis);
        var spalte = new VBoxContainer();
        spalte.AddThemeConstantOverride("separation", Mass("abstand"));
        _ergebnis.AddChild(spalte);
        spalte.AddChild(new Label { Text = "Die Reihenfolge", ThemeTypeVariation = "TischTitel" });
        var blatt = new PergamentBlatt();
        blatt.SeitenAbstand(Mass("blatt"));
        foreach (var seite in new[] { "margin_top", "margin_bottom" }) blatt.AddThemeConstantOverride(seite, Mass("blatt"));
        spalte.AddChild(blatt);
        _liste = new GridContainer { SizeFlagsHorizontal = SizeFlags.ShrinkCenter };
        _liste.AddThemeConstantOverride("h_separation", Mass("spalten_abstand"));
        _liste.AddThemeConstantOverride("v_separation", Mass("zeilen_abstand"));
        blatt.AddChild(_liste);
        var weiter = Tisch.NurTastenfokus(Tisch.Knopf("Weiter", haupt: true));
        weiter.SizeFlagsHorizontal = SizeFlags.ShrinkCenter;
        weiter.CustomMinimumSize = new Vector2(Mass("knopf_breite"), 0);
        weiter.Pressed += WeiterGehen;
        spalte.AddChild(weiter);
    }

    public void Verbinden(Simulation simulation, Konto spieler)
    {
        (_simulation, _spieler) = (simulation, spieler);
        _plan = "";
        _liegen = 0;
        _ungueltig = _mausNeu = KerzeBrennt = false;
        Schliessen();
    }

    /// <summary>Zeichnet den Plan der Stadt im Hintergrund; er liegt unter dem Brett, sobald er fertig ist.</summary>
    public void PlanZeichnen(Stadtkarte karte)
    {
        try { _stadtplan = new StadtplanBild(karte); }
        catch (Exception fehler) { GD.PushWarning($"Stadtplan: {fehler.Message}"); } // eine eigene Karte, mit der er nicht zurechtkommt: Das Blatt bleibt leer, gespielt wird trotzdem
    }

    /// <summary>
    /// Nach „Weiter“: Die Hand schiebt das Brett weg, die Kamera fährt auf den Stadtplan, dorthin, wo gleich die Stadt zu sehen ist (<paramref name="x"/>, <paramref name="z"/>:
    /// Ort der Karte in ihrer Bildmitte).
    /// </summary>
    public void ZumPlan(double x, double z) => _tisch?.Buehne.ZumPlan(_stadtplan?.Stelle(x, z) ?? new Vector2(0.5f, 0.5f));

    /// <summary>
    /// Wie schwarz es über dem Tisch ist, 0 bis 1 (<see cref="Stadtblende"/>). Sobald es wieder heller wird, liegt darunter die Stadt (<paramref name="stadt"/>): Sie bekommt dann
    /// auch die Maus. Der Zeiger geht mit im Schwarz unter, außer es ist ein Menü oder Fenster offen (<paramref name="zeiger"/>): Dann ist er sofort ganz da.
    /// </summary>
    public void Schwaerzen(float wie, bool stadt = false, bool zeiger = false)
    {
        _schwarz.Visible = wie > 0;
        _schwarz.Color = new Color(0, 0, 0, wie);
        MouseFilter = stadt ? MouseFilterEnum.Ignore : MouseFilterEnum.Stop;
        Mauszeiger.Deckkraft(zeiger ? 1 : 1 - wie);
    }

    public override void _ExitTree() => Mauszeiger.Deckkraft(1); // die Partie endet im Schwarzen

    /// <summary>Der Tisch wird nicht mehr gebraucht (es ist schwarz): Er gibt den Handschuh frei, stellt den Physiktakt zurück und rechnet nichts mehr.</summary>
    public void TischAbbauen()
    {
        _tisch?.QueueFree();
        _tisch = null;
        _stadtplan = null;
    }

    /// <summary>Die Ansicht geht.</summary>
    public void Schliessen()
    {
        Hide();
        Schwaerzen(0);
        TischAbbauen();
        _hilfe.Show();
    }

    private WuerfelTisch TischAnlegen()
    {
        if (_tisch is not null) return _tisch;
        _tisch = new WuerfelTisch { Name = "Tisch" };
        _tisch.Buehne.Stadtplan = _stadtplan;
        if (!KerzeBrennt)
        {
            _tisch.Buehne.KerzeLoeschen();
            _titel.Modulate = _zeile.Modulate = _hilfe.Modulate = new Color(1, 1, 1, 0); // Schrift und „?“ kommen mit dem Licht
        }
        _tisch.Augen = () => _liegen > 0 || _spieler is null ? null : _simulation?.Wirtschaft?.Startreihenfolge?.VorgemerkteAugen(_spieler);
        _tisch.Gewuerfelt += Werfen;
        _tisch.Ungueltig += () => _ungueltig = true; // die Zeile sagt es …
        _tisch.Genommen += () => _ungueltig = false; // … bis zum nächsten Griff zum Becher
        AddChild(_tisch);
        MoveChild(_tisch, 0);
        _tisch.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        return _tisch;
    }

    /// <summary>Hinter dem Ladebild: die ersten Würfe vorrechnen.</summary>
    public void Vorbereiten()
    {
        var buehne = TischAnlegen().Buehne;
        buehne.Vorrat.NurLage = NurLage;
        buehne.Vorbereiten();
    }

    /// <summary>Jedes Bild, solange die Ansicht offen ist. Texte und Liste entstehen nur bei Änderungen neu; während die Würfel liegen, bleibt alles stehen.</summary>
    public void Aktualisieren(double delta)
    {
        if (_simulation?.Wirtschaft?.Startreihenfolge is not { } s || _spieler is null) return;
        var tisch = TischAnlegen();
        (tisch.Selbst, tisch.Gesperrt) = (Selbst, Gesperrt);
        // Bis zur ersten Mausbewegung hielte Godot die Maus sonst noch für über der Stadt, und die Hand zeigte die Türklinke des Hauses darunter
        if (!_mausNeu && Ladebildschirm.Aktuell is null)
        {
            _mausNeu = true;
            GetViewport().UpdateMouseCursorState();
        }
        if (Ladebildschirm.Aktuell is null) tisch.Buehne.KerzeAnzuenden();
        if (_liegen > 0)
        {
            if (tisch.Buehne.Abgekuerzt) _liegen = Math.Min(_liegen, Mass("liegen_kurz_ms") / 1000.0); // Kamerafahrt abgekürzt: noch kurz ansehen
            _liegen -= delta;
            if (tisch.Buehne.FahrtLaeuft) _liegen = Math.Max(_liegen, 0.001); // erst wenn die Kamera zurück ist
        }
        var liegt = _liegen > 0;
        // Stechen auf demselben Tisch. In jedem Bild geprüft: Werfen mehrere Menschen, endet die Runde oft erst, wenn die eigenen Würfel längst liegen
        if (!liegt && tisch.Buehne is { Lage: Buehnenlage.Liegt, WurfGilt: true } && s.MussWerfen(_spieler)) tisch.NaechsterWurf();
        var plan = $"{s.Phase}|{s.Runde}|{s.MussWerfen(_spieler)}|{_ungueltig}";
        if (!liegt && plan != _plan)
        {
            _plan = plan;
            Beschriften(s);
        }
        // Solange die Würfel rollen und die Kamera an ihnen steht, liegt keine Schrift im Bild; am Anfang kommt sie mit dem Licht der Kerze
        var schrift = tisch.Buehne.HellGenug && (_ungueltig || (!liegt && (tisch.Buehne.Lage is Buehnenlage.Ruht or Buehnenlage.InDerHand || !s.MussWerfen(_spieler))));
        _titel.Modulate = _zeile.Modulate = new Color(1, 1, 1, Mathf.MoveToward(_zeile.Modulate.A, schrift ? 1 : 0, (float)delta / 0.2f));
        if (tisch.Buehne.HellGenug) _hilfe.Modulate = new Color(1, 1, 1, Mathf.MoveToward(_hilfe.Modulate.A, 1, (float)delta / 0.2f));
        Anordnen(tisch.Buehne.Holz);
    }

    /// <summary>Titel und Zeile stehen mittig auf dem Holz über und unter dem Stadtplan (<paramref name="holz"/>: Anteil der Bildhöhe), das Fenster „Die Reihenfolge“ mittig im Bild.</summary>
    private void Anordnen((float Oben, float Unten) holz)
    {
        var bild = Size;
        void Mittig(Control wer, float streifen, float y, float breite)
        {
            var groesse = new Vector2(breite, wer.GetCombinedMinimumSize().Y);
            var passt = Math.Min(1f, streifen / groesse.Y); // zwei Zeilen im niedrigsten Bild
            wer.Size = groesse;
            wer.Scale = new Vector2(passt, passt);
            wer.Position = new Vector2((bild.X - groesse.X * passt) / 2, y - groesse.Y * passt / 2).Round();
        }
        Mittig(_titel, bild.Y * holz.Oben, bild.Y * holz.Oben / 2, _titel.GetCombinedMinimumSize().X);
        Mittig(_zeile, bild.Y * holz.Unten, bild.Y * (1 - holz.Unten / 2), bild.X - 2 * Mass("rand"));
        _hilfe.Position = new Vector2(bild.X - _hilfe.Size.X - Mass("rand"), Mass("rand"));

        if (!_ergebnis.Visible) return;
        var fenster = _ergebnis.GetCombinedMinimumSize();
        var k = Wuerfeltafel.Verkleinerung(fenster.X, fenster.Y, bild.X, bild.Y, Mass("rand") + _hilfe.Size.X + Mass("abstand"), Mass("rand"));
        _ergebnis.Size = fenster;
        _ergebnis.Scale = new Vector2(k, k);
        _ergebnis.Position = ((bild - fenster * k) / 2).Round();
    }

    /// <summary>„Weiter“ gedrückt (oder von selbst im Klicktest, <c>--wurfauto=1</c>): Das Fenster geht sofort, dann geht es über den Stadtplan in die Stadt.</summary>
    public void WeiterGehen()
    {
        Tooltips.VerweilteSchliessen(); // der Hinweis am „?“ kommt nicht mit in die Stadt
        _ergebnis.Hide();
        _hilfe.Hide();
        Weiter?.Invoke();
    }

    private void Werfen()
    {
        _ungueltig = false;
        _liegen = Mass("liegen_ms") / 1000.0;
        UiHilfe.Befehlen(_simulation, _spieler, new StartWerfen(), this, e => Gemeldet?.Invoke(UiHilfe.MeldungText(e)));
    }

    private void Beschriften(Startreihenfolge s)
    {
        var wuerfelt = s.Phase == Startphase.Wuerfeln;
        (_titel.Visible, _zeile.Visible, _ergebnis.Visible) = (wuerfelt, wuerfelt, !wuerfelt);
        if (!wuerfelt)
        {
            if (_tisch is { Buehne.Lage: Buehnenlage.Liegt } tisch) tisch.NaechsterWurf(); // zurück in den Becher: Sonst lugten sie unter dem Fenster hervor
            ListeFuellen(s);
            return;
        }
        var muss = s.MussWerfen(_spieler!);
        var stechen = s.Runde > 1
            ? "Stechen: " + string.Join(", ", s.Haeuser.Where(h => s.MussWerfen(h) || s.EigenerWurf(h, s.Runde) is not null).Select(h => h == _spieler ? "ihr" : h.Inhaber)) + ". Noch einmal."
            : null;
        _zeile.Text = _ungueltig ? "Der Wurf gilt nicht. Noch einmal." : !muss ? "Die anderen würfeln noch." : stechen ?? "Becher halten, schütteln, loslassen.";
        _zeile.ThemeTypeVariation = _ungueltig || (muss && stechen is not null) ? "WuerfelZeileWarnung" : "WuerfelZeile";
    }

    /// <summary>Alle Häuser in ihrer Reihenfolge: Platz, Wappen und Name, je Runde die beiden Würfel.</summary>
    private void ListeFuellen(Startreihenfolge s)
    {
        UiHilfe.KinderEntfernen(_liste);
        var runden = s.FertigeRunden;
        _liste.Columns = 2 + runden;
        Feld("", "TischSpalte");
        Feld("Haus", "TischSpalte");
        for (var r = 1; r <= runden; r++) Feld(r == 1 ? "Wurf" : $"Stechen {r - 1}", "TischSpalte");
        foreach (var zeile in Wuerfeltafel.Zeilen(s))
        {
            var eigen = zeile.Haus == _spieler;
            Feld(zeile.Platz + ".", "TischZahlLeise");
            var haus = new HBoxContainer();
            _liste.AddChild(haus);
            haus.AddChild(WappenBild.Neu(zeile.Haus.Wappen, Mass("wappen")));
            Feld(eigen ? zeile.Haus.Inhaber + " (ihr)" : zeile.Haus.Inhaber, eigen ? "TischName" : "TischZahl", haus);
            foreach (var augen in zeile.Wuerfe) Zelle(augen);
        }
    }

    private void Feld(string text, string typ, Container? eltern = null) =>
        (eltern ?? _liste).AddChild(new Label { Text = text, ThemeTypeVariation = typ, VerticalAlignment = VerticalAlignment.Center });

    /// <summary>Die beiden Würfel; ein Wort nur bei Meier und Pasch.</summary>
    private void Zelle(Augen? augen)
    {
        var zelle = new HBoxContainer();
        _liste.AddChild(zelle);
        if (augen is not { } a) return;
        zelle.AddThemeConstantOverride("separation", Mass("wuerfel_abstand"));
        zelle.AddChild(new WuerfelAugenBild(a.Hoch));
        zelle.AddChild(new WuerfelAugenBild(a.Tief));
        if (a.IstMeier || a.IstPasch) Feld(Wuerfeltafel.Benennung(a), "TischName", zelle);
    }
}
