using Godot;

namespace Reichsgilde;

/// <summary>Das Raumlicht der Büste in der Leiste (<see cref="Portraetlicht"/>). Der Charaktereditor behält sein gleichmäßiges Licht: Er ruft das nicht auf.</summary>
public partial class KopfVorschau
{
    private SpotLight3D? _kerze;
    private DirectionalLight3D? _fensterlicht, _augenlicht;
    private Portraetlicht.Stimmung? _stimmung;
    private float _helle = 1;
    private bool _flackert;
    private double _pruefen;
    private ulong _letztesBild;
    private (float Groesse, Vector3 Ort) _rahmen;
    private Vector3 _flammenort; // Mitte der sichtbaren Flamme in der Welt: dort sitzt die Lichtquelle
    private float _massstab;
    /// <summary>Netz-Ebene der Augäpfel: Nur sie trifft das kleine Licht für den Lichtpunkt.</summary>
    private const uint Augenebene = 4;
    private Node3D? _leuchter;
    private ShaderMaterial? _leuchterStoff, _flammeStoff;
    private double _brennt;
    private bool _raumlichtAn;

    /// <summary>Die gemalte Wand hinter der Büste folgt jedem Lichtschritt (<see cref="PortraetAnzeige"/>).</summary>
    internal Action<(Color Wand, Color Schein)?>? WandGeaendert;
    internal bool HatRaumlicht => _raumlichtAn;

    // Nur für Prüfläufe: Flamme zu einem festen Zeitpunkt, Kerze oder Fenster einzeln.
    internal static double? ProbeFlamme;
    internal static (bool Kerze, bool Fenster) ProbeLichter = (true, true);
    internal static bool ProbeOhneSchatten;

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
            ShadowEnabled = !ProbeOhneSchatten,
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
        RaumlichtAbgleichen();
    }

    /// <summary>Sofort den Stand dieser Uhrzeit zeigen, ohne Übergang.</summary>
    internal void RaumlichtAbgleichen()
    {
        _stimmung = null;
        _rahmen = default;
        RaumlichtSchritt(0);
        if (!_raumlichtAn) WandGeaendert?.Invoke(null);
    }

    private readonly List<(MeshInstance3D Netz, int Flaeche, Material Glatt)> _hornhaut = [];

    /// <summary>Beim Laden eines Kopfs, je Augennetz: die Ebene für das Augenlicht und eine glattere Hornhaut, damit dort ein kleiner Lichtpunkt sitzt.</summary>
    private void AugeBinden(MeshInstance3D netz)
    {
        if (_kerze is null) return;
        netz.Layers |= Augenebene;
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

    /// <summary>Schreibt nur, was sich geändert hat: das Tageslicht bei bewegter Uhr, die Flamme beim Flackern, die Lagen bei neuem Ausschnitt.</summary>
    private void RaumlichtSchritt(double delta)
    {
        if (_kerze is null || !_raumlichtAn) return;
        var bild = Engine.GetProcessFrames();
        if (bild > _letztesBild + 1) _stimmung = null; // war verdeckt oder noch nicht im Baum: gleich den heutigen Stand
        _letztesBild = bild;

        if ((_pruefen -= delta) <= 0 || _stimmung is null)
        {
            _flackert = PortraetAnzeige.Kerzenlicht; // in „Niedrig“ steht die Flamme still, wie bei den gemalten Porträts
            _pruefen = 0.5;
        }
        var ziel = Portraetlicht.Jetzt;
        var licht = _stimmung is not { } alt ? ziel : Portraetlicht.Mischen(alt, ziel, 1 - Mathf.Exp(-(float)delta * Portraetlicht.Nachziehen));
        if (Portraetlicht.Nahe(licht, ziel)) licht = ziel;
        var lichtNeu = _stimmung != licht;
        var rahmen = (_kamera.Size, _kamera.Position);
        var rahmenNeu = rahmen != _rahmen || _stimmung is null;
        _stimmung = licht;
        // Dieselbe Flamme wie am Würfeltisch, sie brennt auch bei Pause weiter
        var flammeNeu = rahmenNeu || (_flackert && delta > 0 && ProbeFlamme is null);
        if (lichtNeu) TageslichtSetzen(licht);
        if (rahmenNeu) { _rahmen = rahmen; LeuchterStellen(); }
        if (flammeNeu)
        {
            if (_flackert) _brennt += delta;
            FlammeSetzen(WuerfelModell.Flamme(ProbeFlamme ?? _brennt));
        }
        if (!lichtNeu && !flammeNeu) return;
        _kerze.LightEnergy = ProbeLichter.Kerze ? licht.Kerze * _helle : 0;
        WandGeaendert?.Invoke(Wandlicht);
    }

    private void TageslichtSetzen(Portraetlicht.Stimmung licht)
    {
        _umwelt.AmbientLightColor = Farbe(licht.UmgebungTon);
        _umwelt.AmbientLightEnergy = licht.Umgebung;
        _fensterlicht!.LightColor = Farbe(licht.FensterTon);
        _fensterlicht.LightEnergy = ProbeLichter.Fenster ? licht.Fenster : 0;
        _fensterlicht.RotationDegrees = new Vector3(-Portraetlicht.FensterHoch, licht.FensterSeite, 0);
        _augenlicht!.LightEnergy = licht.Augen;
    }

    /// <summary>Die Mitte der Flamme im Bild, in Anteilen der Bildhöhe von der Bildmitte (nach rechts, nach oben).</summary>
    internal static Vector2 FlammeImBild => new(Portraetlicht.LeuchterX,
        Portraetlicht.LeuchterFuss + Portraetlicht.LeuchterHoehe * (WuerfelModell.KerzeHoehe + 0.5f * WuerfelModell.FlammeHoehe) / (WuerfelModell.KerzeHoehe + WuerfelModell.FlammeHoehe));

    /// <summary>Der Leuchter steht im Bild fest; die Flammenmitte daraus ist für sein Aussehen und für die Lichtquelle dieselbe.</summary>
    private void LeuchterStellen()
    {
        var bildhoehe = _kamera.Size;
        _massstab = Portraetlicht.LeuchterHoehe * bildhoehe / (WuerfelModell.KerzeHoehe + WuerfelModell.FlammeHoehe);
        var fuss = new Vector3(_kamera.Position.X + Portraetlicht.LeuchterX * bildhoehe, _kamera.Position.Y + Portraetlicht.LeuchterFuss * bildhoehe, Portraetlicht.KerzeTiefe);
        _leuchter!.Scale = Vector3.One * _massstab;
        _leuchter.Position = fuss - _kamera.Position; // Kind der Kamera, beide ungedreht
        _flammenort = fuss + Vector3.Up * ((WuerfelModell.KerzeHoehe + 0.5f * WuerfelModell.FlammeHoehe) * _massstab);
        _leuchterStoff!.SetShaderParameter("flamme", _flammenort);
    }

    private void FlammeSetzen(WuerfelModell.Flammenstand f)
    {
        _helle = f.Helle;
        var ort = _flammenort + new Vector3(f.X, 0, f.Z) * _massstab; // die Schatten atmen mit der Flammenspitze
        var ziel = new Vector3(_kamera.Position.X, _kamera.Position.Y + Portraetlicht.KerzeZiel * _kamera.Size, 0.02f);
        _kerze!.Transform = new Transform3D(Basis.LookingAt(ziel - ort), ort);
        _flammeStoff!.SetShaderParameter("neigung", new Vector2(f.X, f.Z));
        _flammeStoff.SetShaderParameter("hoehe", WuerfelModell.FlammeHoehe * f.Hoehe);
        _flammeStoff.SetShaderParameter("helle", f.Helle);
        _leuchterStoff!.SetShaderParameter("helle", f.Helle);
    }

    /// <summary>Für die gemalte Wand hinter der Büste (<see cref="PortraetAnzeige"/>): ihr Farbton und der Schein der Kerze; null ohne Raumlicht.</summary>
    internal (Color Wand, Color Schein)? Wandlicht => _raumlichtAn && _stimmung is { } s
        ? (Farbe(s.Wand), Farbe(Portraetlicht.ScheinTon) with { A = s.Schein * _helle })
        : null;

    private static Color Farbe(Portraetlicht.Ton t) => new(t.R, t.G, t.B);
}
