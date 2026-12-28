using Reichsgilde;

/// <summary>
/// Im Hintergrund laden nur Bilder und Klänge (Vorladeregel.cs). Laden Modelle dort, kann das Spiel beim ersten Start für immer stehen – darum prüft der
/// zweite Test auch, dass es für das Laden im Hintergrund nur eine Stelle gibt.
/// </summary>
static class VorladeregelTests
{
    static string Spiel() => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, ".."));

    /// <summary>Godots Hintergrundladen und seine Arbeitsfäden: Auch wer dort selbst ein Modell lädt, tappt in dieselbe Falle.</summary>
    static readonly string[] Verdacht = { "LoadThreaded", "load_threaded", "WorkerThreadPool" };

    /// <summary>
    /// Die einzige Ausnahme, nur in Fenster.Beenden.cs und nur genau diese Aufrufe: Beim Beenden reiht das Spiel leere Aufträge ein, um zu sehen, ob die
    /// Schlange ruhig ist (Schlangenende.cs). Sie selbst laden nichts.
    /// </summary>
    static readonly string[] BeimBeenden =
    {
        "tun => WorkerThreadPool.AddTask(Callable.From(tun), highPriority: false, \"Beenden\"),",
        "WorkerThreadPool.IsTaskCompleted,",
        "if (WorkerThreadPool.WaitForTaskCompletion(kennung) is not Error.Ok",
    };

    /// <summary>Die Zeilen eines Skripts mit einem dieser Wörter (ohne Kommentare).</summary>
    static List<string> Zeilen(string datei) => File.ReadLines(datei).Select(z => z.Trim())
        .Where(z => !z.StartsWith("//") && !z.StartsWith("#") && Verdacht.Any(z.Contains)).ToList();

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
                foreach (var zeile in Zeilen(datei).Where(z => Path.GetFileName(datei) != "Fenster.Beenden.cs" || !BeimBeenden.Any(z.StartsWith)))
                    throw new Exception($"{Path.GetFileName(datei)} nutzt Godots Arbeitsfäden selbst, bitte über Vorladen.Anfordern: {zeile}");
            var vorladen = skripte.Single(d => Path.GetFileName(d) == "Vorladen.cs");
            Pruefe.Gleich(1, Zeilen(vorladen).Count(z => z.Contains("LoadThreadedRequest(")), "Anforderungen in Vorladen.cs");
            Pruefe.Wahr(File.ReadAllText(vorladen).Contains("if (!Vorladeregel.ImHintergrund(pfad))"), "Vorladen.cs fragt die Regel");
        }),
        ("Vorladen: die Neubau-Texturen der Listen gibt es wirklich (ein Tippfehler fiele sonst still weg)", () =>
        {
            var namen = System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(Path.Combine(Spiel(), "scripts", "Vorladen.cs")), "Neubau \\+ \"([^\"]+)\"")
                .Select(t => t.Groups[1].Value).ToList();
            Pruefe.Wahr(namen.Contains("dom_trim_albedo.png") && namen.Contains("dom_innen_ao_atlas.png"), "Blätter des Doms stehen im Vorladen");
            foreach (var name in namen)
                Pruefe.Wahr(File.Exists(Path.Combine(Spiel(), "assets", "texturen", "neubau", name)), name);
        }),
    };
}
