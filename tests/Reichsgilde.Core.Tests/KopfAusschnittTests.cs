using System.Text.Json;
using Reichsgilde;

static class KopfAusschnittTests
{
    static string Spielordner()
    {
        var d = AppContext.BaseDirectory;
        while (d is not null && !Directory.Exists(Path.Combine(d, "game", "daten"))) d = Path.GetDirectoryName(d);
        return Path.Combine(d ?? ".", "game");
    }

    static KopfAusschnitt Vorschau()
    {
        var thema = File.ReadAllLines(Path.Combine(Spielordner(), "scenes", "editor_thema.tres"));
        int Mass(string name) => int.Parse(thema.Single(z => z.StartsWith($"EdMasse/constants/{name} = ")).Split(" = ")[1]);
        return new(Mass("kopf_hoehe"), Mass("zoom_start"), Mass("zoom_nah"), Mass("zoom_fern"));
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Kopfvorschau: Scheitel und Goldzöpfe von 41d haben in der Startansicht Platz", () =>
        {
            var bild = Vorschau();
            using var daten = JsonDocument.Parse(File.ReadAllText(Path.Combine(Spielordner(), "daten", "haar_baerte.json")));
            var bart = daten.RootElement.GetProperty("koepfe").GetProperty("zwerg_m1").GetProperty("baerte").GetProperty("zwerg_vollbart_41d");
            // Y-Grenzen aus z_m1_kopf_v6.glb und zopf_mischform.glb (Werkstattmaßstab 0,1).
            const float min = -1.41245f, max = 1.24799f;
            float ImBild(float y) => (y - (max + min) / 2) * bild.KopfhoeheCm / (max - min);
            var zusatz = bild.UeberstandCm(ImBild(bart.GetProperty("unterkante_m").GetSingle() * 10));
            var (hoehe, mitte) = bild.ZoomCm(bild.StartCm + zusatz, zusatz);
            Pruefe.Wahr(mitte + hoehe / 2 >= ImBild(max) + 2, "oben mindestens zwei Zentimeter Luft");
            Pruefe.Wahr(mitte - hoehe / 2 <= ImBild(-2.34456f) - 2, "unter den Zöpfen Platz zum Schwingen");
        }),
        ("Kopfvorschau: Zoomgrenzen, Gesicht in Nahansicht und Rückkehr vom Vollbart zum Kopf", () =>
        {
            var bild = Vorschau();
            Pruefe.Wahr(bild.UeberstandCm(null) == 0 && bild.UeberstandCm(-9) == 0, "ohne Bart und mit R9 kein Zusatz");
            var zusatz = bild.UeberstandCm(-21);
            Pruefe.Wahr(bild.ZoomCm(0, zusatz) == (bild.NahCm, 0f), "nah aufs Gesicht");
            Pruefe.Wahr(bild.ZoomCm(1000, zusatz) == (bild.FernCm, -zusatz / 2), "fern auf Kopf und Bart");
            Pruefe.Wahr(bild.ZoomCm(bild.StartCm, 0) == (bild.StartCm, 0f), "Kopf wieder mittig");
        }),
        ("Kopfvorschau: Eine hohe Frisur oder ein langer Bart zählt noch zur Kopfansicht", () =>
        {
            var bild = Vorschau();
            var figur = (Oben: 14f, Unten: -190f);
            foreach (var (bart, haar) in new[] { (0f, 5f), (8f, 0f), (8f, 5f) })
            {
                var start = bild.StartCm + bart + haar;
                Pruefe.Wahr(bild.AnteilFigur(start, bart + haar, figur) == 0, $"Knopf „Kopf“ bleibt gedrückt bei {bart} und {haar} cm");
                Pruefe.Wahr(bild.ZoomCm(start, bart, figur, haar) == bild.ZoomCm(start, bart), $"Bild wie ohne Körper bei {bart} und {haar} cm");
            }
        }),
        ("Kopfvorschau: Der Zoom läuft stufenlos vom Gesicht zur ganzen Figur, Scheitel und Sohle bleiben im Bild", () =>
        {
            var bild = Vorschau();
            var figur = (Oben: 14f, Unten: -190f);
            Pruefe.Wahr(bild.ZoomCm(bild.StartCm, 0, figur) == (bild.StartCm, 0f), "Kopfansicht wie ohne Körper");
            Pruefe.Wahr(bild.ZoomCm(bild.NahCm, 0, figur).Mitte == 0, "nah aufs Gesicht");
            var ganz = bild.ZoomCm(1000, 0, figur);
            Pruefe.Wahr(ganz.Hoehe == KopfAusschnitt.FigurhoeheCm(figur), "weiter als die ganze Figur geht es nicht");
            Pruefe.Wahr(ganz.Mitte + ganz.Hoehe / 2 > figur.Oben && ganz.Mitte - ganz.Hoehe / 2 < figur.Unten, "ganze Figur im Bild");
            var vorher = bild.ZoomCm(bild.StartCm, 0, figur).Mitte;
            for (var h = bild.StartCm; h <= ganz.Hoehe; h += 5)
            {
                var (hoehe, mitte) = bild.ZoomCm(h, 0, figur);
                Pruefe.Wahr(mitte <= vorher && vorher - mitte < 4, $"kein Sprung bei {h} cm");
                Pruefe.Wahr(mitte + hoehe / 2 > figur.Oben, $"Scheitel im Bild bei {h} cm");
                vorher = mitte;
            }
            Pruefe.Wahr(bild.ZoomCm(1000, 0).Hoehe == bild.FernCm, "ohne Körper gilt die alte Grenze");
        }),
    };
}
