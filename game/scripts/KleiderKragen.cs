using Godot;
using A = Godot.Mesh.ArrayType;

namespace Reichsgilde;

/// <summary>
/// Setzt den Kragen über die Halsnaht hinweg fort. Das Rumpfnetz endet an der Schulter mitten im Leinenring, darüber beginnt das
/// Kopfnetz mit bloßer Haut. Dessen Flächen zwischen Naht und Ausschnitt bekommen hier eine Stoffschicht, genau am Ausschnitt beschnitten.
/// Läuft nur für Körper mit <see cref="Kleidmass.KragenAnsatz"/> über null.
/// </summary>
internal static class KleiderKragen
{
    private readonly record struct Ecke(Vector3 V, Vector3 N, int[] B, float[] W);

    internal static float Halsmass(Vector3 p, Kleidmass mass)
    {
        var q = Stoffort(p, mass);
        return new Vector2(q.X, (q.Y - mass.HalsY) * mass.HalsForm).Length();
    }

    /// <summary>Stelle im Stoffmuster (UV2). Mit <see cref="Kleidmass.HalsTiefe"/> geht die Tiefe in den Halsabstand ein, sonst liefe der
    /// Kragenrand auf breiten Schultern gerade von vorn nach hinten und bekäme dort eine Ecke. Der Shader liest weiter nur zwei Werte,
    /// deshalb rückt die Höhe um diesen Anteil nach unten.</summary>
    internal static Vector2 Stoffort(Vector3 p, Kleidmass mass)
    {
        if (mass.HalsTiefe == 0) return new Vector2(p.X, p.Y);
        float ab = (mass.HalsY - p.Y) * mass.HalsForm, tief = (p.Z - mass.HalsZ) * mass.HalsTiefe;
        float nah = 1 - Mathf.SmoothStep(mass.KragenBorte + .004f, mass.KragenBorte + .024f, new Vector2(p.X, ab).Length());
        return new Vector2(p.X, mass.HalsY - Mathf.Lerp(ab, new Vector2(ab, tief).Length(), nah) / mass.HalsForm);
    }

    /// <summary>Kleinster Abstand des Stoffs zur Haut. Er steigt auf den letzten Millimetern vor dem Ausschnitt an.</summary>
    internal static float Abstand(float hals, Kleidmass mass) =>
        mass.KragenAnsatz * Mathf.SmoothStep(mass.HalsInnen - .008f, mass.HalsInnen, hals);

    internal static MeshInstance3D Kopf(MeshInstance3D rumpf) =>
        rumpf.GetParent().GetChildren().OfType<MeshInstance3D>().Single(m => m.Name.ToString().EndsWith("_Kopf"));

    private static Vector3I Platz(Vector3 v) => (Vector3I)(v * 50000).Round();

    /// <summary>Stoffstreifen über dem Kopfnetz oder null, wenn die Naht nirgends in den Kragen reicht.</summary>
    internal static Godot.Collections.Array? Streifen(ArrayMesh rumpf, MeshInstance3D kopf, Skin skin, Skeleton3D sk, Kleidmass mass)
    {
        var naht = new Dictionary<Vector3I, Vector3>();
        for (int i = 0; i < rumpf.GetSurfaceCount(); i++)
        {
            var r = rumpf.SurfaceGetArrays(i);
            var (rv, rn) = (r[(int)A.Vertex].AsVector3Array(), r[(int)A.Normal].AsVector3Array());
            for (int j = 0; j < rv.Length; j++) naht.TryAdd(Platz(rv[j]), rn[j]);
        }
        var a = kopf.Mesh.SurfaceGetArrays(0);
        var v = a[(int)A.Vertex].AsVector3Array();
        var n = a[(int)A.Normal].AsVector3Array();
        var b = a[(int)A.Bones].AsInt32Array();
        var w = a[(int)A.Weights].AsFloat32Array();
        int breite = b.Length / v.Length;
        int Knochen(Skin s, int k) => s.GetBindBone(k) >= 0 ? s.GetBindBone(k) : sk.FindBone(s.GetBindName(k));
        var ziel = Enumerable.Range(0, skin.GetBindCount()).GroupBy(k => Knochen(skin, k)).ToDictionary(g => g.Key, g => g.First());
        var bindung = Enumerable.Range(0, kopf.Skin.GetBindCount()).Select(k => ziel[Knochen(kopf.Skin, k)]).ToArray();

        // Von der Naht aus nur so weit, wie die Fläche außerhalb des Ausschnitts liegt. Der Hals selbst liegt innerhalb und trennt den Kopf ab.
        float grenze = mass.HalsInnen + .0002f;
        var dreiecke = a[(int)A.Index].AsInt32Array().Chunk(3).ToArray();
        var offen = new Queue<Vector3I>(v.Where(p => naht.ContainsKey(Platz(p)) && Halsmass(p, mass) > grenze).Select(Platz).Distinct());
        if (offen.Count == 0) return null;
        var bei = new Dictionary<Vector3I, List<int>>();
        for (int d = 0; d < dreiecke.Length; d++)
            foreach (int j in dreiecke[d])
            {
                if (!bei.TryGetValue(Platz(v[j]), out var liste)) bei[Platz(v[j])] = liste = [];
                liste.Add(d);
            }
        var erreicht = new HashSet<Vector3I>(offen);
        var gewaehlt = new SortedSet<int>();
        while (offen.TryDequeue(out var p))
            foreach (int d in bei[p])
            {
                gewaehlt.Add(d);
                foreach (int j in dreiecke[d])
                    if (Halsmass(v[j], mass) > grenze && erreicht.Add(Platz(v[j]))) offen.Enqueue(Platz(v[j]));
            }

        Ecke Lesen(int j) => new(v[j], naht.GetValueOrDefault(Platz(v[j]), n[j]),
            Enumerable.Range(j * breite, breite).Select(k => bindung[b[k]]).ToArray(), w[(j * breite)..((j + 1) * breite)]);
        Ecke Schnitt(Ecke x, Ecke y)
        {
            float von = 0, bis = 1;
            bool aussen = Halsmass(x.V, mass) > grenze;
            for (int i = 0; i < 16; i++)
            {
                float m = (von + bis) * .5f;
                if (Halsmass(x.V.Lerp(y.V, m), mass) > grenze == aussen) von = m; else bis = m;
            }
            var menge = new SortedDictionary<int, float>();
            for (int k = 0; k < breite; k++)
            {
                menge[x.B[k]] = menge.GetValueOrDefault(x.B[k]) + x.W[k] * (1 - von);
                menge[y.B[k]] = menge.GetValueOrDefault(y.B[k]) + y.W[k] * von;
            }
            var beste = menge.OrderByDescending(e => e.Value).ThenBy(e => e.Key).Take(breite).ToArray();
            float summe = beste.Sum(e => e.Value);
            return new(x.V.Lerp(y.V, von), x.N.Lerp(y.N, von).Normalized(),
                Enumerable.Range(0, breite).Select(k => k < beste.Length ? beste[k].Key : 0).ToArray(),
                Enumerable.Range(0, breite).Select(k => k < beste.Length ? beste[k].Value / summe : 0).ToArray());
        }
        var ecken = new List<Ecke>();
        var plaetze = new Dictionary<Vector3I, int>();
        int Ablegen(Ecke e)
        {
            if (plaetze.TryGetValue(Platz(e.V), out int i)) return i;
            ecken.Add(e);
            return plaetze[Platz(e.V)] = ecken.Count - 1;
        }
        var index = new List<int>();
        foreach (int d in gewaehlt)
        {
            var e = dreiecke[d].Select(Lesen).ToArray();
            var rest = new List<Ecke>();
            for (int j = 0; j < 3; j++)
            {
                var (x, y) = (e[j], e[(j + 1) % 3]);
                bool xa = Halsmass(x.V, mass) > grenze, ya = Halsmass(y.V, mass) > grenze;
                if (xa) rest.Add(x);
                if (xa != ya) rest.Add(Schnitt(x, y));
            }
            var platz = rest.Select(Ablegen).ToArray();
            for (int j = 2; j < platz.Length; j++)
                if (platz[0] != platz[j - 1] && platz[j - 1] != platz[j] && platz[0] != platz[j]) index.AddRange([platz[0], platz[j - 1], platz[j]]);
        }
        var aus = new Godot.Collections.Array();
        aus.Resize((int)A.Max);
        aus[(int)A.Vertex] = ecken.Select(e => e.V).ToArray();
        aus[(int)A.Normal] = ecken.Select(e => e.N).ToArray();
        aus[(int)A.TexUV] = new Vector2[ecken.Count];
        aus[(int)A.TexUV2] = ecken.Select(e => Stoffort(e.V, mass)).ToArray();
        aus[(int)A.Bones] = ecken.SelectMany(e => e.B).ToArray();
        aus[(int)A.Weights] = ecken.SelectMany(e => e.W).ToArray();
        aus[(int)A.Index] = index.ToArray();
        return aus;
    }
}
