using System.Text.Json;
using Godot;
using A = Godot.Mesh.ArrayType;

namespace Reichsgilde;

/// <summary>
/// Setzt die eine Handdatei des Baukastens (figuren/haende/hand.glb, nur links) an einen Körper ohne Hände: links wie sie ist, rechts gespiegelt.
/// Größe, Breite, Weite der Handwurzel und Hautfarbe am Handgelenk stehen je Körper in <c>game/daten/haende.json</c> (geschrieben von tools/modelle/haende/ansetzen.py).
/// Gerufen wird das an jeder Stelle, die einen Stadtkörper aufbaut: Straße und Räume (KoerperLaden), Fernfassung (Backfigur), Editor und Porträt (KleidprobeBauen).
/// Der Knoten führt die fünf Beugeformen der Haut nach: Ihr Regler hängt nur an der Drehung des Gelenks, darum stimmen auch Übergänge.
/// </summary>
public partial class Handansatz : Node
{
    internal const string Netzdatei = "res://assets/modelle/figuren/haende/hand.glb", Werte = "res://daten/haende.json";

    private sealed record Mass(float Massstab, float Breite, float Gelenk, float Staerke, float[] Ton, float[][] Ring_l, float[][] Ring_r);
    private sealed record Datei(Dictionary<string, Mass> Koerper);
    private readonly record struct Regler(MeshInstance3D Netz, int Form, int Knochen, Quaternion Ruhe);

    // Reihenfolge der Knochen in hand.glb
    private static readonly string[] Knochen = new[] { "lowerarm", "hand" }
        .Concat(new[] { "thumb", "index", "middle", "ring", "pinky" }.SelectMany(f => new[] { $"{f}_01", $"{f}_02", $"{f}_03", $"{f}_04_leaf" })).ToArray();
    /// <summary>Handachsen (x Daumen, y Finger, z Rücken) im Raum des Handknochens; rechts für das gespiegelte Netz.</summary>
    private static readonly Basis Links = new(new Vector3(0, 0, 1), Vector3.Up, new Vector3(-1, 0, 0));
    private static readonly Basis Rechts = new(new Vector3(0, 0, -1), Vector3.Up, new Vector3(1, 0, 0));
    /// <summary>Volle Wirkung einer Beugeform bei 100 Grad, siehe skelett.KORREKTUR_BEI.</summary>
    private static readonly float Voll = 1f / Mathf.Cos(Mathf.DegToRad(50f)) - 1f;

    private static Datei? _datei;
    private static Handhaltung? _haltungen;
    private static ArrayMesh? _links, _rechts;

    private Skeleton3D _skelett = null!;
    private readonly List<Regler> _regler = [];
    private readonly Handfolge[] _folge = [new(_haltungen ??= Handhaltung.Lies(Text())), new(_haltungen)]; // links, rechts
    private readonly HashSet<int> _finger = [];
    private static readonly Dictionary<(string Koerper, string Seite), ShaderMaterial> Stoffe = [];

    /// <summary>Netze beider Hände, links und rechts.</summary>
    internal MeshInstance3D[] Teile { get; private set; } = [];
    /// <summary>Fingerknochen stellt nur dieser Knoten, kein Clip und keine gemischte Standhaltung.</summary>
    internal bool Stellt(int knochen) => _finger.Contains(knochen);

    private static bool? _da;
    /// <summary>Sind Handdatei und Werte da? Ohne sie gibt es keine Stadtkörper. Was fehlt, steht einmal im Protokoll.</summary>
    internal static bool Da
    {
        get
        {
            if (_da is { } da) return da;
            var fehlt = new[] { Netzdatei, Werte }.Where(p => p == Netzdatei ? !ResourceLoader.Exists(p) : !Godot.FileAccess.FileExists(p)).ToArray();
            foreach (var pfad in fehlt) GD.PushError($"Hand des Baukastens fehlt: {pfad}");
            return (_da = fehlt.Length == 0).Value;
        }
    }

    private static string Text() => Godot.FileAccess.GetFileAsString(Werte);
    private static Datei Lies() => _datei ??= JsonSerializer.Deserialize<Datei>(Text(), new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

    /// <summary>Größe der Hand dieses Körpers gegen die Grundhand; so viel dicker oder dünner ist auch der Stiel, um den sich „Stab 40 mm“ schließt.</summary>
    internal static float Massstab(string koerper) => Da && Lies().Koerper.TryGetValue(koerper, out var wert) ? wert.Massstab : 1;

    /// <summary>Null, wenn der Körper noch seine alten Hände trägt (kein Eintrag in haende.json).</summary>
    /// <param name="rumpf">Körpernetz mit seiner Haut, vor dem Anziehen: Am Handring übernimmt die Hand deren Rauheit.</param>
    internal static Handansatz? Setzen(Skeleton3D sk, string koerper, MeshInstance3D rumpf)
    {
        if (!Lies().Koerper.TryGetValue(koerper, out var wert)) return null;
        if (_links is null)
        {
            var szene = GD.Load<PackedScene>(Netzdatei).Instantiate();
            _links = (ArrayMesh)szene.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>().Single().Mesh;
            szene.Free();
            _rechts = Spiegeln(_links);
        }
        var ansatz = new Handansatz { Name = "Handansatz", _skelett = sk };
        var teile = new List<MeshInstance3D>();
        float rauheit = (rumpf.Mesh.SurfaceGetMaterial(0) as BaseMaterial3D)?.Roughness ?? .9f;
        foreach (var (seite, netz, achsen, ring) in new[] { ("l", _links, Links, wert.Ring_l), ("r", _rechts!, Rechts, wert.Ring_r) })
        {
            var hand = sk.GetBoneGlobalRest(sk.FindBone("hand_" + seite));
            if (seite == "r") hand *= new Transform3D(new Basis(Handgriff.Rechtslage(sk)), Vector3.Zero);
            var lage = new Transform3D(hand.Basis.Orthonormalized() * achsen * Basis.FromScale(Vector3.One * wert.Massstab), hand.Origin);
            var bindung = new Skin();
            foreach (var k in Knochen)
            {
                int b = sk.FindBone($"{k}_{seite}");
                if (b < 0) throw new InvalidOperationException($"{koerper}: Knochen {k}_{seite} fehlt");
                if (k is not ("lowerarm" or "hand")) ansatz._finger.Add(b);
                bindung.AddBind(b, sk.GetBoneGlobalRest(b).AffineInverse() * lage);
            }
            var teil = new MeshInstance3D { Name = "Hand_" + seite, Mesh = netz, Skin = bindung, MaterialOverride = Stoffe.TryGetValue((koerper, seite), out var stoff) ? stoff : Stoffe[(koerper, seite)] = Stoff(wert, ring, rauheit) };
            teile.Add(teil);
            sk.AddChild(teil);
            teil.Skeleton = teil.GetPathTo(sk);
            teil.SetBlendShapeValue(teil.FindBlendShapeByName(wert.Breite < 1f ? "schmal" : "breit"), wert.Breite - 1f);
            teil.SetBlendShapeValue(teil.FindBlendShapeByName("gelenk"), wert.Gelenk - 1f);
            foreach (var (form, k) in new[] { ("gg_thumb", "thumb_02"), ("mg_index", "index_02"), ("mg_middle", "middle_02"), ("mg_ring", "ring_02"), ("mg_pinky", "pinky_02") })
            {
                int b = sk.FindBone($"{k}_{seite}");
                ansatz._regler.Add(new(teil, teil.FindBlendShapeByName(form), b, sk.GetBoneRest(b).Basis.Orthonormalized().GetRotationQuaternion()));
            }
        }
        ansatz.Teile = [.. teile];
        sk.AddChild(ansatz);
        sk.SkeletonUpdated += ansatz.Aktualisieren;
        ansatz.FingerStellen();
        return ansatz;
    }

    private static ShaderMaterial Stoff(Mass wert, float[][] ring, float rauheitArm)
    {
        var stoff = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/hand.gdshader") };
        stoff.SetShaderParameter("haut", GD.Load<Texture2D>("res://assets/modelle/figuren/haende/hand_ton.png"));
        stoff.SetShaderParameter("relief_bild", GD.Load<Texture2D>("res://assets/modelle/figuren/haende/hand_relief.png"));
        stoff.SetShaderParameter("ring", ring.Select(r => new Vector3(r[0], r[1], r[2])).ToArray());
        stoff.SetShaderParameter("ton", new Color(wert.Ton[0], wert.Ton[1], wert.Ton[2]).LinearToSrgb());
        stoff.SetShaderParameter("staerke", wert.Staerke);
        stoff.SetShaderParameter("rauheit_arm", rauheitArm);
        return stoff;
    }

    /// <summary>
    /// Finger beider Hände in Richtung einer geprüften Haltung (Ruhe, Faust, Zeigen …), der Rest des Arms bleibt. Der Weg dorthin steht fest
    /// (<see cref="Handhaltung.Weg"/>). <paramref name="stuecke"/>: Wegstücke in diesem Aufruf, für eine Bewegung je Bild ein Bruchteil; ohne Angabe gleich ans Ziel.
    /// </summary>
    /// <param name="seiten">„l“, „r“ oder beide.</param>
    public void Stellen(string haltung, float stuecke = float.PositiveInfinity, string seiten = "lr")
    {
        bool neu = false;
        foreach (char seite in seiten)
        {
            var folge = _folge[seite == 'l' ? 0 : 1];
            if (folge.Ziel == haltung && folge.Fertig) continue;
            folge.Nach(haltung);
            folge.Weiter(stuecke);
            neu = true;
        }
        if (neu) FingerStellen();
    }

    /// <summary>Beide Hände bekommen einen eigenen Stoff, der wie die Haut des Arms auf den Parameter <c>zielfarbe</c> hört.</summary>
    internal ShaderMaterial[] Umfaerbbar(Vector3 hautbezug) => Array.ConvertAll(Teile, teil =>
    {
        var stoff = (ShaderMaterial)teil.MaterialOverride.Duplicate();
        stoff.SetShaderParameter("umfaerben", 1f);
        stoff.SetShaderParameter("hautbezug_oklab", hautbezug);
        teil.MaterialOverride = stoff;
        return stoff;
    });

    /// <summary>Schreibt den Stand der Finger ins Skelett. Von außen nur nötig, wenn jemand das ganze Skelett zurückgesetzt hat.</summary>
    internal void FingerStellen()
    {
        foreach (string seite in new[] { "l", "r" })
        {
            var drehung = _folge[seite == "l" ? 0 : 1].Drehungen();
            for (int i = 0; i < drehung.Length; i++)
            {
                int b = _skelett.FindBone($"{Knochen[i + 2]}_{seite}");
                var q = drehung[i];
                // rechts gespiegelt: gleiche Beugung um x, Spreizen und Drehen umgekehrt
                var d = seite == "l" ? new Quaternion(q.X, q.Y, q.Z, q.W) : new Quaternion(q.X, -q.Y, -q.Z, q.W);
                _skelett.SetBonePoseRotation(b, _skelett.GetBoneRest(b).Basis.Orthonormalized().GetRotationQuaternion() * d.Normalized());
            }
        }
        Aktualisieren();
    }

    public void Aktualisieren()
    {
        foreach (var r in _regler)
        {
            var d = r.Ruhe.Inverse() * _skelett.GetBonePoseRotation(r.Knochen).Normalized();
            float stark = d.W * d.X > 0 ? (1f / Mathf.Max(Mathf.Abs(d.W), .3f) - 1f) / Voll : 0f;
            r.Netz.SetBlendShapeValue(r.Form, stark);
        }
    }

    public override void _ExitTree()
    {
        if (IsInstanceValid(_skelett)) _skelett.SkeletonUpdated -= Aktualisieren;
    }

    /// <summary>Rechte Hand aus der linken: x umgekehrt, Dreiecke andersherum. Einmal je Spielstart, alle Figuren teilen sich beide Netze.</summary>
    private static ArrayMesh Spiegeln(ArrayMesh quelle)
    {
        var neu = new ArrayMesh { BlendShapeMode = quelle.BlendShapeMode };
        for (int j = 0; j < quelle.GetBlendShapeCount(); j++) neu.AddBlendShape(quelle.GetBlendShapeName(j));
        static void Drehen(Godot.Collections.Array a)
        {
            foreach (var kanal in new[] { A.Vertex, A.Normal })
                if (a[(int)kanal].VariantType != Variant.Type.Nil)
                    a[(int)kanal] = Array.ConvertAll(a[(int)kanal].AsVector3Array(), p => new Vector3(-p.X, p.Y, p.Z));
            if (a[(int)A.Tangent].VariantType == Variant.Type.Nil) return;
            var t = a[(int)A.Tangent].AsFloat32Array();
            for (int i = 0; i < t.Length; i += 4) (t[i], t[i + 3]) = (-t[i], -t[i + 3]);
            a[(int)A.Tangent] = t;
        }
        for (int i = 0; i < quelle.GetSurfaceCount(); i++)
        {
            var a = quelle.SurfaceGetArrays(i);
            Drehen(a);
            var index = a[(int)A.Index].AsInt32Array();
            for (int d = 0; d < index.Length; d += 3) (index[d + 1], index[d + 2]) = (index[d + 2], index[d + 1]);
            a[(int)A.Index] = index;
            var formen = quelle.SurfaceGetBlendShapeArrays(i);
            foreach (var form in formen) Drehen(form);
            neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a, formen);
        }
        return neu;
    }
}
