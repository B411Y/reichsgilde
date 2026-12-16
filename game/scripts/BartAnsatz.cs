using System.Numerics;
using System.Runtime.InteropServices;

namespace Reichsgilde;

/// <summary>Bindet jede TressFX-Leitsträhne einmal an das nächste Dreieck der geladenen Kopfhaut.
/// Die baryzentrische Interpolation ist linear und lässt sich daher für jede Mimikform vorberechnen.</summary>
public static class BartAnsatz
{
    // Pro Zeile eine Strähne. RGBA = Ruhepunkt + Strähnenlänge, danach je Form ein Versatz.
    public static float[] Binden(byte[] tfx, byte[] haut, int[] index, int punkte)
    {
        if (tfx.Length < 20 || punkte < 3 || punkte > haut.Length / 12 ||
            haut.Length % (12 * punkte) != 0 || index.Length < 3 || index.Length % 3 != 0 ||
            index.Any(i => i < 0 || i >= punkte)) return [];
        int n = BitConverter.ToInt32(tfx, 4), schritte = BitConverter.ToInt32(tfx, 8);
        int start = BitConverter.ToInt32(tfx, 12), breite = haut.Length / (12 * punkte);
        if (n is < 1 or > 16384 || schritte is not (4 or 8 or 16 or 32 or 64) ||
            start < 20 || start > tfx.Length - 16 * n * schritte || breite > 17) return [];

        var netz = MemoryMarshal.Cast<byte, Vector3>(haut);
        var haare = MemoryMarshal.Cast<byte, Vector4>(tfx.AsSpan(start));
        var bild = new Vector4[n * breite];
        var abstand = new float[n];
        Array.Fill(abstand, float.PositiveInfinity);
        // Strähnenlänge und Abstandsvergleich in Metern im Kopfraum.
        static Vector3 Ort(Vector4 v) => new(v.X, v.Y, v.Z);
        for (int g = 0; g < n; ++g)
        {
            var haar = haare.Slice(g * schritte, schritte);
            for (int j = 1; j < schritte; ++j)
                bild[g * breite].W += Vector3.Distance(Ort(haar[j - 1]), Ort(haar[j]));
        }
        // Die Box spart die Projektion auf entfernte Dreiecke (z.B. Hinterkopf).
        for (int i = 0; i < index.Length; i += 3)
        {
            int ia = index[i], ib = index[i + 1], ic = index[i + 2];
            Vector3 a = netz[ia], b = netz[ib], c = netz[ic];
            var unten = Vector3.Min(a, Vector3.Min(b, c));
            var oben = Vector3.Max(a, Vector3.Max(b, c));
            if (Vector3.Cross(b - a, c - a).LengthSquared() < 1e-20f) continue;
            for (int g = 0; g < n; ++g)
            {
                var p = Ort(haare[g * schritte]);
                if (Vector3.DistanceSquared(p, Vector3.Clamp(p, unten, oben)) >= abstand[g]) continue;
                var w = Gewichte(p, a, b, c);
                float d = Vector3.DistanceSquared(p, a * w.X + b * w.Y + c * w.Z);
                if (d >= abstand[g]) continue;
                abstand[g] = d;
                for (int s = 0; s < breite; ++s)
                {
                    var zeile = netz.Slice(s * punkte, punkte);
                    ref var ziel = ref bild[g * breite + s];
                    ziel = new(zeile[ia] * w.X + zeile[ib] * w.Y + zeile[ic] * w.Z, ziel.W);
                }
            }
        }
        return abstand.All(float.IsFinite) ? MemoryMarshal.Cast<Vector4, float>(bild).ToArray() : [];
    }

    // Nächster Punkt im abgeschlossenen Dreieck, einschließlich der drei Kanten und Ecken.
    private static Vector3 Gewichte(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 u = b - a, v = c - a;
        float x = Vector3.Dot(u, p - a), y = Vector3.Dot(v, p - a);
        if (x <= 0 && y <= 0) return Vector3.UnitX;
        float bx = Vector3.Dot(u, p - b), by = Vector3.Dot(v, p - b);
        if (bx >= 0 && by <= bx) return Vector3.UnitY;
        float cx = Vector3.Dot(u, p - c), cy = Vector3.Dot(v, p - c);
        if (cy >= 0 && cx <= cy) return Vector3.UnitZ;
        float z = x * by - bx * y;
        if (z <= 0 && x >= 0 && bx <= 0) return Vector3.Lerp(Vector3.UnitX, Vector3.UnitY, x / (x - bx));
        float r = cx * y - x * cy;
        if (r <= 0 && y >= 0 && cy <= 0) return Vector3.Lerp(Vector3.UnitX, Vector3.UnitZ, y / (y - cy));
        float l = bx * cy - cx * by;
        if (l <= 0 && by >= bx && cx >= cy)
            return Vector3.Lerp(Vector3.UnitY, Vector3.UnitZ, (by - bx) / (by - bx + cx - cy));
        return new Vector3(l, r, z) / (l + r + z);
    }
}
