using System.Numerics;

namespace Reichsgilde;

/// <summary>
/// Teilt die ebenen Flächen eines Modells (auch mit Fenster- und Torausschnitten) so, dass das Relief im Shader zum Rand jeder Fläche hin auslaufen kann:
/// Jede Ecke trägt ein Gewicht, 0 am Rand und 1 ab <see cref="Rand"/>. Das Netz bleibt eben und fest, einmal je Raum. Jeder Punkt, der auf einer Kante
/// liegt, gehört auch zu dieser Kante; es gibt keine T-Kanten, an denen Lücken aufblitzen könnten. Kennt Godot nicht (ReliefnetzTests.cs).
/// </summary>
internal sealed class Reliefnetz
{
    /// <summary>Auf dieser Breite (Meter) läuft das Relief zum Rand hin aus.</summary>
    public const float Rand = 0.10f;
    private const float Gleich = 0.0003f;
    private const float Fach = 0.25f;

    public readonly record struct Ecke(Vector3 Ort, Vector3 Normale, Vector4 Tangente, Vector2 Uv, float Gewicht);

    /// <summary>Fertige Dreiecke einer Schicht.</summary>
    public sealed class Teil
    {
        public readonly List<Ecke> Ecken = new();
        public readonly List<int> Index = new();
    }

    private sealed class Ebene
    {
        public Vector3 N, U, V;
        public float D;
        public int Schicht;
        public bool Sichtbar;
        public Vector4 Tangente;
        public Vector2 UvStart, UvU, UvV; // Texturkoordinate = Start + x · UvU + y · UvV
        public readonly List<(Vector2 A, Vector2 B, Vector2 C)> Dreiecke = new();
        public readonly List<(Vector2 A, Vector2 B)> Raender = new();
        public readonly Dictionary<int, int> Ecken = new(); // Punkt → Ecke im Teil

        public Vector2 Flach(Vector3 p) => new(Vector3.Dot(U, p), Vector3.Dot(V, p));
        public Vector3 Ort(Vector2 p) => N * D + U * p.X + V * p.Y;

        public Ecke Punkt(Vector3 ort)
        {
            var p = Flach(ort);
            return new(ort, N, Tangente, UvStart + UvU * p.X + UvV * p.Y, Gewicht(p));
        }

        private float Gewicht(Vector2 p)
        {
            if (!Sichtbar) return 0;
            float best = Rand * Rand;
            foreach (var (a, b) in Raender)
            {
                var ab = b - a;
                float t = Math.Clamp(Vector2.Dot(p - a, ab) / ab.LengthSquared(), 0, 1);
                best = Math.Min(best, Vector2.DistanceSquared(p, a + ab * t));
            }
            float abstand = MathF.Sqrt(best);
            return abstand < 2 * Gleich ? 0 : abstand / Rand;
        }

        // Mit etwas Spiel: Die Mitte einer Zelle liegt oft genau auf der Diagonale zweier Dreiecke und gehörte sonst durch Rundung zu keinem
        private bool Drin(Vector2 p)
        {
            foreach (var (a, b, c) in Dreiecke)
                if (Kreuz(b - a, p - a) >= -1e-4f && Kreuz(c - b, p - b) >= -1e-4f && Kreuz(a - c, p - c) >= -1e-4f) return true;
            return false;
        }

        /// <summary>Vielecke gegen den Uhrzeigersinn. Linien stehen nur dort, wo das Gewicht am Rand knickt; an schrägen Rändern (Torbogen) alle 5 cm.</summary>
        public IEnumerable<List<Vector2>> Vielecke()
        {
            if (!Sichtbar)
            {
                foreach (var (a, b, c) in Dreiecke) yield return [a, b, c];
                yield break;
            }
            List<float> xs = [], ys = [];
            foreach (var (a, b) in Raender)
            {
                bool senkrecht = Math.Abs(a.X - b.X) < Gleich, waagerecht = Math.Abs(a.Y - b.Y) < Gleich;
                if (senkrecht) xs.AddRange([a.X - Rand, a.X, a.X + Rand]);
                if (waagerecht) ys.AddRange([a.Y - Rand, a.Y, a.Y + Rand]);
                if (senkrecht || waagerecht) continue;
                Vector2 von = Vector2.Min(a, b) - new Vector2(Rand), bis = Vector2.Max(a, b) + new Vector2(Rand);
                for (float x = MathF.Ceiling(von.X * 20) / 20; x < bis.X; x += 0.05f) xs.Add(x);
                for (float y = MathF.Ceiling(von.Y * 20) / 20; y < bis.Y; y += 0.05f) ys.Add(y);
            }
            var alle = Dreiecke.SelectMany(d => new[] { d.A, d.B, d.C }).ToList();
            Vector2 min = alle.Aggregate(Vector2.Min), max = alle.Aggregate(Vector2.Max);
            xs = Ordnen(xs, min.X, max.X);
            ys = Ordnen(ys, min.Y, max.Y);
            for (int y = 0; y + 1 < ys.Count; y++)
                for (int x = 0; x + 1 < xs.Count; x++)
                {
                    Vector2 a = new(xs[x], ys[y]), b = new(xs[x + 1], ys[y + 1]), innen = new(Gleich);
                    if (!Raender.Any(r => Schneidet(r, a + innen, b - innen)))
                    {
                        if (Drin((a + b) / 2)) yield return [a, new(b.X, a.Y), b, new(a.X, b.Y)];
                        continue;
                    }
                    foreach (var (p, q, r) in Dreiecke)
                        if (Beschneiden([p, q, r], a, b) is { Count: > 2 } vieleck) yield return vieleck;
                }
        }

        // Linien näher als 2 cm rücken zusammen; die Ränder selbst schneidet Beschneiden genau.
        private static List<float> Ordnen(List<float> linien, float von, float bis)
        {
            var neu = new List<float> { von };
            foreach (float w in linien.Order())
                if (w > neu[^1] + 0.02f && w < bis - 0.02f) neu.Add(w);
            neu.Add(bis);
            return neu;
        }

        /// <summary>Rand ist, was nur zu einem Dreieck gehört. Kanten werden vorher an allen Ecken geteilt, die auf ihnen liegen.</summary>
        public void RaenderSuchen()
        {
            var punkte = new List<Vector2>();
            int Nummer(Vector2 p)
            {
                int i = punkte.FindIndex(q => Vector2.DistanceSquared(p, q) < Gleich * Gleich);
                if (i < 0) { i = punkte.Count; punkte.Add(p); }
                return i;
            }
            var kanten = Dreiecke.SelectMany(d => new[] { (d.A, d.B), (d.B, d.C), (d.C, d.A) })
                .Select(k => (A: Nummer(k.Item1), B: Nummer(k.Item2))).ToList();
            var zahl = new SortedDictionary<(int, int), int>();
            foreach (var (a, b) in kanten)
            {
                if (a == b) continue;
                Vector2 p = punkte[a], d = punkte[b] - p;
                float laenge = d.Length();
                d /= laenge;
                var teile = new List<(float T, int Nr)> { (0, a), (laenge, b) };
                for (int i = 0; i < punkte.Count; i++)
                {
                    if (i == a || i == b) continue;
                    float t = Vector2.Dot(punkte[i] - p, d);
                    if (t > Gleich && t < laenge - Gleich && Math.Abs(Kreuz(d, punkte[i] - p)) < Gleich) teile.Add((t, i));
                }
                teile.Sort();
                for (int i = 1; i < teile.Count; i++)
                {
                    var schluessel = (Math.Min(teile[i - 1].Nr, teile[i].Nr), Math.Max(teile[i - 1].Nr, teile[i].Nr));
                    zahl[schluessel] = zahl.GetValueOrDefault(schluessel) + 1;
                }
            }
            foreach (var ((a, b), n) in zahl)
                if (n == 1) Raender.Add((punkte[a], punkte[b]));
        }
    }

    private readonly List<Ebene> _ebenen = new();
    private readonly List<Vector3> _punkte = new();
    private readonly Dictionary<(int, int, int), List<int>> _faecher = new();
    private readonly SortedDictionary<int, Teil> _teile = new();

    private static float Kreuz(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

    /// <summary>
    /// Nimmt alle Dreiecke auf. Was von keinem Blickpunkt aus von vorn zu sehen ist (Außenseiten, Unterseiten), bleibt ungeteilt und ohne Relief:
    /// Die Kamera schwenkt nur zwischen den Blickpunkten.
    /// </summary>
    public void Dazu(Vector3[] orte, Vector3[] normalen, Vector2[] uv, int[] index, int schicht, IReadOnlyList<Vector3> blicke)
    {
        var groesste = new Dictionary<Ebene, float>();
        for (int i = 0; i < index.Length; i += 3)
        {
            int k = index[i], l = index[i + 1], m = index[i + 2];
            Vector3 a = orte[k], b = orte[l], c = orte[m];
            var n = Vector3.Cross(b - a, c - a);
            float flaeche = n.Length();
            if (flaeche < 1e-7f) continue;
            n /= flaeche;
            if (Vector3.Dot(n, normalen[k]) < 0) n = -n;
            float d = Vector3.Dot(n, a);
            // Eng gefasst: Die Facetten des Torbogens knicken nur um ein halbes Grad und müssen eigene Ebenen bleiben, sonst rücken ihre Punkte von der Wand weg
            var ebene = _ebenen.Find(e => e.Schicht == schicht && Vector3.Dot(e.N, n) > 0.99999f
                && Math.Abs(Vector3.Dot(e.N, a) - e.D) < 0.0002f && Math.Abs(Vector3.Dot(e.N, b) - e.D) < 0.0002f && Math.Abs(Vector3.Dot(e.N, c) - e.D) < 0.0002f);
            if (ebene is null)
            {
                var u = Math.Abs(n.Y) > 0.7f ? Vector3.UnitX : Vector3.Cross(Vector3.UnitY, n);
                u = Vector3.Normalize(u - n * Vector3.Dot(u, n));
                _ebenen.Add(ebene = new Ebene { N = n, D = d, U = u, V = Vector3.Cross(n, u), Schicht = schicht,
                    Sichtbar = blicke.Any(p => Vector3.Dot(n, p) > d + 0.001f) });
            }
            Vector2 p = ebene.Flach(a), q = ebene.Flach(b), r = ebene.Flach(c);
            if (Kreuz(q - p, r - p) < 0) { (q, r) = (r, q); (l, m) = (m, l); }
            ebene.Dreiecke.Add((p, q, r));
            if (flaeche <= groesste.GetValueOrDefault(ebene)) continue;
            groesste[ebene] = flaeche;
            Matrix3x2.Invert(new Matrix3x2(q.X - p.X, q.Y - p.Y, r.X - p.X, r.Y - p.Y, 0, 0), out var um);
            ebene.UvU = (uv[l] - uv[k]) * um.M11 + (uv[m] - uv[k]) * um.M12;
            ebene.UvV = (uv[l] - uv[k]) * um.M21 + (uv[m] - uv[k]) * um.M22;
            ebene.UvStart = uv[k] - ebene.UvU * p.X - ebene.UvV * p.Y;
            // Tangente entlang wachsendem U; das Vorzeichen so, dass N × T · w gegen wachsendes V zeigt (wie in den Modellen)
            var t = Vector3.Normalize(ebene.U * ebene.UvU.X + ebene.V * ebene.UvV.X);
            var gegenV = -(ebene.U * ebene.UvU.Y + ebene.V * ebene.UvV.Y);
            ebene.Tangente = new Vector4(t, Vector3.Dot(Vector3.Cross(ebene.N, t), gegenV) < 0 ? -1 : 1);
        }
    }

    /// <summary>Baut die Netze in kleinen Schritten: Nach jedem <c>yield</c> darf der Aufrufer bis zum nächsten Bild warten. Ergebnis in <see cref="Fertig"/>.</summary>
    public IEnumerable<int> Bauen()
    {
        var vielecke = new List<(Ebene Ebene, List<int> Punkte)>();
        int schritt = 0;
        foreach (var ebene in _ebenen)
        {
            ebene.RaenderSuchen();
            foreach (var vieleck in ebene.Vielecke())
            {
                var nummern = new List<int>();
                foreach (var p in vieleck)
                {
                    int nr = Nummer(ebene.Ort(p));
                    if (nummern.Count == 0 || nr != nummern[^1] && nr != nummern[0]) nummern.Add(nr);
                }
                if (nummern.Count > 2) vielecke.Add((ebene, nummern));
                if (vielecke.Count % 16 == 0) yield return schritt++;
            }
            yield return schritt++;
        }
        for (int i = 0; i < vielecke.Count; i++)
        {
            Fuellen(vielecke[i].Ebene, vielecke[i].Punkte);
            if (i % 16 == 15) yield return schritt++;
        }
    }

    public Teil? Fertig(int schicht) => _teile.GetValueOrDefault(schicht);

    /// <summary>Meter je Wiederholung der Textur.</summary>
    public float Kachel(int schicht) => _ebenen.Find(e => e.Schicht == schicht) is { } e ? 1f / new Vector2(e.UvU.X, e.UvV.X).Length() : 1f;

    private static (int, int, int) FachVon(Vector3 p) => ((int)MathF.Floor(p.X / Fach), (int)MathF.Floor(p.Y / Fach), (int)MathF.Floor(p.Z / Fach));

    private IEnumerable<int> Nahe(Vector3 von, Vector3 bis)
    {
        var (x0, y0, z0) = FachVon(von - new Vector3(Gleich));
        var (x1, y1, z1) = FachVon(bis + new Vector3(Gleich));
        for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++)
                for (int z = z0; z <= z1; z++)
                    if (_faecher.TryGetValue((x, y, z), out var liste))
                        foreach (int i in liste) yield return i;
    }

    private int Nummer(Vector3 p)
    {
        foreach (int i in Nahe(p, p))
            if (Vector3.DistanceSquared(p, _punkte[i]) < Gleich * Gleich) return i;
        _punkte.Add(p);
        var fach = FachVon(p);
        if (!_faecher.TryGetValue(fach, out var liste)) _faecher[fach] = liste = new();
        liste.Add(_punkte.Count - 1);
        return _punkte.Count - 1;
    }

    /// <summary>Setzt in jede Kante die Punkte ein, die auf ihr liegen, und füllt das Vieleck mit Dreiecken.</summary>
    private void Fuellen(Ebene ebene, List<int> vieleck)
    {
        if (!_teile.TryGetValue(ebene.Schicht, out var teil)) _teile[ebene.Schicht] = teil = new();
        var rund = new List<int>();
        for (int i = 0; i < vieleck.Count; i++)
        {
            int von = vieleck[i], bis = vieleck[(i + 1) % vieleck.Count];
            Vector3 a = _punkte[von], ab = _punkte[bis] - a;
            float laenge = ab.Length();
            ab /= laenge;
            rund.Add(von);
            var auf = new List<(float T, int Nr)>();
            foreach (int nr in Nahe(Vector3.Min(a, _punkte[bis]), Vector3.Max(a, _punkte[bis])))
            {
                if (nr == von || nr == bis) continue;
                float t = Vector3.Dot(_punkte[nr] - a, ab);
                if (t > 0 && t < laenge && Vector3.Distance(_punkte[nr], a + ab * t) < 1.5f * Gleich) auf.Add((t, nr));
            }
            auf.Sort();
            rund.AddRange(auf.Select(x => x.Nr));
        }
        int Ecke(int nr)
        {
            if (!ebene.Ecken.TryGetValue(nr, out int e))
            {
                ebene.Ecken[nr] = e = teil.Ecken.Count;
                teil.Ecken.Add(ebene.Punkt(_punkte[nr]));
            }
            return e;
        }
        // Im Uhrzeigersinn von vorn, wie Godot es erwartet. Fächer von der Ecke aus, von der kein Splitter entsteht
        var flach = rund.Select(nr => ebene.Flach(_punkte[nr])).ToList();
        bool Satt(Vector2 a, Vector2 b, Vector2 c)
        {
            float laengste = MathF.Sqrt(Math.Max(Vector2.DistanceSquared(a, b), Math.Max(Vector2.DistanceSquared(b, c), Vector2.DistanceSquared(c, a))));
            return Kreuz(b - a, c - a) > 2 * Gleich * laengste;
        }
        int n = rund.Count;
        for (int s = 0; s < n; s++)
        {
            if (!Enumerable.Range(1, n - 2).All(i => Satt(flach[s], flach[(s + i) % n], flach[(s + i + 1) % n]))) continue;
            for (int i = 1; i < n - 1; i++) teil.Index.AddRange([Ecke(rund[s]), Ecke(rund[(s + i + 1) % n]), Ecke(rund[(s + i) % n])]);
            return;
        }
        // Sonst Fächer um die Mitte; Streifen, die schmaler sind als die Fangweite, haben keine Fläche mehr
        var mitte2 = flach.Aggregate(Vector2.Zero, (summe, p) => summe + p) / n;
        int mitte = -1;
        for (int i = 0; i < n; i++)
        {
            if (Kreuz(flach[i] - mitte2, flach[(i + 1) % n] - mitte2) <= 1e-8f) continue;
            if (mitte < 0)
            {
                mitte = teil.Ecken.Count;
                teil.Ecken.Add(ebene.Punkt(ebene.Ort(mitte2)));
            }
            teil.Index.AddRange([mitte, Ecke(rund[(i + 1) % n]), Ecke(rund[i])]);
        }
    }

    /// <summary>Liegt ein Stück der Strecke im Rechteck?</summary>
    private static bool Schneidet((Vector2 A, Vector2 B) r, Vector2 von, Vector2 bis)
    {
        float t0 = 0, t1 = 1;
        var d = r.B - r.A;
        for (int k = 0; k < 2; k++)
        {
            float a = k == 0 ? r.A.X : r.A.Y, e = k == 0 ? d.X : d.Y, v = k == 0 ? von.X : von.Y, b = k == 0 ? bis.X : bis.Y;
            if (Math.Abs(e) < 1e-7f) { if (a < v || a > b) return false; continue; }
            float x = (v - a) / e, y = (b - a) / e;
            t0 = Math.Max(t0, Math.Min(x, y));
            t1 = Math.Min(t1, Math.Max(x, y));
        }
        return t0 <= t1;
    }

    /// <summary>Vieleck am achsenparallelen Rechteck beschneiden (Sutherland-Hodgman).</summary>
    private static List<Vector2> Beschneiden(List<Vector2> vieleck, Vector2 von, Vector2 bis)
    {
        for (int seite = 0; seite < 4 && vieleck.Count > 0; seite++)
        {
            float Innen(Vector2 p) => seite switch { 0 => p.X - von.X, 1 => bis.X - p.X, 2 => p.Y - von.Y, _ => bis.Y - p.Y };
            var neu = new List<Vector2>();
            for (int i = 0; i < vieleck.Count; i++)
            {
                Vector2 a = vieleck[i], b = vieleck[(i + 1) % vieleck.Count];
                float x = Innen(a), y = Innen(b);
                if (x >= 0) neu.Add(a);
                if (x < 0 != y < 0) neu.Add(a + (b - a) * (x / (x - y)));
            }
            vieleck = neu;
        }
        return vieleck;
    }
}
