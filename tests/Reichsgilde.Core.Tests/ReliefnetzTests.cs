using System.Numerics;
using System.Text.Json;
using System.Runtime.InteropServices;
using Reichsgilde;

/// <summary>Zerlegung von Wand und Boden (Reliefnetz.cs), am echten Netz der Schmiede Stufe 1 geprüft.</summary>
static class ReliefnetzTests
{
    // Blickpunkte Blick_Werk_* aus der Datei
    static readonly Vector3[] Blicke = [new(-2.55f, 2.9f, 4.55f), new(-1.25f, 2.8f, 3.95f), new(-0.35f, 2.9f, 0.45f), new(-3.55f, 2.9f, 2.05f), new(-2.35f, 2.9f, 0.25f)];

    static (Reliefnetz Netz, List<Vector3[]>[] Dreiecke) Schmiede()
    {
        var roh = File.ReadAllBytes(Path.Combine(Spiel(), "assets", "modelle", "gebaeude", "neubau", "schmied_s1_flach.glb"));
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
        List<Vector3[]>[] dreiecke = [new(), new()];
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
                int schicht = regel == Innenflaeche.Stein ? 0 : 1;
                netz.Dazu(orte, Lesen<Vector3>(at.GetProperty("NORMAL").GetInt32()), Lesen<Vector2>(at.GetProperty("TEXCOORD_0").GetInt32()), index, schicht, Blicke);
                dreiecke[schicht].AddRange(index.Chunk(3).Select(d => d.Select(e => orte[e]).ToArray()));
            }
        }
        foreach (int _ in netz.Bauen()) { }
        return (netz, dreiecke);
    }

    static List<Vector3[]> Dreiecke(Reliefnetz.Teil t) => t.Index.Chunk(3).Select(d => d.Select(e => t.Ecken[e].Ort).ToArray()).ToList();

    static Vector3 Normale(Vector3[] d) => Vector3.Cross(d[1] - d[0], d[2] - d[0]);

    static bool Deckt(Vector3[] d, Vector3 p)
    {
        var n = Normale(d);
        if (Math.Abs(Vector3.Dot(p - d[0], Vector3.Normalize(n))) > 0.001f) return false;
        for (int i = 0; i < 3; i++)
            if (Vector3.Dot(Vector3.Cross(d[(i + 1) % 3] - d[i], p - d[i]), n) < 0) return false;
        return true;
    }

    static void Nahe(float soll, float ist, float spiel, string text) => Pruefe.Wahr(Math.Abs(soll - ist) <= spiel, $"{text}: erwartet {soll}, ist {ist}");

    static string Spiel()
    {
        var ordner = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(ordner, "game", "assets"))) ordner = Path.GetDirectoryName(ordner.TrimEnd('/', '\\')) ?? throw new DirectoryNotFoundException("game/assets");
        return Path.Combine(ordner, "game");
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Reliefnetz: deckt Wand, Boden und Esse genau einmal, Fenster und Tor bleiben an ihrer Stelle offen", () =>
        {
            var (netz, alt) = Schmiede();
            int summe = 0;
            for (int s = 0; s < 2; s++)
            {
                var neu = Dreiecke(netz.Fertig(s)!);
                summe += neu.Count;
                foreach (var d in neu) Pruefe.Wahr(Normale(d).Length() > 1e-9f, "Dreieck ohne Fläche");
                Nahe(alt[s].Sum(d => Normale(d).Length()), neu.Sum(d => Normale(d).Length()), 0.05f, "doppelte Fläche");
                // Raster von Punkten auf jeder alten Ebene samt ihren Löchern: gleich oft gedeckt wie vorher
                foreach (var ebene in alt[s].GroupBy(d => { var n = Vector3.Normalize(Normale(d)); return ((int)MathF.Round(n.X * 20), (int)MathF.Round(n.Y * 20), (int)MathF.Round(n.Z * 20), (int)MathF.Round(Vector3.Dot(n, d[0]) * 500)); }))
                {
                    var n = Vector3.Normalize(Normale(ebene.First()));
                    var u = Vector3.Normalize(Vector3.Cross(Math.Abs(n.Y) > 0.7f ? Vector3.UnitZ : Vector3.UnitY, n));
                    var v = Vector3.Cross(n, u);
                    var ecken = ebene.SelectMany(d => d).ToList();
                    float d0 = Vector3.Dot(n, ecken[0]), u0 = ecken.Min(p => Vector3.Dot(u, p)), u1 = ecken.Max(p => Vector3.Dot(u, p)), v0 = ecken.Min(p => Vector3.Dot(v, p)), v1 = ecken.Max(p => Vector3.Dot(v, p));
                    var hier = neu.Where(d => Math.Abs(Vector3.Dot(Vector3.Normalize(Normale(d)), n)) > 0.999f && Math.Abs(Vector3.Dot(n, d[0]) - d0) < 0.001f).ToList();
                    var frueher = alt[s].Where(d => Math.Abs(Vector3.Dot(Vector3.Normalize(Normale(d)), n)) > 0.999f && Math.Abs(Vector3.Dot(n, d[0]) - d0) < 0.001f).ToList();
                    for (float x = u0 + 0.0371f; x < u1; x += 0.0913f)
                        for (float y = v0 + 0.0417f; y < v1; y += 0.0877f)
                        {
                            var p = n * d0 + u * x + v * y;
                            Pruefe.Gleich(frueher.Any(d => Deckt(d, p)), hier.Any(d => Deckt(d, p)), $"Deckung bei {p}");
                        }
                }
            }
            Pruefe.Wahr(summe < 12000, $"{summe} Dreiecke im ganzen Raum");
        }),
        ("Reliefnetz: keine T-Kante, auch nicht zwischen zwei Ebenen", () =>
        {
            var (netz, _) = Schmiede();
            for (int s = 0; s < 2; s++)
            {
                var teil = netz.Fertig(s)!;
                var punkte = teil.Ecken.Select(e => e.Ort).Distinct().OrderBy(p => p.X).ToArray();
                var x = punkte.Select(p => p.X).ToArray();
                var alle = Dreiecke(teil);
                foreach (var d in alle)
                    for (int k = 0; k < 3; k++)
                    {
                        Vector3 a = d[k], b = d[(k + 1) % 3], r = Vector3.Normalize(b - a);
                        float laenge = Vector3.Distance(a, b);
                        int i = Array.BinarySearch(x, Math.Min(a.X, b.X) - 0.0002f);
                        for (i = i < 0 ? ~i : i; i < x.Length && x[i] <= Math.Max(a.X, b.X) + 0.0002f; i++)
                        {
                            float t = Vector3.Dot(punkte[i] - a, r);
                            if (t > 0.0005f && t < laenge - 0.0005f && Vector3.DistanceSquared(punkte[i], a + r * t) < 4e-8f
                                && !alle.Any(e => e.Contains(a) && e.Contains(b) && e.Contains(punkte[i]))) // ein sehr schmales Dreieck füllt die Stelle: keine Lücke
                                throw new Exception($"Punkt {punkte[i]} liegt mitten auf der Kante {a} bis {b}");
                        }
                    }
            }
        }),
        ("Reliefnetz: Textur liegt wie im Modell, das Relief läuft zum Rand hin aus, Dreiecke im Uhrzeigersinn", () =>
        {
            var (netz, _) = Schmiede();
            Nahe(1.75f, netz.Kachel(0), 0.001f, "Kachel Stein");
            Nahe(1.74f, netz.Kachel(1), 0.001f, "Kachel Pflaster");
            for (int s = 0; s < 2; s++)
                foreach (var d in netz.Fertig(s)!.Index.Chunk(3).Select(d => d.Select(e => netz.Fertig(s)!.Ecken[e]).ToArray()))
                    Pruefe.Wahr(Vector3.Dot(Normale(d.Select(e => e.Ort).ToArray()), d[0].Normale) < 0, "Uhrzeigersinn");
            var boden = netz.Fertig(1)!.Ecken.Where(e => e.Normale.Y > 0.9f).ToList();
            foreach (var e in boden)
            {
                Nahe(e.Ort.X * 0.574713f + 1.4655f, e.Uv.X, 0.001f, "U");
                Nahe(e.Ort.Z * 0.574713f + 0.1667f, e.Uv.Y, 0.001f, "V");
                float rand = Math.Min(Math.Min(e.Ort.X + 7.055f, 1.955f - e.Ort.X), Math.Min(e.Ort.Z + 1.805f, 4.705f - e.Ort.Z));
                Nahe(Math.Clamp(rand / Reliefnetz.Rand, 0, 1), e.Gewicht, 0.01f, $"Gewicht bei {e.Ort}");
                Pruefe.Gleich(new Vector4(1, 0, 0, 1), e.Tangente);
            }
            Pruefe.Wahr(boden.Any(e => e.Gewicht == 1) && netz.Fertig(0)!.Ecken.Count(e => e.Gewicht == 1) > 100, "volle Tiefe in der Mitte");
            Pruefe.Wahr(netz.Fertig(1)!.Ecken.Where(e => e.Normale.Y < -0.9f).All(e => e.Gewicht == 0), "Unterseite ohne Relief");
        }),
        ("Innenrelief: Shader rechnet die Tiefe wie Innenflaeche.Hub, das Netz bleibt fest", () =>
        {
            var code = File.ReadAllText(Path.Combine(Spiel(), "assets", "shader", "oberflaeche.gdshader"));
            Pruefe.Wahr(code.Contains("return clamp((innen_oben - hoehe) / innen_oben, 0.0, 1.0);"), "innen_tiefe");
            Pruefe.Wahr(code.Contains("(rel_tiefe[bib] * innen_oben / innen_kachel * weit)"), "Meter");
        }),
        ("Innenrelief: Fugen 13,3 mm tief im Boden und 26,3 mm in der Wand, mit den Tiefen der Bibliothek", () =>
        {
            using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(Spiel(), "daten", "materialbibliothek.json")));
            float Tiefe(string name) => json.RootElement.GetProperty("relief").GetProperty("schichten").EnumerateArray()
                .First(s => s.GetProperty("name").GetString() == name).GetProperty("tiefe").GetSingle();
            foreach (var (stoff, soll) in new[] { (Innenflaeche.Pflaster, -0.0133f), (Innenflaeche.Stein, -0.02625f) })
            {
                float t = Tiefe(stoff.Schicht);
                Nahe(soll, Innenflaeche.Hub(0, stoff.Oben, t), 0.00001f, stoff.Schicht + " tiefster Punkt");
                Nahe(soll / 2, Innenflaeche.Hub(stoff.Oben / 2, stoff.Oben, t), 0.00001f, stoff.Schicht + " halbe Höhe");
                Pruefe.Gleich(0f, Innenflaeche.Hub(1, stoff.Oben, t));
            }
        }),
        ("Stoffspeicher: Shader-Stoffe werden nie als Schlüssel gemerkt, wiederholtes Betreten häuft nichts an", () =>
        {
            var speicher = new Dictionary<object, object?>();
            for (int besuch = 0; besuch < 50; besuch++)
                foreach (bool grundstoff in new[] { false, false, true })
                    if (Wetterbild.Merken(grundstoff, erzeugt: false, bild: false, merkmal: false)) speicher[grundstoff ? "Glut" : new object()] = null;
            Pruefe.Gleich(1, speicher.Count);
            Pruefe.Wahr(Wetterbild.Merken(true, true, true, false), "abgeleiteter Stoff bleibt gemerkt");
            Pruefe.Wahr(!Wetterbild.Merken(true, false, true, false), "Bild ohne Merkmal wie bisher nicht");
            Pruefe.Wahr(Wetterbild.Merken(true, false, true, true), "Bild mit Merkmal");
            var code = File.ReadAllText(Path.Combine(Spiel(), "scripts", "Oberflaechendetails.cs"));
            Pruefe.Wahr(code.Contains("if (Wetterbild.Merken(quelle is BaseMaterial3D,"), "Ableiten benutzt die Regel");
        }),
    };
}
