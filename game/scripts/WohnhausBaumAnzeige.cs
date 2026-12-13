using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>
/// Der Talentbaum der Einrichtung des eigenen Wohnhauses (PR #224): Haushalt, Ansehen, Schutz × die ersten drei Wohnhausstufen (siehe <see cref="TalentbaumAnsicht"/>).
/// Öffnet über „Einrichtung“ in der Wohnhaus-Tafel. Wie die Tafeln der Werkstatt ändert sie nichts selbst: Ein Klick schickt <see cref="WohnhausEinrichtungKaufen"/>.
/// </summary>
public sealed class WohnhausBaumAnzeige
{
    public PanelContainer Tafel { get; }
    private readonly VBoxContainer _inhalt;
    private Simulation? _sim;
    private Konto? _spieler;
    private string _stand = "";
    private double _seitAufbau = 1;

    /// <summary>Ergebnis eines Befehls (Erfolg oder Ablehnung) – für das Protokoll.</summary>
    public event Action<string>? Gemeldet;

    public WohnhausBaumAnzeige() =>
        (Tafel, _inhalt) = TalentbaumAnsicht.Fenster(nameof(WohnhausBaumAnzeige), "Einrichtung des Wohnhauses");

    public bool Visible => Tafel.Visible;
    public void Hide() => Tafel.Hide();

    public void Verbinden(Simulation simulation, Konto spieler)
    {
        _sim = simulation;
        _spieler = spieler;
    }

    public void Oeffnen()
    {
        _stand = "";
        _seitAufbau = 1;
        Tafel.Show();
        Aktualisieren(0);
    }

    public void Aktualisieren(double delta)
    {
        if (!Tafel.Visible || _sim?.Wirtschaft is not { } w || _spieler is null) return;
        _seitAufbau += delta;
        if (_seitAufbau < 0.2 || Input.IsMouseButtonPressed(MouseButton.Left)) return;
        _seitAufbau = 0;
        var baum = w.Wohnen.Baum(_spieler);
        var stand = TalentbaumAnsicht.Stand(baum, _spieler.Vermoegen);
        if (stand == _stand) return;
        _stand = stand;
        var pfad = Tooltips.QuellePfad(_inhalt);
        UiHilfe.KinderEntfernen(_inhalt);
        var stufen = w.Wohnen.Daten?.Stufen;
        TalentbaumAnsicht.Einrichtung(_inhalt, baum, _spieler.Inhaber, _spieler.Vermoegen, w.Daten.Allgemein.Waehrung,
            r => stufen is { } l && r <= l.Count ? l[r - 1].Name : $"Stufe {r}", Kaufen);
        Tooltips.QuelleWiederfinden(_inhalt, pfad);
    }

    private void Kaufen(BaumStueck stueck)
    {
        UiHilfe.Befehlen(_sim, _spieler, new WohnhausEinrichtungKaufen(stueck.Kennung), _inhalt, ergebnis =>
        {
            Gemeldet?.Invoke(UiHilfe.MeldungText(ergebnis));
            _stand = "";
            _seitAufbau = 1;
        });
    }
}
