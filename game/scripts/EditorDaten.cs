using System.Text.Json;
using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;

namespace Reichsgilde;

/// <summary>Die Überschriften der Gesichtsregler aus <c>game/daten/editor_gruppen.json</c> (nur Anzeige).</summary>
public static class EditorGruppen
{
    private static List<(string Name, string[] Gene, string OhneGen, string OhneName)>? _gruppen;

    public static IReadOnlyList<(string Name, string[] Gene, string OhneGen, string OhneName)> Alle => _gruppen ??= Laden();

    private static List<(string, string[], string, string)> Laden()
    {
        var liste = new List<(string, string[], string, string)>();
        try
        {
            using var dok = JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://daten/editor_gruppen.json"));
            foreach (var g in dok.RootElement.GetProperty("gruppen").EnumerateArray())
                {
                var ohne = g.TryGetProperty("name_ohne", out var o) ? o : default;
                liste.Add((g.GetProperty("name").GetString() ?? "", g.GetProperty("gene").EnumerateArray().Select(x => x.GetString() ?? "").ToArray(),
                    ohne.ValueKind == JsonValueKind.Object ? ohne.GetProperty("gen").GetString() ?? "" : "", ohne.ValueKind == JsonValueKind.Object ? ohne.GetProperty("name").GetString() ?? "" : ""));
            }
        }
        catch (Exception fehler) when (fehler is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            GD.PushWarning($"[editor] editor_gruppen.json nicht lesbar: {fehler.Message}");
        }
        return liste;
    }

    /// <summary>Die Gene in Gruppen: erst die der Datei, dann „Weitere“ für alles, was dort nicht steht.</summary>
    public static IEnumerable<(string Name, List<GenVorlage> Gene)> Ordnen(IEnumerable<GenVorlage> gene)
    {
        var rest = gene.ToList();
        foreach (var (name0, kennungen, ohneGen, ohneName) in Alle)
        {
            var treffer = kennungen.Select(k => rest.FirstOrDefault(g => g.Kennung == k)).OfType<GenVorlage>().ToList();
            rest.RemoveAll(g => treffer.Contains(g));
            // fehlt das Gen „ohneGen“ im Angebot (Hauer nur bei Orks und Ogern), heißt die Gruppe kürzer („Ohren“)
            var name = ohneGen != "" && treffer.All(g => g.Kennung != ohneGen) ? ohneName : name0;
            if (treffer.Count > 0) yield return (name, treffer);
        }
        if (rest.Count > 0) yield return ("Weitere", rest);
    }
}
