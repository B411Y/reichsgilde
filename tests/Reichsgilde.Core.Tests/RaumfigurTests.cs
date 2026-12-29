using System.Text;
using System.Text.Json;
using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;

/// <summary>Stufe-20-Körper in Räumen: wer ihn trägt, seine Sitzmaße und seine Haltungen (figuren/bewegungen/&lt;Körper&gt;.glb).</summary>
static class RaumfigurTests
{
    private static string Pfad(params string[] teile)
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
        {
            var datei = Path.Combine([d.FullName, "game", .. teile]);
            if (File.Exists(datei)) return datei;
        }
        throw new FileNotFoundException(string.Join("/", teile));
    }

    private static void Wahr(bool ok, string was) { if (!ok) throw new Exception(was); }

    private static Raumsitz Sitz(string koerper) => Raumsitz.Lesen(File.ReadAllText(Pfad("daten", $"raumsitz_{koerper}.json")));

    /// <summary>JSON-Teil und Binärteil einer GLB-Datei.</summary>
    private static (JsonElement Json, byte[] Daten) Glb(string pfad)
    {
        var b = File.ReadAllBytes(pfad);
        var n = BitConverter.ToInt32(b, 12);
        return (JsonDocument.Parse(Encoding.UTF8.GetString(b, 20, n)).RootElement, b[(20 + n + 8)..]);
    }

    private static HashSet<string> Gelenke(JsonElement g)
    {
        var knoten = g.GetProperty("nodes");
        return g.GetProperty("skins")[0].GetProperty("joints").EnumerateArray().Select(i => knoten[i.GetInt32()].GetProperty("name").GetString()!).ToHashSet();
    }

    private static float[] Werte((JsonElement Json, byte[] Daten) g, int zugriff, out int je)
    {
        var a = g.Json.GetProperty("accessors")[zugriff];
        var v = g.Json.GetProperty("bufferViews")[a.GetProperty("bufferView").GetInt32()];
        je = a.GetProperty("type").GetString() switch { "VEC4" => 4, "VEC3" => 3, _ => 1 };
        var ab = (v.TryGetProperty("byteOffset", out var o) ? o.GetInt32() : 0) + (a.TryGetProperty("byteOffset", out var p) ? p.GetInt32() : 0);
        var werte = new float[a.GetProperty("count").GetInt32() * je];
        Buffer.BlockCopy(g.Daten, ab, werte, 0, werte.Length * 4);
        return werte;
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Raumfigur: Menschenmann und Menschenfrau in der Wohnstube tragen sitzend und stehend den Stufe-20-Körper", () =>
        {
            Pruefe.Gleich("m_m1", RaumfigurWahl.Koerper(true, Volk.Mensch, false, false, "Sitzen"));
            Pruefe.Gleich("m_m1", RaumfigurWahl.Koerper(true, Volk.Mensch, false, false, "Stehen"));
            Pruefe.Gleich("m_w1", RaumfigurWahl.Koerper(true, Volk.Mensch, true, false, "Sitzen"));
            Pruefe.Gleich("m_w1", RaumfigurWahl.Koerper(true, Volk.Mensch, true, false, "Stehen"));
        }),
        ("Raumfigur: Kinder, andere Völker, andere Räume und andere Haltungen bleiben wie bisher", () =>
        {
            foreach (var frau in new[] { false, true })
            {
                Wahr(RaumfigurWahl.Koerper(true, Volk.Mensch, frau, true, "Sitzen") is null, "Kind");
                foreach (var volk in Enum.GetValues<Volk>().Where(v => v != Volk.Mensch))
                    Wahr(RaumfigurWahl.Koerper(true, volk, frau, false, "Sitzen") is null, volk.ToString());
                foreach (var haltung in new[] { "Sitzen", "Stehen" }) // Kontor, Rat, Dom und Geleit kennzeichnen ihren Aufruf nicht als Wohnstube
                    Wahr(RaumfigurWahl.Koerper(false, Volk.Mensch, frau, false, haltung) is null, "anderer Raum " + haltung);
                foreach (var haltung in new[] { "Schreiben", "Ruehren", "Gehen", null })
                    Wahr(RaumfigurWahl.Koerper(true, Volk.Mensch, frau, false, haltung) is null, "Haltung " + haltung);
            }
        }),
        ("Raumfigur: das Oberhaupt trägt die Hausfarbe", () =>
        {
            var farbe = new Farbwert(.2f, .3f, .6f);
            foreach (var frau in new[] { false, true })
                Pruefe.Gleich<Farbwert?>(farbe, FigurenBaukasten.Tracht("Oberhaupt", frau, farbe).Gewand);
        }),
        ("Raumfigur: Sitzmaße passen zur Bank der Wohnstube", () =>
        {
            foreach (var koerper in new[] { "m_m1", "m_w1" })
            {
                var s = Sitz(koerper);
                Pruefe.Gleich(koerper, s.Koerper);
                Wahr(MathF.Abs(s.Gesaess - (FigurenBaukasten.Sitzflaeche + .01f)) < .005f, $"{koerper}: Gesäß {s.Gesaess}");
                Pruefe.Gleich(0f, FigurenBaukasten.SitzUrsprung(FigurenBaukasten.Sitzflaeche, s.Gesaess));
                Pruefe.Gleich(0f, s.Vorruecken(.175f)); // Bank 0,35 m tief: Die Waden sind frei, die Figur bleibt in der Mitte
                Wahr(MathF.Abs(s.Vorruecken(.4f) - (.41f - s.Schienbein)) < 1e-5f, koerper + ": tiefer Sitz");
                // Saum: Bahnen 0 bis 7 rund um die Hüfte, liegt auf der Bank oder hängt vorn über das Knie, nie unter dem Boden.
                Wahr(s.Saum.All(p => p[1] > .1f && p[1] < 1.1f && MathF.Abs(p[0]) < .4f), koerper + ": Saumlage");
            }
            Wahr(Sitz("m_m1").Drehung is null, "Der Mann behält die Neigung je Reihe");
            Wahr(Sitz("m_w1").Drehung!.All(q => MathF.Abs(q.Sum(x => x * x) - 1) < 1e-3f), "Drehungen der Frau sind keine Einheitsquaternionen");
        }),
        ("Raumfigur: unvollständige Sitzmaße werden abgelehnt", () =>
        {
            var frau = File.ReadAllText(Pfad("daten", "raumsitz_m_w1.json"));
            foreach (var text in new[] { File.ReadAllText(Pfad("daten", "raumsitz_m_m1.json")).Replace("\"Neigung\"", "\"Neigungen\""), frau.Replace("\"Drehung\": [", "\"Drehung\": [[0, 0, 0, 1], ") })
            {
                try { Raumsitz.Lesen(text); }
                catch (Exception e) when (e is JsonException or InvalidDataException) { continue; }
                throw new Exception("angenommen");
            }
        }),
        ("Raumfigur: defekte Sitzdateien geben einen Grund statt eines Absturzes", () =>
        {
            var gut = File.ReadAllText(Pfad("daten", "raumsitz_m_w1.json"));
            Wahr(Raumsitz.LesenOderNull(gut, out var ohne) is { Koerper: "m_w1" } && ohne == "", "heile Datei");
            // leer (so meldet Godot eine nicht lesbare Datei), abgeschnitten, kein JSON, null, Pflichtfelder null, null in einer Liste
            foreach (var text in new[] { "", gut[..(gut.Length / 2)], "kaputt", "null", "{}",
                "{\"Koerper\":\"x\",\"Gesaess\":1,\"Huefte\":null,\"Schienbein\":1,\"Neigung\":null,\"Saum\":null}",
                "{\"Koerper\":\"x\",\"Gesaess\":1,\"Huefte\":[0,0],\"Schienbein\":1,\"Neigung\":[0,0,0,0],\"Saum\":[" + string.Join(",", Enumerable.Repeat("null", 32)) + "]}" })
                Wahr(Raumsitz.LesenOderNull(text, out var fehler) is null && fehler.Length > 0, "angenommen: " + text[..Math.Min(40, text.Length)]);
        }),
        ("Raumfigur: Sitzen und Stehen treffen alle Knochen des Körpers außer den Fingern und schließen als Schleife", () =>
        {
            foreach (var (id, laenge) in new[] { ("m_m1", new Dictionary<string, float> { ["Sitzen"] = 5, ["Stehen"] = 5 }), ("m_w1", new() { ["Sitzen"] = 36, ["Stehen"] = 16 }) })
            {
                var g = Glb(Pfad("assets", "modelle", "figuren", "bewegungen", id + ".glb"));
                var koerper = Gelenke(Glb(Pfad("assets", "modelle", "figuren", "koerper", id + ".glb")).Json);
                var clips = g.Json.GetProperty("animations").EnumerateArray().ToDictionary(a => a.GetProperty("name").GetString()!);
                Wahr(clips.Keys.Order().SequenceEqual(["Sitzen", "Stehen"]), id + " Clips " + string.Join(" ", clips.Keys));
                foreach (var (name, clip) in clips)
                {
                    var ziele = new HashSet<string>();
                    foreach (var spur in clip.GetProperty("channels").EnumerateArray())
                    {
                        var ziel = spur.GetProperty("target");
                        var knochen = g.Json.GetProperty("nodes")[ziel.GetProperty("node").GetInt32()].GetProperty("name").GetString()!;
                        Wahr(koerper.Contains(knochen), $"{id} {name}: {knochen} fehlt am Körper");
                        if (ziel.GetProperty("path").GetString() == "rotation") ziele.Add(knochen);
                        var tastung = clip.GetProperty("samplers")[spur.GetProperty("sampler").GetInt32()];
                        var zeit = Werte(g, tastung.GetProperty("input").GetInt32(), out _);
                        Wahr(MathF.Abs(zeit[^1] - laenge[name]) < .001f, $"{id} {name}: Länge {zeit[^1]}");
                        var w = Werte(g, tastung.GetProperty("output").GetInt32(), out var je);
                        var rest = Enumerable.Range(0, je).Max(i => MathF.Abs(w[i] - w[w.Length - je + i]));
                        Wahr(rest < 1e-4f, $"{id} {name}: {knochen} springt am Schleifenende um {rest}");
                    }
                    // Die Finger stellt allein der Handansatz, hier dürfen sie keine Spur haben
                    var soll = koerper.Where(k => !new[] { "thumb_", "index_", "middle_", "ring_", "pinky_" }.Any(k.StartsWith)).ToHashSet();
                    Wahr(ziele.SetEquals(soll), $"{id} {name}: Drehspuren fehlen für {string.Join(" ", soll.Except(ziele))}, zu viel {string.Join(" ", ziele.Except(soll))}");
                }
                // Ohne diese Ortsspuren stünde die Frau 18 mm breiter und griffe in den Rock.
                if (id == "m_w1")
                    foreach (var (name, clip) in clips)
                    {
                        var orte = clip.GetProperty("channels").EnumerateArray().Select(s => s.GetProperty("target")).Where(z => z.GetProperty("path").GetString() == "translation")
                            .Select(z => g.Json.GetProperty("nodes")[z.GetProperty("node").GetInt32()].GetProperty("name").GetString()!).ToHashSet();
                        Wahr(new[] { "pelvis", "upperarm_l", "upperarm_r", "foot_r" }.All(orte.Contains), $"{id} {name}: Ortsspuren {string.Join(" ", orte)}");
                    }
            }
        }),
    };
}
