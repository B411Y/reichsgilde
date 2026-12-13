using System.Numerics;
using Reichsgilde;
using Reichsgilde.Core.Dynastie;

static class HaarpaletteTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Haarfarben: kühles Braun, gedämpftes Kupfer und das sichtbare Honigblond aus H4", () =>
        {
            void Ton(Bartfarbe wert, Vector3 ziel)
            {
                var rgb = Haarpalette.Srgb(wert) * 255f;
                Pruefe.Wahr(Vector3.Distance(rgb, ziel) < 1f, $"{wert} ergibt {rgb}, erwartet etwa {ziel}");
            }
            Ton(new(75, 95), new(99, 72, 54));
            Ton(new(110, 207), new(132, 78, 52));
            Ton(new(175, 0), new(176, 136, 82));
        }),
        ("Haarfarben: bei gleichem Rotanteil steigt jeder Kanal über die Helligkeitsstufen", () =>
        {
            for (int rot = 0; rot <= 255; rot++)
            {
                var vorher = Vector3.Zero;
                for (int hell = 0; hell <= 255; hell++)
                {
                    var rgb = Haarpalette.Srgb(new(hell, rot));
                    Pruefe.Wahr(rgb.X > vorher.X && rgb.Y > vorher.Y && rgb.Z > vorher.Z &&
                        Vector3.Min(rgb, Vector3.One) == rgb, "steigende Kanäle im sRGB-Bereich");
                    vorher = rgb;
                }
            }
        }),
    };
}
