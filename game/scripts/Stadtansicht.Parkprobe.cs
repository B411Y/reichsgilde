using Godot;

namespace Reichsgilde;

/// <summary>
/// Prüfhilfe für das Parken am Markt (Teil der <c>partial class Stadtansicht</c>). <c>--parksperren=&lt;datei&gt;</c> schreibt nach dem Aufbau der Stadt einmal alle
/// Sperrflächen (<see cref="Begehbarkeit"/>) und die Kreise des Marktpflasters in eine JSON-Datei; daraus stammen die Prüfdaten der Tests (<c>MarktparkTests</c>).
/// </summary>
public partial class Stadtansicht
{
    private static readonly string? ParkSperrenDatei = Wasserarten.Startoption("parksperren");
    private bool _parkSperrenGeschrieben;

    private void ParkSperrenSchreiben()
    {
        if (ParkSperrenDatei is null || _parkSperrenGeschrieben || _begehbar is not { Anzahl: > 0 } b) return;
        _parkSperrenGeschrieben = true;
        var text = new System.Text.StringBuilder("{\"sperren\":[\n");
        var erster = true;
        foreach (var (name, r) in b.SperrflaechenMitNamen())
        {
            text.Append(erster ? "" : ",\n").Append(FormattableString.Invariant($"[\"{name.Replace("\"", "'")}\",{r.X:0.###},{r.Z:0.###},{r.Ux:0.#####},{r.Uz:0.#####},{r.HalbU:0.###},{r.HalbV:0.###}]"));
            erster = false;
        }
        text.Append("\n],\"kreise\":[\n");
        text.Append(string.Join(",\n", _marktHindernisse.Select(h => FormattableString.Invariant($"[{h.Mitte.X:0.###},{h.Mitte.Z:0.###},{h.Radius:0.###}]"))));
        text.Append("\n]}\n");
        System.IO.File.WriteAllText(ParkSperrenDatei, text.ToString());
        GD.Print($"[parken] {b.Anzahl} Sperrflächen nach {ParkSperrenDatei}");
    }
}
