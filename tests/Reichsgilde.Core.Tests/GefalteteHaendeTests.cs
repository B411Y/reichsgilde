using System.Numerics;
using System.Text;
using System.Text.Json;

/// <summary>
/// Gefaltete Hände der Menschenfrau in Räumen (figuren/bewegungen/m_w1.glb, haende.json): Die Finger beider Hände passen nur dann ohne
/// Durchdringung aufeinander, wenn die rechte Hand in jedem Bild in derselben geprüften Lage auf der linken liegt (tools/modelle/haende/falten.py).
/// </summary>
static class GefalteteHaendeTests
{
    private static string Spiel()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "game", "daten", "haende.json"))) d = d.Parent;
        return Path.Combine(d?.FullName ?? throw new Exception("game/daten/haende.json nicht gefunden"), "game");
    }

    private static (JsonElement Json, byte[] Daten) Glb(string ordner)
    {
        var b = File.ReadAllBytes(Path.Combine(Spiel(), "assets", "modelle", "figuren", ordner, "m_w1.glb"));
        var n = BitConverter.ToInt32(b, 12);
        return (JsonDocument.Parse(Encoding.UTF8.GetString(b, 20, n)).RootElement, b[(20 + n + 8)..]);
    }

    private static float[] Werte((JsonElement Json, byte[] Daten) g, int zugriff)
    {
        var a = g.Json.GetProperty("accessors")[zugriff];
        var v = g.Json.GetProperty("bufferViews")[a.GetProperty("bufferView").GetInt32()];
        int Ab(JsonElement e) => e.TryGetProperty("byteOffset", out var o) ? o.GetInt32() : 0;
        var werte = new float[a.GetProperty("count").GetInt32() * (a.GetProperty("type").GetString() switch { "VEC4" => 4, "VEC3" => 3, _ => 1 })];
        Buffer.BlockCopy(g.Daten, Ab(v) + Ab(a), werte, 0, werte.Length * 4);
        return werte;
    }

    private static float[] Feld(JsonElement k, string name, float[] sonst) =>
        k.TryGetProperty(name, out var f) ? f.EnumerateArray().Select(x => x.GetSingle()).ToArray() : sonst;

    /// <summary>Lage der rechten Hand im Raum der linken je Bild eines Clips: Drehung und Ort (Meter).</summary>
    private static List<(Quaternion Drehung, Vector3 Ort)> Lagen(string clip)
    {
        var koerper = Glb("koerper").Json.GetProperty("nodes").EnumerateArray().ToArray();
        var namen = koerper.Select(k => k.TryGetProperty("name", out var n) ? n.GetString()! : "").ToArray();
        var eltern = new Dictionary<int, int>();
        for (var i = 0; i < koerper.Length; i++)
            if (koerper[i].TryGetProperty("children", out var kinder))
                foreach (var k in kinder.EnumerateArray()) eltern[k.GetInt32()] = i;
        var g = Glb("bewegungen");
        var an = g.Json.GetProperty("animations").EnumerateArray().First(a => a.GetProperty("name").GetString() == clip);
        var spuren = an.GetProperty("channels").EnumerateArray().ToDictionary(
            c => (g.Json.GetProperty("nodes")[c.GetProperty("target").GetProperty("node").GetInt32()].GetProperty("name").GetString()!, c.GetProperty("target").GetProperty("path").GetString()!),
            c => Werte(g, an.GetProperty("samplers")[c.GetProperty("sampler").GetInt32()].GetProperty("output").GetInt32()));
        (Quaternion D, Vector3 O) Welt(string knochen, int bild)
        {
            var (d, o) = (Quaternion.Identity, Vector3.Zero);
            for (var i = Array.IndexOf(namen, knochen); ; i = eltern[i])
            {
                float[] Wert(string pfad, int je, float[] sonst) => spuren.TryGetValue((namen[i], pfad), out var s) ? s[(bild * je)..(bild * je + je)] : Feld(koerper[i], pfad, sonst);
                var q = Wert("rotation", 4, [0, 0, 0, 1]);
                var t = Wert("translation", 3, [0, 0, 0]);
                var dreh = Quaternion.Normalize(new Quaternion(q[0], q[1], q[2], q[3]));
                (d, o) = (Quaternion.Normalize(dreh * d), new Vector3(t[0], t[1], t[2]) + Vector3.Transform(o, dreh));
                if (!eltern.ContainsKey(i)) return (d, o);
            }
        }
        var bilder = spuren[("hand_l", "rotation")].Length / 4;
        return Enumerable.Range(0, bilder).Select(b =>
        {
            var (l, r) = (Welt("hand_l", b), Welt("hand_r", b));
            var zurueck = Quaternion.Conjugate(l.D);
            return (Quaternion.Normalize(zurueck * r.D), Vector3.Transform(r.O - l.O, zurueck));
        }).ToList();
    }

    /// <summary>
    /// Die geprüfte Lage aus tools/modelle/haende/haltungen.json („gefaltet“, im Raum der linken hand.glb), umgerechnet auf die Handknochen
    /// wie Handansatz.cs: links die Achsen der Datei, rechts deren Spiegelbild an der Ruhelage der linken Hand.
    /// </summary>
    private static (Quaternion Drehung, Vector3 Ort) Geprueft()
    {
        var g = JsonDocument.Parse(File.ReadAllText(Path.Combine(Spiel(), "..", "tools", "modelle", "haende", "haltungen.json"))).RootElement.GetProperty("gefaltet");
        var (d, o) = (Feld(g, "drehung", []), Feld(g, "ort", []));
        var daten = JsonDocument.Parse(File.ReadAllText(Path.Combine(Spiel(), "daten", "haende.json"))).RootElement;
        static JsonElement Wert(JsonElement e, string name) => e.EnumerateObject().First(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).Value;
        var massstab = Wert(Wert(Wert(daten, "koerper"), "m_w1"), "massstab").GetSingle();
        static Quaternion Spiegel(Quaternion q) => new(q.X, -q.Y, -q.Z, q.W);
        var achsen = new Quaternion(0, -MathF.Sqrt(.5f), 0, MathF.Sqrt(.5f));
        var rechts = Quaternion.Conjugate(Ruhe("hand_r")) * Spiegel(Ruhe("hand_l")) * Spiegel(achsen);
        var lage = Quaternion.Normalize(new Quaternion(d[0], d[1], d[2], d[3]));
        return (Quaternion.Normalize(achsen * lage * Quaternion.Conjugate(rechts)), Vector3.Transform(new Vector3(o[0], o[1], o[2]) * massstab, achsen));
    }

    /// <summary>Drehung eines Knochens in der Ruhelage des Körpers.</summary>
    private static Quaternion Ruhe(string knochen)
    {
        var alle = Glb("koerper").Json.GetProperty("nodes").EnumerateArray().ToArray();
        var i = Array.FindIndex(alle, k => k.TryGetProperty("name", out var n) && n.GetString() == knochen);
        var d = Quaternion.Identity;
        while (i >= 0)
        {
            var q = Feld(alle[i], "rotation", [0, 0, 0, 1]);
            d = Quaternion.Normalize(new Quaternion(q[0], q[1], q[2], q[3])) * d;
            var kind = i;
            i = Array.FindIndex(alle, k => k.TryGetProperty("children", out var kinder) && kinder.EnumerateArray().Any(x => x.GetInt32() == kind));
        }
        return d;
    }

    private static float Grad(Quaternion a, Quaternion b) => 2 * MathF.Acos(MathF.Min(1, MathF.Abs(Quaternion.Dot(a, b)))) * 180 / MathF.PI;

    private static void Wahr(bool ok, string was) { if (!ok) throw new Exception(was); }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Gefaltete Hände: Die rechte Hand liegt sitzend und stehend in der geprüften Lage aus haltungen.json auf der linken", () =>
        {
            var (sitzt, steht) = (Lagen("Sitzen"), Lagen("Stehen"));
            var soll = Geprueft();
            // Stehen: alles außer dem Nachgreifen um 12 s; Sitzen: bis sich die Hände bei 16 s lösen
            var ruhig = steht.Take(10 * 24).Concat(sitzt.Take(16 * 24)).Append(steht[^1]).Append(sitzt[^1]).ToList();
            var ort = ruhig.Max(x => (x.Ort - soll.Ort).Length()) * 1000;
            var dreh = ruhig.Max(x => Grad(x.Drehung, soll.Drehung));
            Wahr(ort < .5f && dreh < .3f, $"rechte Hand weicht von der geprüften Lage ab um {ort:F2} mm und {dreh:F2} Grad");
            Wahr(steht.Max(x => (x.Ort - soll.Ort).Length()) > .015f, "das Nachgreifen im Stehen fehlt");
            Wahr(sitzt.Max(x => (x.Ort - soll.Ort).Length()) > .1f, "die Hände lösen sich im Sitzen nicht mehr");
        }),
        ("Gefaltete Hände: beide Haltungen stehen in haende.json und die Raumfigur stellt je Hand die richtige", () =>
        {
            var daten = Reichsgilde.Handhaltung.Lies(File.ReadAllText(Path.Combine(Spiel(), "daten", "haende.json")));
            foreach (var h in new[] { "Gefaltet", "Gefaltet oben" }) Wahr(daten.Haltungen.ContainsKey(h), h + " fehlt");
            var code = File.ReadAllText(Path.Combine(Spiel(), "scripts", "Stadtansicht.Raumfiguren.cs"));
            Wahr(code.Contains("Stellen(\"Gefaltet\", seiten: \"l\")") && code.Contains("Stellen(\"Gefaltet oben\", seiten: \"r\")"), "Raumfigur stellt die gefalteten Hände nicht");
        }),
    };
}
