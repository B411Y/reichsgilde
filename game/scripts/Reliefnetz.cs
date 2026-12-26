using System.Numerics;

namespace Reichsgilde;

/// <summary>
/// Zerlegt ebene Flächen eines Modells (auch mit Fenster- und Torausschnitten) so, dass das Relief zum Rand hin auslaufen kann, und teilt sie in Blöcke:
/// Die Blöcke vor der Kamera bekommen ein feines Raster, das der Shader verschiebt, alle anderen bleiben flach. Kennt Godot nicht (ReliefnetzTests.cs).
/// </summary>
internal sealed class Reliefnetz
{
    /// <summary>Kantenlänge eines Blocks und Rasterweite (Meter). 20 × 20 Zellen je Block.</summary>
    public const float Block = 0.48f;
    public const int Zellen = 20;
    /// <summary>Am Rand bleibt eine Zelle ganz flach, danach steigt das Gewicht auf dieser Breite auf 1.</summary>
    public const float Rand = 0.08f;
    private const float Zelle = Block / Zellen;
    private const float Flach = Zelle * 1.42f;
    private const float Gleich = 0.0003f;

    public readonly record struct Ecke(Vector3 Ort, Vector3 Normale, Vector4 Tangente, Vector2 Uv, float Gewicht);

    /// <summary>Fertige Dreiecke einer Schicht.</summary>
    public sealed class Teil
    {
        public readonly List<Ecke> Ecken = new();
        public readonly List<int> Index = new();
    }

    public sealed class Stueck
    {
        internal Ebene Eltern = null!;
        internal Vector2 Von, Bis;
        internal Teil Einfach = null!;
        internal Teil? Fein;
        public Vector3 Mitte { get; internal set; }
        public float Radius { get; internal set; }
        public int Schicht => Eltern.Schicht;
        /// <summary>Meter je Wiederholung der Textur.</summary>
        public float Kachel => 1f / new Vector2(Eltern.UvU.X, Eltern.UvV.X).Length();
        public int Rasterzellen => Zellen * Zellen;

        public float Abstand(Vector3 auge)
        {
            var p = Eltern.Flach(auge);
            return Vector3.Distance(auge, Eltern.Ort(Vector2.Clamp(p, Von, Bis)));
        }

        public bool Zugewandt(Vector3 auge) => Vector3.Dot(Eltern.N, auge) > Eltern.D;
        public Teil Netz(bool fein) => fein ? Fein ??= Eltern.Raster(this) : Einfach;
    }

    internal sealed class Ebene
    {
        public Vector3 N, U, V;
        public float D;
        public int Schicht;
        public Vector4 Tangente;
        public Vector2 UvStart, UvU, UvV; // Texturkoordinate = Start + x · UvU + y · UvV
        public readonly List<(Vector2 A, Vector2 B, Vector2 C)> Dreiecke = new();
        public readonly List<(Vector2 A, Vector2 B)> Raender = new();

        public Vector2 Flach(Vector3 p) => new(Vector3.Dot(U, p), Vector3.Dot(V, p));
        public Vector3 Ort(Vector2 p) => N * D + U * p.X + V * p.Y;
        private float Randabstand(Vector2 p, List<(Vector2 A, Vector2 B)> raender)
        {
            float best = float.MaxValue;
            foreach (var (a, b) in raender)
            {
                var ab = b - a;
                float t = Math.Clamp(Vector2.Dot(p - a, ab) / ab.LengthSquared(), 0, 1);
                best = Math.Min(best, Vector2.DistanceSquared(p, a + ab * t));
            }
            return MathF.Sqrt(best);
        }
        private Ecke Punkt(Vector2 p, List<(Vector2 A, Vector2 B)> raender) => new(Ort(p), N, Tangente, UvStart + UvU * p.X + UvV * p.Y,
            Math.Clamp((Randabstand(p, raender) - Reliefnetz.Flach) / Rand, 0, 1));

        private bool Drin(Vector2 p)
        {
            foreach (var (a, b, c) in Dreiecke)
                if (Kreuz(b - a, p - a) >= 0 && Kreuz(c - b, p - b) >= 0 && Kreuz(a - c, p - c) >= 0) return true;
            return false;
        }

        private List<(Vector2 A, Vector2 B)> Nahe(Vector2 von, Vector2 bis, float weite)
        {
            var w = new Vector2(weite);
            return Raender.Where(r => Schneidet(r, von - w, bis + w)).ToList();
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

        /// <summary>Netz über den angegebenen Linien. Zellen ohne Rand darin sind ganz voll oder leer, die übrigen werden an den Dreiecken beschnitten.</summary>
        private Teil Netz(List<float> xs, List<float> ys, List<(Vector2 A, Vector2 B)> raender)
        {
            var teil = new Teil();
            var ecken = new int[xs.Count * ys.Count];
            int Knoten(int x, int y)
            {
                ref int i = ref ecken[y * xs.Count + x];
                if (i == 0) { teil.Ecken.Add(Punkt(new(xs[x], ys[y]), raender)); i = teil.Ecken.Count; }
                return i - 1;
            }
            // Weit weg von jedem Rand ist der ganze Block voll oder leer: einmal fragen genügt.
            bool frei = raender.Count == 0;
            if (frei && !Drin(new((xs[0] + xs[^1]) / 2, (ys[0] + ys[^1]) / 2))) return teil;
            for (int y = 0; y + 1 < ys.Count; y++)
                for (int x = 0; x + 1 < xs.Count; x++)
                {
                    Vector2 a = new(xs[x], ys[y]), b = new(xs[x + 1], ys[y + 1]);
                    var innen = new Vector2(Gleich);
                    if (!raender.Any(r => Schneidet(r, a + innen, b - innen)))
                    {
                        if (!frei && !Drin((a + b) / 2)) continue;
                        int i = Knoten(x, y), j = Knoten(x + 1, y), k = Knoten(x + 1, y + 1), l = Knoten(x, y + 1);
                        teil.Index.AddRange([i, k, j, i, l, k]); // im Uhrzeigersinn von vorn, wie Godot es erwartet
                        continue;
                    }
                    foreach (var (p, q, r) in Dreiecke)
                    {
                        var vieleck = Beschneiden([p, q, r], a, b);
                        if (vieleck.Count < 3) continue;
                        int erste = teil.Ecken.Count;
                        foreach (var e in vieleck) teil.Ecken.Add(Punkt(e, raender));
                        for (int e = 2; e < vieleck.Count; e++)
                            if (Kreuz(vieleck[e - 1] - vieleck[0], vieleck[e] - vieleck[0]) > 1e-9f)
                                teil.Index.AddRange([erste, erste + e, erste + e - 1]);
                    }
                }
            return teil;
        }

        public Teil Raster(Stueck s) => Netz(Linien(s.Von.X, s.Bis.X), Linien(s.Von.Y, s.Bis.Y), Nahe(s.Von, s.Bis, Reliefnetz.Flach + Rand));

        private static List<float> Linien(float von, float bis) =>
            Enumerable.Range(0, Zellen + 1).Select(i => i == Zellen ? bis : von + (bis - von) * i / Zellen).ToList();

        /// <summary>Flache Fassung: Linien nur dort, wo das Gewicht am Rand knickt. Schräge Ränder (Torbogen) bekommen Felder von 6 cm.</summary>
        private Teil Einfach(Vector2 von, Vector2 bis)
        {
            var nahe = Nahe(von, bis, Reliefnetz.Flach + Rand);
            List<float> xs = [von.X, bis.X], ys = [von.Y, bis.Y];
            foreach (var (a, b) in nahe)
            {
                bool senkrecht = Math.Abs(a.X - b.X) < Gleich, waagerecht = Math.Abs(a.Y - b.Y) < Gleich;
                if (!senkrecht && !waagerecht)
                    for (int i = 1; i < 8; i++) { xs.Add(von.X + Block * i / 8); ys.Add(von.Y + Block * i / 8); }
                foreach (float w in new[] { 0, Reliefnetz.Flach, Reliefnetz.Flach + Rand })
                {
                    if (senkrecht) { xs.Add(a.X - w); xs.Add(a.X + w); }
                    if (waagerecht) { ys.Add(a.Y - w); ys.Add(a.Y + w); }
                }
            }
            List<float> Ordnen(List<float> l, float a, float b)
            {
                var neu = new List<float> { a };
                foreach (float w in l.Order())
                    if (w > neu[^1] + 0.002f && w < b - 0.002f) neu.Add(w);
                neu.Add(b);
                return neu;
            }
            return Netz(Ordnen(xs, von.X, bis.X), Ordnen(ys, von.Y, bis.Y), nahe);
        }

        public IEnumerable<Stueck> Bloecke()
        {
            RaenderSuchen();
            var alle = Dreiecke.SelectMany(d => new[] { d.A, d.B, d.C }).ToList();
            var min = alle.Aggregate(Vector2.Min);
            var max = alle.Aggregate(Vector2.Max);
            for (float y = min.Y; y < max.Y - Gleich; y += Block)
                for (float x = min.X; x < max.X - Gleich; x += Block)
                {
                    Vector2 von = new(x, y), bis = von + new Vector2(Block);
                    var einfach = Einfach(von, bis);
                    if (einfach.Index.Count == 0) continue;
                    yield return new Stueck { Eltern = this, Von = von, Bis = bis, Einfach = einfach,
                        Mitte = Ort((von + bis) / 2), Radius = Block * 0.7072f };
                }
        }

        /// <summary>Rand ist, was nur zu einem Dreieck gehört. Kanten werden vorher an allen Ecken geteilt, die auf ihnen liegen.</summary>
        private void RaenderSuchen()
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
    public List<Stueck> Stuecke { get; } = new();

    private static float Kreuz(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

    /// <summary>
    /// Nimmt die Dreiecke auf, die von mindestens einem Blickpunkt aus von vorn zu sehen sind. Weil die Kamera nur zwischen den Blickpunkten schwenkt,
    /// sieht sie die übrigen (Außenseiten, Unterseiten) nie. Rückgabe je Dreieck: aufgenommen?
    /// </summary>
    public bool[] Dazu(Vector3[] orte, Vector3[] normalen, Vector2[] uv, int[] index, int schicht, IReadOnlyList<Vector3> blicke)
    {
        var genommen = new bool[index.Length / 3];
        var groesste = new Dictionary<Ebene, float>();
        for (int i = 0; i < genommen.Length; i++)
        {
            int k = index[3 * i], l = index[3 * i + 1], m = index[3 * i + 2];
            Vector3 a = orte[k], b = orte[l], c = orte[m];
            var n = Vector3.Cross(b - a, c - a);
            float flaeche = n.Length();
            if (flaeche < 1e-7f) continue;
            n /= flaeche;
            if (Vector3.Dot(n, normalen[k]) < 0) n = -n;
            float d = Vector3.Dot(n, a);
            if (!blicke.Any(p => Vector3.Dot(n, p) > d + 0.001f)) continue;
            genommen[i] = true;
            var ebene = _ebenen.Find(e => e.Schicht == schicht && Vector3.Dot(e.N, n) > 0.9995f
                && Math.Abs(Vector3.Dot(e.N, a) - e.D) < 0.0008f && Math.Abs(Vector3.Dot(e.N, b) - e.D) < 0.0008f && Math.Abs(Vector3.Dot(e.N, c) - e.D) < 0.0008f);
            if (ebene is null)
            {
                var u = Math.Abs(n.Y) > 0.7f ? Vector3.UnitX : Vector3.Cross(Vector3.UnitY, n);
                u = Vector3.Normalize(u - n * Vector3.Dot(u, n));
                _ebenen.Add(ebene = new Ebene { N = n, D = d, U = u, V = Vector3.Cross(n, u), Schicht = schicht });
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
        return genommen;
    }

    public void Fertig()
    {
        foreach (var ebene in _ebenen) Stuecke.AddRange(ebene.Bloecke());
    }

    /// <summary>
    /// Die Blöcke mit feinem Raster: die nächsten zuerst, bis die Zellen aufgebraucht sind. <paramref name="fern"/> ist der Abstand, bei dem die Verschiebung
    /// null sein muss, damit am nächsten flachen Block keine Lücke entsteht; <paramref name="spiel"/> zieht ab, was sich die Kamera ohne Neubau bewegen darf.
    /// </summary>
    public HashSet<Stueck> Waehlen(Vector3 auge, float hoechstens, float spiel, int maxZellen, Func<Stueck, bool> sichtbar, out float fern)
    {
        var wahl = new HashSet<Stueck>();
        fern = hoechstens;
        foreach (var (s, abstand) in Stuecke.Where(s => s.Zugewandt(auge)).Select(s => (s, Abstand: s.Abstand(auge)))
                     .Where(x => x.Abstand < hoechstens + spiel && sichtbar(x.s)).OrderBy(x => x.Abstand))
        {
            if (maxZellen < s.Rasterzellen) { fern = Math.Min(fern, abstand - spiel); break; }
            maxZellen -= s.Rasterzellen;
            wahl.Add(s);
        }
        fern = Math.Max(fern, 0.01f);
        return wahl;
    }

    public Teil Bauen(int schicht, HashSet<Stueck> fein)
    {
        var alles = new Teil();
        foreach (var s in Stuecke)
        {
            if (s.Schicht != schicht) continue;
            var teil = s.Netz(fein.Contains(s));
            int erste = alles.Ecken.Count;
            alles.Ecken.AddRange(teil.Ecken);
            foreach (int i in teil.Index) alles.Index.Add(erste + i);
        }
        return alles;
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
