using Godot;
using A = Godot.Mesh.ArrayType;

namespace Reichsgilde;

/// <summary>
/// Kragen des Oberteils. Je Körper gibt es eine glatte Innenlinie (<see cref="Kleidmass.KragenLinie"/>). Jede Ecke bekommt den Weg
/// quer über die Dreiecksflächen bis zu dieser Linie als CUSTOM0.x, innen negativ. Hautgrenze, Leinen und Borte lesen alle diesen Wert.
/// Wo die Linie oberhalb der Halsnaht verläuft, setzt eine Stoffschicht über dem Kopfnetz den Kragen bis zu ihr fort.
/// Sie kommt in dieselbe Netzfläche und kostet keinen Zeichenaufruf.
/// </summary>
internal static class KleiderKragen
{
    // Bis zu dieser Luftlinie wird der Weg über die Fläche gemessen, dahinter reicht die Luftlinie selbst.
    private const float Weite = .075f, Zelle = .02f, Fehler = .0005f;

    private sealed class Ecke
    {
        internal required float[] Werte;      // alle Eckdaten hintereinander, zuerst Lage und Normale
        internal required int[] Knochen;
        internal required float[] Gewichte;
        internal float Weg;
        internal bool Naht;                   // liegt auf der Halsnaht zum Kopfnetz
        internal Vector3 V => new(Werte[0], Werte[1], Werte[2]);
    }

    internal static MeshInstance3D Kopf(MeshInstance3D rumpf) =>
        rumpf.GetParent().GetChildren().OfType<MeshInstance3D>().Single(m => m.Name.ToString().EndsWith("_Kopf"));

    private static Vector3I Platz(Vector3 v) => (Vector3I)(v * 50000).Round();

    // Kleinster Abstand des Stoffs zur Haut. Er steigt auf den letzten Millimetern vor dem Ausschnitt an.
    // Eine Halsnaht innerhalb des Ausschnitts bleibt liegen, sonst klafft dort ein Schlitz zur Haut des Kopfnetzes.
    private static float Hub(Ecke e, Kleidmass mass) => e.Naht && e.Weg <= 0 ? 0 : mass.KragenAnsatz * Mathf.SmoothStep(-.008f, 0, e.Weg);

    /// <summary>Halsabstand aus Breite und Höhe, bei breiten Schultern mit Tiefe. Er steuert nur noch die Weite des Oberteils.</summary>
    internal static float Halsmass(Vector3 p, Kleidmass mass)
    {
        float ab = (p.Y - mass.HalsY) * mass.HalsForm, flach = new Vector2(p.X, ab).Length();
        if (mass.HalsTiefe == 0) return flach;
        float nah = 1 - Mathf.SmoothStep(mass.KragenBorte + .004f, mass.KragenBorte + .024f, flach);
        return new Vector2(p.X, Mathf.Lerp(Mathf.Abs(ab), new Vector2(ab, (p.Z - mass.HalsZ) * mass.HalsTiefe).Length(), nah)).Length();
    }

    /// <summary>Misst Wege auf den Flächen von Rumpf und Kopf rund um die Innenlinie.</summary>
    private sealed class Flaechenmass
    {
        private readonly List<(Vector3 A, Vector3 B, Vector3 C, Vector3 N)> _dreiecke = [];
        private readonly Dictionary<Vector3I, List<int>> _zellen = [];
        private readonly Vector3[] _linie;
        private readonly Vector3 _mitte;
        private readonly float[] _richtung;

        internal Flaechenmass(IEnumerable<(Vector3 A, Vector3 B, Vector3 C)> dreiecke, float[] linie)
        {
            _linie = linie.Chunk(3).Select(p => new Vector3(p[0], p[1], p[2])).ToArray();
            var raum = new Aabb(_linie[0], Vector3.Zero);
            foreach (var p in _linie) raum = raum.Expand(p);
            raum = raum.Grow(Weite + Zelle);
            foreach (var (a, b, c) in dreiecke)
            {
                var kasten = new Aabb(a, Vector3.Zero).Expand(b).Expand(c);
                var n = (c - a).Cross(b - a);      // Godot zählt Vorderseiten im Uhrzeigersinn
                if (!raum.Intersects(kasten.Grow(1e-4f)) || n.LengthSquared() < 1e-16f) continue;
                var (von, bis) = (Fach(kasten.Position), Fach(kasten.End));
                for (int x = von.X; x <= bis.X; x++)
                    for (int y = von.Y; y <= bis.Y; y++)
                        for (int z = von.Z; z <= bis.Z; z++)
                        {
                            if (!_zellen.TryGetValue(new(x, y, z), out var liste)) _zellen[new(x, y, z)] = liste = [];
                            liste.Add(_dreiecke.Count);
                        }
                _dreiecke.Add((a, b, c, n.Normalized()));
            }
            for (int i = 0; i < _linie.Length; i++) _linie[i] = Auflegen(_linie[i]);
            _mitte = new Vector3(_linie.Average(p => p.X), _linie.Min(p => p.Y), (_linie.Min(p => p.Z) + _linie.Max(p => p.Z)) / 2);
            _richtung = _linie.Select(p => Mathf.Atan2(p.X - _mitte.X, p.Z - _mitte.Z)).ToArray();
        }

        private static Vector3I Fach(Vector3 p) => (Vector3I)(p / Zelle).Floor();

        // Nächster Punkt der Fläche, die eigene Zelle zuerst. Zellen hinter dem bisher besten Treffer entfallen.
        private Vector3 Auflegen(Vector3 p)
        {
            var (ort, beste, mitte) = (p, float.PositiveInfinity, Fach(p));
            foreach (var v in Nachbarn)
            {
                var ecke = (Vector3)(mitte + v) * Zelle;
                if (!_zellen.TryGetValue(mitte + v, out var liste) || p.Clamp(ecke, ecke + Vector3.One * Zelle).DistanceSquaredTo(p) >= beste) continue;
                foreach (int d in liste)
                {
                    var (a, b, c, n) = _dreiecke[d];
                    float lot = (p - a).Dot(n);
                    if (lot * lot >= beste) continue;
                    var q = p - n * lot;
                    if ((b - a).Cross(q - a).Dot(n) > 0 || (c - b).Cross(q - b).Dot(n) > 0 || (a - c).Cross(q - c).Dot(n) > 0)
                    {
                        var (r, s, t) = (Strecke(p, a, b), Strecke(p, b, c), Strecke(p, c, a));
                        q = r.DistanceSquaredTo(p) < s.DistanceSquaredTo(p) ? r : s;
                        if (t.DistanceSquaredTo(p) < q.DistanceSquaredTo(p)) q = t;
                    }
                    float weit = q.DistanceSquaredTo(p);
                    if (weit < beste) (ort, beste) = (q, weit);
                }
            }
            return ort;
        }

        private static readonly Vector3I[] Nachbarn = Enumerable.Range(0, 27).Select(i => new Vector3I(i % 3 - 1, i / 3 % 3 - 1, i / 9 - 1))
            .OrderBy(v => v.LengthSquared()).ToArray();

        private static Vector3 Strecke(Vector3 p, Vector3 a, Vector3 b) =>
            a.Lerp(b, Mathf.Clamp((p - a).Dot(b - a) / Mathf.Max((b - a).LengthSquared(), 1e-12f), 0, 1));

        // Innen liegt, was vom Halsansatz aus gesehen höher steht als die Linie in dieser Richtung.
        private bool Innen(Vector3 p)
        {
            float phi = Mathf.Atan2(p.X - _mitte.X, p.Z - _mitte.Z), hoch = Hoch(p);
            for (int i = 0; i < _linie.Length; i++)
            {
                float a = Mathf.AngleDifference(_richtung[i], phi), b = Mathf.AngleDifference(_richtung[i], _richtung[(i + 1) % _linie.Length]);
                if (a >= 0 && a < b) return hoch > Mathf.Lerp(Hoch(_linie[i]), Hoch(_linie[(i + 1) % _linie.Length]), a / b);
            }
            return hoch > 0;
        }

        private float Hoch(Vector3 p) => Mathf.Atan2(p.Y - _mitte.Y, new Vector2(p.X - _mitte.X, p.Z - _mitte.Z).Length());

        private float Laenge(Vector3 von, Vector3 bis)
        {
            int stuecke = Math.Max(2, Mathf.CeilToInt(von.DistanceTo(bis) / .005f));
            float weg = 0;
            var vorher = von;
            for (int k = 1; k <= stuecke; k++)
            {
                var hier = k == stuecke ? bis : Auflegen(von.Lerp(bis, k / (float)stuecke));
                weg += hier.DistanceTo(vorher);
                vorher = hier;
            }
            return weg;
        }

        /// <summary>Kürzester Weg von einem Punkt der Fläche zur Innenlinie in Metern, zum Kopf hin negativ.</summary>
        internal float Weg(Vector3 p)
        {
            var (ziel, stelle, beste) = (Vector3.Zero, 0f, float.PositiveInfinity);
            for (int i = 0; i < _linie.Length; i++)
            {
                var (a, b) = (_linie[i], _linie[(i + 1) % _linie.Length]);
                float t = Mathf.Clamp((p - a).Dot(b - a) / (b - a).LengthSquared(), 0, 1), weit = a.Lerp(b, t).DistanceSquaredTo(p);
                if (weit < beste) (ziel, stelle, beste) = (a.Lerp(b, t), i + t, weit);
            }
            float vorzeichen = Innen(p) ? -1 : 1, luft = Mathf.Sqrt(beste);
            if (luft > Weite || luft < .002f) return vorzeichen * luft;
            // Über Wölbungen kann ein Nachbarpunkt der Linie auf der Fläche näher liegen.
            float weg = Laenge(p, ziel);
            foreach (float neben in new[] { -2f, -1f, 1f, 2f })
            {
                float q = Mathf.PosMod(stelle + neben, _linie.Length);
                int i = (int)q % _linie.Length;
                var dort = _linie[i].Lerp(_linie[(i + 1) % _linie.Length], q - (int)q);
                if (dort.DistanceTo(p) < weg) weg = Mathf.Min(weg, Laenge(p, dort));
            }
            return vorzeichen * weg;
        }
    }

    // Eckdaten der Fläche ohne Knochen, Gewichte und Index. Danach folgen Lage und Normale je Achselform.
    private static (A Art, int Breite)[] Aufbau(Godot.Collections.Array a) =>
        new[] { A.Vertex, A.Normal, A.Tangent, A.Color, A.TexUV, A.TexUV2 }.Where(t => a[(int)t].VariantType != Variant.Type.Nil)
            .Select(t => (t, t switch { A.Vertex or A.Normal => 3, A.TexUV or A.TexUV2 => 2, _ => 4 })).ToArray();

    private static float[] Zahlen(Variant feld) => feld.VariantType switch
    {
        Variant.Type.PackedVector3Array => feld.AsVector3Array().SelectMany(v => new[] { v.X, v.Y, v.Z }).ToArray(),
        Variant.Type.PackedVector2Array => feld.AsVector2Array().SelectMany(v => new[] { v.X, v.Y }).ToArray(),
        Variant.Type.PackedColorArray => feld.AsColorArray().SelectMany(c => new[] { c.R, c.G, c.B, c.A }).ToArray(),
        _ => feld.AsFloat32Array(),
    };

    private static Vector3[] Dreier(IEnumerable<Ecke> ecken, int ab) => ecken.Select(e => new Vector3(e.Werte[ab], e.Werte[ab + 1], e.Werte[ab + 2])).ToArray();

    private static (int[], float[]) Mischen(Ecke x, Ecke y, float t, int breite)
    {
        var menge = new SortedDictionary<int, float>();
        for (int k = 0; k < x.Knochen.Length; k++) menge[x.Knochen[k]] = menge.GetValueOrDefault(x.Knochen[k]) + x.Gewichte[k] * (1 - t);
        for (int k = 0; k < y.Knochen.Length; k++) menge[y.Knochen[k]] = menge.GetValueOrDefault(y.Knochen[k]) + y.Gewichte[k] * t;
        var beste = menge.Where(e => e.Value > 0).OrderByDescending(e => e.Value).ThenBy(e => e.Key).Take(breite).ToArray();
        float summe = beste.Sum(e => e.Value);
        return (Enumerable.Range(0, breite).Select(k => k < beste.Length ? beste[k].Key : 0).ToArray(),
            Enumerable.Range(0, breite).Select(k => k < beste.Length ? beste[k].Value / summe : 0).ToArray());
    }

    private static Ecke Zwischen(Ecke x, Ecke y, float t, float weg)
    {
        var werte = x.Werte.Select((w, k) => w + (y.Werte[k] - w) * t).ToArray();
        var n = new Vector3(werte[3], werte[4], werte[5]).Normalized();
        (werte[3], werte[4], werte[5]) = (n.X, n.Y, n.Z);
        var (b, g) = Mischen(x, y, t, x.Knochen.Length);
        return new() { Werte = werte, Knochen = b, Gewichte = g, Weg = weg, Naht = x.Naht && y.Naht };
    }

    // Kante mit fester Richtung, damit beide Seiten einer Naht dieselben Zahlen bekommen.
    private static (Vector3I Von, Vector3I Nach) Kante(Ecke x, Ecke y)
    {
        var (p, q) = (Platz(x.V), Platz(y.V));
        bool vorn = p.X != q.X ? p.X < q.X : p.Y != q.Y ? p.Y < q.Y : p.Z < q.Z;
        return vorn ? (p, q) : (q, p);
    }

    /// <summary>Schreibt den Weg zur Innenlinie in alle Flächen, verfeinert sie am Kragen und hängt den Ansatz über dem Kopfnetz an.</summary>
    internal static KleiderAchsel.Flaeche[] Einbauen(KleiderAchsel.Flaeche[] flaechen, bool relativ, MeshInstance3D kopf, Skin skin, Skeleton3D sk, Kleidmass mass)
    {
        // Rumpf einlesen
        var aufbau = Aufbau(flaechen[0].Netz);
        int formAb = aufbau.Sum(t => t.Breite), formen = flaechen[0].Formen.Count, laenge = formAb + 6 * formen;
        var ecken = new List<Ecke>[flaechen.Length];
        var dreiecke = new List<int[]>[flaechen.Length + 1];
        for (int i = 0; i < flaechen.Length; i++)
        {
            var a = flaechen[i].Netz;
            int zahl = a[(int)A.Vertex].AsVector3Array().Length;
            if (!Aufbau(a).SequenceEqual(aufbau)) throw new InvalidOperationException("Rumpfflächen haben verschiedene Eckdaten");
            var spalten = aufbau.Select(t => (Zahlen(a[(int)t.Art]), t.Breite))
                .Concat(flaechen[i].Formen.SelectMany(f => new[] { (Zahlen(f[(int)A.Vertex]), 3), (Zahlen(f[(int)A.Normal]), 3) })).ToArray();
            var (b, w) = (a[(int)A.Bones].AsInt32Array(), a[(int)A.Weights].AsFloat32Array());
            int je = b.Length / zahl;
            ecken[i] = Enumerable.Range(0, zahl).Select(j => new Ecke
            {
                Werte = spalten.SelectMany(s => new ArraySegment<float>(s.Item1, j * s.Item2, s.Item2)).ToArray(),
                Knochen = b[(j * je)..((j + 1) * je)],
                Gewichte = w[(j * je)..((j + 1) * je)],
            }).ToList();
            dreiecke[i] = a[(int)A.Index].AsInt32Array().Chunk(3).ToList();
        }

        // Kopfnetz mit den Bindungsnummern des Rumpfs, an der Naht mit dessen Ecken samt Formen und Gewichten
        var naht = new Dictionary<Vector3I, Ecke>();
        foreach (var e in ecken.SelectMany(e => e)) naht.TryAdd(Platz(e.V), e);
        var netz = kopf.Mesh.SurfaceGetArrays(0);
        var (kv, kn) = (netz[(int)A.Vertex].AsVector3Array(), netz[(int)A.Normal].AsVector3Array());
        var (kb, kw) = (netz[(int)A.Bones].AsInt32Array(), netz[(int)A.Weights].AsFloat32Array());
        int kj = kb.Length / kv.Length, plaetze = ecken[0][0].Knochen.Length;
        int Knochen(Skin s, int k) => s.GetBindBone(k) >= 0 ? s.GetBindBone(k) : sk.FindBone(s.GetBindName(k));
        var nummer = Enumerable.Range(0, skin.GetBindCount()).GroupBy(k => Knochen(skin, k)).ToDictionary(g => g.Key, g => g.First());
        var bindung = Enumerable.Range(0, kopf.Skin.GetBindCount()).Select(k => nummer[Knochen(kopf.Skin, k)]).ToArray();
        var kopfEcken = new List<Ecke>();
        var stelle = new Dictionary<Vector3I, int>();
        var kopfNummer = new int[kv.Length];
        for (int j = 0; j < kv.Length; j++)
        {
            if (stelle.TryGetValue(Platz(kv[j]), out kopfNummer[j])) continue;
            stelle[Platz(kv[j])] = kopfNummer[j] = kopfEcken.Count;
            if (naht.TryGetValue(Platz(kv[j]), out var am))
            {
                kopfEcken.Add(new() { Werte = am.Werte, Knochen = am.Knochen, Gewichte = am.Gewichte, Naht = true });
                continue;
            }
            var werte = new float[laenge];
            void Setze(int ab, Vector3 x) => (werte[ab], werte[ab + 1], werte[ab + 2]) = (x.X, x.Y, x.Z);
            Setze(0, kv[j]);
            Setze(3, kn[j]);
            if (!relativ)
                for (int f = 0; f < formen; f++)
                {
                    Setze(formAb + 6 * f, kv[j]);
                    Setze(formAb + 6 * f + 3, kn[j]);
                }
            var e = new Ecke
            {
                Werte = werte,
                Knochen = Enumerable.Range(j * kj, kj).Select(k => bindung[kb[k]]).ToArray(),
                Gewichte = kw[(j * kj)..((j + 1) * kj)],
            };
            (e.Knochen, e.Gewichte) = Mischen(e, e, 0, plaetze);
            kopfEcken.Add(e);
        }
        var kopfDreiecke = netz[(int)A.Index].AsInt32Array().Chunk(3).Select(d => d.Select(j => kopfNummer[j]).ToArray())
            .Where(d => d[0] != d[1] && d[1] != d[2] && d[0] != d[2]).ToList();

        foreach (var e in ecken.SelectMany(e => e)) e.Naht = stelle.ContainsKey(Platz(e.V));
        var alle = ecken.Append(kopfEcken).ToArray();
        dreiecke[^1] = kopfDreiecke;
        var messung = new Flaechenmass(dreiecke.SelectMany((liste, i) => liste.Select(d => (alle[i][d[0]].V, alle[i][d[1]].V, alle[i][d[2]].V))), mass.KragenLinie);
        var wege = new Dictionary<Vector3I, float>();
        float Weg(Vector3 p) => wege.TryGetValue(Platz(p), out float w) ? w : wege[Platz(p)] = messung.Weg(p);
        foreach (var liste in alle) foreach (var e in liste) e.Weg = Weg(e.V);

        // Vom Kopfnetz nur die Flächen, die von der Naht aus außerhalb der Linie liegen. Der Hals liegt innerhalb und trennt den Kopf ab.
        const float grenze = .0002f;
        var bei = kopfDreiecke.SelectMany((d, n) => d.Select(j => (j, n))).ToLookup(x => x.j, x => x.n);
        var offen = new Queue<int>(Enumerable.Range(0, kopfEcken.Count).Where(j => kopfEcken[j].Weg > grenze && kopfEcken[j].Naht));
        var erreicht = new HashSet<int>(offen);
        var gewaehlt = new SortedSet<int>();
        while (offen.TryDequeue(out int p))
            foreach (int n in bei[p])
            {
                gewaehlt.Add(n);
                foreach (int j in kopfDreiecke[n]) if (kopfEcken[j].Weg > grenze && erreicht.Add(j)) offen.Enqueue(j);
            }
        dreiecke[^1] = gewaehlt.Select(n => kopfDreiecke[n]).ToList();
        Teilen(alle, dreiecke, messung, Weg, mass.KragenLeinen - mass.HalsInnen + .009f);

        // Ansatz an der Linie beschneiden und in die Fläche mit den meisten Nahtecken hängen
        if (dreiecke[^1].Count > 0)
        {
            var lagen = ecken.Select(liste =>
            {
                var t = new Dictionary<Vector3I, int>();
                for (int j = 0; j < liste.Count; j++) t.TryAdd(Platz(liste[j].V), j);
                return t;
            }).ToArray();
            int ziel = Enumerable.Range(0, ecken.Length).MaxBy(i => kopfEcken.Count(e => e.Weg > grenze && lagen[i].ContainsKey(Platz(e.V))));
            var neu = new Dictionary<Vector3I, int>();
            int Ablegen(Ecke e)
            {
                var p = Platz(e.V);
                if (lagen[ziel].TryGetValue(p, out int n) || neu.TryGetValue(p, out n)) return n;
                ecken[ziel].Add(e);
                return neu[p] = ecken[ziel].Count - 1;
            }
            foreach (var d in dreiecke[^1])
            {
                var rest = new List<Ecke>();
                for (int j = 0; j < 3; j++)
                {
                    var (x, y) = (kopfEcken[d[j]], kopfEcken[d[(j + 1) % 3]]);
                    if (x.Weg > grenze) rest.Add(x);
                    if (x.Weg > grenze != y.Weg > grenze) rest.Add(Zwischen(x, y, (grenze - x.Weg) / (y.Weg - x.Weg), grenze));
                }
                var n = rest.Select(Ablegen).ToArray();
                for (int j = 2; j < n.Length; j++)
                    if (n[0] != n[j - 1] && n[j - 1] != n[j] && n[0] != n[j]) dreiecke[ziel].Add([n[0], n[j - 1], n[j]]);
            }
        }
        return flaechen.Select((_, i) => Ausgeben(ecken[i], dreiecke[i], aufbau, formAb, formen, mass)).ToArray();
    }

    // Teilt Kanten am Kragen, wo der geradlinige Verlauf im Dreieck mehr als einen halben Millimeter vom gemessenen Weg abweicht.
    private static void Teilen(List<Ecke>[] alle, List<int[]>[] dreiecke, Flaechenmass messung, Func<Vector3, float> weg, float bis)
    {
        bool Betroffen(params Ecke[] e) => e.Min(x => x.Weg) < bis && e.Max(x => x.Weg) > -.002f && e.All(x => Mathf.Abs(x.Weg) < Weite);
        for (int runde = 0; runde < 2; runde++)
        {
            var teilen = new Dictionary<(Vector3I, Vector3I), float>();
            for (int i = 0; i < alle.Length; i++)
                foreach (var d in dreiecke[i])
                {
                    var e = d.Select(j => alle[i][j]).ToArray();
                    bool eine = false;
                    for (int j = 0; j < 3; j++)
                    {
                        var (x, y) = (e[j], e[(j + 1) % 3]);
                        if (!Betroffen(x, y) || x.V.DistanceSquaredTo(y.V) < .006f * .006f) continue;
                        float w = weg((x.V + y.V) * .5f);
                        if (Mathf.Abs(w - (x.Weg + y.Weg) * .5f) <= Fehler) continue;
                        teilen[Kante(x, y)] = w;
                        eine = true;
                    }
                    if (eine || !Betroffen(e) || Mathf.Abs(messung.Weg((e[0].V + e[1].V + e[2].V) / 3) - e.Average(x => x.Weg)) <= Fehler) continue;
                    int lang = Enumerable.Range(0, 3).MaxBy(j => e[j].V.DistanceSquaredTo(e[(j + 1) % 3].V));
                    teilen[Kante(e[lang], e[(lang + 1) % 3])] = weg((e[lang].V + e[(lang + 1) % 3].V) * .5f);
                }
            if (teilen.Count == 0) return;
            for (int i = 0; i < alle.Length; i++)
            {
                var liste = alle[i];
                var mitten = new Dictionary<(int, int), int>();
                var neu = new List<int[]>();
                foreach (var d in dreiecke[i])
                {
                    var m = new[] { -1, -1, -1 };
                    for (int j = 0; j < 3; j++)
                    {
                        int p = d[j], q = d[(j + 1) % 3];
                        var kante = Kante(liste[p], liste[q]);
                        if (!teilen.TryGetValue(kante, out float w)) continue;
                        if (kante.Von != Platz(liste[p].V)) (p, q) = (q, p);
                        if (!mitten.TryGetValue((p, q), out int n))
                        {
                            mitten[(p, q)] = n = liste.Count;
                            liste.Add(Zwischen(liste[p], liste[q], .5f, w));
                        }
                        m[j] = n;
                    }
                    int anzahl = m.Count(x => x >= 0);
                    if (anzahl == 0) { neu.Add(d); continue; }
                    if (anzahl == 3) { neu.AddRange([[d[0], m[0], m[2]], [m[0], d[1], m[1]], [m[2], m[1], d[2]], [m[0], m[1], m[2]]]); continue; }
                    // Auf die geteilte Kante drehen, bei zweien auf die, der die andere folgt
                    int s = Enumerable.Range(0, 3).First(j => m[j] >= 0 && (anzahl == 1 || m[(j + 1) % 3] >= 0));
                    int a = d[s], b = d[(s + 1) % 3], c = d[(s + 2) % 3], ab = m[s], bc = m[(s + 1) % 3];
                    if (anzahl == 1) neu.AddRange([[a, ab, c], [ab, b, c]]);
                    else neu.AddRange([[ab, b, bc], [a, ab, bc], [a, bc, c]]);
                }
                dreiecke[i] = neu;
            }
        }
    }

    private static KleiderAchsel.Flaeche Ausgeben(List<Ecke> e, List<int[]> dreiecke, (A Art, int Breite)[] aufbau, int formAb, int formen, Kleidmass mass)
    {
        var a = new Godot.Collections.Array();
        a.Resize((int)A.Max);
        int ab = 0;
        foreach (var (art, breite) in aufbau)
        {
            int von = ab;
            if (art is A.Vertex or A.Normal) a[(int)art] = Dreier(e, von);
            else if (art is A.TexUV or A.TexUV2) a[(int)art] = e.Select(x => new Vector2(x.Werte[von], x.Werte[von + 1])).ToArray();
            else if (art == A.Color) a[(int)art] = e.Select(x => new Color(x.Werte[von], x.Werte[von + 1], x.Werte[von + 2], x.Werte[von + 3])).ToArray();
            else a[(int)art] = e.SelectMany(x => x.Werte[von..(von + 4)]).ToArray();
            ab += breite;
        }
        a[(int)A.Bones] = e.SelectMany(x => x.Knochen).ToArray();
        a[(int)A.Weights] = e.SelectMany(x => x.Gewichte).ToArray();
        a[(int)A.Custom0] = e.Select(x => x.Weg).ToArray();
        a[(int)A.Index] = dreiecke.SelectMany(d => d).ToArray();
        var neu = new Godot.Collections.Array<Godot.Collections.Array>();
        for (int f = 0; f < formen; f++)
        {
            var form = new Godot.Collections.Array();
            form.Resize((int)A.Max);
            form[(int)A.Vertex] = Dreier(e, formAb + 6 * f);
            form[(int)A.Normal] = Dreier(e, formAb + 6 * f + 3);
            neu.Add(form);
        }
        return new KleiderAchsel.Flaeche(a, neu, e.Select(x => Hub(x, mass)).ToArray());
    }
}
