using Reichsgilde.Core.Wirtschaft;

// ═════════════════════════════════════════════════════════════════════════════
//  Balancing 4 (Datenversion 112, vom Nutzer freigegeben am 23.12.2026; WIRTSCHAFTSMODELL „Balancing 4“)
//
//  Holzwaren rund 3 % teurer, Ablass billiger und dafür die Waren des Predigers höchstens 2 % teurer, Amtsgehälter ein Viertel niedriger.
// ═════════════════════════════════════════════════════════════════════════════

static class Balancing4Tests
{
    static readonly string[] Holzwaren = { "Holzzapfen", "Schemel", "Truhe", "Gehstock", "Armbrust", "Schrank", "Prunktruhe" };
    static readonly string[] Predigerwaren = { "Papier", "Kerze", "Lehrschrift", "Hetzschrift", "Psalter", "Stundenbuch", "Reliquiar" };

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Balancing 4: Holzwaren 3 % teurer (auf ganze Gulden), Waren des Predigers höchstens 2 %, Ablass 120 Gulden + ein Viertel vom Wert der Tat (vorher 250 + halber Wert), Amtsgehälter drei Viertel; sonst kein Preis geändert; " +
         "Datenpfad.WieVorBalancing4 gibt die alten Werte", () =>
        {
            var neu = Wirtschaftsdaten.AusJson(Datenpfad.WieVorBalancing5()); // die Werte von Datenversion 112; was seither anders ist, prüft Balancing5Tests
            var alt = Wirtschaftsdaten.AusJson(Datenpfad.WieVorBalancing4());
            Pruefe.Gleich(string.Join("|", Holzwaren), string.Join("|", neu.Art(Betriebsart.Saegewerk).Produkte)); // alle Waren des Tischlers
            Pruefe.Gleich(string.Join("|", Predigerwaren), string.Join("|", neu.Art(Betriebsart.Kathedrale).Produkte));
            foreach (var ware in Holzwaren)
                Pruefe.Gleich(Math.Round(alt.Waren[ware].Grundpreis * 1.03), neu.Waren[ware].Grundpreis, ware);
            foreach (var ware in Predigerwaren)
                Pruefe.Gleich(Math.Floor(alt.Waren[ware].Grundpreis * 1.02), neu.Waren[ware].Grundpreis, ware);
            foreach (var ware in alt.Waren.Keys.Except(Holzwaren).Except(Predigerwaren))
                Pruefe.Gleich(alt.Waren[ware].Grundpreis, neu.Waren[ware].Grundpreis, ware);

            Pruefe.Gleich((250.0, 0.5), (alt.Kirche!.Ablass.Grundpreis, alt.Kirche.Ablass.AnteilTat));
            Pruefe.Gleich((120.0, 0.25), (neu.Kirche!.Ablass.Grundpreis, neu.Kirche.Ablass.AnteilTat));

            // Ein Viertel weniger, auf ganze Gulden abgerundet: 800/500/300/150 → 600/375/225/112
            foreach (var amt in neu.Politik.Aemter)
                Pruefe.Gleich(Math.Floor(alt.Politik.Aemter.Single(a => a.Name == amt.Name).Einkommen * 0.75), amt.Einkommen, amt.Name);
            Pruefe.Gleich(2024.0, neu.Politik.Aemter.Sum(a => a.Einkommen));
        }),
    };
}
