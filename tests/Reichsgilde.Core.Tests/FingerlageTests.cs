using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.RegularExpressions;

/// <summary>
/// Regel für Finger: Bewegungen dürfen sie nur drehen. Ihr Ort kommt aus der Ruhelage des Körpers, denn jedes Volk hat andere Fingerlängen.
/// Fremde Orte verzerren die Hand um bis zu 41 mm.
/// </summary>
static class FingerlageTests
{
    private static readonly string Figuren = Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "..", "assets", "modelle", "figuren");
    private static readonly Regex Finger = new("^(thumb|index|middle|ring|pinky)_");

    private sealed record Spur(string Clip, string Knochen, Vector3 Ruhe, Vector3[] Orte);

    // Alle Ortsspuren der Finger in den Bewegungen einer Datei, dazu die Zahl ihrer Drehspuren.
    private static (List<Spur> Orte, int Drehungen) Lesen(string pfad)
    {
        var roh = File.ReadAllBytes(pfad);
        int laenge = BitConverter.ToInt32(roh, 12);
        using var dokument = JsonDocument.Parse(new ReadOnlyMemory<byte>(roh, 20, laenge));
        var d = dokument.RootElement;
        int bin = 28 + laenge;
        Vector3[] Feld(int nummer)
        {
            var a = d.GetProperty("accessors")[nummer];
            var v = d.GetProperty("bufferViews")[a.GetProperty("bufferView").GetInt32()];
            int Ab(JsonElement e) => e.TryGetProperty("byteOffset", out var o) ? o.GetInt32() : 0;
            return MemoryMarshal.Cast<byte, Vector3>(roh.AsSpan(bin + Ab(v) + Ab(a), a.GetProperty("count").GetInt32() * 12)).ToArray();
        }
        var orte = new List<Spur>();
        int drehungen = 0;
        if (d.TryGetProperty("animations", out var clips))
            foreach (var clip in clips.EnumerateArray())
                foreach (var kanal in clip.GetProperty("channels").EnumerateArray())
                {
                    var ziel = kanal.GetProperty("target");
                    var knoten = d.GetProperty("nodes")[ziel.GetProperty("node").GetInt32()];
                    string name = knoten.GetProperty("name").GetString()!;
                    if (!Finger.IsMatch(name)) continue;
                    if (ziel.GetProperty("path").GetString() == "rotation") drehungen++;
                    if (ziel.GetProperty("path").GetString() != "translation") continue;
                    var t = knoten.TryGetProperty("translation", out var r) ? r.EnumerateArray().Select(x => x.GetSingle()).ToArray() : [0, 0, 0];
                    orte.Add(new(clip.GetProperty("name").GetString()!, name, new(t[0], t[1], t[2]),
                        Feld(clip.GetProperty("samplers")[kanal.GetProperty("sampler").GetInt32()].GetProperty("output").GetInt32())));
                }
        return (orte, drehungen);
    }

    public static IEnumerable<(string, Action)> Alle() =>
    [
        ("Finger: im eigenen Gang jedes Stadtkörpers sitzen sie genau wie in der Ruhelage", () =>
        {
            foreach (string id in new[] { "m_m1", "m_w1", "z_m1", "z_w1", "e_m1", "e_w1", "h_m1", "h_w1" })
            {
                var (orte, drehungen) = Lesen(Path.Combine(Figuren, "koerper", id + ".glb"));
                Pruefe.Wahr(drehungen > 0, $"{id}: keine Drehspur an den Fingern gefunden");
                foreach (var s in orte)
                {
                    float weit = s.Orte.Max(o => Vector3.Distance(o, s.Ruhe));
                    Pruefe.Wahr(weit < .0005f, $"{id}, {s.Clip}, {s.Knochen}: Fingerort {weit * 1000:F1} mm neben der Ruhelage, die Bewegung gehört zu einem anderen Körper");
                }
            }
        }),
        ("Finger: gemeinsame Bewegungen drehen sie nur, ohne Orte", () =>
        {
            string ordner = Path.Combine(Figuren, "bewegungen");
            if (!Directory.Exists(ordner)) return; // die Raumhaltungen kommen mit der Wohnstube
            foreach (string datei in Directory.GetFiles(ordner, "*.glb").Order(StringComparer.Ordinal))
                Pruefe.Wahr(Lesen(datei).Orte.Count == 0, $"{Path.GetFileName(datei)}: Ortsspur an einem Finger, sie verzerrt die Hände anderer Völker");
        }),
    ];
}
