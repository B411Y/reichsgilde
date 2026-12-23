using Godot;
using A = Godot.Mesh.ArrayType;

namespace Reichsgilde;

/// <summary>
/// Hängt den Kragen als Ganzes an die obere Brust (spine_03). Leinen, Borte und die angrenzende Wolle sind eine Fläche mit fester
/// Farbgrenze. Zögen Arm und Hals verschieden an ihren Ecken, änderte sich die Breite beim Gehen um bis zu 2 cm.
/// Alle Dreiecke mit einem Weg zwischen der Innenlinie und 8 mm hinter dem Leinenrand bewegen sich darum starr, ebenso die Haut des Kopfnetzes
/// darunter. Zum Hals geht die Bindung über 25 mm Kantenweg in die bisherige über, zur Schulter vorn über 60 mm, hinten über
/// 30 mm, die Achselformen mit demselben Verlauf. Vorn sind einzelne Dreiecke 55 mm lang und klappen bei kürzerem Übergang um. Hinten reicht
/// ein langer Übergang bis in die Achselfalte und lässt sie aufklaffen.
/// </summary>
internal static class KleiderKragenbindung
{
    private const float Rand = .008f, Hals = .025f, Schulter = .06f, Hinten = .03f;
    private const int Glaettung = 6;

    /// <param name="flaechen">Fertig geteilte Flächen des Oberteils vor der Stoffzugabe, ihre Gewichte und Formen werden geändert.</param>
    /// <returns>Eigene Fassung des Kopfnetzes mit angepasster Halsbindung.</returns>
    internal static ArrayMesh Binden(KleiderFlaeche[] flaechen, ArrayMesh kopf, Func<int, float> kopfweg, Skin skin, Skin kopfskin, Skeleton3D sk, Kleidmass mass, bool relativ)
    {
        var netz = kopf.SurfaceGetArrays(0);
        var hals = KleiderFlaeche.Leer(1, netz[(int)A.Bones].AsInt32Array().Length / netz[(int)A.Vertex].AsVector3Array().Length);
        hals.Orte[0].AddRange(netz[(int)A.Vertex].AsVector3Array());
        hals.Knochen.AddRange(netz[(int)A.Bones].AsInt32Array());
        hals.Gewichte.AddRange(netz[(int)A.Weights].AsFloat32Array());
        hals.Index.AddRange(netz[(int)A.Index].AsInt32Array());

        var alle = flaechen.Append(hals).ToArray();
        var (punkt, schluessel) = KleiderKragenplan.Nummerieren(alle.Select(f => f.Orte[0].Select(p => new System.Numerics.Vector3(p.X, p.Y, p.Z)).ToArray()).ToArray());
        var ort = new Vector3[schluessel.Length];
        for (int i = 0; i < alle.Length; i++) for (int e = 0; e < punkt[i].Length; e++) ort[punkt[i][e]] = alle[i].Orte[0][e];

        int bis = Mathf.RoundToInt((mass.KragenLeinen - mass.HalsInnen + Rand) / KleiderKragenplan.Wegmass);
        var kopfwege = Enumerable.Range(0, hals.Orte[0].Count).Select(e => Mathf.RoundToInt(kopfweg(e))).ToArray();
        var fest = new bool[ort.Length];
        var kanten = new SortedSet<ulong>();
        for (int i = 0; i < alle.Length; i++)
            for (int d = 0; d < alle[i].Index.Count; d += 3)
            {
                int a = alle[i].Index[d], b = alle[i].Index[d + 1], c = alle[i].Index[d + 2];
                int Weg(int e) => i == flaechen.Length ? kopfwege[e] : alle[i].Weg[e];
                // Unter dem Ansatz liegt die Haut des Kopfnetzes auch jenseits des Rands. Sie bleibt mit ihm zusammen.
                bool starr = Math.Max(Weg(a), Math.Max(Weg(b), Weg(c))) >= 0 && (i == flaechen.Length || Math.Min(Weg(a), Math.Min(Weg(b), Weg(c))) <= bis);
                (a, b, c) = (punkt[i][a], punkt[i][b], punkt[i][c]);
                if (starr) fest[a] = fest[b] = fest[c] = true;
                if (a != b) kanten.Add(KleiderKragenplan.Kante(a, b));
                if (b != c) kanten.Add(KleiderKragenplan.Kante(b, c));
                if (c != a) kanten.Add(KleiderKragenplan.Kante(c, a));
            }
        var weite = new float[ort.Length];
        for (int p = 0; p < ort.Length; p++) weite[p] = Mathf.Lerp(Hinten, Schulter, Mathf.SmoothStep(-.06f, 0, ort[p].Z - mass.HalsZ));
        for (int i = 0; i < alle.Length; i++)
            for (int e = 0; e < punkt[i].Length; e++)
                if (i == flaechen.Length || alle[i].Weg[e] < 0) weite[punkt[i][e]] = Hals;
        var frei = Verlauf(ort, fest, weite, kanten);

        int Platz(Skin s) => Enumerable.Range(0, s.GetBindCount()).First(b => (s.GetBindBone(b) >= 0 ? s.GetBindBone(b) : sk.FindBone(s.GetBindName(b))) == sk.FindBone("spine_03"));
        for (int i = 0; i < alle.Length; i++)
        {
            var f = alle[i];
            f.Frei = System.Array.ConvertAll(punkt[i], p => frei[p]);
            int brust = Platz(i == flaechen.Length ? kopfskin : skin);
            for (int e = 0; e < punkt[i].Length; e++)
            {
                float t = frei[punkt[i][e]];
                if (t >= 1) continue;
                var menge = new SortedDictionary<int, float> { [brust] = 1 - t };
                for (int k = e * f.Je; k < (e + 1) * f.Je; k++) menge[f.Knochen[k]] = menge.GetValueOrDefault(f.Knochen[k]) + f.Gewichte[k] * t;
                f.Binden(e, menge.Values.ToArray(), menge.Keys.ToArray());
                for (int k = 1; k < f.Orte.Length; k++)
                {
                    f.Orte[k][e] = relativ ? f.Orte[k][e] * t : f.Orte[0][e].Lerp(f.Orte[k][e], t);
                    f.Normalen[k][e] = relativ ? f.Normalen[k][e] * t : f.Normalen[0][e].Lerp(f.Normalen[k][e], t);
                }
            }
        }

        var neu = new ArrayMesh { BlendShapeMode = kopf.BlendShapeMode };
        for (int j = 0; j < kopf.GetBlendShapeCount(); j++) neu.AddBlendShape(kopf.GetBlendShapeName(j));
        netz[(int)A.Bones] = hals.Knochen.ToArray();
        netz[(int)A.Weights] = hals.Gewichte.ToArray();
        for (int i = 0; i < kopf.GetSurfaceCount(); i++)
        {
            neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, i == 0 ? netz : kopf.SurfaceGetArrays(i), kopf.SurfaceGetBlendShapeArrays(i),
                flags: kopf.SurfaceGetFormat(i) & Mesh.ArrayFormat.FlagUse8BoneWeights);
            neu.SurfaceSetName(i, kopf.SurfaceGetName(i));
        }
        return neu;
    }

    /// <summary>Anteil der bisherigen Bindung je Punkt: null am starren Kragen, eins ab der Übergangsweite.</summary>
    private static float[] Verlauf(Vector3[] ort, bool[] fest, float[] weite, SortedSet<ulong> kanten)
    {
        var nachbarn = new List<(int Punkt, float Laenge)>[ort.Length];
        for (int p = 0; p < ort.Length; p++) nachbarn[p] = [];
        foreach (ulong k in kanten)
        {
            int p = (int)(k >> 32), q = (int)(uint)k;
            float l = ort[p].DistanceTo(ort[q]);
            nachbarn[p].Add((q, l));
            nachbarn[q].Add((p, l));
        }
        var weit = new float[ort.Length];
        System.Array.Fill(weit, float.PositiveInfinity);
        var offen = new PriorityQueue<int, float>();
        for (int p = 0; p < ort.Length; p++) if (fest[p]) { weit[p] = 0; offen.Enqueue(p, 0); }
        while (offen.TryDequeue(out int p, out float s))
        {
            if (s > weit[p] || s > Schulter) continue;
            foreach (var (q, l) in nachbarn[p])
                if (s + l < weit[q]) { weit[q] = s + l; offen.Enqueue(q, s + l); }
        }
        var t = weit.Select((s, p) => Mathf.SmoothStep(0, weite[p], s)).ToArray();
        // Nachbarn auf kurzen Kanten brauchen fast denselben Anteil, sonst klappt im Übergang ein schmales Dreieck um.
        var rand = Enumerable.Range(0, t.Length).Where(p => t[p] > 0 && t[p] < 1).ToArray();
        for (int runde = 0; runde < Glaettung; runde++)
        {
            var neu = (float[])t.Clone();
            foreach (int p in rand)
            {
                float summe = 0, menge = 0;
                foreach (var (q, l) in nachbarn[p])
                {
                    float w = 1 / Mathf.Max(l * l, 4e-8f);
                    summe += w * t[q];
                    menge += w;
                }
                neu[p] = .5f * t[p] + .5f * summe / menge;
            }
            t = neu;
        }
        return t;
    }
}
