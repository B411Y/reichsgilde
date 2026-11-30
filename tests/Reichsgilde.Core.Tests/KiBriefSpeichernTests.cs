using Reichsgilde.Core;
using Reichsgilde.Core.Ki;
using Reichsgilde.Core.Mehrspieler;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

/// <summary>
/// Test: Der Weg Spitzel → Beweise → Erpresserbrief der KI → Speichern und Laden → der Mensch zahlt. Bis „Spitzel seltener“ (30.11.2026) deckte
/// ihn der Gleichheitstest 4711 mit ab; seit die KI Häuser erst ab zwei eigenen Betrieben bespitzelt, kommt dort kein Brief mehr an den Menschen.
/// </summary>
static class KiBriefSpeichernTests
{
    /// <summary>Jeder Spitzel findet jede Spur (wie <c>GerichtTests.SichererSpitzel</c>), ohne Aktionspunkte.</summary>
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() =>
        Wirtschaftsdaten.AusJson(Datenpfad.OhneAktionspunkte(File.ReadAllText(Datenpfad.Wirtschaft()).Replace("\"spitzelChance\": 0.5", "\"spitzelChance\": 1.0"))));

    static void JahrBeenden(Simulation sim)
    {
        var jahr = sim.Zeit.Jahr;
        while (sim.Zeit.Jahr == jahr) sim.Tick();
    }

    /// <summary>Der Mensch zahlt den Brief und spielt bis zum Jahresende; danach die Prüfsumme des Zustands.</summary>
    static string ZahlenUndWeiter(Simulation sim, Konto mensch, Konto ki)
    {
        var w = sim.Wirtschaft!;
        var vorher = mensch.Vermoegen;
        var f = w.Gauner.ForderungAn(mensch, ki);
        Pruefe.Wahr(f is not null, "Brief nach dem Laden noch offen");
        var e = w.Ausfuehren(mensch, new ErpressungBeantworten(ki.Inhaber, true));
        Pruefe.Wahr(e.Erfolg, e.Meldung);
        Pruefe.Wahr(w.Gauner.ForderungAn(mensch, ki) is null, "Brief beantwortet");
        Pruefe.Wahr(mensch.Vermoegen <= vorher - f!.Betrag + 1e-6, $"gezahlt: {vorher:0} → {mensch.Vermoegen:0}, Betrag {f.Betrag:0}");
        JahrBeenden(sim);
        return Zustandspruefsumme.Berechnen(sim) ?? throw new Exception("Keine Prüfsumme – die Ratssitzung steht noch an.");
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("KI-Brief: Die KI mit zwei Betrieben bespitzelt den Menschen und schreibt einen Erpresserbrief; nach Speichern und Laden " +
         "zahlt der Mensch, beide Läufe enden gleich", () =>
        {
            var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = 1400 },
                wirtschaftsdaten: Daten.Value);
            var w = sim.Wirtschaft!;
            // Der Mensch: Bürger, reich (liegt vor der KI), besticht drei Ratsherren – Spuren für den Spitzel
            var mensch = w.KontoEroeffnen("Haus Mensch", startvermoegen: 60_000);
            Pruefe.Wahr(w.Ausfuehren(Wohnhaushilfe.MitWohnhaus(w, mensch), new StandErwerben()).Erfolg, "Aufstieg");
            w.BetriebEroeffnen("Schmiede Mensch", Betriebsart.Schmiede, mensch, startkarren: "");
            foreach (var r in w.Rat.Ratsherren.Take(3).ToList())
                Pruefe.Wahr(w.Ausfuehren(mensch, new Schenken(r.Name, 300)).Erfolg, $"Geschenk an {r.Name}");
            // Die KI: wagemutig (erpresst mit Beweisen), zwei Betriebe – erst dann setzt sie Spitzel auf Häuser an
            var ki = w.KontoEroeffnen("Haus Erpresser", startvermoegen: 20_000);
            for (var i = 1; i <= KiRivale.SpitzelAbBetrieben; i++) w.BetriebEroeffnen($"Schmiede Erpresser {i}", Betriebsart.Schmiede, ki, startkarren: "");
            w.KiAnmelden(ki, Partieaufbau.ProfilFuer(KiCharakter.Wagemutig) with { MaxBetriebe = 0 });

            var meldungen = new List<string>();
            w.Meldung += m => { if (m.StartsWith("Haus Erpresser:", StringComparison.Ordinal)) meldungen.Add(m); };
            var ende = sim.Zeit.VergangeneMinuten + 3L * Spielzeit.MinutenProTag; // höchstens drei Jahre: Spitzel, Gerichtstag, Brief
            while (w.Gauner.ForderungAn(mensch, ki) is null && sim.Zeit.VergangeneMinuten < ende) sim.Tick();
            Pruefe.Wahr(meldungen.Any(m => m.Contains("setzt einen Spitzel auf Haus Mensch an", StringComparison.Ordinal)), "Spitzel auf den Menschen: " + string.Join(" | ", meldungen));
            Pruefe.Wahr(w.Gauner.ForderungAn(mensch, ki) is not null, "Erpresserbrief an den Menschen: " + string.Join(" | ", meldungen));

            var (kopie, menschKopie) = Speicherung.Laden(Speicherung.Speichern(sim, mensch));
            Pruefe.Wahr(menschKopie is not null, "Spieler nach dem Laden");
            var kiKopie = kopie.Wirtschaft!.Konten.First(k => k.Inhaber == ki.Inhaber);
            var a = ZahlenUndWeiter(sim, mensch, ki);
            var b = ZahlenUndWeiter(kopie, menschKopie!, kiKopie);
            Pruefe.Gleich(a, b, "Prüfsumme am Jahresende mit und ohne Speichern und Laden");
        }),
    };
}
