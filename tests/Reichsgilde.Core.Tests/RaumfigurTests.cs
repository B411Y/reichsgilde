using System.Text;
using System.Text.Json;
using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;

/// <summary>Stufe-20-Körper in Räumen: wer ihn trägt, seine Sitzmaße und seine Haltungen (figuren/bewegungen/m_m1.glb).</summary>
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

    private static Raumsitz Sitz() => Raumsitz.Lesen(File.ReadAllText(Pfad("daten", "raumsitz_m_m1.json")));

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
        ("Raumfigur: Menschenmann in der Wohnstube trägt sitzend und stehend den Stufe-20-Körper", () =>
        {
            Pruefe.Gleich("m_m1", RaumfigurWahl.Koerper(true, Volk.Mensch, false, false, "Sitzen"));
            Pruefe.Gleich("m_m1", RaumfigurWahl.Koerper(true, Volk.Mensch, false, false, "Stehen"));
        }),
        ("Raumfigur: Kinder, Frauen, andere Völker, andere Räume und andere Haltungen bleiben wie bisher", () =>
        {
            Wahr(RaumfigurWahl.Koerper(true, Volk.Mensch, false, true, "Sitzen") is null, "Kind");
            Wahr(RaumfigurWahl.Koerper(true, Volk.Mensch, true, false, "Stehen") is null, "Frau");
            foreach (var volk in Enum.GetValues<Volk>().Where(v => v != Volk.Mensch))
                Wahr(RaumfigurWahl.Koerper(true, volk, false, false, "Sitzen") is null, volk.ToString());
            foreach (var haltung in new[] { "Sitzen", "Stehen" }) // Kontor, Rat, Dom und Geleit kennzeichnen ihren Aufruf nicht als Wohnstube
                Wahr(RaumfigurWahl.Koerper(false, Volk.Mensch, false, false, haltung) is null, "anderer Raum " + haltung);
            foreach (var haltung in new[] { "Schreiben", "Ruehren", "Gehen", null })
                Wahr(RaumfigurWahl.Koerper(true, Volk.Mensch, false, false, haltung) is null, "Haltung " + haltung);
        }),
        ("Raumfigur: das Oberhaupt trägt die Hausfarbe", () =>
        {
            var farbe = new Farbwert(.2f, .3f, .6f);
            Pruefe.Gleich<Farbwert?>(farbe, FigurenBaukasten.Tracht("Oberhaupt", false, farbe).Gewand);
        }),
        ("Raumfigur: Sitzmaße passen zur Bank der Wohnstube", () =>
        {
            var s = Sitz();
            Pruefe.Gleich("m_m1", s.Koerper);
            Wahr(MathF.Abs(s.Gesaess - (FigurenBaukasten.Sitzflaeche + .01f)) < .005f, $"Gesäß {s.Gesaess}");
            Pruefe.Gleich(0f, FigurenBaukasten.SitzUrsprung(FigurenBaukasten.Sitzflaeche, s.Gesaess));
            Pruefe.Gleich(0f, s.Vorruecken(.175f)); // Bank 0,35 m tief: Die Waden sind frei, die Figur bleibt in der Mitte
            Wahr(MathF.Abs(s.Vorruecken(.4f) - (.41f - s.Schienbein)) < 1e-5f, "tiefer Sitz");
            // Saum: Bahnen 0 bis 7 rund um die Hüfte, liegt auf der Bank oder hängt vorn über das Knie, nie unter dem Boden.
            Wahr(s.Saum.All(p => p[1] > .1f && p[1] < 1.1f && MathF.Abs(p[0]) < .4f), "Saumlage");
        }),
        ("Raumfigur: unvollständige Sitzmaße werden abgelehnt", () =>
        {
            var text = File.ReadAllText(Pfad("daten", "raumsitz_m_m1.json")).Replace("\"Neigung\"", "\"Neigungen\"");
            try { Raumsitz.Lesen(text); }
            catch (Exception e) when (e is JsonException or InvalidDataException) { return; }
            throw new Exception("angenommen");
        }),
        ("Raumfigur: Sitzen und Stehen treffen alle Knochen des Körpers und schließen als Schleife", () =>
        {
            var g = Glb(Pfad("assets", "modelle", "figuren", "bewegungen", "m_m1.glb"));
            var koerper = Gelenke(Glb(Pfad("assets", "modelle", "figuren", "koerper", "m_m1.glb")).Json);
            var clips = g.Json.GetProperty("animations").EnumerateArray().ToDictionary(a => a.GetProperty("name").GetString()!);
            Wahr(clips.Keys.Order().SequenceEqual(["Sitzen", "Stehen"]), "Clips " + string.Join(" ", clips.Keys));
            foreach (var (name, clip) in clips)
            {
                var ziele = new HashSet<string>();
                foreach (var spur in clip.GetProperty("channels").EnumerateArray())
                {
                    var ziel = spur.GetProperty("target");
                    var knochen = g.Json.GetProperty("nodes")[ziel.GetProperty("node").GetInt32()].GetProperty("name").GetString()!;
                    Wahr(koerper.Contains(knochen), $"{name}: {knochen} fehlt am Körper");
                    if (ziel.GetProperty("path").GetString() == "rotation") ziele.Add(knochen);
                    var tastung = clip.GetProperty("samplers")[spur.GetProperty("sampler").GetInt32()];
                    var zeit = Werte(g, tastung.GetProperty("input").GetInt32(), out _);
                    Wahr(MathF.Abs(zeit[^1] - 5) < .001f, $"{name}: Länge {zeit[^1]}");
                    var w = Werte(g, tastung.GetProperty("output").GetInt32(), out var je);
                    var rest = Enumerable.Range(0, je).Max(i => MathF.Abs(w[i] - w[w.Length - je + i]));
                    Wahr(rest < 1e-4f, $"{name}: {knochen} springt am Schleifenende um {rest}");
                }
                Wahr(ziele.SetEquals(koerper), $"{name}: Drehspuren fehlen für {string.Join(" ", koerper.Except(ziele))}");
            }
        }),
    };
}
