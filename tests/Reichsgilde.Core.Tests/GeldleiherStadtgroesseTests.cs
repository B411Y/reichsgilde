using Reichsgilde.Core;
using Reichsgilde.Core.Bank;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Tests für den Bedarf an Schreibern nach der Größe der Stadt (Datenversion 105): Der Marktumsatz wächst mit dem Einwohnerfaktor,
/// der Bedarf am Wechseltisch auch – ein Schreiber wechselt in jeder Stadt gleich viel.
/// </summary>
static class GeldleiherStadtgroesseTests
{
    static readonly string Json = File.ReadAllText(Datenpfad.Wirtschaft());
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusJson(Json));

    /// <summary>
    /// Eine Stadt mit so vielen wirtschaftenden Häusern; die ersten <paramref name="banken"/> haben ein voll besetztes Bankgebäude,
    /// die übrigen eine Gießerei ohne Rohstoffe (sie verkauft nichts, der Marktumsatz kommt nur von den Einwohnern).
    /// </summary>
    static (Simulation Sim, Stadtwirtschaft W, List<(Konto K, Betrieb B)> Banken) Stadt(int haeuser, int banken = 1, Betriebsart art = Betriebsart.Wechselstube)
    {
        var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = 1400 }, wirtschaftsdaten: Daten.Value);
        var w = sim.Wirtschaft!;
        var liste = new List<(Konto, Betrieb)>();
        for (var i = 0; i < haeuser; i++)
        {
            var k = w.KontoEroeffnen($"Familie {i}", startvermoegen: 20_000);
            var b = w.BetriebEroeffnen($"Betrieb {i}", i < banken ? art : Betriebsart.Giesserei, k, startkarren: "");
            w.Einstellen(b, "Geselle", i < banken ? b.Plaetze : 1);
            if (i < banken) liste.Add((k, b));
        }
        w.EinwohnerZaehlen();
        Pruefe.Gleich(haeuser, w.WirtschaftendeHaeuser);
        return (sim, w, liste);
    }

    static void BisAbend(Simulation sim)
    {
        while (sim.Zeit.UhrzeitInMinuten != 21 * 60) sim.Tick();
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Geldleiher, Stadtgröße: Der Bedarf an Schreibern wächst mit dem Einwohnerfaktor – bei vier Häusern gilt der Wert aus den Daten", () =>
        {
            foreach (var (haeuser, bedarf) in new[] { (3, 5.25), (4, 6.0), (8, 9.0), (9, 9.75) })
                Pruefe.Ungefaehr(bedarf, Stadt(haeuser).W.Bank.BedarfSchreiber, 1e-9);
        }),

        ("Geldleiher, Stadtgröße: gleiche Last je Schreiber – in der großen Stadt ist der Marktumsatz größer, der Wechsel je Schreiber gleich", () =>
        {
            var klein = Stadt(3);
            var gross = Stadt(8);
            Pruefe.Ungefaehr(1.5 / 0.875, gross.W.Bank.Marktvolumen / klein.W.Bank.Marktvolumen, 1e-9);
            Pruefe.Ungefaehr(klein.W.Bank.Marktvolumen / klein.W.Bank.BedarfSchreiber, gross.W.Bank.Marktvolumen / gross.W.Bank.BedarfSchreiber, 1e-6);
            Pruefe.Ungefaehr(klein.W.Bank.WechselJeMinute, gross.W.Bank.WechselJeMinute, 1e-9);
            Pruefe.Ungefaehr(klein.W.Bank.WertJeMinute(1), gross.W.Bank.WertJeMinute(1), 1e-9); // die Schätzung der KI ebenso
            // Ein ganzer Arbeitstag: das gebuchte Geld
            BisAbend(klein.Sim);
            BisAbend(gross.Sim);
            var a = klein.W.Bank.DiesesJahr(klein.Banken[0].K).Wechsel;
            var b = gross.W.Bank.DiesesJahr(gross.Banken[0].K).Wechsel;
            Pruefe.Wahr(a > 0, "Wechsel gebucht");
            Pruefe.Ungefaehr(a, b, a * 0.02);
        }),

        ("Geldleiher, Stadtgröße: Zwei volle Bankhäuser teilen sich die Gebühr der ganzen Stadt, in der kleinen wie in der großen", () =>
        {
            foreach (var haeuser in new[] { 3, 8 })
            {
                var (sim, w, banken) = Stadt(haeuser, 2, Betriebsart.Bankhaus); // 8 Schreiber × 1,4 = 11,2, mehr als der Bedarf (5,25 bzw. 9)
                var topf = w.Daten.Geldleiher!.Wechsel.Gebuehr * w.Bank.Marktvolumen;
                BisAbend(sim);
                Pruefe.Ungefaehr(topf, banken.Sum(x => w.Bank.DiesesJahr(x.K).Wechsel), topf * 0.05);
            }
        }),

        ("Geldleiher, Stadtgröße: Ein Spielstand mit Datenversion 104 lädt und behält den Wirt-Aufschlag 1,25; Original und Kopie rechnen unter demselben Code gleich, der Wechsel folgt dem neuen Bedarf", () =>
        {
            // Kein Vergleich mit dem alten Programm: Eine laufende Partie mit drei Häusern ändert ihren Wechsel durch V1 (Faktor 1 ÷ 0,875).
            var alt = Json.Replace("\"version\": 105,", "\"version\": 104,").Replace("\"aufschlag\": 1.3,", "\"aufschlag\": 1.25,");
            var (sim, spieler) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = 1400 },
                Wirtschaftsdaten.AusJson(alt), new NeuePartie(Beruf: "Geldleiher", Rivalen: 2, Aufstellung: Aufstellungsart.Vorgabe));
            for (var i = 0; i < 300; i++) sim.Tick();
            var (kopie, kopieSpieler) = Speicherung.Laden(Speicherung.Speichern(sim, spieler));
            var w = kopie.Wirtschaft!;
            Pruefe.Gleich(104, w.Daten.Version);
            Pruefe.Ungefaehr(1.25, w.Daten.Gastwirtschaft!.Aufschlag, 1e-12);
            Pruefe.Wahr(w.Betriebe.Any(b => b.Konto == kopieSpieler && w.Bank.IstBankbetrieb(b) && b.Belegt > 0), "der Spieler hat eine Wechselstube mit Schreibern");
            Pruefe.Gleich(3, w.WirtschaftendeHaeuser);
            Pruefe.Ungefaehr(5.25, w.Bank.BedarfSchreiber, 1e-9);
            var festerBedarf = w.Daten.Geldleiher!.Wechsel.Gebuehr * w.Bank.Marktvolumen / w.Daten.Allgemein.Arbeitsminuten / 6; // bis Datenversion 104
            Pruefe.Ungefaehr(festerBedarf / 0.875, w.Bank.WechselJeMinute, 1e-9);
            var vorher = w.Bank.DiesesJahr(kopieSpieler).Wechsel;
            for (var i = 0; i < 300; i++) { sim.Tick(); kopie.Tick(); }
            Pruefe.Wahr(w.Bank.DiesesJahr(kopieSpieler).Wechsel > vorher, "nach dem Laden wird Wechsel gebucht");
            for (var i = 0; i < 1500; i++) { sim.Tick(); kopie.Tick(); }
            Pruefe.Wahr(Speicherung.Speichern(sim, spieler, DateTime.UnixEpoch) == Speicherung.Speichern(kopie, kopieSpieler, DateTime.UnixEpoch),
                "Original und geladene Partie rechnen gleich weiter");
        }),

        ("Geldleiher, Stadtgröße: Ohne Einwohner (einwohnerGrund 0, kein Haus wirtschaftet) ist der Wechsel 0, keine ungültige Zahl", () =>
        {
            var json = Json.Replace("\"einwohnerGrund\": 100", "\"einwohnerGrund\": 0");
            Pruefe.Wahr(json != Json, "Wert gefunden");
            var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = 1400 }, wirtschaftsdaten: Wirtschaftsdaten.AusJson(json));
            var w = sim.Wirtschaft!;
            w.EinwohnerZaehlen();
            Pruefe.Gleich(0.0, w.Bank.BedarfSchreiber);
            Pruefe.Gleich(0.0, w.Bank.WechselJeMinute);
            Pruefe.Wahr(double.IsFinite(w.Bank.WertJeMinute(1)), "Schätzung ist eine Zahl");
        }),
    };
}
