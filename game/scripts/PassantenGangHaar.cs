using Godot;
using A = Godot.Mesh.ArrayType;

namespace Reichsgilde;

/// <summary>Die langen Haarbahnen der Elben zusammen mit ihrem Ansatz aus
/// der vorhandenen Tracht an Kopf und Brust der Nahfigur binden.</summary>
internal static class PassantenGangHaar
{
    internal static MeshInstance3D Anlegen(Skeleton3D sk, MeshInstance3D haube, MeshInstance3D bahnen, bool frau)
    {
        int kopf = sk.FindBone("Head"), brust = sk.FindBone("spine_03");
        var haut = new Skin();
        foreach (int i in new[] { kopf, brust }) haut.AddBind(i, sk.GetBoneGlobalRest(i).AffineInverse());
        var netz = new ArrayMesh();
        foreach (var teil in new[] { haube, bahnen })
        {
            var a = teil.Mesh.SurfaceGetArrays(0);
            var v = a[(int)A.Vertex].AsVector3Array();
            var uv = a[(int)A.TexUV].AsVector2Array();
            var index = a[(int)A.Index].AsInt32Array().Chunk(3)
                .Where(d => d.All(i => Mathf.RoundToInt(uv[i].X) == 4)).SelectMany(d => d).ToArray();
            if (index.Length == 0) continue;
            var ids = index.Distinct().ToArray();
            var nummer = new int[v.Length];
            var b = new int[4 * ids.Length];
            var w = new float[b.Length];
            // Binderaum der beiden Elbenmodelle. Oberhalb des Nackens bleibt das
            // Haar am Kopf, darunter wandert die Bindung zum Schultergürtel.
            float oben = frau ? 1.657f : 1.848f;
            for (int j = 0; j < ids.Length; j++)
            {
                int i = ids[j];
                nummer[i] = j;
                float tiefe = oben - v[i].Y;
                float unten = Mathf.SmoothStep(.21f, .40f, tiefe);
                float versatz = frau ? Mathf.Lerp(.026f, .060f, unten) : Mathf.Lerp(.067f, .114f, unten);
                v[i] = new Vector3(v[i].X * .96f, (frau ? 1.895f : 1.996f) - tiefe, v[i].Z * 1.05f - versatz);
                if (teil == bahnen)
                {
                    float wurzel = 1 - Mathf.SmoothStep(.22f, .34f, tiefe);
                    v[i].X *= 1 - .39f * wurzel;
                    v[i].Y += .061f * wurzel;
                    v[i].Z -= .017f * wurzel;
                }
                b[4*j+1] = 1;
                w[4*j] = 1 - unten;
                w[4*j+1] = unten;
            }
            var daten = new Godot.Collections.Array();
            daten.Resize((int)A.Max);
            daten[(int)A.Vertex] = ids.Select(i => v[i]).ToArray();
            foreach (var feld in new[] { A.TexUV, A.TexUV2 })
                if (a[(int)feld].VariantType != Variant.Type.Nil)
                {
                    var werte = a[(int)feld].AsVector2Array();
                    daten[(int)feld] = ids.Select(i => werte[i]).ToArray();
                }
            var normalen = a[(int)A.Normal].AsVector3Array();
            var farben = a[(int)A.Color].AsColorArray();
            daten[(int)A.Normal] = ids.Select(i => normalen[i]).ToArray();
            daten[(int)A.Color] = ids.Select(i => farben[i]).ToArray();
            daten[(int)A.Bones] = b;
            daten[(int)A.Weights] = w;
            daten[(int)A.Index] = index.Select(i => nummer[i]).ToArray();
            netz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, daten);
        }
        var haar = new MeshInstance3D { Name = "Langhaar", Mesh = netz, Skin = haut,
            Skeleton = "..", MaterialOverride = bahnen.MaterialOverride };
        sk.AddChild(haar);
        return haar;
    }
}
