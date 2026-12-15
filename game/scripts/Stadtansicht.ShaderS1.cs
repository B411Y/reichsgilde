using Godot;

namespace Reichsgilde;

public partial class Stadtansicht
{
    // Die Stufe „Boden“ bleibt auch unter „Eigene“ eindeutig. Niedrig und Mittel behalten
    // die einfacheren Materialien und die bisherige Windbewegung.
    private static readonly string? S1Vergleich = Wasserarten.Startoption("s1vergleich");
    private readonly List<(MultiMeshInstance3D Teil, ShaderMaterial Stoff)> _streufelsen = new();
    private bool _felsrandAn;

    private void ShaderS1Setzen(string? vergleich)
    {
        var hoch = Fenster.AktuelleBodenqualitaet == Bodenqualitaet.Hoch;
        // X Hex, Y Obergrenze des Felsrands in Metern, Z Wind. Der Vergleich nimmt jeweils
        // nur einen Teil heraus, ohne die restlichen Regler, die Grasmenge oder die Kamera zu ändern.
        var werte = !hoch || vergleich == "aus" ? Vector3.Zero : new Vector3(
            vergleich == "hex" ? 0f : 1f,
            vergleich switch { "fels" => 0f, "alt" => 0.46f, _ => 0.18f },
            vergleich == "wind" ? 0f : 1f);
        RenderingServer.GlobalShaderParameterSet("s1_effekte", werte);
        var vorher = StreufelsShaderAn;
        _felsrandAn = werte.Y > 0f;
        if (vorher != StreufelsShaderAn) StreufelsShaderSetzen();
        if (_felsrandAn && _felsBodenBild is null && _felsGelaendeBild is not null) FelsBodenBauen();
    }
}
