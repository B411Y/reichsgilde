using Godot;

namespace Reichsgilde;

/// <summary>
/// Strumpfende im geneigten Schuh. Ein waagerechter Schnitt träfe den schrägen Schaft hinten zu tief und vorn zu hoch.
/// Darum endet der Strumpf auf einer Ebene knapp unter dem Schaftrand (<see cref="Kleidmass.StrumpfTief"/>), bleibt dort 3 mm innerhalb des Leders und folgt dem Fuß.
/// Über 20 mm oberhalb des Rands geht beides in die Form und Bindung der Wade über.
/// </summary>
internal static class KleiderStrumpf
{
    private const float Innen = .003f, Auslauf = .02f;

    internal sealed record Netz(List<Vector3> Orte, List<Vector3> Normalen, List<int> Knochen, List<float> Gewichte, List<int> Index);

    /// <param name="orte">Punkte des Strumpfs mit Stoffabstand, in Bindelage.</param>
    internal static Netz Einpassen(Vector3[] orte, Vector3[] normalen, int[] knochen, float[] gewichte, int[] index, Skeleton3D sk, Skin skin, Kleidmass mass)
    {
        int je = knochen.Length / orte.Length;
        float cos = Mathf.Cos(Mathf.DegToRad(mass.SchuhNeigung)), sin = Mathf.Sin(Mathf.DegToRad(mass.SchuhNeigung));
        var rand = mass.Schuh[0];
        var fuss = new[] { "l", "r" }.Select(s => sk.FindBone("foot_" + s)).ToArray();
        var ferse = fuss.Select(k => sk.GetBoneGlobalRest(k).Origin).ToArray();
        var ballen = new[] { "l", "r" }.Select(s => sk.GetBoneGlobalRest(sk.FindBone("ball_" + s)).Origin).ToArray();
        var platz = fuss.Select(k => Enumerable.Range(0, skin.GetBindCount())
            .First(i => skin.GetBindBone(i) == k || skin.GetBindName(i) == sk.GetBoneName(k))).ToArray();
        int Seite(Vector3 p) => p.X * ferse[0].X > 0 ? 0 : 1;
        // Lage im flachen Schuh wie in KleiderZubehoer.Schuhe, die Höhe zählt ab Schaftrand.
        (float Hoch, float Vor) Flach(Vector3 p)
        {
            var q = p - ferse[Seite(p)];
            return (q.Y * cos + q.Z * sin + ferse[0].Y + mass.SchuhHub - rand[0], q.Z * cos - q.Y * sin + ferse[0].Z);
        }

        var netz = new Netz([], [], [], [], []);
        int Ablegen(Vector3 ort, Vector3 normale, IEnumerable<(int Platz, float Anteil)> bindung)
        {
            int s = Seite(ort);
            var (hoch, vor) = Flach(ort);
            float anteil = 1 - Mathf.SmoothStep(0, Auslauf, hoch);
            if (anteil > 0)
            {
                // Schaftrand an dieser Stelle, um den Stoffabstand verkleinert
                float mitteZ = (rand[2] + rand[3]) * .5f, halbZ = (rand[3] - rand[2]) * .5f - Innen;
                float t = Mathf.Clamp((vor - ferse[s].Z) / (ballen[s].Z - ferse[s].Z), 0, 1.35f);
                float mitteX = Mathf.Lerp(ferse[s].X, ballen[s].X, t) + (rand.Length > 4 ? rand[4] * Mathf.Sign(ferse[s].X) : 0);
                float halbX = rand[1] * (1 + .12f * Mathf.Clamp((vor - mitteZ) / halbZ, -1, 1)) - Innen;
                float weit = new Vector2((ort.X - mitteX) / halbX, (vor - mitteZ) / halbZ).Length();
                if (weit > 1)
                {
                    float zug = (1 / weit - 1) * anteil, dvor = (vor - mitteZ) * zug;
                    ort += new Vector3((ort.X - mitteX) * zug, -dvor * sin, dvor * cos);
                }
            }
            var menge = new SortedDictionary<int, float> { [platz[s]] = anteil };
            foreach (var (k, w) in bindung) menge[k] = menge.GetValueOrDefault(k) + w * (1 - anteil);
            var beste = menge.Where(e => e.Value > 0).OrderByDescending(e => e.Value).ThenBy(e => e.Key).Take(je).ToArray();
            float summe = beste.Sum(e => e.Value);
            netz.Orte.Add(ort);
            netz.Normalen.Add(normale);
            for (int k = 0; k < je; k++)
            {
                netz.Knochen.Add(k < beste.Length ? beste[k].Key : 0);
                netz.Gewichte.Add(k < beste.Length ? beste[k].Value / summe : 0);
            }
            return netz.Orte.Count - 1;
        }

        IEnumerable<(int, float)> Bindung(int j, float anteil) => Enumerable.Range(j * je, je).Select(k => (knochen[k], gewichte[k] * anteil));
        var hoehe = orte.Select(p => Flach(p).Hoch + mass.StrumpfTief).ToArray();
        var ecken = new Dictionary<int, int>();
        var schnitte = new Dictionary<(int, int), int>();
        foreach (var d in index.Chunk(3))
        {
            var rest = new List<int>();
            for (int j = 0; j < 3; j++)
            {
                int a = d[j], b = d[(j + 1) % 3];
                if (hoehe[a] >= 0) rest.Add(ecken.TryGetValue(a, out int n) ? n : ecken[a] = Ablegen(orte[a], normalen[a], Bindung(a, 1)));
                if (hoehe[a] >= 0 == hoehe[b] >= 0) continue;
                var (von, bis) = a < b ? (a, b) : (b, a);
                if (!schnitte.TryGetValue((von, bis), out int m))
                {
                    float t = hoehe[von] / (hoehe[von] - hoehe[bis]);
                    schnitte[(von, bis)] = m = Ablegen(orte[von].Lerp(orte[bis], t), normalen[von].Lerp(normalen[bis], t).Normalized(),
                        Bindung(von, 1 - t).Concat(Bindung(bis, t)));
                }
                rest.Add(m);
            }
            for (int j = 2; j < rest.Count; j++) netz.Index.AddRange([rest[0], rest[j - 1], rest[j]]);
        }
        return netz;
    }
}
