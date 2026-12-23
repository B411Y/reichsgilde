using Godot;
using Reichsgilde.Core.Partie;

namespace Reichsgilde;

/// <summary>
/// Wie der Spieler wirft. Die 3D-Würfelbühne (Branch darstellung/wuerfelbuehne) wird hinter dieser Schnittstelle eingesetzt:
/// <c>Bereitmachen(augen)</c> → <c>Vorbereiten</c>/<c>Werfen(richtung, staerke, augen)</c>, <c>Geworfen</c> → <c>WurfEnde(true)</c>.
/// Bis dahin steht hier der schlichte Knopf <see cref="WuerfelKnopf"/>. Austauschen: nur die Zeile in <see cref="WuerfelAnzeige"/>, die ihn anlegt.
/// </summary>
public interface IWuerfeleingabe
{
    /// <summary>Was die Tafel unter die Ergebnisse stellt.</summary>
    Control Knoten { get; }

    /// <summary>Der Spieler soll werfen. <paramref name="augen"/> zeigt der nächste gültige Wurf (Kern: <c>VorgemerkteAugen</c>).</summary>
    void Bereitmachen(Augen augen);

    /// <summary>Ein gültiger Wurf ist zu Ende – erst jetzt geht <c>StartWerfen</c> an den Kern.</summary>
    event Action? Geworfen;
}

/// <summary>Der Ersatz für die Würfelbühne: ein Knopf „Würfeln“. Die Augen zeigt danach die Ergebnistafel.</summary>
public sealed partial class WuerfelKnopf : CenterContainer, IWuerfeleingabe
{
    private readonly Button _knopf = new() { Text = "Würfeln" };

    public WuerfelKnopf()
    {
        _knopf.CustomMinimumSize = new Vector2(FensterStil.Mass("knopf_breite", "WuerfelMasse"), 0);
        _knopf.Pressed += () =>
        {
            _knopf.Disabled = true; // ein Klick, ein Wurf
            Geworfen?.Invoke();
        };
        AddChild(_knopf);
    }

    public Control Knoten => this;

    public void Bereitmachen(Augen augen) => _knopf.Disabled = false;

    public event Action? Geworfen;
}
