using Godot;

namespace Reichsgilde;

/// <summary>
/// Die Flammenzunge beim Übergreifen eines Brandes aufs Nachbarhaus (Nutzerwunsch 09.12.2026: „bevor ein Nachbarhaus anfängt zu brennen, kommt so eine
/// Flamme rüber von dem Haus, wo es brennt“). Der Kern kennt den Sprung nur als Zeitpunkt (<c>Blitzwesen.Anstehend</c>); die Darstellung kündigt ihn
/// <see cref="Vorlauf"/> Spielminuten vorher an und lässt ihn <see cref="Nachlauf"/> Minuten danach ausklingen:
/// <list type="number">
/// <item><b>Vorlauf</b> (<c>vorlauf</c> 0 → 1): Von der Dachkante (Traufe) des brennenden Hauses leckt eine breite Flammenzunge (ein Band mit eigenem Flammen-Shader, es zeigt
/// zur Kamera und schwingt im Bogen <b>zur Seite</b> aus, damit man den Sprung auch bei wenigen Metern Abstand und steiler Kamera als Bogen sieht) zur
/// Traufe des Nachbarn; die Spitze wandert, die Flamme läuft in Wellen durchs Band, dazu fliegen große Funken den Bogen entlang. Wo die Spitze ankommt,
/// setzt eine kräftige Flamme an der Dachkante an (<see cref="Feuer"/>, Dachherd) und wächst sichtbar.</item>
/// <item><b>Zündung</b> (<c>vorlauf</c> = 1): Das Nachbarhaus brennt im Kern; sein Gebäudebrand (<see cref="Gebaeudebrand"/>) beginnt mit dem Ablauf bei 0.</item>
/// <item><b>Nachlauf</b> (<c>nachlauf</c> 0 → 1): Die Zunge ist weg, die Funken lassen nach, die Flamme an der Traufe geht in den Gebäudebrand über.</item>
/// </list>
/// Reine Darstellung, alles in Stadtkoordinaten (der Knoten hängt an der Stadtansicht, nicht am Haus). Ohne Licht, kein Kernzugriff.
/// </summary>
public sealed partial class Flammenzunge : Node3D
{
    /// <summary>So viele Spielminuten vor dem Sprung beginnt die Ankündigung (bei Tempo 1: etwa sechs Sekunden).</summary>
    public const float Vorlauf = 8f;
    /// <summary>So viele Spielminuten nach dem Sprung klingt die Flamme an der Traufe aus.</summary>
    public const float Nachlauf = 8f;

    private const int Funken = 30;
    private const int Streifen = 26;
    /// <summary>Größte Skala der Flamme an der Traufe (Dachherd; sie zeigt vor der Zündung sichtbar, dass es dort gleich brennt).</summary>
    private const float TraufeMax = 1.5f;

    private Vector3 _von, _nach, _bogenMitte;
    private Vector3 _seite = Vector3.Right; // quer zur Blickrichtung der Kamera (der Bogen schwingt dorthin aus), jedes Bild aus der Kamera
    private int _saat;
    private float _vorlauf, _nachlauf;
    private float _zeit;
    private MeshInstance3D _band = null!;
    private ImmediateMesh _bandNetz = null!;
    private readonly MeshInstance3D[] _funken = new MeshInstance3D[Funken];
    private Feuer? _traufe;
    private ShaderMaterial _bandStoff = null!;
    private StandardMaterial3D _funkenStoff = null!;

    private static float Weich(float x) { x = Mathf.Clamp(x, 0f, 1f); return x * x * (3f - 2f * x); }

    /// <summary>Hasher: ein Wert 0 bis 1 aus Saat und Nummer (fest, kein Zufall zur Laufzeit).</summary>
    private static float Streu(int saat, int a)
    {
        var h = (uint)saat * 2654435761u ^ (uint)a * 2246822519u;
        h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
        return (h & 0xFFFFFF) / 16777216f;
    }

    /// <summary>Der Flammen-Shader des Bandes: breite Zunge mit Rauschen, das in Laufrichtung durchs Band wandert, heißer Kern (weißgelb), Rand rot.</summary>
    private const string BandShader = @"shader_type spatial;
render_mode blend_add, unshaded, cull_disabled, depth_test_disabled, depth_draw_never;
uniform float zeit = 0.0;
uniform float deck = 1.0;
float hs(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
float rs(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	f = f * f * (3.0 - 2.0 * f);
	return mix(mix(hs(i), hs(i + vec2(1.0, 0.0)), f.x), mix(hs(i + vec2(0.0, 1.0)), hs(i + vec2(1.0, 1.0)), f.x), f.y);
}
void fragment() {
	float s = UV.x; // 0 Schweif … 1 Spitze
	float q = UV.y; // -1 … 1 quer
	float lauf = zeit * 5.0;
	float r = rs(vec2(s * 6.0 - lauf, q * 2.0 + zeit * 0.8)) * 0.6 + rs(vec2(s * 13.0 - lauf * 1.7, q * 4.0 - zeit * 1.3)) * 0.4;
	float rand = 1.0 - abs(q);
	float dichte = clamp(rand * 1.3 + (r - 0.5) * 1.6 - 0.2, 0.0, 1.0);
	float heiss = clamp(dichte * 1.0 * (0.3 + 0.7 * s) + (r - 0.5) * 0.35, 0.0, 1.0);
	vec3 rot = vec3(0.95, 0.16, 0.03);
	vec3 orange = vec3(1.0, 0.52, 0.08);
	vec3 gelb = vec3(1.0, 0.93, 0.5);
	vec3 farbe = mix(rot, orange, smoothstep(0.1, 0.5, heiss));
	farbe = mix(farbe, gelb, smoothstep(0.6, 1.0, heiss));
	ALBEDO = farbe * 0.95;
	ALPHA = smoothstep(0.04, 0.45, dichte) * clamp(0.25 + 1.6 * sin(3.14159 * min(s * 1.1, 1.0)), 0.0, 1.0) * deck;
}
";

    /// <param name="von">Ansatz an der Dachkante (Traufe) des brennenden Hauses zum Nachbarn hin (Stadtkoordinaten).</param>
    /// <param name="nach">Ziel an der Traufe des Nachbarn (Stadtkoordinaten).</param>
    public static Flammenzunge Neu(Vector3 von, Vector3 nach, int saat) => new() { Name = "Flammenzunge", _von = von, _nach = nach, _saat = saat };

    public override void _Ready()
    {
        var weg = _nach - _von;
        var seite = new Vector3(weg.X, 0f, weg.Z);
        var laenge = seite.Length();
        // Bogen: nur flach über der Mitte (Nutzerwunsch 10.12.2026: von Dachkante zu Dachkante, nicht hoch in der Luft über der Gasse; die seitliche Auslenkung kommt jedes Bild aus der Kamera dazu, siehe Bogen)
        _bogenMitte = (_von + _nach) * 0.5f + Vector3.Up * Mathf.Clamp(laenge * 0.2f + 0.7f, 1.1f, 2.4f);

        _bandStoff = new ShaderMaterial { Shader = new Shader { Code = BandShader }, RenderPriority = 3 };
        _bandNetz = new ImmediateMesh();
        _band = new MeshInstance3D
        {
            Name = "Zunge", Mesh = _bandNetz, MaterialOverride = _bandStoff, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            ExtraCullMargin = 64f, Layers = Feuer.Ebene,
        };
        AddChild(_band);

        // Funken: runde, weiche Glutpunkte (Verlauf als Textur), immer zur Kamera gedreht
        var glut = new Gradient { Colors = new[] { new Color(1f, 0.97f, 0.7f, 1f), new Color(1f, 0.6f, 0.15f, 0.85f), new Color(0.9f, 0.2f, 0.03f, 0f) }, Offsets = new[] { 0f, 0.35f, 1f } };
        var punkt = new GradientTexture2D { Gradient = glut, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1f, 0.5f), Width = 64, Height = 64 };
        _funkenStoff = new StandardMaterial3D
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add,
            AlbedoTexture = punkt, AlbedoColor = new Color(1.3f, 1.1f, 0.8f, 1f), BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
            NoDepthTest = true, DepthDrawMode = BaseMaterial3D.DepthDrawModeEnum.Disabled, CullMode = BaseMaterial3D.CullModeEnum.Disabled, RenderPriority = 4,
        };
        var quad = new QuadMesh { Size = new Vector2(0.55f, 0.55f) };
        for (var i = 0; i < Funken; i++)
        {
            _funken[i] = new MeshInstance3D { Name = "Funke" + i, Mesh = quad, MaterialOverride = _funkenStoff, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false, ExtraCullMargin = 64f, Layers = Feuer.Ebene };
            AddChild(_funken[i]);
        }

        // Die Flamme an der Traufe: klein anfangen, dort wachsen. Dachherd = die Dachflamme, die auch der Gebäudebrand an seinen Stellen zeigt.
        _traufe = Feuer.Neu(FeuerVorgabe.Dachherd, false, Streu(_saat, 5), 0.8f);
        _traufe.Ausrichtung = FeuerAusrichtung.Hochachse;
        _traufe.Aussen = true;
        _traufe.Sorte = RauchSorte.Uebergreifen;
        _traufe.Scale = Vector3.One * 0.001f;
        AddChild(_traufe);
        _traufe.GlobalPosition = _nach;
        _traufe.FlammeAn = false;
        Setzen(_vorlauf, _nachlauf);
    }

    /// <summary>Ein Punkt auf dem Bogen (0 = Ansatz, 1 = Ziel): quadratische Kurve über die Bogenmitte, dazu seitlich zur Kamera ausgeschwungen.</summary>
    private Vector3 Bogen(float u)
    {
        var a = _von.Lerp(_bogenMitte, u);
        var b = _bogenMitte.Lerp(_nach, u);
        var weg = _nach - _von;
        var aus = Mathf.Clamp(Mathf.Sqrt(weg.X * weg.X + weg.Z * weg.Z) * 0.2f + 0.6f, 0.9f, 1.8f);
        return a.Lerp(b, u) + _seite * aus * 4f * u * (1f - u);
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
        if (GetViewport()?.GetCamera3D() is { } kamera)
        {
            var rechts = kamera.GlobalTransform.Basis.X;
            _seite = new Vector3(rechts.X, 0f, rechts.Z).LengthSquared() > 1e-4f ? rechts.Normalized() : Vector3.Right;
        }
        var auf = _nachlauf <= 0f; // die Zunge ist nur vor der Zündung zu sehen
        // Spitze der Zunge: wandert in der ersten Hälfte des Vorlaufs vom Ansatz zur Traufe, hält dann dort (der Schweif holt auf)
        var spitze = Weich(_vorlauf / 0.5f);
        var sichtbar = Weich((_vorlauf - 0.03f) / 0.2f) * (1f - Weich((_vorlauf - 0.85f) / 0.15f)); // die Zunge selbst: kommt schnell, steht, zieht sich im letzten Siebtel zurück
        _bandStoff.SetShaderParameter("zeit", _zeit);
        BandAufbauen(auf ? spitze : 1f, auf ? sichtbar : 0f);
        // Funken: fliegen in Wellen den Bogen entlang (auch ein Stück über das Ziel hinaus), am dichtesten, wenn die Zunge steht
        var dicht = auf ? Weich(_vorlauf / 0.35f) * (1f - 0.4f * Weich((_vorlauf - 0.85f) / 0.15f)) : 0.7f * (1f - _nachlauf);
        for (var i = 0; i < Funken; i++)
        {
            var f = _funken[i];
            var an = dicht > (i + 0.5f) / Funken * 0.95f + 0.02f;
            if (f.Visible != an) f.Visible = an;
            if (!an) continue;
            var tempo = 0.5f + 0.5f * Streu(_saat, 20 + i);
            var u = Mathf.PosMod(_zeit * tempo + Streu(_saat, 40 + i), 1f);
            // die Funken fliegen höher als die Zunge, flattern seitlich und steigen am Ziel noch ein Stück auf
            var p = Bogen(u) + Vector3.Up * (Mathf.Sin(u * Mathf.Pi) * 1.0f + u * u * 0.9f) + new Vector3(Mathf.Sin(_zeit * 6f + i * 1.7f), Mathf.Sin(_zeit * 4.3f + i), Mathf.Cos(_zeit * 5.1f + i * 0.9f)) * 0.3f;
            f.GlobalPosition = p;
            var gr = 0.6f + 0.9f * Streu(_saat, 60 + i);
            f.Scale = Vector3.One * gr * Mathf.Clamp(Mathf.Sin(u * Mathf.Pi) * 1.6f, 0f, 1f);
        }
        // Flamme an der Traufe: wächst mit der Zunge von nichts auf eine große Flamme, nach der Zündung geht sie im Gebäudebrand auf
        var wuchs = auf ? 0.3f * Weich((_vorlauf - 0.2f) / 0.15f) + (TraufeMax - 0.3f) * Weich((_vorlauf - 0.4f) / 0.6f) :TraufeMax * (1f - Weich(_nachlauf / 0.9f));
        var an2 = wuchs > 0.03f;
        if (_traufe.FlammeAn != an2) _traufe.FlammeAn = an2;
        var skala = Mathf.Max(wuchs, 0.001f);
        if (!Mathf.IsEqualApprox(_traufe.Scale.X, skala)) _traufe.Scale = Vector3.One * skala;
        // nur ein weicher Hauch (Sorte Uebergreifen): die Traufenflamme hat kein Volumen, ihre Brand-Ballen stünden als einzelne, gleich große Wölkchen neben dem Volumenrauch
        var rauch = Mathf.Clamp(wuchs * 0.9f, 0f, 1f) * 0.35f;
        if (Mathf.Abs(_traufe.RauchStaerke - rauch) > 0.01f) _traufe.RauchStaerke = rauch;
    }

    private void BandAufbauen(float spitze, float deckung)
    {
        _bandNetz.ClearSurfaces();
        _bandStoff.SetShaderParameter("deck", deckung);
        if (deckung < 0.01f || spitze < 0.01f || GetViewport()?.GetCamera3D() is not { } kamera) return;
        // Zwei Bänder übereinander (das äußere breit, das innere schmaler und etwas versetzt): so wirkt die Zunge voll, nicht wie ein einzelner Streifen
        for (var k = 0; k < 2; k++)
        {
            _bandNetz.SurfaceBegin(Mesh.PrimitiveType.TriangleStrip);
            // Schweif: das Band reicht von der Spitze um 0,8 der Länge zurück (am Anfang vom Ansatz an)
            var ende = spitze;
            var anfang = Mathf.Max(0f, ende - 0.8f);
            var phase = k * 2.3f;
            for (var i = 0; i <= Streifen; i++)
            {
                var s = i / (float)Streifen;
                var u = Mathf.Lerp(anfang, ende, s);
                var mitte = Bogen(u);
                // Flackern: der Schweif schlägt quer zum Bogen hin und her, stärker zum Ende hin
                var flackern = Mathf.Sin(_zeit * 9f + s * 7f + _saat + phase) * 0.45f * (0.3f + s) + Mathf.Sin(_zeit * 15f + s * 13f + phase) * 0.15f * s;
                var vor = Bogen(Mathf.Min(u + 0.02f, 1f));
                var tangente = (vor - mitte).LengthSquared() > 1e-6f ? (vor - mitte).Normalized() : Vector3.Forward;
                var zurKamera = (kamera.GlobalPosition - mitte).Normalized();
                var breitenRichtung = tangente.Cross(zurKamera);
                breitenRichtung = breitenRichtung.LengthSquared() > 1e-6f ? breitenRichtung.Normalized() : Vector3.Right;
                // Breite: dick vor der Mitte des Bandes, spitz an der Spitze (s = 1) und schmal am Ansatz (s = 0); mindestens ein Meter, damit man sie bei Abstand 3 m sieht
                var breite = (0.8f + 2.0f * Mathf.Sin(Mathf.Pi * Mathf.Pow(s, 0.75f))) * Mathf.Lerp(0.7f, 1f, deckung) * (k == 0 ? 1f : 0.6f);
                var versatz = breitenRichtung.Cross(tangente).Normalized() * flackern;
                mitte += versatz + Vector3.Up * Mathf.Sin(s * Mathf.Pi) * (0.2f + 0.15f * k);
                // UV: x = Lauf (0 Schweif … 1 Spitze), y = quer (-1 … 1); der Shader macht daraus die Flamme
                _bandNetz.SurfaceSetUV(new Vector2(s, -1f));
                _bandNetz.SurfaceAddVertex(ToLocal(mitte + breitenRichtung * breite * 0.5f));
                _bandNetz.SurfaceSetUV(new Vector2(s, 1f));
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
