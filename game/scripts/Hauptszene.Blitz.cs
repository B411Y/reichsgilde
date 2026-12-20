using Godot;
using Reichsgilde.Core.Entwickler;

namespace Reichsgilde;

/// <summary>Die Prüfhilfe reiht je Ziel einen Entwicklerbefehl ein. Über die Erlaubnis entscheidet der Kern.</summary>
public partial class Hauptszene
{
    private void BlitzschlagVorgeben()
    {
        if (_spieler is null) return;
        // Das allgemeine Optionsverzeichnis behält nur den letzten Wert je Schlüssel.
        foreach (var termin in Blitztermin.Lesen(OS.GetCmdlineUserArgs(), text => GD.Print(text)))
        {
            void Einschlagen()
            {
                if (!IsInstanceValid(this) || !IsInsideTree()) return;
                if (termin.Minute is { } minute && _simulation.Zeit.VergangeneMinuten < minute)
                {
                    GetTree().CreateTimer(0.02).Timeout += Einschlagen;
                    return;
                }
                var ziel = termin.Ziel;
                var zeit = termin.Minute is { } m ? $"m{m}" : termin.Sekunden.ToString(System.Globalization.CultureInfo.InvariantCulture);
                _simulation.Bote.Einreihen(_spieler, new EntwicklerBlitz(ziel is "" or "1" ? null : ziel), ergebnis =>
                    GD.Print($"[blitz] --blitzschlag={ziel}@{zeit}: {(ergebnis.Erfolg ? "" : "abgelehnt – ")}{ergebnis.Meldung}"));
            }
            if (termin.Minute != null) Einschlagen();
            else GetTree().CreateTimer(termin.Sekunden).Timeout += Einschlagen;
        }
    }
}
