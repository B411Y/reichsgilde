using Godot;
using A = Godot.Mesh.ArrayType;

namespace Reichsgilde;

/// <summary>
/// Beruhigt die Achselfalte des Oberteils. Unter dem Stoff wird keine Haut gezeichnet, darum darf er dort von der Körperform
/// abweichen. Lage, Normalen, Achselformen und Gewichte werden im Umkreis des Schultergelenks über die Nachbarpunkte gemittelt.
/// Läuft nur für Körper mit <see cref="Kleidmass.AchselGlatt"/> über null.
/// </summary>
internal static class KleiderAchsel
{
    /// <param name="Hub">Kleinster Abstand des Stoffs zur Haut je Ecke, erst nach KleiderKragen.Einbauen gesetzt.</param>
    internal sealed record Flaeche(Godot.Collections.Array Netz, Godot.Collections.Array<Godot.Collections.Array> Formen, float[]? Hub = null);

    internal static Flaeche[] Glaetten(ArrayMesh alt, Skin skin, Skeleton3D sk, Kleidmass mass)
    {
        var flaechen = Enumerable.Range(0, alt.GetSurfaceCount())
            .Select(i => new Flaeche(alt.SurfaceGetArrays(i), alt.SurfaceGetBlendShapeArrays(i))).ToArray();
        var schultern = Enumerable.Range(0, skin.GetBindCount())
            .Where(b => (skin.GetBindBone(b) >= 0 ? skin.GetBindBone(b) : sk.FindBone(skin.GetBindName(b))) is var k
                && (k == sk.FindBone("upperarm_l") || k == sk.FindBone("upperarm_r")))
            .Select(b => skin.GetBindPose(b).AffineInverse().Origin).ToArray();
        if (schultern.Length != 2) throw new InvalidOperationException("Schultergelenke fehlen in der Bindung");

        // Geteilte Ecken an UV- und Materialnähten zu einem Punkt zusammenfassen, sonst reißt der Stoff dort auf.
        var lage = flaechen.Select(f => f.Netz[(int)A.Vertex].AsVector3Array()).ToArray();
        var (punkt, erste) = KleiderGlaettung.Verschmelzen(lage.Select(l => l.Select(v => (v.X, v.Y, v.Z)).ToArray()).ToArray());
        var ort = erste.Select(e => lage[e.Flaeche][e.Ecke]).ToArray();
        var anteil = ort.Select(p => schultern.Max(s => 1 - Mathf.SmoothStep(mass.AchselUmkreis * .55f, mass.AchselUmkreis, p.DistanceTo(s)))).ToArray();
        var (nachbarn, rand) = KleiderGlaettung.Nachbarschaft(ort.Length, punkt, flaechen.Select(f => f.Netz[(int)A.Index].AsInt32Array()).ToArray());
        // Die Halsnaht bleibt liegen: Dort schließen Kopfnetz und Kragenansatz an.
        var naht = rand.Where(p => anteil[p] > 0).Select(p => ort[p]).ToArray();
        for (int p = 0; p < anteil.Length; p++)
            if (anteil[p] > 0 && naht.Length > 0)
                anteil[p] *= Mathf.SmoothStep(0, mass.AchselUmkreis * .3f, naht.Min(q => q.DistanceTo(ort[p])));

        // Je Punkt alle Größen in einer Reihe: Lage, Normale und beides je Achselform, danach die Gewichte nach Bindung.
        int formen = alt.GetBlendShapeCount(), stellen = skin.GetBindCount(), kopf = 6 * (1 + formen);
        var wert = new float[ort.Length][];
        for (int i = 0; i < flaechen.Length; i++)
        {
            var reihen = new List<(Vector3[] V, Vector3[] N)> { (flaechen[i].Netz[(int)A.Vertex].AsVector3Array(), flaechen[i].Netz[(int)A.Normal].AsVector3Array()) };
            foreach (var form in flaechen[i].Formen) reihen.Add((form[(int)A.Vertex].AsVector3Array(), form[(int)A.Normal].AsVector3Array()));
            var knochen = flaechen[i].Netz[(int)A.Bones].AsInt32Array();
            var gewichte = flaechen[i].Netz[(int)A.Weights].AsFloat32Array();
            int breite = knochen.Length / punkt[i].Length;
            for (int j = 0; j < punkt[i].Length; j++)
            {
                if (wert[punkt[i][j]] != null) continue;
                var w = wert[punkt[i][j]] = new float[kopf + stellen];
                for (int k = 0; k < reihen.Count; k++)
                    for (int c = 0; c < 3; c++)
                    {
                        w[6 * k + c] = reihen[k].V[j][c];
                        w[6 * k + 3 + c] = reihen[k].N[j][c];
                    }
                for (int k = j * breite; k < (j + 1) * breite; k++) w[kopf + knochen[k]] += gewichte[k];
            }
        }
        KleiderGlaettung.Mitteln(wert, nachbarn, anteil, mass.AchselGlatt);

        for (int i = 0; i < flaechen.Length; i++)
        {
            var (netz, abweichung) = (flaechen[i].Netz, flaechen[i].Formen);
            for (int f = 0; f <= formen; f++)
            {
                var a = f == 0 ? netz : abweichung[f - 1];
                var (v, n) = (a[(int)A.Vertex].AsVector3Array(), a[(int)A.Normal].AsVector3Array());
                for (int j = 0; j < v.Length; j++)
                {
                    if (anteil[punkt[i][j]] <= 0) continue;
                    var w = wert[punkt[i][j]];
                    v[j] = new Vector3(w[6 * f], w[6 * f + 1], w[6 * f + 2]);
                    n[j] = new Vector3(w[6 * f + 3], w[6 * f + 4], w[6 * f + 5]);
                    if (f == 0 || alt.BlendShapeMode == Mesh.BlendShapeMode.Normalized) n[j] = n[j].Normalized();
                }
                a[(int)A.Vertex] = v;
                a[(int)A.Normal] = n;
            }
            var knochen = netz[(int)A.Bones].AsInt32Array();
            var gewichte = netz[(int)A.Weights].AsFloat32Array();
            int breite = knochen.Length / punkt[i].Length;
            for (int j = 0; j < punkt[i].Length; j++)
            {
                if (anteil[punkt[i][j]] <= 0) continue;
                var (k, g) = KleiderGlaettung.Binden(wert[punkt[i][j]], kopf, breite);
                k.CopyTo(knochen, j * breite);
                g.CopyTo(gewichte, j * breite);
            }
            netz[(int)A.Bones] = knochen;
            netz[(int)A.Weights] = gewichte;
        }
        return flaechen;
    }
}
