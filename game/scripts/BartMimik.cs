using System.Numerics;

namespace Reichsgilde;

/// <summary>
/// Bindet die Strähnen der Ruheform an die Haut (27.12.2026): Lächeln bewegt die Bartwurzeln bis 13 mm, die Enden der Gesichtsregler bis 7 mm.
/// Je Strähne stehen zwei Punkte fest, Wurzel und Spitze. Jeder folgt dem Hautdreieck darunter; was frei hängt, folgt dem Kinn.
/// Kennt Godot nicht; alle Maße in Metern im Kopfraum.
/// </summary>
internal sealed class BartMimik
{
    /// <summary>Kinnspitze der Werkstattköpfe. Hier hängen Zöpfe, Leder und Ringe.</summary>
    internal static readonly Vector3 Kinn = new(0, -.065f, .105f);

    private const float Frei = .012f;      // so weit über der Haut folgt eine Spitze dem Kinn
    private const float Kurz = .015f;      // kürzere Strähnen bewegen sich starr
    private const float Merklich = .00005f;

    /// <summary>Gesichtshaut unterhalb der Augen: nur dort wächst Bart.</summary>
    internal sealed class Haut
    {
        internal readonly Vector3[] Punkte;
        internal readonly int[] Dreiecke;
        internal readonly (string Name, Vector3[] Weg)[] Formen;
        private readonly List<int>[] _an;

        internal Haut(Vector3[] punkte, int[] dreiecke, IEnumerable<(string Name, Vector3[] Weg)> formen)
        {
            var neu = new int[punkte.Length];
            var alt = new List<int>();
            Array.Fill(neu, -1);
            // Nach Höhe sortiert: so schaut die Suche nur in die nächsten Reihen
            foreach (int i in Enumerable.Range(0, punkte.Length).Where(i => punkte[i].Y < .035f && punkte[i].Z > -.01f).OrderBy(i => punkte[i].Y))
            {
                neu[i] = alt.Count;
                alt.Add(i);
            }
            Punkte = alt.Select(i => punkte[i]).ToArray();
            var d = new List<int>();
            for (int i = 0; i + 2 < dreiecke.Length; i += 3)
                if (neu[dreiecke[i]] >= 0 && neu[dreiecke[i + 1]] >= 0 && neu[dreiecke[i + 2]] >= 0)
                    for (int k = 0; k < 3; k++) d.Add(neu[dreiecke[i + k]]);
            Dreiecke = d.ToArray();
            Formen = formen.Select(f => (f.Name, Weg: alt.Select(i => f.Weg[i]).ToArray()))
                .Where(f => f.Weg.Any(w => w.LengthSquared() > Merklich * Merklich)).ToArray();
            _an = Punkte.Select(_ => new List<int>()).ToArray();
            for (int i = 0; i < Dreiecke.Length; i++) _an[Dreiecke[i]].Add(i / 3);
        }

        /// <summary>Drei Hautpunkte mit Gewichten: das nächste Dreieck am nächsten Punkt. Dazu der Abstand.</summary>
        internal (int A, int B, int C, Vector3 Anteil, float Abstand) Sitz(Vector3 p)
        {
            int nah = 0;
            float best = float.MaxValue;
            int mitte = 0;
            for (int bis = Punkte.Length; mitte < bis;)
            {
                int m = (mitte + bis) / 2;
                if (Punkte[m].Y < p.Y) mitte = m + 1; else bis = m;
            }
            void Pruefen(int i)
            {
                float q = Vector3.DistanceSquared(Punkte[i], p);
                if (q < best) (best, nah) = (q, i);
            }
            for (int i = mitte; i < Punkte.Length && (Punkte[i].Y - p.Y) * (Punkte[i].Y - p.Y) < best; i++) Pruefen(i);
            for (int i = mitte - 1; i >= 0 && (Punkte[i].Y - p.Y) * (Punkte[i].Y - p.Y) < best; i--) Pruefen(i);
            (int, int, int, Vector3, float) aus = (nah, nah, nah, Vector3.UnitX, MathF.Sqrt(best));
            foreach (int t in _an[nah])
            {
                int a = Dreiecke[3 * t], b = Dreiecke[3 * t + 1], c = Dreiecke[3 * t + 2];
                var w = Anteile(p, Punkte[a], Punkte[b], Punkte[c]);
                float q = Vector3.DistanceSquared(Punkte[a] * w.X + Punkte[b] * w.Y + Punkte[c] * w.Z, p);
                if (q < best) (best, aus) = (q, (a, b, c, w, MathF.Sqrt(q)));
            }
            return aus;
        }

        // Fußpunkt in der Ebene, auf das Dreieck begrenzt. Am Rand genügt das, dort grenzt das nächste Dreieck an.
        private static Vector3 Anteile(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 u = b - a, v = c - a, w = p - a;
            float uu = Vector3.Dot(u, u), uv = Vector3.Dot(u, v), vv = Vector3.Dot(v, v), wu = Vector3.Dot(w, u), wv = Vector3.Dot(w, v);
            float det = uu * vv - uv * uv;
            if (det < 1e-18f) return Vector3.UnitX;
            float y = Math.Max(0, (vv * wu - uv * wv) / det), z = Math.Max(0, (uu * wv - uv * wu) / det);
            float zuviel = Math.Max(1, y + z);
            return new(1 - (y + z) / zuviel, y / zuviel, z / zuviel);
        }
    }

    /// <summary>Formschlüssel, die diesen Bart bewegen. In dieser Reihenfolge erwartet <see cref="Rechnen"/> die Werte.</summary>
    internal readonly string[] Formen;
    /// <summary>Wege in Metern (W ist ungenutzt), je Strähne Wurzel und Spitze. Das letzte Paar ist das Kinn.</summary>
    internal readonly Vector4[] Wege;
    /// <summary>Nummer des Kinnpaars, für alles, was frei hängt.</summary>
    internal readonly int Kinnpaar;
    internal Vector3 Kinnweg => new(Wege[^1].X, Wege[^1].Y, Wege[^1].Z);
    private readonly Vector4[][] _formen;  // je Form der Weg der Hautpunkte unter dem Bart
    private readonly Vector4[] _haut;      // deren Summe
    private readonly (int A, int B, int C, float U, float V, float W)[] _sitz;

    internal BartMimik(Haut haut, IReadOnlyList<(Vector3 Wurzel, Vector3 Spitze)> straehnen)
    {
        int n = Kinnpaar = straehnen.Count;
        var sitz = new (int A, int B, int C, Vector3 Anteil, float Abstand)[2 * n + 2];
        var kinn = sitz[2 * n] = sitz[2 * n + 1] = haut.Sitz(Kinn);
        for (int i = 0; i < n; i++)
        {
            var (wurzel, spitze) = straehnen[i];
            var w = haut.Sitz(wurzel);
            sitz[2 * i] = w.Abstand > Frei ? kinn : w;
            if (Vector3.DistanceSquared(wurzel, spitze) < Kurz * Kurz) sitz[2 * i + 1] = sitz[2 * i];
            else sitz[2 * i + 1] = haut.Sitz(spitze) is var s && s.Abstand > Frei ? kinn : s;
        }
        // Nur die Hautpunkte unter dem Bart; ihre Wege werden je Bild einmal summiert
        int[] unten = sitz.SelectMany(s => new[] { s.A, s.B, s.C }).Distinct().ToArray();
        var nummer = new int[haut.Punkte.Length];
        for (int i = 0; i < unten.Length; i++) nummer[unten[i]] = i;
        _sitz = Array.ConvertAll(sitz, s => (nummer[s.A], nummer[s.B], nummer[s.C], s.Anteil.X, s.Anteil.Y, s.Anteil.Z));
        var formen = haut.Formen.Select(f => (f.Name, Weg: Array.ConvertAll(unten, i => new Vector4(f.Weg[i], 0))))
            .Where(f => f.Weg.Any(w => w.LengthSquared() > Merklich * Merklich)).ToArray();
        Formen = formen.Select(f => f.Name).ToArray();
        _formen = formen.Select(f => f.Weg).ToArray();
        _haut = new Vector4[unten.Length];
        Wege = new Vector4[2 * n + 2];
    }

    internal void Rechnen(ReadOnlySpan<float> werte)
    {
        Array.Clear(_haut);
        for (int f = 0; f < _formen.Length; f++)
        {
            float w = werte[f];
            if (w == 0) continue;
            var je = _formen[f];
            for (int i = 0; i < _haut.Length; i++) _haut[i] += je[i] * w;
        }
        for (int i = 0; i < Wege.Length; i++)
        {
            ref readonly var s = ref _sitz[i];
            Wege[i] = _haut[s.A] * s.U + _haut[s.B] * s.V + _haut[s.C] * s.W;
        }
    }
}
