using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

// ─────────────────────────────────────────────────────────────────────────────
//  Einebnung (24.11.2026) unter den Häusern der Zeilen: Kulissen und Einwohnerhäuser standen bis Datenversion 101 als Gebäude in der Karte und
//  wurden dort eingeebnet. Seit den Häuserzeilen kommen sie aus dem Bauwesen – das Gelände unter ihnen wird weiter eingeebnet.
// ─────────────────────────────────────────────────────────────────────────────

static class EinebnungZeilenTests
{
    static Stadtwirtschaft Koeln(string json)
    {
        var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos }, wirtschaftsdaten: Wirtschaftsdaten.AusJson(json));
        sim.Wirtschaft!.KarteSetzen(Stadtkarte.AusDatei(Datenpfad.Karte("koeln")));
        return sim.Wirtschaft;
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Einebnung: unter den Häusern der Zeilen (Köln) liegt der Boden ebener als ohne Zeilen; freie Parzellen zählen nicht, eine Änderung der Zeilen wird gemeldet", () =>
        {
            var json = File.ReadAllText(Datenpfad.Wirtschaft());
            var (mit, ohne) = (Koeln(json), Koeln(BauenTests.OhneZeilen(json)));
            var plaetze = mit.Bauen.Zeilenplaetze;
            var bebaut = plaetze.Where(p => p.Zustand != Zeilenzustand.Frei).ToList();
            Pruefe.Wahr(bebaut.Count > 100 && bebaut.Count < plaetze.Count, $"{bebaut.Count} von {plaetze.Count} bebaut");
            double Sockel(Stadtwirtschaft w) => bebaut.Sum(p => w.Karte!.Gelaendeform.Fundament(p.Flaeche.Ecken()).Tiefe);
            var (neu, alt) = (Sockel(mit), Sockel(ohne));
            Pruefe.Wahr(neu < alt * 0.7, $"Sockel zusammen {neu:0.0} m gegen {alt:0.0} m ohne Einebnung");

            var form = mit.Karte!.Gelaendeform;
            _ = form.EinebnungAbholen();
            Pruefe.Wahr(!form.EinebnungOffen, "nichts offen");
            mit.Bauen.EinwohnerhausSetzen(bebaut.First(p => p.Breite >= 4).Nummer, true);
            Pruefe.Wahr(form.EinebnungOffen, "die Änderung der Zeilen wird geprüft");
            Pruefe.Gleich(0, form.EinebnungAbholen().Count, "dasselbe Haus, derselbe Boden");
        }),
    };
}
