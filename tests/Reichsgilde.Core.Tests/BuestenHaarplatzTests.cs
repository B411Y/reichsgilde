using System.Globalization;
using System.Text.Json;
using Reichsgilde;

/// <summary>Die Büste im Porträt hat für jede Frisur Platz unter dem Steinbogen der Leiste.</summary>
static class BuestenHaarplatzTests
{
    // Gemessen im Spiel (--portraetprobe=frisuren, Zeilen „MASSE“): Lage und Maßstab des Haars je Menschenkopf, dazu der feste Ausschnitt seines Körpers.
    static readonly (string Kopf, float LageCm, float Massstab, float HoeheCm, float MitteCm)[] Koepfe =
    [
        ("mensch_m1", .836f, .83773f, 26.565f, .415f), ("mensch_m2", 1.053f, .80685f, 25.586f, .648f),
        ("mensch_m3", 1.073f, .79518f, 25.216f, .673f), ("mensch_m4", .707f, .82163f, 26.055f, .294f),
        ("mensch_w1", .956f, .83457f, 30.103f, -1.805f), ("mensch_w2", 1.290f, .83110f, 29.977f, -1.458f),
        ("mensch_w3", 1.003f, .80817f, 29.150f, -1.670f), ("mensch_w4", .789f, .81968f, 29.565f, -1.922f),
    ];

    static string Spielordner()
    {
        var d = AppContext.BaseDirectory;
        while (d is not null && !Directory.Exists(Path.Combine(d, "game", "daten"))) d = Path.GetDirectoryName(d);
        return Path.Combine(d ?? ".", "game");
    }

    /// <summary>Anteil des Büstenbilds unter dem Steinbogen, wie ihn die Leiste aus ihren Maßen rechnet (Hauptszene.Lade.cs).</summary>
    static float Verdeckt()
    {
        var thema = File.ReadAllLines(Path.Combine(Spielordner(), "scenes", "zunftlade_thema.tres"));
        float Mass(string name) => float.Parse(thema.Single(z => z.StartsWith($"LadeMasse/constants/{name} = ")).Split(" = ")[1], CultureInfo.InvariantCulture);
        float rand = Mass("portraet_rand"), seite = Mass("portraet_breite") - 2 * rand, bildOben = Mass("portraet_hoehe") - rand - seite;
        return Math.Max(0, rand - bildOben) / seite;
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Büste im Porträt: Jede Frisur des Katalogs passt auf jedem Menschenkopf unter den Steinbogen, Kragen und Hausfarbe bleiben", () =>
        {
            using var daten = JsonDocument.Parse(File.ReadAllText(Path.Combine(Spielordner(), "daten", "haar_frisuren.json")));
            var formen = daten.RootElement.GetProperty("oberkante").EnumerateObject().ToList();
            Pruefe.Wahr(formen.Count >= 79, "Katalog gelesen");
            var verdeckt = Verdeckt();
            var bild = new KopfAusschnitt(24, 30, 14, 60);
            foreach (var kopf in Koepfe)
                foreach (var form in formen)
                {
                    var haarOben = kopf.LageCm + form.Value.GetSingle() * kopf.Massstab * 100;
                    var fest = (kopf.HoeheCm, kopf.MitteCm);
                    var (hoehe, mitte) = bild.BildCm(fest, 30, 0, null, 0, haarOben, verdeckt);
                    var was = $"{kopf.Kopf} {form.Name}";
                    Pruefe.Wahr(mitte + hoehe / 2 - verdeckt * hoehe >= haarOben + KopfAusschnitt.HaarRandCm - .001f, $"{was}: oben abgeschnitten");
                    Pruefe.Wahr(Math.Abs(mitte - hoehe / 2 - (kopf.MitteCm - kopf.HoeheCm / 2)) < .001f, $"{was}: Unterkante verschoben");
                    Pruefe.Wahr(hoehe >= kopf.HoeheCm && hoehe <= kopf.HoeheCm * 1.35f, $"{was}: Bildhöhe {hoehe}");
                }
        }),
        ("Büste im Porträt: Ohne Haar und mit Haar, das schon Platz hat, bleibt der feste Ausschnitt genau stehen", () =>
        {
            var fest = (Hoehe: 25.2f, Mitte: .67f);
            foreach (var haarOben in new[] { 0f, 5f, 10f })
                Pruefe.Wahr(KopfAusschnitt.MitHaarplatz(fest, haarOben, Verdeckt()) == fest, $"Haar bis {haarOben} cm");
            Pruefe.Wahr(KopfAusschnitt.MitHaarplatz(fest, 14f, Verdeckt()).Hoehe > fest.Hoehe, "hohe Frisur braucht Platz");
        }),
    };
}
