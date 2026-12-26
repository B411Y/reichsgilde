using System.Numerics;
using System.Text.Json;
using System.Runtime.InteropServices;
using Reichsgilde;

/// <summary>Zerlegung von Wand und Boden (Reliefnetz.cs), am echten Netz der Schmiede Stufe 1 geprüft.</summary>
static class ReliefnetzTests
{
    // Blickpunkte Blick_Werk_* aus der Datei
    static readonly Vector3[] Blicke = [new(-2.55f, 2.9f, 4.55f), new(-1.25f, 2.8f, 3.95f), new(-0.35f, 2.9f, 0.45f), new(-3.55f, 2.9f, 2.05f), new(-2.35f, 2.9f, 0.25f)];

    static (Reliefnetz Netz, float Flaeche) Schmiede()
    {
        var ordner = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(ordner, "game", "assets"))) ordner = Path.GetDirectoryName(ordner.TrimEnd('/', '\\')) ?? throw new DirectoryNotFoundException("game/assets");
        var roh = File.ReadAllBytes(Path.Combine(ordner, "game", "assets", "modelle", "gebaeude", "neubau", "schmied_s1_flach.glb"));
        int laenge = BitConverter.ToInt32(roh, 12);
        using var json = JsonDocument.Parse(roh.AsMemory(20, laenge));
        var g = json.RootElement;
        T[] Lesen<T>(int nr) where T : struct
        {
            var a = g.GetProperty("accessors")[nr];
            var v = g.GetProperty("bufferViews")[a.GetProperty("bufferView").GetInt32()];
            int von = 28 + laenge + (v.TryGetProperty("byteOffset", out var o) ? o.GetInt32() : 0) + (a.TryGetProperty("byteOffset", out var p) ? p.GetInt32() : 0);
            return MemoryMarshal.Cast<byte, T>(roh.AsSpan(von, a.GetProperty("count").GetInt32() * Marshal.SizeOf<T>())).ToArray();
        }
        var netz = new Reliefnetz();
        float summe = 0;
        foreach (var knoten in g.GetProperty("nodes").EnumerateArray())
        {
            if (!knoten.TryGetProperty("mesh", out var m)) continue;
            foreach (var f in g.GetProperty("meshes")[m.GetInt32()].GetProperty("primitives").EnumerateArray())
            {
                var stoff = g.GetProperty("materials")[f.GetProperty("material").GetInt32()].GetProperty("name").GetString()!;
                if (Innenflaeche.Stoff(Schmiedmodell.Eins, knoten.GetProperty("name").GetString()!, stoff) is not { } regel) continue;
                var at = f.GetProperty("attributes");
                var orte = Lesen<Vector3>(at.GetProperty("POSITION").GetInt32());
                int ind = f.GetProperty("indices").GetInt32();
                var index = g.GetProperty("accessors")[ind].GetProperty("componentType").GetInt32() == 5123
                    ? Lesen<ushort>(ind).Select(i => (int)i).ToArray() : Lesen<uint>(ind).Select(i => (int)i).ToArray();
                var da = netz.Dazu(orte, Lesen<Vector3>(at.GetProperty("NORMAL").GetInt32()), Lesen<Vector2>(at.GetProperty("TEXCOORD_0").GetInt32()),
                    index, regel == Innenflaeche.Stein ? 0 : 1, Blicke);
                for (int i = 0; i < da.Length; i++)
                    if (da[i]) summe += Vector3.Cross(orte[index[3 * i + 1]] - orte[index[3 * i]], orte[index[3 * i + 2]] - orte[index[3 * i]]).Length() / 2;
            }
        }
        netz.Fertig();
        return (netz, summe);
    }

    static float Flaeche(Reliefnetz.Teil t)
    {
        float summe = 0;
        for (int i = 0; i < t.Index.Count; i += 3)
        {
            Vector3 a = t.Ecken[t.Index[i]].Ort, n = Vector3.Cross(t.Ecken[t.Index[i + 1]].Ort - a, t.Ecken[t.Index[i + 2]].Ort - a);
            Pruefe.Wahr(Vector3.Dot(n, t.Ecken[t.Index[i]].Normale) <= 1e-7f, "Dreiecke laufen von vorn gesehen im Uhrzeigersinn");
            summe += n.Length() / 2;
        }
        return summe;
    }

    static void Nahe(float soll, float ist, float spiel, string text) => Pruefe.Wahr(Math.Abs(soll - ist) <= spiel, $"{text}: erwartet {soll}, ist {ist}");

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Reliefnetz: Schmiede Stufe 1 bleibt ohne Lücken und Doppelungen, Fenster und Tor bleiben offen", () =>
        {
            var (netz, soll) = Schmiede();
            var leer = new HashSet<Reliefnetz.Stueck>();
            int dreiecke = 0;
            float ist = 0;
            for (int s = 0; s < 2; s++) { var t = netz.Bauen(s, leer); ist += Flaeche(t); dreiecke += t.Index.Count / 3; }
            Nahe(soll, ist, soll * 0.0005f, "Fläche flach");
            Pruefe.Wahr(soll > 150 && dreiecke < 12000, $"{soll} m², {dreiecke} Dreiecke");
            foreach (var stueck in netz.Stuecke) Nahe(Flaeche(stueck.Netz(false)), Flaeche(stueck.Netz(true)), 0.0002f, $"Block bei {stueck.Mitte}");
        }),
        ("Reliefnetz: Textur liegt wie im Modell, das Relief läuft zum Rand hin aus", () =>
        {
            var (netz, _) = Schmiede();
            var boden = netz.Stuecke.Where(s => s.Schicht == 1).ToList();
            Pruefe.Gleich(1, boden.Select(s => s.Mitte.Y).Distinct().Count());
            Nahe(1.74f, boden[0].Kachel, 0.001f, "Kachel Pflaster");
            Nahe(1.75f, netz.Stuecke.First(s => s.Schicht == 0).Kachel, 0.001f, "Kachel Stein");
            foreach (bool fein in new[] { false, true })
                foreach (var e in boden.SelectMany(s => s.Netz(fein).Ecken))
                {
                    Nahe(e.Ort.X * 0.574713f + 1.4655f, e.Uv.X, 0.001f, "U");
                    Nahe(e.Ort.Z * 0.574713f + 0.1667f, e.Uv.Y, 0.001f, "V");
                    float rand = Math.Min(Math.Min(e.Ort.X + 7.055f, 1.955f - e.Ort.X), Math.Min(e.Ort.Z + 1.805f, 4.705f - e.Ort.Z));
                    if (rand < 0.03f) Pruefe.Gleich(0f, e.Gewicht);
                    if (rand > 0.12f) Pruefe.Gleich(1f, e.Gewicht);
                    Pruefe.Gleich(new Vector4(1, 0, 0, 1), e.Tangente);
                }
        }),
        ("Reliefnetz: höchstens 24.000 feine Dreiecke, und am ersten flachen Block ist die Verschiebung null", () =>
        {
            var (netz, _) = Schmiede();
            foreach (var auge in Blicke.Append(new(-0.6f, 1.81f, 3.6f)).Append(new(-1.2f, 1.2f, -1.35f)))
            {
                var fein = netz.Waehlen(auge, Innenrelief.Fern, 0.25f, 12000, _ => true, out float fern);
                Pruefe.Wahr(fein.Count is > 0 and <= 30, $"{fein.Count} Blöcke");
                Pruefe.Wahr(fern <= Innenrelief.Fern, "Reichweite");
                foreach (var s in netz.Stuecke.Where(s => !fein.Contains(s) && s.Zugewandt(auge)))
                    Pruefe.Wahr(fern <= 0.011f || s.Abstand(auge) >= fern + 0.249f, $"flacher Block in {s.Abstand(auge)} m, Verschiebung bis {fern} m");
            }
        }),
        ("Innenrelief: Shader rechnet die Tiefe wie Innenflaeche.Hub", () =>
        {
            var ordner = AppContext.BaseDirectory;
            while (!Directory.Exists(Path.Combine(ordner, "game", "assets"))) ordner = Path.GetDirectoryName(ordner.TrimEnd('/', '\\'))!;
            var code = File.ReadAllText(Path.Combine(ordner, "game", "assets", "shader", "oberflaeche.gdshader"));
            Pruefe.Wahr(code.Contains("return clamp((innen_oben - hoehe) / innen_oben, 0.0, 1.0);"), "innen_tiefe");
            Pruefe.Wahr(code.Contains("VERTEX -= NORMAL * innen_tiefe(hoehe) * innen_oben * rel_tiefe[bib] * innen_netz;"), "Verschiebung nur nach unten");
        }),
    };
}
