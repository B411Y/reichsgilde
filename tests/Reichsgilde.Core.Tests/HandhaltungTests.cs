using System.Numerics;
using System.Text.Json;

/// <summary>
/// Fingerhaltungen der Baukastenhand (game/daten/haende.json, figuren/haende/hand.glb). Feste Regel: In Faust und Zeigen und wieder heraus geht es
/// nur über die Zwischenhaltung mit freiem Daumen: Direkt in die Faust führe er durch den Zeigefinger, vom Spitzgriff ins Zeigen schnitte sich die Haut am
/// Zeigefingeransatz. Gerechnet wird mit den Knochen, je Glied als Stab; die Haut misst tools/modelle/haende/messen_wege.py.
/// </summary>
static class HandhaltungTests
{
    private const int Schritte = 40;
    /// <summary>Halbe Dicke Daumen und Finger zusammen (22 und 20 mm), abzüglich der weichen Haut an der Berührung.</summary>
    private const float Platz = .0165f;
    private static readonly string[] Finger = ["thumb", "index", "middle", "ring", "pinky"];

    private static string Wurzel()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
            if (File.Exists(Path.Combine(d.FullName, "game", "daten", "haende.json"))) return Path.Combine(d.FullName, "game");
        throw new FileNotFoundException("haende.json");
    }

    private static readonly Lazy<(Dictionary<string, Quaternion[]> Haltungen, Dictionary<string, string> Zwischen)> Daten = new(() =>
    {
        using var j = JsonDocument.Parse(File.ReadAllText(Path.Combine(Wurzel(), "daten", "haende.json")));
        return (j.RootElement.GetProperty("haltungen").EnumerateObject().ToDictionary(h => h.Name, h => h.Value.EnumerateArray().Select(Drehung).ToArray()),
            j.RootElement.GetProperty("zwischen").EnumerateObject().ToDictionary(z => z.Name, z => z.Value.GetString()!));
    });

    /// <summary>Ruhelage je Fingerknochen gegen den Vorgänger, in der Reihenfolge der Haltungen.</summary>
    private static readonly Lazy<(Vector3 Ort, Quaternion Lage)[]> Ruhe = new(() =>
    {
        var roh = File.ReadAllBytes(Path.Combine(Wurzel(), "assets", "modelle", "figuren", "haende", "hand.glb"));
        using var j = JsonDocument.Parse(roh.AsMemory(20, BitConverter.ToInt32(roh, 12)));
        var knoten = j.RootElement.GetProperty("nodes").EnumerateArray().ToDictionary(k => k.GetProperty("name").GetString()!);
        return Finger.SelectMany(f => new[] { $"{f}_01_l", $"{f}_02_l", $"{f}_03_l", $"{f}_04_leaf_l" }).Select(n =>
        {
            var o = knoten[n].GetProperty("translation").EnumerateArray().Select(x => x.GetSingle()).ToArray();
            return (new Vector3(o[0], o[1], o[2]), Drehung(knoten[n].GetProperty("rotation")));
        }).ToArray();
    });

    private static Quaternion Drehung(JsonElement e)
    {
        var x = e.EnumerateArray().Select(w => w.GetSingle()).ToArray();
        return Quaternion.Normalize(new Quaternion(x[0], x[1], x[2], x[3]));
    }

    private static void Wahr(bool ok, string was) { if (!ok) throw new Exception(was); }

    /// <summary>Gelenkpunkte je Finger im Raum der Hand.</summary>
    private static Vector3[][] Punkte(Quaternion[] haltung) => Enumerable.Range(0, 5).Select(f =>
    {
        var (ort, lage, aus) = (Vector3.Zero, Quaternion.Identity, new Vector3[4]);
        for (int i = 0; i < 4; i++)
        {
            var r = Ruhe.Value[f * 4 + i];
            ort += Vector3.Transform(r.Ort, lage);
            lage = Quaternion.Normalize(lage * r.Lage * haltung[f * 4 + i]);
            aus[i] = ort;
        }
        return aus;
    }).ToArray();

    private static float Abstand(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        float klein = float.MaxValue;
        for (int i = 0; i <= 12; i++)
        {
            var p = Vector3.Lerp(a, b, i / 12f);
            float t = Math.Clamp(Vector3.Dot(p - c, d - c) / (d - c).LengthSquared(), 0, 1);
            klein = Math.Min(klein, Vector3.Distance(p, Vector3.Lerp(c, d, t)));
        }
        return klein;
    }

    /// <summary>Kleinster Abstand der beiden vorderen Daumenglieder zu Zeige- und Mittelfinger auf dem Weg.</summary>
    private static float Engstelle(params string[] weg)
    {
        float klein = float.MaxValue;
        for (int w = 0; w + 1 < weg.Length; w++)
            for (int s = 0; s <= Schritte; s++)
            {
                var (von, nach) = (Daten.Value.Haltungen[weg[w]], Daten.Value.Haltungen[weg[w + 1]]);
                var p = Punkte(von.Select((q, i) => Quaternion.Slerp(q, nach[i], s / (float)Schritte)).ToArray());
                for (int d = 1; d < 3; d++)
                    for (int f = 1; f < 3; f++)
                        for (int g = 0; g < 3; g++)
                            klein = Math.Min(klein, Abstand(p[0][d], p[0][d + 1], p[f][g], p[f][g + 1]));
            }
        return klein;
    }

    /// <summary>So nah dürfen sich Daumen und Finger unterwegs kommen: wie am Ziel, wenn sie sich dort berühren sollen, mit einem halben Millimeter Luft für die Rechnung.</summary>
    private static float Grenze(string ziel) => Math.Min(Platz, Engstelle(ziel, ziel)) - .0005f;

    /// <summary>Dieselbe Regel wie Handansatz.Weg.</summary>
    private static string[] Weg(string von, string nach) =>
        new[] { von, Daten.Value.Zwischen.GetValueOrDefault(von), Daten.Value.Zwischen.GetValueOrDefault(nach), nach }.OfType<string>().ToArray();

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Handhaltung: Faust und Zeigen haben eine Zwischenhaltung mit freiem Daumen", () =>
        {
            foreach (string h in new[] { "Faust", "Zeigen" })
            {
                Wahr(Daten.Value.Zwischen.TryGetValue(h, out var frei) && Daten.Value.Haltungen.ContainsKey(frei!), $"{h}: Zwischenhaltung fehlt in haende.json");
                var (ziel, z) = (Daten.Value.Haltungen[h], Daten.Value.Haltungen[frei!]);
                for (int i = 4; i < 20; i++) Wahr(MathF.Abs(Quaternion.Dot(ziel[i], z[i])) > .9999f, $"{frei}: Finger {Finger[i / 4]} steht noch nicht am Ziel");
            }
        }),
        ("Handhaltung: Auf dem vorgeschriebenen Weg fährt der Daumen durch keinen Finger", () =>
        {
            var namen = Daten.Value.Haltungen.Keys.Where(k => !Daten.Value.Zwischen.ContainsValue(k)).ToArray();
            foreach (string h in namen.Where(k => k != "Ruhe"))
            {
                float eng = Engstelle(Weg("Ruhe", h));
                Wahr(eng >= Grenze(h), $"Ruhe nach {h}: Daumen und Finger nur {eng * 1000:F1} mm auseinander, erlaubt {Grenze(h) * 1000:F1}");
            }
            Wahr(Engstelle(Weg("Spitzgriff", "Zeigen")) >= Math.Min(Grenze("Spitzgriff"), Grenze("Zeigen")), "Spitzgriff nach Zeigen: zu eng");
        }),
        ("Handhaltung: Direkt von Ruhe in die Faust führe der Daumen durch den Zeigefinger", () =>
        {
            // Gegenprobe: Schlägt das fehl, wird die Zwischenhaltung nicht mehr gebraucht, oder die Rechnung sieht den Daumen nicht mehr.
            Wahr(Engstelle("Ruhe", "Faust") < Grenze("Faust"), $"geht auch direkt: {Engstelle("Ruhe", "Faust") * 1000:F1} mm");
        }),
    };
}
