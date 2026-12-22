using Reichsgilde.Core;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;

/// <summary>Die frühere „Eisentür“ heißt „Verstärkte Eichentür“ (Nutzer, 22.12.2026). Nur der Anzeigename ist neu, die Kennung bleibt „Eisentuer“.</summary>
static class EichentuerNameTests
{
    const string Kennung = "Eisentuer", Name = "Verstärkte Eichentür";
    static readonly string Json = File.ReadAllText(Datenpfad.Wirtschaft());

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Verstärkte Eichentür: neuer Name bei allen zehn Berufen; Kennung, Preis, Spalte, Stufe und Wirkung wie bisher", () =>
        {
            var einrichtung = Wirtschaftsdaten.AusJson(Json).Werkstatt!.Einrichtung;
            var tueren = einrichtung.Values.SelectMany(liste => liste).Where(e => e.Kennung == Kennung).ToList();
            Pruefe.Gleich(10, einrichtung.Count);
            Pruefe.Gleich(10, tueren.Count);
            foreach (var t in tueren)
            {
                Pruefe.Gleich(Name, t.Name);
                Pruefe.Gleich(150.0, t.Preis);
                Pruefe.Gleich("Schutz & Personal", t.Spalte);
                Pruefe.Gleich(1, t.AbStufe);
                Pruefe.Ungefaehr(0.5, t.Wirkung.EinbruchFaktor, 1e-12);
            }
            Pruefe.Wahr(!Json.Contains("Eisentür"), "alter Name in wirtschaft.json");
        }),

        ("Verstärkte Eichentür: Ein Spielstand mit dem alten Namen lädt, die gekaufte Tür schützt weiter", () =>
        {
            var alt = Wirtschaftsdaten.AusJson(Json.Replace(Name, "Eisentür"));
            var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = 1400 }, wirtschaftsdaten: alt);
            var w = sim.Wirtschaft!;
            var k = w.KontoEroeffnen("Familie Fugger", startvermoegen: 20_000);
            var b = w.BetriebEroeffnen("Schmiede Fugger", Betriebsart.Schmiede, k, startkarren: "");
            Pruefe.Wahr(w.Ausfuehren(k, new EinrichtungKaufen(b.Name, Kennung)).Erfolg, "gekauft");

            var geladen = Speicherung.Laden(Speicherung.Speichern(sim, k)).Simulation.Wirtschaft!.Betriebe.Single(x => x.Name == b.Name);
            Pruefe.Wahr(geladen.HatEinrichtung(Kennung), "Tür nach dem Laden");
            Pruefe.Ungefaehr(0.5, geladen.EinbruchFaktor, 1e-12);
        }),
    };
}
