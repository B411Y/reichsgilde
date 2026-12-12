/// <summary>Haar H1: Die Haar-Shader nehmen die Haarfarbe je Figur als Instanzparameter, nie global (liest den Text; Godot läuft in den Tests nicht).</summary>
static class HaarShaderTests
{
    static string Spielordner()
    {
        var d = AppContext.BaseDirectory;
        while (d is not null && !Directory.Exists(Path.Combine(d, "game", "assets"))) d = Path.GetDirectoryName(d);
        return Path.Combine(d ?? ".", "game");
    }

    static readonly string[] Mit = { "haar_strand", "haar_strand_sb", "haar_decal", "haar_zopf", "haar_zopf_strang", "haar_zopf_kern" };
    static readonly string[] Ohne = { "haar_zopf_leder", "haar_mundraum" };

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Haar-Shader: haarfarbe ist ein Instanzparameter (linear), kein globaler Parameter", () =>
        {
            foreach (var n in Mit)
            {
                var s = File.ReadAllText(Path.Combine(Spielordner(), "assets", "shader", n + ".gdshader"));
                Pruefe.Wahr(s.Contains("instance uniform vec4 haarfarbe"), n + ": Instanzparameter haarfarbe");
                Pruefe.Wahr(!s.Contains("global uniform"), n + ": kein globaler Parameter");
            }
            foreach (var n in Ohne)
                Pruefe.Wahr(!File.ReadAllText(Path.Combine(Spielordner(), "assets", "shader", n + ".gdshader")).Contains("global uniform"), n + ": kein globaler Parameter");
        }),
        ("Haar-Shader: Schalter für den Farbverlauf der Menschenbärte, Spiel setzt die Farbe über HaarFarbe.Setzen", () =>
        {
            var s = File.ReadAllText(Path.Combine(Spielordner(), "assets", "shader", "haar_strand.gdshader"));
            Pruefe.Wahr(s.Contains("uniform float verlauf_an") && s.Contains("wurzel_mult") && s.Contains("band_n"), "ein Shader für Zwergen- und Menschenbart");
            var code = File.ReadAllText(Path.Combine(Spielordner(), "scripts", "HaarFarbe.cs"));
            Pruefe.Wahr(code.Contains("SetInstanceShaderParameter(Parameter") && code.Contains("SrgbToLinear"), "Instanzparameter, linear");
        }),
    };
}
