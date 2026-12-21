using Godot;

namespace Reichsgilde;

public partial class Stadtansicht
{
    private static readonly bool S3Erlaubt = Wasserarten.Startoption("s3") != "aus";
    private bool _s3VergleichAn = true;

    private void StubenStellen(ShaderMaterial stoff)
    {
        var stufe = !S3Erlaubt || !_s3VergleichAn ? 0 : Fenster.AktuelleVoreinstellung switch
        {
            Voreinstellung.Niedrig or Voreinstellung.Mittel => 0,
            Voreinstellung.Ultra => 2,
            _ => 1,
        };
        stoff.SetShaderParameter("s3_stufe", stufe);
        if (stufe > 0)
            stoff.SetShaderParameter("s3_atlas", Vorladen.Laden<TextureLayered>("res://assets/texturen/modelle/modelle_farbe_hoehe.webp"));
    }

    private void StubenAktualisieren()
    {
        if (_fensterStoffe.TryGetValue(Fenstergruppe.Wohnen, out var stoff)) StubenStellen(stoff);
    }

    public void S3Blick(float x, float z, float zoom, float stunde)
    {
        KameraSetzen(x, z, zoom);
        LichtUhrVorgeben(stunde);
    }

    public void S3Vergleich(bool an, float anteil)
    {
        _s3VergleichAn = an;
        StubenAktualisieren();
    }
}
