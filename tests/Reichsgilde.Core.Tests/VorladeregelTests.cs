using Reichsgilde;

/// <summary>
/// Im Hintergrund laden nur Bilder und Klänge (Vorladeregel.cs). Laden Modelle dort, kann das Spiel beim ersten Start für immer stehen – darum prüft der
/// zweite Test auch, dass es für das Laden im Hintergrund nur eine Stelle gibt.
/// </summary>
static class VorladeregelTests
{
    static string Spiel() => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, ".."));

    /// <summary>Die Zeilen eines Skripts, die Godots Hintergrundladen anfassen (ohne Kommentare).</summary>
    static List<string> Zeilen(string datei) => File.ReadLines(datei).Select(z => z.Trim())
        .Where(z => !z.StartsWith("//") && !z.StartsWith("#") && (z.Contains("LoadThreaded") || z.Contains("load_threaded"))).ToList();

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Vorladen: Bilder und Klänge dürfen in den Hintergrund, Modelle, Szenen, Stoffe und Shader nicht", () =>
        {
            foreach (var gut in new[] { "res://assets/texturen/boden/boden_farbe_hoehe.webp", "res://assets/oberflaeche/waren/brot.PNG", "res://assets/audio/umgebung/markt.ogg" })
                Pruefe.Wahr(Vorladeregel.ImHintergrund(gut), gut);
            foreach (var schlecht in new[] { "res://assets/modelle/gebaeude/koelner_dom.glb", "res://scenes/Hauptszene.tscn", "res://a.scn", "res://a.tres", "res://a.res", "res://a.material", "res://a.gdshader", "res://glb" })
                Pruefe.Wahr(!Vorladeregel.ImHintergrund(schlecht), schlecht);
        }),
        ("Vorladen: nur Vorladen.cs lädt im Hintergrund, und nur, was die Regel erlaubt", () =>
        {
            var skripte = new[] { "*.cs", "*.gd" }.SelectMany(m => Directory.EnumerateFiles(Spiel(), m, SearchOption.AllDirectories))
                .Where(d => !d.Contains(Path.DirectorySeparatorChar + ".godot" + Path.DirectorySeparatorChar)).ToList();
            Pruefe.Wahr(skripte.Count > 100, "Skripte gefunden");
            foreach (var datei in skripte.Where(d => Path.GetFileName(d) != "Vorladen.cs"))
                foreach (var zeile in Zeilen(datei))
                    throw new Exception($"{Path.GetFileName(datei)} lädt selbst im Hintergrund, bitte über Vorladen.Anfordern: {zeile}");
            var vorladen = skripte.Single(d => Path.GetFileName(d) == "Vorladen.cs");
            Pruefe.Gleich(1, Zeilen(vorladen).Count(z => z.Contains("LoadThreadedRequest(")), "Anforderungen in Vorladen.cs");
            Pruefe.Wahr(File.ReadAllText(vorladen).Contains("if (!Vorladeregel.ImHintergrund(pfad))"), "Vorladen.cs fragt die Regel");
        }),
    };
}
