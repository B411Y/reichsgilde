using Godot;

namespace Reichsgilde;

/// <summary>Das Raumlicht der Büste in der Leiste (<see cref="Portraetlicht"/>). Der Charaktereditor behält sein gleichmäßiges Licht: Er ruft das nicht auf.</summary>
public partial class KopfVorschau
{
    private SpotLight3D? _kerze;
    private SpotLight3D? _fensterlicht;
    private DirectionalLight3D? _augenlicht;
    private Portraetlicht.Stimmung? _stimmung;
    private float _helle = 1;
    private bool _flackert;
    private double _pruefen;
    private ulong _letztesBild;
    private (float Groesse, Vector3 Ort) _rahmen;
    /// <summary>Netz-Ebene der Augäpfel: Nur sie trifft das kleine Licht für den Lichtpunkt.</summary>
    private const uint Augenebene = 4;
    private double _brennt;
    private bool _raumlichtAn;

    /// <summary>Die gemalte Wand hinter der Büste folgt jedem Lichtschritt (<see cref="PortraetAnzeige"/>).</summary>
    internal Action<(Color Wand, Color Schein)?>? WandGeaendert;
    internal bool HatRaumlicht => _raumlichtAn;

    // Nur für Prüfläufe: Flackern zu einem festen Zeitpunkt, Kerze oder Fenster einzeln.
    internal static double? ProbeFlamme;
    internal static (bool Kerze, bool Fenster) ProbeLichter = (true, true);
    internal static bool ProbeOhneSchatten;

    internal void RaumlichtAnlegen()
    {
        _fenster.PositionalShadowAtlasSize = Portraetlicht.SchattenKante;
        _fenster.PositionalShadowAtlasQuad0 = _fenster.PositionalShadowAtlasQuad1 = Viewport.PositionalShadowAtlasQuadrantSubdiv.Subdiv1;
        _kerze = new SpotLight3D
        {
            LightColor = Farbe(Portraetlicht.KerzeTon),
            SpotRange = Portraetlicht.KerzeReichweite,
            SpotAngle = Portraetlicht.KerzeKegel,
            SpotAttenuation = 0,
            SpotAngleAttenuation = 0.3f,
            LightSpecular = 0.15f,
            ShadowEnabled = !ProbeOhneSchatten,
            ShadowBlur = Portraetlicht.SchattenWeichheit,
            LightSize = Portraetlicht.KerzeGroesse,
            ShadowBias = 0.02f,
            ShadowNormalBias = 1f,
        };
        _fensterlicht = new SpotLight3D
        {
            SpotRange = 2 * Portraetlicht.FensterFern,
            SpotAngle = Portraetlicht.FensterKegel,
            SpotAttenuation = 0,
            SpotAngleAttenuation = 0.1f,
            LightSpecular = 0.15f, // mehr malte am Tag einen weißen Fleck auf die nassen Augen
            ShadowEnabled = !ProbeOhneSchatten,
            ShadowBlur = Portraetlicht.SchattenWeichheit,
            LightSize = Portraetlicht.FensterGroesse,
            ShadowBias = 0.02f,
            ShadowNormalBias = 1f,
        };
        // Von vorn leicht links oben: ein Lichtpunkt je Auge, auch nachts
        _augenlicht = new DirectionalLight3D { RotationDegrees = new Vector3(-12, -14, 0), LightSpecular = Portraetlicht.AugenGlanz, LightCullMask = Augenebene };
        _fenster.AddChild(_kerze);
        _fenster.AddChild(_fensterlicht);
        _fenster.AddChild(_augenlicht);
        RaumlichtSetzen(!OS.GetCmdlineUserArgs().Contains("--portraetlicht=0"));
    }

    /// <summary>An: Kerze und Fenster. Aus: das gleichmäßige Licht des Editors (nur zum Vergleichen und Messen).</summary>
    internal void RaumlichtSetzen(bool an)
    {
        if (_kerze is null) return;
        _raumlichtAn = an;
        _kerze.Visible = _fensterlicht!.Visible = _augenlicht!.Visible = an;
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

    /// <summary>Beim Laden eines Kopfs, je Augennetz: die Ebene für das Augenlicht eine glattere Hornhaut, damit dort ein kleiner Lichtpunkt sitzt, und ein etwas dunklerer Augapfel.</summary>
    private void AugeBinden(MeshInstance3D netz)
    {
        if (_kerze is null) return;
        netz.Layers |= Augenebene;
        for (var i = 0; i < netz.Mesh.GetSurfaceCount(); i++)
            if (netz.GetActiveMaterial(i) is BaseMaterial3D stoff)
            {
                var glatt = (BaseMaterial3D)stoff.Duplicate();
                if (stoff.ResourceName.Contains("Hornhaut", StringComparison.Ordinal)) glatt.Roughness = Portraetlicht.HornhautRauheit;
                else glatt.AlbedoColor = stoff.AlbedoColor * new Color(Portraetlicht.Augapfel, Portraetlicht.Augapfel, Portraetlicht.Augapfel); // das Weiß im Auge ist nie das Hellste im Gesicht
                _hornhaut.Add((netz, i, glatt));
            }
        HornhautSetzen();
    }

    private void HornhautSetzen()
    {
        _hornhaut.RemoveAll(h => !IsInstanceValid(h.Netz) || h.Netz.IsQueuedForDeletion());
        foreach (var (netz, flaeche, glatt) in _hornhaut) netz.SetSurfaceOverrideMaterial(flaeche, _raumlichtAn ? glatt : null);
    }

    /// <summary>Schreibt nur, was sich geändert hat: das Tageslicht bei bewegter Uhr, die Kerze beim Flackern, die Lagen bei neuem Ausschnitt.</summary>
    private void RaumlichtSchritt(double delta)
    {
        if (_kerze is null || !_raumlichtAn) return;
        var bild = Engine.GetProcessFrames();
        if (bild > _letztesBild + 1) _stimmung = null; // war verdeckt oder noch nicht im Baum: gleich den heutigen Stand
        _letztesBild = bild;

        if ((_pruefen -= delta) <= 0 || _stimmung is null)
        {
            _flackert = PortraetAnzeige.Kerzenlicht; // in „Niedrig“ flackert nichts, wie bei den gemalten Porträts
            _pruefen = 0.5;
        }
        var ziel = Portraetlicht.Jetzt;
        var licht = _stimmung is not { } alt ? ziel : Portraetlicht.Mischen(alt, ziel, 1 - Mathf.Exp(-(float)delta * Portraetlicht.Nachziehen));
        if (Portraetlicht.Nahe(licht, ziel)) licht = ziel;
        var lichtNeu = _stimmung != licht;
        var rahmen = (_kamera.Size, _kamera.Position);
        var rahmenNeu = rahmen != _rahmen || _stimmung is null;
        _stimmung = licht;
        // Dieselbe Flamme wie am Würfeltisch, nur viel sanfter; sie brennt auch bei Pause weiter
        var flammeNeu = rahmenNeu || (_flackert && delta > 0 && ProbeFlamme is null);
        if (lichtNeu) TageslichtSetzen(licht);
        if (rahmenNeu) { _rahmen = rahmen; KerzeStellen(); }
        if (rahmenNeu || lichtNeu) FensterStellen(licht);
        if (flammeNeu)
        {
            if (_flackert) _brennt += delta;
            _helle = Portraetlicht.Helle(WuerfelModell.Flamme(ProbeFlamme ?? _brennt).Helle);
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
        _augenlicht!.LightEnergy = licht.Augen;
    }

    private Vector3 Bildmitte => new(_kamera.Position.X, _kamera.Position.Y, 0);

    /// <summary>Die Kerze steht fest neben dem Bildausschnitt, auch wenn er nach einem Frisurwechsel weiter wird.</summary>
    private void KerzeStellen()
    {
        var hoehe = _kamera.Size;
        var ort = Bildmitte + new Vector3(Portraetlicht.KerzeX * hoehe, Portraetlicht.KerzeY * hoehe, Portraetlicht.KerzeTiefe);
        var ziel = Bildmitte + new Vector3(0, Portraetlicht.KerzeZiel * hoehe, 0.02f);
        _kerze!.Transform = new Transform3D(Basis.LookingAt(ziel - ort), ort);
    }

    private void FensterStellen(Portraetlicht.Stimmung licht)
    {
        var drehung = Basis.FromEuler(new Vector3(Mathf.DegToRad(-Portraetlicht.FensterHoch), Mathf.DegToRad(licht.FensterSeite), 0));
        _fensterlicht!.Transform = new Transform3D(drehung, Bildmitte + drehung.Z * Portraetlicht.FensterFern);
    }

    /// <summary>Für die gemalte Wand hinter der Büste (<see cref="PortraetAnzeige"/>): ihr Farbton und der Schein der Kerze; null ohne Raumlicht.</summary>
    internal (Color Wand, Color Schein)? Wandlicht => _raumlichtAn && _stimmung is { } s
        ? (Farbe(s.Wand), Farbe(Portraetlicht.ScheinTon) with { A = s.Schein * _helle })
        : null;

    private static Color Farbe(Portraetlicht.Ton t) => new(t.R, t.G, t.B);
}
