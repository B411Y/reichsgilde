using System.Text.Json;
using Godot;
using A = Godot.Mesh.ArrayType;

namespace Reichsgilde;

/// <summary>
/// Setzt die eine Handdatei des Baukastens (figuren/haende/hand.glb, nur links) an einen Körper ohne Hände: links wie sie ist, rechts gespiegelt.
/// Größe, Breite und Hautfarbe am Handgelenk stehen je Körper in <c>game/daten/haende.json</c> (geschrieben von tools/modelle/haende/ansetzen.py).
/// Der Knoten führt die fünf Beugeformen der Haut nach: Ihr Regler hängt nur an der Drehung des Gelenks, darum stimmen auch Übergänge.
/// </summary>
public partial class Handansatz : Node
{
    private sealed record Werte(float Massstab, float Breite, float Staerke, float[] Ton, float[][] Ring_l, float[][] Ring_r);
    private sealed record Datei(Dictionary<string, Werte> Koerper, Dictionary<string, float[][]> Haltungen, Dictionary<string, string> Zwischen);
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
    private static ArrayMesh? _links, _rechts;

    private Skeleton3D _skelett = null!;
    private readonly List<Regler> _regler = [];

    private static Datei Lies() => _datei ??= JsonSerializer.Deserialize<Datei>(Godot.FileAccess.GetFileAsString("res://daten/haende.json"),
        new JsonSerializerOptions { PropertyNameCaseInsensitive = true })!;

    /// <summary>Null, wenn der Körper noch seine alten Hände trägt (kein Eintrag in haende.json).</summary>
    public static Handansatz? Setzen(Skeleton3D sk, string koerper, float rauheitArm)
    {
        if (!Lies().Koerper.TryGetValue(koerper, out var wert)) return null;
        if (_links is null)
        {
            var szene = GD.Load<PackedScene>("res://assets/modelle/figuren/haende/hand.glb").Instantiate();
            _links = (ArrayMesh)szene.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>().Single().Mesh;
            szene.Free();
            _rechts = Spiegeln(_links);
        }
        var ansatz = new Handansatz { Name = "Handansatz", _skelett = sk };
        foreach (var (seite, netz, achsen, ring) in new[] { ("l", _links, Links, wert.Ring_l), ("r", _rechts!, Rechts, wert.Ring_r) })
        {
            var hand = sk.GetBoneGlobalRest(sk.FindBone("hand_" + seite));
            var lage = new Transform3D(hand.Basis.Orthonormalized() * achsen * Basis.FromScale(Vector3.One * wert.Massstab), hand.Origin);
            var bindung = new Skin();
            foreach (var k in Knochen)
            {
                int b = sk.FindBone($"{k}_{seite}");
                if (b < 0) throw new InvalidOperationException($"{koerper}: Knochen {k}_{seite} fehlt");
                bindung.AddBind(b, sk.GetBoneGlobalRest(b).AffineInverse() * lage);
            }
            var teil = new MeshInstance3D { Name = "Hand_" + seite, Mesh = netz, Skin = bindung, MaterialOverride = Stoff(wert, ring, rauheitArm) };
            sk.AddChild(teil);
            teil.Skeleton = teil.GetPathTo(sk);
            teil.SetBlendShapeValue(teil.FindBlendShapeByName("breite"), wert.Breite - 1f);
            foreach (var (form, k) in new[] { ("gg_thumb", "thumb_02"), ("mg_index", "index_02"), ("mg_middle", "middle_02"), ("mg_ring", "ring_02"), ("mg_pinky", "pinky_02") })
            {
                int b = sk.FindBone($"{k}_{seite}");
                ansatz._regler.Add(new(teil, teil.FindBlendShapeByName(form), b, sk.GetBoneRest(b).Basis.Orthonormalized().GetRotationQuaternion()));
            }
        }
        sk.AddChild(ansatz);
        sk.SkeletonUpdated += ansatz.Aktualisieren;
        ansatz.Stellen("Ruhe");
        return ansatz;
    }

    private static ShaderMaterial Stoff(Werte wert, float[][] ring, float rauheitArm)
    {
        var stoff = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/hand.gdshader") };
        stoff.SetShaderParameter("ton_bild", GD.Load<Texture2D>("res://assets/modelle/figuren/haende/hand_ton.png"));
        stoff.SetShaderParameter("relief_bild", GD.Load<Texture2D>("res://assets/modelle/figuren/haende/hand_relief.png"));
        stoff.SetShaderParameter("ring", ring.Select(r => new Vector3(r[0], r[1], r[2])).ToArray());
        stoff.SetShaderParameter("ton", new Vector3(wert.Ton[0], wert.Ton[1], wert.Ton[2]));
        stoff.SetShaderParameter("staerke", wert.Staerke);
        stoff.SetShaderParameter("rauheit_arm", rauheitArm);
        return stoff;
    }

    /// <summary>
    /// Feste Regel für jede Fingerbewegung: Welche Haltungen nacheinander anzufahren sind. In Faust und Zeigen und wieder heraus geht es nur über die
    /// Zwischenhaltung mit freiem Daumen (HandhaltungTests, messen_wege.py): Direkt in die Faust führe er durch den Zeigefinger.
    /// Zwischen zwei Einträgen je Gelenk auf dem kürzesten Weg überblenden (Slerp).
    /// </summary>
    public static string[] Weg(string von, string nach)
    {
        if (von == nach) return [von];
        var zwischen = Lies().Zwischen;
        return new[] { von, zwischen.GetValueOrDefault(von), zwischen.GetValueOrDefault(nach), nach }.OfType<string>().ToArray();
    }

    /// <summary>Finger beider Hände in eine geprüfte Haltung aus haende.json (Ruhe, Faust, Zeigen …), der Rest des Arms bleibt.</summary>
    public void Stellen(string haltung)
    {
        var drehung = Lies().Haltungen[haltung];
        foreach (string seite in new[] { "l", "r" })
            for (int i = 0; i < drehung.Length; i++)
            {
                int b = _skelett.FindBone($"{Knochen[i + 2]}_{seite}");
                var q = drehung[i];
                // rechts gespiegelt: gleiche Beugung um x, Spreizen und Drehen umgekehrt
                var d = seite == "l" ? new Quaternion(q[0], q[1], q[2], q[3]) : new Quaternion(q[0], -q[1], -q[2], q[3]);
                _skelett.SetBonePoseRotation(b, _skelett.GetBoneRest(b).Basis.Orthonormalized().GetRotationQuaternion() * d.Normalized());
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
