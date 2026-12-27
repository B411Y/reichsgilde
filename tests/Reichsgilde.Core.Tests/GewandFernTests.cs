using Reichsgilde;

static class GewandFernTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Stadtgewand: jeder Körper verweist auf seinen Fünfersatz, fehlende Daten bleiben aus", () =>
        {
            Pruefe.Gleich(new FigurenLod.Gewandsatz(false, 0), FigurenLod.Gewand(0)!);
            Pruefe.Gleich(new FigurenLod.Gewandsatz(true, 5), FigurenLod.Gewand(1)!);
            foreach (int mann in new[] { 4, 6, 8 })
                Pruefe.Gleich(new FigurenLod.Gewandsatz(false, 0), FigurenLod.Gewand(mann)!, $"Art {mann}");
            foreach (int frau in new[] { 5, 7, 9 })
                Pruefe.Gleich(new FigurenLod.Gewandsatz(true, 5), FigurenLod.Gewand(frau)!, $"Art {frau}: langes Kleid wie die Menschenfrau");
            foreach (int art in new[] { -1, 2, 3, 1000 })
                Pruefe.Wahr(FigurenLod.Gewand(art) is null, $"kein Schnitt für {art}");
        }),
        ("Stadtgewand: Zoomfahrt mit Hysterese in beiden Richtungen", () =>
        {
            bool fern = false;
            foreach (var (zoom, erwartet) in new[] { (20, false), (25, false), (28, false), (29, true),
                         (50, true), (55, true), (28, true), (27, true), (26, false), (28, false), (20, false) })
            {
                fern = FigurenLod.GewandFern(fern, zoom, 0);
                Pruefe.Gleich(erwartet, fern, $"Zoom {zoom}");
            }
        }),
        ("Stadtgewand: Bildmitte bei 25 nah, Rand fern, kein Flackern bei Kamerafahrt", () =>
        {
            Pruefe.Gleich(false, FigurenLod.GewandFern(true, 25, 3));
            Pruefe.Gleich(true, FigurenLod.GewandFern(false, 25, 8));
            foreach (bool bisher in new[] { true, false })
                foreach (float abstand in new[] { 4f, 5f, 7.9f, 6f })
                    Pruefe.Gleich(bisher, FigurenLod.GewandFern(bisher, 25, abstand));
        }),
        ("Stadtgewand: Ein Nahkörper auf Vorrat entsteht nur im schmalen Band vor der Grenze", () =>
        {
            Pruefe.Gleich(true, FigurenLod.NahBald(25, 6.5f));
            Pruefe.Gleich(false, FigurenLod.NahBald(25, 8));
            Pruefe.Gleich(false, FigurenLod.NahBald(50, 0));
            // Wer gerade erst fern geworden ist (ab 29), bekommt nicht gleich wieder einen auf Vorrat.
            for (float zoom = 20; zoom < 60; zoom += .25f)
                if (FigurenLod.GewandFern(false, zoom, 0)) Pruefe.Gleich(false, FigurenLod.NahBald(zoom, 0), $"Zoom {zoom}");
        }),
    };
}
