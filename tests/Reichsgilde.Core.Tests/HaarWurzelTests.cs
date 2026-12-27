using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json;

/// <summary>
/// Jede Haarwurzel steht in der Datei zweimal: als Ort im Raum und als Stelle auf der Kopfhaut (UV). Passen beide nicht zusammen, zieht das Einpassen nur den
/// Anfang der Strähne um und sie läuft quer durch den Kopf (em07, 27.12.2026: 127 mm).
/// </summary>
static class HaarWurzelTests
{
    private const float Grenze = .001f;     // gemessen höchstens 0,44 mm (zw07)

    public static IEnumerable<(string, Action)> Alle() =>
    [
        ("Haarwurzeln: jede Wurzel liegt an ihrem UV-Ort (alle Frisuren)", () =>
        {
            string daten = Path.GetDirectoryName(Datenpfad.Wirtschaft())!;
            using var katalog = JsonDocument.Parse(File.ReadAllText(Path.Combine(daten, "haar_frisuren.json")));
            var gesehen = new HashSet<string>();
            var fehler = new List<string>();
            foreach (var kopf in katalog.RootElement.GetProperty("koepfe").EnumerateObject())
            {
                string ordner = kopf.Value.GetProperty("ordner").GetString()!.Replace("res://", daten + "/../");
                // Für den ersten Kopf der Reihe ist die Form gebaut, die anderen passt HaarAnpassung ein
                var neu = kopf.Value.GetProperty("unterkante").EnumerateObject().Select(f => f.Name).Where(gesehen.Add).ToArray();
                if (neu.Length == 0) continue;
                var haut = Kopfhaut(Haardaten.Lesen(ordner + kopf.Value.GetProperty("skalp").GetString() + ".gz"));
                foreach (var form in neu)
                {
                    var tfx = Haardaten.Lesen(ordner + form + ".tfx.gz");
                    int n = BitConverter.ToInt32(tfx, 4), schritte = BitConverter.ToInt32(tfx, 8);
                    var punkte = MemoryMarshal.Cast<byte, Vector4>(tfx.AsSpan(160, n * schritte * 16));
                    var uv = MemoryMarshal.Cast<byte, Vector2>(tfx.AsSpan(160 + n * schritte * 16, n * 8));
                    int weit = 0;
                    float groesste = 0;
                    for (int i = 0; i < n; i++)
                    {
                        float d = Vector3.Distance(Ort(haut, uv[i]), new Vector3(punkte[i * schritte].X, punkte[i * schritte].Y, punkte[i * schritte].Z));
                        if (d <= Grenze) continue;      // NaN zählt als Fehler
                        weit++;
                        groesste = Math.Max(groesste, d);
                    }
                    if (weit > 0) fehler.Add($"{form}: {weit} Wurzeln, bis {groesste * 1000:0} mm");
                }
            }
            Pruefe.Wahr(gesehen.Count >= 79, $"nur {gesehen.Count} Frisuren geprüft");
            Pruefe.Wahr(fehler.Count == 0, "Wurzeln fern vom UV-Ort: " + string.Join("; ", fehler));
        })
    ];

    private static (Vector3[] V, Vector2[] Uv)[] Kopfhaut(byte[] roh)
    {
        int nv = BitConverter.ToInt32(roh), nt = BitConverter.ToInt32(roh, 4);
        var v = MemoryMarshal.Cast<byte, Vector3>(roh.AsSpan(20, nv * 12)).ToArray();
        var index = MemoryMarshal.Cast<byte, int>(roh.AsSpan(20 + nv * 12, nt * 12)).ToArray();
        var uv = MemoryMarshal.Cast<byte, Vector2>(roh.AsSpan(20 + nv * 12 + nt * 12, nv * 8)).ToArray();
        return index.Chunk(3).Select(d => (d.Select(i => v[i]).ToArray(), d.Select(i => uv[i]).ToArray())).ToArray();
    }

    private static Vector3 Ort((Vector3[] V, Vector2[] Uv)[] haut, Vector2 u)
    {
        var (beste, ort) = (float.NegativeInfinity, new Vector3(float.PositiveInfinity));
        foreach (var (v, uv) in haut)
        {
            Vector2 e = uv[1] - uv[0], f = uv[2] - uv[0], q = u - uv[0];
            float det = e.X * f.Y - e.Y * f.X;
            if (Math.Abs(det) < 1e-12f) continue;
            float h = (q.X * f.Y - q.Y * f.X) / det, k = (e.X * q.Y - e.Y * q.X) / det;
            float innen = Math.Min(Math.Min(h, k), 1 - h - k);
            if (innen <= beste) continue;
            (beste, ort) = (innen, v[0] * (1 - h - k) + v[1] * h + v[2] * k);
        }
        return ort;
    }
}
