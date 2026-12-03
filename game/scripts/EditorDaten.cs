using System.Text.Json;
using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;

namespace Reichsgilde;

// ─────────────────────────────────────────────────────────────────────────────
//  Die Wahl im Charaktereditor und die Anzeige-Gruppen der Gene. Gebaut gegen die Schnittstelle des Kerns (Branch phase5/charaktereditor):
//  Kopfkatalog (KoepfeFuer, Editorgene, Spanne, Verboten), Genwert, Hautfarbe, Kopfform und die drei optionalen Felder von NeuePartie
//  (Kopf, Gene, Hautfarbe). Dort ist die Quelle für alles, was einstellbar ist; hier steht nichts davon doppelt.
// ─────────────────────────────────────────────────────────────────────────────

/// <summary>Das gewählte Aussehen des Kopfes, wie es an <c>NeuePartie</c> geht: Kopfform, alle Editorgene (auch die ohne sichtbaren Regler) und die freie Hautfarbe.</summary>
public sealed class EditorWahl
{
    private readonly IReadOnlyList<GenVorlage> _gene;

    /// <summary>Startwert jedes Reglers ist die Mitte des Volkes (<c>gen.Grenzen(volk).Mittel</c>), der erste Kopf der Standard.</summary>
    public EditorWahl(Volk volk, Geschlecht geschlecht)
    {
        _gene = Kopfkatalog.Editorgene(Erbgutvorlage.Standard);
        Kopf = Kopfkatalog.KoepfeFuer(volk, geschlecht).FirstOrDefault()?.Kennung ?? 0;
        foreach (var gen in _gene) Werte[gen.Kennung] = gen.Grenzen(volk).Mittel;
    }

    public int Kopf { get; set; }

    /// <summary>Gen-Kennung → sichtbarer Wert 0–255.</summary>
    public Dictionary<string, int> Werte { get; } = new(StringComparer.Ordinal);

    /// <summary>Gesetzt = Schalter „Alle Farben erlauben“ an: die freie Hautfarbe ersetzt die Hautgene.</summary>
    public Hautfarbe? FreieHaut { get; set; }

    /// <summary>Alle Gene in der Reihenfolge der Vorlage, für <c>NeuePartie.Gene</c>.</summary>
    public IReadOnlyList<Genwert> Gene => _gene.Select(g => new Genwert(g.Kennung, Werte[g.Kennung])).ToList();

    public string? Fehler(Volk volk, Geschlecht geschlecht) =>
        Kopfkatalog.Verboten(Erbgutvorlage.Standard, volk, geschlecht, Kopf == 0 ? null : Kopf, Gene, FreieHaut);
}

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
