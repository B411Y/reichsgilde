using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json;

static class ZwerginnenbartTests
{
    static string Spiel()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
            if (File.Exists(Path.Combine(d.FullName, "game/daten/haar_baerte.json"))) return Path.Combine(d.FullName, "game");
        throw new FileNotFoundException("Bartdaten fehlen");
    }

    static void Auswahl()
    {
        var ids = new[] { "zwergin_flaum", "zwergin_paar", "zwergin_lang" };
        foreach (var volk in new[] { Volk.Zwerg, Volk.Mensch, Volk.Elb, Volk.Halbling })
        foreach (var g in new[] { Geschlecht.Mann, Geschlecht.Frau })
        {
            bool erlaubt = volk == Volk.Zwerg && g == Geschlecht.Frau;
            var wahl = new EditorWahl(volk, g);
            foreach (var id in ids)
            {
                Pruefe.Gleich(erlaubt, Bartkatalog.BaerteFuer(volk, g).Any(x => x.Kennung == id));
                Pruefe.Gleich(erlaubt, wahl.Startbaerte.Any(x => x.Kennung == id));
                wahl.Bart = id;
                Pruefe.Gleich(erlaubt, wahl.Fehler(volk, g) is null);
            }
        }
    }

    static byte[] Roh(string p) => HaarAnpassung.Entpacken(File.ReadAllBytes(p + ".gz"));

    static void Netze()
    {
        using var datei = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(Spiel(), "daten/haar_baerte.json")));
        using var physik = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(Spiel(), "daten/haar_physik.json")));
        var z = physik.RootElement.GetProperty("zopf");
        var koepfe = datei.RootElement.GetProperty("koepfe");
        for (int i = 1; i <= 4; i++)
        {
            var kopf = koepfe.GetProperty($"zwerg_w{i}");
            string pfad = Path.Combine(Spiel(), kopf.GetProperty("ordner").GetString()![6..]);
            var daten = Roh(Path.Combine(pfad, "kopfdaten.bin"));
            int nv = BitConverter.ToInt32(daten, 0);
            var haut = MemoryMarshal.Cast<byte, Vector3>(daten.AsSpan(20, nv * 12));
            Pruefe.Gleich(16, BitConverter.ToInt32(daten, 8));
            var baerte = kopf.GetProperty("baerte");
            Pruefe.Gleich(3, baerte.EnumerateObject().Count());
            var decals = new HashSet<string>();
            foreach (var b in baerte.EnumerateObject())
            {
                Pruefe.Wahr(Bartkatalog.Bart(b.Name)!.NurZwergin, b.Name);
                Pruefe.Gleich(b.Name, b.Value.GetProperty("profil").GetString());
                Pruefe.Wahr(decals.Add(b.Value.GetProperty("decal").GetString()!), b.Name);
                var p = physik.RootElement.GetProperty("baerte").GetProperty(b.Name);
                var basis = Path.Combine(pfad, b.Value.GetProperty("dateimuster").GetString()!.Replace("{teil}.tfx", "haupt"));
                var t = Roh(basis + ".tfx");
                int n = BitConverter.ToInt32(t, 4);
                Pruefe.Gleich(32, BitConverter.ToInt32(t, 8));
                var haar = MemoryMarshal.Cast<byte, Vector4>(t.AsSpan(160, n * 512));
                var anker = MemoryMarshal.Cast<byte, Vector4>(Roh(basis + ".anker").AsSpan());
                Pruefe.Gleich(n * 2, anker.Length);
                var bone = Roh(basis + ".tfxbone");
                Pruefe.Gleich(24 + n * 36, bone.Length);
                for (int j = 0; j < n; j++)
                {
                    var a = anker[2 * j];
                    var w = anker[2 * j + 1];
                    var punkt = haut[(int)a.X] * (1 - w.X - w.Y) + haut[(int)a.Y] * w.X + haut[(int)a.Z] * w.Y;
                    Pruefe.Wahr(Vector4.Distance(haar[32 * j], new Vector4(punkt, 0)) < 1e-6f, b.Name);
                    for (int k = 1; k < 32; k++)
                    {
                        var q = haar[j * 32 + k];
                        if (!float.IsFinite(q.LengthSquared()) || q.Y >= haar[j * 32 + k - 1].Y ||
                            q.Y < b.Value.GetProperty("unterkante_m").GetSingle() || q.W != (k == 1 ? 0 : 1))
                            throw new Exception($"{b.Name} {j} Punkt {k}");
                    }
                }
                int zahl = b.Name == "zwergin_flaum" ? 0 : b.Name == "zwergin_paar" ? 2 : 1;
                Pruefe.Gleich(zahl == 0 ? "Leicht" : "Voll", p.GetProperty("stufe").GetString());
                if (zahl == 0) continue;
                Pruefe.Gleich(zahl, p.GetProperty("ketten").GetInt32());
                for (int seite = 1 - zahl; seite < zahl; seite += 2)
                {
                    var kette = new HaarBartKette(haar, p.GetProperty("ab_leitstraehne").GetInt32(),
                        seite, p.GetProperty("radius").GetSingle());
                    kette.Start(Quaternion.Identity, Vector3.Zero);
                    var h = new HaarKapsel[3];
                    float schwung = 0, ruhe = 0, kontakt = 0;
                    for (int tkt = 0; tkt < 420; tkt++)
                    {
                        float a = tkt < 180 ? MathF.Sin(tkt * MathF.PI / 45) : 0;
                        var q = Quaternion.CreateFromYawPitchRoll(.61f * a, .31f * a, 0);
                        var pos = new Vector3(.012f * a, .014f * a * a, 0);
                        HaarKapsel.KinnHalsBrust(h, q, pos);
                        var spitze = kette.Ort[^1];
                        kette.Takt(q, pos, h, z.GetProperty("schwerkraft").GetSingle(), z.GetProperty("daempfung").GetSingle(),
                            z.GetProperty("fuehrung").GetSingle(), z.GetProperty("laengen").GetInt32());
                        float weg = Vector3.Distance(spitze, kette.Ort[^1]);
                        if (tkt > 60 && tkt < 180) schwung = Math.Max(schwung, weg);
                        if (tkt > 390) ruhe = Math.Max(ruhe, weg);
                        for (int j = 1; j < HaarBartKette.Anzahl; j++)
                            foreach (var c in h)
                                kontakt = Math.Max(kontakt, c.Radius + kette.Radius - Vector3.Distance(kette.Ort[j], c.Lot(kette.Ort[j])));
                    }
                    var ende = Vector3.Normalize(kette.Ort[^1] - kette.Ort[^2]);
                    Pruefe.Wahr(schwung > .0001f && ruhe < .0001f && kontakt < .0001f && ende.Y < -.92f,
                        $"{b.Name} {i} {seite} Schwung {schwung} Ruhe {ruhe} Kontakt {kontakt} Fall {ende.Y}");
                }
            }
        }
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Zwerginnenbärte – exklusive Wahl und Startvorschläge", Auswahl);
        yield return ("Zwerginnenbärte – alle zwölf Bindungen, Schwerkraft und Kollision", Netze);
    }
}
