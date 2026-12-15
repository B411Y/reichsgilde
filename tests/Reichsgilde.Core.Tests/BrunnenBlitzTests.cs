using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

static class BrunnenBlitzTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Marktbrunnen – kein Blitzziel, kein direktes Feuer und kein Übersprungziel", () =>
        {
            var karte = Stadtkarte.AusDatei(Datenpfad.Karte("koeln"));
            var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos },
                wirtschaftsdaten: Wirtschaftsdaten.AusJson(Datenpfad.OhneAktionspunkte()));
            var w = sim.Wirtschaft!;
            w.KarteSetzen(karte);
            var ziele = w.Blitz.Ziele();
            Pruefe.Wahr(ziele.Any(z => z.Kennung == "Dom"), "Der Dom bleibt ein Ziel");
            var quellen = karte.Gebaeude.Where(g => g.Katalog is "markt" or "ziehbrunnen").ToArray();
            Pruefe.Wahr(quellen.Any(g => g.Katalog == "ziehbrunnen"), "Gassenbrunnen vorhanden");
            foreach (var g in quellen)
            {
                Pruefe.Wahr(ziele.All(z => z.Kennung != g.Kennung), g.Kennung);
                Pruefe.Wahr(!w.Blitz.Entwicklerblitz(g.Kennung, null).Erfolg, g.Kennung);
                Pruefe.Wahr(w.Blitz.Brand(g.Kennung) is null, g.Kennung);
            }
        });
    }
}
