using System.Globalization;
using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Entwickler;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

/// <summary>Befunde der Schlussprüfung (23.12.2026): Brandmeldungen nach einem Ausbau, Handelsauftrag an einem Karren an fremdem Standort.</summary>
static class SchlusspruefungTests
{
    static readonly Lazy<Stadtkarte> Greybox = Testdaten.Startkarte("greybox");

    static Dictionary<string, int> D(params (string Ware, int Stueck)[] x) => x.ToDictionary(y => y.Ware, y => y.Stueck);

    static void Ok(Befehlsergebnis e) => Pruefe.Wahr(e.Erfolg, e.Meldung);

    static void BisMinute(Simulation sim, long minute)
    {
        while (sim.Zeit.VergangeneMinuten < minute) sim.Tick();
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Schlussprüfung: Eine brennende Werkstatt wird nicht ausgebaut, „brennt nicht mehr“ nennt ihren Namen, danach ändert der Ausbau ihn und der nächste Brand nennt den neuen (BS-5)", () =>
        {
            const string alt = "\"blitz\": {\n    \"chance\": 0.25,";
            var json = Testdaten.WirtschaftJson;
            Pruefe.Wahr(json.Contains(alt), "blitz.chance 0,25 in wirtschaft.json");
            var (sim, spieler) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Zufallsstartwert = 1400, Siegbedingung = Siegbedingung.Endlos },
                Wirtschaftsdaten.AusJson(json.Replace(alt, "\"blitz\": {\n    \"chance\": 0,")), new NeuePartie(), karte: Greybox.Value);
            var w = sim.Wirtschaft!;
            BisMinute(sim, 300); // 9 Uhr
            sim.EntwicklerErlaubt = true;
            var b = w.Betriebe.First(x => x.Konto == spieler && x.IstWerkstatt && x.Zutaten.Count > 0);
            var vorher = b.Name;
            Ok(sim.Bote.SofortAusfuehren(spieler, new EntwicklerGulden(100_000)));
            spieler.GradSetzen(b.Artdaten.Beruf, 5);
            Ok(sim.Bote.SofortAusfuehren(spieler, new EntwicklerBlitz("werkstatt")));
            var brand = w.Blitz.Einschlaege.Single();
            var (stufe, geld) = (b.Stufe, spieler.Vermoegen);
            var imBrand = w.Ausfuehren(spieler, new BetriebAusbauen(b.Name));
            Pruefe.Wahr(!imBrand.Erfolg, "kein Ausbau im Brand");
            Pruefe.Gleich("Hier brennt es noch.", imBrand.Meldung);
            Pruefe.Gleich(vorher, b.Name);
            Pruefe.Gleich(stufe, b.Stufe);
            Pruefe.Gleich(geld, spieler.Vermoegen, "kein Geld abgezogen");
            var meldungen = new List<string>();
            w.Meldung += m => meldungen.Add(m);
            BisMinute(sim, brand.BrandEnde + 1);
            var aus = meldungen.Single(m => m.Contains(" brennt nicht mehr"));
            Pruefe.Wahr(aus.StartsWith(char.ToUpper(vorher[0], CultureInfo.InvariantCulture) + vorher[1..], StringComparison.Ordinal), aus);
            Ok(w.Ausfuehren(spieler, new BetriebAusbauen(b.Name)));
            Pruefe.Wahr(b.Name != vorher, $"Gegenprobe: Der Ausbau ändert den Namen ({b.Name})");
            Pruefe.Gleich(stufe + 1, b.Stufe);
            // Zweiter Brand an derselben Werkstatt: Beginn und Ende nennen den neuen Namen. Mitten im Brand ändert sich kein Name mehr –
            // umbenannt wird nur im Augenblick des Ausbau-Befehls, und den lehnt ein Brand ab (BS-5).
            meldungen.Clear();
            Ok(sim.Bote.SofortAusfuehren(spieler, new EntwicklerBlitz(brand.Ziel.Kennung)));
            var zweiter = w.Blitz.Einschlaege.Last(e => e.Ziel.Kennung == brand.Ziel.Kennung);
            var neuerName = char.ToUpper(b.Name[0], CultureInfo.InvariantCulture) + b.Name[1..];
            Pruefe.Wahr(zweiter.BrandEnde > sim.Zeit.VergangeneMinuten, "der zweite Brand läuft");
            meldungen.Single(m => m.StartsWith("Blitzschlag! " + neuerName, StringComparison.Ordinal));
            BisMinute(sim, zweiter.BrandEnde + 1);
            meldungen.Single(m => m.StartsWith(neuerName, StringComparison.Ordinal) && m.Contains(" brennt nicht mehr"));
        }),

        ("Schlussprüfung: Befehl und Stadt melden beim Ausbau denselben Satz, er gehört zu „Vom Bau“ und nennt Kosten, Plätze, Waren und neuen Namen", () =>
        {
            var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos },
                wirtschaftsdaten: Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()));
            var w = sim.Wirtschaft!;
            var k = w.KontoEroeffnen("Familie Fuchs", startvermoegen: 200_000);
            var b = w.BetriebEroeffnen("Gießerei an der Ostgasse", Betriebsart.Giesserei, k, startkarren: "");
            k.GradSetzen(b.Artdaten.Beruf, 5);
            var meldungen = new List<Meldung>();
            w.Gemeldet += meldungen.Add;
            var e = w.Ausfuehren(k, new BetriebAusbauen(b.Name));
            Ok(e);
            Pruefe.Gleich(e.Meldung, meldungen.Single().Text); // gleicher Text: die Oberfläche zeigt ihn nur einmal
            foreach (var teil in new[] { "Gulden", "Arbeitsplätze", "neue Waren:", b.Name })
                Pruefe.Wahr(e.Meldung.Contains(teil, StringComparison.Ordinal), teil + " fehlt: " + e.Meldung);
            var ordnung = Meldungsordnung.AusJson(File.ReadAllText(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "meldungen.json")));
            Pruefe.Gleich("Bau", ordnung.Einordnen(meldungen.Single()).Id);
        }),

        ("Schlussprüfung: Ein Karren an einem anderen Betrieb bekommt keinen Handelsauftrag, sonst spränge er samt Ladung heim", () =>
        {
            var sim = new Simulation(Partieeinstellungen.Standard with
                {
                    StartStatut = Fronstatut.FreieStadt, Siegbedingung = Siegbedingung.Endlos, KarrenSelbstFahren = true,
                },
                new Spielzeit(10 * 60 - Spielzeit.TagesbeginnMinute), Wirtschaftsdaten.AusJson(Datenpfad.OhneJahreszeiten()));
            var w = sim.Wirtschaft!;
            var k = w.KontoEroeffnen("Spieler", startvermoegen: 5_000);
            var grube = w.BetriebEroeffnen("Grube", Betriebsart.Mine, k);
            var g = w.BetriebEroeffnen("G", Betriebsart.Giesserei, k);
            g.Einlagern("Holz", 5);
            w.Entwicklerhilfe.Erlaubt = true;
            var karren = g.Karren[0];
            Ok(w.Ausfuehren(k, new KarrenBeladen("G", 0, D(("Holz", 5)))));
            Ok(w.Ausfuehren(k, new KarrenLosschicken("G", new[] { 0 }, "Grube")));
            BisMinute(sim, karren.Ankunft + 1);
            Pruefe.Gleich("Grube", karren.StandortBetrieb);
            Ok(w.Ausfuehren(k, new EntwicklerKarrenAutomatisch(true)));
            var e = w.Ausfuehren(k, new Handelsauftrag("G", 0, D(), D(("Holz", 1))));
            Pruefe.Wahr(!e.Erfolg && e.Meldung.Contains("steht an Grube", StringComparison.Ordinal), e.Meldung);
            Pruefe.Gleich("Grube", karren.StandortBetrieb);
            Pruefe.Gleich(5, karren.Ladung["Holz"]);
            Pruefe.Gleich(0, grube.ImLager("Holz"));
        }),
    };
}
