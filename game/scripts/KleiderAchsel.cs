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
    internal sealed record Flaeche(Godot.Collections.Array Netz, Godot.Collections.Array<Godot.Collections.Array> Formen);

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
        var platz = new Dictionary<Vector3I, int>();
        var ort = new List<Vector3>();
        var punkt = new int[flaechen.Length][];
        for (int i = 0; i < flaechen.Length; i++)
            punkt[i] = flaechen[i].Netz[(int)A.Vertex].AsVector3Array().Select(v =>
            {
                var s = (Vector3I)(v * 50000).Round();
                if (platz.TryGetValue(s, out int n)) return n;
                ort.Add(v);
                return platz[s] = ort.Count - 1;
            }).ToArray();
        var anteil = ort.Select(p => schultern.Max(s => 1 - Mathf.SmoothStep(mass.AchselUmkreis * .55f, mass.AchselUmkreis, p.DistanceTo(s)))).ToArray();
        var nachbarn = new SortedSet<int>?[ort.Count];
        for (int i = 0; i < flaechen.Length; i++)
            foreach (var d in flaechen[i].Netz[(int)A.Index].AsInt32Array().Chunk(3))
                for (int j = 0; j < 3; j++)
                {
                    int p = punkt[i][d[j]], q = punkt[i][d[(j + 1) % 3]];
                    if (p == q) continue;
                    (nachbarn[p] ??= []).Add(q);
                    (nachbarn[q] ??= []).Add(p);
                }
        var ziele = Enumerable.Range(0, ort.Count).Where(p => anteil[p] > 0 && nachbarn[p] != null).ToArray();

        // Je Punkt alle Größen in einer Reihe: Lage, Normale und beides je Achselform, danach die Gewichte nach Bindung.
        int formen = alt.GetBlendShapeCount(), stellen = skin.GetBindCount(), kopf = 6 * (1 + formen);
        var wert = new float[ort.Count][];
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
        for (int runde = 0; runde < mass.AchselGlatt; runde++)
        {
            var neu = ziele.Select(p =>
            {
                var w = (float[])wert[p].Clone();
                float menge = .6f * anteil[p];
                for (int k = 0; k < w.Length; k++)
                {
                    float summe = 0;
                    foreach (int q in nachbarn[p]!) summe += wert[q][k];
                    w[k] += menge * (summe / nachbarn[p]!.Count - w[k]);
                }
                return w;
            }).ToArray();
            for (int j = 0; j < ziele.Length; j++) wert[ziele[j]] = neu[j];
        }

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
                var w = wert[punkt[i][j]];
                var beste = Enumerable.Range(0, stellen).OrderByDescending(b => w[kopf + b]).ThenBy(b => b).Take(breite).ToArray();
                float summe = beste.Sum(b => w[kopf + b]);
                for (int k = 0; k < breite; k++)
                {
                    float g = w[kopf + beste[k]] / summe;
                    knochen[j * breite + k] = g > 0 ? beste[k] : 0;
                    gewichte[j * breite + k] = g;
                }
            }
            netz[(int)A.Bones] = knochen;
            netz[(int)A.Weights] = gewichte;
        }
        return flaechen;
    }
}
