using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json;

/// <summary>
/// Regel für die Hände der acht Stadtkörper: Die Fingerknochen sitzen in den Fingern, und jeder Finger hängt an seinen eigenen Knochen.
/// Geprüft wird an der Form der Haut. Bis zum 27.12.2026 lagen sie bei Menschen und Elben bis zu 6 cm daneben, die Hand riss beim Greifen.
/// </summary>
static class FingerknochenTests
{
    private const float HoechstensDraussen = .005f; // Meter
    private const int MindestensPunkte = 10;        // Hautpunkte je Finger mit mehr als halbem Gewicht
    private static readonly string Ordner = Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "..", "assets", "modelle", "figuren", "koerper");

    private sealed record Haut(Vector3[] Punkte, int[] Ecken, string[] Knochen, Vector3[] Orte, float[][] Gewichte);

    private static Haut Lesen(string pfad)
    {
        var roh = File.ReadAllBytes(pfad);
        int laenge = BitConverter.ToInt32(roh, 12), bin = 28 + laenge;
        using var dokument = JsonDocument.Parse(new ReadOnlyMemory<byte>(roh, 20, laenge));
        var d = dokument.RootElement;
        T[] Feld<T>(int nummer, int breite) where T : unmanaged
        {
            var a = d.GetProperty("accessors")[nummer];
            var v = d.GetProperty("bufferViews")[a.GetProperty("bufferView").GetInt32()];
            int Zahl(JsonElement e, string name) => e.TryGetProperty(name, out var o) ? o.GetInt32() : 0;
            int n = a.GetProperty("count").GetInt32(), gross = Marshal.SizeOf<T>() * breite, schritt = Zahl(v, "byteStride") is > 0 and var s ? s : gross;
            int ab = bin + Zahl(v, "byteOffset") + Zahl(a, "byteOffset");
            var aus = new T[n * breite];
            for (int i = 0; i < n; i++) MemoryMarshal.Cast<byte, T>(roh.AsSpan(ab + i * schritt, gross)).CopyTo(aus.AsSpan(i * breite));
            return aus;
        }
        int[] Ganz(int nummer, int breite) => d.GetProperty("accessors")[nummer].GetProperty("componentType").GetInt32() switch
        {
            5121 => Feld<byte>(nummer, breite).Select(x => (int)x).ToArray(),
            5123 => Feld<ushort>(nummer, breite).Select(x => (int)x).ToArray(),
            _ => Feld<uint>(nummer, breite).Select(x => (int)x).ToArray(),
        };
        var knoten = d.GetProperty("nodes");
        var koerper = knoten.EnumerateArray().First(k => k.TryGetProperty("mesh", out _) && k.GetProperty("name").GetString()!.EndsWith("_Koerper"));
        var bindung = d.GetProperty("skins")[koerper.GetProperty("skin").GetInt32()];
        var namen = bindung.GetProperty("joints").EnumerateArray().Select(j => knoten[j.GetInt32()].GetProperty("name").GetString()!).ToArray();
        var orte = Feld<Matrix4x4>(bindung.GetProperty("inverseBindMatrices").GetInt32(), 1)
            .Select(m => Matrix4x4.Invert(m, out var ruhe) ? ruhe.Translation : throw new Exception("Bindung nicht umkehrbar")).ToArray();
        var punkte = new List<Vector3>();
        var ecken = new List<int>();
        var gewichte = new List<float[]>();
        foreach (var teil in d.GetProperty("meshes")[koerper.GetProperty("mesh").GetInt32()].GetProperty("primitives").EnumerateArray())
        {
            var a = teil.GetProperty("attributes");
            int ab = punkte.Count;
            ecken.AddRange(Ganz(teil.GetProperty("indices").GetInt32(), 1).Select(i => i + ab));
            punkte.AddRange(Feld<Vector3>(a.GetProperty("POSITION").GetInt32(), 1));
            var gelenk = Ganz(a.GetProperty("JOINTS_0").GetInt32(), 4);
            Pruefe.Gleich(5126, d.GetProperty("accessors")[a.GetProperty("WEIGHTS_0").GetInt32()].GetProperty("componentType").GetInt32());
            var anteil = Feld<float>(a.GetProperty("WEIGHTS_0").GetInt32(), 4);
            for (int i = 0; i < gelenk.Length; i += 4)
            {
                var w = new float[namen.Length];
                for (int k = 0; k < 4; k++) w[gelenk[i + k]] += anteil[i + k];
                gewichte.Add(w);
            }
        }
        return new([.. punkte], [.. ecken], namen, orte, [.. gewichte]);
    }

    // Wie oft die Haut den Punkt umschließt: 1 innen, 0 außen (Summe der Raumwinkel aller Dreiecke).
    private static double Umschlossen(Haut h, Vector3 p)
    {
        double summe = 0;
        for (int i = 0; i < h.Ecken.Length; i += 3)
        {
            Vector3 a = h.Punkte[h.Ecken[i]] - p, b = h.Punkte[h.Ecken[i + 1]] - p, c = h.Punkte[h.Ecken[i + 2]] - p;
            float la = a.Length(), lb = b.Length(), lc = c.Length();
            summe += 2 * Math.Atan2(Vector3.Dot(a, Vector3.Cross(b, c)), la * lb * lc + Vector3.Dot(a, b) * lc + Vector3.Dot(b, c) * la + Vector3.Dot(c, a) * lb);
        }
        return Math.Abs(summe / (4 * Math.PI));
    }

    // Abstand zum nächsten Dreieck (Ericson, Real-Time Collision Detection 5.1.5).
    private static float Abstand(Haut h, Vector3 p)
    {
        float best = float.MaxValue;
        for (int i = 0; i < h.Ecken.Length; i += 3)
        {
            Vector3 a = h.Punkte[h.Ecken[i]], b = h.Punkte[h.Ecken[i + 1]], c = h.Punkte[h.Ecken[i + 2]], n = Vector3.Cross(b - a, c - a);
            float weit = Math.Min(Strecke(a, b), Math.Min(Strecke(b, c), Strecke(c, a)));
            if (n.LengthSquared() > 1e-18f && Vector3.Dot(Vector3.Cross(b - a, p - a), n) >= 0 && Vector3.Dot(Vector3.Cross(c - b, p - b), n) >= 0 && Vector3.Dot(Vector3.Cross(a - c, p - c), n) >= 0)
                weit = Math.Abs(Vector3.Dot(p - a, Vector3.Normalize(n)));
            best = Math.Min(best, weit);
        }
        return best;

        float Strecke(Vector3 von, Vector3 bis)
        {
            var s = bis - von;
            float t = s.LengthSquared() > 1e-18f ? Math.Clamp(Vector3.Dot(p - von, s) / s.LengthSquared(), 0, 1) : 0;
            return Vector3.Distance(p, von + t * s);
        }
    }

    public static IEnumerable<(string, Action)> Alle() =>
        new[] { "m_m1", "m_w1", "z_m1", "z_w1", "e_m1", "e_w1", "h_m1", "h_w1" }.Select(id => ($"Fingerknochen: {id} hat sie in den Fingern, und jeder Finger hängt an seinen eigenen", (Action)(() =>
        {
            var h = Lesen(Path.Combine(Ordner, id + ".glb"));
            foreach (string finger in new[] { "thumb", "index", "middle", "ring", "pinky" })
                foreach (string seite in new[] { "_l", "_r" })
                {
                    var glieder = Enumerable.Range(0, h.Knochen.Length).Where(i => h.Knochen[i].StartsWith(finger + "_") && h.Knochen[i].EndsWith(seite)).ToArray();
                    Pruefe.Gleich(4, glieder.Length);
                    foreach (int i in glieder)
                    {
                        float draussen = Umschlossen(h, h.Orte[i]) > .5 ? 0 : Abstand(h, h.Orte[i]);
                        Pruefe.Wahr(draussen <= HoechstensDraussen, $"{id}: {h.Knochen[i]} liegt {draussen * 1000:F0} mm außerhalb der Haut");
                    }
                    int eigene = h.Gewichte.Count(w => glieder.Sum(i => w[i]) > .5f);
                    Pruefe.Wahr(eigene >= MindestensPunkte, $"{id}: Finger {finger}{seite} hat nur {eigene} eigene Hautpunkte, er hängt an fremden Knochen");
                }
        }))).ToArray();
}
