using Reichsgilde;

/// <summary>
/// Im Hintergrund laden nur Bilder und Klänge (Vorladeregel.cs). Laden Modelle dort, kann das Spiel beim ersten Start für immer stehen – darum prüft der
/// zweite Test auch, dass niemand Godots Hintergrundladen an der Regel vorbei benutzt.
/// </summary>
static class VorladeregelTests
{
    /// <summary>Wer Godots Hintergrundladen selbst aufrufen darf: Vorladen (fragt die Regel) und die Umgebungsklänge (laden nur Klänge).</summary>
    static readonly string[] Erlaubt = { "Vorladen.cs", "KlangUmgebung.cs" };

    static string Skripte() => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "..", "scripts"));

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Vorladen: Bilder und Klänge dürfen in den Hintergrund, Modelle, Szenen, Stoffe und Shader nicht", () =>
        {
            foreach (var gut in new[] { "res://assets/texturen/boden/boden_farbe_hoehe.webp", "res://assets/oberflaeche/waren/brot.PNG", "res://assets/audio/umgebung/markt.ogg" })
                Pruefe.Wahr(Vorladeregel.ImHintergrund(gut), gut);
            foreach (var schlecht in new[] { "res://assets/modelle/gebaeude/koelner_dom.glb", "res://scenes/Hauptszene.tscn", "res://a.scn", "res://a.tres", "res://a.res", "res://a.material", "res://a.gdshader", "res://glb" })
                Pruefe.Wahr(!Vorladeregel.ImHintergrund(schlecht), schlecht);
        }),
        ("Vorladen: kein Skript lädt an der Regel vorbei im Hintergrund", () =>
        {
            var dateien = Directory.GetFiles(Skripte(), "*.cs");
            Pruefe.Wahr(dateien.Length > 100, "Skripte gefunden");
            foreach (var datei in dateien.Where(d => !Erlaubt.Contains(Path.GetFileName(d))))
                foreach (var zeile in File.ReadLines(datei).Where(z => !z.TrimStart().StartsWith("//")))
                    Pruefe.Wahr(!zeile.Contains("LoadThreadedRequest("), $"{Path.GetFileName(datei)} lädt selbst im Hintergrund, bitte über Vorladen.Anfordern: {zeile.Trim()}");
        }),
    };
}
