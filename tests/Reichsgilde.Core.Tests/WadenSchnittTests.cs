using System.Numerics;
using System.Text.Json;
using Reichsgilde;

/// <summary>
/// Der Beinverband teilt die Wade des Arbeitsmodells quer (WadenSchnitt.cs). Geprüft wird am fertigen Netz und ohne Kenntnis der Schnittregel: Jede Kante,
/// an der nur ein Dreieck hängt, muss schon vorher offen gewesen sein. Sonst reißt die Hose beim Beugen auf.
/// </summary>
static class WadenSchnittTests
{
    sealed record Netz(Vector3[] Ort, int[] Ecken, int[] Knochen, float[] Gewicht, Matrix4x4[] Bindung, string[] Gelenke);

    static readonly Lazy<Dictionary<string, Netz>> Figuren = new(Lesen);

    static Dictionary<string, Netz> Lesen()
    {
        var b = File.ReadAllBytes(Path.Combine(Directory.GetParent(Datenpfad.Wirtschaft())!.Parent!.FullName, "assets", "modelle", "figuren", "probe", "passant_probe.glb"));
        var laenge = BitConverter.ToInt32(b, 12);
        using var kopf = JsonDocument.Parse(b.AsMemory(20, laenge));
        var d = kopf.RootElement;
        var daten = 20 + laenge + 8;
        int Zahl(JsonElement e, string name) => e.TryGetProperty(name, out var w) ? w.GetInt32() : 0;
        (int Ab, int Anzahl, int Art) Feld(int nummer)
        {
            var feld = d.GetProperty("accessors")[nummer];
            var sicht = d.GetProperty("bufferViews")[feld.GetProperty("bufferView").GetInt32()];
            Pruefe.Gleich(false, sicht.TryGetProperty("byteStride", out _) || feld.TryGetProperty("sparse", out _), "dicht gepackt");
            return (daten + Zahl(sicht, "byteOffset") + Zahl(feld, "byteOffset"), feld.GetProperty("count").GetInt32(), feld.GetProperty("componentType").GetInt32());
        }
        float[] Komma(int nummer, int breite)
        {
            var (ab, n, art) = Feld(nummer);
            Pruefe.Gleich(5126, art);
            return Enumerable.Range(0, n * breite).Select(i => BitConverter.ToSingle(b, ab + i * 4)).ToArray();
        }
        int[] Ganz(int nummer, int breite)
        {
            var (ab, n, art) = Feld(nummer);
            return Enumerable.Range(0, n * breite).Select(i => art switch { 5121 => b[ab + i], 5123 => BitConverter.ToUInt16(b, ab + i * 2), _ => BitConverter.ToInt32(b, ab + i * 4) }).ToArray();
        }
        var knoten = d.GetProperty("nodes").EnumerateArray().ToArray();
        var haut = d.GetProperty("skins")[0];
        var m = Komma(haut.GetProperty("inverseBindMatrices").GetInt32(), 16);
        var bindung = m.Chunk(16).Select(w => new Matrix4x4(w[0], w[1], w[2], w[3], w[4], w[5], w[6], w[7], w[8], w[9], w[10], w[11], w[12], w[13], w[14], w[15])).ToArray();
        var gelenke = haut.GetProperty("joints").EnumerateArray().Select(j => knoten[j.GetInt32()].GetProperty("name").GetString()!).ToArray();
        var alle = new Dictionary<string, Netz>();
        foreach (var name in new[] { "Nah_cotte", "Nah_gugel" })
        {
            var teile = d.GetProperty("meshes")[knoten.Single(k => k.GetProperty("name").GetString() == name).GetProperty("mesh").GetInt32()].GetProperty("primitives");
            Pruefe.Gleich(1, teile.GetArrayLength(), name);
            var werte = teile[0].GetProperty("attributes");
            var ort = Komma(werte.GetProperty("POSITION").GetInt32(), 3).Chunk(3).Select(p => new Vector3(p[0], p[1], p[2])).ToArray();
            alle[name] = new Netz(ort, Ganz(teile[0].GetProperty("indices").GetInt32(), 1), Ganz(werte.GetProperty("JOINTS_0").GetInt32(), 4), Komma(werte.GetProperty("WEIGHTS_0").GetInt32(), 4), bindung, gelenke);
        }
        return alle;
    }

    static Wadenflaeche Flaeche(Netz n, string seite)
    {
        int bind = Array.IndexOf(n.Gelenke, seite + "LowerLeg"), fuss = Array.IndexOf(n.Gelenke, seite + "Foot");
        Matrix4x4.Invert(n.Bindung[fuss], out var fussLage);
        var laenge = Vector3.Transform(fussLage.Translation, n.Bindung[bind]).Y;
        return new Wadenflaeche(n.Ort, n.Ecken, n.Ort.Select(p => Vector3.Transform(p, n.Bindung[bind]).Y / laenge).ToArray(),
            Enumerable.Range(0, n.Ort.Length).Select(v => Enumerable.Range(v * 4, 4).Where(k => n.Knochen[k] == bind).Sum(k => n.Gewicht[k])).ToArray());
    }

    static Vector3[] Orte(Vector3[] alt, List<Dictionary<int, float>> misch) =>
        alt.Concat(misch.Select(m => m.Aggregate(Vector3.Zero, (o, k) => o + alt[k.Key] * k.Value))).ToArray();

    /// <summary>Kanten, an denen genau ein Dreieck hängt. Punkte gleicher Lage (auf 10 µm) gelten als einer, sonst zählte jede Texturnaht als offen.</summary>
    static List<(Vector3 A, Vector3 B)> Offen(Vector3[] ort, IReadOnlyList<int> ecken)
    {
        var zellen = new Dictionary<(int, int, int), List<int>>();
        var gleich = new int[ort.Length];
        for (var v = 0; v < ort.Length; v++)
        {
            int x = (int)MathF.Floor(ort[v].X * 1000), y = (int)MathF.Floor(ort[v].Y * 1000), z = (int)MathF.Floor(ort[v].Z * 1000);
            gleich[v] = v;
            for (var i = 0; i < 27 && gleich[v] == v; i++)
                if (zellen.TryGetValue((x + i % 3 - 1, y + i / 3 % 3 - 1, z + i / 9 - 1), out var da))
                    foreach (var w in da) if (Vector3.Distance(ort[v], ort[w]) < 1e-5f) { gleich[v] = w; break; }
            if (gleich[v] != v) continue;
            if (!zellen.TryGetValue((x, y, z), out var liste)) zellen[(x, y, z)] = liste = new();
            liste.Add(v);
        }
        var anzahl = new Dictionary<(int, int), int>();
        for (var t = 0; t + 2 < ecken.Count; t += 3)
            for (var e = 0; e < 3; e++)
            {
                int a = gleich[ecken[t + e]], b = gleich[ecken[t + (e + 1) % 3]];
                if (a == b) continue;
                var k = (Math.Min(a, b), Math.Max(a, b));
                anzahl[k] = anzahl.GetValueOrDefault(k) + 1;
            }
        return anzahl.Where(k => k.Value == 1).Select(k => (ort[k.Key.Item1], ort[k.Key.Item2])).ToList();
    }

    static bool Liegt(Vector3 p, (Vector3 A, Vector3 B) k)
    {
        var r = k.B - k.A;
        var u = Math.Clamp(Vector3.Dot(p - k.A, r) / r.LengthSquared(), 0, 1);
        return Vector3.Distance(p, k.A + r * u) < 2e-5f;
    }

    /// <summary>Offene Kanten des geteilten Netzes, die auf keiner vorher offenen Kante liegen.</summary>
    static int Risse(Vector3[] vorherOrt, int[] vorher, Vector3[] ort, IReadOnlyList<int> ecken)
    {
        var offen = Offen(vorherOrt, vorher);
        return Offen(ort, ecken).Count(k => !offen.Any(o => Liegt(k.A, o) && Liegt(k.B, o)));
    }

    static Vector3 Normale(Vector3[] o, IReadOnlyList<int> e, int t) => Vector3.Cross(o[e[t + 1]] - o[e[t]], o[e[t + 2]] - o[e[t]]);

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Beinverband: die geteilte Wade hat keinen Riss zum Nachbarn (Cotte und Gugel, beide Beine)", () =>
        {
            foreach (var (name, n) in Figuren.Value)
                foreach (var seite in new[] { "Left", "Right" })
                {
                    var t = WadenSchnitt.Teilen(new[] { Flaeche(n, seite) })[0];
                    var ort = Orte(n.Ort, t.Misch);
                    if (t.Dreiecke.Count < n.Ecken.Length + 300) throw new Exception($"{name} {seite}: kaum geteilt ({t.Dreiecke.Count / 3} statt {n.Ecken.Length / 3} Dreiecke)");
                    Pruefe.Gleich(0, Risse(n.Ort, n.Ecken, ort, t.Dreiecke), $"{name} {seite}: Risse");
                    var flaeche = Enumerable.Range(0, n.Ecken.Length / 3).Sum(i => (double)Normale(n.Ort, n.Ecken, i * 3).Length());
                    var danach = Enumerable.Range(0, t.Dreiecke.Count / 3).Sum(i => (double)Normale(ort, t.Dreiecke, i * 3).Length());
                    Pruefe.Ungefaehr(flaeche, danach, 1e-5);
                }
        }),
        ("Beinverband: Punkte gleicher Lage hängen auf beiden Seiten einer geteilten Kante gleich am Knochen", () =>
        {
            foreach (var (name, n) in Figuren.Value)
                foreach (var seite in new[] { "Left", "Right" })
                {
                    var f = Flaeche(n, seite);
                    var t = WadenSchnitt.Teilen(new[] { f })[0];
                    var ort = Orte(n.Ort, t.Misch);
                    var werte = t.Misch.Select(m => (Anteil: m.Sum(k => f.Anteil[k.Key] * k.Value), Fest: WadenSchnitt.Fest(m.Sum(k => f.Hoehe[k.Key] * k.Value)))).ToArray();
                    for (var i = 0; i < werte.Length; i++)
                        for (var j = i + 1; j < werte.Length; j++)
                            if (Vector3.Distance(ort[n.Ort.Length + i], ort[n.Ort.Length + j]) < 1e-5f
                                && (Math.Abs(werte[i].Anteil - werte[j].Anteil) > 1e-3f || Math.Abs(werte[i].Fest - werte[j].Fest) > 1e-3f))
                                throw new Exception($"{name} {seite}: {werte[i]} gegen {werte[j]} bei {ort[n.Ort.Length + i]}");
                }
        }),
        ("Beinverband: Nachbar hinter einer Texturnaht bekommt die Punkte der Kante, Umlaufsinn bleibt", () =>
        {
            // Links ein Wadendreieck, rechts der Nachbar mit eigenen Punktnummern (Naht) und einer Ecke, die nicht am Unterschenkel hängt.
            Vector3 a = new(0, 0, 0), b = new(0, -1, 0), c = new(-1, -.5f, 0), e = new(1, -.3f, 0);
            var ort = new[] { a, b, c, a, b, e };
            var f = new Wadenflaeche(ort, new[] { 0, 2, 1, 3, 4, 5 }, ort.Select(p => -p.Y).ToArray(), new[] { 1f, 1, 1, 1, 1, 0 });
            var t = WadenSchnitt.Teilen(new[] { f })[0];
            Pruefe.Gleich(0, Risse(ort, f.Ecken, Orte(ort, t.Misch), t.Dreiecke), "Risse");
            for (var i = 0; i < t.Dreiecke.Count; i += 3)
                if (Normale(Orte(ort, t.Misch), t.Dreiecke, i).Z <= 0) throw new Exception("Dreieck umgeklappt");
            // Gegenprobe: Bleibt der Nachbar ungeteilt, meldet die Prüfung den Riss.
            var ohne = t.Dreiecke.Chunk(3).Where(d => !d.Contains(5)).SelectMany(d => d).Concat(new[] { 3, 4, 5 }).ToList();
            if (Risse(ort, f.Ecken, Orte(ort, t.Misch), ohne) == 0) throw new Exception("Gegenprobe findet den Riss nicht");
        }),
    };
}
