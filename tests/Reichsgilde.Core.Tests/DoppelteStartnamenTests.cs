using Reichsgilde.Core;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

/// <summary>
/// Neue Partien in Köln mit Startwerten, in denen früher zwei Plätze denselben Betriebsnamen trugen („Grube Scherfgin“, „Holzschlag Kleingedank“; bis
/// 23.12.2026 ließ sich so eine Partie nie laden): Jeder Name steht einmal, und gespeichert und geladen läuft sie bitgleich weiter.
/// </summary>
static class DoppelteStartnamenTests
{
    public static IEnumerable<(string, Action)> Alle() => new[] { (8, Schwierigkeit.Normal), (62, Schwierigkeit.Schwer) }.Select(x => (
        $"Startnamen: Köln, Startwert {x.Item1}, {x.Item2} – kein Platzname doppelt, der Spielstand lädt und läuft ein Jahr bitgleich weiter",
        (Action)(() => Pruefen(x.Item1, x.Item2))));

    static void Pruefen(int startwert, Schwierigkeit schwierigkeit)
    {
        var vorlage = Testdaten.Startkarte("koeln").Value;
        var (sim, spieler) = Partieaufbau.Erstellen(
            Partieeinstellungen.Standard with { Zufallsstartwert = startwert, Siegbedingung = Siegbedingung.Endlos, Schwierigkeit = schwierigkeit },
            Wirtschaftsdaten.AusJson(Testdaten.WirtschaftJson), new NeuePartie(Rivalen: 3, Beruf: "Wirt"), karte: vorlage);
        var karte = sim.Wirtschaft!.Karte!;
        var namen = karte.Gebaeude.Select(g => g.Betrieb).OfType<string>().ToList();
        Pruefe.Gleich(namen.Count, namen.Distinct().Count());
        var haeuser = karte.Start!.Haeuser.SelectMany(h => h.Betriebe).Select(b => b.Platz).ToHashSet();
        Pruefe.Wahr(karte.Gebaeude.Any(g => g.Betrieb is not null && !haeuser.Contains(g.Kennung) && g.Betrieb != vorlage.GebaeudeMit(g.Kennung)!.Betrieb),
            "kein getauschter Name – der Startwert prüft nichts mehr, einen anderen suchen");

        for (var i = 0; i < 300; i++) sim.Tick();
        var (kopie, ks) = Speicherung.Laden(Speicherung.Speichern(sim, spieler, DateTime.UnixEpoch));
        for (var i = 0; i < Spielzeit.MinutenProTag + 200; i++) { sim.Tick(); kopie.Tick(); }
        Pruefe.Gleich(Speicherung.Speichern(sim, spieler, DateTime.UnixEpoch), Speicherung.Speichern(kopie, ks, DateTime.UnixEpoch));
    }
}
