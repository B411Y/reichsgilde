using Reichsgilde.Core;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using static MarktbuchungTests;

/// <summary>
/// Der Abstand zwischen Wagen desselben Hofs auf dem Weg zum Platz und heim (<see cref="Hofabstand"/>). Ob sie sich im Bild wirklich nirgends überdecken, prüft
/// <see cref="HeumarktPruefzielTests"/>; hier geht es um die Regel selbst.
/// </summary>
static class HofabstandTests
{
    static Marktsuche Suche(Stadtwirtschaft w, Karren x, long ab) => w.Marktbuchungen.Suchen(x, Fahrziel.Betrieb(x.Heimat), Fahrziel.Markt(Heumarkt), ab, 20);

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Hofabstand: drei Wagen vom selben Hof verletzen keine Regel; ein Wagen allein und einer vom Nachbarhof fahren wie bisher", () =>
        {
            foreach (var typ in BuchungsfahrtTests.Arten)
                foreach (var (hof, ort) in BuchungsfahrtTests.Hoefe)
                {
                    var (sim, w, k) = Stadt(8);
                    var ab = sim.Zeit.VergangeneMinuten + 10;
                    var buchungen = new List<Marktbuchung>();
                    for (var i = 0; i < 3; i++)
                    {
                        var x = Haus(w, k, ort, typ).Karren[0];
                        var b = Suche(w, x, ab).Buchung!;
                        if (i == 0) Pruefe.Gleich(ab, b.Abfahrt, $"{typ}, {hof}: der erste fährt sofort");
                        foreach (var a in buchungen) Pruefe.Gleich(null, w.Marktbuchungen.Verletzt(a, b) ?? w.Marktbuchungen.Verletzt(b, a), $"{typ}, {hof}, Wagen {i}");
                        w.Marktbuchungen.Eintragen(x, b);
                        buchungen.Add(b);
                    }
                }
        }),

        ("Hofabstand: zur selben Minute los geht nicht, in keiner Reihenfolge; weit genug auseinander schon", () =>
        {
            foreach (var typ in BuchungsfahrtTests.Arten)
            {
                var (sim, w, k) = Stadt(8);
                var ab = sim.Zeit.VergangeneMinuten + 10;
                Hofabstand.Hoffahrt Hinweg(long wann) => w.Hofzeiten(Suche(w, Haus(w, k, BuchungsfahrtTests.Hoefe[0].Ort, typ).Karren[0], wann).Buchung!, vomHalt: false).Single();
                var (erste, zweite, spaete) = (Hinweg(ab), Hinweg(ab), Hinweg(ab + 60));
                Pruefe.Wahr(!Hofabstand.Frei(erste, zweite) && !Hofabstand.Frei(zweite, erste), $"{typ}: zugleich los");
                Pruefe.Wahr(Hofabstand.Frei(erste, spaete) && Hofabstand.Frei(spaete, erste), $"{typ}: eine Stunde später");
            }
        }),

        ("Hofabstand: nach dem Laden sucht der nächste Wagen dieselbe Fahrt", () =>
        {
            foreach (var typ in BuchungsfahrtTests.Arten)
            {
                var (sim, w, k) = Stadt(8);
                var ab = sim.Zeit.VergangeneMinuten + 10;
                var ort = BuchungsfahrtTests.Hoefe[0].Ort;
                var wagen = Enumerable.Range(0, 3).Select(_ => Haus(w, k, ort, typ).Karren[0]).ToList();
                foreach (var x in wagen.Take(2)) w.Marktbuchungen.Eintragen(x, Suche(w, x, ab).Buchung!);
                static string Text(Marktbuchung b) => $"{b.Halt} {b.Abfahrt} {b.Ankunft} {b.HaltBis} {b.Daheim}";
                var vorher = Text(Suche(w, wagen[2], ab).Buchung!);
                var (sim2, _) = Speicherung.Laden(Speicherung.Speichern(sim, k, new DateTime(2026, 1, 1)));
                var w2 = sim2.Wirtschaft!;
                foreach (var x in wagen) w2.WegeFuerTestSetzen(w2.BetriebMitName(x.Heimat.Name)!, ort); // die Höfe setzt nur der Test, gespeichert sind sie nicht
                var dritter = w2.Betriebe.Single(b => b.Name == wagen[2].Heimat.Name).Karren[0];
                Pruefe.Gleich(vorher, Text(Suche(w2, dritter, ab).Buchung!), typ);
            }
        }),
    };
}
