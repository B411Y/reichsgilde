using Godot;
using Reichsgilde.Core.Entwickler;

namespace Reichsgilde;

/// <summary>
/// Blitzschlag in der Hauptszene (ein Teil der <c>partial class Hauptszene</c>): Trifft der Blitz ein Haus des Spielers, ist die Meldung eine Warnung (Hauptszene.Meldungen.cs)
/// („⚠“, sie bleibt bis zum Klick stehen). Die Startoption <c>--blitzschlag=Ziel1[,Ziel2][@Sekunden]</c> löst nach dem Ladebildschirm
/// (ohne Angabe nach 3 Sekunden) je Ziel einen <see cref="EntwicklerBlitz"/> aus, darum nur mit <c>--entwickler=1</c>.
/// Gebäude: Kennung der Karte („Rathaus“, „Dom“, „Martin“ in Köln …), Name eines Betriebs, <c>haus</c> oder <c>werkstatt</c> (die eigenen) oder
/// <c>1</c> (eines nach den Gewichten des Gewitters).
/// </summary>
public partial class Hauptszene
{
    /// <summary>Nach dem Ladebildschirm: <c>--blitzschlag</c> auslösen.</summary>
    private void BlitzschlagVorgeben(Dictionary<string, string> optionen)
    {
        if (!optionen.TryGetValue("blitzschlag", out var wert) || _spieler is null) return;
        var teile = wert.Split('@');
        var ziele = teile[0].Split(',', StringSplitOptions.TrimEntries);
        if (ziele.Length > 2 || ziele.Length == 2 && ziele.Contains(""))
        {
            GD.Print($"[blitz] --blitzschlag={wert}: ein oder zwei Ziele erwartet");
            return;
        }
        void Einschlagen()
        {
            if (!IsInstanceValid(this) || !IsInsideTree()) return;
            // Ein gemeinsamer Termin, beide Befehle in Eingabereihenfolge im selben Zug.
            foreach (var ziel in ziele)
            {
                var angabe = ziele.Length == 1 ? wert : $"{wert} ({ziel})";
                _simulation.Bote.Einreihen(_spieler, new EntwicklerBlitz(ziel is "" or "1" ? null : ziel), ergebnis =>
                    GD.Print($"[blitz] --blitzschlag={angabe}: {(ergebnis.Erfolg ? "" : "abgelehnt – ")}{ergebnis.Meldung}"));
            }
        }
        // „@m<Minute>“ (09.12.2026): erst wenn die Spielminute erreicht ist – der Würfel des Einschlags hängt an der Minute, so ist die Probe wiederholbar (Videos des Übergreifens)
        if (teile.Length > 1 && teile[1].StartsWith('m') && long.TryParse(teile[1].AsSpan(1), out var minute))
        {
            void Warten()
            {
                if (!IsInstanceValid(this) || !IsInsideTree()) return;
                if (_simulation.Zeit.VergangeneMinuten < minute) GetTree().CreateTimer(0.02).Timeout += Warten;
                else Einschlagen();
            }
            Warten();
            return;
        }
        var sekunden = teile.Length > 1 && double.TryParse(teile[1], System.Globalization.CultureInfo.InvariantCulture, out var s) ? s : 3.0;
        GetTree().CreateTimer(sekunden).Timeout += Einschlagen;
    }
}
