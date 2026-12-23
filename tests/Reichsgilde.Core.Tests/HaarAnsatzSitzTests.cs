using System.Numerics;
using System.Runtime.InteropServices;
using Reichsgilde;

/// <summary>Der gemalte Haaransatz liegt auf allen Stadtköpfen über der Haut (Ratsherr mit Barett, 23.12.2026: hinten rechts verschwand er).</summary>
static class HaarAnsatzSitzTests
{
    private static readonly (string Koerper, string Ordner)[] Koepfe =
        [("m_m1", "m"), ("m_w1", "f"), ("z_m1", "zwerg_m"), ("z_w1", "zwerg_w"), ("e_m1", "elb_m"), ("e_w1", "elb_w"), ("h_m1", "halbling_m"), ("h_w1", "halbling_w")];

    public static IEnumerable<(string, Action)> Alle() => Koepfe.Select(k => ($"Haaransatz {k.Koerper}: überall über der Haut und dicht daran", (Action)(() =>
    {
        var sitz = HaarAnsatzSitz.Fuer(k.Koerper)!.Value;
        var punkte = Skalp(k.Ordner, k.Koerper).Where(Behaart).Select(p => sitz.Punkt(p + Vector3.Normalize(p - HaarAnsatzSitz.Kopfmitte) * HaarAnsatzSitz.Hub)).ToArray();
        Pruefe.Wahr(punkte.Length > 100, $"{k.Koerper}: nur {punkte.Length} Punkte geprüft");
        float unten = punkte.Min(p => p.Y) - .03f;
        var (lagen, index, _) = KleiderKragenplanTests.Lesen(k.Koerper);
        var haut = lagen.Zip(index).SelectMany(t => t.Second.Chunk(3).Select(d => (A: t.First[d[0]], B: t.First[d[1]], C: t.First[d[2]]))).Where(d => d.A.Y > unten).ToArray();
        var hoehen = punkte.Select(p => Hoehe(p, haut) * 1000).ToArray();
        Pruefe.Wahr(hoehen.Min() > .3f, $"{k.Koerper}: tiefster Punkt {hoehen.Min():0.00} mm (unter 0 liegt er unter der Haut)");
        Pruefe.Wahr(hoehen.Max() < 4, $"{k.Koerper}: höchster Punkt {hoehen.Max():0.00} mm, die Schicht schwebt");
    })));

    // Scheitel und Hinterkopf, ohne Ohren, Gesicht und Hals
    private static bool Behaart(Vector3 p) => p.Y > .07f || p.Z < -.02f && p.Y > -.01f && Math.Abs(p.X) < .065f;

    private static IEnumerable<Vector3> Skalp(string ordner, string koerper)
    {
        var datei = Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "..", "assets", "modelle", "figuren", "frisuren", ordner, koerper + ".bin.gz");
        var roh = HaarAnpassung.Entpacken(File.ReadAllBytes(datei));
        return MemoryMarshal.Cast<byte, Vector3>(roh.AsSpan(20, 12 * BitConverter.ToInt32(roh))).ToArray();
    }

    // Abstand zur nächsten Hautstelle, unter der Haut negativ
    private static float Hoehe(Vector3 p, (Vector3 A, Vector3 B, Vector3 C)[] haut)
    {
        var (nah, seite) = (float.MaxValue, 0f);
        foreach (var (a, b, c) in haut)
        {
            var q = Naechster(p, a, b, c);
            float d = Vector3.DistanceSquared(p, q);
            if (d >= nah) continue;
            (nah, seite) = (d, Vector3.Dot(p - q, Vector3.Cross(b - a, c - a)));
        }
        return MathF.CopySign(MathF.Sqrt(nah), seite);
    }

    // Nächster Punkt eines Dreiecks (Ericson, Real-Time Collision Detection)
    private static Vector3 Naechster(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 ab = b - a, ac = c - a, ap = p - a, bp = p - b, cp = p - c;
        float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap), d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp), d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
        if (d1 <= 0 && d2 <= 0) return a;
        if (d3 >= 0 && d4 <= d3) return b;
        if (d6 >= 0 && d5 <= d6) return c;
        float vc = d1 * d4 - d3 * d2, vb = d5 * d2 - d1 * d6, va = d3 * d6 - d5 * d4;
        if (vc <= 0 && d1 >= 0 && d3 <= 0) return a + ab * (d1 / (d1 - d3));
        if (vb <= 0 && d2 >= 0 && d6 <= 0) return a + ac * (d2 / (d2 - d6));
        if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0) return b + (c - b) * ((d4 - d3) / (d4 - d3 + d5 - d6));
        return a + (ab * vb + ac * vc) / (va + vb + vc);
    }
}
