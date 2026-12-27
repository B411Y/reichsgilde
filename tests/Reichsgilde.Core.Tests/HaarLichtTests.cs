using Reichsgilde;
using System.Buffers.Binary;
using System.IO.Compression;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json;

/// <summary>Weicher Eigenschatten des Haars, gemalter Haaransatz und Verlauf der Strähnen (Nutzer, 26.12.2026).</summary>
static class HaarLichtTests
{
    static string Frisuren()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
            if (Directory.Exists(Path.Combine(d.FullName, "game/daten"))) return Path.Combine(d.FullName, "game/assets/modelle/figuren/frisuren");
        throw new DirectoryNotFoundException("Frisuren");
    }

    static Vector4[] Straehnen(string form)
    {
        var t = HaarAnpassung.Entpacken(File.ReadAllBytes(Path.Combine(Frisuren(), form + ".tfx.gz")));
        return MemoryMarshal.Cast<byte, Vector4>(t.AsSpan(160, BitConverter.ToInt32(t, 4) * 512)).ToArray();
    }

    static byte[] Bild(string form)
    {
        var png = File.ReadAllBytes(Path.Combine(Frisuren(), form + ".png"));
        using var idat = new MemoryStream();
        for (int i = 8, n; i < png.Length; i += n + 12)
        {
            n = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(i));
            if (png.AsSpan(i + 4, 4).SequenceEqual("IDAT"u8)) idat.Write(png, i + 8, n);
        }
        idat.Position = 0;
        using var daten = new ZLibStream(idat, CompressionMode.Decompress);
        var pixel = new byte[384 * 384 * 3];
        for (int y = 0; y < 384; y++) { daten.ReadByte(); daten.ReadExactly(pixel.AsSpan(y * 1152, 1152)); }
        return pixel;
    }

    /// <summary>Punkte der Kopfhaut mit den drei Werten der Ansatztextur.</summary>
    static IEnumerable<(Vector3 Ort, float Rot, float Blau)> Haut(string form, string skalp)
    {
        var netz = HaarAnpassung.Entpacken(File.ReadAllBytes(Path.Combine(Frisuren(), skalp + ".gz")));
        int nv = BitConverter.ToInt32(netz), nt = BitConverter.ToInt32(netz, 4);
        var bild = Bild(form);
        for (int i = 0; i < nv; i++)
        {
            float W(int ab) => BitConverter.ToSingle(netz, ab);
            var uv = new Vector2(W(20 + 12 * (nv + nt) + 8 * i), W(24 + 12 * (nv + nt) + 8 * i));
            int nr = 3 * (Math.Clamp((int)(uv.Y * 384), 0, 383) * 384 + Math.Clamp((int)(uv.X * 384), 0, 383));
            yield return (new(W(20 + 12 * i), W(24 + 12 * i), W(28 + 12 * i)), bild[nr] / 255f, bild[nr + 2] / 255f);
        }
    }

    static string[] AlleFormen() => Directory.GetFiles(Frisuren(), "*.png", SearchOption.AllDirectories)
        .Select(p => Path.GetRelativePath(Frisuren(), p)[..^4]).Order(StringComparer.Ordinal).ToArray();

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Haarlicht: außen hell, zwischen den Strähnen und auf der abgewandten Seite dunkel", () =>
        {
            var p = Straehnen("m/m01");
            HaarKapsel[] kopf = [new(new(0, .017f, .008f), new(0, .067f, .008f), .0607f)];
            var licht = new HaarLicht(p, kopf);
            float An(Vector3 ort, Vector3 l) { var w = licht.Durchlass(ort); return w.W + w.X * l.X + w.Y * l.Y + w.Z * l.Z; }
            var rechts = p.Where((v, i) => i % 32 == 16 && v.X > .075f).Select(v => new Vector3(v.X, v.Y, v.Z)).ToArray();
            Pruefe.Wahr(rechts.Length > 20, "Haar an der rechten Seite");
            float zu = rechts.Average(o => An(o, Vector3.UnitX)), ab = rechts.Average(o => An(o, -Vector3.UnitX));
            Pruefe.Wahr(zu > .5f && ab < .25f, $"zum Licht {zu:0.00}, abgewandt {ab:0.00}");
            float wurzel = p.Where((_, i) => i % 32 == 0).Average(v => licht.Durchlass(new(v.X, v.Y, v.Z)).W);
            float spitze = p.Where((_, i) => i % 32 == 28).Average(v => licht.Durchlass(new(v.X, v.Y, v.Z)).W);
            Pruefe.Wahr(wurzel < spitze, $"Tiefe an der Wurzel {wurzel:0.00}, Spitze {spitze:0.00}");
        }),
        ("Haarlicht: alle 79 Frisuren bleiben in den Grenzen des Netzes, der Büschelton liegt zwischen 0 und 1", () =>
        {
            var formen = AlleFormen();
            Pruefe.Gleich(79, formen.Length);
            foreach (var form in formen)
            {
                var p = Straehnen(form);
                var licht = new HaarLicht(p, []);
                for (int i = 0; i < p.Length; i += 32 * 7 + 5)
                {
                    var ort = new Vector3(p[i].X, p[i].Y, p[i].Z);
                    var w = licht.Durchlass(ort);
                    float ton = HaarLicht.Gruppe(ort);
                    if (!(w.W is >= 0 and <= 1 && Math.Abs(w.X) <= 1 && Math.Abs(w.Y) <= 1 && Math.Abs(w.Z) <= 1 && ton is >= 0 and <= 1))
                        throw new Exception($"{form} Punkt {i}: {w} {ton}");
                }
            }
        }),
        ("Haaransatz: Tonsur und Halbglatze bleiben oben frei", () =>
        {
            foreach (var form in new[] { "m/m08", "m/m10" })
            {
                var oben = Haut(form, "m/m_m1.bin").Where(h => h.Ort.Y > .125f && h.Ort.Z is > -.03f and < .05f && Math.Abs(h.Ort.X) < .02f).ToArray();
                Pruefe.Wahr(oben.Length > 3 && oben.All(h => h.Rot < .1f), $"{form}: {oben.Length} Punkte, höchstens {oben.Max(h => h.Rot):0.00}");
            }
        }),
        ("Haaransatz: läuft bei jeder Frisur weich aus, das Gesicht bleibt frei und ohne Schatten", () =>
        {
            foreach (var form in AlleFormen())
            {
                var bild = Bild(form);
                int voll = 0, halb = 0;
                for (int i = 0; i < bild.Length; i += 3) { if (bild[i] > 230) voll++; else if (bild[i] > 25) halb++; }
                Pruefe.Wahr(halb > voll / 25, $"{form}: {halb} Übergang zu {voll} voll");
            }
            foreach (var (form, skalp) in new[] { ("m/m01", "m/m_m1.bin"), ("f/f03", "f/m_w1.bin"), ("m/m04", "m/m_m1.bin") })
            {
                var haut = Haut(form, skalp).ToArray();
                var gesicht = haut.Where(h => h.Ort.Z > .085f && h.Ort.Y < .02f).ToArray();
                Pruefe.Wahr(gesicht.Length > 50 && gesicht.All(h => h.Rot < .02f && h.Blau < .35f), $"{form}: Gesicht {gesicht.Max(h => h.Rot):0.00} {gesicht.Max(h => h.Blau):0.00}");
            }
        }),
        ("Langes offenes Haar: keine einzelnen Strähnen mehr vor dem Hals", () =>
        {
            foreach (var form in new[] { "m/m04", "f/f03", "f/f10", "elb_w/ew01", "elb_m/em09" })
            {
                var p = Straehnen(form);
                int vorn = 0;
                for (int i = 31; i < p.Length; i += 32) if (p[i].Y < -.06f && p[i].Z > .01f) vorn++;
                Pruefe.Gleich(0, vorn);
            }
        }),
    };
}
