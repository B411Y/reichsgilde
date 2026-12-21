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
        ("Frisuren: 79 Formen auf 32 Köpfen, Wurzeln und Grenzen; Orks und Oger kahl", () =>
        {
            var spiel = Spielordner();
            using var k = JsonDocument.Parse(File.ReadAllText(Path.Combine(spiel, "daten/haar_frisuren.json")));
            using var e = JsonDocument.Parse(File.ReadAllText(Path.Combine(spiel, "daten/editor_koepfe.json")));
            var erwartet = e.RootElement.GetProperty("koepfe").EnumerateArray()
                .Select(x => x.GetProperty("kopf").GetString()!).Where(x => !string.IsNullOrEmpty(x)).ToHashSet();
            // Orks und Oger tragen vorerst Glatze (Nutzer 20.12.2026): ihre Köpfe haben keine Frisuren.
            var kahl = erwartet.Where(x => x.StartsWith("ork_") || x.StartsWith("oger_")).ToList();
            Pruefe.Wahr(kahl.Count == 4, "zwei Ork- und zwei Ogerköpfe im Editor-Katalog");
            erwartet.ExceptWith(kahl);
            Pruefe.Wahr(!k.RootElement.GetProperty("formen").EnumerateObject().Any(x => x.Name.StartsWith("ork") || x.Name.StartsWith("oger")), "keine Ork- und Ogerfrisuren");
            var koepfe = k.RootElement.GetProperty("koepfe");
            Pruefe.Wahr(erwartet.Count == 32 && erwartet.SetEquals(koepfe.EnumerateObject().Select(x => x.Name)), "alle vorgesehenen Köpfe");
            var quellen = new HashSet<string>();
            foreach (var kopf in koepfe.EnumerateObject())
            {
                string g = kopf.Name.StartsWith("mensch_") ? kopf.Name[^2].ToString() : kopf.Name[..^1];
                var formen = k.RootElement.GetProperty("formen").GetProperty(g).EnumerateObject().ToList();
                var unten = kopf.Value.GetProperty("unterkante");
                Pruefe.Wahr(formen.Count == (g == "zwerg_m" ? 9 : 10) && unten.EnumerateObject().Count() == formen.Count, kopf.Name);
                var ordner = Path.Combine(spiel, kopf.Value.GetProperty("ordner").GetString()!["res://".Length..]);
                var basis = Lesen(Path.Combine(ordner, kopf.Value.GetProperty("skalp").GetString()!));
                foreach (var form in formen)
                {
                    var pfad = Path.Combine(ordner, form.Name);
                    quellen.Add(pfad);
                    var prefix = g switch { "w" => "f", "m" => "m", _ => $"{g[0]}{g[^1]}" };
                    Pruefe.Wahr(form.Name.StartsWith(prefix) && File.Exists(pfad + ".png"), pfad);
                    var karte = Path.Combine(spiel, "assets/modelle/figuren/frisuren/karten", form.Name + ".karte");
                    using var leser = new BinaryReader(new MemoryStream(Lesen(karte)));
                    var zahl = leser.ReadInt32();
                    Pruefe.Wahr(zahl is >= 56 and <= 128, karte);
                    var rand = new List<(short X, short Y, short Z)>();
                    var anfang = new List<(short X, short Y, short Z)>();
                    for (int j = 0; j < zahl; j++)
                    {
                        int kennung = leser.ReadByte(), punkte = kennung & 127;
                        if (j < 56) Pruefe.Wahr((kennung >= 128) == (j < 28), karte + " Kappe und Deckhaar");
                        Pruefe.Wahr(punkte is >= 2 and <= 32, karte);
                        for (int a = 0; a < punkte; a++)
                        {
                            (short, short, short) Punkt()
                            {
                                var x = leser.ReadInt16();
                                var y = leser.ReadInt16();
                                var z = leser.ReadInt16();
                                Pruefe.Wahr(Math.Abs((int)x) < 16000 && Math.Abs((int)y) < 16000 && Math.Abs((int)z) < 16000, karte);
                                return (x, y, z);
                            }
                            var links = Punkt();
                            var rechts = Punkt();
                            if (j >= 28) continue;
                            if (j == 0) { anfang.Add(links); rand.Add(rechts); }
                            else
                            {
                                Pruefe.Wahr(rand.Count == punkte && rand[a] == links, karte + " Naht");
                                rand[a] = rechts;
                            }
                        }
                        if (j == 27) Pruefe.Wahr(rand.SequenceEqual(anfang), karte + " Ringschluss");
                    }
                    Pruefe.Gleich(leser.BaseStream.Length, leser.BaseStream.Position);
                    Pruefen(pfad, basis, unten.GetProperty(form.Name).GetSingle());
                }
            }
            Pruefe.Wahr(quellen.Count == 79, "je Form eine gemeinsame Quelle");
        }),
        ("Frisuren: drei offene Zwergenschnitte und eigene Namen je Halbling", () =>
        {
            using var k = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(Spielordner(), "daten/haar_frisuren.json")));
            var formen = k.RootElement.GetProperty("formen");
            var z = formen.GetProperty("zwerg_m");
            foreach (var id in new[] { "zm07", "zm08", "zm09" })
            {
                string name = z.GetProperty(id).GetString()!;
                Pruefe.Wahr(!new[] { "zopf", "kranz", "flecht" }.Any(w => name.Contains(w, StringComparison.OrdinalIgnoreCase)), id);
            }
            foreach (string g in new[] { "halbling_m", "halbling_w" })
                Pruefe.Gleich(10, formen.GetProperty(g).EnumerateObject().Select(f => f.Value.GetString()).Distinct().Count());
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
            var menschen = daten.Where(x => new FileInfo(x).Directory!.Name is "m" or "f").ToList();
            Pruefe.Wahr(menschen.Count == 68 && menschen.Sum(x => new FileInfo(x).Length) < 20_000_000, "Menschen unter 20 MB");
            Pruefe.Gleich(348, daten.Length); // ohne Ork- und Ogerfrisuren (Glatze, Nutzer 20.12.2026)
            foreach (var gruppe in daten.GroupBy(Path.GetDirectoryName))
                Pruefe.Wahr(gruppe.Sum(x => new FileInfo(x).Length) < 20_000_000, gruppe.Key!);
        }),
    };
}
