using Reichsgilde;

/// <summary>
/// Laterne in Stadtkleidung (27.12.2026): Sie hing am Skelett des Arbeitsmodells und verschwand mit ihm. Jetzt gibt es je Figur ein Licht, und
/// <see cref="Traglichtregel"/> sagt, an welcher Fassung es hängt.
/// </summary>
static class TraglichtTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Traglicht: nur im Dunkeln, nur wer draußen zu sehen ist, und nie der Träger am Hafen", () =>
        {
            Pruefe.Wahr(Traglichtregel.Traegt(1f, true, 0), "nachts unterwegs");
            Pruefe.Wahr(!Traglichtregel.Traegt(0.05f, true, 0), "bei Tag");
            Pruefe.Wahr(!Traglichtregel.Traegt(1f, false, 0), "nicht zu sehen");
            Pruefe.Wahr(!Traglichtregel.Traegt(1f, true, Traglichtregel.Hafentraeger), "Träger am Hafen");
            Pruefe.Wahr(Traglichtregel.Traegt(1f, true, Traglichtregel.Vorarbeiter), "Vorarbeiter");
        }),
        ("Traglicht: zwei von drei tragen eine Laterne, der Vorarbeiter immer", () =>
        {
            Pruefe.Gleich(200, Enumerable.Range(0, 300).Count(i => Traglichtregel.Laterne(0, (uint)i)), "von 300");
            Pruefe.Wahr(Enumerable.Range(0, 3).All(i => Traglichtregel.Laterne(Traglichtregel.Vorarbeiter, (uint)i)), "Vorarbeiter");
        }),
        ("Traglicht: hängt immer an der Fassung, die zu sehen ist", () =>
        {
            Pruefe.Gleich(Laternenhand.Arbeitsmodell, Traglichtregel.Hand(true, false, false, false), "nah bei der Arbeit");
            Pruefe.Gleich(Laternenhand.ArbeitGebacken, Traglichtregel.Hand(false, false, false, false), "fern ohne Stadtkleidung");
            Pruefe.Gleich(Laternenhand.Stadtkoerper, Traglichtregel.Hand(true, true, true, true), "nah in Stadtkleidung");
            Pruefe.Gleich(Laternenhand.Fernfassung, Traglichtregel.Hand(true, true, false, true), "nah, aber noch oder wieder die gebackene Kleidung");
            Pruefe.Gleich(Laternenhand.Fernfassung, Traglichtregel.Hand(false, true, true, true), "gebackene Stufe: der Stadtkörper ist mit dem Modell aus");
            Pruefe.Gleich(Laternenhand.Arbeitsmodell, Traglichtregel.Hand(true, true, false, false), "Kleidung noch nicht fertig, nah");
            Pruefe.Gleich(Laternenhand.ArbeitGebacken, Traglichtregel.Hand(false, true, false, false), "Kleidung noch nicht fertig, fern");
            Pruefe.Gleich(Laternenhand.ArbeitGebacken, Traglichtregel.Hand(false, false, false, true), "fern wieder bei der Arbeit");
        }),
        ("Traglicht: Die Laterne fehlt an keiner Fassung, die Fackel nur nah in Stadtkleidung", () =>
        {
            foreach (var hand in Enum.GetValues<Laternenhand>())
                foreach (var stufe in new[] { false, true })
                {
                    Pruefe.Wahr(Traglichtregel.Zeigt(true, hand, stufe), $"Laterne, {hand}, gebackene Stufe {stufe}");
                    var fehlt = hand == Laternenhand.Stadtkoerper || hand == Laternenhand.Fernfassung && !stufe;
                    Pruefe.Gleich(!fehlt, Traglichtregel.Zeigt(false, hand, stufe), $"Fackel, {hand}, gebackene Stufe {stufe}");
                }
        }),
        ("Traglicht: nie doppelt, je Figur ein Knoten und eine Lichtquelle, gestellt nach der Wahl der Fassung (am Quelltext)", () =>
        {
            var code = UmzugKameraTests.Skript("Stadtansicht.Nachtlichter.cs");
            var bauen = UmzugKameraTests.Methode(code, "private Traglicht? TraglichtBauen(");
            Pruefe.Gleich(2, bauen.Split("LichtKnoten(").Length, "ein Lichtknoten");
            Pruefe.Gleich(2, bauen.Split("_lichtquellen.Add(").Length, "eine Lichtquelle");
            Pruefe.Gleich(2, code.Split("wandert: true").Length, "sonst entsteht nirgends ein getragenes Licht");
            Pruefe.Wahr(UmzugKameraTests.Methode(code, "private void TraglichterStellen(").Contains("LaternenhandVon(f)", StringComparison.Ordinal), "die Regel wählt die Hand");
            var bild = UmzugKameraTests.Methode(UmzugKameraTests.Skript("Stadtansicht.cs"), "private void StrasseZeigen(");
            Pruefe.Wahr(bild.IndexOf("ProbeVatZeichnen();", StringComparison.Ordinal) is > 0 and var zeichnen
                        && bild.IndexOf("TraglichterStellen();", StringComparison.Ordinal) > zeichnen, "erst die Fassung, dann das Licht");
        }),
    };
}
