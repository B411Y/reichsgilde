using Godot;
using Reichsgilde.Core.Dynastie;

namespace Reichsgilde;

// ═════════════════════════════════════════════════════════════════════════════
//  Augenklappe im lebenden Porträt (VS-1, kleine Abnahme)
//
//  Eingepasst sind die acht Menschenköpfe (m_m1–m_m4, m_w1–m_w4): figuren/versehrung/klappe_mensch.glb, je Kopf und Seite Schale und Riemen im
//  Raum des Kopfs (tools/modelle/versehrung/klappe_koepfe.py). Die Porträtköpfe haben keine Skin; die Klappe hängt neben der Haut am selben Knoten und nickt und dreht mit ihm.
//  Die Gesichtsregler (Formschlüssel GR_*: Augen, Nase, Brauenwulst, Ohren …) verformen den Kopf; die Klappe bekommt dieselben Formschlüssel mit dem
//  weichen Mittel der Haut darunter, FormSetzen stellt sie dann mit. Lidschlag und Mimik verformen sie nicht. Andere Völker: noch keine Klappe (Log).
// ═════════════════════════════════════════════════════════════════════════════

public partial class KopfVorschau
{
    private static StandardMaterial3D? _klappenLeder;
    private (Node3D? Kopf, Koerperseite Seite, MeshInstance3D[] Teile) _klappe = (null, default, []);

    /// <summary>Leder mit Naht und abgegriffener Kante, für Porträt und Stadtkopf.</summary>
    internal static StandardMaterial3D KlappenLeder => _klappenLeder ??= new StandardMaterial3D
    {
        AlbedoTexture = GD.Load<Texture2D>("res://assets/texturen/versehrung/leder.png"), Roughness = 0.75f,
        TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic,
    };

    /// <summary>Setzt die Augenklappe auf diese Seite (null: keine).</summary>
    public void KlappeSetzen(Koerperseite? seite)
    {
        if (_kopf is null) return;
        // Die Tafeln zeigen dieselbe Person oft neu (erst leer, dann mit Versehrung): gebaute Teile nur aus- und einblenden.
        var bekannt = _klappe.Kopf == _kopf && seite == _klappe.Seite;
        foreach (var t in _klappe.Teile)
            if (IsInstanceValid(t)) t.Visible = bekannt;
        if (bekannt || seite is not { } s) return;
        foreach (var t in _klappe.Teile)
            if (IsInstanceValid(t)) t.QueueFree();
        var teile = new List<MeshInstance3D>();
        _klappe = (_kopf, s, []);
        var haut = Netze(_kopf).FirstOrDefault(m => m.Name.ToString().EndsWith("_Kopf", StringComparison.Ordinal));
        var kopf = haut?.Name.ToString()[..^"_Kopf".Length] ?? "";
        if (haut?.Mesh is not ArrayMesh netzHaut || !kopf.StartsWith("m_", StringComparison.Ordinal)
            || GD.Load<PackedScene>("res://assets/modelle/figuren/versehrung/klappe_mensch.glb") is not { } szene)
        {
            GD.Print($"[versehrung] Porträtkopf {kopf} ohne Klappe (nur Menschenköpfe eingepasst)");
            return;
        }
        var regler = Enumerable.Range(0, netzHaut.GetBlendShapeCount()).Where(i => netzHaut.GetBlendShapeName(i).ToString().StartsWith("GR_", StringComparison.Ordinal)).ToArray();
        var wurzel = szene.Instantiate<Node3D>();
        var k = (s == Koerperseite.Links ? "_l_" : "_r_") + kopf;
        foreach (var name in new[] { "schale" + k, "riemen" + k })
        {
            if (wurzel.FindChild(name, true, false) is not MeshInstance3D quelle) continue;
            var netz = new ArrayMesh { BlendShapeMode = Mesh.BlendShapeMode.Relative };
            foreach (var i in regler) netz.AddBlendShape(netzHaut.GetBlendShapeName(i));
            var a = quelle.Mesh.SurfaceGetArrays(0);
            var punkte = a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            netz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a, Reglerformen(netzHaut, regler, punkte, a));
            netz.SurfaceSetMaterial(0, KlappenLeder);
            var teil = new MeshInstance3D
            {
                Name = "Versehrung_" + name, Mesh = netz, Transform = haut.Transform, Layers = haut.Layers,
            };
            haut.GetParent().AddChild(teil);
            teile.Add(teil);
            for (var i = 0; i < regler.Length; i++) teil.SetBlendShapeValue(i, haut.GetBlendShapeValue(regler[i]));
        }
        wurzel.Free();
        _klappe = (_kopf, s, teile.ToArray());
    }

    /// <summary>
    /// Je Gesichtsregler die Verschiebung der Klappenpunkte: weiches Mittel (Glocke von 1,3 cm) der Verschiebung der Haut ringsum. So geht die Klappe als
    /// Ganzes mit, ohne Lidfalten oder Brauen nachzuzeichnen.
    /// </summary>
    private static Godot.Collections.Array<Godot.Collections.Array> Reglerformen(ArrayMesh haut, int[] regler, Vector3[] punkte, Godot.Collections.Array basis)
    {
        const float weite = 0.13f; // Porträtraum: 1 Einheit = 10,6 cm
        var ort = haut.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var formen = haut.SurfaceGetBlendShapeArrays(0);
        var relativ = haut.BlendShapeMode == Mesh.BlendShapeMode.Relative;
        var nah = new (int V, float W)[punkte.Length][];
        for (var j = 0; j < punkte.Length; j++)
        {
            var p = punkte[j];
            var l = Enumerable.Range(0, ort.Length).Select(v => (V: v, D: ort[v].DistanceSquaredTo(p))).OrderBy(q => q.D).Take(40)
                .Select(q => (q.V, W: Mathf.Exp(-q.D / (2 * weite * weite)))).ToArray();
            var summe = Mathf.Max(l.Sum(q => q.W), 1e-12f);
            nah[j] = l.Select(q => (q.V, q.W / summe)).ToArray();
        }
        var aus = new Godot.Collections.Array<Godot.Collections.Array>();
        foreach (var r in regler)
        {
            var form = formen[r][(int)Mesh.ArrayType.Vertex].AsVector3Array();
            var weg = new Vector3[punkte.Length];
            for (var j = 0; j < punkte.Length; j++)
                foreach (var (v, w) in nah[j]) weg[j] += (relativ ? form[v] : form[v] - ort[v]) * w;
            var f = new Godot.Collections.Array();
            f.Resize((int)Mesh.ArrayType.Max);
            f[(int)Mesh.ArrayType.Vertex] = weg;
            f[(int)Mesh.ArrayType.Normal] = new Vector3[punkte.Length];
            if (basis[(int)Mesh.ArrayType.Tangent].AsFloat32Array().Length > 0) f[(int)Mesh.ArrayType.Tangent] = new float[punkte.Length * 4];
            aus.Add(f);
        }
        return aus;
    }
}
