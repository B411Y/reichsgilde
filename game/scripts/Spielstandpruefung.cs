using System.Text.Json;

namespace Reichsgilde;

/// <summary>Hat eine Spielstanddatei alles, was das Spiel zum Laden braucht? Sonst gilt sie als beschädigt. Ohne Godot (Tests).</summary>
public static class Spielstandpruefung
{
    public static bool Vollstaendig(string json)
    {
        try
        {
            using var dokument = JsonDocument.Parse(json);
            var stand = dokument.RootElement;
            bool Hat(string name, JsonValueKind art) => stand.TryGetProperty(name, out var wert) && wert.ValueKind == art;
            return stand.ValueKind == JsonValueKind.Object && Hat("Format", JsonValueKind.Number) && Hat("Gespeichert", JsonValueKind.String)
                   && Hat("Wirtschaft", JsonValueKind.Object) && Hat("Spielerkonto", JsonValueKind.Number);
        }
        catch (JsonException) { return false; }
    }
}
