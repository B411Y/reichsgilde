using static Reichsgilde.Raubbild;

/// <summary>Überfallbild (W-3 Paket 9): geraubte Ladung stadtauswärts bis zur Überfallstelle draußen, sonst gilt der Kern.</summary>
static class RaubbildTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Raubbild: Überfallstelle bei zwei Dritteln des Außenwegs, 25 m von der Mauer, spätestens 5 m vor dem Hof", () =>
        {
            float Gerade(float m) => 90f - m; // Weg führt gerade von der Mauer weg: Tor bei 90 m vom Hof
            Pruefe.Gleich((float?)30f, UeberfallMeter(90f, Gerade), "offene Straße: zwei Drittel draußen (Mauer 60 m entfernt)");
            float Entlang(float m) => (90f - m) * 0.3f; // Weg läuft lange an der Mauer entlang
            var stelle = UeberfallMeter(90f, Entlang)!.Value;
            Pruefe.Wahr(Entlang(stelle) >= MauerAbstand && stelle < 30f, "an der Mauer entlang: weiter hinaus, bis 25 m Abstand");
            Pruefe.Gleich((float?)VorDemHof, UeberfallMeter(20f, _ => 3f), "Abstand nie erreicht: 5 m vor dem Hof");
            Pruefe.Gleich((float?)4f, UeberfallMeter(8f, _ => 3f), "sehr kurzer Weg: halbe Strecke");
            Pruefe.Gleich((float?)null, UeberfallMeter(null, _ => 100f), "keine Mauer");
        }),
        ("Raubbild: ohne Raub zeigt das Bild immer den Kern", () =>
        {
            Pruefe.Gleich((2, 0), Schritt(0, 0, 2, false, true, true, false), "beladen");
            Pruefe.Gleich((0, 0), Schritt(0, 2, 0, false, true, true, false), "am Markt verkauft bzw. abgeladen");
            Pruefe.Gleich((1, 0), Schritt(0, 3, 1, false, true, true, false), "Teil abgeladen");
        }),
        ("Raubbild: Raub stadtauswärts hält die gezeigte Ladung bis zur Überfallstelle", () =>
        {
            var (zeigen, halten) = Schritt(0, 3, 0, true, true, true, false);
            Pruefe.Gleich((3, 3), (zeigen, halten), "Raub bei der Abfahrt am Markt");
            (zeigen, halten) = Schritt(halten, zeigen, 0, false, true, true, false);
            Pruefe.Gleich((3, 3), (zeigen, halten), "noch vor der Stelle, Vorfall schon älter");
            (zeigen, halten) = Schritt(halten, zeigen, 0, false, true, false, false);
            Pruefe.Gleich((0, 0), (zeigen, halten), "an der Überfallstelle leer");
            Pruefe.Gleich((0, 0), Schritt(halten, zeigen, 0, false, true, true, false), "einmal losgelassen bleibt es beim Kern");
        }),
        ("Raubbild: keine Ware erfinden, keine Haltung ohne Mauer, stadteinwärts, neu oder bei neuer Ladung", () =>
        {
            Pruefe.Gleich((0, 0), Schritt(0, 0, 0, true, true, true, false), "nichts gezeigt (geladen und geraubt im selben Takt)");
            Pruefe.Gleich((0, 0), Schritt(0, -1, 0, true, true, true, false), "noch nie gezeigt (Spielstand geladen)");
            Pruefe.Gleich((0, 0), Schritt(0, 2, 0, true, true, false, false), "ohne Mauer bzw. schon hinter der Stelle");
            Pruefe.Gleich((0, 0), Schritt(0, 2, 0, true, false, true, false), "stadteinwärts: Raub am Hof im Umland, leere Einfahrt");
            Pruefe.Gleich((0, 0), Schritt(0, 2, 0, true, true, true, true), "neu gesetzt");
            Pruefe.Gleich((0, 0), Schritt(2, 2, 0, false, true, true, true), "gehalten, dann neu gesetzt");
            Pruefe.Gleich((0, 0), Schritt(2, 2, 0, false, false, true, false), "gehalten, dann Fahrtwechsel");
            Pruefe.Gleich((1, 0), Schritt(2, 2, 1, false, true, true, false), "gehalten, dann neue Ladung vom Kern");
        }),
    };
}
