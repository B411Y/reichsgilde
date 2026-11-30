using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Glaube;
using Reichsgilde.Core.Ki;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Tests: Spitzel der KI auf Häuser erst ab zwei eigenen Betrieben und höchstens jedes zweite Jahr (Entscheidung des Nutzers vom 30.11.2026);
/// der Spitzel auf einen Ratsherrn zählt ins selbe Budget, braucht aber keine zwei Betriebe. Jeweils mit Gegenprobe.
/// </summary>
static class KiSpitzelTests
{
    static Simulation NeueSimulation() =>
        new(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = 1400 }, wirtschaftsdaten: GeheimnisTests.DatenMit());

    static void JahrBeenden(Simulation sim)
    {
        var jahr = sim.Zeit.Jahr;
        while (sim.Zeit.Jahr == jahr) sim.Tick();
    }

    static List<string> Mitschreiben(Stadtwirtschaft w)
    {
        var liste = new List<string>();
        w.Meldung += m => liste.Add(m);
        return liste;
    }

    /// <summary>Ein KI-Haus (ohne Expansion) mit so vielen Schmieden, katholisch, 12 Aktionspunkte.</summary>
    static Konto KiHaus(Stadtwirtschaft w, string name, int betriebe)
    {
        var k = w.KontoEroeffnen(name, startvermoegen: 20_000);
        var f = w.Familien.Gruenden(k, Volk.Mensch, Geschlecht.Mann, alter: 30, glaube: Konfession.Katholisch);
        f.Oberhaupt.ZuegeLeeren();
        f.Oberhaupt.ZugHinzufuegen(w.Daten.Charakterzuege!.Zug("Geduldig")!);
        k.Aktionspunkte.Setzen(12);
        for (var i = 1; i <= betriebe; i++) w.BetriebEroeffnen($"Schmiede {name} {i}", Betriebsart.Schmiede, k, startkarren: "");
        w.KiAnmelden(k, Partieaufbau.ProfilFuer(KiCharakter.Ausgewogen) with { MaxBetriebe = 0 });
        return k;
    }

    /// <summary>Ein Haus ohne KI, Bürger und reicher – es liegt vor der KI und spielt politisch mit, also ein Ziel für Spitzel.</summary>
    static Konto Ziel(Stadtwirtschaft w)
    {
        var k = w.KontoEroeffnen("Haus Ziel", startvermoegen: 80_000);
        var f = w.Familien.Gruenden(k, Volk.Mensch, Geschlecht.Mann, alter: 30, glaube: Konfession.Katholisch);
        f.Oberhaupt.ZuegeLeeren();
        f.Oberhaupt.ZugHinzufuegen(w.Daten.Charakterzuege!.Zug("Geduldig")!);
        k.Stand = 1;
        return k;
    }

    /// <summary>Spitzel der KI auf Haus Ziel (aus den Meldungen).</summary>
    static int AufHaus(IEnumerable<string> meldungen, string ki) =>
        meldungen.Count(m => m.StartsWith($"{ki}:", StringComparison.Ordinal) && m.Contains("setzt einen Spitzel auf Haus Ziel an", StringComparison.Ordinal));

    /// <summary>Spitzel der KI auf Ratsherren (aus den Meldungen; Text aus <c>KiRivale.Geheimnisse.cs</c>).</summary>
    static int AufRatsherrn(IEnumerable<string> meldungen, string ki) =>
        meldungen.Count(m => m.StartsWith($"{ki}:", StringComparison.Ordinal) && m.Contains(" – seine Stimme fehlt", StringComparison.Ordinal));

    /// <summary>Spitzel je Jahr (auf Haus Ziel, auf Ratsherren) über <paramref name="jahre"/> Jahre.</summary>
    static List<(int Haus, int Rat)> SpitzelJeJahr(int betriebe, int jahre)
    {
        var sim = NeueSimulation();
        var w = sim.Wirtschaft!;
        Pruefe.Wahr(w.Justiz.IstAktiv, "Gericht aktiv");
        Ziel(w);
        var ki = KiHaus(w, "Haus Lauscher", betriebe);
        var meldungen = Mitschreiben(w);
        var ergebnis = new List<(int, int)>();
        for (var j = 0; j < jahre; j++)
        {
            meldungen.Clear();
            JahrBeenden(sim);
            ergebnis.Add((AufHaus(meldungen, ki.Inhaber), AufRatsherrn(meldungen, ki.Inhaber)));
        }
        return ergebnis;
    }

    // Dieselben Partien für alle Tests nur einmal rechnen (deterministisch: die ersten Jahre von „zwei Betriebe, 4 Jahre“ sind die von „3 Jahre“)
    static readonly Lazy<List<(int Haus, int Rat)>> EinBetrieb = new(() => SpitzelJeJahr(betriebe: 1, jahre: 4));
    static readonly Lazy<List<(int Haus, int Rat)>> ZweiBetriebe = new(() => SpitzelJeJahr(betriebe: 2, jahre: 4));

    static string Text(List<(int Haus, int Rat)> l) => string.Join(", ", l.Select(x => $"{x.Haus}/{x.Rat}"));

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("KI-Spitzel: Mit einem Betrieb setzt die KI keinen Spitzel auf ein Haus an, mit zweien einen (Gegenprobe)", () =>
        {
            Pruefe.Gleich(2, KiRivale.SpitzelAbBetrieben);
            var einer = EinBetrieb.Value;
            Pruefe.Gleich(0, einer.Sum(x => x.Haus), $"ein Betrieb (Haus/Rat je Jahr): {Text(einer)}");
            var zwei = ZweiBetriebe.Value;
            Pruefe.Gleich(1, zwei[0].Haus, $"zwei Betriebe: {Text(zwei)}");
        }),

        ("KI-Spitzel: Höchstens jedes zweite Jahr einer – im Folgejahr keiner, im Jahr danach wieder (Gegenprobe)", () =>
        {
            var jahre = ZweiBetriebe.Value;
            Pruefe.Gleich((1, 0), jahre[0], $"Jahr 1 (Haus/Rat je Jahr): {Text(jahre)}");
            Pruefe.Gleich((0, 0), jahre[1], $"Jahr 2: {Text(jahre)}");
            Pruefe.Gleich(1, jahre[2].Haus, $"Jahr 3: {Text(jahre)}");
        }),

        ("KI-Spitzel: Der Spitzel auf einen Ratsherrn bleibt mit einem Betrieb und zählt ins selbe Budget wie die Spitzel auf Häuser", () =>
        {
            // Mit einem Betrieb: die KI wird Bürger, bewirbt sich um Ämter und bespitzelt Ratsherren, deren Stimme fehlt – nie auf Häuser
            var einer = EinBetrieb.Value;
            Pruefe.Wahr(einer.Sum(x => x.Rat) > 0, $"Ratsherren bespitzelt (Haus/Rat je Jahr): {Text(einer)}");
            // Budget: in zwei aufeinanderfolgenden Jahren zusammen höchstens ein Spitzel, gleich auf wen
            foreach (var l in new[] { einer, ZweiBetriebe.Value })
                for (var j = 1; j < l.Count; j++)
                    Pruefe.Wahr(l[j - 1].Haus + l[j - 1].Rat + l[j].Haus + l[j].Rat <= 1, $"höchstens jedes zweite Jahr einer: {Text(l)}");
        }),
    };
}
