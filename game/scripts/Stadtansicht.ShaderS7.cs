using Godot;

namespace Reichsgilde;

public partial class Stadtansicht
{
    private static readonly string? S7Probe = Wasserarten.Startoption("s7");
    private static readonly bool S7Vergleich = Wasserarten.Startoption("s7vergleich") == "1";
    private bool _s7VergleichAus;
    private float _s7Schnee = -1f;
    private bool S7An => Fenster.AktuelleBodenqualitaet != Bodenqualitaet.Niedrig && S7Probe != "aus" && !_s7VergleichAus;

    // Bei Lithi liefert der Shader auch ohne Bodenübergang und Auflage den Gesteinston.
    private bool StreufelsShaderAn => LithiFelsen || _felsrandAn || S7An;

    private void StreufelsShaderSetzen()
    {
        foreach (var (teil, stoff) in _streufelsen)
            if (IsInstanceValid(teil)) teil.MaterialOverride = StreufelsShaderAn ? stoff : null;
    }

    private void ShaderS7Setzen()
    {
        StreufelsShaderSetzen();
        ShaderS7DeckeSetzen();
    }

    // Beim Laden die aktuelle Lage übernehmen. Danach folgt die Auflage demselben Ziel wie der Boden,
    // auch bei einem Sprung der Spieluhr. Vier Sekunden Zeitkonstante beim Wachsen, sechs beim Tauen.
    private void ShaderS7Nachfuehren(float ziel, double delta)
    {
        ziel = Mathf.Clamp(ziel, 0f, 1f);
        var dauer = ziel > _s7Schnee ? 4f : 6f;
        _s7Schnee = _s7Schnee < 0f ? ziel : Mathf.Lerp(_s7Schnee, ziel, 1f - Mathf.Exp(-(float)delta / dauer));
        if (ziel == 0f && _s7Schnee < 0.002f) _s7Schnee = 0f;
        ShaderS7DeckeSetzen();
    }

    private void ShaderS7DeckeSetzen() =>
        WetterGlobal("s7_decke", !S7An ? -1f : S7Probe switch { "moos" => 0f, "schnee" => 1f, _ => Mathf.Max(_s7Schnee, 0f) });
}
