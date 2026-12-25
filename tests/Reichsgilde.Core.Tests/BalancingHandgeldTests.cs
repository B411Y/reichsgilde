using Reichsgilde.Core.Wirtschaft;

// ═════════════════════════════════════════════════════════════════════════════
//  Balancing nach dem Handgeld (Datenversion 75, 9.11.2026; WIRTSCHAFTSMODELL „Balancing nach dem Handgeld“)
//
//  Dieb: Taschendiebe werden seltener gefasst (0,012 → 0,009 je Stunde) – jeder Fang kostet seit dem Handgeld (#371) einen Ersatz mit 100 Gulden
//  und bringt eine Spur vor Gericht. Parfumeur: die Waren der Duftwerkstatt etwas billiger (Moschusduft 226 → 220, Fechterduft 215 → 210).
// ═════════════════════════════════════════════════════════════════════════════

static class BalancingHandgeldTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Balancing nach dem Handgeld: Daten – Taschendiebe 0,009 je Stunde gefasst (seit Datenversion 101 0,03, Stufen 1; 0,33; 0,2), Moschusduft 220, Fechterduft 210 (Datenversion 75; das Vermächtnis 35 % galt bis Datenversion 75); " +
         "Datenpfad.WieVorBalancingHandgeld gibt die alten Werte", () =>
        {
            var d = Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft());
            Pruefe.Gleich(115, d.Version);
            Pruefe.Ungefaehr(0.03, d.Dieb!.Taschendiebstahl.FangJeStunde, 1e-12); // 0,009 bis Datenversion 100
            Pruefe.Gleich(220.0, d.Waren["Moschusduft"].Grundpreis);
            Pruefe.Gleich(210.0, d.Waren["Fechterduft"].Grundpreis);
            Pruefe.Ungefaehr(0.2, d.Lebensweise!.Vermaechtnis, 1e-12); // Völker: 0,35 bis Datenversion 75, wieder 0,2 ab 76 (Nutzer 9.11.2026)
            // sonst unverändert: Beute je Stufe (Fang je Stufe seit Datenversion 101 1; 0,33; 0,2), die Blume der Zwietracht (Stufe 1) und der Heiligenduft (Stufe 3)
            Pruefe.Ungefaehr(1.12, d.Dieb.Taschendiebstahl.BeuteJeMinute, 1e-12); // 1,16 bis Datenversion 112 (Balancing 5)
            Pruefe.Gleich("1 0,33 0,2", string.Join(" ", d.Dieb.Taschendiebstahl.FangJeStufe.Select(x => x.ToString(System.Globalization.CultureInfo.GetCultureInfo("de-DE")))));
            Pruefe.Gleich(124.0, d.Waren["Blume der Zwietracht"].Grundpreis);
            Pruefe.Gleich(384.0, d.Waren["Heiligenduft"].Grundpreis);

            var alt = Wirtschaftsdaten.AusJson(Datenpfad.WieVorBalancingHandgeld());
            Pruefe.Ungefaehr(0.012, alt.Dieb!.Taschendiebstahl.FangJeStunde, 1e-12);
            Pruefe.Gleich(226.0, alt.Waren["Moschusduft"].Grundpreis);
            Pruefe.Gleich(215.0, alt.Waren["Fechterduft"].Grundpreis);
            Pruefe.Ungefaehr(0.2, alt.Lebensweise!.Vermaechtnis, 1e-12);
        }),
    };
}
