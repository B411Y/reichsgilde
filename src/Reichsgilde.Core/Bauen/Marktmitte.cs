using System.Runtime.CompilerServices;
using Reichsgilde.Core.Kartenwerkstatt;

namespace Reichsgilde.Core.Bauen;

/// <summary>
/// Die Mitte eines Marktplatzes mit Ringfahrbahn (HM-14, HM-16): alles, was die Pferdewagen auf keiner ihrer Bahnen und an keinem Halt überfahren (<see cref="Marktring"/>), mit
/// <see cref="Rand"/> Luft. Das Bild legt dort einen gröberen Stein und an der Grenze eine Reihe Randsteine. Gerechnet aus der Karte, nichts ist gemalt;
/// ein anderer Platz bekommt seine Mitte von selbst. Nur fürs Bild, die Wirtschaft kennt sie nicht.
/// </summary>
public sealed class Marktmitte
{
    /// <summary>Abstand der Rasterpunkte (m).</summary>
    public const double Zelle = 0.25;

    /// <summary>So weit liegt die Grenze neben der befahrenen Fläche (m): genau eine Reihe Randsteine. Stände halten 0,3 m Abstand zur Fahrbahn und stehen so ganz in der Mitte.</summary>
    public const double Rand = 0.28;

    private const double Fein = 0.1;

    /// <summary>So nah an der Grenze (m) sind Abstand und Stelle genau gerechnet, weiter weg ist der Abstand auf wenige Zentimeter genau und die Stelle 0.</summary>
    public const double Genau = 2;

    private static readonly ConditionalWeakTable<Marktring, Marktmitte[]> Gemerkt = new();

    /// <summary>Der erste Rasterpunkt (Welt).</summary>
    public double X0 { get; }
    public double Z0 { get; }

    /// <summary>Zahl der Rasterpunkte je Richtung.</summary>
    public int Breite { get; }
    public int Hoehe { get; }

    /// <summary>Länge der Grenze (m) und ihre Fläche (m²).</summary>
    public double Umfang { get; }
    public double Flaeche { get; }

    /// <summary>Je Rasterpunkt der Abstand zur Grenze (m, in der Mitte positiv) und die Stelle auf ihr (m ab ihrem Anfang).</summary>
    public IReadOnlyList<float> Abstand => _abstand;
    public IReadOnlyList<float> Lauf => _lauf;

    private readonly float[] _abstand, _lauf;

    private Marktmitte(double x0, double z0, int breite, int hoehe, float[] abstand, float[] lauf, double umfang, double flaeche) =>
        (X0, Z0, Breite, Hoehe, _abstand, _lauf, Umfang, Flaeche) = (x0, z0, breite, hoehe, abstand, lauf, umfang, flaeche);

    /// <summary>Die Mitte des Platzes dieser Karte – null ohne Ringfahrbahn oder wenn die Wagen keine Mitte frei lassen. Einmal je Platz gerechnet.</summary>
    public static Marktmitte? Fuer(Stadtkarte? karte)
    {
        if (Marktring.Fuer(karte) is not { } ring) return null;
        var gemerkt = Gemerkt.GetValue(ring, r => Rechnen(r) is { } m ? new[] { m } : Array.Empty<Marktmitte>());
        return gemerkt.Length > 0 ? gemerkt[0] : null;
    }

    /// <summary>Der Abstand zur Grenze an einem Ort (m, in der Mitte positiv, zwischen den Rasterpunkten gemittelt); außerhalb des Rasters der Wert am Rand.</summary>
    public double AbstandBei(double x, double z)
    {
        var u = Math.Clamp((x - X0) / Zelle, 0, Breite - 1.001);
        var v = Math.Clamp((z - Z0) / Zelle, 0, Hoehe - 1.001);
        var (i, j) = ((int)u, (int)v);
        var (a, b) = (u - i, v - j);
        double W(int p, int q) => _abstand[q * Breite + p];
        return (W(i, j) * (1 - a) + W(i + 1, j) * a) * (1 - b) + (W(i, j + 1) * (1 - a) + W(i + 1, j + 1) * a) * b;
    }

    private static Marktmitte? Rechnen(Marktring ring)
    {
        var g = ring.Platz;
        var ecken = Kartengrenzen.GebaeudeEcken(g.Baustein, g.Punkt[0], g.Punkt[1], g.Drehung, g.Massstab);
        double x0 = ecken.Min(p => p.X), z0 = ecken.Min(p => p.Z), x1 = ecken.Max(p => p.X), z1 = ecken.Max(p => p.Z);

        // 1. Was die Wagen überfahren, im feinen Raster; was nicht zum Platz gehört, zählt wie befahren (die Mitte bleibt so immer auf dem Platz)
        int nx = (int)Math.Ceiling((x1 - x0) / Fein), nz = (int)Math.Ceiling((z1 - z0) / Fein);
        var frei = new bool[nx * nz];
        Fuellen(frei, nx, nz, x0, z0, ecken, true);
        foreach (var rechteck in ring.Befahren()) Fuellen(frei, nx, nz, x0, z0, rechteck, false);

        // 2. Das zusammenhängende Stück um die Platzmitte
        var mitte = new bool[nx * nz];
        int mi = (int)((ring.Platz.Punkt[0] - x0) / Fein), mj = (int)((ring.Platz.Punkt[1] - z0) / Fein);
        var offen = new Stack<int>();
        void Nimm(int i, int j)
        {
            if (i < 0 || j < 0 || i >= nx || j >= nz || !frei[j * nx + i] || mitte[j * nx + i]) return;
            mitte[j * nx + i] = true;
            offen.Push(j * nx + i);
        }
        Nimm(mi, mj);
        while (offen.TryPop(out var k))
        {
            var (i, j) = (k % nx, k / nx);
            Nimm(i + 1, j); Nimm(i - 1, j); Nimm(i, j + 1); Nimm(i, j - 1);
        }
        bool Drin(int i, int j) => i >= 0 && j >= 0 && i < nx && j < nz && mitte[j * nx + i];
        var kante = new List<Kartenort>();
        for (var j = -1; j <= nz; j++)
            for (var i = -1 + (j & 1); i <= nx; i += 2) // jedes zweite Feld genügt: Geglättet wird ohnehin
                if (!Drin(i, j) && (Drin(i + 1, j) || Drin(i - 1, j) || Drin(i, j + 1) || Drin(i, j - 1)))
                    kante.Add(new Kartenort(x0 + (i + 0.5) * Fein, z0 + (j + 0.5) * Fein));
        if (kante.Count == 0) return null;

        // 3. Abstand zur befahrenen Fläche im groben Raster, leicht geglättet (sonst treppt die Grenze im Zug der Rasterpunkte)
        int b = (int)Math.Ceiling((x1 - x0) / Zelle) + 1, h = (int)Math.Ceiling((z1 - z0) / Zelle) + 1;
        var d = new double[b * h];
        for (var j = 0; j < h; j++)
            for (var i = 0; i < b; i++)
            {
                double x = x0 + i * Zelle, z = z0 + j * Zelle, q = double.MaxValue;
                foreach (var k in kante) q = Math.Min(q, (k.X - x) * (k.X - x) + (k.Z - z) * (k.Z - z));
                d[j * b + i] = (Drin((int)Math.Floor((x - x0) / Fein), (int)Math.Floor((z - z0) / Fein)) ? Math.Sqrt(q) : -Math.Sqrt(q)) - Rand;
            }
        for (var runde = 0; runde < 4; runde++)
        {
            var neu = new double[b * h];
            for (var j = 0; j < h; j++)
                for (var i = 0; i < b; i++)
                    neu[j * b + i] = (4 * d[j * b + i] + d[j * b + Math.Max(i - 1, 0)] + d[j * b + Math.Min(i + 1, b - 1)] + d[Math.Max(j - 1, 0) * b + i] + d[Math.Min(j + 1, h - 1) * b + i]) / 8;
            d = neu;
        }
        for (var j = 0; j < h; j++) // die äußerste Reihe liegt nie in der Mitte: Die Grenze schließt sich
            for (var i = 0; i < b; i++)
                if (i == 0 || j == 0 || i == b - 1 || j == h - 1) d[j * b + i] = Math.Min(d[j * b + i], -0.01);

        // 4. Die Grenze als Zug von Punkten; daraus je Rasterpunkt der genaue Abstand und die Stelle auf ihr
        var zug = Grenze(d, b, h);
        if (zug.Count < 8) return null;
        var laenge = new double[zug.Count + 1];
        double flaeche = 0;
        for (var k = 0; k < zug.Count; k++)
        {
            var (p, q) = (zug[k], zug[(k + 1) % zug.Count]);
            laenge[k + 1] = laenge[k] + Math.Sqrt((q.X - p.X) * (q.X - p.X) + (q.Z - p.Z) * (q.Z - p.Z)) * Zelle;
            flaeche += (p.X * q.Z - q.X * p.Z) / 2 * Zelle * Zelle;
        }
        var abstand = new float[b * h];
        var lauf = new float[b * h];
        for (var j = 0; j < h; j++)
            for (var i = 0; i < b; i++)
            {
                if (Math.Abs(d[j * b + i]) > Genau) // weit weg braucht niemand die Stelle
                {
                    abstand[j * b + i] = (float)d[j * b + i];
                    continue;
                }
                double best = double.MaxValue, stelle = 0;
                for (var k = 0; k < zug.Count; k++)
                {
                    var (p, q) = (zug[k], zug[(k + 1) % zug.Count]);
                    double vx = q.X - p.X, vz = q.Z - p.Z, l2 = vx * vx + vz * vz;
                    var t = l2 > 0 ? Math.Clamp(((i - p.X) * vx + (j - p.Z) * vz) / l2, 0, 1) : 0;
                    double ex = p.X + t * vx - i, ez = p.Z + t * vz - j, q2 = ex * ex + ez * ez;
                    if (q2 < best) (best, stelle) = (q2, laenge[k] + t * (laenge[k + 1] - laenge[k]));
                }
                abstand[j * b + i] = (float)(Math.Sqrt(best) * Zelle * (d[j * b + i] > 0 ? 1 : -1));
                lauf[j * b + i] = (float)stelle;
            }
        return new Marktmitte(x0, z0, b, h, abstand, lauf, laenge[^1], Math.Abs(flaeche));
    }

    /// <summary>Setzt alle feinen Rasterfelder, deren Mitte im konvexen Vieleck liegt.</summary>
    private static void Fuellen(bool[] bild, int nx, int nz, double x0, double z0, IReadOnlyList<Kartenort> eck, bool wert)
    {
        double c = double.MaxValue, d = double.MinValue;
        foreach (var p in eck) (c, d) = (Math.Min(c, p.Z), Math.Max(d, p.Z));
        int j0 = Math.Max(0, (int)Math.Ceiling((c - z0) / Fein - 0.5)), j1 = Math.Min(nz - 1, (int)Math.Floor((d - z0) / Fein - 0.5));
        for (var j = j0; j <= j1; j++)
        {
            // je Reihe das Stück zwischen linker und rechter Kante
            double z = z0 + (j + 0.5) * Fein, links = double.MaxValue, rechts = double.MinValue;
            for (var k = 0; k < eck.Count; k++)
            {
                var (p, q) = (eck[k], eck[(k + 1) % eck.Count]);
                if (Math.Min(p.Z, q.Z) > z || Math.Max(p.Z, q.Z) < z) continue;
                var (u, v) = p.Z == q.Z ? (p.X, q.X) : (p.X + (z - p.Z) / (q.Z - p.Z) * (q.X - p.X), p.X + (z - p.Z) / (q.Z - p.Z) * (q.X - p.X));
                (links, rechts) = (Math.Min(links, Math.Min(u, v)), Math.Max(rechts, Math.Max(u, v)));
            }
            int i0 = Math.Max(0, (int)Math.Ceiling((links - x0) / Fein - 0.5)), i1 = Math.Min(nx - 1, (int)Math.Floor((rechts - x0) / Fein - 0.5));
            for (var i = i0; i <= i1; i++) bild[j * nx + i] = wert;
        }
    }

    /// <summary>Die längste geschlossene Linie, auf der der Abstand 0 ist, in Rastereinheiten: je Rasterfeld ein Stück, von Feld zu Feld verfolgt.</summary>
    private static List<(double X, double Z)> Grenze(double[] d, int b, int h)
    {
        // Ein Punkt der Linie liegt auf einer Rasterkante: 2 * Feld + 0 (nach rechts) oder + 1 (nach unten)
        var stuecke = new Dictionary<int, List<int>>();
        var reihenfolge = new List<int>();
        void Verbinden(int p, int q)
        {
            foreach (var (u, v) in new[] { (p, q), (q, p) })
            {
                if (!stuecke.TryGetValue(u, out var l)) { stuecke[u] = l = new List<int>(2); reihenfolge.Add(u); }
                l.Add(v);
            }
        }
        bool In(int i, int j) => d[j * b + i] > 0;
        for (var j = 0; j < h - 1; j++)
            for (var i = 0; i < b - 1; i++)
            {
                bool lo = In(i, j), ro = In(i + 1, j), ru = In(i + 1, j + 1), lu = In(i, j + 1);
                int oben = 2 * (j * b + i), links = oben + 1, unten = 2 * ((j + 1) * b + i), rechts = 2 * (j * b + i + 1) + 1;
                var k = new List<int>(4);
                if (lo != ro) k.Add(oben);
                if (ro != ru) k.Add(rechts);
                if (ru != lu) k.Add(unten);
                if (lu != lo) k.Add(links);
                if (k.Count == 2) Verbinden(k[0], k[1]);
                else if (k.Count == 4) // Sattel: die beiden inneren Ecken bleiben getrennt
                {
                    if (lo) { Verbinden(oben, links); Verbinden(rechts, unten); }
                    else { Verbinden(oben, rechts); Verbinden(unten, links); }
                }
            }
        (double X, double Z) Ort(int p)
        {
            var (feld, unten) = (p / 2, p % 2 == 1);
            var (i, j) = (feld % b, feld / b);
            var (von, bis) = (d[feld], d[unten ? feld + b : feld + 1]);
            var t = von / (von - bis);
            return unten ? (i, j + t) : (i + t, j);
        }
        var fertig = new HashSet<int>();
        var beste = new List<(double, double)>();
        foreach (var start in reihenfolge)
        {
            if (fertig.Contains(start)) continue;
            var zug = new List<(double, double)>();
            var hier = start;
            while (fertig.Add(hier))
            {
                zug.Add(Ort(hier));
                var weiter = stuecke[hier].Where(q => !fertig.Contains(q)).ToList();
                if (weiter.Count == 0) break;
                hier = weiter[0];
            }
            if (zug.Count > beste.Count) beste = zug;
        }
        return beste;
    }
}
