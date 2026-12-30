using System.Numerics;
using System.Text.Json;
using Reichsgilde;

/// <summary>
/// Fingerhaltungen der Baukastenhand (Handhaltung.cs, game/daten/haende.json, figuren/haende/hand.glb). Feste Regel: In Faust und Zeigen und wieder heraus geht es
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

    /// <summary>Derselbe Code wie im Spiel: Handhaltung.cs ist in das Testprojekt eingebunden.</summary>
    private static readonly Lazy<Handhaltung> Daten = new(() => Handhaltung.Lies(File.ReadAllText(Path.Combine(Wurzel(), "daten", "haende.json"))));

    /// <summary>Ruhelage je Fingerknochen gegen den Vorgänger, in der Reihenfolge der Haltungen.</summary>
    private static readonly Lazy<(Vector3 Ort, Quaternion Lage)[]> Ruhe = new(() =>
    {
        var roh = File.ReadAllBytes(Path.Combine(Wurzel(), "assets", "modelle", "figuren", "haende", "hand.glb"));
        using var j = JsonDocument.Parse(roh.AsMemory(20, BitConverter.ToInt32(roh, 12)));
        var knoten = j.RootElement.GetProperty("nodes").EnumerateArray().ToDictionary(k => k.GetProperty("name").GetString()!);
        return Finger.SelectMany(f => new[] { $"{f}_01_l", $"{f}_02_l", $"{f}_03_l", $"{f}_04_leaf_l" }).Select(n =>
        {
            var o = knoten[n].GetProperty("translation").EnumerateArray().Select(x => x.GetSingle()).ToArray();
            return (new Vector3(o[0], o[1], o[2]), Drehung(knoten[n].GetProperty("rotation").EnumerateArray().Select(w => w.GetSingle()).ToArray()));
        }).ToArray();
    });

    private static Quaternion Drehung(float[] x) => Quaternion.Normalize(new Quaternion(x[0], x[1], x[2], x[3]));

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

    /// <summary>Kleinster Abstand der beiden vorderen Daumenglieder zu Zeige- und Mittelfinger.</summary>
    private static float Engstelle(Quaternion[] haltung)
    {
        var p = Punkte(haltung);
        float klein = float.MaxValue;
        for (int d = 1; d < 3; d++)
            for (int f = 1; f < 3; f++)
                for (int g = 0; g < 3; g++)
                    klein = Math.Min(klein, Abstand(p[0][d], p[0][d + 1], p[f][g], p[f][g + 1]));
        return klein;
    }

    private static float Engstelle(string haltung) => Engstelle(Daten.Value.Haltungen[haltung].Select(Drehung).ToArray());

    /// <summary>Kleinster Abstand, wenn direkt überblendet würde.</summary>
    private static float Direkt(string von, string nach)
    {
        var (a, b) = (Daten.Value.Haltungen[von], Daten.Value.Haltungen[nach]);
        return Enumerable.Range(0, Schritte + 1).Min(s => Engstelle(a.Select((q, i) => Quaternion.Slerp(Drehung(q), Drehung(b[i]), s / (float)Schritte)).ToArray()));
    }

    /// <summary>Kleinster Abstand auf dem Weg, den das Spiel geht.</summary>
    private static float Unterwegs(Handfolge folge, string nach)
    {
        float klein = float.MaxValue;
        folge.Nach(nach);
        for (int s = 0; s < 1000 && !folge.Fertig; s++)
        {
            folge.Weiter(1f / Schritte);
            klein = Math.Min(klein, Engstelle(folge.Drehungen()));
        }
        Wahr(folge.Fertig && folge.Ziel == nach, $"{nach} wird nicht erreicht");
        return klein;
    }

    private static Handfolge Bei(string haltung)
    {
        var folge = new Handfolge(Daten.Value);
        folge.Nach(haltung);
        folge.Weiter(float.PositiveInfinity);
        return folge;
    }

    private static string[] Namen() => Daten.Value.Haltungen.Keys.Where(k => !Daten.Value.Zwischen.ContainsValue(k)).ToArray();

    /// <summary>So nah dürfen sich Daumen und Finger unterwegs kommen: wie am Ziel, wenn sie sich dort berühren sollen, mit einem halben Millimeter Luft für die Rechnung.</summary>
    private static float Grenze(string ziel) => Math.Min(Platz, Engstelle(ziel)) - .0005f;

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Handhaltung: Faust und Zeigen haben eine Zwischenhaltung mit freiem Daumen", () =>
        {
            foreach (string h in new[] { "Faust", "Zeigen" })
            {
                Wahr(Daten.Value.Zwischen.TryGetValue(h, out var frei) && Daten.Value.Haltungen.ContainsKey(frei!), $"{h}: Zwischenhaltung fehlt in haende.json");
                var (ziel, z) = (Daten.Value.Haltungen[h], Daten.Value.Haltungen[frei!]);
                for (int i = 4; i < 20; i++) Wahr(MathF.Abs(Quaternion.Dot(Drehung(ziel[i]), Drehung(z[i]))) > .9999f, $"{frei}: Finger {Finger[i / 4]} steht noch nicht am Ziel");
            }
        }),
        ("Handhaltung: Von jeder Haltung in jede andere fährt der Daumen durch keinen Finger", () =>
        {
            foreach (string a in Namen())
                foreach (string b in Namen().Where(b => b != a))
                {
                    float eng = Unterwegs(Bei(a), b), grenze = Math.Min(Grenze(a), Grenze(b));
                    Wahr(eng >= grenze, $"{a} nach {b}: Daumen und Finger nur {eng * 1000:F1} mm auseinander, erlaubt {grenze * 1000:F1}");
                }
        }),
        ("Handhaltung: Ein neues Ziel mitten in der Bewegung springt nicht und bleibt auf den geprüften Wegen", () =>
        {
            foreach (string a in Namen())
                foreach (string b in Namen().Where(b => b != a))
                    foreach (float teil in new[] { .3f, .7f, 1f, 1.4f })
                    {
                        var folge = Bei(a);
                        folge.Nach(b);
                        folge.Weiter(teil);
                        var vorher = folge.Drehungen();
                        string ziel = a == "Faust" ? "Zeigen" : "Faust";
                        folge.Nach(ziel);
                        var nachher = folge.Drehungen();
                        for (int i = 0; i < 20; i++) Wahr(MathF.Abs(Quaternion.Dot(vorher[i], nachher[i])) > .9999f, $"{a} nach {b}, dann {ziel}: Sprung am Knochen {i}");
                        float eng = Unterwegs(folge, ziel), grenze = new[] { a, b, ziel }.Min(Grenze);
                        Wahr(eng >= grenze, $"{a} nach {b}, bei {teil} umgekehrt nach {ziel}: nur {eng * 1000:F1} mm, erlaubt {grenze * 1000:F1}");
                    }
        }),
        ("Handhaltung: Unbekannte Haltungen werden abgewiesen", () =>
        {
            try { new Handfolge(Daten.Value).Nach("Gibt es nicht"); }
            catch (ArgumentException) { return; }
            throw new Exception("unbekannte Haltung angenommen");
        }),
        ("Handhaltung: Direkt von Ruhe in die Faust führe der Daumen durch den Zeigefinger", () =>
        {
            // Gegenprobe: Schlägt das fehl, wird die Zwischenhaltung nicht mehr gebraucht, oder die Rechnung sieht den Daumen nicht mehr.
            Wahr(Direkt("Ruhe", "Faust") < Grenze("Faust"), $"geht auch direkt: {Direkt("Ruhe", "Faust") * 1000:F1} mm");
            Wahr(Direkt("Schlüsselgriff", "Spitzgriff") < Math.Min(Grenze("Schlüsselgriff"), Grenze("Spitzgriff")), $"Schlüsselgriff nach Spitzgriff geht auch direkt: {Direkt("Schlüsselgriff", "Spitzgriff") * 1000:F1} mm");
        }),
    };
}
