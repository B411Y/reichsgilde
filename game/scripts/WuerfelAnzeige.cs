using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Das Fenster „Um die Reihenfolge“ (Würfeln um die Startplätze): der Würfeltisch (<see cref="WuerfelTisch"/>) und die Ergebnistafel mit
/// Platz, Haus und Wappen, Augen je Runde. Nach dem eigenen Wurf bleiben die Würfel kurz liegen, erst dann springt die Tafel um. Wann es offen ist, entscheidet <c>Hauptszene.Wuerfeln.cs</c>; es liest den Kern nur und wirft über den
/// Befehl <see cref="StartWerfen"/>.
/// </summary>
public partial class WuerfelAnzeige : PanelContainer
{
    private readonly VBoxContainer _inhalt = new();
    private readonly VBoxContainer _kopf = new();
    private readonly VBoxContainer _fuss = new();
    private WuerfelTisch? _tisch; // nur in Partien, die würfeln (die Bühne lädt Modelle und rechnet Würfe vor)
    private Label? _hinweis;
    private Simulation? _simulation;
    private Konto? _spieler;
    private string _plan = "";
    /// <summary>Sekunden, die der eigene Wurf noch liegen bleibt, bevor die Tafel umspringt.</summary>
    private double _liegen;
    private bool _ungueltig;

    /// <summary>„Weiter“ auf der Ergebnistafel: Jetzt wird gesetzt.</summary>
    public event Action? Weiter;

    /// <summary>Meldungen des Kerns zum Wurf (Protokoll).</summary>
    public event Action<string>? Gemeldet;

    /// <summary>Der Becher wirft von selbst (Klicktest <c>--wurfauto=1</c>).</summary>
    public bool Selbst { get; set; }

    /// <summary>Liegen die Würfel noch (dann drückt der Klicktest nicht „Weiter“)?</summary>
    public bool Liegen => _liegen > 0;

    /// <summary>Hat die Bühne genug Würfe vorgerechnet (auch ohne Bühne)?</summary>
    public bool Bereit => _tisch?.Buehne.Bereit ?? true;

    public override void _Ready()
    {
        AddChild(_inhalt);
        _inhalt.AddChild(_kopf);
        _inhalt.AddChild(_fuss);
        Rollbereich.Einhuellen(this);
        var rahmen = Fensterrahmen.Anmelden(this, "Wuerfel", schliessbar: false, titel: "Um die Reihenfolge");
        rahmen.FuerEsc = false;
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
            if (_hinweis is not null) _hinweis.Visible = true;
        };
        _inhalt.AddChild(_tisch);
        _inhalt.MoveChild(_tisch, 1);
        _tisch.Visible = false;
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
    public void Vorbereiten() => _tisch?.Buehne.Vorbereiten();

    /// <summary>Jedes Bild, solange das Fenster offen sein soll. Neu aufgebaut wird nur bei Änderungen (sonst gingen Klicks verloren).</summary>
    public void Aktualisieren(double delta)
    {
        if (_simulation?.Wirtschaft?.Startreihenfolge is not { } s || _spieler is null) return;
        var wuerfelt = s.Phase == Startphase.Wuerfeln;
        if (_tisch is not null)
        {
            _tisch.Selbst = Selbst;
            // Der Fensterrahmen hängt die Tafel um, dabei hält der Wurfvorrat an: wieder anstoßen (läuft er schon, geschieht nichts)
            if (_tisch.Visible && !_tisch.Buehne.Bereit) _tisch.Buehne.Vorbereiten();
            // Der Tisch passt sich kleinen Fenstern an (150 und 200 %)
            var soll = new Vector2(FensterStil.Mass("tisch_breite", "WuerfelMasse"), FensterStil.Mass("tisch_hoehe", "WuerfelMasse"));
            var platz = GetViewportRect().Size;
            // Höhe: was zwischen Zeitstrahl und Lade neben Kopf und Text bleibt; kleiner als halb wird er nie, dann rollt das Fenster
            var k = Math.Clamp(Math.Min(platz.X * 0.8f / soll.X, (platz.Y - FensterStil.Mass("tisch_luft", "WuerfelMasse")) / soll.Y), 0.5f, 1f);
            var groesse = (soll * k).Round();
            if (_tisch.CustomMinimumSize != groesse) _tisch.CustomMinimumSize = groesse;
        }
        if (_liegen > 0)
        {
            if (_tisch?.Buehne.Abgekuerzt == true) _liegen = Math.Min(_liegen, FensterStil.Mass("liegen_kurz_ms", "WuerfelMasse") / 1000.0); // Kamerafahrt abgekürzt: noch kurz ansehen
            _liegen -= delta;
            if (_tisch?.Buehne.FahrtLaeuft == true) _liegen = Math.Max(_liegen, 0.001); // erst wenn die Kamera zurück ist
            if (_liegen > 0) return;
            if (s.MussWerfen(_spieler)) _tisch?.NaechsterWurf(); // Stechen: dieselbe Bühne
        }
        var plan = $"{s.Phase}|{s.Runde}|{s.FertigeRunden}|{s.MussWerfen(_spieler)}";
        if (plan == _plan) return;
        _plan = plan;
        if (wuerfelt)
        {
            TischAnlegen();
            _tisch!.Visible = true;
        }
        else TischWegraeumen();
        Aufbauen(s);
    }

    /// <summary>Nur für den Klicktest (<c>--wurfauto=1</c>).</summary>
    public void SelbstWeiter() => Weiter?.Invoke();

    private void Werfen()
    {
        _ungueltig = false;
        if (_hinweis is not null) _hinweis.Visible = false;
        _liegen = FensterStil.Mass("liegen_ms", "WuerfelMasse") / 1000.0;
        UiHilfe.Befehlen(_simulation, _spieler, new StartWerfen(), this, e =>
        {
            Gemeldet?.Invoke(UiHilfe.MeldungText(e));
        });
    }

    private void Aufbauen(Startreihenfolge s)
    {
        UiHilfe.KinderEntfernen(_kopf);
        UiHilfe.KinderEntfernen(_fuss);
        _hinweis = null;

        var wuerfelt = s.Phase == Startphase.Wuerfeln;
        var breite = FensterStil.Mass("textbreite", "WuerfelMasse");
        FensterStil.Text(_kopf, wuerfelt
            ? "Wer besser wirft, setzt zuerst. Meier (2 und 1) schlägt alles, dann die Pasche."
            : "So setzt ihr Wohnhaus und Betrieb, eines nach dem anderen.", "TafelText", breite, zentriert: true);
        if (wuerfelt && s.Runde > 1)
            FensterStil.Text(_kopf, "Gleichstand – noch einmal würfeln: " + string.Join(", ",
                s.Haeuser.Where(h => s.MussWerfen(h) || s.EigenerWurf(h, s.Runde) is not null).Select(h => h == _spieler ? "Ihr" : h.Inhaber)) + ".",
                "TafelWarnung", breite, zentriert: true);
        if (wuerfelt)
        {
            if (s.MussWerfen(_spieler!))
            {
                FensterStil.Text(_fuss, "Haltet den Becher, schüttelt und lasst los (auch Leertaste).", "TafelLeise", breite, zentriert: true);
                _hinweis = FensterStil.Text(_fuss, "Der Wurf gilt nicht. Werft noch einmal.", "TafelWarnung", zentriert: true);
                _hinweis.Visible = _ungueltig;
            }
            else FensterStil.Text(_fuss, "Die anderen würfeln noch.", "TafelLeise", zentriert: true);
        }

        if (!wuerfelt || s.FertigeRunden > 0) _fuss.AddChild(Tabelle(s));

        if (!wuerfelt)
        {
            var weiter = new Button
            {
                Text = "Weiter", SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
                CustomMinimumSize = new Vector2(FensterStil.Mass("knopf_breite", "WuerfelMasse"), 0),
            };
            weiter.Pressed += () => Weiter?.Invoke();
            _fuss.AddChild(weiter);
        }
        ResetSize(); // die Tafel schrumpft, wenn der Tisch geht
    }

    private GridContainer Tabelle(Startreihenfolge s)
    {
        var zeilen = Wuerfeltafel.Zeilen(s);
        var runden = s.FertigeRunden;
        var laeuft = s.Phase == Startphase.Wuerfeln; // die laufende Runde hat eine eigene Spalte, fremde Würfe bleiben verdeckt
        var spalten = 2 + runden + (laeuft ? 1 : 0);
        var raster = new GridContainer { Columns = spalten };
        raster.AddThemeConstantOverride("h_separation", FensterStil.Mass("spalten_abstand", "WuerfelMasse"));
        raster.AddThemeConstantOverride("v_separation", FensterStil.Mass("zeilen_abstand", "WuerfelMasse"));

        FensterStil.Text(raster, "Platz", "TafelLeise");
        FensterStil.Text(raster, "Haus", "TafelLeise");
        for (var r = 1; r <= runden + (laeuft ? 1 : 0); r++) FensterStil.Text(raster, r == 1 ? "Wurf" : $"Stechen {r - 1}", "TafelLeise", zentriert: true);

        foreach (var zeile in zeilen)
        {
            var eigen = zeile.Haus == _spieler;
            FensterStil.Text(raster, zeile.Platz > 0 ? zeile.Platz + "." : "–", eigen ? "TafelAkzent" : "TafelText");
            UiHilfe.MitWappen(raster, zeile.Haus.Wappen, eigen ? zeile.Haus.Inhaber + " (ihr)" : zeile.Haus.Inhaber,
                eigen ? "TafelAkzent" : "TafelText", FensterStil.Mass("wappen", "WuerfelMasse"));
            for (var r = 0; r < runden; r++) raster.AddChild(Zelle(zeile.Wuerfe[r], zeile.Gleichstand[r] ? "Gleichstand" : null));
            if (!laeuft) continue;
            var dabei = s.MussWerfen(zeile.Haus) || s.EigenerWurf(zeile.Haus, s.Runde) is not null;
            if (eigen && s.EigenerWurf(zeile.Haus, s.Runde) is { } wurf) raster.AddChild(Zelle(wurf.Augen, null));
            else FensterStil.Text(raster, dabei ? "würfelt …" : "", "TafelLeise", zentriert: true);
        }
        return raster;
    }

    /// <summary>Augen und Name nebeneinander: flache Zeilen, damit die Tafel samt „Weiter“ auch bei 150 % ohne Rollen passt.</summary>
    private static Control Zelle(Augen? augen, string? hinweis)
    {
        var zelle = new HBoxContainer();
        if (augen is not { } a) return zelle;
        zelle.AddThemeConstantOverride("separation", FensterStil.Mass("wuerfel_abstand", "WuerfelMasse"));
        zelle.AddChild(new WuerfelAugenBild(a.Hoch));
        zelle.AddChild(new WuerfelAugenBild(a.Tief));
        var name = Wuerfeltafel.Benennung(a) + (hinweis is null ? "" : ", " + hinweis);
        FensterStil.Text(zelle, name, hinweis is not null ? "TafelWarnung" : a.IstMeier || a.IstPasch ? "TafelAkzent" : "TafelText");
        return zelle;
    }
}
