using Godot;
using Reichsgilde.Core.Dynastie;

namespace Reichsgilde;

// ═════════════════════════════════════════════════════════════════════════════
//  Augenklappe im lebenden Porträt (VS-1, kleine Abnahme)
//
//  Der Porträtkopf m_m1 (figuren/koepfe/m_m1) ist derselbe Kopf wie am Stadtkörper, nur im Maßstab 9,4098 und verschoben (Abgleich aller
//  1479 Punkte, Rest unter 0,001 mm). Die Klappe aus figuren/versehrung/klappe_stadt.glb kommt darum mit dieser Abbildung an den Kopf und hängt
//  mit der Skin des Kopfes ganz am Knochen „Kopf“ (nickt und dreht mit). Andere Porträtköpfe haben noch keine Klappe (Log).
// ═════════════════════════════════════════════════════════════════════════════

public partial class KopfVorschau
{
    private const float StadtZuPortraet = 9.4098f;
    private static readonly Vector3 StadtZuPortraetVersatz = new(0.0094f, -15.6422f, 0.056f);
    private static StandardMaterial3D? _klappenLeder;

    /// <summary>Setzt die Augenklappe auf diese Seite (null: keine). Nur am Kopf m_m1.</summary>
    public void KlappeSetzen(Koerperseite? seite)
    {
        if (_kopf is null) return;
        foreach (var alt in _kopf.FindChildren("Versehrung_*", nameof(MeshInstance3D), true, false)) alt.QueueFree();
        if (seite is not { } s) return;
        if (_kopf.FindChild("m_m1_Kopf", true, false) is not MeshInstance3D haut || haut.Skin is null)
        {
            GD.Print("[versehrung] Porträtkopf ohne Klappe (nur m_m1 eingepasst)");
            return;
        }
        var skelett = haut.GetNodeOrNull<Skeleton3D>(haut.Skeleton);
        var bind = -1;
        for (var i = 0; i < haut.Skin.GetBindCount() && bind < 0; i++)
            if (haut.Skin.GetBindName(i) == "Kopf" || skelett is not null && haut.Skin.GetBindBone(i) == skelett.FindBone("Kopf")) bind = i;
        if (bind < 0 || GD.Load<PackedScene>("res://assets/modelle/figuren/versehrung/klappe_stadt.glb") is not { } szene) return;
        _klappenLeder ??= new StandardMaterial3D { AlbedoColor = new Color(0.20f, 0.13f, 0.08f), Roughness = 0.78f };
        var wurzel = szene.Instantiate<Node3D>();
        var k = s == Koerperseite.Links ? "_l" : "_r";
        foreach (var name in new[] { "schale" + k, "riemen" + k })
        {
            if (wurzel.FindChild(name, true, false) is not MeshInstance3D quelle) continue;
            var netz = new ArrayMesh();
            for (var f = 0; f < quelle.Mesh.GetSurfaceCount(); f++)
            {
                var a = quelle.Mesh.SurfaceGetArrays(f);
                var punkte = a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                for (var j = 0; j < punkte.Length; j++) punkte[j] = punkte[j] * StadtZuPortraet + StadtZuPortraetVersatz;
                a[(int)Mesh.ArrayType.Vertex] = punkte;
                var knochen = new int[punkte.Length * 4];
                var gewichte = new float[punkte.Length * 4];
                for (var j = 0; j < punkte.Length; j++) { knochen[j * 4] = bind; gewichte[j * 4] = 1; }
                a[(int)Mesh.ArrayType.Bones] = knochen;
                a[(int)Mesh.ArrayType.Weights] = gewichte;
                a[(int)Mesh.ArrayType.Tangent] = default;
                netz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a);
                netz.SurfaceSetMaterial(f, _klappenLeder);
            }
            haut.GetParent().AddChild(new MeshInstance3D
            {
                Name = "Versehrung_" + name, Mesh = netz, Skin = haut.Skin, Skeleton = haut.Skeleton, Transform = haut.Transform, Layers = haut.Layers,
            });
        }
        wurzel.Free();
    }
}
