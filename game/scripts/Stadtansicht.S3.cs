using Godot;

namespace Reichsgilde;

public partial class Stadtansicht
{
    private static readonly bool S3Erlaubt = Wasserarten.Startoption("s3") != "aus";
    private bool _s3VergleichAn = true;

    private int StubenStufe => !S3Erlaubt || !_s3VergleichAn ? 0 : Fenster.AktuelleVoreinstellung switch
        {
            Voreinstellung.Niedrig or Voreinstellung.Mittel => 0,
            Voreinstellung.Ultra => 2,
            _ => 1,
        };

    private void StubenStellen(ShaderMaterial stoff)
    {
        var stufe = StubenStufe;
        stoff.SetShaderParameter("s3_stufe", stufe);
        if (stufe > 0)
            stoff.SetShaderParameter("s3_atlas", Vorladen.Laden<TextureLayered>("res://assets/texturen/modelle/modelle_farbe_hoehe.webp"));
    }

    private void StubenAktualisieren()
    {
        if (_fensterStoffe.TryGetValue(Fenstergruppe.Wohnen, out var stoff)) StubenStellen(stoff);
        if (_s3Dom is { } dom) FensterMaterialSetzen(dom);
    }

    // Nur das Kölner Außenmodell. Beim Stufenwechsel und zur Messe dieselben Flächen
    // wie beim gewöhnlichen Fensterlicht umschalten. Die begehbare Halle bleibt getrennt.
    private ModellInstanz? _s3Dom;
    private ShaderMaterial? _s3Domglas;
    private float _s3Dunkel = -1;

    private void FensterMaterialSetzen(ModellInstanz modell)
    {
        var stoff = FensterStoff(modell.Gruppe);
        if (ReferenceEquals(modell, _s3Dom) && StubenStufe > 0 && Fenster.AktuelleVoreinstellung != Voreinstellung.Eigene)
        {
            _s3Domglas ??= new ShaderMaterial
            {
                Shader = GD.Load<Shader>("res://assets/shader/domfenster.gdshader"),
                ResourceName = "Domfenster",
            };
            stoff = _s3Domglas;
            stoff.SetShaderParameter("messe", modell.Gruppe == Fenstergruppe.Messe);
            DomfensterLicht();
        }
        foreach (var (teil, flaeche) in modell.Fenster) teil.SetSurfaceOverrideMaterial(flaeche, stoff);
    }

    private void DomfensterLicht()
    {
        if (_s3Domglas is null || Mathf.Abs(_s3Dunkel - _fensterLicht) < 0.002f) return;
        _s3Dunkel = _fensterLicht;
        _s3Domglas.SetShaderParameter("dunkel", _s3Dunkel);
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
