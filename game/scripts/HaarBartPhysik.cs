using Godot;
using System.Runtime.InteropServices;
using System.Text.Json;
using V = System.Numerics.Vector3;
using Q = System.Numerics.Quaternion;
using V4 = System.Numerics.Vector4;

namespace Reichsgilde;

/// <summary>Kopfhaar und Zwerginnenbärte der Nahvorschau. Läuft nach der Kopfpose, vor SDF (90) und TressFX (100).</summary>
public sealed partial class HaarBartPhysik : Node
{
    private Node3D _kopf = null!, _halter = null!, _haar = null!;
    private ShaderMaterial _mat = null!;
    private int _art, _kosten, _iter;
    private float _g, _d, _halt;
    private double _rest;
    private bool _aktiv;
    private bool _bart;
    private V _zuletzt;
    private Q _drehung;
    private readonly HaarKapsel[] _huelle = new HaarKapsel[3];
    private readonly Vector4[] _anfang = new Vector4[3], _ende = new Vector4[3];
    private readonly List<Node3D> _sdf = new();
    private readonly List<HaarBartKette> _ketten = new();
    private readonly Vector3[] _versatz = new Vector3[2 * HaarBartKette.Anzahl];
    private static ulong _bild;
    private static int _frei;
    private static Vector3 God(V p) => new(p.X, p.Y, p.Z);

    public bool Einrichten(Node3D halter, Node3D haar, ShaderMaterial mat, string form, string pfad)
    {
        _kopf = GetParent<Node3D>();
        _halter = halter;
        _haar = haar;
        _mat = mat;
        ProcessPriority = 80;
        _haar.SetProcess(false);
        var roh = Godot.FileAccess.GetFileAsBytes(pfad);
        if (roh.Length < 160 || BitConverter.ToInt32(roh, 8) != 32) return false;
        int n = BitConverter.ToInt32(roh, 4), ab = BitConverter.ToInt32(roh, 12);
        if (n < 1 || n > 8192 || ab < 0 || ab > roh.Length - 512 * n) return false;
        var punkte = MemoryMarshal.Cast<byte, V4>(roh.AsSpan(ab, n * 512));
        using var datei = JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://daten/haar_physik.json"));
        var daten = datei.RootElement;
        _bart = daten.GetProperty("baerte").TryGetProperty(form, out var eintrag);
        if (!_bart && !daten.GetProperty("formen").TryGetProperty(form, out eintrag)) return false;
        string stufe = eintrag.GetProperty("stufe").GetString()!;
        var p = daten.GetProperty("stufen").GetProperty(stufe);
        int ketten = eintrag.TryGetProperty("ketten", out var k) ? k.GetInt32() : 0;
        _art = stufe == "Keine" ? 1 : stufe == "Leicht" ? 2 : ketten > 0 ? 4 : 3;
        _kosten = stufe == "Voll" ? 2 : 1;
        _g = p.GetProperty("schwerkraft").GetSingle();
        _d = p.GetProperty("daempfung").GetSingle();
        _iter = p.GetProperty("laengen").GetInt32();
        _mat.SetShaderParameter("kopf_ruhe", Ruhebild(punkte, n, _bart ? .00068f : .00152f));
        _mat.SetShaderParameter("kopf_art", 1);
        _mat.SetShaderParameter("spitzen_ab", p.GetProperty("spitzen_ab").GetSingle());
        // Das Addon legt die Streifen schon beim Laden an. Ohne Simulationsschritt
        // setzt es aber keine Ausdehnung für die zunächst leeren Streifennetze.
        foreach (var kind in haar.GetChildren(true))
            if (kind is MeshInstance3D mi) mi.CustomAabb = new Aabb(-Vector3.One * .5f, Vector3.One);
        if (ketten > 0)
        {
            int start = eintrag.GetProperty("ab_leitstraehne").GetInt32();
            float radius = eintrag.GetProperty("radius").GetSingle();
            var z = daten.GetProperty("zopf");
            _g = z.GetProperty("schwerkraft").GetSingle();
            _d = z.GetProperty("daempfung").GetSingle();
            _halt = z.GetProperty("fuehrung").GetSingle();
            _iter = z.GetProperty("laengen").GetInt32();
            _mat.SetShaderParameter("zopf_ab", start);
            _mat.SetShaderParameter("zopf_paar", ketten == 2);
            for (int i = 0; i < ketten; i++)
                _ketten.Add(new(punkte, start, ketten == 1 ? 0 : 2 * i - 1, radius));
        }
        else if (_art > 1)
        {
            haar.Set("gravity", _g);
            haar.Set("damping", _d);
            haar.Set("global_stiffness", p.GetProperty("global").GetSingle());
            haar.Set("local_stiffness", p.GetProperty("lokal").GetSingle());
            haar.Set("global_range", p.GetProperty("range").GetSingle());
            haar.Set("vsp_coeff", p.GetProperty("vsp").GetSingle());
            haar.Set("length_iterations", _iter);
            haar.Set("local_iterations", p.GetProperty("lokal_schritte").GetInt32());
            haar.Set("collision_skip_root_vertices", _art == 2 ? 22 : 5);
            haar.Set("max_substeps", 3);
            haar.Set("wind_magnitude", 0f);
            Kapseln(Q.Identity, V.Zero);
            if (ClassDB.ClassExists("TressFXCollisionMesh"))
            {
                var liste = new Godot.Collections.Array();
                foreach (var h in _huelle)
                {
                    var knoten = (Node3D)ClassDB.Instantiate("TressFXCollisionMesh").AsGodotObject();
                    knoten.TopLevel = true;
                    knoten.Set("num_cells_x", 48);
                    knoten.Set("push_limit", .25f);
                    knoten.Set("collision_margin", 0f);
                    knoten.Set("mesh", new CapsuleMesh { Radius = h.Radius,
                        Height = V.Distance(h.A, h.B) + 2 * h.Radius, RadialSegments = 16, Rings = 6 });
                    _kopf.AddChild(knoten);
                    knoten.SetProcess(false);
                    _sdf.Add(knoten);
                    liste.Add(knoten);
                }
                haar.Set("collision_meshes", liste);
            }
        }
        Pose();
        GD.Print($"[haar] {form} {stufe} Ketten={ketten} Leitsträhnen={n}");
        return true;
    }

    // Dieselbe Reihenfolge und derselbe Zufallsstart wie _generate_follow_hairs.
    // 32 Ruhepunkte und sechs Folgehaar-Versätze pro Zeile, auch bei abgeschaltetem Compute.
    private static ImageTexture Ruhebild(ReadOnlySpan<V4> haare, int n, float radius)
    {
        var texel = new V4[n * 38];
        using var rng = new RandomNumberGenerator { Seed = 0 };
        for (int i = 0; i < n; i++)
        {
            var zeile = haare.Slice(i * 32, 32);
            zeile.CopyTo(texel.AsSpan(i * 38));
            var v = zeile[1] - zeile[0];
            var d = V.Normalize(new V(v.X, v.Y, v.Z));
            var a = V.Normalize(Math.Abs(d.Z) > .707f ? new V(0, -d.Z, d.Y) : new V(-d.Y, d.X, 0));
            var b = V.Cross(d, a);
            for (int j = 0; j < 6; j++)
                texel[i * 38 + 32 + j] = new V4(a * rng.RandfRange(-radius, radius)
                    + b * rng.RandfRange(-radius, radius), 0);
        }
        using var bild = Image.CreateFromData(38, n, false, Image.Format.Rgbaf, MemoryMarshal.AsBytes(texel.AsSpan()).ToArray());
        return ImageTexture.CreateFromImage(bild);
    }

    private void Pose()
    {
        _halter.GlobalTransform = _kopf.GlobalTransform;
        _mat.SetShaderParameter("kopf_welt", new Projection(_kopf.GlobalTransform));
        _mat.SetShaderParameter("kopf_welt_inv", new Projection(_kopf.GlobalTransform.AffineInverse()));
    }

    private void Kapseln(Q drehung, V ort)
    {
        if (_bart) HaarKapsel.KinnHalsBrust(_huelle, drehung, ort);
        else HaarKapsel.Koerper(_huelle, drehung, ort);
    }

    private bool Nah()
    {
        if (!_kopf.IsVisibleInTree() || GetViewport().GetCamera3D() is not { } kamera ||
            kamera.GlobalPosition.DistanceSquaredTo(_kopf.GlobalPosition) > 1.6f * 1.6f ||
            !kamera.IsPositionInFrustum(_kopf.GlobalPosition)) return false;
        // Stabil in Szenenreihenfolge. Eine volle oder zwei leichte Nahsimulationen.
        ulong bild = Engine.GetProcessFrames();
        if (bild != _bild) { _bild = bild; _frei = 2; }
        if (_frei < _kosten) return false;
        _frei -= _kosten;
        return true;
    }

    public override void _Process(double delta)
    {
        Pose();
        if (_art == 1) return;
        bool nah = Nah();
        bool start = !_aktiv && nah;
        if (nah != _aktiv)
        {
            _aktiv = nah;
            _mat.SetShaderParameter("kopf_art", nah ? _art : 1);
            if (_ketten.Count == 0)
            {
                if (nah) _haar.Call("reset_positions");
                _haar.SetProcess(nah);
                foreach (var s in _sdf) s.SetProcess(nah);
            }
        }
        if (!nah) return;
        var tr = _kopf.GlobalTransform;
        float faktor = tr.Basis.Scale.Y;
        var dreh = tr.Basis.Orthonormalized().GetRotationQuaternion();
        var q = new Q(dreh.X, dreh.Y, dreh.Z, dreh.W);
        var ort = new V(tr.Origin.X, tr.Origin.Y, tr.Origin.Z) / faktor;
        Kapseln(q, ort);
        for (int i = 0; i < 3; i++)
        {
            var h = _huelle[i];
            var a = God(h.A) * faktor;
            var b = God(h.B) * faktor;
            _anfang[i] = new(a.X, a.Y, a.Z, h.Radius * faktor);
            _ende[i] = new(b.X, b.Y, b.Z, 0);
            if (i < _sdf.Count)
            {
                var basis = new Basis(new Quaternion(Vector3.Up, (b - a).Normalized()));
                _sdf[i].GlobalTransform = new Transform3D(basis.Scaled(Vector3.One * faktor), (a + b) * .5f);
            }
        }
        _mat.SetShaderParameter("kapsel_a", _anfang);
        _mat.SetShaderParameter("kapsel_b", _ende);
        if (_ketten.Count == 0) return;
        if (start || delta > .15 || V.DistanceSquared(_zuletzt, ort) > .04f || Math.Abs(Q.Dot(q, _drehung)) < .85f)
        {
            foreach (var k in _ketten) k.Start(q, ort);
            _rest = 0;
            _zuletzt = ort;
            _drehung = q;
        }
        _rest = Math.Min(.05, _rest + delta);
        int schritte = (int)(_rest * 60);
        _rest -= schritte / 60.0;
        for (int j = 1; j <= schritte; j++)
        {
            float u = (float)j / schritte;
            var rot = Q.Slerp(_drehung, q, u);
            var pos = V.Lerp(_zuletzt, ort, u);
            Kapseln(rot, pos);
            foreach (var k in _ketten) k.Takt(rot, pos, _huelle, _g, _d, _halt, _iter);
        }
        if (schritte > 0) { _zuletzt = ort; _drehung = q; }
        for (int j = 0; j < _ketten.Count; j++)
        {
            var k = _ketten[j];
            for (int i = 0; i < HaarBartKette.Anzahl; i++)
                _versatz[j * HaarBartKette.Anzahl + i] = i == 0 ? Vector3.Zero :
                    God(k.Ort[i] - ort - V.Transform(k.Ruhe(i), q)) * faktor;
        }
        _mat.SetShaderParameter("zopf_versatz", _versatz);
    }
}
