using System.IO.Compression;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Reichsgilde;

/// <summary>Eine TFX-Ruheform je Frisur. Beim ersten Anlegen für diesen Kopf die Wurzeln
/// im UV-Netz des Zielkopfs suchen und die Längen mit einem glatten Verschiebungsfeld mitnehmen.</summary>
internal static class HaarAnpassung
{
    internal static byte[] Entpacken(byte[] daten)
    {
        using var g = new GZipStream(new MemoryStream(daten), CompressionMode.Decompress);
        using var aus = new MemoryStream();
        g.CopyTo(aus);
        return aus.ToArray();
    }

    private const int Raster = 32;
    private static int Zelle(float x) => Math.Clamp((int)(Raster * x), 0, Raster - 1);
    private static float Kreuz(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

    // 13³ Vektoren in Metern. Außerhalb des Kopfs die letzte Verschiebung beibehalten.
    private static Vector3 Verschiebung(Vector3[] feld, Vector3 p)
    {
        var q = Vector3.Clamp(p * 50 + new Vector3(6, 3, 6), Vector3.Zero, new Vector3(12));
        int x = Math.Min(11, (int)q.X), y = Math.Min(11, (int)q.Y), z = Math.Min(11, (int)q.Z);
        Vector3 Zeile(int a, int b)
        {
            int i = (a * 13 + b) * 13 + z;
            return Vector3.Lerp(feld[i], feld[i + 1], q.Z - z);
        }
        Vector3 Ebene(int a) => Vector3.Lerp(Zeile(a, y), Zeile(a, y + 1), q.Y - y);
        return Vector3.Lerp(Ebene(x), Ebene(x + 1), q.X - x);
    }

    /// <summary>Verändert ausschließlich die entpackte Arbeitskopie. Rückgabe sind zwei RGBA-Texel je Leitsträhne.</summary>
    internal static byte[] Einpassen(byte[] tfx, byte[] kopf)
    {
        if (tfx.Length < 160 || kopf.Length < 20) throw new InvalidDataException("Kopfhaar ohne Dateikopf");
        int n = BitConverter.ToInt32(tfx, 4), schritte = BitConverter.ToInt32(tfx, 8);
        int nv = BitConverter.ToInt32(kopf, 0), nt = BitConverter.ToInt32(kopf, 4);
        if (n is <= 0 or > 8192 || schritte != 32 || nv is <= 0 or > 8192 || nt is <= 0 or > 32768 ||
            kopf.Length != 20 + nv * 20 + nt * 12 + 2197 * 12 ||
            BitConverter.ToSingle(tfx, 0) != 4 || BitConverter.ToInt32(tfx, 12) != 160 ||
            BitConverter.ToInt32(tfx, 16) != 160 + n * 512 || tfx.Length != 160 + n * 520)
            throw new InvalidDataException("Unpassende Skalp- oder TFX-Daten");

        var v = MemoryMarshal.Cast<byte, Vector3>(kopf.AsSpan(20, nv * 12));
        var index = MemoryMarshal.Cast<byte, int>(kopf.AsSpan(20 + nv * 12, nt * 12));
        var uv = MemoryMarshal.Cast<byte, Vector2>(kopf.AsSpan(20 + nv * 12 + nt * 12, nv * 8));
        var feld = MemoryMarshal.Cast<byte, Vector3>(kopf.AsSpan(kopf.Length - 2197 * 12)).ToArray();
        var punkte = MemoryMarshal.Cast<byte, Vector4>(tfx.AsSpan(160, n * 512));
        var wurzeln = MemoryMarshal.Cast<byte, Vector2>(tfx.AsSpan(160 + n * 512));
        var roh = new byte[n * 32];
        var anker = MemoryMarshal.Cast<byte, Vector4>(roh);
        var zellen = new List<int>?[Raster * Raster];
        for (int j = 0; j < index.Length; j += 3)
        {
            int a = index[j], b = index[j + 1], c = index[j + 2];
            if ((uint)a >= nv || (uint)b >= nv || (uint)c >= nv) throw new InvalidDataException("Skalpindex");
            var min = Vector2.Min(uv[a], Vector2.Min(uv[b], uv[c]));
            var max = Vector2.Max(uv[a], Vector2.Max(uv[b], uv[c]));
            for (int x = Zelle(min.X); x <= Zelle(max.X); x++)
                for (int y = Zelle(min.Y); y <= Zelle(max.Y); y++)
                    (zellen[x + y * Raster] ??= new()).Add(j);
        }
        for (int i = 0; i < n; i++)
        {
            var u = wurzeln[i];
            var treffer = zellen[Zelle(u.X) + Raster * Zelle(u.Y)];
            int start = i * schritte;
            var ziel = Vector3.Zero;
            float beste = float.NegativeInfinity;
            if (treffer != null)
                foreach (int j in treffer)
                {
                    int a = index[j], b = index[j + 1], c = index[j + 2];
                    var e = uv[b] - uv[a];
                    var f = uv[c] - uv[a];
                    float det = Kreuz(e, f);
                    if (Math.Abs(det) < 1e-12f) continue;
                    float h = Kreuz(u - uv[a], f) / det, k = Kreuz(e, u - uv[a]) / det;
                    float innen = Math.Min(Math.Min(h, k), 1 - h - k);
                    if (innen <= beste) continue;
                    beste = innen;
                    ziel = v[a] * (1 - h - k) + v[b] * h + v[c] * k;
                    anker[i * 2] = new Vector4(a, b, c, 1);
                    anker[i * 2 + 1] = new Vector4(h, k, 0, 1);
                }
            if (beste < -0.001f || !float.IsFinite(beste)) throw new InvalidDataException($"Wurzel {i} außerhalb der Kopfhaut");
            var rest = Vector3.Zero;
            for (int j = 0; j < schritte; j++)
            {
                ref var p = ref punkte[start + j];
                var ort = new Vector3(p.X, p.Y, p.Z);
                var neu = ort + Verschiebung(feld, ort);
                if (j == 0) rest = ziel - neu;
                float t = Math.Min(1, j / 9f);
                p = new Vector4(neu + rest * (1 - t * t * (3 - 2 * t)), p.W);
            }
        }
        return roh;
    }
}
