using System.Buffers.Binary;
using System.IO.Compression;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;

/// <summary>
/// Misst, ob ein Relief richtig herum im Spiel ankommt, ohne Godot, Python und Bildbibliothek (dasselbe wie <c>tools/modelle/relief/glb_relief.py</c>).
/// Regel: Die Bitangente cross(N, T) · w zeigt im Bild nach oben (gegen wachsendes V, auch bei gespiegelter UV), Grün in der Normalkarte bedeutet „nach oben“.
/// </summary>
static class Reliefrichtung
{
    /// <summary>Anteil der Fläche mit Bitangente nach unten, ab dem ein Netz falsch ist. Elben- und Orkköpfe haben bis 0,033 an Säumen, nicht zu sehen.</summary>
    public const double FalschAb = 0.05;

    /// <summary>Wirbelprobe darunter: Grün zeigt nach unten (DirectX).</summary>
    public const double GruenAb = -0.15;

    public static bool HatNormalkarte(JsonElement glb) => FigurenGlb.Liste(glb, "materials").Any(m => m.TryGetProperty("normalTexture", out _));

    /// <summary>Schlechtester Anteil falscher Fläche über alle Netze mit Normalkarte und eigenen Tangenten. Ohne Tangenten rechnet Godot sie selbst, und zwar richtig.</summary>
    public static double Tangenten(FigurenGlb g)
    {
        var schlimm = 0.0;
        foreach (var q in FigurenGlb.Liste(g.Json, "meshes").SelectMany(m => m.GetProperty("primitives").EnumerateArray()))
        {
            if (!q.TryGetProperty("material", out var m) || !g.Json.GetProperty("materials")[m.GetInt32()].TryGetProperty("normalTexture", out var karte)) continue;
            var a = q.GetProperty("attributes");
            if (FigurenGlb.Zahl(q, "mode", 4) != 4 || !a.TryGetProperty("TANGENT", out var t) || !a.TryGetProperty("TEXCOORD_" + FigurenGlb.Zahl(karte, "texCoord"), out var u)) continue;
            var ort = Lesen<Vector3>(g, a.GetProperty("POSITION").GetInt32());
            var ecken = q.TryGetProperty("indices", out var i) ? Ecken(g, i.GetInt32()) : Enumerable.Range(0, ort.Length).ToArray();
            schlimm = Math.Max(schlimm, BitangenteFalsch(ort, Lesen<Vector3>(g, a.GetProperty("NORMAL").GetInt32()), Lesen<Vector4>(g, t.GetInt32()), Uv(g, u.GetInt32()), ecken));
        }
        return schlimm;
    }

    /// <summary>Anteil der Fläche (0 bis 1), auf dem cross(N, T) · w im Bild nach unten zeigt.</summary>
    public static double BitangenteFalsch(Vector3[] ort, Vector3[] normale, Vector4[] tangente, Vector2[] uv, int[] ecken)
    {
        double falsch = 0, alles = 0;
        for (var i = 0; i + 2 < ecken.Length; i += 3)
        {
            var (a, b, c) = (ecken[i], ecken[i + 1], ecken[i + 2]);
            Vector3 e1 = ort[b] - ort[a], e2 = ort[c] - ort[a];
            Vector2 d1 = uv[b] - uv[a], d2 = uv[c] - uv[a];
            var det = (double)d1.X * d2.Y - (double)d1.Y * d2.X;
            var groesse = Vector3.Cross(e1, e2).Length() / 2;
            if (Math.Abs(det) <= 1e-12 || groesse <= 1e-12) continue;
            var abwaerts = (e2 * d1.X - e1 * d2.X) * Math.Sign(det);   // Richtung wachsendes V
            alles += groesse;
            foreach (var k in new[] { a, b, c })
            {
                var t = tangente[k];
                if (Vector3.Dot(Vector3.Cross(normale[k], new(t.X, t.Y, t.Z)) * t.W, abwaerts) > 0) falsch += groesse / 3;
            }
        }
        return alles > 0 ? falsch / alles : 0;
    }

    /// <summary>Alle Normalkarten einer GLB: Name, Bilddatei und ob Godot den Grünkanal beim Import umkehrt (Schalter nur an eigenständigen Bilddateien).</summary>
    public static IEnumerable<(string Name, byte[] Daten, bool Umgekehrt)> Karten(FigurenGlb g, string pfad)
    {
        var nummern = FigurenGlb.Liste(g.Json, "materials").Where(m => m.TryGetProperty("normalTexture", out _))
            .Select(m => Quelle(g.Json.GetProperty("textures")[m.GetProperty("normalTexture").GetProperty("index").GetInt32()])).Distinct().Order();
        foreach (var nr in nummern)
        {
            var bild = g.Json.GetProperty("images")[nr];
            var name = bild.TryGetProperty("name", out var n) ? n.GetString()! : nr.ToString();
            var stamm = pfad[..^".glb".Length];
            if (bild.TryGetProperty("uri", out var uri))
            {
                var datei = Path.Combine(Path.GetDirectoryName(pfad)!, uri.GetString()!);
                yield return (name, File.ReadAllBytes(datei), Umkehr(datei));
            }
            // Von Godot selbst ausgelagerte Bilder (<modell>_<bild>.png) tragen den Schalter ebenfalls
            else yield return (name, g.Bild(nr).ToArray(), new[] { "png", "jpg", "webp" }.Any(e => Umkehr($"{stamm}_{name}.{e}")));
        }
    }

    static int Quelle(JsonElement textur)
    {
        if (textur.TryGetProperty("extensions", out var alle))
            foreach (var e in alle.EnumerateObject())
                if (e.Value.TryGetProperty("source", out var q)) return q.GetInt32();
        return textur.GetProperty("source").GetInt32();
    }

    static bool Umkehr(string bilddatei) => File.Exists(bilddatei + ".import")
        && Regex.IsMatch(File.ReadAllText(bilddatei + ".import"), @"^process/normal_map_invert_y=true\s*$", RegexOptions.Multiline);

    public static bool IstPng(byte[] b) => b is [0x89, (byte)'P', (byte)'N', (byte)'G', ..];

    /// <summary>
    /// Wirbelprobe: Ein echtes Relief ist wirbelfrei, d(nx)/d(oben) gleicht d(ny)/d(rechts). Mittel der Korrelation in 1, 2 und 4 Pixel großen Blöcken: über 0 = Grün
    /// nach oben (richtig), deutlich unter 0 = Grün nach unten. Um 0 ist die Karte zu flach oder zu zerstückelt für ein Urteil.
    /// </summary>
    public static double Gruenwert(byte[] png)
    {
        var (breite, hoehe, x, y) = Neigung(png);
        var summe = 0.0;
        foreach (var s in new[] { 1, 2, 4 })
        {
            var (b, h) = (breite / s, hoehe / s);
            var (bx, by) = s == 1 ? (x, y) : (Bloecke(x, breite, b, h, s), Bloecke(y, breite, b, h, s));
            double ab = 0, aa = 0, bb = 0;
            for (var v = 1; v < h - 1; v++)
                for (int u = 1, i = v * b + 1; u < b - 1; u++, i++)
                {
                    double p = bx[i - b] - bx[i + b], q = by[i + 1] - by[i - 1];
                    if (Math.Min(Math.Abs(p), Math.Abs(q)) >= 0.8) continue;
                    ab += p * q;
                    aa += p * p;
                    bb += q * q;
                }
            summe += ab / Math.Max(Math.Sqrt(aa * bb), 1e-9);
        }
        return summe / 3;
    }

    static float[] Bloecke(float[] q, int breite, int b, int h, int s)
    {
        var ziel = new float[b * h];
        for (var y = 0; y < h * s; y++)
            for (var x = 0; x < b * s; x++) ziel[y / s * b + x / s] += q[y * breite + x];
        for (var i = 0; i < ziel.Length; i++) ziel[i] /= s * s;
        return ziel;
    }

    /// <summary>Neigung nx/nz und ny/nz je Pixel aus einem PNG (8 Bit RGB oder RGBA, ohne Verschachtelung).</summary>
    static (int Breite, int Hoehe, float[] X, float[] Y) Neigung(byte[] b)
    {
        int Zahl(int i) => BinaryPrimitives.ReadInt32BigEndian(b.AsSpan(i));
        var (breite, hoehe, je) = (Zahl(16), Zahl(20), b[25] switch { 2 => 3, 6 => 4, _ => 0 });
        if (b[24] != 8 || je == 0 || b[28] != 0) throw new InvalidDataException($"PNG mit Tiefe {b[24]}, Farbtyp {b[25]}, Verschachtelung {b[28]}");
        using var gepackt = new MemoryStream();
        for (var i = 8; i < b.Length; i += 12 + Zahl(i))
            if (b.AsSpan(i + 4, 4).SequenceEqual("IDAT"u8)) gepackt.Write(b, i + 8, Zahl(i));
        gepackt.Position = 0;
        using var strom = new BufferedStream(new ZLibStream(gepackt, CompressionMode.Decompress), 1 << 16);
        var (vor, zeile, nx, ny) = (new byte[breite * je], new byte[breite * je], new float[breite * hoehe], new float[breite * hoehe]);
        for (var y = 0; y < hoehe; y++)
        {
            var filter = strom.ReadByte();
            strom.ReadExactly(zeile);
            switch (filter)
            {
                case 0: break;
                case 1: for (var x = je; x < zeile.Length; x++) zeile[x] += zeile[x - je]; break;
                case 2: for (var x = 0; x < zeile.Length; x++) zeile[x] += vor[x]; break;
                case 3: for (var x = 0; x < zeile.Length; x++) zeile[x] += (byte)(((x < je ? 0 : zeile[x - je]) + vor[x]) / 2); break;
                case 4: for (var x = 0; x < zeile.Length; x++) zeile[x] += x < je ? vor[x] : Paeth(zeile[x - je], vor[x], vor[x - je]); break;
                default: throw new InvalidDataException("PNG-Filter " + filter);
            }
            for (int x = 0, i = y * breite; x < breite; x++, i++)
            {
                float r = zeile[x * je] / 127.5f - 1, g = zeile[x * je + 1] / 127.5f - 1;
                var z = MathF.Sqrt(Math.Clamp(1 - r * r - g * g, 0.04f, 1));
                (nx[i], ny[i]) = (r / z, g / z);
            }
            (vor, zeile) = (zeile, vor);
        }
        return (breite, hoehe, nx, ny);

        static byte Paeth(int a, int b, int c)
        {
            int pa = Math.Abs(b - c), pb = Math.Abs(a - c), pc = Math.Abs(a + b - 2 * c);
            return (byte)(pa <= pb && pa <= pc ? a : pb <= pc ? b : c);
        }
    }

    public static string Summe(byte[] daten) => Convert.ToHexString(SHA256.HashData(daten)).ToLowerInvariant();

    /// <summary>Ein Zugriff als Vektoren aus Gleitkommazahlen; andere Zahlenarten kommen für Ort, Normale und Tangente nicht vor.</summary>
    static T[] Lesen<T>(FigurenGlb g, int zugriff) where T : struct
    {
        var art = g.Json.GetProperty("accessors")[zugriff];
        if (art.GetProperty("componentType").GetInt32() != 5126 || art.TryGetProperty("sparse", out _)) throw new InvalidDataException($"Zugriff {zugriff}: nur volle Gleitkommazahlen");
        return MemoryMarshal.Cast<byte, T>(g.Werte(zugriff)).ToArray();
    }

    static int[] Ecken(FigurenGlb g, int zugriff)
    {
        var b = g.Werte(zugriff);
        return g.Json.GetProperty("accessors")[zugriff].GetProperty("componentType").GetInt32() switch
        {
            5121 => b.Select(x => (int)x).ToArray(),
            5123 => MemoryMarshal.Cast<byte, ushort>(b).ToArray().Select(x => (int)x).ToArray(),
            _ => MemoryMarshal.Cast<byte, int>(b).ToArray(),
        };
    }

    /// <summary>UV als Gleitkommazahl oder normierte 16 Bit.</summary>
    static Vector2[] Uv(FigurenGlb g, int zugriff)
    {
        if (g.Json.GetProperty("accessors")[zugriff].GetProperty("componentType").GetInt32() != 5123) return Lesen<Vector2>(g, zugriff);
        var w = MemoryMarshal.Cast<byte, ushort>(g.Werte(zugriff)).ToArray();
        return Enumerable.Range(0, w.Length / 2).Select(i => new Vector2(w[2 * i], w[2 * i + 1]) / 65535f).ToArray();
    }
}
