using System.Buffers.Binary;
using System.Globalization;
using System.Text.RegularExpressions;
using Reichsgilde;

static class SchmiedSpurenTests
{
    static string Spiel => Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft()))!;
    static string Code(string name) => File.ReadAllText(Path.Combine(Spiel, "scripts", $"Stadtansicht.{name}.cs"));

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Schmiede Stufe 1 – vier Projektionen nur mit der Einrichtung", () =>
        {
            var code = Code("SchmiedAusstattungEins");
            Pruefe.Wahr(Code("Innenmodell").Contains("if (glutbett is not null) SchmiedEinsSpuren(wurzel);")
                && code.Contains("datei != Schmiedmodell.Eins"), "nur bei geladener Stufe 1");
            Pruefe.Gleich(4, Regex.Matches(code, @"werk\.AddChild\(new Decal").Count, "Anzahl");
            Pruefe.Gleich(4, Regex.Matches(code, "CullMask = spuren").Count, "Empfänger");
            Pruefe.Wahr(code.Contains("const uint spuren = 1u << 23;") && code.Contains("RaumEbene(\"Werk\")"), "Werkraum, keine Schattenebene");
        }),
        ("Schmiede Stufe 1 – alle Kästen im Werkraum", () =>
        {
            var code = Code("SchmiedAusstattungEins").Split("werk.AddChild(new Decal");
            Pruefe.Gleich(5, code.Length, "vier Kästen");
            for (int i = 1; i <= 4; i++) // drei am Boden, zuletzt der Ruß
            {
                var werte = Regex.Matches(code[i].Split("TextureAlbedo")[0], @"-?\d+(?:\.\d+)?(?=f)")
                    .Select(m => float.Parse(m.Value, CultureInfo.InvariantCulture)).ToArray();
                Pruefe.Gleich(6, werte.Length, "Mitte und Maße");
                var (x, y, z) = (werte[0], werte[1], werte[2]);
                var (b, h, t) = (werte[3]/2, werte[i < 4 ? 4 : 5]/2, werte[i < 4 ? 5 : 4]/2);
                Pruefe.Wahr(b > 0 && h > 0 && t > 0 && x-b >= -7.055f && x+b <= 1.955f && z-t > -2.1f && z+t < 4.7f, "Grundriss");
                // Links endete der Ruß früher an der Türkante (-4,48). Über der Tür ist Mauer, dort zieht er jetzt über sie hinweg bis -5,9 (Tür bis -5,64).
                // Höhe, Tiefe und rechte Seite sind unverändert geprüft; dass die Tür selbst sauber bleibt, prüft der nächste Test.
                Pruefe.Wahr(i < 4 ? h <= 0.021f && Math.Abs(y-0.314f) < h
                    : y-h > 1.8f && y+h < 3.79f && z-t < -1.8f && z+t > -0.204f && x-b > -5.9f && x+b < -0.57f, "Pflaster oder Wand vom Fenster bis über die Tür");
            }
        }),
        ("Schmiede Stufe 1 – der Ruß liegt nicht auf der Tür", () =>
        {
            // Der Kasten reicht tiefer als die Türoberkante (1,92 gegen 2,54 m). Sauber bleibt die Tür, weil sie ein eigener Knoten und kein Empfänger der Spuren ist.
            var code = Code("SchmiedAusstattungEins");
            Pruefe.Wahr(code.Contains("werk.Layers |= spuren;") && code.Contains("foreach (var name in new[] { \"Ausbau_Raum_Werk\", \"Rauchfang\" })"), "Empfänger");
            Pruefe.Gleich(2, Regex.Matches(code, @"Layers \|= spuren").Count, "keine weiteren Empfänger");
            var teile = SchmiedAusstattungTests.Lesen(Schmiedmodell.Eins).Teile;
            Pruefe.Gleich(3, teile.Count(t => t.Pfad.EndsWith("Raum_Werk/Holztuer")), "Rahmen, Blatt und Beschläge am eigenen Knoten");
            // Kein Empfänger hat Flächen in der Türöffnung, so weit der Ruß reicht (z bis -1,96); über der Tür steht die Mauer
            var empfaenger = teile.Where(t => t.Knoten is "Raum_Werk" or "Ausbau_Raum_Werk" or "Rauchfang").SelectMany(t => t.Ecken).ToList();
            bool Trifft(float x, float y) => EssenschattenTests.Verdeckt(new(x, y, -0.03f), new(x, y, -1.96f), empfaenger);
            for (var x = -5.6f; x < -4.5f; x += 0.1f)
            {
                for (var y = 1.95f; y < 2.5f; y += 0.1f) Pruefe.Wahr(!Trifft(x, y), $"Ruß in der Türöffnung bei {x:0.0} / {y:0.00}");
                Pruefe.Wahr(Trifft(x, 2.95f), $"keine Mauer über der Tür bei {x:0.0}");
            }
        }),
        ("Schmiede Stufe 1 – kleine PNG mit Alpha, was aufliegt mit Normalbild", () =>
        {
            foreach (var art in new[] { "boden", "russ", "asche", "kruemel" })
            {
                var png = File.ReadAllBytes(Path.Combine(Spiel, "assets", "texturen", "bodenflecke", $"schmied_s1_{art}.png"));
                Pruefe.Wahr(png.Length > 25 && png[0] == 137 && png[25] == 6, "PNG mit RGBA");
                foreach (var offset in new[] { 16, 20 })
                    Pruefe.Wahr(BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(offset)) is > 0 and <= 512, "Bildmaß");
            }
            var code = Code("SchmiedAusstattungEins");
            foreach (var art in new[] { "asche", "kruemel" }) // Nutzer: Was aufliegt, braucht auch eine Form
            {
                Pruefe.Wahr(code.Contains($"TextureNormal = GD.Load<Texture2D>(ordner + \"schmied_s1_{art}_normal.png\")"), $"{art} ohne Normalbild");
                Pruefe.Wahr(File.ReadAllText(Path.Combine(Spiel, "assets", "texturen", "bodenflecke", $"schmied_s1_{art}_normal.png.import")).Contains("compress/normal_map=1"), $"{art}: Normalbild falsch eingelesen");
            }
        }),
    };
}