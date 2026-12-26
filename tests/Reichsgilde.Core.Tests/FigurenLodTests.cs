using Reichsgilde;

/// <summary>
/// Detailstufen der Figuren mit Fingerknochen (Darstellung, <c>game/scripts/FigurenLod.cs</c>, hier mitübersetzt): Innenräume immer Nah,
/// Stadt nach Zoom (Nah bis zur nächsten Zoomstufe, Fern ab der VAT-Grenze), Ego-Ansicht nach Abstand; Hysterese gegen Flattern; das
/// Fingergewicht blendet weich über.
/// </summary>
static class FigurenLodTests
{
    const float Vat = 43f;

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Figuren-LOD: Innenraum immer Nah, Stadt nach Zoom: nächste Zoomstufe Nah, dazwischen Mittel, ab der VAT-Grenze Fern", () =>
        {
            Pruefe.Gleich(FigurStufe.Nah, FigurenLod.Waehlen(FigurStufe.Fern, true, 100f, Vat));
            Pruefe.Gleich(FigurStufe.Nah, FigurenLod.Waehlen(FigurStufe.Mittel, false, 20f, Vat));
            Pruefe.Gleich(FigurStufe.Mittel, FigurenLod.Waehlen(FigurStufe.Mittel, false, 35f, Vat));
            Pruefe.Gleich(FigurStufe.Fern, FigurenLod.Waehlen(FigurStufe.Mittel, false, 50f, Vat));
            Pruefe.Gleich(FigurStufe.Fern, FigurenLod.Waehlen(FigurStufe.Nah, false, Vat, Vat));
        }),
        ("Figuren-LOD: Hysterese an der Grenze Nah/Mittel – kein Wechsel beim Wackeln um die Grenze (Gegenprobe: weit genug wechselt es)", () =>
        {
            var g = FigurenLod.NahBisZoom;
            // knapp über der Grenze: wer Nah ist, bleibt Nah; wer Mittel ist, bleibt Mittel
            Pruefe.Gleich(FigurStufe.Nah, FigurenLod.Waehlen(FigurStufe.Nah, false, g * 1.05f, Vat));
            Pruefe.Gleich(FigurStufe.Mittel, FigurenLod.Waehlen(FigurStufe.Mittel, false, g * 0.95f, Vat));
            // Wackeln zwischen 0,95 und 1,05 der Grenze ändert die Stufe nie
            foreach (var start in new[] { FigurStufe.Nah, FigurStufe.Mittel })
            {
                var s = start;
                for (var i = 0; i < 20; i++)
                    s = FigurenLod.Waehlen(s, false, g * (i % 2 == 0 ? 0.95f : 1.05f), Vat);
                Pruefe.Gleich(start, s, $"Wackeln ab {start}");
            }
            // weit genug: es wechselt
            Pruefe.Gleich(FigurStufe.Mittel, FigurenLod.Waehlen(FigurStufe.Nah, false, g * 1.2f, Vat));
            Pruefe.Gleich(FigurStufe.Nah, FigurenLod.Waehlen(FigurStufe.Mittel, false, g * 0.8f, Vat));
        }),
        ("Figuren-LOD: Ego-Ansicht nach Abstand (Zoom zählt nicht), mit Hysterese", () =>
        {
            var a = FigurenLod.EgoNahAbstand;
            Pruefe.Gleich(FigurStufe.Nah, FigurenLod.Waehlen(FigurStufe.Mittel, false, 100f, Vat, a * 0.5f));
            Pruefe.Gleich(FigurStufe.Mittel, FigurenLod.Waehlen(FigurStufe.Nah, false, 10f, Vat, a * 1.5f));
            Pruefe.Gleich(FigurStufe.Nah, FigurenLod.Waehlen(FigurStufe.Nah, false, 100f, Vat, a * 1.05f));
            Pruefe.Gleich(FigurStufe.Mittel, FigurenLod.Waehlen(FigurStufe.Mittel, false, 100f, Vat, a * 0.95f));
        }),
        ("Figuren-LOD: Fingergewicht blendet in der Überblendzeit weich über und bleibt in 0..1; Finger werden nur in Nah oder beim Überblenden gerechnet", () =>
        {
            var w = 0f;
            var schritte = 0;
            while (w < 1f && schritte < 1000) { w = FigurenLod.FingerGewicht(w, FigurStufe.Nah, 1f / 60f); schritte++; }
            Pruefe.Gleich(1f, w);
            Pruefe.Wahr(System.Math.Abs(schritte - FigurenLod.Ueberblendung * 60f) <= 1f, $"Überblendung in {schritte} Bildern");
            var halb = FigurenLod.FingerGewicht(1f, FigurStufe.Mittel, FigurenLod.Ueberblendung / 2f);
            Pruefe.Ungefaehr(0.5, halb, 1e-5);
            Pruefe.Wahr(FigurenLod.FingerRechnen(FigurStufe.Mittel, halb), "beim Überblenden noch gerechnet");
            Pruefe.Gleich(0f, FigurenLod.FingerGewicht(halb, FigurStufe.Fern, 10f));
            Pruefe.Wahr(!FigurenLod.FingerRechnen(FigurStufe.Mittel, 0f), "Mittel ohne Überblendung: keine Finger");
            Pruefe.Wahr(FigurenLod.FingerRechnen(FigurStufe.Nah, 0f), "Nah: Finger");
        }),
        ("Figuren-LOD: Raumfiguren bekommen jedes Bild eine neue Haltung, in der Pause keine; alle anderen bleiben gestaffelt", () =>
        {
            int Zahl(bool sofort, bool raum, double zeit, int teiler) => Enumerable.Range(0, 36).Count(bild => FigurenLod.HaltungJetzt(sofort, raum, zeit, bild, 7, teiler));
            foreach (var teiler in new[] { 1, 2, 3, 6, 9 })
            {
                Pruefe.Gleich(36, Zahl(false, true, 0.016, teiler)); // Raumfigur, der Stadtzoom zählt nicht
                Pruefe.Gleich(0, Zahl(false, true, 0, teiler));      // Pause: dieselbe Haltung nicht noch einmal rechnen
                Pruefe.Gleich(36, Zahl(true, true, 0, teiler));      // neue Bewegung auch in der Pause sofort
                Pruefe.Gleich(36 / teiler, Zahl(false, false, 0.016, teiler)); // Gegenprobe: Stadt wie bisher
                Pruefe.Gleich(36 / teiler, Zahl(false, false, 0, teiler));
                Pruefe.Gleich(36, Zahl(true, false, 0.016, teiler));
            }
        }),
        ("Figuren-LOD: Raumfiguren rechnen ab 119 Bildern je Sekunde nur jedes zweite, dritte usw. Bild, in gleichen Abständen und mindestens rund 60-mal", () =>
        {
            foreach (var (rate, soll) in new[] { (20, 1), (30, 1), (60, 1), (75, 1), (100, 1), (118, 1), (120, 2), (144, 2), (165, 2), (180, 3), (240, 4), (500, 8) })
            {
                Pruefe.Gleich(soll, FigurenLod.RaumTeiler(1, 1.0 / rate));
                Pruefe.Wahr(rate < 60 ? soll == 1 : rate / (double)soll >= 58, $"{rate} Bilder: mindestens rund 60 Haltungen");
            }
            // Gleichmäßig: zwischen zwei Haltungen liegen immer gleich viele Bilder, und zwei Figuren wechseln sich ab
            foreach (var teiler in new[] { 1, 2, 3, 4 })
            {
                int[] Bilder(int reihe) => Enumerable.Range(1, 60).Where(bild => FigurenLod.HaltungJetzt(false, true, 0.007, bild, reihe, 9, teiler)).ToArray();
                var erste = Bilder(0);
                Pruefe.Gleich(60 / teiler, erste.Length);
                Pruefe.Wahr(erste.Zip(erste.Skip(1), (a, b) => b - a).All(d => d == teiler), "gleicher Abstand");
                if (teiler > 1) Pruefe.Wahr(!erste.Intersect(Bilder(1)).Any(), "zwei Figuren nie im selben Bild");
            }
            // In der Pause nie, auch nicht an einem Bild, an dem sie dran wäre; die Stadt achtet nicht auf den Raumteiler
            Pruefe.Wahr(Enumerable.Range(0, 12).All(bild => !FigurenLod.HaltungJetzt(false, true, 0, bild, 0, 1, 2)), "Pause still");
            Pruefe.Gleich(12, Enumerable.Range(0, 12).Count(bild => FigurenLod.HaltungJetzt(false, false, 0.007, bild, 0, 1, 2)));
        }),
        ("Figuren-LOD: Der Raumteiler springt an der Grenze nicht hin und her und folgt einem Einbruch der Bildrate schnell", () =>
        {
            Pruefe.Gleich(2, FigurenLod.RaumTeiler(2, 1 / 117.0)); // Hysterese
            Pruefe.Gleich(1, FigurenLod.RaumTeiler(2, 1 / 115.0));
            Pruefe.Gleich(1, FigurenLod.RaumTeiler(1, 1 / 118.0));
            Pruefe.Gleich(3, FigurenLod.RaumTeiler(3, 0)); // ohne Zeit keine Änderung
            // Von 240 auf 60 Bilder je Sekunde: nach einer Sekunde wieder jedes Bild
            var (mittel, teiler, wechsel) = (1 / 240.0, 4, 0);
            for (var i = 0; i < 60; i++)
            {
                mittel = FigurenLod.BildzeitMittel(mittel, 1 / 60.0);
                var neu = FigurenLod.RaumTeiler(teiler, mittel);
                if (neu != teiler) wechsel++;
                Pruefe.Wahr(neu <= teiler, "nur in eine Richtung");
                teiler = neu;
            }
            Pruefe.Gleich(1, teiler);
            Pruefe.Wahr(wechsel <= 3, "höchstens drei Wechsel");
            // 120 Bilder je Sekunde mit ±10 % Schwankung: kein Hin und Her
            (mittel, teiler, wechsel) = (1 / 120.0, 2, 0);
            for (var i = 0; i < 600; i++)
            {
                mittel = FigurenLod.BildzeitMittel(mittel, (i % 2 == 0 ? 1.1 : 0.9) / 120.0);
                var neu = FigurenLod.RaumTeiler(teiler, mittel);
                if (neu != teiler) wechsel++;
                teiler = neu;
            }
            Pruefe.Gleich(0, wechsel);
        }),
        ("Figuren-LOD: Bricht die Bildrate plötzlich ein, wartet eine Raumfigur nie lange auf ihre nächste Haltung", () =>
        {
            // von → nach Bildern je Sekunde: längster Abstand zweier Haltungen nach dem Wechsel, über alle Startlagen
            foreach (var (von, nach) in new[] { (240, 60), (240, 30), (180, 75), (120, 60), (500, 60), (119, 116), (178, 174), (238, 232), (60, 240), (116, 119), (174, 180), (232, 238) })
                for (var reihe = 0; reihe < 8; reihe++)
                {
                    var (mittel, teiler, gespart, laengster) = (1.0 / von, FigurenLod.RaumTeiler(1, 1.0 / von), 0.0, 0.0);
                    for (var bild = 1; bild <= 600; bild++)
                    {
                        var zeit = 1.0 / (bild <= 100 ? von : nach);
                        mittel = FigurenLod.BildzeitMittel(mittel, zeit);
                        teiler = FigurenLod.RaumTeiler(teiler, mittel);
                        gespart += zeit;
                        if (bild > 100) laengster = System.Math.Max(laengster, gespart);
                        if (FigurenLod.HaltungJetzt(false, true, zeit, bild, reihe, 9, teiler, gespart)) gespart = 0;
                    }
                    // Das erste langsame Bild lässt sich nicht vorhersehen: Es kommt höchstens zur erlaubten Wartezeit dazu
                    Pruefe.Wahr(laengster <= FigurenLod.RaumWarten + 1.0 / nach, $"{von} auf {nach}, Reihe {reihe}: {laengster * 1000:0.0} ms");
                }
            // Ruhige Bildrate mit ±10 % Schwankung: das frühere Drankommen greift nie, der Takt bleibt gleichmäßig
            foreach (var (rate, teiler) in new[] { (120, 2), (144, 2), (180, 3), (240, 4) })
            {
                var (gespart, letztes) = (0.0, 0);
                for (var bild = 1; bild <= 240; bild++)
                {
                    var zeit = (bild % 2 == 0 ? 1.1 : 0.9) / rate;
                    gespart += zeit;
                    if (!FigurenLod.HaltungJetzt(false, true, zeit, bild, 0, 9, teiler, gespart)) continue;
                    Pruefe.Wahr(bild - letztes == teiler, $"{rate} Bilder: Abstand {bild - letztes}");
                    (gespart, letztes) = (0, bild);
                }
            }
        }),
    };
}
