using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace Reichsgilde;

/// <summary>
/// Vorab gerechneter Teil des Oberteils je Körper (<c>game/daten/kragen_&lt;Körper&gt;.json</c>): Anteile der Achselglättung, Weg jedes
/// Punkts zur Innenlinie des Kragens und die Kanten, die am Kragen geteilt werden. Kennt Godot nicht, damit die Tests nachrechnen können.
/// Punkte sind nach ihrer Lage im Körpernetz geordnet, die Eckenfolge des Imports spielt keine Rolle.
/// Neu schreiben: tools/modelle/g1_kragendatei.py.
/// </summary>
internal sealed class KleiderKragenplan
{
    /// <summary>Ein Weg von 1 steht für 1/100 mm, ein Anteil von 1 für 1/10000.</summary>
    internal const float Wegmass = 1e-5f, Anteilmass = 1e-4f;
    /// <summary>Der Stoff über dem Kopfnetz endet 0,2 mm vor der Innenlinie.</summary>
    internal const int Grenze = 20;

    /// <summary>Erhöhen, wenn sich am Bau des Oberteils etwas ändert (KleiderNetz, KleiderKragen, KleiderKragenbindung, KleiderAchsel). Danach alles neu schreiben.</summary>
    internal const string Fassung = "3g-4";

    public required string Koerper { get; init; }
    /// <summary>Fassung beim Schreiben und SHA-256 der beiden fertigen Netze, der Maßdatei und der Gugelbindung, damit ein Test veraltete oder fremde Dateien findet.</summary>
    public string Bauart { get; set; } = "";
    public Dictionary<string, string> Netze { get; init; } = [];
    public required string Pruefsumme { get; init; }
    public required int Punkte { get; init; }
    /// <summary>Abwechselnd Punkt und Anteil der Achselglättung, nur Punkte über null, je 16 Bit (in der Datei Base64, das liest sich schnell).</summary>
    public required byte[] Anteile { get; init; }
    /// <summary>Weg je Punkt mit Vorzeichen, je 16 Bit. Ab 32 cm bleibt der Wert stehen, so weit reicht kein Kragen.</summary>
    public required byte[] Wege { get; init; }
    /// <summary>Je Runde Dreiergruppen aus zwei Punkten und dem Weg ihrer Mitte. Die Mitten bekommen fortlaufend die nächsten Nummern.</summary>
    public required int[][] Kanten { get; init; }

    internal int[] AnteilListe() => System.Array.ConvertAll(MemoryMarshal.Cast<byte, ushort>(Anteile).ToArray(), x => (int)x);
    internal int[] WegListe() => System.Array.ConvertAll(MemoryMarshal.Cast<byte, short>(Wege).ToArray(), x => (int)x);

    internal static KleiderKragenplan? Lesen(string json)
    {
        try { return JsonSerializer.Deserialize<KleiderKragenplan>(json); }
        catch (JsonException) { return null; }
    }

    internal bool Passt(string koerper, string pruefsumme, int punkte) =>
        Koerper == koerper && Pruefsumme == pruefsumme && Punkte == punkte && Wege.Length == 2 * punkte;

    private static ulong Schluessel(Vector3 p)
    {
        const long mitte = 1 << 20;      // 21 Bit je Achse zu 1/50 mm, reicht für 20 m
        ulong Teil(float x) => (ulong)(mitte + (long)MathF.Round(x * 50000)) & 0x1FFFFF;
        return Teil(p.X) << 42 | Teil(p.Y) << 21 | Teil(p.Z);
    }

    /// <summary>Fasst Ecken gleicher Lage zu Punkten zusammen und nummeriert diese nach ihrer Lage.</summary>
    internal static (int[][] Punkt, ulong[] Schluessel) Nummerieren(Vector3[][] lagen)
    {
        if (!BitConverter.IsLittleEndian) throw new PlatformNotSupportedException("Kragendateien sind Little Endian");
        int ecken = lagen.Sum(l => l.Length), e = 0;
        var (schluessel, folge) = (new ulong[ecken], new int[ecken]);
        foreach (var lage in lagen)
            foreach (var p in lage) { schluessel[e] = Schluessel(p); folge[e] = e++; }
        Array.Sort(schluessel, folge);
        var nummer = new int[ecken];
        int zahl = 0;
        for (e = 0; e < ecken; e++)
        {
            if (e == 0 || schluessel[e] != schluessel[zahl - 1]) schluessel[zahl++] = schluessel[e];
            nummer[folge[e]] = zahl - 1;
        }
        var punkt = new int[lagen.Length][];
        e = 0;
        for (int i = 0; i < lagen.Length; i++) punkt[i] = nummer[e..(e += lagen[i].Length)];
        return (punkt, schluessel[..zahl]);
    }

    private static ulong Mischen(ulong h) { h ^= h >> 31; h *= 0x9E3779B97F4A7C15; return h ^ h >> 29; }

    /// <summary>Ändert sich, sobald Punkte, Dreiecke oder eines der verwendeten Maße anders sind.</summary>
    internal static string Summe(ulong[] schluessel, int[][] punkt, int[][] index, Kleidmass mass)
    {
        ulong h = (ulong)schluessel.Length;
        foreach (ulong s in schluessel) h = Mischen(h + s);
        ulong flaechen = 0;
        for (int i = 0; i < index.Length; i++)
            for (int d = 0; d < index[i].Length; d += 3)
            {
                // Unabhängig von Reihenfolge und Drehsinn
                ulong a = (ulong)punkt[i][index[i][d]] + 1, b = (ulong)punkt[i][index[i][d + 1]] + 1, c = (ulong)punkt[i][index[i][d + 2]] + 1;
                flaechen += Mischen(a * b * c * 31 + (a + b + c)) * (i == index.Length - 1 ? 3u : 1u);
            }
        h = Mischen(h + flaechen);
        foreach (float x in mass.KragenLinie) h = Mischen(h + BitConverter.SingleToUInt32Bits(x));
        foreach (float x in new[] { mass.KragenLeinen, mass.HalsInnen, mass.AchselGlatt, mass.AchselUmkreis }) h = Mischen(h + BitConverter.SingleToUInt32Bits(x));
        if (mass.AchselKragenFrei) h = Mischen(h + 1);
        return h.ToString("x16");
    }

    /// <summary>Zerlegt ein Dreieck an seinen geteilten Kanten. Eine Mitte unter null heißt: Kante bleibt ganz.</summary>
    internal static void Zerlegen(int a, int b, int c, int ab, int bc, int ca, List<int> ziel)
    {
        int zahl = (ab >= 0 ? 1 : 0) + (bc >= 0 ? 1 : 0) + (ca >= 0 ? 1 : 0);
        if (zahl == 0) { ziel.AddRange([a, b, c]); return; }
        if (zahl == 3) { ziel.AddRange([a, ab, ca, ab, b, bc, ca, bc, c, ab, bc, ca]); return; }
        // Auf die geteilte Kante drehen, bei zweien auf die, der die andere folgt
        while (ab < 0 || zahl == 2 && bc < 0) (a, b, c, ab, bc, ca) = (b, c, a, bc, ca, ab);
        if (zahl == 1) ziel.AddRange([a, ab, c, ab, b, c]);
        else ziel.AddRange([ab, b, bc, a, ab, bc, a, bc, c]);
    }

    internal static ulong Kante(int p, int q) => p < q ? (ulong)p << 32 | (uint)q : (ulong)q << 32 | (uint)p;

    /// <summary>Kopfdreiecke, die von der Halsnaht aus außerhalb der Innenlinie liegen. Der Hals liegt innerhalb und trennt den Kopf ab.</summary>
    /// <param name="punkt">Punktnummern der Dreiecksecken, je drei.</param>
    /// <returns>Anfang jedes Dreiecks in <paramref name="punkt"/>, aufsteigend.</returns>
    internal static List<int> Ansatz(int[] punkt, int[] wege, bool[] naht)
    {
        var bei = new Dictionary<int, List<int>>();
        var offen = new Queue<int>();
        var erreicht = new HashSet<int>();
        for (int d = 0; d < punkt.Length; d += 3)
        {
            int a = punkt[d], b = punkt[d + 1], c = punkt[d + 2];
            if (wege[a] <= Grenze && wege[b] <= Grenze && wege[c] <= Grenze || a == b || b == c || a == c) continue;
            foreach (int p in (ReadOnlySpan<int>)[a, b, c])
            {
                if (!bei.TryGetValue(p, out var liste)) bei[p] = liste = [];
                liste.Add(d);
                if (naht[p] && wege[p] > Grenze && erreicht.Add(p)) offen.Enqueue(p);
            }
        }
        var wahl = new SortedSet<int>();
        while (offen.TryDequeue(out int p))
            foreach (int d in bei[p])
                if (wahl.Add(d))
                    for (int j = d; j < d + 3; j++)
                        if (wege[punkt[j]] > Grenze && erreicht.Add(punkt[j])) offen.Enqueue(punkt[j]);
        return wahl.ToList();
    }

    /// <summary>Rechnet den Plan aus den Netzen in der Bindelage. Die letzte Fläche ist das Kopfnetz.</summary>
    /// <param name="schultern">Beide Oberarmgelenke, nur für Körper mit Achselglättung.</param>
    internal static KleiderKragenplan Rechnen(Vector3[][] lagen, int[][] index, Vector3[] schultern, Kleidmass mass)
    {
        var (punkt, schluessel) = Nummerieren(lagen);
        int zahl = schluessel.Length, kopf = lagen.Length - 1;
        var ort = new Vector3[zahl];
        for (int i = 0; i <= kopf; i++) for (int j = 0; j < lagen[i].Length; j++) ort[punkt[i][j]] = lagen[i][j];

        var anteile = new List<int>();
        if (mass.AchselGlatt > 0)
        {
            var (nachbarn, rand) = KleiderGlaettung.Nachbarschaft(zahl, punkt[..kopf], index[..kopf]);
            var anteil = new float[zahl];
            foreach (int p in punkt[..kopf].SelectMany(p => p).Distinct())
                anteil[p] = schultern.Max(s => 1 - Stufe(mass.AchselUmkreis * .55f, mass.AchselUmkreis, Vector3.Distance(ort[p], s)));
            // Die Halsnaht bleibt liegen: Dort schließen Kopfnetz und Kragenansatz an.
            var fest = rand.Where(p => anteil[p] > 0).Select(p => ort[p]).ToArray();
            if (mass.AchselKragenFrei)
            {
                var kragen = new KleiderFlaechenmass(index.SelectMany((l, i) => l.Select(e => punkt[i][e])).Chunk(3).Select(d => (ort[d[0]], ort[d[1]], ort[d[2]])), mass.KragenLinie);
                float grenze = mass.KragenLeinen - mass.HalsInnen + .03f;   // Borte, Wolle und halbe lange Dreiecke dahinter
                fest = [.. fest, .. Enumerable.Range(0, zahl).Where(p => anteil[p] > 0 && kragen.Weg(ort[p]) <= grenze).Select(p => ort[p])];
            }
            for (int p = 0; p < zahl; p++)
            {
                if (anteil[p] > 0 && fest.Length > 0) anteil[p] *= Stufe(0, mass.AchselUmkreis * .3f, fest.Min(q => Vector3.Distance(q, ort[p])));
                int stufen = (int)MathF.Round(anteil[p] / Anteilmass);
                anteil[p] = stufen * Anteilmass;
                if (stufen > 0) anteile.AddRange([p, stufen]);
            }
            var wert = ort.Select(p => new[] { p.X, p.Y, p.Z }).ToArray();
            KleiderGlaettung.Mitteln(wert, nachbarn, anteil, mass.AchselGlatt);
            ort = wert.Select(w => new Vector3(w[0], w[1], w[2])).ToArray();
        }

        var dreiecke = index.Select((liste, i) => liste.Select(e => punkt[i][e]).ToArray()).ToArray();
        var messung = new KleiderFlaechenmass(dreiecke.SelectMany(l => l.Chunk(3)).Select(d => (ort[d[0]], ort[d[1]], ort[d[2]])), mass.KragenLinie);
        int Weg(Vector3 p) => Math.Clamp((int)MathF.Round(messung.Weg(p) / Wegmass), short.MinValue, short.MaxValue);
        var wege = ort.Select(Weg).ToList();
        var amRumpf = new bool[zahl];
        foreach (int p in punkt[..kopf].SelectMany(p => p)) amRumpf[p] = true;
        var ansatz = Ansatz(dreiecke[kopf], [.. wege], amRumpf);
        dreiecke[kopf] = ansatz.SelectMany(d => dreiecke[kopf][d..(d + 3)]).ToArray();

        // Kanten teilen, wo der geradlinige Verlauf im Dreieck mehr als einen halben Millimeter vom gemessenen Weg abweicht.
        const int fehler = 50;
        int bis = (int)MathF.Round((mass.KragenLeinen - mass.HalsInnen + .009f) / Wegmass), weite = (int)(KleiderFlaechenmass.Weite / Wegmass);
        var orte = ort.ToList();
        var alle = dreiecke.SelectMany(l => l).ToList();
        var kanten = new List<int[]>();
        for (int runde = 0; runde < 2; runde++)
        {
            var teilen = new SortedDictionary<ulong, int>();
            for (int d = 0; d < alle.Count; d += 3)
            {
                int[] e = [alle[d], alle[d + 1], alle[d + 2]];
                bool Betroffen(params int[] w) => w.Min() < bis && w.Max() > -200 && w.All(x => Math.Abs(x) < weite);
                bool eine = false;
                for (int j = 0; j < 3; j++)
                {
                    int p = e[j], q = e[(j + 1) % 3];
                    if (!Betroffen(wege[p], wege[q]) || Vector3.DistanceSquared(orte[p], orte[q]) < .006f * .006f) continue;
                    int w = Weg((orte[p] + orte[q]) * .5f);
                    if (Math.Abs(w - (wege[p] + wege[q]) * .5f) <= fehler) continue;
                    teilen[Kante(p, q)] = w;
                    eine = true;
                }
                if (eine || !Betroffen(wege[e[0]], wege[e[1]], wege[e[2]])) continue;
                if (Math.Abs(Weg((orte[e[0]] + orte[e[1]] + orte[e[2]]) / 3) - e.Average(p => wege[p])) <= fehler) continue;
                int lang = Enumerable.Range(0, 3).MaxBy(j => Vector3.DistanceSquared(orte[e[j]], orte[e[(j + 1) % 3]]));
                teilen[Kante(e[lang], e[(lang + 1) % 3])] = Weg((orte[e[lang]] + orte[e[(lang + 1) % 3]]) * .5f);
            }
            var mitte = new Dictionary<ulong, int>();
            foreach (var (k, w) in teilen)
            {
                mitte[k] = orte.Count;
                orte.Add((orte[(int)(k >> 32)] + orte[(int)(uint)k]) * .5f);
                wege.Add(w);
            }
            kanten.Add(teilen.SelectMany(t => new[] { (int)(t.Key >> 32), (int)(uint)t.Key, t.Value }).ToArray());
            var neu = new List<int>();
            for (int d = 0; d < alle.Count; d += 3)
            {
                int a = alle[d], b = alle[d + 1], c = alle[d + 2];
                Zerlegen(a, b, c, mitte.GetValueOrDefault(Kante(a, b), -1), mitte.GetValueOrDefault(Kante(b, c), -1), mitte.GetValueOrDefault(Kante(c, a), -1), neu);
            }
            alle = neu;
        }
        return new()
        {
            Koerper = mass.Koerper, Pruefsumme = Summe(schluessel, punkt, index, mass), Punkte = zahl,
            Anteile = MemoryMarshal.AsBytes<ushort>(anteile.Select(x => (ushort)x).ToArray()).ToArray(),
            Wege = MemoryMarshal.AsBytes<short>(wege.Take(zahl).Select(x => (short)x).ToArray()).ToArray(), Kanten = [.. kanten],
        };
    }

    private static float Stufe(float von, float bis, float x)
    {
        float t = Math.Clamp((x - von) / (bis - von), 0, 1);
        return t * t * (3 - 2 * t);
    }
}

/// <summary>Misst Wege auf den Flächen von Rumpf und Kopf rund um die Innenlinie des Kragens.</summary>
internal sealed class KleiderFlaechenmass
{
    // Bis zu dieser Luftlinie wird der Weg über die Fläche gemessen, dahinter reicht die Luftlinie selbst.
    internal const float Weite = .075f;
    private const float Zelle = .02f;

    private readonly List<(Vector3 A, Vector3 B, Vector3 C, Vector3 N)> _dreiecke = [];
    private readonly Dictionary<(int, int, int), List<int>> _zellen = [];
    private readonly Vector3[] _linie;
    private readonly Vector3 _mitte;
    private readonly float[] _richtung;

    internal KleiderFlaechenmass(IEnumerable<(Vector3 A, Vector3 B, Vector3 C)> dreiecke, float[] linie)
    {
        _linie = linie.Chunk(3).Select(p => new Vector3(p[0], p[1], p[2])).ToArray();
        var rand = new Vector3(Weite + Zelle);
        var (von, bis) = (_linie.Aggregate(Vector3.Min) - rand, _linie.Aggregate(Vector3.Max) + rand);
        foreach (var (a, b, c) in dreiecke)
        {
            var (klein, gross) = (Vector3.Min(a, Vector3.Min(b, c)), Vector3.Max(a, Vector3.Max(b, c)));
            var n = Vector3.Cross(c - a, b - a);
            if (klein.X > bis.X || klein.Y > bis.Y || klein.Z > bis.Z || gross.X < von.X || gross.Y < von.Y || gross.Z < von.Z || n.LengthSquared() < 1e-16f) continue;
            var ((x0, y0, z0), (x1, y1, z1)) = (Fach(klein), Fach(gross));
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++)
                    for (int z = z0; z <= z1; z++)
                    {
                        if (!_zellen.TryGetValue((x, y, z), out var liste)) _zellen[(x, y, z)] = liste = [];
                        liste.Add(_dreiecke.Count);
                    }
            _dreiecke.Add((a, b, c, Vector3.Normalize(n)));
        }
        for (int i = 0; i < _linie.Length; i++) _linie[i] = Auflegen(_linie[i]);
        _mitte = new Vector3(_linie.Average(p => p.X), _linie.Min(p => p.Y), (_linie.Min(p => p.Z) + _linie.Max(p => p.Z)) / 2);
        _richtung = _linie.Select(p => MathF.Atan2(p.X - _mitte.X, p.Z - _mitte.Z)).ToArray();
    }

    private static (int X, int Y, int Z) Fach(Vector3 p) => ((int)MathF.Floor(p.X / Zelle), (int)MathF.Floor(p.Y / Zelle), (int)MathF.Floor(p.Z / Zelle));

    private static readonly (int X, int Y, int Z)[] Nachbarn = Enumerable.Range(0, 27).Select(i => (X: i % 3 - 1, Y: i / 3 % 3 - 1, Z: i / 9 - 1))
        .OrderBy(v => v.X * v.X + v.Y * v.Y + v.Z * v.Z).ToArray();

    // Nächster Punkt der Fläche, die eigene Zelle zuerst. Zellen hinter dem bisher besten Treffer entfallen.
    private Vector3 Auflegen(Vector3 p)
    {
        var (ort, beste, mitte) = (p, float.PositiveInfinity, Fach(p));
        foreach (var v in Nachbarn)
        {
            var fach = (mitte.X + v.X, mitte.Y + v.Y, mitte.Z + v.Z);
            var ecke = new Vector3(fach.Item1, fach.Item2, fach.Item3) * Zelle;
            if (!_zellen.TryGetValue(fach, out var liste) || Vector3.DistanceSquared(Vector3.Clamp(p, ecke, ecke + new Vector3(Zelle)), p) >= beste) continue;
            foreach (int d in liste)
            {
                var (a, b, c, n) = _dreiecke[d];
                float lot = Vector3.Dot(p - a, n);
                if (lot * lot >= beste) continue;
                var q = p - n * lot;
                if (Vector3.Dot(Vector3.Cross(b - a, q - a), n) > 0 || Vector3.Dot(Vector3.Cross(c - b, q - b), n) > 0 || Vector3.Dot(Vector3.Cross(a - c, q - c), n) > 0)
                {
                    var (r, s, t) = (Strecke(p, a, b), Strecke(p, b, c), Strecke(p, c, a));
                    q = Vector3.DistanceSquared(r, p) < Vector3.DistanceSquared(s, p) ? r : s;
                    if (Vector3.DistanceSquared(t, p) < Vector3.DistanceSquared(q, p)) q = t;
                }
                float weit = Vector3.DistanceSquared(q, p);
                if (weit < beste) (ort, beste) = (q, weit);
            }
        }
        return ort;
    }

    private static Vector3 Strecke(Vector3 p, Vector3 a, Vector3 b) =>
        Vector3.Lerp(a, b, Math.Clamp(Vector3.Dot(p - a, b - a) / MathF.Max((b - a).LengthSquared(), 1e-12f), 0, 1));

    private static float Drehung(float von, float nach) => MathF.IEEERemainder(nach - von, MathF.Tau);

    // Innen liegt, was vom Halsansatz aus gesehen höher steht als die Linie in dieser Richtung.
    private bool Innen(Vector3 p)
    {
        float phi = MathF.Atan2(p.X - _mitte.X, p.Z - _mitte.Z), hoch = Hoch(p);
        for (int i = 0; i < _linie.Length; i++)
        {
            int j = (i + 1) % _linie.Length;
            float a = Drehung(_richtung[i], phi), b = Drehung(_richtung[i], _richtung[j]);
            if (a >= 0 && a < b) return hoch > Hoch(_linie[i]) + (Hoch(_linie[j]) - Hoch(_linie[i])) * a / b;
        }
        return hoch > 0;
    }

    private float Hoch(Vector3 p) => MathF.Atan2(p.Y - _mitte.Y, new Vector2(p.X - _mitte.X, p.Z - _mitte.Z).Length());

    private float Laenge(Vector3 von, Vector3 bis)
    {
        int stuecke = Math.Max(2, (int)MathF.Ceiling(Vector3.Distance(von, bis) / .005f));
        float weg = 0;
        var vorher = von;
        for (int k = 1; k <= stuecke; k++)
        {
            var hier = k == stuecke ? bis : Auflegen(Vector3.Lerp(von, bis, k / (float)stuecke));
            weg += Vector3.Distance(hier, vorher);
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
            float t = Math.Clamp(Vector3.Dot(p - a, b - a) / (b - a).LengthSquared(), 0, 1), weit = Vector3.DistanceSquared(Vector3.Lerp(a, b, t), p);
            if (weit < beste) (ziel, stelle, beste) = (Vector3.Lerp(a, b, t), i + t, weit);
        }
        float vorzeichen = Innen(p) ? -1 : 1, luft = MathF.Sqrt(beste);
        if (luft > Weite || luft < .002f) return vorzeichen * luft;
        // Über Wölbungen kann ein Nachbarpunkt der Linie auf der Fläche näher liegen.
        float weg = Laenge(p, ziel);
        foreach (float neben in new[] { -2f, -1f, 1f, 2f })
        {
            float q = (stelle + neben + _linie.Length) % _linie.Length;
            int i = (int)q % _linie.Length;
            var dort = Vector3.Lerp(_linie[i], _linie[(i + 1) % _linie.Length], q - (int)q);
            if (Vector3.Distance(dort, p) < weg) weg = MathF.Min(weg, Laenge(p, dort));
        }
        return vorzeichen * weg;
    }
}
