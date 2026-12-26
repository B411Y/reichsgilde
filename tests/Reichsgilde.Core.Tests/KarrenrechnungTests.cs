using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde.Core.Tests;

public static class KarrenrechnungTests
{
    static void Ok(Befehlsergebnis e) => Pruefe.Wahr(e.Erfolg, e.Meldung);

    static (Simulation Sim, Stadtwirtschaft W, Konto K, Betrieb Haus, Betrieb Zweite) Aufbau()
    {
        var sim = new Simulation(Partieeinstellungen.Standard with
            {
                StartStatut = Fronstatut.FreieStadt, Siegbedingung = Siegbedingung.Endlos, KarrenSelbstFahren = true,
            },
            new Spielzeit(10 * 60 - Spielzeit.TagesbeginnMinute), Wirtschaftsdaten.AusJson(Datenpfad.OhneJahreszeiten()));
        var w = sim.Wirtschaft!;
        var k = w.KontoEroeffnen("Spieler", startvermoegen: 1_000_000);
        var haus = w.BetriebEroeffnen("Werkstatt B", Betriebsart.Giesserei, k, startkarren: "");
        var zweite = w.BetriebEroeffnen("Werkstatt A", Betriebsart.Giesserei, k, startkarren: "");
        foreach (var b in new[] { haus, zweite }) Ok(w.Ausfuehren(k, new KarrenKaufen(b.Name, "Pferdekarren")));
        Ok(w.Ausfuehren(k, new KarrenKaufen(haus.Name, "Handkarren")));
        Ok(w.Ausfuehren(k, new KarrenKaufen(haus.Name, "Handkarren")));
        return (sim, w, k, haus, zweite);
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Karrenfenster: eigene Betriebe zuerst der hiesige, dann Markt und unterwegs; jeder Karren genau einmal", () =>
        {
            var (sim, w, k, haus, zweite) = Aufbau();
            var gruppen = Karrenrechnung.Gruppen(w, k, haus);
            Pruefe.Gleich("Werkstatt B,Werkstatt A", string.Join(",", gruppen.Select(g => g.Titel)));
            Ok(w.Ausfuehren(k, new KarrenLosschicken(haus.Name, new[] { 1 }, null)));
            gruppen = Karrenrechnung.Gruppen(w, k, haus);
            Pruefe.Gleich("Werkstatt B,Werkstatt A,Unterwegs", string.Join(",", gruppen.Select(g => g.Titel)));
            for (var i = 0; i < 400 && haus.Karren[1].Unterwegs; i++) sim.Tick();
            gruppen = Karrenrechnung.Gruppen(w, k, haus);
            Pruefe.Gleich("Werkstatt B,Werkstatt A,Am Markt", string.Join(",", gruppen.Select(g => g.Titel)));
            Pruefe.Gleich(4, gruppen.Sum(g => g.Karren.Count));
            Pruefe.Gleich(4, gruppen.SelectMany(g => g.Karren).Select(e => e.Karren).Distinct().Count());
        });
        yield return ("Karrenfenster: Ladeflächen und passende Menge stimmen mit dem Kern überein (alle Karrenarten)", () =>
        {
            foreach (var typ in new[] { "Handkarren", "Pferdekarren", "Großer Pferdekarren" })
            {
                var (_, w, k, _, haus) = Aufbau();
                haus.Einlagern("Eisen", 500);
                haus.Einlagern("Silber", 3);
                var nr = haus.Karren.Count;
                Ok(w.Ausfuehren(k, new KarrenKaufen(haus.Name, typ)));
                var karren = haus.Karren[nr];
                var platz = Karrenrechnung.Lademenge(haus, karren, "Eisen");
                Pruefe.Gleich(karren.Daten.Sorten * karren.Daten.KapazitaetJeSorte, platz, typ);
                Pruefe.Wahr(w.KarrenBeladenVerboten(k, haus, nr, new Dictionary<string, int> { ["Eisen"] = platz }) is null, typ + ": passt");
                Pruefe.Wahr(w.KarrenBeladenVerboten(k, haus, nr, new Dictionary<string, int> { ["Eisen"] = platz + 1 }) is not null, typ + ": eins zu viel");
                Ok(w.Ausfuehren(k, new KarrenBeladen(haus.Name, nr, new Dictionary<string, int> { ["Silber"] = 3 })));
                Pruefe.Gleich(karren.Daten.Sorten, Karrenrechnung.Flaechen(karren).Count);
                Pruefe.Gleich((karren.Daten.Sorten - 1) * karren.Daten.KapazitaetJeSorte, Karrenrechnung.Lademenge(haus, karren, "Eisen"), typ);
            }
        });
        yield return ("Karrenfenster: eine Ware füllt mehrere Ladeflächen", () =>
        {
            var (_, w, k, haus, _) = Aufbau();
            var karren = haus.Karren[0]; // Pferdekarren
            var je = karren.Daten.KapazitaetJeSorte;
            haus.Einlagern("Eisen", je + 2);
            Ok(w.Ausfuehren(k, new KarrenBeladen(haus.Name, 0, new Dictionary<string, int> { ["Eisen"] = je + 2 })));
            Pruefe.Gleich($"Eisen {je},Eisen 2", string.Join(",", Karrenrechnung.Flaechen(karren).Take(2).Select(f => $"{f.Ware} {f.Menge}")));
        });
        yield return ("Karrenfenster: Abladen bietet höchstens den freien Lagerplatz an", () =>
        {
            var (_, w, k, haus, _) = Aufbau();
            var karren = haus.Karren[0];
            var max = haus.LagerKapazitaetJeWare;
            haus.Einlagern("Eisen", 10);
            Ok(w.Ausfuehren(k, new KarrenBeladen(haus.Name, 0, new Dictionary<string, int> { ["Eisen"] = 10 })));
            Pruefe.Gleich(10, Karrenrechnung.Abladmenge(haus, karren, "Eisen", 10));
            haus.Einlagern("Eisen", max - 4);
            Pruefe.Gleich(4, Karrenrechnung.Abladmenge(haus, karren, "Eisen", 10));
            haus.Einlagern("Eisen", 9); // übervoll
            Pruefe.Gleich(0, Karrenrechnung.Abladmenge(haus, karren, "Eisen", 10));
        });
        yield return ("Karrenfenster: Teilabladen als echter Befehl lässt den Rest auf dem Karren und das Lager an der Grenze", () =>
        {
            var (_, w, k, haus, _) = Aufbau();
            var karren = haus.Karren[0];
            var max = haus.LagerKapazitaetJeWare;
            haus.Einlagern("Eisen", 10);
            haus.Einlagern("Silber", 3);
            Ok(w.Ausfuehren(k, new KarrenBeladen(haus.Name, 0, new Dictionary<string, int> { ["Eisen"] = 10, ["Silber"] = 3 })));
            haus.Einlagern("Eisen", max - 4);
            Pruefe.Gleich("Eisen 6", string.Join(",", Karrenrechnung.OhnePlatz(haus, karren).Select(x => $"{x.Ware} {x.Menge}")));
            Ok(w.Ausfuehren(k, new KarrenAbladen(haus.Name, 0, Karrenrechnung.Abladbar(haus, karren))));
            Pruefe.Gleich(max, haus.ImLager("Eisen"));
            Pruefe.Gleich(3, haus.ImLager("Silber"));
            Pruefe.Gleich(6, karren.Ladung.GetValueOrDefault("Eisen"));
            Pruefe.Gleich(0, karren.Ladung.GetValueOrDefault("Silber"));
            Pruefe.Gleich(0, Karrenrechnung.Abladbar(haus, karren).Count);
        });
        yield return ("Karrenfenster: Auswahl bleibt am Karren, wenn ein anderer davor verkauft wird; gesendet wird die neue Nummer", () =>
        {
            var (_, w, k, haus, _) = Aufbau();
            var (vorn, gewaehlt, hinten) = (haus.Karren[0], haus.Karren[1], haus.Karren[2]);
            var auswahl = new HashSet<Karren> { gewaehlt };
            Ok(w.Ausfuehren(k, new KarrenVerkaufen(haus.Name, 0)));
            var jetzt = Karrenrechnung.Von(w, k, auswahl).Single();
            Pruefe.Gleich(0, jetzt.Nr);
            Ok(w.Ausfuehren(k, new KarrenLosschicken(haus.Name, new[] { jetzt.Nr }, null)));
            Pruefe.Wahr(gewaehlt.Unterwegs, "der gewählte fährt");
            Pruefe.Wahr(!hinten.Unterwegs && !vorn.Unterwegs, "kein anderer");
            Pruefe.Gleich(0, Karrenrechnung.Von(w, k, new HashSet<Karren> { vorn }).Count);
        });
        yield return ("Karrenfenster: Ziehen auf einen anderen Karren lädt dessen Menge", () =>
        {
            var (_, w, k, haus, _) = Aufbau();
            var (pferd, hand) = (haus.Karren[0], haus.Karren[1]);
            haus.Einlagern("Eisen", 30);
            var (beimGewaehlten, beimZiel) = (Karrenrechnung.Lademenge(haus, hand, "Eisen"), Karrenrechnung.Lademenge(haus, pferd, "Eisen"));
            Pruefe.Gleich(hand.Daten.KapazitaetJeSorte, beimGewaehlten);
            Pruefe.Gleich(30, beimZiel);
            var ziel = Karrenrechnung.Von(w, k, new[] { pferd }).Single();
            Ok(w.Ausfuehren(k, new KarrenBeladen(ziel.Heimat.Name, ziel.Nr, new Dictionary<string, int> { ["Eisen"] = beimZiel })));
            Pruefe.Gleich(30, pferd.Ladung.GetValueOrDefault("Eisen"));
            Pruefe.Gleich(0, hand.Ladung.Count);
        });
        yield return ("Karrenfenster: eine geplante Fracht zählt in der Geleitvorschau als Ladung", () =>
        {
            var (_, w, _, haus, _) = Aufbau();
            var karren = haus.Karren[0];
            Pruefe.Gleich(0, new Geleitladung().Dazu(w, karren, true).Beladen);
            var mit = new Geleitladung().Dazu(w, karren, true, "Eisen", 5);
            Pruefe.Gleich(1, mit.Beladen);
            Pruefe.Wahr(mit.WertImUmland > 0, "Wert der Fracht");
        });
        yield return ("Karrenfenster: Balken grün mit Platz, rot wenn voll", () =>
        {
            Pruefe.Gleich((0.5f, false), Karrenrechnung.Balken(10, 20));
            Pruefe.Gleich((1f, true), Karrenrechnung.Balken(20, 20));
            Pruefe.Gleich((1f, true), Karrenrechnung.Balken(45, 40));
            Pruefe.Gleich((0f, false), Karrenrechnung.Balken(0, 40));
        });
    }
}
