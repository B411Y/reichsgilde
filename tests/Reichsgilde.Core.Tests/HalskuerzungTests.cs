using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Reichsgilde;

/// <summary>Langes Haar über dem gekürzten Hals von Menschenfrau und Elbin (Halskuerzung.cs).</summary>
static class HalskuerzungTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Halskürzung: nur Menschenfrau und Elbin", NurZweiKoerper);
        yield return ("Halskürzung: Gesicht bleibt, Schulterhaar steigt um das ganze Maß, dazwischen kein Knick", Verlauf);
        yield return ("Halskürzung: Nacken, Schulter, Rücken und Brust der acht Köpfe steigen mit, Schädel und Kinn bleiben", Kapseln);
        yield return ("Halskürzung: Der Kragen rückt um das ganze Maß an den Kopf, die Haube bleibt am Kopf", Kragen);
        yield return ("Halskürzung: Porträthaar behält Wurzel und Abstand zum Körper, lange Spitzen steigen um das ganze Maß", Portraethaar);
    }

    private static void Pruefe(bool gut, string text) { if (!gut) throw new Exception(text); }

    private static void NurZweiKoerper()
    {
        foreach (var id in new[] { "m_m1", "z_m1", "z_w1", "e_m1", "h_m1", "h_w1" }) Pruefe(Halskuerzung.Fuer(id) is null, id);
        // Hub im Kopfraum mal Maßstab des Kopfs = Kürzung am Körper in Metern.
        Pruefe(MathF.Abs(Halskuerzung.Fuer("m_w1")!.Value.Hub * .971f - .0164f) < .0001f, "Menschenfrau 16,4 mm");
        Pruefe(MathF.Abs(Halskuerzung.Fuer("e_w1")!.Value.Hub * 1.085f - .0118f) < .0001f, "Elbin 11,8 mm");
    }

    private static void Verlauf()
    {
        foreach (var id in new[] { "m_w1", "e_w1" })
        {
            var h = Halskuerzung.Fuer(id)!.Value;
            Pruefe(h.Anheben(new(.05f, .02f, .03f)) == new Vector3(.05f, .02f, .03f), $"{id}: Haar am Ohr verschoben");
            Pruefe(MathF.Abs(h.Anheben(new(0, -.3f, 0)).Y + .3f - h.Hub) < 1e-6f, $"{id}: Spitze nicht um den ganzen Hub gehoben");
            float vorher = 1;
            for (float y = 0; y > -.3f; y -= .002f)
            {
                float steigung = (h.Anheben(new(0, y, 0)).Y - h.Anheben(new(0, y - .002f, 0)).Y) / .002f;
                Pruefe(steigung is > .75f and < 1.01f, $"{id}: Haar bei {y} auf {steigung} gestaucht");
                Pruefe(MathF.Abs(steigung - vorher) < .02f, $"{id}: Knick bei {y}");
                vorher = steigung;
            }
        }
    }

    private static (string Koerper, string Kopf, JsonElement Daten)[] Koepfe(JsonDocument d) =>
        [.. d.RootElement.GetProperty("koepfe").EnumerateObject().Where(k => k.Name.StartsWith("mensch_w") || k.Name.StartsWith("elb_w"))
            .Select(k => (k.Name.StartsWith("mensch") ? "m_w1" : "e_w1", k.Name, k.Value))];

    private static string Spiel()
    {
        var d = AppContext.BaseDirectory;
        while (d is not null && !Directory.Exists(Path.Combine(d, "game", "daten"))) d = Path.GetDirectoryName(d);
        return Path.Combine(d!, "game");
    }

    private static void Kapseln()
    {
        using var d = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(Spiel(), "daten/haar_frisuren.json")));
        var koepfe = Koepfe(d);
        Pruefe(koepfe.Length == 8, $"{koepfe.Length} Köpfe");
        foreach (var (koerper, kopf, daten) in koepfe)
        {
            var h = Halskuerzung.Fuer(koerper)!.Value;
            var (alt, neu) = (HaarRuhe.Lesen(daten), h.KapselnAnheben(HaarRuhe.Lesen(daten)));
            for (int i = 0; i < 7; i++)
            {
                Pruefe(neu[i].Radius == alt[i].Radius && neu[i].A with { Y = 0 } == alt[i].A with { Y = 0 } && neu[i].B with { Y = 0 } == alt[i].B with { Y = 0 }, $"{kopf} Kapsel {i}: nur die Höhe darf sich ändern");
                if (i < 3) Pruefe(MathF.Abs(neu[i].A.Y - alt[i].A.Y) + MathF.Abs(neu[i].B.Y - alt[i].B.Y) < 1e-4f, $"{kopf} Kapsel {i}: Schädel und Hals bis zum Kinn bleiben");
                if (i == 3) Pruefe(MathF.Abs(neu[i].A.Y - (koerper == "m_w1" ? -.07191f : -.07192f)) + MathF.Abs(neu[i].B.Y - (koerper == "m_w1" ? -.13225f : -.13594f)) < 5e-5f, $"{kopf}: Nacken {neu[i].A.Y} bis {neu[i].B.Y}");
                if (i > 3) Pruefe(MathF.Abs(neu[i].B.Y - alt[i].B.Y - h.Hub) < 1e-4f, $"{kopf} Kapsel {i}: Schulter, Rücken und Brust steigen um das ganze Maß");
            }
        }
    }

    private static void Kragen()
    {
        HaarKapsel[] kapseln = [new(new(0, -.125f, -.006f), new(0, -.155f, -.009f), .048f)];
        foreach (var id in new[] { "m_w1", "e_w1" })
        {
            var h = Halskuerzung.Fuer(id)!.Value;
            foreach (var kleid in new[] { "arbeitskleid", "wollkittel" })
            {
                var k = h.KragenAnheben(kleid, kapseln)[0];
                Pruefe(Vector3.Distance(k.A, new(0, -.125f + h.Hub, -.006f)) + Vector3.Distance(k.B, new(0, -.155f + h.Hub, -.009f)) < 1e-6f && k.Radius == .048f, $"{id} {kleid}");
            }
            Pruefe(h.KragenAnheben("leinenhaube", kapseln)[0] == kapseln[0], $"{id}: Haube verschoben");
        }
        Pruefe(kapseln[0].A.Y == -.125f, "Der gemessene Kragen am langen Hals darf sich nicht ändern, das Arbeitsmodell braucht ihn");
        // Das Arbeitsmodell liest denselben Katalog ohne Kürzung: dort steht der Kragen am langen Hals.
        var katalog = File.ReadAllText(Path.Combine(Spiel(), "scripts", "KleiderKatalog.cs"));
        Pruefe(katalog.Contains("new(new(0,-.125f,-.006f),new(0,-.155f,-.009f),.048f)"), "Kragen des Arbeitskleids im Katalog verschoben, die Kürzung gehört nach Halskuerzung.cs");
    }

    private static void Portraethaar()
    {
        var spiel = Spiel();
        using var d = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(spiel, "daten/haar_frisuren.json")));
        int lang = 0;
        foreach (var (koerper, kopf, daten) in Koepfe(d))
        {
            var h = Halskuerzung.Fuer(koerper)!.Value;
            var ordner = Path.Combine(spiel, daten.GetProperty("ordner").GetString()![6..]);
            var netz = Haardaten.Lesen(Path.Combine(ordner, daten.GetProperty("skalp").GetString()! + ".gz"));
            var huelle = h.KapselnAnheben(HaarRuhe.Lesen(daten));
            foreach (var form in daten.GetProperty("unterkante").EnumerateObject())
            {
                var t = Haardaten.Lesen(Path.Combine(ordner, form.Name + ".tfx.gz"));
                HaarAnpassung.Einpassen(t, netz);
                var vorher = Punkte(t).ToArray();
                h.StraehnenAnheben(t);
                var gehoben = Punkte(t).ToArray();
                HaarRuhe.Setzen(t, huelle);
                var p = Punkte(t);
                float spitze = vorher.Min(v => v.Y);
                if (spitze < h.Unten)
                {
                    lang++;
                    Pruefe(MathF.Abs(gehoben.Min(v => v.Y) - spitze - h.Hub) < 1e-5f, $"{kopf} {form.Name}: Spitze nicht um das ganze Maß gehoben");
                }
                for (int i = 0; i < p.Length; i++)
                {
                    if (i % 32 == 0) { Pruefe(p[i] == vorher[i], $"{kopf} {form.Name}: Wurzel {i / 32} verschoben"); continue; }
                    var v = new Vector3(p[i].X, p[i].Y, p[i].Z);
                    foreach (var c in huelle)
                        Pruefe(Vector3.DistanceSquared(v, c.Lot(v)) >= (c.Radius + .001f) * (c.Radius + .001f), $"{kopf} {form.Name}: Punkt {i} steckt im Körper");
                }
            }
        }
        Pruefe(lang >= 40, $"nur {lang} lange Frisuren geprüft");

        static Span<Vector4> Punkte(byte[] t) => MemoryMarshal.Cast<byte, Vector4>(t.AsSpan(160, BitConverter.ToInt32(t, 4) * 512));
    }
}
