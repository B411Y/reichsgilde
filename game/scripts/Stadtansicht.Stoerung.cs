using System;
using Godot;

namespace Reichsgilde;

/// <summary>Fehler in einem Teil der Darstellung (<see cref="Aktualisieren"/>): je Gruppe einmal ins Protokoll, die übrigen Teile laufen weiter.</summary>
public partial class Stadtansicht
{
    private readonly Fehlergruppen _stoerungen = new();

    /// <summary>Beim ersten Fehler einer Gruppe: die Hauptszene sagt es dem Spieler.</summary>
    public Action? AnzeigeGestoert { get; set; }

    public void StoerungMelden(string gruppe, Exception fehler)
    {
        if (!_stoerungen.Erstmals(gruppe)) return;
        GD.PushError($"Anzeige, {gruppe}: {fehler}");
        AnzeigeGestoert?.Invoke();
    }
}
