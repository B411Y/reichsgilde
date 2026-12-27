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
    private Node3D _kopf = null!, _halter = null!;
    private Node3D? _haar;
    private ShaderMaterial _mat = null!;
    private int _art, _kosten, _iter;
    private float _g, _d, _halt;
    private double _rest;
    private bool _aktiv;
    private bool _bart, _stadtbart;
    private Node3D? _koerper;
    private V _zuletzt, _kinn, _letztesKinn;
    private V[] _kinnformen = [];
    private int _zopfAb;
    private Q _drehung;
    private HaarKapsel[] _huelle = new HaarKapsel[3];
    private HaarKapsel[] _lokal = [];
    private readonly Vector4[] _winkel = new Vector4[4];
    private readonly Vector3[] _gelenk = new Vector3[4];
    private readonly Vector4[] _anfang = new Vector4[10], _ende = new Vector4[10];
    private readonly List<Node3D> _sdf = new();
    private readonly List<HaarBartKette> _ketten = new();
    private readonly Vector3[] _versatz = new Vector3[2 * HaarBartKette.Anzahl];
    private static ulong _bild;
    private static int _frei;
    private static Vector3 God(V p) => new(p.X, p.Y, p.Z);

    private readonly ArrayMesh?[] _stufen = new ArrayMesh?[3];
    private MeshInstance3D _band = null!;
    private MeshInstance3D? _netz, _silberring;

    private HaarStreifen.Stufe? _fest, _stufe;
    private bool _fern;
    private Transform3D _poseM04;
    private Transform3D? _letzteHaarpose;
    private double _ruheM04;
    private bool _pauseM04;

    private V Aufhaengung(Q q, V ort) => ort + V.Transform(_kinn, q);

    public bool KinnBinden(float[] anker, float[] netz)
    {
        _kinnformen = HaarBartKette.Kinnformen(MemoryMarshal.Cast<float, V4>(anker),
            MemoryMarshal.Cast<float, V4>(netz), _zopfAb);
        return _kinnformen.Length == 16;
    }

    public void KinnSetzen(float[] formen)
    {
        _kinn = V.Zero;
        for (int i = 0; i < _kinnformen.Length; i++) _kinn += _kinnformen[i] * formen[i];
        _mat.SetShaderParameter("formw", formen);
        _mat.SetShaderParameter("kinnweg", God(_kinn));
    }

    // Die Engstelle bei TFX-Punkt 28 liegt auf Kettenglied 8. Das Band und der
    // Torus verwenden dieselbe Achse, auch ohne Nahsimulation und beim Stufenwechsel.
    private void RingSetzen(Vector3 mitte, Vector3 unten, float mass)
    {
        if (_silberring == null) return;
        var achse = unten.LengthSquared() > 1e-12f ? unten.Normalized() : Vector3.Down;
        var basis = new Basis(new Quaternion(Vector3.Down, achse));
        _silberring.GlobalTransform = new Transform3D(basis * Basis.FromScale(new Vector3(1, 2.4f, 1) * mass), mitte);
        _mat.SetShaderParameter("ring_mitte", mitte);
        _mat.SetShaderParameter("ring_achse", achse);
    }

    private void RingRuhe(Transform3D tr)
    {
        var k = _ketten[0];
        RingSetzen(tr * God(k.Ruhe(8) + _kinn), tr.Basis * God(k.Ruhe(9) - k.Ruhe(7)), tr.Basis.Scale.Y);
    }

    internal static ArrayMesh Zeichnen(HaarStreifen.Netz netz, HaarLicht? licht = null)
    {
        using var daten = new Godot.Collections.Array();
        daten.Resize((int)Mesh.ArrayType.Max);
        daten[(int)Mesh.ArrayType.Vertex] = Array.ConvertAll(netz.Ort, God);
        daten[(int)Mesh.ArrayType.Normal] = Array.ConvertAll(netz.Tangente, God);
        daten[(int)Mesh.ArrayType.TexUV] = Array.ConvertAll(netz.Kennung, v => new Vector2(v.X, v.Y));
        daten[(int)Mesh.ArrayType.Index] = netz.Index;
        if (licht != null)
        {
            // Durchlass des Lichts je Punkt (haar_band.gdshader) und der Ton des Büschels, beides fest im Netz.
            var durch = new Color[netz.Ort.Length];
            var ton = new Vector2[netz.Ort.Length];
            float gruppe = 0;
            for (int i = 0; i < durch.Length; i += 2)
            {
                var w = licht.Durchlass(netz.Ort[i]);
                durch[i] = durch[i + 1] = new Color(w.X * .5f + .5f, w.Y * .5f + .5f, w.Z * .5f + .5f, w.W);
                if (Math.Abs(netz.Kennung[i].Y) < 1.5f) gruppe = HaarLicht.Gruppe(netz.Ort[i]); // an der Wurzel, gilt für das ganze Band
                ton[i] = ton[i + 1] = new Vector2(gruppe, 0);
            }
            // Haar, das viel kürzer ist als die Frisur (an der Stirn), wird feiner gezeichnet.
            var baender = new List<(int Ab, int Bis, float Lang)>();
            for (int ab = 0, i = 2; i <= durch.Length; i += 2)
            {
                if (i < durch.Length && Math.Abs(netz.Kennung[i].Y) >= 1.5f) continue;
                float lang = 0;
                for (int j = ab + 2; j < i; j += 2) lang += V.Distance(netz.Ort[j], netz.Ort[j - 2]);
                baender.Add((ab, i, lang));
                ab = i;
            }
            float ueblich = baender.Count == 0 ? 1 : baender.Select(b => b.Lang).OrderBy(l => l).ElementAt(baender.Count * 7 / 10);
            foreach (var (ab, bis, lang) in baender)
                for (int i = ab; i < bis; i++) ton[i].Y = 1 - Mathf.SmoothStep(.3f, .6f, lang / Math.Max(ueblich, 1e-6f));
            daten[(int)Mesh.ArrayType.Color] = durch;
            daten[(int)Mesh.ArrayType.TexUV2] = ton;
        }
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, daten);
        return mesh;
    }

    internal static bool ProbeOhneWurf, ProbeOhneBaender; // nur Prüfläufe (--portraetprobe=haar:)

    private int _leitstraehnen;

    /// <summary>Nur für Prüfläufe: Strähnen mit mindestens einem ungültigen Punkt (NaN, unendlich) in der Rechnung und alle Strähnen; Grund = Kennzahl der Suchfassung im vierten Wert.</summary>
    internal (int Ungueltig, int Alle, Dictionary<int, int> Grund) ProbeUngueltig()
    {
        var grund = new Dictionary<int, int>();
        if (_mat?.GetShaderParameter("positions").AsGodotObject() is not Texture2D tafel || tafel.GetImage() is not { } bild) return (0, 0, grund);
        var (breite, anzahl, ungueltig) = (bild.GetWidth(), 0, 0);
        for (int g = 0; g < _leitstraehnen; g++) // dahinter liegen Füllsträhnen und nie beschriebene Bildpunkte
        {
            var (schlecht, zahl) = (false, 0);
            for (int j = 0; j < 32; j++)
            {
                var c = bild.GetPixel((g * 32 + j) % breite, (g * 32 + j) / breite);
                if (float.IsFinite(c.R + c.G + c.B)) continue;
                schlecht = true;
                if (float.IsFinite(c.A)) zahl = Math.Max(zahl, (int)(c.A * 10));
            }
            anzahl++;
            if (!schlecht) continue;
            ungueltig++;
            grund[zahl] = grund.GetValueOrDefault(zahl) + 1;
        }
        return (ungueltig, anzahl, grund);
    }

    /// <summary>Nur für Prüfläufe: wie weit die gerechneten Strähnen von der Ruheform der Frisur abweichen, in Millimetern je Punktnummer.</summary>
    internal string ProbeAbweichung()
    {
        if (_bart || _band.Mesh is not ArrayMesh netz) return "";
        if (_mat.GetShaderParameter("positions").AsGodotObject() is not Texture2D tafel || tafel.GetImage() is not { } bild) return $"{_form} ohne Rechnung (art {_art})";
        using var felder = netz.SurfaceGetArrays(0);
        var (orte, kennung) = (felder[(int)Mesh.ArrayType.Vertex].AsVector3Array(), felder[(int)Mesh.ArrayType.TexUV].AsVector2Array());
        var tr = _kopf.GlobalTransform;
        var werte = new List<float>[32];
        for (int j = 0; j < 32; j++) werte[j] = [];
        var (summe, spitzen) = (Vector3.Zero, 0);
        for (int i = 0; i < orte.Length; i += 2)
        {
            int j = (int)Math.Abs(kennung[i].Y) - 1, nr = ((int)Math.Abs(kennung[i].X) - 1) % 8192 * 32 + j;
            if (j is < 0 or > 31) continue;
            var c = bild.GetPixel(nr % bild.GetWidth(), nr / bild.GetWidth());
            var weg = tr.Basis.Inverse() * (new Vector3(c.R, c.G, c.B) - tr * orte[i]) * 1000;
            werte[j].Add(weg.Length());
            if (j == 31) (summe, spitzen) = (summe + weg, spitzen + 1);
        }
        return $"{_form} art={_art} aktiv={_aktiv} Größe {tr.Basis.Scale.Y:0.00} Spitzen im Mittel {summe / Math.Max(1, spitzen):0} " + string.Join(" ", new[] { 3, 6, 10, 14, 18, 22, 26, 31 }.Where(j => werte[j].Count > 0)
            .Select(j => { werte[j].Sort(); return FormattableString.Invariant($"{j}:{werte[j][werte[j].Count / 2]:0.0}/{werte[j][werte[j].Count * 9 / 10]:0.0}"); }));
    }

    private static MeshInstance3D Anzeige(Node3D kopf, Material mat, bool wurf = false)
    {
        var mi = new MeshInstance3D { CastShadow = wurf ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off,
            CustomAabb = new Aabb(-Vector3.One * .55f, Vector3.One * 1.1f), MaterialOverride = mat };
        kopf.AddChild(mi);
        return mi;
    }

    private HaarStreifen.Stufe Ansicht()
    {
        if (_fest is { } stufe) return stufe;
        var kamera = GetViewport().GetCamera3D();
        float grenze = _fern ? 1.45f : 1.6f;
        _fern = kamera == null || kamera.GlobalPosition.DistanceSquaredTo(_kopf.GlobalPosition) > grenze * grenze;
        return _fern ? HaarStreifen.Stufe.Fern : HaarStreifen.Stufe.Nah;
    }

    private void Umschalten()
    {
        var stufe = Ansicht();
        if (_stufe == stufe) return;
        _stufe = stufe;
        _band.Mesh = _stufen[(int)stufe];
        _mat.SetShaderParameter("breite", HaarStreifen.Auswahl(_form, stufe).Breite);
        if (_netz != null) _netz.Visible = stufe != HaarStreifen.Stufe.Fern;
    }

    /// <summary>Ändert die Punkte aller Stufen in Ruheform (Kopfraum der Werkstatt, zwei Ecken je Punkt; UV.x nennt die Strähne), etwa damit das Haar auf einem Gewand liegt.</summary>
    internal void StufenAendern(Action<Vector3[], Vector2[]> aendern)
    {
        for (int i = 0; i < _stufen.Length; i++)
        {
            if (_stufen[i] is not { } alt) continue;
            using var daten = alt.SurfaceGetArrays(0);
            var punkte = daten[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            aendern(punkte, daten[(int)Mesh.ArrayType.TexUV].AsVector2Array());
            daten[(int)Mesh.ArrayType.Vertex] = punkte;
            var neu = new ArrayMesh();
            neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, daten);
            _stufen[i] = neu;
            if (_band.Mesh == alt) _band.Mesh = neu;
        }
    }

    private string _form = "";
    private Action? _starten;

    // Nur offene Längen und Spitzen brauchen die native Simulation. Die vier internen
    // Streifen bleiben unsichtbar. Ihr Material enthält die vom Addon verwaltete Positionstextur.
    private ShaderMaterial? Simulation(string pfad)
    {
        var haar = (Node3D)ClassDB.Instantiate("TressFXHair").AsGodotObject();
        _haar = haar;
        _halter.AddChild(haar);
        haar.SetProcess(false);
        haar.Set("material", _mat);
        haar.Set("import_scale", 1f);
        haar.Set("num_follow_hairs", 0);
        haar.Set("cast_hair_shadows", false);
        haar.Set("fixed_timestep", true);
        haar.Set("fixed_step_hz", 60f);
        var skel = _kopf.Call("_skelett_bauen", new Godot.Collections.Array(), _halter).AsGodotObject();
        haar.Set("hair_skeleton", skel);
        haar.Set("tfxbone_path", pfad.Replace(".tfx", ".tfxbone"));
        haar.Set("tfx_path", pfad);
        ShaderMaterial? aktiv = null;
        int zahl = 0;
        foreach (var kind in haar.GetChildren(true))
            if (kind is MeshInstance3D mi)
            {
                mi.Visible = false;
                aktiv ??= mi.MaterialOverride as ShaderMaterial;
                zahl++;
            }
        return zahl == 4 ? aktiv : null;
    }

    public bool Einrichten(Node3D halter, ShaderMaterial mat, string form, string pfad) =>
        BaenderAnlegen(halter, mat, form, pfad, null);

    // Draußen keine TressFX-Instanz. Die lange Flechte nutzt dieselbe Schwerkraft,
    // Kollision und Ringposition wie in der Vorschau, der kurze Flaum die Ruheform.
    internal bool Stadtbart(Node3D rumpf, ShaderMaterial mat, string form, string pfad) =>
        BaenderAnlegen(rumpf, mat, form, pfad, rumpf);

    private bool BaenderAnlegen(Node3D halter, ShaderMaterial mat, string form, string pfad, Node3D? rumpf)
    {
        _kopf = GetParent<Node3D>();
        _halter = halter;
        _form = form;
        _fest = OS.GetCmdlineUserArgs().FirstOrDefault(arg => arg.StartsWith("--haarstufe=", StringComparison.Ordinal)) switch
        {
            "--haarstufe=fern" => HaarStreifen.Stufe.Fern,
            "--haarstufe=nah" => HaarStreifen.Stufe.Nah,
            "--haarstufe=editor" => HaarStreifen.Stufe.Editor,
            _ => GetViewport().HasMeta("kopfeditor") ? HaarStreifen.Stufe.Editor :
                _kopf.GetParent() is BoneAttachment3D ? HaarStreifen.Stufe.Nah : null
        };
        _stadtbart = rumpf != null;
        if (_stadtbart) _fest = form == "zwergin_lang" ? null : HaarStreifen.Stufe.Fern;
        _mat = mat;
        ProcessPriority = 80;
        var roh = Godot.FileAccess.GetFileAsBytes(pfad);
        if (rumpf != null) roh = HaarAnpassung.Entpacken(roh);
        if (roh.Length < 160 || BitConverter.ToInt32(roh, 8) != 32) return false;
        int n = BitConverter.ToInt32(roh, 4), ab = BitConverter.ToInt32(roh, 12); _leitstraehnen = n;
        if (n < 1 || n > 8192 || ab != 160 || ab > roh.Length - 512 * n) return false;
        var punkte = MemoryMarshal.Cast<byte, V4>(roh.AsSpan(ab, n * 512));
        // Am Stufe-20-Körper liegt die Brust weiter vorn als am Vorschaubild.
        // Ab dem Kinn die freie Flechte über die Brust führen. Wurzeln bleiben
        // am Kopf, Ring und Kette entstehen aus denselben angepassten Punkten.
        if (_stadtbart && form == "zwergin_lang")
            foreach (ref var punkt in punkte)
                punkt.Z += .044f * Mathf.SmoothStep(.075f, .21f, -punkt.Y);
        using var datei = JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://daten/haar_physik.json"));
        var daten = datei.RootElement;
        _bart = daten.GetProperty("baerte").TryGetProperty(form, out var eintrag);
        if (_bart) _koerper = rumpf ?? (_kopf.GetParent() as HaarBartKopf)?.Koerper;
        if (!_bart && !daten.GetProperty("formen").TryGetProperty(form, out eintrag)) return false;
        string stufe = eintrag.GetProperty("stufe").GetString()!;
        var p = daten.GetProperty("stufen").GetProperty(stufe);
        int ketten = eintrag.TryGetProperty("ketten", out var k) || eintrag.TryGetProperty("staebe", out k) ? k.GetInt32() : 0;
        if (!_bart)
        {
            using var katalog = JsonDocument.Parse(Godot.FileAccess.GetFileAsString("res://daten/haar_frisuren.json"));
            var kopf = katalog.RootElement.GetProperty("koepfe").GetProperty(_kopf.GetMeta("haar_kopf").AsString());
            var hals = Halskuerzung.Fuer(_kopf.GetMeta("haar_hals").AsString());
            var stoff = KleiderKatalog.Kollision(_kopf.GetMeta("haar_kleidung").AsString(), hals);
            _lokal = [.. KopfVorschau.Koerperkapseln(kopf, hals), .. stoff];
            _huelle = new HaarKapsel[_lokal.Length];
            _koerper = _kopf.GetParent() is BoneAttachment3D halterKopf ? halterKopf.GetParent<Node3D>()
                : _kopf.HasMeta("haar_koerper") ? _kopf.GetMeta("haar_koerper").As<Node3D>() : null;
            _mat.SetShaderParameter("fest_ab", eintrag.TryGetProperty("fest_ab", out var festAb) ? festAb.GetInt32() : n);
            _mat.SetShaderParameter("fest_bis", eintrag.TryGetProperty("fest_bis", out var festBis) ? festBis.GetInt32() : n);
        }
        _mat.SetShaderParameter("kapsel_zahl", _huelle.Length);
        _art = stufe == "Keine" ? 1 : stufe == "Leicht" ? 2 : ketten > 0 ? 4 : 3;
        _kosten = stufe == "Voll" ? 2 : 1;
        _g = p.GetProperty("schwerkraft").GetSingle();
        _d = p.GetProperty("daempfung").GetSingle();
        _iter = p.GetProperty("laengen").GetInt32();
        _mat.SetShaderParameter("kopf_art", 1);
        _mat.SetShaderParameter("flaum", form == "zwergin_flaum");
        _mat.SetShaderParameter("spitzen_ab", p.GetProperty("spitzen_ab").GetSingle());
        int start = ketten == 0 ? n : eintrag.GetProperty("ab_leitstraehne").GetInt32();
        if (ketten is < 0 or > 4 or 3 || start < 0 || (ketten > 0 && start >= n)) return false;
        // Die Bänder werfen Schatten auf Stirn, Schläfen, Ohren und Hals. Sich selbst dunkeln sie über HaarLicht ab.
        _band = Anzeige(_kopf, _mat, wurf: !_stadtbart && !ProbeOhneWurf);
        _band.Visible = !ProbeOhneBaender;
        var licht = new HaarLicht(punkte, _lokal.AsSpan(0, Math.Min(3, _lokal.Length)));
        foreach (var stufeBild in Enum.GetValues<HaarStreifen.Stufe>())
        {
            if (_fest is { } fest ? stufeBild != fest : stufeBild == HaarStreifen.Stufe.Editor) continue;
            var plan = HaarStreifen.Auswahl(form, stufeBild);
            var netz = HaarStreifen.Bauen(punkte, plan, start, ketten >= 2, ketten == 4);
            if (form == "m04" && stufeBild == HaarStreifen.Stufe.Editor)
                netz = HaarStreifen.EditorM04(netz, eintrag.GetProperty("editor_lod").GetString()!);
            _stufen[(int)stufeBild] = Zeichnen(netz, licht);
            GD.Print($"[haar] {form} {stufeBild} Bänder={netz.Index.Length / (6 * (plan.Punkte - 1))} Punkte={netz.Index.Length / (6 * (plan.Punkte - 1)) * plan.Punkte} Dreiecke={netz.Index.Length / 3}");
        }
        if (form == "f08" && _fest != HaarStreifen.Stufe.Fern)
        {
            if (n < 1664) return false;
            _netz = Anzeige(_kopf, new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/haar_netz.gdshader") });
            _netz.Mesh = Zeichnen(HaarStreifen.Haube(punkte));
        }
        Umschalten();
        if (_kopf.GetMeta("ruheform", false).AsBool())
        {
            _art = 1;
            _mat.SetShaderParameter("kopf_art", 1);
            return true;
        }
        if (ketten > 0)
        {
            float radius = eintrag.GetProperty("radius").GetSingle();
            var z = daten.GetProperty("zopf");
            _g = z.GetProperty("schwerkraft").GetSingle();
            _d = z.GetProperty("daempfung").GetSingle();
            _halt = z.GetProperty("fuehrung").GetSingle();
            _iter = z.GetProperty("laengen").GetInt32();
            _zopfAb = start;
            _mat.SetShaderParameter("zopf_ab", start);
            _mat.SetShaderParameter("stab", !_bart);
            for (int i = 0; i < ketten; i++)
                _ketten.Add(new(punkte, start, ketten == 1 ? 0 : 2 * (i % 2) - 1, radius,
                    !_bart, ketten == 4 ? (i < 2 ? -1 : 1) : 0));
            if (form == "zwergin_lang")
            {
                _silberring = Anzeige(_kopf, new StandardMaterial3D
                {
                    AlbedoColor = new Color("b4bec9"), Metallic = .86f, Roughness = .36f
                });
                _silberring.Name = "Silberring";
                _silberring.Mesh = new TorusMesh
                {
                    InnerRadius = .0052f, OuterRadius = .0076f, Rings = 32, RingSegments = 12
                };
                RingRuhe(_kopf.GlobalTransform);
            }
        }
        else if (_art is 2 or 3 && _fest != HaarStreifen.Stufe.Fern)
        {
            // Im Spiel erst beim ersten freien Nahplatz native Puffer und Kollision anlegen.
            var parameter = p.Clone();
            _starten = () => Starten(pfad, parameter);
        }
        GD.Print($"[haar] {form} {stufe} Ketten={ketten} Leitsträhnen={n}");
        return true;
    }

    // Beim Flaum folgen auch die simulierten Spitzen demselben Kinn wie die Kapsel.
    private Transform3D Simulationspose(Transform3D tr) => _bart ? tr.TranslatedLocal(God(_kinn)) : tr;

    private void Starten(string pfad, JsonElement p)
    {
        _halter.GlobalTransform = Simulationspose(_kopf.GlobalTransform);
        var material = Simulation(pfad);
        if (material == null || _haar == null)
        {
            GD.PushError($"[haar] {_form} TressFX-Material fehlt, bleibe in der Ruheform");
            _art = 1;
            return;
        }
        _band.MaterialOverride = material;
        // TressFX kann das Material mit der Positionstextur duplizieren.
        // Auch dann müssen Farbe, Mimik und Stufe am sichtbaren Flaum ankommen.
        if (material != _mat)
        {
            _mat = material;
            _kopf.Call("_band_material_setzen", material);
        }
        var haar = _haar;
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
        // P5 bleibt ohne Wetterfreigabe abgeschaltet.
        haar.Set("wind_magnitude", p.TryGetProperty("wind_magnitude", out var wind) ? wind.GetSingle() : 0f);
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

    private void Kapseln(Q drehung, V ort, Q? koerper = null)
    {
        if (_bart) HaarKapsel.KinnHalsBrust(_huelle, drehung, ort, _kinn, koerper);
        else for (int i = 0; i < _lokal.Length; i++)
        {
            var c = _lokal[i];
            var q = i < 2 ? drehung : koerper ?? Q.Identity;
            _huelle[i] = new(ort + V.Transform(c.A, q), ort + V.Transform(c.B, q), c.Radius);
        }
        if (_stadtbart)
        {
            var brust = _huelle[2];
            var vor = V.Transform(V.UnitZ * .044f, koerper ?? Q.Identity);
            _huelle[2] = brust with { A = brust.A + vor, B = brust.B + vor };
        }
    }

    private bool Nah()
    {
        if (_stufe == HaarStreifen.Stufe.Fern || !_kopf.IsVisibleInTree() || GetViewport().GetCamera3D() is not { } kamera ||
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
        Umschalten();
        if (_art == 1) return;
        var tr = _kopf.GlobalTransform;
        float faktor = tr.Basis.Scale.Y;
        bool nah = float.IsFinite(faktor) && faktor > 1e-6f && Nah();
        // Ein sprunghafter Ansichtswechsel darf keine Geschwindigkeit an die Spitzen weitergeben.
        if (!_bart && _haar != null && _letzteHaarpose is { } alt &&
            (tr.Origin.DistanceSquaredTo(alt.Origin) > .09f || tr.Basis.Z.Normalized().Dot(alt.Basis.Z.Normalized()) < .75f))
            nah = false;
        _letzteHaarpose = tr;
        if (nah && _starten != null)
        {
            _starten();
            _starten = null;
            if (_art == 1) return;
        }
        if (nah && _haar != null) _halter.GlobalTransform = Simulationspose(tr);
        bool start = !_aktiv && nah;
        if (nah != _aktiv)
        {
            _aktiv = nah;
            _mat.SetShaderParameter("kopf_art", nah ? _art : 1);
            if (_haar != null)
            {
                if (nah) _haar.Call("reset_positions");
                _haar.SetProcess(nah);
                foreach (var s in _sdf) s.SetProcess(nah);
            }
        }
        if (_form == "m04" && _stufe == HaarStreifen.Stufe.Editor && _haar != null)
        {
            // Im Stand die letzte Positionstextur behalten. Beim Drehen ohne
            // reset_positions weiterrechnen, damit die Längen nicht springen.
            _ruheM04 = !nah || start || tr != _poseM04 ? 0 : _ruheM04 + Math.Min(delta, 3.0 / 60);
            _poseM04 = tr;
            bool pause = _ruheM04 >= 1.8;
            if (pause != _pauseM04)
            {
                _pauseM04 = pause;
                _haar.SetProcess(nah && !pause);
                foreach (var sdf in _sdf) sdf.SetProcess(nah && !pause);
            }
            if (pause) return;
        }
        if (!nah)
        {
            if (_silberring != null && faktor > 1e-6f) RingRuhe(tr);
            return;
        }
        var dreh = tr.Basis.Orthonormalized().GetRotationQuaternion();
        var q = new Q(dreh.X, dreh.Y, dreh.Z, dreh.W);
        var ort = new V(tr.Origin.X, tr.Origin.Y, tr.Origin.Z) / faktor;
        var rumpf = _koerper?.GlobalBasis.GetRotationQuaternion() ?? Quaternion.Identity;
        var koerper = new Q(rumpf.X, rumpf.Y, rumpf.Z, rumpf.W);
        Kapseln(q, ort, koerper);
        for (int i = 0; i < _huelle.Length; i++)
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
            foreach (var k in _ketten) k.Start(q, Aufhaengung(q, ort));
            _letztesKinn = _kinn;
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
            Kapseln(rot, pos, koerper);
            var wurzel = pos + V.Transform(V.Lerp(_letztesKinn, _kinn, u), rot);
            foreach (var k in _ketten) k.Takt(rot, wurzel, _huelle, _g, _d, _halt, _iter);
        }
        if (schritte > 0) { _zuletzt = ort; _drehung = q; _letztesKinn = _kinn; }
        for (int j = 0; j < _ketten.Count; j++)
        {
            var k = _ketten[j];
            if (!_bart)
            {
                var winkel = k.Lage * Q.Inverse(q);
                _winkel[j] = new(winkel.X, winkel.Y, winkel.Z, winkel.W);
                _gelenk[j] = God(ort + V.Transform(k.Ruhe(0), q)) * faktor;
                continue;
            }
            for (int i = 0; i < HaarBartKette.Anzahl; i++)
                _versatz[j * HaarBartKette.Anzahl + i] = i == 0 ? God(V.Transform(_kinn, q)) * faktor :
                    God(k.Ort[i] - ort - V.Transform(k.Ruhe(i), q)) * faktor;
        }
        if (!_bart)
        {
            _mat.SetShaderParameter("stab_winkel", _winkel);
            _mat.SetShaderParameter("stab_gelenk", _gelenk);
        }
        else _mat.SetShaderParameter("zopf_versatz", _versatz);
        if (_silberring != null)
        {
            var punkte = _ketten[0].Ort;
            RingSetzen(God(punkte[8]) * faktor, God(punkte[9] - punkte[7]), faktor);
        }
    }
}
