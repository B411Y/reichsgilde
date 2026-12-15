using System.Runtime.InteropServices;
using System.Numerics;
using System.Text.Json;
using Reichsgilde;

static class FrisurenTests
{
    static string Spielordner()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
            if (File.Exists(Path.Combine(d.FullName, "game/daten/haar_frisuren.json")))
                return Path.Combine(d.FullName, "game");
        throw new FileNotFoundException("Frisurenkatalog fehlt");
    }

    static byte[] Lesen(string pfad) => HaarAnpassung.Entpacken(File.ReadAllBytes(pfad + ".gz"));

    static void Pruefen(string pfad, byte[] kopf, float unten)
    {
        var t = Lesen(pfad + ".tfx");
        int n = BitConverter.ToInt32(t, 4);
        var bindung = Lesen(pfad + ".tfxbone");
        Pruefe.Wahr(bindung.Length == 24 + n * 36 && BitConverter.ToInt32(bindung, 20) == n &&
            System.Text.Encoding.ASCII.GetString(bindung, 12, 8) == "BK_Kopf\0", pfad);
        var roh = HaarAnpassung.Einpassen(t, kopf);
        var netz = MemoryMarshal.Cast<byte, Vector3>(kopf.AsSpan(20, BitConverter.ToInt32(kopf) * 12));
        var anker = MemoryMarshal.Cast<byte, Vector4>(roh);
        var haar = MemoryMarshal.Cast<byte, Vector4>(t.AsSpan(160, n * 512));
        for (int i = 0; i < n; i++)
        {
            var a = anker[i * 2];
            var w = anker[i * 2 + 1];
            var ziel = netz[(int)a.X] * (1 - w.X - w.Y) + netz[(int)a.Y] * w.X + netz[(int)a.Z] * w.Y;
            if (Vector4.Distance(haar[i * 32], new Vector4(ziel, 0)) > 1e-6f)
                throw new Exception($"Wurzel {i} schwebt in {pfad}");
            for (int j = 0; j < 32; j++)
            {
                var p = haar[i * 32 + j];
                if (!float.IsFinite(p.LengthSquared()) || p.W != (j < 2 ? 0 : 1) || p.Y < unten - 0.003f ||
                    (j > 0 && p == haar[i * 32 + j - 1]))
                    throw new Exception($"Strähne {i}, Punkt {j} ungültig in {pfad}");
            }
        }
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Frisuren: 20 Formen auf acht Menschenköpfen, Wurzeln und Grenzen", () =>
        {
            var spiel = Spielordner();
            using var k = JsonDocument.Parse(File.ReadAllText(Path.Combine(spiel, "daten/haar_frisuren.json")));
            using var e = JsonDocument.Parse(File.ReadAllText(Path.Combine(spiel, "daten/editor_koepfe.json")));
            var menschen = e.RootElement.GetProperty("koepfe").EnumerateArray()
                .Select(x => x.GetProperty("kopf").GetString()!).Where(x => x.StartsWith("mensch_")).ToHashSet();
            var koepfe = k.RootElement.GetProperty("koepfe");
            Pruefe.Wahr(menschen.Count == 8 && menschen.SetEquals(koepfe.EnumerateObject().Select(x => x.Name)), "nur Menschen");
            var quellen = new HashSet<string>();
            foreach (var kopf in koepfe.EnumerateObject())
            {
                string g = kopf.Name[^2].ToString();
                var formen = k.RootElement.GetProperty("formen").GetProperty(g).EnumerateObject().ToList();
                var unten = kopf.Value.GetProperty("unterkante");
                Pruefe.Wahr(formen.Count == 10 && unten.EnumerateObject().Count() == 10, kopf.Name);
                var ordner = Path.Combine(spiel, kopf.Value.GetProperty("ordner").GetString()!["res://".Length..]);
                var basis = Lesen(Path.Combine(ordner, kopf.Value.GetProperty("skalp").GetString()!));
                foreach (var form in formen)
                {
                    var pfad = Path.Combine(ordner, form.Name);
                    quellen.Add(pfad);
                    Pruefe.Wahr(form.Name.StartsWith(g == "w" ? "f" : "m") && File.Exists(pfad + ".png"), pfad);
                    Pruefen(pfad, basis, unten.GetProperty(form.Name).GetSingle());
                }
            }
            Pruefe.Wahr(quellen.Count == 20, "je Form eine gemeinsame Quelle");
        }),
        ("Frisuren: ungültige Daten ablehnen", () =>
        {
            try { HaarAnpassung.Einpassen(new byte[160], new byte[20]); }
            catch (InvalidDataException) { return; }
            throw new Exception("Leere Kopfdaten akzeptiert");
        }),
        ("Frisuren: beide Exporte und Binärbudget", () =>
        {
            var spiel = Spielordner();
            var presets = File.ReadLines(Path.Combine(spiel, "export_presets.cfg"));
            Pruefe.Wahr(presets.Count(x => x.StartsWith("include_filter") &&
                x.Contains("figuren/frisuren/*/*.gz")) == 2, "Exportfilter");
            var daten = Directory.GetFiles(Path.Combine(spiel, "assets/modelle/figuren/frisuren"), "*", SearchOption.AllDirectories)
                .Where(x => x.EndsWith(".gz") || x.EndsWith(".png")).ToArray();
            Pruefe.Wahr(daten.Length == 68 && daten.Sum(x => new FileInfo(x).Length) < 20_000_000, "Frisuren unter 20 MB");
        }),
    };
}
