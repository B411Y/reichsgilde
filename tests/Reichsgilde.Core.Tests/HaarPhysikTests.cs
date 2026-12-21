using Reichsgilde;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json;

static class HaarPhysikTests
{
    static string Spiel()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
            if (File.Exists(Path.Combine(d.FullName, "game/daten/haar_physik.json")))
                return Path.Combine(d.FullName, "game");
        throw new FileNotFoundException("Haarphysik fehlt");
    }

    static JsonDocument Daten(string name) =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine(Spiel(), $"daten/haar_{name}.json")));

    static void Stufen()
    {
        using var datei = Daten("physik");
        using var katalog = Daten("frisuren");
        var formen = datei.RootElement.GetProperty("formen");
        var stufen = datei.RootElement.GetProperty("stufen");
        var ids = katalog.RootElement.GetProperty("formen").EnumerateObject()
            .SelectMany(g => g.Value.EnumerateObject()).Select(f => f.Name).ToArray();
        Pruefe.Wahr(ids.Length == 80 && formen.EnumerateObject().Count() == ids.Length, "Alle Formen");
        foreach (var id in ids)
        {
            var f = formen.GetProperty(id);
            string stufe = f.GetProperty("stufe").GetString()!;
            var p = stufen.GetProperty(stufe);
            bool aktiv = stufe != "Keine";
            Pruefe.Wahr((p.GetProperty("schwerkraft").GetSingle() > 0) == aktiv &&
                (p.GetProperty("laengen").GetInt32() > 0) == aktiv, id);
            foreach (var name in new[] { "global", "lokal", "range", "vsp", "daempfung", "spitzen_ab" })
                Pruefe.Wahr(p.GetProperty(name).GetSingle() is >= 0 and <= 1, id + name);
            Pruefe.Wahr((id is "f01" or "f02") == f.TryGetProperty("ketten", out _), id);
            if (id is "zm02" or "zm07" or "zm08" or "zm09")
                Pruefe.Wahr(!f.TryGetProperty("staebe", out _) && !f.TryGetProperty("ab_leitstraehne", out _) &&
                    stufe == (id == "zm09" ? "Leicht" : "Keine"), id + " ohne Zopfbindung");
            if (id.Length > 3) Pruefe.Wahr(stufe is "Keine" or "Leicht" or "Voll", id);
            else if (id is "m01" or "m05" or "m08" or "f04" or "f05" or "f06" or "f07" or "f08" or "f09")
                Pruefe.Wahr(!aktiv, id);
            else if (id is "m02" or "m03" or "m06" or "m09")
                Pruefe.Wahr(stufe == "Leicht" && p.GetProperty("spitzen_ab").GetSingle() >= .65f, id);
            else Pruefe.Wahr(stufe == "Voll", id);
        }
    }

    static void Bewegung()
    {
        using var datei = Daten("physik");
        var z = datei.RootElement.GetProperty("zopf");
        byte[] Laden(string name) => HaarAnpassung.Entpacken(File.ReadAllBytes(
            Path.Combine(Spiel(), "assets/modelle/figuren/frisuren/f", name + ".gz")));
        var h = new HaarKapsel[3];
        foreach (string id in new[] { "f01", "f02" })
        for (int kopf = 1; kopf <= 4; kopf++)
        {
            var f = datei.RootElement.GetProperty("formen").GetProperty(id);
            var t = Laden(id + ".tfx");
            HaarAnpassung.Einpassen(t, Laden($"m_w{kopf}.bin"));
            int n = BitConverter.ToInt32(t, 4);
            var punkte = MemoryMarshal.Cast<byte, Vector4>(t.AsSpan(160, n * 512));
            int anzahl = f.GetProperty("ketten").GetInt32();
            Pruefe.Wahr(anzahl == (id == "f01" ? 2 : 1), id);
            for (int seite = 1 - anzahl; seite < anzahl; seite += 2)
            {
                var k = new HaarBartKette(punkte, f.GetProperty("ab_leitstraehne").GetInt32(), seite,
                    f.GetProperty("radius").GetSingle());
                k.Start(Quaternion.Identity, Vector3.Zero);
                float bewegung = 0, ruhe = 0, fehler = 0, kontakt = 0;
                for (int i = 0; i < 420; i++)
                {
                    float a = i < 180 ? MathF.Sin(i * MathF.PI / 45) : 0;
                    var q = Quaternion.CreateFromYawPitchRoll(.72f * a, .31f * a, 0);
                    var pos = new Vector3(.012f * a, .014f * a * a, 0);
                    var alt = k.Ort[^1];
                    HaarKapsel.Koerper(h, q, pos);
                    k.Takt(q, pos, h, z.GetProperty("schwerkraft").GetSingle(),
                        z.GetProperty("daempfung").GetSingle(), z.GetProperty("fuehrung").GetSingle(),
                        z.GetProperty("laengen").GetInt32());
                    Pruefe.Wahr(Vector3.Distance(k.Ort[0], pos + Vector3.Transform(k.Ruhe(0), q)) < 1e-6f, id);
                    float weg = Vector3.Distance(alt, k.Ort[^1]);
                    if (i > 60 && i < 180) bewegung = Math.Max(bewegung, weg);
                    if (i > 390) ruhe = Math.Max(ruhe, weg);
                    for (int j = 1; j < HaarBartKette.Anzahl; j++)
                    {
                        fehler = Math.Max(fehler, Math.Abs(Vector3.Distance(k.Ort[j], k.Ort[j - 1]) - k.Laenge(j)));
                        foreach (var c in h)
                            kontakt = Math.Max(kontakt, c.Radius + k.Radius - Vector3.Distance(k.Ort[j], c.Lot(k.Ort[j])));
                    }
                }
                var spitze = k.Ort[^1] - k.Ort[^2];
                var info = $"{id} Kopf {kopf} Seite {seite} Bewegung {bewegung:F6} Ruhe {ruhe:F6} Länge {fehler:F6} Kontakt {kontakt:F6} Fall {Vector3.Normalize(spitze).Y:F4}";
                Pruefe.Wahr(bewegung > .0001f && ruhe < .0001f && kontakt < .0001f &&
                    fehler < .004f && Vector3.Normalize(spitze).Y < -.94f, info);
            }
        }
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Haarphysik – Zuordnung und Parameter aller 80 Formen", Stufen);
        yield return ("Haarphysik – zwölf Zopfketten drehen, nicken und ausschwingen", Bewegung);
    }
}
