using System.Text.Json;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;

/// <summary>Haar H3: Die Bartdaten der Darstellung (<c>game/daten/haar_baerte.json</c>) passen zum Bartkatalog des Kerns und liegen vollständig da (liest Dateien; Godot läuft in den Tests nicht).</summary>
static class HaarBartDatenTests
{
    static string Spielordner()
    {
        var d = AppContext.BaseDirectory;
        while (d is not null && !Directory.Exists(Path.Combine(d, "game", "assets"))) d = Path.GetDirectoryName(d);
        return Path.Combine(d ?? ".", "game");
    }

    static string Pfad(string res) => Path.Combine(Spielordner(), res.Replace("res://", "").Replace('/', Path.DirectorySeparatorChar));

    static readonly string[] Teile = { "haupt", "uebergang", "schnauzer", "wange", "kinn", "kotelette" };

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Bartdaten: jede Kennung steht im Bartkatalog des Kerns, kein Elb hat Bartdaten", () =>
        {
            using var d = JsonDocument.Parse(File.ReadAllText(Path.Combine(Spielordner(), "daten", "haar_baerte.json")));
            var koepfe = JsonDocument.Parse(File.ReadAllText(Path.Combine(Spielordner(), "daten", "editor_koepfe.json"))).RootElement.GetProperty("koepfe")
                .EnumerateArray().Select(k => k.GetProperty("kopf").GetString()!).ToHashSet();
            foreach (var kopf in d.RootElement.GetProperty("koepfe").EnumerateObject())
            {
                Pruefe.Wahr(koepfe.Contains(kopf.Name), $"Kopf {kopf.Name} steht in editor_koepfe.json");
                Pruefe.Wahr(!kopf.Name.StartsWith("elb", StringComparison.Ordinal), "Elben tragen nie Bart");
                foreach (var bart in kopf.Value.GetProperty("baerte").EnumerateObject())
                    Pruefe.Wahr(Bartkatalog.Bart(bart.Name) is not null, $"Bart {bart.Name} steht in Bartkatalog.Baerte");
            }
        }),
        ("Bartdaten: alle Dateien eines Barts sind da (je Teil .tfx und .tfxbone gepackt, Decal, Kopfdaten, Hülle)", () =>
        {
            using var d = JsonDocument.Parse(File.ReadAllText(Path.Combine(Spielordner(), "daten", "haar_baerte.json")));
            foreach (var kopf in d.RootElement.GetProperty("koepfe").EnumerateObject())
            {
                var ordner = kopf.Value.GetProperty("ordner").GetString()!;
                bool zwergin = kopf.Name.StartsWith("zwerg_w", StringComparison.Ordinal);
                foreach (var feld in zwergin ? new[] { "kopfdaten" } : new[] { "kopfdaten", "huelle" })
                    Pruefe.Wahr(File.Exists(Pfad(ordner + kopf.Value.GetProperty(feld).GetString() + ".gz")), $"{kopf.Name}: {feld}");
                foreach (var feld in zwergin ? new[] { "lippenabstand" } : new[] { "knochen", "lippenabstand", "zopf_modell" })
                    Pruefe.Wahr(File.Exists(Pfad(ordner + kopf.Value.GetProperty(feld).GetString())), $"{kopf.Name}: {feld}");
                foreach (var bart in kopf.Value.GetProperty("baerte").EnumerateObject())
                {
                    var muster = bart.Value.GetProperty("dateimuster").GetString()!;
                    foreach (var teil in zwergin ? new[] { "haupt" } : Teile)
                    {
                        var tfx = muster.Replace("{teil}", teil);
                        if (zwergin)
                            Pruefe.Wahr(File.Exists(Pfad(ordner + tfx.Replace(".tfx", ".anker") + ".gz")), bart.Name);
                        Pruefe.Wahr(File.Exists(Pfad(ordner + tfx + ".gz")), $"{bart.Name}: {tfx}");
                        Pruefe.Wahr(File.Exists(Pfad(ordner + tfx.Replace(".tfx", ".tfxbone") + ".gz")), $"{bart.Name}: {teil} tfxbone");
                    }
                    Pruefe.Wahr(File.Exists(Pfad(ordner + bart.Value.GetProperty("decal").GetString())), $"{bart.Name}: Decal");
                    if (bart.Value.TryGetProperty("physik", out var ph)) Pruefe.Wahr(File.Exists(Pfad(ordner + ph.GetString())), $"{bart.Name}: Physik");
                }
            }
        }),
        ("Haar-Shader: keine Byte-Order-Marke mitten im Text (Godot übersetzt den Shader sonst nicht, die Fläche bleibt weiß)", () =>
        {
            foreach (var datei in Directory.GetFiles(Path.Combine(Spielordner(), "assets", "shader"), "haar_*.gdshader"))
            {
                var b = File.ReadAllBytes(datei);
                var bom = 0;
                for (var i = 0; i + 2 < b.Length; i++) if (b[i] == 0xEF && b[i + 1] == 0xBB && b[i + 2] == 0xBF) bom++;
                Pruefe.Wahr(bom == 0, Path.GetFileName(datei) + ": keine Byte-Order-Marke");
            }
        }),
        ("Bartdaten: Export nimmt die gepackten Dateien und die JSON-Dateien der Bartordner mit", () =>
        {
            var presets = File.ReadAllText(Path.Combine(Spielordner(), "export_presets.cfg"));
            Pruefe.Wahr(presets.Split('\n').Count(z => z.StartsWith("include_filter") && z.Contains("figuren/baerte/*/*.gz") && z.Contains("figuren/baerte/*/*.json")) == 2, "beide Voreinstellungen");
        }),
    };
}
