using Reichsgilde;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json;

static class HaarRuheTests
{
    static string Spiel()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
            if (Directory.Exists(Path.Combine(d.FullName, "game/daten"))) return Path.Combine(d.FullName, "game");
        throw new FileNotFoundException();
    }

    static byte[] Roh(string datei) => HaarAnpassung.Entpacken(File.ReadAllBytes(datei + ".gz"));

    static void Abstand(string volk)
    {
        var spiel = Spiel();
        using var daten = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(spiel, "daten/haar_frisuren.json")));
        int anzahl = 0;
        foreach (var kopf in daten.RootElement.GetProperty("koepfe").EnumerateObject())
        {
            if (!kopf.Name.StartsWith(volk + "_")) continue;
            var k = kopf.Value;
            var ordner = Path.Combine(spiel, k.GetProperty("ordner").GetString()![6..]);
            var netz = Roh(Path.Combine(ordner, k.GetProperty("skalp").GetString()!));
            var h = HaarRuhe.Lesen(k);
            foreach (var form in k.GetProperty("unterkante").EnumerateObject())
            {
                var t = Roh(Path.Combine(ordner, form.Name + ".tfx"));
                HaarAnpassung.Einpassen(t, netz);
                var wurzeln = MemoryMarshal.Cast<byte,Vector4>(t.AsSpan(160, BitConverter.ToInt32(t,4) * 512))
                    .ToArray().Where((_, j) => j % 32 == 0).ToArray();
                HaarRuhe.Setzen(t, h);
                var p = MemoryMarshal.Cast<byte,Vector4>(t.AsSpan(160, BitConverter.ToInt32(t,4) * 512));
                for (int i = 0; i < p.Length; i++)
                {
                    if (i % 32 == 0 && p[i] != wurzeln[i / 32])
                        throw new Exception($"{kopf.Name} {form.Name} Wurzel vom Decal verschoben");
                    var v = new Vector3(p[i].X,p[i].Y,p[i].Z);
                    foreach (var c in h)
                        if (!(Vector3.DistanceSquared(v,c.Lot(v)) >= (c.Radius+.001f)*(c.Radius+.001f)))
                            throw new Exception($"{kopf.Name} {form.Name} Punkt {i} an {c}");
                }
                anzahl++;
            }
        }
        Pruefe.Gleich(volk == "zwerg" ? 76 : 80, anzahl);
    }

    static void Rand()
    {
        var dir = Path.Combine(Spiel(),"assets/modelle/figuren/frisuren/karten");
        var dateien = Directory.GetFiles(dir,"*.karte.gz");
        Pruefe.Gleich(79, dateien.Length);
        foreach (var datei in dateien)
        {
            var roh = Roh(datei[..^3]);
            foreach (var schnitt in Enum.GetValues<HaarRuhe.Schnitt>())
            {
                int vorher = int.MaxValue;
                foreach (var stufe in Enum.GetValues<HaarRuhe.Stufe>())
                {
                    int zahl = 0;
                    foreach (var k in HaarRuhe.Karten(roh,schnitt,stufe))
                    {
                        if (k.Punkte.Length < 4 || k.Punkte.Any(p => !HaarRuhe.Freigabe(p,schnitt)))
                            throw new Exception($"{datei} {schnitt} {stufe} Austritt");
                        zahl += k.Punkte.Length - 2;
                    }
                    Pruefe.Wahr(schnitt == HaarRuhe.Schnitt.Gugel ? zahl == 0 : zahl > 0 && (schnitt == HaarRuhe.Schnitt.Frei ? zahl < vorher : zahl <= vorher),
                        $"{datei} {schnitt} {stufe} {zahl}");
                    vorher = zahl;
                }
            }
        }
    }

    static void Staebe()
    {
        string spiel = Spiel();
        using var daten = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(spiel, "daten/haar_frisuren.json")));
        using var regel = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(spiel, "daten/haar_physik.json")));
        int anzahl = 0;
        foreach (var kopf in daten.RootElement.GetProperty("koepfe").EnumerateObject())
        {
            var k = kopf.Value;
            var ordner = Path.Combine(spiel, k.GetProperty("ordner").GetString()![6..]);
            var netz = Roh(Path.Combine(ordner, k.GetProperty("skalp").GetString()!));
            var h = HaarRuhe.Lesen(k);
            foreach (var form in k.GetProperty("unterkante").EnumerateObject())
            {
                var f = regel.RootElement.GetProperty("formen").GetProperty(form.Name);
                if (!f.TryGetProperty("staebe", out var zahl) && !f.TryGetProperty("ketten", out zahl)) continue;
                int n = zahl.GetInt32();
                Pruefe.Wahr(n is 1 or 2 or 4 && f.GetProperty("stufe").GetString() == "Voll", form.Name);
                var t = Roh(Path.Combine(ordner, form.Name + ".tfx"));
                HaarAnpassung.Einpassen(t, netz);
                HaarRuhe.Setzen(t,h);
                var p = MemoryMarshal.Cast<byte,Vector4>(t.AsSpan(160, BitConverter.ToInt32(t,4) * 512));
                int ab = f.GetProperty("ab_leitstraehne").GetInt32();
                for (int i = 0; i < n; i++)
                {
                    var stab = new HaarBartKette(p,ab,n == 1 ? 0 : i % 2 * 2 - 1,
                        f.GetProperty("radius").GetSingle(),true,n == 4 ? (i < 2 ? -1 : 1) : 0);
                    stab.Start(Quaternion.Identity,Vector3.Zero);
                    float laenge = Vector3.Distance(stab.Ruhe(0),stab.Ruhe(9));
                    float fehler = 0, rest = 0;
                    for (int bild = 0; bild < 320; bild++)
                    {
                        float phase = bild < 120 ? MathF.Sin(bild*MathF.PI/30) : 0;
                        var q = Quaternion.CreateFromYawPitchRoll(.46f*phase,.22f*phase,0);
                        var ort = new Vector3(.012f*phase,.018f*phase*phase,0);
                        var alt = stab.Ort[9];
                        var kapseln = h.ToArray();
                        for (int j = 0; j < kapseln.Length; j++)
                        {
                            var rot = j < 2 ? q : Quaternion.Identity;
                            kapseln[j] = new(ort + Vector3.Transform(h[j].A,rot),ort + Vector3.Transform(h[j].B,rot),h[j].Radius);
                        }
                        stab.Takt(q,ort,kapseln,9.81f,.13f,.33f,12);
                        fehler = Math.Max(fehler,Math.Abs(Vector3.Distance(stab.Ort[0],stab.Ort[9])-laenge));
                        if (bild > 300) rest = Math.Max(rest,Vector3.Distance(stab.Ort[9],alt));
                    }
                    if (!(fehler < .00001f && rest < .0005f && stab.Ort[9].Y < stab.Ort[0].Y))
                        throw new Exception($"{kopf.Name} {form.Name} Stab {i} Länge {fehler:F6} Rest {rest:F6}");
                    anzahl++;
                }
            }
        }
        Pruefe.Wahr(anzahl >= 12, "Zöpfe in allen vier Menschenkopfvarianten");
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        foreach (var v in new[] { "elb", "halbling", "zwerg", "mensch" })
            yield return ("Haar P1 – ein Millimeter Abstand " + v, () => Abstand(v));
        yield return ("Haar P1 – Stäbe ohne Längendehnung bei Gang, Wende und Nicken", Staebe);
        yield return ("Haar P3 – Rand unter Haube und Gugel in drei Stufen", Rand);
    }
}
