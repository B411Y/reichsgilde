using Godot;

namespace Reichsgilde;

/// <summary>
/// Die Flammenzunge beim Übergreifen eines Brandes aufs Nachbarhaus (Nutzerwunsch 09.12.2026: „bevor ein Nachbarhaus anfängt zu brennen, kommt so eine
/// Flamme rüber von dem Haus, wo es brennt“). Der Kern kennt den Sprung nur als Zeitpunkt (<c>Blitzwesen.Anstehend</c>); die Darstellung kündigt ihn
/// <see cref="Vorlauf"/> Spielminuten vorher an und lässt ihn <see cref="Nachlauf"/> Minuten danach ausklingen:
/// <list type="number">
/// <item><b>Vorlauf</b> (<c>vorlauf</c> 0 → 1): Vom Dach des brennenden Hauses leckt eine Flammenzunge (ein flaches Band in Feuerfarben, es zeigt zur
/// Kamera) in hohem Bogen zur Traufe des Nachbarn, die Spitze wandert, der Schweif schlägt hin und her; dazu fliegen Funken (kleine Glutpunkte) den
/// Bogen entlang. Wo die Spitze ankommt, setzt eine kleine Flamme an der Dachkante an (<see cref="Feuer"/>, Dachherd) und wächst.</item>
/// <item><b>Zündung</b> (<c>vorlauf</c> = 1): Das Nachbarhaus brennt im Kern; sein Gebäudebrand (<see cref="Gebaeudebrand"/>) beginnt mit dem Ablauf bei 0.</item>
/// <item><b>Nachlauf</b> (<c>nachlauf</c> 0 → 1): Die Zunge ist weg, die Funken lassen nach, die Flamme an der Traufe geht in den Gebäudebrand über (sie
/// schrumpft, während die Dachflammen des Hauses erst wachsen).</item>
/// </list>
/// Reine Darstellung, alles in Stadtkoordinaten (der Knoten hängt an der Stadtansicht, nicht am Haus). Ohne Licht, kein Kernzugriff.
/// </summary>
public sealed partial class Flammenzunge : Node3D
{
    /// <summary>So viele Spielminuten vor dem Sprung beginnt die Ankündigung (bei Tempo 1: etwa sechs Sekunden).</summary>
    public const float Vorlauf = 8f;
    /// <summary>So viele Spielminuten nach dem Sprung klingt die Flamme an der Traufe aus.</summary>
    public const float Nachlauf = 8f;

    private const int Funken = 16;
    private const int Streifen = 22;

    private Vector3 _von, _nach, _bogenMitte;
    /// <summary>Ansatz und Ziel in Weltkoordinaten (für Protokoll und Prüfung).</summary>
    public Vector3 Von => _von;
    public Vector3 Nach => _nach;
    public Vector3 Bogenmitte => _bogenMitte;
    /// <summary>Zustand fürs Protokoll: Flächen des Bandes, seine Hülle, Sichtbarkeit und Zahl der sichtbaren Funken.</summary>
    public string Zustand() => $"Band {_bandNetz.GetSurfaceCount()} Flächen, Hülle {_band.GetAabb()}, Ebene {_band.Layers}, Funken {_funken.Count(f => f.Visible)}, Traufe {_traufe?.Scale.X:0.00} an {_traufe?.FlammeAn} bei {_traufe?.GlobalPosition}";
    private int _saat;
    private float _vorlauf, _nachlauf;
    private float _zeit;
    private MeshInstance3D _band = null!;
    private ImmediateMesh _bandNetz = null!;
    private readonly MeshInstance3D[] _funken = new MeshInstance3D[Funken];
    private Feuer? _traufe;
    private StandardMaterial3D _bandStoff = null!, _funkenStoff = null!;

    private static float Weich(float x) { x = Mathf.Clamp(x, 0f, 1f); return x * x * (3f - 2f * x); }

    /// <summary>Hasher: ein Wert 0 bis 1 aus Saat und Nummer (fest, kein Zufall zur Laufzeit).</summary>
    private static float Streu(int saat, int a)
    {
        var h = (uint)saat * 2654435761u ^ (uint)a * 2246822519u;
        h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
        return (h & 0xFFFFFF) / 16777216f;
    }

    /// <param name="von">Ansatz am brennenden Haus (Dachkante zum Nachbarn hin, Stadtkoordinaten).</param>
    /// <param name="nach">Ziel an der Traufe des Nachbarn (Stadtkoordinaten).</param>
    public static Flammenzunge Neu(Vector3 von, Vector3 nach, int saat) => new() { Name = "Flammenzunge", _von = von, _nach = nach, _saat = saat };

    public override void _Ready()
    {
        var weg = _nach - _von;
        var seite = new Vector3(weg.X, 0f, weg.Z);
        var laenge = seite.Length();
        // Bogen: hoch über der Mitte, damit die Zunge über die Gasse „fliegt“; der Wind drückt sie ein wenig zur Seite
        var quer = laenge > 0.01f ? new Vector3(-seite.Z, 0f, seite.X) / laenge : Vector3.Right;
        _bogenMitte = (_von + _nach) * 0.5f + Vector3.Up * Mathf.Clamp(laenge * 0.6f + 2.5f, 3.5f, 6f) + quer * (Streu(_saat, 3) - 0.5f) * 1.2f;

        _bandStoff = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add,
            VertexColorUseAsAlbedo = true, NoDepthTest = true, CullMode = BaseMaterial3D.CullModeEnum.Disabled, DepthDrawMode = BaseMaterial3D.DepthDrawModeEnum.Disabled,
        };
        _bandNetz = new ImmediateMesh();
        _band = new MeshInstance3D
        {
            Name = "Zunge", Mesh = _bandNetz, MaterialOverride = _bandStoff, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            ExtraCullMargin = 64f, Layers = Feuer.Ebene,
        };
        AddChild(_band);

        _funkenStoff = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add,
            VertexColorUseAsAlbedo = false, AlbedoColor = new Color(1f, 0.62f, 0.2f, 1f), BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true, DepthDrawMode = BaseMaterial3D.DepthDrawModeEnum.Disabled, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
        };
        var quad = new QuadMesh { Size = new Vector2(0.2f, 0.2f) };
        for (var i = 0; i < Funken; i++)
        {
            _funken[i] = new MeshInstance3D { Name = "Funke" + i, Mesh = quad, MaterialOverride = _funkenStoff, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false, ExtraCullMargin = 64f, Layers = Feuer.Ebene };
            AddChild(_funken[i]);
        }

        // Die Flamme an der Traufe: klein anfangen, dort wachsen. Dachherd = die Dachflamme, die auch der Gebäudebrand an seinen Stellen zeigt.
        _traufe = Feuer.Neu(FeuerVorgabe.Dachherd, false, Streu(_saat, 5), 0.8f);
        _traufe.Ausrichtung = FeuerAusrichtung.Hochachse;
        _traufe.Aussen = true;
        _traufe.Scale = Vector3.One * 0.001f;
        AddChild(_traufe);
        _traufe.GlobalPosition = _nach;
        _traufe.FlammeAn = false;
        Setzen(_vorlauf, _nachlauf);
    }

    private Vector3 Bogen(float u)
    {
        var a = _von.Lerp(_bogenMitte, u);
        var b = _bogenMitte.Lerp(_nach, u);
        return a.Lerp(b, u);
    }

    /// <summary>
    /// Stellt die Zunge auf ihren Stand: <paramref name="vorlauf"/> = Anteil der Ankündigung (0 = Beginn, 1 = Sprung im Kern), <paramref name="nachlauf"/> =
    /// Anteil des Ausklingens danach (0 = Sprung, 1 = vorbei).
    /// </summary>
    public void Setzen(float vorlauf, float nachlauf)
    {
        _vorlauf = Mathf.Clamp(vorlauf, 0f, 1f);
        _nachlauf = Mathf.Clamp(nachlauf, 0f, 1f);
        if (!IsInsideTree() || _traufe is null) return;
        var auf = _nachlauf <= 0f; // die Zunge ist nur vor der Zündung zu sehen
        // Spitze der Zunge: wandert in der ersten Hälfte des Vorlaufs vom Ansatz zur Traufe, hält dann dort (der Schweif holt auf)
        var spitze = Weich(_vorlauf / 0.55f);
        var sichtbar = Weich((_vorlauf - 0.05f) / 0.3f) * (1f - Weich((_vorlauf - 0.8f) / 0.2f)); // die Zunge selbst: kommt, steht, zieht sich im letzten Fünftel zurück
        BandAufbauen(auf ? spitze : 1f, auf ? sichtbar : 0f);
        // Funken: fliegen in Wellen den Bogen entlang, am dichtesten, wenn die Zunge steht
        var dicht = auf ? Weich(_vorlauf / 0.5f) * (1f - 0.5f * Weich((_vorlauf - 0.85f) / 0.15f)) : 0.45f * (1f - _nachlauf);
        for (var i = 0; i < Funken; i++)
        {
            var f = _funken[i];
            var an = dicht > (i + 0.5f) / Funken * 0.95f + 0.02f;
            if (f.Visible != an) f.Visible = an;
            if (!an) continue;
            var tempo = 0.55f + 0.5f * Streu(_saat, 20 + i);
            var u = Mathf.PosMod(_zeit * tempo + Streu(_saat, 40 + i), 1f);
            // die Funken fliegen höher als die Zunge, flattern seitlich und steigen am Ziel noch ein Stück auf
            var p = Bogen(u) + Vector3.Up * Mathf.Sin(u * Mathf.Pi) * 0.7f + new Vector3(Mathf.Sin(_zeit * 6f + i * 1.7f), Mathf.Sin(_zeit * 4.3f + i), Mathf.Cos(_zeit * 5.1f + i * 0.9f)) * 0.18f;
            f.GlobalPosition = p;
            var gr = 0.7f + 0.8f * Streu(_saat, 60 + i);
            f.Scale = Vector3.One * gr * Mathf.Sin(u * Mathf.Pi);
        }
        // Flamme an der Traufe: wächst mit der Zunge von nichts auf eine kleine Flamme, nach der Zündung geht sie im Gebäudebrand auf
        var wuchs = auf ? 0.12f + 0.55f * Weich((_vorlauf - 0.45f) / 0.55f) : 0.67f * (1f - Weich(_nachlauf / 0.9f));
        if (auf && _vorlauf < 0.5f) wuchs = 0.12f * Weich((_vorlauf - 0.4f) / 0.1f);
        var an2 = wuchs > 0.02f;
        if (_traufe.FlammeAn != an2) _traufe.FlammeAn = an2;
        var skala = Mathf.Max(wuchs, 0.001f);
        if (!Mathf.IsEqualApprox(_traufe.Scale.X, skala)) _traufe.Scale = Vector3.One * skala;
        var rauch = Mathf.Clamp(wuchs * 1.2f, 0f, 1f);
        if (Mathf.Abs(_traufe.RauchStaerke - rauch) > 0.01f) _traufe.RauchStaerke = rauch;
    }

    private void BandAufbauen(float spitze, float deckung)
    {
        _bandNetz.ClearSurfaces();
        if (deckung < 0.01f || spitze < 0.01f || GetViewport()?.GetCamera3D() is not { } kamera) return;
        // Zwei Bänder übereinander (das äußere breit und rot, das innere schmal und heiß, anders im Takt): so wirkt die Zunge voller als ein einzelner Bogen
        for (var k = 0; k < 2; k++)
        {
        _bandNetz.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip);
        // Schweif: das Band reicht von der Spitze um 0,7 der Länge zurück (am Anfang vom Ansatz an)
        var ende = spitze;
        var anfang = Mathf.Max(0f, ende - 0.7f);
        var phase = k * 2.3f;
        for (var i = 0; i <= Streifen; i++)
        {
            var s = i / (float)Streifen;
            var u = Mathf.Lerp(anfang, ende, s);
            var mitte = Bogen(u);
            // Flackern: der Schweif schlägt quer zum Bogen hin und her, stärker zum Ende hin
            var flackern = Mathf.Sin(_zeit * 9f + s * 7f + _saat + phase) * 0.3f * (0.3f + s) + Mathf.Sin(_zeit * 15f + s * 13f + phase) * 0.12f * s;
            var vor = Bogen(Mathf.Min(u + 0.02f, 1f));
            var tangente = (vor - mitte).LengthSquared() > 1e-6f ? (vor - mitte).Normalized() : Vector3.Forward;
            var zurKamera = (kamera.GlobalPosition - mitte).Normalized();
            var breitenRichtung = tangente.Cross(zurKamera);
            breitenRichtung = breitenRichtung.LengthSquared() > 1e-6f ? breitenRichtung.Normalized() : Vector3.Right;
            // Breite: dick in der Mitte des Bandes, spitz an der Spitze (s = 1) und dünn am Ansatz (s = 0)
            var breite = (0.3f + 1.35f * Mathf.Sin(Mathf.Pi * Mathf.Pow(s, 0.8f))) * Mathf.Lerp(0.6f, 1f, deckung) * (k == 0 ? 1f : 0.55f);
            var versatz = breitenRichtung.Cross(tangente).Normalized() * flackern;
            mitte += versatz + Vector3.Up * Mathf.Sin(s * Mathf.Pi) * (0.15f + 0.1f * k);
            // Farbe: Spitze weißgelb, dann orange, am Schweif rot und durchsichtig; das innere Band ist heißer
            var heiss = Mathf.Clamp(Mathf.Pow(s, 1.5f) + 0.25f * k, 0f, 1f);
            var farbe = new Color(1f, Mathf.Lerp(0.28f, 0.92f, heiss), Mathf.Lerp(0.05f, 0.5f, heiss * heiss), deckung * (0.15f + 0.8f * Mathf.Sin(Mathf.Pi * Mathf.Min(s * 1.15f, 1f))) * (k == 0 ? 0.8f : 0.9f));
            _bandNetz.SurfaceSetColor(farbe);
            _bandNetz.SurfaceAddVertex(ToLocal(mitte + breitenRichtung * breite * 0.5f));
            _bandNetz.SurfaceSetColor(farbe);
            _bandNetz.SurfaceAddVertex(ToLocal(mitte - breitenRichtung * breite * 0.5f));
        }
        _bandNetz.SurfaceEnd();
        }
    }

    public override void _Process(double delta)
    {
        _zeit += (float)delta;
        if (_band.Layers != Feuer.Ebene)
        {
            _band.Layers = Feuer.Ebene;
            foreach (var f in _funken) f.Layers = Feuer.Ebene;
        }
        Setzen(_vorlauf, _nachlauf); // Zunge und Funken laufen weiter, auch wenn der Stand gleich bleibt (der Takt kommt von der Uhr)
    }
}
