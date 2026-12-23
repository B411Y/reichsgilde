using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Das Fenster „Um die Reihenfolge“ (Würfeln um die Startplätze): Wurf des Spielers (<see cref="IWuerfeleingabe"/>) und die Ergebnistafel mit
/// Platz, Haus und Wappen, Augen je Runde. Wann es offen ist, entscheidet <c>Hauptszene.Wuerfeln.cs</c>; es liest den Kern nur und wirft über den
/// Befehl <see cref="StartWerfen"/>.
/// </summary>
public partial class WuerfelAnzeige : PanelContainer
{
    private readonly VBoxContainer _inhalt = new();
    private IWuerfeleingabe _eingabe = null!;
    private Simulation? _simulation;
    private Konto? _spieler;
    private string _plan = "";

    /// <summary>„Weiter“ auf der Ergebnistafel: Jetzt wird gesetzt.</summary>
    public event Action? Weiter;

    /// <summary>Meldungen des Kerns zum Wurf (Protokoll).</summary>
    public event Action<string>? Gemeldet;

    public override void _Ready()
    {
        AddChild(_inhalt);
        _eingabe = new WuerfelKnopf(); // hier kommt die 3D-Würfelbühne hin (siehe IWuerfeleingabe)
        _eingabe.Geworfen += Werfen;
        Rollbereich.Einhuellen(this);
        var rahmen = Fensterrahmen.Anmelden(this, "Wuerfel", schliessbar: false, titel: "Um die Reihenfolge");
        rahmen.FuerEsc = false;
        Hide();
    }

    public void Verbinden(Simulation simulation, Konto spieler)
    {
        (_simulation, _spieler) = (simulation, spieler);
        _plan = "";
        Hide();
    }

    /// <summary>Jedes Bild, solange das Fenster offen sein soll. Neu aufgebaut wird nur bei Änderungen (sonst gingen Klicks verloren).</summary>
    public void Aktualisieren()
    {
        if (_simulation?.Wirtschaft?.Startreihenfolge is not { } s || _spieler is null) return;
        var plan = $"{s.Phase}|{s.Runde}|{s.FertigeRunden}|{s.MussWerfen(_spieler)}";
        if (plan == _plan) return;
        _plan = plan;
        Aufbauen(s);
    }

    /// <summary>Nur für den Klicktest (<c>--wurfauto=1</c>).</summary>
    public void SelbstWerfen()
    {
        if (_simulation?.Wirtschaft?.Startreihenfolge is { } s && _spieler is not null && s.MussWerfen(_spieler)) Werfen();
    }

    /// <summary>Nur für den Klicktest (<c>--wurfauto=1</c>).</summary>
    public void SelbstWeiter() => Weiter?.Invoke();

    private void Werfen() => UiHilfe.Befehlen(_simulation, _spieler, new StartWerfen(), this, e =>
    {
        if (!e.Erfolg) _plan = ""; // neu aufbauen, der Knopf wird wieder frei
        Gemeldet?.Invoke(UiHilfe.MeldungText(e));
    });

    private void Aufbauen(Startreihenfolge s)
    {
        var knoten = _eingabe.Knoten;
        knoten.GetParent()?.RemoveChild(knoten); // die Eingabe bleibt dieselbe über alle Runden
        UiHilfe.KinderEntfernen(_inhalt);

        var wuerfelt = s.Phase == Startphase.Wuerfeln;
        var breite = FensterStil.Mass("textbreite", "WuerfelMasse");
        FensterStil.Text(_inhalt, wuerfelt
            ? "Wer besser wirft, setzt zuerst. Meier (2 und 1) schlägt alles, dann die Pasche."
            : "So setzt ihr Wohnhaus und Betrieb, eines nach dem anderen.", "TafelText", breite);
        if (wuerfelt && s.Runde > 1)
            FensterStil.Text(_inhalt, "Gleichstand – noch einmal würfeln: " + string.Join(", ",
                s.Haeuser.Where(h => s.MussWerfen(h) || s.EigenerWurf(h, s.Runde) is not null).Select(h => h == _spieler ? "Ihr" : h.Inhaber)) + ".",
                "TafelWarnung", breite);

        _inhalt.AddChild(Tabelle(s));

        if (wuerfelt)
        {
            if (s.VorgemerkteAugen(_spieler!) is { } augen)
            {
                _eingabe.Bereitmachen(augen);
                _inhalt.AddChild(knoten);
            }
            else FensterStil.Text(_inhalt, "Die anderen würfeln noch.", "TafelLeise", zentriert: true);
        }
        else
        {
            var weiter = new Button
            {
                Text = "Weiter", SizeFlagsHorizontal = SizeFlags.ShrinkCenter,
                CustomMinimumSize = new Vector2(FensterStil.Mass("knopf_breite", "WuerfelMasse"), 0),
            };
            weiter.Pressed += () => Weiter?.Invoke();
            _inhalt.AddChild(weiter);
        }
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

    private static Control Zelle(Augen? augen, string? hinweis)
    {
        var zelle = new VBoxContainer();
        if (augen is not { } a) return zelle;
        var reihe = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        reihe.AddThemeConstantOverride("separation", FensterStil.Mass("wuerfel_abstand", "WuerfelMasse"));
        reihe.AddChild(new WuerfelAugenBild(a.Hoch));
        reihe.AddChild(new WuerfelAugenBild(a.Tief));
        zelle.AddChild(reihe);
        FensterStil.Text(zelle, Wuerfeltafel.Benennung(a), a.IstMeier || a.IstPasch ? "TafelAkzent" : "TafelText", zentriert: true);
        if (hinweis is not null) FensterStil.Text(zelle, hinweis, "TafelWarnung", zentriert: true);
        return zelle;
    }
}
