using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde.Core.Tests;

/// <summary>„Karren schicken“ im Werkstattfenster: der Vorschlag (<see cref="Marktrechnung.Fracht"/>) und die Fahrt mit den gewöhnlichen Befehlen.</summary>
public static class KarrenSchickenTests
{
    static readonly string Json = Datenpfad.OhneJahreszeiten();

    static (Simulation Sim, Stadtwirtschaft W, Konto K, Betrieb B) Aufbau()
    {
        var sim = new Simulation(Partieeinstellungen.Standard with
            {
                StartStatut = Fronstatut.FreieStadt, Siegbedingung = Siegbedingung.Endlos, KarrenSelbstFahren = true,
            },
            new Spielzeit(10 * 60 - Spielzeit.TagesbeginnMinute), Wirtschaftsdaten.AusJson(Json));
        var w = sim.Wirtschaft!;
        var k = w.KontoEroeffnen("Spieler", startvermoegen: 4000);
        var b = w.BetriebEroeffnen("Goldschmiede", Betriebsart.Goldschmiede, k);
        if (b.Karren.Count == 0) Pruefe.Wahr(w.Ausfuehren(k, new KarrenKaufen(b.Name, w.Daten.Logistik.Karren.Keys.First())).Erfolg, "Karren gekauft");
        return (sim, w, k, b);
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Karren schicken: Vorschlag laden, losschicken – der Karren kommt mit der Ware am Markt an, der Bestand sinkt um die Ladung", () =>
        {
            var (sim, w, k, b) = Aufbau();
            var ware = b.Artdaten.Produkte.First();
            b.Einlagern(ware, b.LagerKapazitaetJeWare);

            var f = Marktrechnung.Fracht(w, k, b, null, out _) ?? throw new Exception("kein Vorschlag");
            Pruefe.Gleich(ware, f.Ware, "die volle Ware");
            Pruefe.Gleich(Math.Min(b.LagerKapazitaetJeWare, Marktrechnung.Platz(b.Karren[f.Nr], ware)), f.Menge, "so viel wie der Karren fasst");

            var vorher = b.ImLager(ware);
            Pruefe.Wahr(w.Ausfuehren(k, new KarrenBeladen(b.Name, f.Nr, new Dictionary<string, int> { [f.Ware] = f.Menge })).Erfolg, "beladen");
            Pruefe.Gleich(vorher - f.Menge, b.ImLager(ware), "Bestand nach dem Laden");
            Pruefe.Wahr(w.Ausfuehren(k, new KarrenLosschicken(b.Name, new[] { f.Nr }, null)).Erfolg, "losgeschickt");
            for (var i = 0; i < 2000 && b.Karren[f.Nr].Zustand != KarrenZustand.AmMarkt; i++) sim.Tick();
            Pruefe.Gleich(KarrenZustand.AmMarkt, b.Karren[f.Nr].Zustand, "am Markt angekommen");
            Pruefe.Gleich(f.Menge, b.Karren[f.Nr].Ladung.GetValueOrDefault(ware), "Ladung am Markt");
        });

        yield return ("Karren schicken: die gewählte volle Ware geht vor; ohne freien Karren oder volle Ware gibt es einen Grund", () =>
        {
            var (_, w, k, b) = Aufbau();
            Pruefe.Wahr(Marktrechnung.Fracht(w, k, b, null, out var leer) is null && leer.Length > 0, "nichts voll");
            var waren = b.Artdaten.Produkte.Take(2).ToList();
            foreach (var ware in waren) b.Einlagern(ware, b.LagerKapazitaetJeWare);
            Pruefe.Gleich(waren[1], Marktrechnung.Fracht(w, k, b, waren[1], out _)!.Value.Ware, "gewählte Zeile");

            var alle = Enumerable.Range(0, b.Karren.Count).ToArray();
            Pruefe.Wahr(w.Ausfuehren(k, new KarrenLosschicken(b.Name, alle, null)).Erfolg, "alle fort");
            Pruefe.Wahr(Marktrechnung.Fracht(w, k, b, null, out var fort) is null && fort.StartsWith("Kein freier Karren"), "kein freier Karren");
        });
    }
}
