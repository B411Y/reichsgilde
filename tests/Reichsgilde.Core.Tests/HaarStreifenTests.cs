using Reichsgilde;
using System.Numerics;
using System.Runtime.InteropServices;
using static Reichsgilde.HaarStreifen;

static class HaarStreifenTests
{
    static string Figuren()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
            if (File.Exists(Path.Combine(d.FullName, "game/daten/haar_physik.json")))
                return Path.Combine(d.FullName, "game/assets/modelle/figuren");
        throw new FileNotFoundException();
    }

    static byte[] Roh(string name) => HaarAnpassung.Entpacken(File.ReadAllBytes(Path.Combine(Figuren(), name + ".gz")));

    static void Stufen()
    {
        for (int i = 1; i <= 10; i++)
        foreach (var gruppe in new[] { "f", "m" })
        {
            string id = $"{gruppe}{i:00}";
            var t = Roh($"frisuren/{gruppe}/{id}.tfx");
            int n = BitConverter.ToInt32(t, 4);
            var p = MemoryMarshal.Cast<byte, Vector4>(t.AsSpan(160, n * 512));
            int alt = 62 * 7 * ((n / 64 + 1) * 64);
            foreach (var stufe in Enum.GetValues<Stufe>())
            {
                var plan = Auswahl(id, stufe);
                var m = Bauen(p, plan, id is "f01" or "f02" ? 1664 : n, id == "f01");
                int zahl = (n + plan.Schritt - 1) / plan.Schritt;
                Pruefe.Gleich(zahl * plan.Punkte * 2, m.Ort.Length);
                Pruefe.Gleich(zahl * (plan.Punkte - 1) * 6, m.Index.Length);
                Pruefe.Wahr(m.Index.Length / 3 < alt && m.Index.Min() == 0 && m.Index.Max() == m.Ort.Length - 1, id);
                alt = m.Index.Length / 3;
                for (int j = 0; j < m.Ort.Length; j += 2)
                {
                    int g = j / (2 * plan.Punkte) * plan.Schritt;
                    int k = (int)m.Kennung[j + 1].Y - 1;
                    int teil = j / 2 % plan.Punkte;
                    if (Math.Abs(m.Kennung[j].X) != g + 1 || k < 0 || k > 31 ||
                        (teil == 0 ? k != 0 : k + 1 <= m.Kennung[j - 1].Y) ||
                        (teil == plan.Punkte - 1 && k != 31) || !float.IsFinite(m.Tangente[j].LengthSquared()) ||
                        new Vector4(m.Ort[j], p[32 * g + k].W) != p[32 * g + k])
                        throw new Exception($"{id} {stufe} Index {j}");
                }
            }
        }
    }

    static void Haarnetz()
    {
        for (int kopf = 1; kopf <= 4; kopf++)
        {
            var t = Roh("frisuren/f/f08.tfx");
            HaarAnpassung.Einpassen(t, Roh($"frisuren/f/m_w{kopf}.bin"));
            var m = Haube(MemoryMarshal.Cast<byte, Vector4>(t.AsSpan(160, BitConverter.ToInt32(t, 4) * 512)));
            Pruefe.Gleich(3760, m.Index.Length / 3);
            var kanten = new Dictionary<(int, int), int>();
            for (int i = 0; i < m.Index.Length; i += 3)
            {
                var a = m.Ort[m.Index[i]];
                var b = m.Ort[m.Index[i + 1]];
                var c = m.Ort[m.Index[i + 2]];
                Pruefe.Wahr(Vector3.Dot(Vector3.Cross(b - a, c - a), m.Tangente[m.Index[i]]) < 0, "F08 Außenseite");
                for (int k = 0; k < 3; k++)
                {
                    int u = m.Index[i + k], v = m.Index[i + (k + 1) % 3];
                    var key = (Math.Min(u, v), Math.Max(u, v));
                    kanten[key] = kanten.GetValueOrDefault(key) + 1;
                }
            }
            Pruefe.Gleich(80, kanten.Values.Count(x => x == 1));
            Pruefe.Wahr(kanten.Values.All(x => x <= 2), "F08 Naht");
        }
    }

    static void Ablauf()
    {
        var h = new HaarKapsel[3];
        for (int kopf = 1; kopf <= 4; kopf++)
        {
            var t = Roh($"baerte/z_w{kopf}/lang_haupt.tfx");
            int n = BitConverter.ToInt32(t, 4);
            var p = MemoryMarshal.Cast<byte, Vector4>(t.AsSpan(160, n * 512));
            var m = Bauen(p, Auswahl("zwergin_lang", Stufe.Editor), 768, false);
            Pruefe.Wahr(m.Kennung.All(uv => uv.X >= 1 && uv.X <= n && Math.Abs(uv.Y) <= 32), "Anker");
            var k = new HaarBartKette(p, 768, 0, .016f);
            k.Start(Quaternion.Identity, Vector3.Zero);
            for (int bild = 0; bild < 12 * 60; bild++)
            {
                float t0 = (bild / 60f) % 11;
                float g = t0 < 2 ? 0 : t0 < 4 ? -MathF.Cos((t0 - 2) * MathF.PI / 2) : 1;
                float nick = t0 is >= 4 and < 6 ? MathF.Sin(MathF.PI * (t0 - 4)) : 0;
                var q = Quaternion.CreateFromYawPitchRoll(g * MathF.PI / 4, nick * MathF.PI / 10, 0);
                var ort = t0 is >= 6 and < 8 ? new Vector3(.012f * MathF.Sin(MathF.PI * t0),
                    .014f * MathF.Abs(MathF.Sin(MathF.Tau * t0)), 0) : Vector3.Zero;
                HaarKapsel.KinnHalsBrust(h, q, ort);
                k.Takt(q, ort, h, 9.81f, .13f, .33f, 12);
                foreach (var v in k.Ort)
                    Pruefe.Wahr(float.IsFinite(v.LengthSquared()) && v.LengthSquared() < 1, "Kette");
            }
        }
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Haarstreifen – 20 Formen in drei Stufen", Stufen);
        yield return ("Haarnetz – vier zusammenhängende Hauben mit freiem Rand", Haarnetz);
        yield return ("Flechtbart – zwölf Sekunden Editorbewegung je Kopf", Ablauf);
    }
}
