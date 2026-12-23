using System.Text.Json.Nodes;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Feste Nutzerregel: Orks und Oger werden nie als Frauen gewürfelt. Der Wurf bleibt (gleich viele Ziehungen), nur sein Ergebnis gilt nicht:
/// Familienname, Aussehen und Alter sind mit jedem Frauenanteil dieselben.
/// </summary>
static class OrksNurMaennerTests
{
    static (Simulation Sim, Konto Konto, Betrieb Betrieb) Werkstatt(double frauen)
    {
        var j = JsonNode.Parse(File.ReadAllText(Datenpfad.Wirtschaft()))!;
        j["personal"]!["frauen"] = frauen;
        var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, StartStatut = Fronstatut.Leibeigenschaft },
            wirtschaftsdaten: Wirtschaftsdaten.AusJson(j.ToJsonString()));
        var konto = sim.Wirtschaft!.KontoEroeffnen("Haus Fron", startvermoegen: 100000);
        return (sim, konto, sim.Wirtschaft.BetriebEroeffnen("Gießerei Fron", Betriebsart.Giesserei, konto, startkarren: ""));
    }

    static List<Arbeiter> Steckbriefe(double frauen, string kraft)
    {
        var (sim, _, b) = Werkstatt(frauen);
        var liste = new List<Arbeiter>();
        for (var i = 1; i <= 200; i++)
        {
            var a = new Arbeiter(i, kraft, 0, 50);
            sim.Wirtschaft!.Personal.Steckbrief(b, a);
            liste.Add(a);
        }
        return liste;
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Orks und Oger sind als Arbeiter immer Männer mit Männernamen; die übrigen Würfe hängen nicht am Frauenanteil", () =>
        {
            foreach (var kraft in new[] { "Ork", "Oger" })
            {
                var ohne = Steckbriefe(0, kraft);
                foreach (var anteil in new[] { 0.15, 1.0 })
                {
                    var mit = Steckbriefe(anteil, kraft);
                    for (var i = 0; i < ohne.Count; i++)
                    {
                        Pruefe.Gleich(Geschlecht.Mann, mit[i].Geschlecht, $"{kraft} {i}, Anteil {anteil}: {mit[i].Name}");
                        Pruefe.Gleich(ohne[i].Name, mit[i].Name);
                        Pruefe.Gleich(ohne[i].Aussehen, mit[i].Aussehen);
                        Pruefe.Gleich(ohne[i].AlterBeimEinstellen, mit[i].AlterBeimEinstellen);
                    }
                }
            }
        }),

        ("Bei den Bürgervölkern bleibt der Wurf: Frauen gibt es weiter, Aussehen und Alter sind mit jedem Frauenanteil gleich", () =>
        {
            var maenner = Steckbriefe(0, "Lehrling");
            var frauen = Steckbriefe(1, "Lehrling");
            Pruefe.Wahr(frauen.All(a => a.Geschlecht == Geschlecht.Frau), "alle Frauen");
            for (var i = 0; i < maenner.Count; i++)
            {
                Pruefe.Gleich(maenner[i].Volk, frauen[i].Volk);
                Pruefe.Gleich(maenner[i].Aussehen, frauen[i].Aussehen);
                Pruefe.Gleich(maenner[i].AlterBeimEinstellen, frauen[i].AlterBeimEinstellen);
            }
        }),

        ("Orks und Oger sind auch als Fuhrleute immer Männer, sonst bleibt der Fuhrmann derselbe", () =>
        {
            foreach (var volk in new[] { Volk.Ork, Volk.Oger })
                for (var i = 0; i < 200; i++)
                    Pruefe.Gleich(Fuhrmann.Ableiten($"Haus {i}", "Handkarren 1", volk, 1.0, 0), Fuhrmann.Ableiten($"Haus {i}", "Handkarren 1", volk, 1.0, 1));
            Pruefe.Gleich(Geschlecht.Frau, Fuhrmann.Ableiten("Haus 1", "Handkarren 1", Volk.Zwerg, 1.0, 1).Geschlecht);
        }),

        ("Ein alter Spielstand mit einer Ork-Arbeiterin lädt unverändert", () =>
        {
            var (sim, konto, b) = Werkstatt(0.15);
            var e = sim.Wirtschaft!.Ausfuehren(konto, new PersonalSetzen(b.Name, "Ork", 1));
            Pruefe.Wahr(e.Erfolg, e.Meldung);
            var a = b.Arbeiter.Single(x => x.Arbeitskraft == "Ork");
            a.Geschlecht = Geschlecht.Frau; // so stand es vor der Regel im Spielstand
            a.Name = "Brakka Eisenzahn";
            var (geladen, _) = Speicherung.Laden(Speicherung.Speichern(sim, konto, new DateTime(2026, 1, 1)));
            var g = geladen.Wirtschaft!.Betriebe.Single().Arbeiter.Single(x => x.Arbeitskraft == "Ork");
            Pruefe.Gleich("Brakka Eisenzahn", g.Name);
            Pruefe.Gleich(Volk.Ork, g.Volk);
            Pruefe.Gleich(Geschlecht.Frau, g.Geschlecht);
        }),
    };
}
