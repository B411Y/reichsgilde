using System.Runtime.InteropServices;
using Godot;
using A = Godot.Mesh.ArrayType;

namespace Reichsgilde;

/// <summary>Eine Netzfläche des Oberteils im Umbau. Spalte 0 von Orten und Normalen ist die Grundform, danach folgen die Achselformen.</summary>
internal sealed class KleiderFlaeche
{
    internal required List<Vector3>[] Orte { get; init; }
    internal required List<Vector3>[] Normalen { get; init; }
    internal required int Je { get; init; }                          // Knochen je Ecke
    internal List<int> Knochen = [];
    internal List<float> Gewichte = [];
    internal List<float>? Tangenten;
    internal List<Color>? Farben;
    internal List<Vector2>? Uv;
    internal List<int> Index = [];
    internal List<int> Punkt = [];                                   // Punktnummer im KleiderKragenplan, unter null ohne
    internal List<int> Weg = [];                                     // in KleiderKragenplan.Wegmass

    /// <summary>Anteil der ursprünglichen Bindung je Ecke, null am starren Kragen. Setzt KleiderKragenbindung.</summary>
    internal float[] Frei = [];

    internal static KleiderFlaeche Leer(int spalten, int je) => new()
    {
        Orte = Enumerable.Range(0, spalten).Select(_ => new List<Vector3>()).ToArray(),
        Normalen = Enumerable.Range(0, spalten).Select(_ => new List<Vector3>()).ToArray(), Je = je,
    };

    /// <summary>Liest eine Fläche des Körpers. Dreiecke, die ganz unter <paramref name="ab"/> liegen, fallen samt ihren Ecken weg.</summary>
    internal static KleiderFlaeche Aus(Godot.Collections.Array a, Godot.Collections.Array<Godot.Collections.Array> formen, int[] punkt, float ab)
    {
        var v = a[(int)A.Vertex].AsVector3Array();
        var (neu, wahl, index) = (new int[v.Length], new List<int>(v.Length), new List<int>());
        var alt = a[(int)A.Index].AsInt32Array();
        for (int d = 0; d < alt.Length; d += 3)
        {
            if (v[alt[d]].Y < ab && v[alt[d + 1]].Y < ab && v[alt[d + 2]].Y < ab) continue;
            for (int j = d; j < d + 3; j++)
            {
                int e = alt[j];
                if (neu[e] == 0) { wahl.Add(e); neu[e] = wahl.Count; }
                index.Add(neu[e] - 1);
            }
        }
        var ecken = wahl.ToArray();
        List<T> Nur<T>(T[] quelle, int je = 1)
        {
            var ziel = new T[ecken.Length * je];
            if (je == 1) for (int j = 0; j < ecken.Length; j++) ziel[j] = quelle[ecken[j]];
            else for (int j = 0; j < ecken.Length; j++) System.Array.Copy(quelle, ecken[j] * je, ziel, j * je, je);
            return [.. ziel];
        }
        var b = a[(int)A.Bones].AsInt32Array();
        int anzahl = b.Length / v.Length;
        return new()
        {
            Orte = [Nur(v), .. formen.Select(f => Nur(f[(int)A.Vertex].AsVector3Array()))],
            Normalen = [Nur(a[(int)A.Normal].AsVector3Array()), .. formen.Select(f => Nur(f[(int)A.Normal].AsVector3Array()))],
            Je = anzahl, Knochen = Nur(b, anzahl), Gewichte = Nur(a[(int)A.Weights].AsFloat32Array(), anzahl), Index = index, Punkt = Nur(punkt),
            Tangenten = a[(int)A.Tangent].VariantType == Variant.Type.Nil ? null : Nur(a[(int)A.Tangent].AsFloat32Array(), 4),
            Farben = a[(int)A.Color].VariantType == Variant.Type.Nil ? null : Nur(a[(int)A.Color].AsColorArray()),
            Uv = a[(int)A.TexUV].VariantType == Variant.Type.Nil ? null : Nur(a[(int)A.TexUV].AsVector2Array()),
        };
    }

    /// <summary>Behält die stärksten Knochen, zusammen ergeben sie eins.</summary>
    internal void Binden(int ecke, ReadOnlySpan<float> anteile, ReadOnlySpan<int> knochen)
    {
        int ab = ecke * Je;
        while (Knochen.Count < ab + Je) { Knochen.Add(0); Gewichte.Add(0); }
        Span<int> beste = stackalloc int[Je];
        int zahl = 0;
        for (int k = 0; k < anteile.Length; k++)
        {
            if (anteile[k] <= 0) continue;
            int s = zahl;
            while (s > 0 && anteile[k] > anteile[beste[s - 1]]) s--;
            if (s >= Je) continue;
            if (zahl < Je) zahl++;
            for (int t = zahl - 1; t > s; t--) beste[t] = beste[t - 1];
            beste[s] = k;
        }
        float summe = 0;
        for (int k = 0; k < zahl; k++) summe += anteile[beste[k]];
        for (int k = 0; k < Je; k++) (Knochen[ab + k], Gewichte[ab + k]) = k < zahl ? (knochen[beste[k]], anteile[beste[k]] / summe) : (0, 0);
    }

    /// <summary>Hängt eine Ecke zwischen p und q an.</summary>
    internal int Zwischen(int p, int q, float t, int punkt, int weg)
    {
        for (int k = 0; k < Orte.Length; k++)
        {
            Orte[k].Add(Orte[k][p].Lerp(Orte[k][q], t));
            var n = Normalen[k][p].Lerp(Normalen[k][q], t);
            Normalen[k].Add(k == 0 ? n.Normalized() : n);
        }
        for (int k = 0; k < 4; k++) Tangenten?.Add(Mathf.Lerp(Tangenten[4 * p + k], Tangenten[4 * q + k], t));
        Farben?.Add(Farben[p].Lerp(Farben[q], t));
        Uv?.Add(Uv[p].Lerp(Uv[q], t));
        var menge = new SortedDictionary<int, float>();
        for (int k = 0; k < Je; k++)
        {
            menge[Knochen[p * Je + k]] = menge.GetValueOrDefault(Knochen[p * Je + k]) + Gewichte[p * Je + k] * (1 - t);
            menge[Knochen[q * Je + k]] = menge.GetValueOrDefault(Knochen[q * Je + k]) + Gewichte[q * Je + k] * t;
        }
        Binden(Punkt.Count, menge.Values.ToArray(), menge.Keys.ToArray());
        Punkt.Add(punkt);
        Weg.Add(weg);
        return Punkt.Count - 1;
    }

    /// <summary>Übernimmt eine Ecke einer anderen Fläche mit gleichem Aufbau.</summary>
    internal int Kopieren(KleiderFlaeche von, int e)
    {
        for (int k = 0; k < Orte.Length; k++)
        {
            Orte[k].Add(von.Orte[k][e]);
            Normalen[k].Add(von.Normalen[k][e]);
        }
        for (int k = 0; k < 4; k++) Tangenten?.Add(von.Tangenten?[4 * e + k] ?? 0);
        Farben?.Add(von.Farben?[e] ?? default);
        Uv?.Add(von.Uv?[e] ?? default);
        for (int k = 0; k < Je; k++) { Knochen.Add(von.Knochen[e * von.Je + k]); Gewichte.Add(von.Gewichte[e * von.Je + k]); }
        Punkt.Add(von.Punkt[e]);
        Weg.Add(von.Weg[e]);
        return Punkt.Count - 1;
    }

    /// <summary>Teilt vorhandene Dreiecke an der Kante zwischen zwei Punkten, die neue Ecke liegt wie die der anderen Fläche.</summary>
    internal void Trennen(int p, int q, float t, KleiderFlaeche von, int ecke)
    {
        for (int d = 0, ende = Index.Count; d < ende; d += 3)
            for (int j = 0; j < 3; j++)
            {
                int a = Index[d + j], b = Index[d + (j + 1) % 3], c = Index[d + (j + 2) % 3];
                if (!(Punkt[a] == p && Punkt[b] == q || Punkt[a] == q && Punkt[b] == p)) continue;
                int m = Zwischen(a, b, Punkt[a] == p ? t : 1 - t, -1, von.Weg[ecke]);
                Normalen[0][m] = von.Normalen[0][ecke];
                (Index[d], Index[d + 1], Index[d + 2]) = (a, m, c);
                Index.AddRange([m, b, c]);
                break;
            }
    }

    /// <summary>Teilt die Dreiecke an den Kanten einer Runde des Plans.</summary>
    internal void Teilen(Dictionary<ulong, (int Punkt, int Weg)> kanten, bool[] enden)
    {
        var mitten = new Dictionary<ulong, int>();
        int Mitte(int p, int q)
        {
            int a = Punkt[p], b = Punkt[q];
            if (!enden[a] || !enden[b] || !kanten.TryGetValue(KleiderKragenplan.Kante(a, b), out var mitte)) return -1;
            // Feste Richtung, damit beide Seiten einer Naht dieselben Zahlen bekommen
            if (a > b) (p, q) = (q, p);
            if (!mitten.TryGetValue((ulong)p << 32 | (uint)q, out int n)) mitten[(ulong)p << 32 | (uint)q] = n = Zwischen(p, q, .5f, mitte.Punkt, mitte.Weg);
            return n;
        }
        // Das erste Teilstück ersetzt das Dreieck, die übrigen kommen ans Ende.
        var teile = new List<int>();
        for (int d = 0, ende = Index.Count; d < ende; d += 3)
        {
            int a = Index[d], b = Index[d + 1], c = Index[d + 2];
            bool ea = enden[Punkt[a]], eb = enden[Punkt[b]], ec = enden[Punkt[c]];
            if (!(ea && (eb || ec) || eb && ec)) continue;
            teile.Clear();
            KleiderKragenplan.Zerlegen(a, b, c, Mitte(a, b), Mitte(b, c), Mitte(c, a), teile);
            (Index[d], Index[d + 1], Index[d + 2]) = (teile[0], teile[1], teile[2]);
            for (int j = 3; j < teile.Count; j++) Index.Add(teile[j]);
        }
    }
}

/// <summary>
/// Kragen des Oberteils. Je Körper gibt es eine glatte Innenlinie (<see cref="Kleidmass.KragenLinie"/>). Jede Ecke bekommt den Weg
/// quer über die Dreiecksflächen bis zu dieser Linie als CUSTOM0.x, innen negativ. Hautgrenze, Leinen und Borte lesen alle diesen Wert.
/// Wo die Linie oberhalb der Halsnaht verläuft, setzt eine Stoffschicht über dem Kopfnetz den Kragen bis zu ihr fort.
/// Sie kommt in dieselbe Netzfläche und kostet keinen Zeichenaufruf. Die Wege stehen vorab gerechnet in <see cref="KleiderKragenplan"/>.
/// </summary>
internal static class KleiderKragen
{
    internal static MeshInstance3D Kopf(MeshInstance3D rumpf) =>
        rumpf.GetParent().GetChildren().OfType<MeshInstance3D>().Single(m => m.Name.ToString().EndsWith("_Kopf"));

    /// <summary>Halsabstand aus Breite und Höhe, bei breiten Schultern mit Tiefe. Er steuert nur noch die Weite des Oberteils.</summary>
    internal static float Halsmass(Vector3 p, Kleidmass mass)
    {
        float ab = (p.Y - mass.HalsY) * mass.HalsForm, flach = new Vector2(p.X, ab).Length();
        if (mass.HalsTiefe == 0) return flach;
        float nah = 1 - Mathf.SmoothStep(mass.KragenBorte + .004f, mass.KragenBorte + .024f, flach);
        return new Vector2(p.X, Mathf.Lerp(Mathf.Abs(ab), new Vector2(ab, (p.Z - mass.HalsZ) * mass.HalsTiefe).Length(), nah)).Length();
    }

    /// <summary>
    /// Kleinster Abstand des Stoffs zur Haut. Er steigt auf den letzten Millimetern vor dem Ausschnitt an.
    /// Eine Halsnaht innerhalb des Ausschnitts bleibt liegen, sonst klafft dort ein Schlitz zur Haut des Kopfnetzes.
    /// </summary>
    internal static float Hub(float weg, bool naht, Kleidmass mass) => naht && weg <= 0 ? 0 : mass.KragenAnsatz * Mathf.SmoothStep(-.008f, 0, weg);

    private static readonly HashSet<string> Gemeldet = [];

    /// <summary>Ecken und Dreiecke von Rumpf und Kopf, der Kopf steht zuletzt.</summary>
    private static (System.Numerics.Vector3[][] Lagen, int[][] Index, Godot.Collections.Array[] Netze) Netze(ArrayMesh rumpf, Mesh kopf)
    {
        var netze = Enumerable.Range(0, rumpf.GetSurfaceCount()).Select(rumpf.SurfaceGetArrays).Append(kopf.SurfaceGetArrays(0)).ToArray();
        return (netze.Select(a => MemoryMarshal.Cast<Vector3, System.Numerics.Vector3>(a[(int)A.Vertex].AsVector3Array()).ToArray()).ToArray(),
            netze.Select(a => a[(int)A.Index].AsInt32Array()).ToArray(), netze);
    }

    /// <summary>Prüfsumme über Rumpf, Kopf und Kragenmaße wie im Plan.</summary>
    internal static (string Summe, int Punkte) Netzsumme(ArrayMesh rumpf, Mesh kopf, Kleidmass mass)
    {
        var (lagen, index, _) = Netze(rumpf, kopf);
        var (punkt, schluessel) = KleiderKragenplan.Nummerieren(lagen);
        return (KleiderKragenplan.Summe(schluessel, punkt, index, mass), schluessel.Length);
    }

    private static System.Numerics.Vector3[] Schultern(Skin skin, Skeleton3D sk)
    {
        var ort = Enumerable.Range(0, skin.GetBindCount())
            .Where(b => (skin.GetBindBone(b) >= 0 ? skin.GetBindBone(b) : sk.FindBone(skin.GetBindName(b))) is var k
                && (k == sk.FindBone("upperarm_l") || k == sk.FindBone("upperarm_r")))
            .Select(b => skin.GetBindPose(b).AffineInverse().Origin).Select(p => new System.Numerics.Vector3(p.X, p.Y, p.Z)).ToArray();
        return ort.Length == 2 ? ort : throw new InvalidOperationException("Schultergelenke fehlen in der Bindung");
    }

    /// <summary>Rechnet den Plan frisch aus den Netzen, für die Datei und als Rückfall.</summary>
    internal static KleiderKragenplan Rechnen(ArrayMesh rumpf, Mesh kopf, Skin skin, Skeleton3D sk, Kleidmass mass)
    {
        var (lagen, index, _) = Netze(rumpf, kopf);
        return KleiderKragenplan.Rechnen(lagen, index, Schultern(skin, sk), mass);
    }

    /// <summary>Glättet die Achsel, schreibt den Weg zur Innenlinie in alle Flächen, verfeinert sie am Kragen und hängt den Ansatz über dem Kopfnetz an.</summary>
    /// <returns>Flächen des Rumpfs, je Punkt, ob er auf der Halsnaht liegt, und das Kopfnetz mit der Bindung des Kragens am Hals.</returns>
    internal static (KleiderFlaeche[] Flaechen, bool[] Naht, ArrayMesh Kopf) Bauen(ArrayMesh rumpf, MeshInstance3D kopf, Skin skin, Skeleton3D sk, Kleidmass mass)
    {
        var (lagen, index, netze) = Netze(rumpf, kopf.Mesh);
        var (punkt, schluessel) = KleiderKragenplan.Nummerieren(lagen);
        string datei = $"res://daten/kragen_{mass.Koerper}.json";
        var plan = Godot.FileAccess.FileExists(datei) ? KleiderKragenplan.Lesen(Godot.FileAccess.GetFileAsString(datei)) : null;
        if (plan?.Passt(mass.Koerper, KleiderKragenplan.Summe(schluessel, punkt, index, mass), schluessel.Length) != true)
        {
            if (Gemeldet.Add(mass.Koerper))
                GD.PushWarning($"[Stadtgewand] {datei} {(plan == null ? "fehlt oder ist unlesbar" : "passt nicht zum Körper")}, der Kragen wird langsam neu gerechnet. Abhilfe: tools/modelle/g1_kragendatei.py");
            plan = KleiderKragenplan.Rechnen(lagen, index, Schultern(skin, sk), mass);
        }

        int flaechenzahl = rumpf.GetSurfaceCount(), kopfstelle = flaechenzahl;
        // Verdeckte Dreiecke entfallen erst nach dem Bund, der höchstens wenige Zentimeter verschiebt. Beine und Füße gehen hier schon weg.
        var flaechen = Enumerable.Range(0, flaechenzahl).Select(i => KleiderFlaeche.Aus(netze[i], rumpf.SurfaceGetBlendShapeArrays(i), punkt[i], mass.RumpfVerdeckt - .05f)).ToArray();
        var wege = plan.WegListe();
        bool relativ = rumpf.BlendShapeMode == Mesh.BlendShapeMode.Relative;
        KleiderAchsel.Glaetten(flaechen, plan, !relativ, mass.AchselGlatt);
        foreach (var f in flaechen) foreach (int p in f.Punkt) f.Weg.Add(wege[p]);

        // Vom Kopfnetz nur den Ansatz: an der Naht die Ecken des Rumpfs samt Formen und Gewichten, sonst eigene mit den Bindungsnummern des Rumpfs
        var (amRumpf, naht) = (new bool[plan.Punkte], new bool[plan.Punkte + plan.Kanten.Sum(k => k.Length / 3)]);
        foreach (var liste in punkt[..kopfstelle]) foreach (int p in liste) amRumpf[p] = true;
        foreach (int p in punkt[kopfstelle]) naht[p] = amRumpf[p];
        var kopfIndex = index[kopfstelle];
        var wahl = KleiderKragenplan.Ansatz(System.Array.ConvertAll(kopfIndex, e => punkt[kopfstelle][e]), wege, amRumpf);
        var ansatz = KleiderFlaeche.Leer(flaechen[0].Orte.Length, flaechen[0].Je);
        if (flaechen[0].Tangenten != null) ansatz.Tangenten = [];
        if (flaechen[0].Farben != null) ansatz.Farben = [];
        if (flaechen[0].Uv != null) ansatz.Uv = [];
        if (wahl.Count > 0) AnsatzLesen(ansatz, wahl, flaechen, netze[kopfstelle], kopf, kopfIndex, punkt[kopfstelle], amRumpf, wege, skin, sk, relativ);

        int naechster = plan.Punkte;
        foreach (var runde in plan.Kanten)
        {
            var (kanten, enden) = (new Dictionary<ulong, (int, int)>(), new bool[naht.Length]);
            for (int k = 0; k < runde.Length; k += 3)
            {
                kanten[KleiderKragenplan.Kante(runde[k], runde[k + 1])] = (naechster, runde[k + 2]);
                naht[naechster++] = naht[runde[k]] && naht[runde[k + 1]];
                enden[runde[k]] = enden[runde[k + 1]] = true;
            }
            if (kanten.Count == 0) continue;
            foreach (var f in flaechen) f.Teilen(kanten, enden);
            ansatz.Teilen(kanten, enden);
        }
        if (wahl.Count > 0) AnsatzAnhaengen(ansatz, flaechen);
        var hals = KleiderKragenbindung.Binden(flaechen, (ArrayMesh)kopf.Mesh, e => wege[punkt[kopfstelle][e]], skin, kopf.Skin, sk, mass, relativ);
        return (flaechen, naht, hals);
    }

    private static void AnsatzLesen(KleiderFlaeche ansatz, List<int> wahl, KleiderFlaeche[] flaechen, Godot.Collections.Array netz, MeshInstance3D kopf, int[] kopfIndex, int[] punkt,
        bool[] amRumpf, int[] wege, Skin skin, Skeleton3D sk, bool relativ)
    {
        var (kv, kn) = (netz[(int)A.Vertex].AsVector3Array(), netz[(int)A.Normal].AsVector3Array());
        var (kb, kw) = (netz[(int)A.Bones].AsInt32Array(), netz[(int)A.Weights].AsFloat32Array());
        int je = kb.Length / kv.Length;
        int Knochen(Skin s, int k) => s.GetBindBone(k) >= 0 ? s.GetBindBone(k) : sk.FindBone(s.GetBindName(k));
        var nummer = Enumerable.Range(0, skin.GetBindCount()).GroupBy(k => Knochen(skin, k)).ToDictionary(g => g.Key, g => g.First());
        var bindung = Enumerable.Range(0, kopf.Skin.GetBindCount()).Select(k => nummer[Knochen(kopf.Skin, k)]).ToArray();
        // Erste Ecke des Rumpfs je Nahtpunkt des Ansatzes
        var gesucht = wahl.SelectMany(d => new[] { punkt[kopfIndex[d]], punkt[kopfIndex[d + 1]], punkt[kopfIndex[d + 2]] }).Where(p => amRumpf[p]).ToHashSet();
        var vorlage = new Dictionary<int, (KleiderFlaeche, int)>();
        foreach (var f in flaechen)
            for (int e = 0; e < f.Punkt.Count && vorlage.Count < gesucht.Count; e++)
                if (gesucht.Contains(f.Punkt[e])) vorlage.TryAdd(f.Punkt[e], (f, e));
        var neu = new Dictionary<int, int>();
        foreach (int d in wahl)
            for (int j = d; j < d + 3; j++)
            {
                int e = kopfIndex[j], p = punkt[e];
                if (!neu.TryGetValue(p, out int n))
                {
                    if (vorlage.TryGetValue(p, out var am)) n = ansatz.Kopieren(am.Item1, am.Item2);
                    else
                    {
                        n = ansatz.Punkt.Count;
                        for (int k = 0; k < ansatz.Orte.Length; k++)
                        {
                            ansatz.Orte[k].Add(k == 0 || !relativ ? kv[e] : Vector3.Zero);
                            ansatz.Normalen[k].Add(k == 0 || !relativ ? kn[e] : Vector3.Zero);
                        }
                        ansatz.Tangenten?.AddRange([0, 0, 0, 0]);
                        ansatz.Farben?.Add(new Color(0, 0, 0, 0));
                        ansatz.Uv?.Add(Vector2.Zero);
                        var menge = new SortedDictionary<int, float>();
                        for (int k = e * je; k < (e + 1) * je; k++) menge[bindung[kb[k]]] = menge.GetValueOrDefault(bindung[kb[k]]) + kw[k];
                        ansatz.Binden(n, menge.Values.ToArray(), menge.Keys.ToArray());
                        ansatz.Punkt.Add(p);
                        ansatz.Weg.Add(wege[p]);
                    }
                    neu[p] = n;
                }
                ansatz.Index.Add(n);
            }
    }

    // Beschneidet den Ansatz an der Linie und hängt ihn in die Fläche mit den meisten Nahtecken.
    private static void AnsatzAnhaengen(KleiderFlaeche ansatz, KleiderFlaeche[] flaechen)
    {
        const int grenze = KleiderKragenplan.Grenze;
        var gesucht = Enumerable.Range(0, ansatz.Punkt.Count).Where(e => ansatz.Weg[e] > grenze).Select(e => ansatz.Punkt[e]).ToHashSet();
        Dictionary<int, int> Lagen(KleiderFlaeche f)
        {
            var t = new Dictionary<int, int>();
            for (int e = 0; e < f.Punkt.Count; e++) if (gesucht.Contains(f.Punkt[e])) t.TryAdd(f.Punkt[e], e);
            return t;
        }
        var (ziel, platz) = flaechen.Select(f => (f, Lagen(f))).MaxBy(x => x.Item2.Count);
        var schnitte = new Dictionary<ulong, int>();
        var rest = new List<int>();
        for (int d = 0; d < ansatz.Index.Count; d += 3)
        {
            rest.Clear();
            for (int j = 0; j < 3; j++)
            {
                int x = ansatz.Index[d + j], y = ansatz.Index[d + (j + 1) % 3], wx = ansatz.Weg[x], wy = ansatz.Weg[y];
                if (wx > grenze)
                {
                    if (!platz.TryGetValue(ansatz.Punkt[x], out int n)) platz[ansatz.Punkt[x]] = n = ziel.Kopieren(ansatz, x);
                    rest.Add(n);
                }
                if (wx > grenze == wy > grenze) continue;
                ulong kante = KleiderKragenplan.Kante(x, y);
                if (!schnitte.TryGetValue(kante, out int m))
                {
                    var (p, q) = x < y ? (x, y) : (y, x);
                    float t = (grenze - ansatz.Weg[p]) / (float)(ansatz.Weg[q] - ansatz.Weg[p]);
                    int neu = ansatz.Zwischen(p, q, t, -1, grenze);
                    schnitte[kante] = m = ziel.Kopieren(ansatz, neu);
                    // An der Halsnaht endet dieselbe Kante auch in einem Dreieck des Rumpfs. Ohne die gemeinsame Ecke klafft dort ein Schlitz,
                    // weil der Stoff an der Linie angehoben ist und der Nahtpunkt dahinter liegen bleibt.
                    foreach (var f in flaechen) f.Trennen(ansatz.Punkt[p], ansatz.Punkt[q], t, ansatz, neu);
                }
                rest.Add(m);
            }
            for (int j = 2; j < rest.Count; j++) ziel.Index.AddRange([rest[0], rest[j - 1], rest[j]]);
        }
    }
}
