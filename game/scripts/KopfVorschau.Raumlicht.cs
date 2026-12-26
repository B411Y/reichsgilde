using Godot;

namespace Reichsgilde;

/// <summary>Das Raumlicht der Büste in der Leiste (<see cref="Portraetlicht"/>). Der Charaktereditor behält sein gleichmäßiges Licht: Er ruft das nicht auf.</summary>
public partial class KopfVorschau
{
    private SpotLight3D? _kerze;
    private DirectionalLight3D? _fensterlicht, _augenlicht;
    private Portraetlicht.Stimmung? _stimmung;
    private float _helle = 1;
    /// <summary>Netz-Ebene der Augäpfel: Nur sie trifft das kleine Licht für den Lichtpunkt.</summary>
    private const uint Augenebene = 4;
    private Node3D? _leuchter;
        private ShaderMaterial? _leuchterStoff, _flammeStoff;
    private double _brennt;
    private bool _raumlichtAn;

    internal void RaumlichtAnlegen()
    {
        _fenster.PositionalShadowAtlasSize = Portraetlicht.SchattenKante;
        _fenster.PositionalShadowAtlasQuad0 = Viewport.PositionalShadowAtlasQuadrantSubdiv.Subdiv1;
        _kerze = new SpotLight3D
        {
            LightColor = Farbe(Portraetlicht.KerzeTon),
            SpotRange = Portraetlicht.KerzeReichweite,
            SpotAngle = Portraetlicht.KerzeKegel,
            SpotAttenuation = 0,
            SpotAngleAttenuation = 0.3f,
            LightSpecular = 0.3f,
            ShadowEnabled = true,
            ShadowBlur = Portraetlicht.SchattenWeichheit,
            ShadowBias = 0.02f,
            ShadowNormalBias = 1f,
            LightCullMask = ~2u, // der Leuchter rechnet sein Licht selbst (WuerfelFormen)
        };
        _fensterlicht = new DirectionalLight3D();
        // Von vorn leicht links oben: ein Lichtpunkt je Auge, auch nachts
        _augenlicht = new DirectionalLight3D { RotationDegrees = new Vector3(-12, -14, 0), LightSpecular = Portraetlicht.AugenGlanz, LightCullMask = Augenebene };
        _leuchter = new Node3D { Name = "Leuchter" };
        var fuss = WuerfelFormen.Kerze(out _leuchterStoff);
        _leuchterStoff.SetShaderParameter("leuchter_licht", Portraetlicht.LeuchterEigenlicht);
        var flamme = WuerfelFormen.Flamme(out _flammeStoff);
        flamme.Position = new Vector3(0, WuerfelModell.KerzeHoehe, 0);
        _leuchter.AddChild(fuss);
        _leuchter.AddChild(flamme);
        _fenster.AddChild(_kerze);
        _fenster.AddChild(_fensterlicht);
        _fenster.AddChild(_augenlicht);
        _kamera.AddChild(_leuchter); // fest im Bild, auch wenn der Ausschnitt nach einem Frisurwechsel weiter wird
        RaumlichtSetzen(!OS.GetCmdlineUserArgs().Contains("--portraetlicht=0"));
    }

    /// <summary>An: Kerze und Fenster. Aus: das gleichmäßige Licht des Editors (nur zum Vergleichen und Messen).</summary>
    internal void RaumlichtSetzen(bool an)
    {
        if (_kerze is null) return;
        _raumlichtAn = an;
        _kerze.Visible = _fensterlicht!.Visible = _augenlicht!.Visible = _leuchter!.Visible = an;
        foreach (var licht in _gleichmaessig) licht.Visible = !an;
        _umwelt.AmbientLightColor = EditorStil.Farbe("umgebung");
        _umwelt.AmbientLightEnergy = 1f;
        HornhautSetzen();
        _stimmung = null;
        RaumlichtSchritt(0);
    }

    private readonly List<(MeshInstance3D Netz, int Flaeche, Material Glatt)> _hornhaut = [];

    /// <summary>Beim Laden eines Kopfs, je Augennetz: die Ebene für das Augenlicht und eine glattere Hornhaut, damit dort ein kleiner Lichtpunkt sitzt.</summary>
    private void AugeBinden(MeshInstance3D netz)
    {
        netz.Layers |= Augenebene;
        if (_kerze is null) return;
        for (var i = 0; i < netz.Mesh.GetSurfaceCount(); i++)
            if (netz.GetActiveMaterial(i) is BaseMaterial3D stoff && stoff.ResourceName.Contains("Hornhaut", StringComparison.Ordinal))
            {
                var glatt = (BaseMaterial3D)stoff.Duplicate();
                glatt.Roughness = Portraetlicht.HornhautRauheit;
                _hornhaut.Add((netz, i, glatt));
            }
        HornhautSetzen();
    }

    private void HornhautSetzen()
    {
        _hornhaut.RemoveAll(h => !IsInstanceValid(h.Netz) || h.Netz.IsQueuedForDeletion());
        foreach (var (netz, flaeche, glatt) in _hornhaut) netz.SetSurfaceOverrideMaterial(flaeche, _raumlichtAn ? glatt : null);
    }

    private void RaumlichtSchritt(double delta)
    {
        if (_kerze is null || !_raumlichtAn) return;
        var ziel = Portraetlicht.Jetzt;
        var licht = _stimmung is { } alt ? Portraetlicht.Mischen(alt, ziel, 1 - Mathf.Exp(-(float)delta * Portraetlicht.Nachziehen)) : ziel;
        _stimmung = licht;
        // Dieselbe Flamme wie am Würfeltisch: ruhig, und sie brennt auch bei Pause weiter. In „Niedrig“ steht sie still, wie die gemalten Porträts.
        if (PortraetAnzeige.Kerzenlicht) _brennt += delta;
        var f = WuerfelModell.Flamme(_brennt);

        _helle = f.Helle;

        _umwelt.AmbientLightColor = Farbe(licht.UmgebungTon);
        _umwelt.AmbientLightEnergy = licht.Umgebung;
        _fensterlicht!.LightColor = Farbe(licht.FensterTon);
        _fensterlicht.LightEnergy = licht.Fenster;
        _fensterlicht.RotationDegrees = new Vector3(-Portraetlicht.FensterHoch, licht.FensterSeite, 0);
        _augenlicht!.LightEnergy = licht.Augen;

        var bildhoehe = _kamera.Size;
        var gesicht = new Vector3(_kamera.Position.X, _kamera.Position.Y + 0.1f * bildhoehe, 0);
        var (seite, hoch) = (Mathf.DegToRad(Portraetlicht.KerzeSeite), Mathf.DegToRad(Portraetlicht.KerzeHoch));
        var ort = gesicht + new Vector3(-Mathf.Sin(seite) * Mathf.Cos(hoch), Mathf.Sin(hoch), Mathf.Cos(seite) * Mathf.Cos(hoch)) * Portraetlicht.KerzeAbstand
            + new Vector3(f.X, f.Z, 0) * Portraetlicht.KerzeWandern;
        _kerze.Transform = new Transform3D(Basis.LookingAt(gesicht - ort), ort);
        _kerze.LightEnergy = licht.Kerze * f.Helle;

        var massstab = Portraetlicht.LeuchterHoehe * bildhoehe / (WuerfelModell.KerzeHoehe + WuerfelModell.FlammeHoehe);
        _leuchter!.Scale = Vector3.One * massstab;
        // Weit vor der Person (die Kamera zeichnet ohne Fluchtpunkt, der Abstand ändert die Größe nicht)
        _leuchter.Position = new Vector3(Portraetlicht.LeuchterX * bildhoehe, Portraetlicht.LeuchterFuss * bildhoehe, 0.35f - _kamera.Position.Z);
        _flammeStoff!.SetShaderParameter("neigung", new Vector2(f.X, f.Z));
        _flammeStoff.SetShaderParameter("hoehe", WuerfelModell.FlammeHoehe * f.Hoehe);
        _flammeStoff.SetShaderParameter("helle", f.Helle);
        // Ohne Baum gerechnet (beim Anlegen): Kamera und Leuchter sind nicht gedreht
        _leuchterStoff!.SetShaderParameter("flamme", _kamera.Position + _leuchter.Position + Vector3.Up * ((WuerfelModell.KerzeHoehe + 0.5f * WuerfelModell.FlammeHoehe) * massstab));
        _leuchterStoff.SetShaderParameter("helle", f.Helle);
    }

    /// <summary>Für die gemalte Wand hinter der Büste (<see cref="PortraetAnzeige"/>): ihr Farbton und der Schein der Kerze; null ohne Raumlicht.</summary>
    internal (Color Wand, Color Schein)? Wandlicht => _raumlichtAn && _stimmung is { } s
        ? (Farbe(s.Wand), Farbe(Portraetlicht.ScheinTon) with { A = s.Schein * _helle })
        : null;

    private static Color Farbe(Portraetlicht.Ton t) => new(t.R, t.G, t.B);
}
