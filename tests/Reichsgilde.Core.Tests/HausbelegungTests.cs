using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Buerger;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

/// <summary>Hausbelegung der Schattenrisse (Stadtansicht.Fenstersilhouetten.cs): dieselben zwei Bewohner je Haus wie <c>Einwohnerschaft.ImHaus(…).Take(2)</c>.</summary>
static class HausbelegungTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Hausbelegung: ein Durchlauf nennt je Haus dieselben ersten zwei wie die Abfrage je Haus, zu jeder Tageszeit", () =>
        {
            var (sim, _) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Zufallsstartwert = 1400, Siegbedingung = Siegbedingung.Endlos }, Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()), new NeuePartie());
            var belegung = new Dictionary<int, (Einwohner Erster, Einwohner? Zweiter)>();
            var (leer, voll) = (0, 0);
            for (var i = 0; i < 2 * 1140; i++)
            {
                sim.Tick();
                if (i % 37 != 0) continue;
                var ew = sim.Wirtschaft!.Einwohnerschaft;
                Hausbelegung.ErsteZwei(ew.Einwohner, sim.Zeit.VergangeneMinuten, belegung);
                foreach (var haus in ew.Wohnhaeuser.Select(h => h.Nummer).Append(-1))
                {
                    var soll = ew.ImHaus(haus).Take(2).ToList();
                    var ist = belegung.TryGetValue(haus, out var da) ? da.Zweiter is { } z ? new List<Einwohner> { da.Erster, z } : new List<Einwohner> { da.Erster } : new List<Einwohner>();
                    Pruefe.Wahr(soll.SequenceEqual(ist), $"Haus {haus}, Minute {i}: {soll.Count} erwartet, {ist.Count} gefunden");
                    if (soll.Count == 0) leer++;
                    if (soll.Count == 2) voll++;
                }
            }
            Pruefe.Wahr(leer > 0 && voll > 0, $"Der Test muss leere und volle Häuser gesehen haben ({leer}, {voll})");
        }),
    };
}
