using Reichsgilde;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Karren am geschlossenen Stadttor (W-3 Paket 5, 20.12.2026): Schickt der Kern einen Karren nachts vom Markt ins Umland, schiebt er die Fahrt
/// bis zur Toröffnung auf (Zustand „zum Betrieb“, <c>Karren.WartetAmTor</c>). Der sichtbare Zug bleibt so lange am Markt, statt ohne Fahrt
/// vorauszulaufen, und fährt erst los, wenn der Kern ihn losschickt.
/// </summary>
static class KarrenTorwartenTests
{
    static Fahrprofil Eben(double laenge = 100, double meterJeMinute = 1) =>
        new(new List<Karrentempo.Stueck> { new(1, 1) }, laenge, meterJeMinute);

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Karrentor: Wartet der Kern nachts auf das Tor, bleibt der Zug am Markt; danach fährt er die ganze Rückfahrt", () =>
        {
            var weg = Eben(100, 1);
            var z = new Karrenzug();
            z.Weiter(0, KarrenZustand.ZumMarkt, weg, weg);
            z.Weiter(120, KarrenZustand.ZumMarkt, weg, weg);
            Pruefe.Gleich(Etappe.Markt, z.Etappe);
            // 20 Uhr: der Kern schickt ihn zurück, aber das Tor ist zu
            z.Weiter(180, KarrenZustand.ZumBetrieb, weg, weg, torWartet: true);
            Pruefe.Gleich(Etappe.Markt, z.Etappe);
            Pruefe.Ungefaehr(1, z.Weg(weg, weg), 1e-9);
            Pruefe.Ungefaehr(0, z.MeterJeMinute(weg, weg), 1e-9);
            // 4 Uhr: das Tor geht auf, er fährt los
            z.Weiter(30, KarrenZustand.ZumBetrieb, weg, weg);
            Pruefe.Gleich(Etappe.Zurueck, z.Etappe);
            Pruefe.Ungefaehr(0.7, z.Weg(weg, weg), 1e-9);
        });

        yield return ("Karrentor: Ohne Torwarten kehrt der Zug wie bisher sofort um (Gegenprobe)", () =>
        {
            var weg = Eben(100, 1);
            var z = new Karrenzug();
            z.Weiter(0, KarrenZustand.ZumMarkt, weg, weg);
            z.Weiter(120, KarrenZustand.ZumMarkt, weg, weg);
            z.Weiter(30, KarrenZustand.ZumBetrieb, weg, weg);
            Pruefe.Gleich(Etappe.Zurueck, z.Etappe);
            Pruefe.Ungefaehr(0.7, z.Weg(weg, weg), 1e-9);
        });

        yield return ("Karrentor: Abgleichen stellt einen am Tor wartenden Karren an den Markt, nicht auf den Rückweg", () =>
        {
            var weg = Eben(100, 1);
            var z = new Karrenzug();
            z.Abgleichen(KarrenZustand.ZumBetrieb, 1, weg, weg, torWartet: true);
            Pruefe.Gleich(Etappe.Markt, z.Etappe);
            z.Weiter(500, KarrenZustand.ZumBetrieb, weg, weg, torWartet: true);
            Pruefe.Gleich(Etappe.Markt, z.Etappe);
            z.Abgleichen(KarrenZustand.ZumBetrieb, 0.4, weg, weg);
            Pruefe.Gleich(Etappe.Zurueck, z.Etappe);
        });
    }
}
