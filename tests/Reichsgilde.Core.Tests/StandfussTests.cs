using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Reichsgilde;

/// <summary>
/// Steht jeder Stadtkörper flach? Gemessen an den Punkten des Körpernetzes, nicht an den Knochen: Die Knöchelhöhe verrät einen gestreckten Fuß nicht.
/// Die Beine stehen in der Ruhelage der Datei, darauf wirkt dieselbe Rechnung wie in der Standhaltung des Spiels (Standfuss.cs).
/// </summary>
static class StandfussTests
{
    private static readonly string[] Koerper = ["m_m1", "m_w1", "z_m1", "z_w1", "e_m1", "e_w1", "h_m1", "h_w1"];

    // Ausnahme für die barfüßige Elbin, in cm: Ihre Sohle ist im Körpernetz selbst rund gebogen (Ballen 0,7, Ferse 1,6, Zehen 2,7 über dem Boden,
    // 28.12.2026), das kann keine Knochendrehung glätten. Der Schuh steht trotzdem flach, für ihn gilt dieselbe Grenze wie bei allen.
    // Sobald der Fuß in e_w1.glb gerade ist (docs/bereiche/modelle.md, Offen), entfallen diese beiden Werte. Nicht erhöhen.
    private const float ElbinHoch = 1.8f, ElbinSchief = 1.1f;

    private static string Datei(params string[] teile) => Path.Combine([Path.GetDirectoryName(Datenpfad.Wirtschaft())!, .. teile]);

    /// <summary>Tiefster Punkt von Ferse, Ballen und Schuhsohle eines Fußes über dem Boden, in cm.</summary>
    private static (float Ferse, float Ballen, float SchuhHinten, float SchuhVorn) Messen(string koerper, string seite, bool behoben)
    {
        var mass = Kleidmass.Lesen(File.ReadAllText(Datei($"kleidmass_{koerper}.json")));
        var glb = new FigurenGlb(File.ReadAllBytes(Datei("..", "assets", "modelle", "figuren", "koerper", koerper + ".glb")));
        var knoten = FigurenGlb.Liste(glb.Json, "nodes").ToArray();
        var eltern = new int[knoten.Length];
        Array.Fill(eltern, -1);
        for (int i = 0; i < knoten.Length; i++)
            foreach (var kind in FigurenGlb.Liste(knoten[i], "children")) eltern[kind.GetInt32()] = i;
        float[] Feld(int i, string name, float[] sonst) => knoten[i].TryGetProperty(name, out var w) ? w.EnumerateArray().Select(x => x.GetSingle()).ToArray() : sonst;
        Matrix4x4 Lokal(int i)
        {
            float[] s = Feld(i, "scale", [1, 1, 1]), q = Feld(i, "rotation", [0, 0, 0, 1]), t = Feld(i, "translation", [0, 0, 0]);
            return Matrix4x4.CreateScale(s[0], s[1], s[2]) * Matrix4x4.CreateFromQuaternion(new(q[0], q[1], q[2], q[3])) * Matrix4x4.CreateTranslation(t[0], t[1], t[2]);
        }
        Matrix4x4 Ruhe(int i) => i < 0 ? Matrix4x4.Identity : Lokal(i) * Ruhe(eltern[i]);
        int Knochen(string name) => Array.FindIndex(knoten, k => k.TryGetProperty("name", out var n) && n.GetString() == name);
        static Quaternion Drehung(Matrix4x4 m) => Matrix4x4.Decompose(m, out _, out var q, out _) ? q : throw new InvalidOperationException("Knochenlage");

        int fuss = Knochen("foot_" + seite), zehen = Knochen("ball_" + seite);
        var (bein, fussruhe) = (Ruhe(eltern[fuss]), Ruhe(fuss));
        var fussneu = fussruhe;
        if (behoben)
        {
            var q = Drehung(bein) * Standfuss.Flach(Drehung(bein), Drehung(fussruhe), mass.SchuhNeigung);
            fussneu = Matrix4x4.CreateFromQuaternion(q) * Matrix4x4.CreateTranslation(fussruhe.Translation + new Vector3(0, mass.SchuhHub, 0));
        }
        Matrix4x4.Invert(fussruhe, out var zurueck);
        var weg = zurueck * fussneu; // die Zehen hängen in Ruhelage am Fuß, beide gehen denselben Weg

        var punkte = new List<(Vector3 Ruhe, float Y)>();
        foreach (var k in knoten.Where(k => k.TryGetProperty("mesh", out _) && k.TryGetProperty("skin", out _)))
        {
            var gelenke = glb.Json.GetProperty("skins")[k.GetProperty("skin").GetInt32()].GetProperty("joints").EnumerateArray().Select(x => x.GetInt32()).ToArray();
            foreach (var teil in glb.Json.GetProperty("meshes")[k.GetProperty("mesh").GetInt32()].GetProperty("primitives").EnumerateArray())
            {
                var a = teil.GetProperty("attributes");
                var orte = MemoryMarshal.Cast<byte, Vector3>(glb.Werte(a.GetProperty("POSITION").GetInt32())).ToArray();
                float[] Zahlen(string name)
                {
                    int nr = a.GetProperty(name).GetInt32();
                    var roh = glb.Werte(nr);
                    return glb.Json.GetProperty("accessors")[nr].GetProperty("componentType").GetInt32() switch
                    {
                        5121 => roh.Select(b => (float)b).ToArray(),
                        5123 => MemoryMarshal.Cast<byte, ushort>(roh).ToArray().Select(b => (float)b).ToArray(),
                        5126 => MemoryMarshal.Cast<byte, float>(roh).ToArray(),
                        var art => throw new InvalidDataException($"componentType {art}"),
                    };
                }
                float[] nummern = Zahlen("JOINTS_0"), anteile = Zahlen("WEIGHTS_0");
                for (int i = 0; i < orte.Length; i++)
                {
                    float amFuss = 0, alle = 0;
                    for (int j = i * 4; j < i * 4 + 4; j++)
                    {
                        alle += anteile[j];
                        if (gelenke[(int)nummern[j]] is var g && (g == fuss || g == zehen)) amFuss += anteile[j];
                    }
                    // Nur Punkte, die ganz am Fuß hängen; die Haut am Knöchel zählt für die Sohle nicht.
                    if (amFuss > .95f * alle) punkte.Add((orte[i], Vector3.Transform(orte[i], weg).Y * 100));
                }
            }
        }
        float hinten = punkte.Min(p => p.Ruhe.Z), lang = punkte.Max(p => p.Ruhe.Z) - hinten;
        float Tief(float ab, float bis) => punkte.Where(p => p.Ruhe.Z >= hinten + ab * lang && p.Ruhe.Z <= hinten + bis * lang).Min(p => p.Y);

        // Der Schuh entsteht flach und wird in die Ruhelage gedreht (KleiderZubehoer.Schuhe). Hier der Rückweg: vorn und hinten gleich hoch.
        var sohle = mass.Schuh.MinBy(r => r.Length > 0 && r[1] > 0 ? r[0] : float.MaxValue)!;
        var dreh = Quaternion.CreateFromAxisAngle(Vector3.UnitX, mass.SchuhNeigung * MathF.PI / 180);
        float Schuh(float z)
        {
            var knoechel = fussruhe.Translation;
            var gebunden = knoechel + Vector3.Transform(new Vector3(0, sohle[0] - mass.SchuhHub - knoechel.Y, z - knoechel.Z), dreh);
            return Vector3.Transform(gebunden, weg).Y * 100;
        }
        return (Tief(0, .25f), Tief(.55f, .8f), Schuh(sohle[2]), Schuh(sohle[3]));
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        foreach (var koerper in Koerper)
            yield return ($"Standfuß: {koerper} steht mit Ferse und Ballen auf dem Boden, Schuhsohle flach{(koerper == "e_w1" ? " (barfuß Ausnahme bis 1,8 cm, runde Sohle im Netz)" : "")}", () =>
            {
                var (hoch, schief) = koerper == "e_w1" ? (ElbinHoch, ElbinSchief) : (.8f, .5f);
                foreach (var seite in new[] { "l", "r" })
                {
                    var (ferse, ballen, hinten, vorn) = Messen(koerper, seite, true);
                    var text = $"{koerper} {seite}: Ferse {ferse:F1}, Ballen {ballen:F1}, Schuh hinten {hinten:F2}, vorn {vorn:F2} cm";
                    Pruefe.Wahr(ferse > -.3f && ferse < hoch && ballen > -.3f && ballen < hoch, "nicht am Boden, " + text);
                    Pruefe.Wahr(MathF.Abs(ferse - ballen) < schief, "nicht flach, " + text);
                    Pruefe.Wahr(MathF.Abs(hinten - vorn) < .05f && hinten is > 0 and < .5f, "Schuh kippt, versinkt oder schwebt, " + text);
                }
            });

        yield return ("Standfuß: Die Messung erkennt den Zehenstand der Ruhelage", () =>
        {
            foreach (var koerper in new[] { "e_w1", "e_m1", "z_w1", "h_w1" })
            {
                var (ferse, ballen, _, _) = Messen(koerper, "l", false);
                Pruefe.Wahr(ferse - ballen > 1.1f, $"{koerper}: Ferse {ferse:F1}, Ballen {ballen:F1} cm");
            }
        });

        yield return ("Standfuß: Die Standhaltung des Spiels nutzt diese Rechnung (am Quelltext)", () =>
        {
            var code = UmzugKameraTests.Methode(UmzugKameraTests.Skript("Stadtansicht.Koerper.cs"), "private static Transform3D[] Standpose(");
            Pruefe.Wahr(code.Contains("Standfuss.Flach(") && code.Contains("mass.SchuhHub"), "Standpose stellt den Fuß nicht flach");
        });
    }
}
