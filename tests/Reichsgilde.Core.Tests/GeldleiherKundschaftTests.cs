using System.Text.Json.Nodes;
using Reichsgilde.Core;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Tests für die Kundschaft einer neuen Wechselstube (Datenversion 101): Im Jahr der Eröffnung bekommt ein Bankbetrieb die Hälfte seines
/// Wechsels, jedes Jahr 10 Punkte mehr, nach fünf Jahren alles. Spielstände von vorher laden mit voll vertrauten Bankbetrieben.
/// </summary>
static class GeldleiherKundschaftTests
{
    static readonly string Json = File.ReadAllText(Datenpfad.Wirtschaft());
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusJson(Json));
    const string Abschnitt = "\"kundschaft\": { \"start\": 0.5, \"jeJahr\": 0.1 }";

    /// <summary>Dieselben Daten ohne Kundschaft (jede Wechselstube sofort voll vertraut).</summary>
    static readonly Lazy<Wirtschaftsdaten> Vertraut = new(() => Wirtschaftsdaten.AusJson(Json.Replace(Abschnitt, "\"kundschaft\": { \"start\": 1, \"jeJahr\": 0 }")));

    static Simulation NeueSimulation(Wirtschaftsdaten? daten = null) =>
        new(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = 1400 }, wirtschaftsdaten: daten ?? Daten.Value);

    static (Stadtwirtschaft W, Konto K, Betrieb B) Wechselstube(Simulation sim, string name = "Familie Fugger")
    {
        var w = sim.Wirtschaft!;
        var k = w.KontoEroeffnen(name, startvermoegen: 20_000);
        var b = w.BetriebEroeffnen($"Wechselstube {name}", Betriebsart.Wechselstube, k, startkarren: "");
        w.Einstellen(b, "Geselle", b.Plaetze);
        return (w, k, b);
    }

    static void BisUhrzeit(Simulation sim, int stunde)
    {
        while (sim.Zeit.UhrzeitInMinuten != stunde * 60) sim.Tick();
    }

    static void JahrBeenden(Simulation sim)
    {
        var jahr = sim.Zeit.Jahr;
        while (sim.Zeit.Jahr == jahr) sim.Tick();
    }

    /// <summary>Setzt im Spielstand das Eröffnungsjahr aller Bankbetriebe – oder entfernt das Feld wie in Spielständen von vor Datenversion 101.</summary>
    static string KundschaftAendern(string stand, Func<JsonObject, JsonNode?> neu)
    {
        var wurzel = JsonNode.Parse(stand)!;
        var bank = wurzel["Wirtschaft"]!["Bank"]!.AsObject();
        var wert = neu(bank["KundschaftSeit"]!.AsObject());
        bank.Remove("KundschaftSeit");
        if (wert is not null) bank["KundschaftSeit"] = wert;
        return wurzel.ToJsonString();
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Kundschaft: Daten – Start 0,5, je Jahr 0,1; ohne Abschnitt sofort voll vertraut; ein Wert über 1 fällt auf", () =>
        {
            Pruefe.Gleich(101, Daten.Value.Version);
            Pruefe.Ungefaehr(0.5, Daten.Value.Geldleiher!.Kundschaft.Start, 1e-12);
            Pruefe.Ungefaehr(0.1, Daten.Value.Geldleiher!.Kundschaft.JeJahr, 1e-12);
            var ohne = Wirtschaftsdaten.AusJson(Json.Replace(Abschnitt + ",", ""));
            Pruefe.Ungefaehr(1, ohne.Geldleiher!.Kundschaft.Start, 1e-12);
            Pruefe.Ungefaehr(0, ohne.Geldleiher!.Kundschaft.JeJahr, 1e-12);
            Pruefe.WirftMitMeldung(() => Wirtschaftsdaten.AusJson(Json.Replace(Abschnitt, "\"kundschaft\": { \"start\": 1.5, \"jeJahr\": 0.1 }")), "kundschaft.start");
        }),

        ("Kundschaft: Eine neue Wechselstube bekommt am ersten Tag die Hälfte des Wechsels (gleiche Stadtzinsen), nach einem Jahr 60 %", () =>
        {
            Reichsgilde.Core.Bank.Bankbuch Tag(Wirtschaftsdaten d, out double kundschaft)
            {
                var sim = NeueSimulation(d);
                var (w, k, b) = Wechselstube(sim);
                w.Ausfuehren(k, new KasseEinlegen(b.Name, 4_000));
                BisUhrzeit(sim, 21);
                kundschaft = w.Bank.Kundschaft(b);
                return w.Bank.DiesesJahr(k);
            }
            var neu = Tag(Daten.Value, out var kNeu);
            var voll = Tag(Vertraut.Value, out var kVoll);
            Pruefe.Ungefaehr(0.5, kNeu, 1e-12);
            Pruefe.Ungefaehr(1, kVoll, 1e-12);
            Pruefe.Wahr(voll.Wechsel > 0, "Wechsel am ersten Tag");
            Pruefe.Ungefaehr(voll.Wechsel * 0.5, neu.Wechsel, 1e-9);
            Pruefe.Ungefaehr(voll.Stadtzinsen, neu.Stadtzinsen, 1e-9);

            var sim = NeueSimulation();
            var (w2, _, b2) = Wechselstube(sim);
            JahrBeenden(sim);
            Pruefe.Ungefaehr(0.6, w2.Bank.Kundschaft(b2), 1e-12);
        }),

        ("Kundschaft: Speichern und Laden behält das Eröffnungsjahr; nach drei Jahren 80 %, nach fünf und mehr alles", () =>
        {
            var sim = NeueSimulation();
            var (w, k, b) = Wechselstube(sim);
            BisUhrzeit(sim, 10);
            var stand = Speicherung.Speichern(sim, k);
            var (kopie, _) = Speicherung.Laden(stand);
            var kb = kopie.Wirtschaft!.Betriebe.Single(x => x.Name == b.Name);
            Pruefe.Ungefaehr(0.5, kopie.Wirtschaft.Bank.Kundschaft(kb), 1e-12);

            foreach (var (jahre, erwartet) in new[] { (3, 0.8), (5, 1.0), (9, 1.0) })
            {
                var geaendert = KundschaftAendern(stand, alt => new JsonObject { [b.Name] = w.Jahr - jahre });
                var (s2, _) = Speicherung.Laden(geaendert);
                Pruefe.Ungefaehr(erwartet, s2.Wirtschaft!.Bank.Kundschaft(s2.Wirtschaft.Betriebe.Single(x => x.Name == b.Name)), 1e-12);
            }
        }),

        ("Kundschaft: Ein alter Spielstand ohne Eröffnungsjahre lädt mit voll vertrauten Wechselstuben; eine danach eröffnete beginnt bei der Hälfte", () =>
        {
            var sim = NeueSimulation();
            var (_, k, b) = Wechselstube(sim);
            BisUhrzeit(sim, 10);
            var alt = KundschaftAendern(Speicherung.Speichern(sim, k), _ => null);
            Pruefe.Wahr(!alt.Contains("KundschaftSeit"), "Feld entfernt");
            var (kopie, _) = Speicherung.Laden(alt);
            var w = kopie.Wirtschaft!;
            var kb = w.Betriebe.Single(x => x.Name == b.Name);
            Pruefe.Ungefaehr(1, w.Bank.Kundschaft(kb), 1e-12);
            var (_, _, neu) = Wechselstube(kopie, "Familie Welser");
            BisUhrzeit(kopie, 12);
            Pruefe.Ungefaehr(0.5, w.Bank.Kundschaft(neu), 1e-12);
            Pruefe.Ungefaehr(1, w.Bank.Kundschaft(kb), 1e-12);
            // Der neue Stand schreibt die Eröffnungsjahre (die alte Wechselstube voll vertraut, die neue mit diesem Jahr)
            var neuerStand = JsonNode.Parse(Speicherung.Speichern(kopie))!["Wirtschaft"]!["Bank"]!["KundschaftSeit"]!.AsObject();
            Pruefe.Gleich(0, (int)neuerStand[b.Name]!);
            Pruefe.Gleich(w.Jahr, (int)neuerStand[neu.Name]!);
        }),
    };
}
