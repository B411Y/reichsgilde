using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

// ─────────────────────────────────────────────────────────────────────────────
//  Einebnung (24.11.2026) unter den Häusern der Zeilen: Kulissen und Einwohnerhäuser standen bis Datenversion 101 als Gebäude in der Karte und
//  wurden dort eingeebnet. Seit den Häuserzeilen kommen sie aus dem Bauwesen – das Gelände unter ihnen wird weiter eingeebnet.
// ─────────────────────────────────────────────────────────────────────────────

static class EinebnungZeilenTests
{
    static Stadtwirtschaft Koeln(string json) => KoelnSim(json).W;

    static (Simulation Sim, Stadtwirtschaft W) KoelnSim(string json)
    {
        var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos }, wirtschaftsdaten: Wirtschaftsdaten.AusJson(json));
        sim.Wirtschaft!.KarteSetzen(Stadtkarte.AusDatei(Datenpfad.Karte("koeln")));
        return (sim, sim.Wirtschaft);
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

        ("Einebnung: ein Neubau an der Zeile und der Abriss danach melden ihren Boden; die Fahrzeiten sind mit und ohne eingeebnete Zeilenhäuser dieselben", () =>
        {
            var json = Datenpfad.OhneAktionspunkte();
            var (sim, w) = KoelnSim(json);
            var k = w.KontoEroeffnen("Haus Grund", startvermoegen: 100_000);
            k.Stand = 2;
            w.Wohnen.HauswertAktualisieren(k);
            var form = w.Karte!.Gelaendeform;
            _ = form.Punkthoehe(0, 0);
            _ = form.EinebnungAbholen();
            var ort = w.Bauen.Frontorte(k, new WohnhausBauen(0, 0, 0, 0)).First(o => w.Bauen.Abriss(o).Weichen.Count > 0
                && form.Hang(w.Bauen.RechteckVon(o).Flaeche.Ecken()).Gefaelle > 0.005);
            // Fahrzeiten: dieselbe Stadt, einmal ganz ohne Bauflächen (wie ohne Einebnung unter Häusern der Zeilen)
            var ohne = Koeln(json);
            ohne.Karte!.BauflaechenSetzen(() => Array.Empty<IReadOnlyList<Reichsgilde.Core.Kartenwerkstatt.Kartenort>>());
            var werkstaetten = w.Bauen.Frontorte(k, new WohnhausBauen(0, 0, 0, 0)).Take(40).Select(o => new WerkstattBauen(Betriebsart.Giesserei, o.X, o.Z, o.Drehung)).ToList();
            string Fahrten(Stadtwirtschaft x) => string.Join(" ", werkstaetten.SelectMany(o => new[] { true, false }.Select(markt => x.FahrzeitAmBauort(o, "Handkarren", markt))));
            Pruefe.Wahr(Fahrten(w).Any(char.IsDigit), "Fahrzeiten gerechnet");
            Pruefe.Gleich(Fahrten(ohne), Fahrten(w), "Fahrzeiten");
            Pruefe.Wahr(w.Ausfuehren(k, ort).Erfolg, "Neubau");
            Pruefe.Wahr(form.EinebnungAbholen().Count >= 1, "der Neubau meldet seinen Boden");
            var g = w.Bauen.Umzug(k)!;
            Pruefe.Wahr(form.Fundament(w.Bauen.Flaeche(g).Ecken()).Tiefe < 0.3, "der Boden unter dem Neubau ist eben oder fast eben");

            // Umzug in ein zweites Haus: das alte wird abgerissen, sein Boden fällt zurück
            for (var i = 0; i < Spielzeit.MinutenProTag + 300; i++) sim.Tick();
            _ = form.EinebnungAbholen();
            var fern = w.Bauen.Frontorte(k, new WohnhausBauen(0, 0, 0, 0)).Last();
            Pruefe.Wahr(w.Ausfuehren(k, fern).Erfolg, "zweites Haus");
            for (var i = 0; i < Spielzeit.MinutenProTag + 300; i++) sim.Tick();
            Pruefe.Wahr(w.Bauen.Grundstuecke.All(x => x.Nummer != g.Nummer), "das alte Haus ist abgerissen");
            var (mx, mz) = (ort.X, ort.Z);
            Pruefe.Wahr(form.EinebnungAbholen().Any(r => mx >= r.X0 && mx <= r.X1 && mz >= r.Z0 && mz <= r.Z1), "der Abriss meldet seinen Boden");
        }),
    };
}
