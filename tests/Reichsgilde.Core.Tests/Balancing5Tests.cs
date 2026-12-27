using Reichsgilde.Core.Wirtschaft;

// ═════════════════════════════════════════════════════════════════════════════
//  Balancing 5 (Datenversion 113, vom Nutzer freigegeben am 24.12.2026: BA-6 und BA-7; WIRTSCHAFTSMODELL „Balancing 5“)
//
//  Ablass noch billiger, dafür die Waren des Predigers insgesamt 5 statt 2 % teurer als bis Datenversion 111; Taschendiebe erbeuten 3,4 % weniger.
// ═════════════════════════════════════════════════════════════════════════════

static class Balancing5Tests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Balancing 5: Ablass 80 Gulden + 15 % vom Wert der Tat, Waren des Predigers 5 % teurer als bis Datenversion 111 (auf ganze Gulden), Taschendiebe 1,12 statt 1,16 Gulden je Minute; " +
         "kein anderer Preis, Wechselgebühr und Karrentempo unverändert; Datenpfad.WieVorBalancing5 gibt die alten Werte", () =>
        {
            var neu = Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft());
            var alt = Wirtschaftsdaten.AusJson(Datenpfad.WieVorBalancing5());
            var davor = Wirtschaftsdaten.AusJson(Datenpfad.WieVorBalancing4());
            Pruefe.Gleich(118, neu.Version);
            var prediger = neu.Art(Betriebsart.Kathedrale).Produkte;
            Pruefe.Gleich(7, prediger.Count);
            foreach (var ware in prediger)
                Pruefe.Gleich(Math.Round(davor.Waren[ware].Grundpreis * 1.05), neu.Waren[ware].Grundpreis, ware);
            foreach (var ware in alt.Waren.Keys.Except(prediger))
                Pruefe.Gleich(alt.Waren[ware].Grundpreis, neu.Waren[ware].Grundpreis, ware);

            Pruefe.Gleich((120.0, 0.25), (alt.Kirche!.Ablass.Grundpreis, alt.Kirche.Ablass.AnteilTat));
            Pruefe.Gleich((80.0, 0.15), (neu.Kirche!.Ablass.Grundpreis, neu.Kirche.Ablass.AnteilTat));
            Pruefe.Gleich((1.16, 1.12), (alt.Dieb!.Taschendiebstahl.BeuteJeMinute, neu.Dieb!.Taschendiebstahl.BeuteJeMinute));

            // Nicht freigegeben (BA-8): Wechselgebühr und Karrentempo (das stieg erst mit Datenversion 117, Heumarkt mit Ringfahrbahn; WieVorBalancing5 behält es)
            Pruefe.Gleich(0.0082, neu.Geldleiher!.Wechsel.Gebuehr);
            foreach (var (typ, karren) in alt.Logistik.Karren) Pruefe.Gleich(karren.Tempo, neu.Logistik.Karren[typ].Tempo, typ);
        }),
    };
}
