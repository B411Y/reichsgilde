using System.Buffers.Binary;
using System.Globalization;
using System.Text.RegularExpressions;

static class SchmiedSpurenTests
{
    static string Spiel => Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft()))!;
    static string Code(string name) => File.ReadAllText(Path.Combine(Spiel, "scripts", $"Stadtansicht.{name}.cs"));

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Schmiede Stufe 1 – zwei Projektionen nur mit der Einrichtung", () =>
        {
            var code = Code("SchmiedAusstattungEins");
            Pruefe.Wahr(Code("Innenmodell").Contains("if (glutbett is not null) SchmiedEinsSpuren(wurzel);")
                && code.Contains("datei != Schmiedmodell.Eins"), "nur bei geladener Stufe 1");
            Pruefe.Gleich(2, Regex.Matches(code, @"werk\.AddChild\(new Decal").Count, "Anzahl");
            Pruefe.Gleich(2, Regex.Matches(code, "CullMask = spuren").Count, "Empfänger");
            Pruefe.Wahr(code.Contains("const uint spuren = 1u << 23;") && code.Contains("RaumEbene(\"Werk\")"), "Werkraum, keine Schattenebene");
        }),
        ("Schmiede Stufe 1 – beide Kästen im Werkraum", () =>
        {
            var code = Code("SchmiedAusstattungEins").Split("werk.AddChild(new Decal");
            Pruefe.Gleich(3, code.Length, "zwei Kästen");
            for (int i = 1; i <= 2; i++)
            {
                var werte = Regex.Matches(code[i].Split("TextureAlbedo")[0], @"-?\d+(?:\.\d+)?(?=f)")
                    .Select(m => float.Parse(m.Value, CultureInfo.InvariantCulture)).ToArray();
                Pruefe.Gleich(6, werte.Length, "Mitte und Maße");
                var (x, y, z) = (werte[0], werte[1], werte[2]);
                var (b, h, t) = (werte[3]/2, werte[i == 1 ? 4 : 5]/2, werte[i == 1 ? 5 : 4]/2);
                Pruefe.Wahr(b > 0 && h > 0 && t > 0 && x-b >= -7.055f && x+b <= 1.955f && z-t > -2.1f && z+t < 4.7f, "Grundriss");
                Pruefe.Wahr(i == 1 ? h <= 0.021f && Math.Abs(y-0.314f) < h
                    : y-h > 1.8f && y+h < 3.79f && z-t < -1.8f && z+t > -0.204f && x-b > -4.48f && x+b < -0.57f, "Pflaster oder Wand zwischen Tür und Fenster");
            }
        }),
        ("Schmiede Stufe 1 – zwei kleine PNG mit Alpha", () =>
        {
            foreach (var art in new[] { "boden", "russ" })
            {
                var png = File.ReadAllBytes(Path.Combine(Spiel, "assets", "texturen", "bodenflecke", $"schmied_s1_{art}.png"));
                Pruefe.Wahr(png.Length > 25 && png[0] == 137 && png[25] == 6, "PNG mit RGBA");
                foreach (var offset in new[] { 16, 20 })
                    Pruefe.Wahr(BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(offset)) is > 0 and <= 512, "Bildmaß");
            }
        }),
    };
}