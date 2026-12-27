using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;
using System.Buffers.Binary;
using System.IO.Compression;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json;

/// <summary>Verbindliche Nutzerregel vom 05.12.2026: Jeder Bart liegt auf einer gemalten Hautschicht, auch in Ruheform.</summary>
static class BartHautTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Bart: Jede erlaubte Form hat auf jedem Kopf eine Hautschicht", JedeForm);
        yield return ("Bart: Die Hautschicht liegt unter den Haarwurzeln", UnterDenWurzeln);
        yield return ("Bart: Keine Wurzel schwebt über der Haut", OhneLuecke);
        yield return ("Bart: Dichte Wange und freie Lippe in Ruheform", WangeUndLippe);
        yield return ("Bart: Strähnen der Ruheform folgen der verformten Haut", FolgtDerHaut);
    }

    private static string Figuren()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !Directory.Exists(Path.Combine(d.FullName, "game/daten"))) d = d.Parent;
        return Path.Combine(d!.FullName, "game/assets/modelle/figuren");
    }

    private static IEnumerable<(string Kopf, string Bart)> Paare() =>
        from volk in Enum.GetValues<Volk>()
        from geschlecht in Enum.GetValues<Geschlecht>()
        from bart in Bartkatalog.BaerteFuer(volk, geschlecht)
        from nummer in Enumerable.Range(1, 4)
        select ($"{volk.ToString().ToLowerInvariant()}_{(geschlecht == Geschlecht.Frau ? "w" : "m")}{nummer}", bart.Kennung);

    private static void JedeForm()
    {
        var baerte = Path.Combine(Figuren(), "baerte");
        var paare = Paare().ToList();
        Pruefe.Gleich(Bartkatalog.Baerte.Count, paare.Select(p => p.Bart).Distinct().Count());
        foreach (var (kopf, bart) in paare)
        {
            var s = BartHaut.Fuer(kopf, bart);
            Pruefe.Wahr(s != null, $"{bart} auf {kopf} ohne Hautschicht");
            Pruefe.Wahr(File.Exists(Path.Combine(baerte, s!.Bild)) && File.Exists(Path.Combine(baerte, s.Lippen)), $"{bart} auf {kopf}: Textur fehlt");
            Pruefe.Wahr(s.Staerke > .5f && s.Links < s.Rechts && s.Oben < s.Unten, $"{bart} auf {kopf}: nichts zu sehen");
        }
    }

    private static void UnterDenWurzeln()
    {
        var geprueft = new HashSet<(string, string)>();
        foreach (var (kopf, bart) in Paare())
        {
            var quelle = BartHaut.Quelle(kopf, bart);
            if (!geprueft.Add((quelle, bart))) continue;
            var s = BartHaut.Fuer(quelle, bart)!;
            var (n, pixel) = Png(Path.Combine(Figuren(), "baerte", s.Bild));
            float Deckung(Vector2 u) => u.X < s.Links || u.X > s.Rechts || u.Y < s.Oben || u.Y > s.Unten ? 0
                : pixel[3 * (Math.Clamp((int)(u.Y * n), 0, n - 1) * n + Math.Clamp((int)(u.X * n), 0, n - 1))] / 255f;
            var wurzeln = Wurzeln(quelle, bart);
            Pruefe.Wahr(wurzeln.Count > 100, $"{bart}: keine Strähnen");
            var haut = Haut(quelle);
            int gut = 0, zahl = 0;
            for (int i = 0; i < wurzeln.Count; i += Math.Max(1, wurzeln.Count / 300))
            {
                var w = wurzeln[i];
                var ort = haut.MinBy(h => Vector3.DistanceSquared(h.Ort, w)).Uv;
                zahl++;
                if (Deckung(ort) > .15f) gut++; // der Kinnflaum ist mit rund .24 mit Absicht dünn
            }
            Pruefe.Wahr(gut >= zahl * .8f, $"{bart} auf {quelle}: nur {gut} von {zahl} Wurzeln auf gemalter Haut");
        }
        Pruefe.Wahr(geprueft.Count >= Bartkatalog.Baerte.Count, "Bartformen nicht geprüft");
    }

    /// <summary>Nutzer, 27.12.2026: keine Lücke zwischen Haut und Bart. Vier Menschenbärte schwebten 4 bis 6 mm davor.</summary>
    private static void OhneLuecke()
    {
        foreach (var (quelle, bart) in Paare().Select(p => (BartHaut.Quelle(p.Kopf, p.Bart), p.Bart)).Distinct())
        {
            var gruppe = quelle.StartsWith("mensch_") ? "m" : quelle[..^1];
            var b = Haardaten.Lesen(Path.Combine(Figuren(), $"frisuren/{gruppe}/{quelle[0]}_{quelle[^2..]}.bin.gz"));
            int nv = BitConverter.ToInt32(b), nt = BitConverter.ToInt32(b, 4);
            var v = MemoryMarshal.Cast<byte, Vector3>(b.AsSpan(20, nv * 12)).ToArray();
            var t = MemoryMarshal.Cast<byte, int>(b.AsSpan(20 + nv * 12, nt * 12)).ToArray();
            var mitte = new Vector3(0, .03f, .01f);
            float summe = 0;
            var flaechen = new List<(Vector3 A, Vector3 B, Vector3 C, Vector3 N)>();
            for (int i = 0; i < t.Length; i += 3)
            {
                var (p, q, r) = (v[t[i]], v[t[i + 1]], v[t[i + 2]]);
                var n = Vector3.Cross(q - p, r - p);
                if (n.Length() < 1e-12f) continue;
                n = Vector3.Normalize(n);
                summe += Vector3.Dot(n, p - mitte);
                flaechen.Add((p, q, r, n));
            }
            var wurzeln = Wurzeln(quelle, bart);
            var hoch = new List<float>();
            for (int i = 0; i < wurzeln.Count; i += Math.Max(1, wurzeln.Count / 400))
            {
                var (nah, hoehe) = (float.MaxValue, 0f);
                foreach (var (p, q, r, n) in flaechen)
                {
                    var m = (p + q + r) / 3;
                    float d = MathF.Min(Vector3.DistanceSquared(m, wurzeln[i]), MathF.Min(Vector3.DistanceSquared(p, wurzeln[i]), MathF.Min(Vector3.DistanceSquared(q, wurzeln[i]), Vector3.DistanceSquared(r, wurzeln[i]))));
                    if (d < nah) (nah, hoehe) = (d, Vector3.Dot(n * MathF.Sign(summe), wurzeln[i] - p));
                }
                hoch.Add(hoehe);
            }
            hoch.Sort();
            Pruefe.Wahr(hoch[hoch.Count * 9 / 10] < .0008f, $"{bart} auf {quelle}: Wurzeln {hoch[hoch.Count / 2] * 1000:0.0} mm, jede zehnte über {hoch[hoch.Count * 9 / 10] * 1000:0.0} mm über der Haut");
            Pruefe.Wahr(hoch[hoch.Count / 10] > -.0020f, $"{bart} auf {quelle}: jede zehnte Wurzel tiefer als {-hoch[hoch.Count / 10] * 1000:0.0} mm in der Haut");
        }
    }

    private static List<(Vector3 Ort, Vector2 Uv)> Haut(string kopf)
    {
        var gruppe = kopf.StartsWith("mensch_") ? "m" : kopf[..^1];
        var b = Haardaten.Lesen(Path.Combine(Figuren(), $"frisuren/{gruppe}/{kopf[0]}_{kopf[^2..]}.bin.gz"));
        int nv = BitConverter.ToInt32(b), nt = BitConverter.ToInt32(b, 4);
        var v = MemoryMarshal.Cast<byte, Vector3>(b.AsSpan(20, nv * 12));
        var t = MemoryMarshal.Cast<byte, int>(b.AsSpan(20 + nv * 12, nt * 12));
        var uv = MemoryMarshal.Cast<byte, Vector2>(b.AsSpan(20 + (nv + nt) * 12, nv * 8));
        var aus = new List<(Vector3, Vector2)>();
        for (int i = 0; i < t.Length; i += 3)
            for (int j = 0; j <= 4; j++)
                for (int k = 0; k <= 4 - j; k++)
                {
                    float f = j / 4f, g = k / 4f, h = 1 - f - g;
                    aus.Add((v[t[i]] * h + v[t[i + 1]] * f + v[t[i + 2]] * g, uv[t[i]] * h + uv[t[i + 1]] * f + uv[t[i + 2]] * g));
                }
        return aus;
    }

    private static List<Vector3> Wurzeln(string kopf, string bart)
    {
        var aus = Grundwurzeln(kopf, bart);
        var oberkante = Path.Combine(Figuren(), "baerte/vorschau", bart + "_oberkante.gz");
        if (File.Exists(oberkante)) Zusatz(aus, oberkante); // feines Haar auf der Oberlippe
        return aus;
    }

    private static List<Vector3> Grundwurzeln(string kopf, string bart)
    {
        var aus = new List<Vector3>();
        var ordner = Path.Combine(Figuren(), "baerte");
        var vorschau = Path.Combine(ordner, "vorschau", bart + ".gz");
        if (File.Exists(vorschau))
        {
            var b = Haardaten.Lesen(vorschau);
            int teil = 0;
            for (int i = 0; i < b.Length;)
            {
                int n = BitConverter.ToInt32(b, i), schritt = BitConverter.ToInt32(b, i + 4);
                for (int s = 0; s < n; s++) aus.Add(MemoryMarshal.Read<Vector3>(b.AsSpan(i + 8 + s * schritt * 12)));
                i += 8 + n * schritt * 12;
                // Danach folgen bei Bartzopf und Gabelbart die Zöpfe selbst. Sie hängen frei vor der Brust und haben keine Wurzeln.
                if (++teil == 6 && bart is ("bartzopf" or "gabelbart")) break;
            }
            return aus;
        }
        using var daten = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(Figuren(), "../../../daten/haar_baerte.json")));
        if (!daten.RootElement.GetProperty("koepfe").TryGetProperty(kopf, out var k) || !k.GetProperty("baerte").TryGetProperty(bart, out var rezept)) return aus;
        foreach (var teil in new[] { "haupt", "kinn", "schnauzer", "wange", "kotelette", "uebergang" })
        {
            var pfad = Path.Combine(ordner, $"z_{kopf[^2..]}", rezept.GetProperty("dateimuster").GetString()!.Replace("{teil}", teil) + ".gz");
            if (!File.Exists(pfad)) continue;
            var b = Haardaten.Lesen(pfad);
            int n = BitConverter.ToInt32(b, 4), schritt = BitConverter.ToInt32(b, 8);
            for (int s = 0; s < n; s++) aus.Add(MemoryMarshal.Read<Vector3>(b.AsSpan(160 + s * schritt * 16)));
        }
        if (bart == "kurzbart9") Zusatz(aus, Path.Combine(ordner, "vorschau", "kurzbart9_kiefer.gz")); // Strähnen an der Kieferkante, nur in Ruheform
        return aus;
    }

    private static void Zusatz(List<Vector3> aus, string pfad)
    {
        var b = Haardaten.Lesen(pfad);
        int n = BitConverter.ToInt32(b), schritt = BitConverter.ToInt32(b, 4);
        for (int s = 0; s < n; s++) aus.Add(MemoryMarshal.Read<Vector3>(b.AsSpan(8 + s * schritt * 12)));
    }

    private static void FolgtDerHaut()
    {
        // Ein Raster als Haut am Kinn. Die Form hebt es schräg an, die zweite rührt sich kaum.
        const int N = 21;
        Vector3 Ort(float x, float y) => new(x * .08f, y * .06f - .07f, .09f + .02f * (1 - x * x));
        Vector3 Weg(float x, float y) => new(.01f * y, .004f + .008f * x, .003f);
        var punkte = new List<Vector3>();
        var weg = new List<Vector3>();
        var dreiecke = new List<int>();
        for (int i = 0; i < N; i++)
            for (int j = 0; j < N; j++)
            {
                float x = i / 10f - 1, y = j / 20f;
                punkte.Add(Ort(x, y)); weg.Add(Weg(x, y));
                if (i == N - 1 || j == N - 1) continue;
                int a = i * N + j;
                dreiecke.AddRange([a, a + N, a + 1, a + 1, a + N, a + N + 1]);
            }
        var haut = new BartMimik.Haut(punkte.ToArray(), dreiecke.ToArray(),
            [("Laecheln", weg.ToArray()), ("Still", weg.Select(w => w * .001f).ToArray())]);
        var zufall = new Random(3);
        var lage = Enumerable.Range(0, 200).Select(_ => (X: zufall.NextSingle() * 1.8f - .9f, Y: zufall.NextSingle())).ToArray();
        var lang = new Vector3(0, -.03f, .05f);
        var straehnen = lage.Select((l, i) => (Ort(l.X, l.Y), Ort(l.X, l.Y) + (i % 2 == 0 ? lang : lang * .2f))).ToArray();
        var bart = new BartMimik(haut, straehnen);
        Pruefe.Gleich("Laecheln", string.Join(",", bart.Formen));
        bart.Rechnen([.8f]);
        for (int i = 0; i < lage.Length; i++)
        {
            var soll = Weg(lage[i].X, lage[i].Y) * .8f;
            float ab = Vector4.Distance(bart.Wege[2 * i], new Vector4(soll, 0));
            Pruefe.Wahr(ab < .0003f, $"Wurzel {i} weicht {ab * 1000:0.00} mm von der Haut ab");
            // Lange, freie Spitzen gehen mit dem Kinn, kurze Haare bleiben starr.
            Pruefe.Wahr(Vector4.Distance(bart.Wege[2 * i + 1], bart.Wege[i % 2 == 0 ? 2 * bart.Kinnpaar : 2 * i]) < 1e-6f, $"Spitze {i} folgt falsch");
        }
        bart.Rechnen([0]);
        Pruefe.Wahr(bart.Wege.All(w => w == Vector4.Zero) && bart.Kinnweg == Vector3.Zero, "Bart kehrt nicht in die Ruhe zurück");
    }

    private static void WangeUndLippe()
    {
        foreach (var bart in new[] { "bartzopf", "gabelbart" })
        {
            var b = Haardaten.Lesen(Path.Combine(Figuren(), "baerte/vorschau", bart + ".gz"));
            int teil = 0, vorher = 0, nachher = 0, lippe = 0;
            for (int i = 0; i < b.Length && teil < 6; teil++)
            {
                int n = BitConverter.ToInt32(b, i), schritt = BitConverter.ToInt32(b, i + 4);
                var v = MemoryMarshal.Cast<byte, Vector3>(b.AsSpan(i + 8, n * schritt * 12)).ToArray();
                i += 8 + n * schritt * 12;
                bool oberlippe = Enumerable.Range(0, n).All(s => Math.Abs(v[s * schritt].X) <= .025f && v[s * schritt].Y >= -.028f);
                var wurzeln = Enumerable.Range(0, n).Select(s => v[s * schritt]).ToList();
                BartDichte.LippeFrei(v, schritt);
                for (int s = 0; s < n; s++) Pruefe.Wahr(v[s * schritt] == wurzeln[s], $"{bart}: Wurzel verschoben");
                if (oberlippe)
                    for (int s = 0; s < n; s++)
                        if (Math.Abs(wurzeln[s].X) <= .017f)
                        {
                            lippe++;
                            Pruefe.Wahr(v[s * schritt + schritt - 1].Y >= wurzeln.Min(w => w.Y) - .001f, $"{bart}: Haar hängt über die Lippe");
                        }
                var dicht = BartDichte.Verdichten(v, schritt, 6);
                Pruefe.Wahr(dicht.AsSpan(0, v.Length).SequenceEqual(v), $"{bart}: alte Strähnen verändert");
                Pruefe.Wahr(dicht.AsSpan().SequenceEqual(BartDichte.Verdichten(v, schritt, 6)), $"{bart}: nicht jedes Mal gleich");
                Pruefe.Wahr(dicht.Length / schritt <= 8192, $"{bart}: {dicht.Length / schritt} Strähnen sprengen das Teil");
                vorher += v.Length / schritt; nachher += dicht.Length / schritt;
            }
            Pruefe.Wahr(lippe > 100, $"{bart}: Oberlippe nicht gefunden");
            Pruefe.Wahr(nachher > vorher + 600, $"{bart}: nur {nachher - vorher} neue Strähnen an der Wange");
        }
    }

    /// <summary>RGB8 mit allen Zeilenfiltern.</summary>
    private static (int Breite, byte[] Pixel) Png(string pfad)
    {
        var png = File.ReadAllBytes(pfad);
        int Zahl(int i) => BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(i));
        int n = Zahl(16), breit = n * 3;
        Pruefe.Wahr(Zahl(20) == n && png[24] == 8 && png[25] == 2 && png[28] == 0, pfad);
        using var idat = new MemoryStream();
        for (int i = 8; i < png.Length; i += Zahl(i) + 12)
            if (png.AsSpan(i + 4, 4).SequenceEqual("IDAT"u8)) idat.Write(png, i + 8, Zahl(i));
        idat.Position = 0;
        using var zlib = new ZLibStream(idat, CompressionMode.Decompress);
        var p = new byte[n * breit];
        for (int y = 0; y < n; y++)
        {
            int filter = zlib.ReadByte(), z = y * breit;
            zlib.ReadExactly(p.AsSpan(z, breit));
            for (int x = 0; x < breit; x++)
            {
                int a = x >= 3 ? p[z + x - 3] : 0, b = y > 0 ? p[z + x - breit] : 0, c = x >= 3 && y > 0 ? p[z + x - breit - 3] : 0;
                int q = a + b - c, da = Math.Abs(q - a), db = Math.Abs(q - b), dc = Math.Abs(q - c);
                p[z + x] += (byte)(filter switch { 0 => 0, 1 => a, 2 => b, 3 => (a + b) / 2, 4 => da <= db && da <= dc ? a : db <= dc ? b : c, _ => throw new InvalidDataException(pfad) });
            }
        }
        return (n, p);
    }
}
