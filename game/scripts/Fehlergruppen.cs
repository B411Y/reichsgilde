using System.Collections.Generic;

namespace Reichsgilde;

/// <summary>Merkt sich, welche Gruppe schon einen Fehler gemeldet hat, damit ein Fehler je Bild das Protokoll nicht füllt. Ohne Godot (Tests).</summary>
public sealed class Fehlergruppen
{
    private readonly HashSet<string> _gemeldet = new();

    /// <summary>true nur beim ersten Fehler dieser Gruppe.</summary>
    public bool Erstmals(string gruppe) => _gemeldet.Add(gruppe);
}
