using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Entwickler;
using Reichsgilde.Core.Gefahren;
using Reichsgilde.Core.Mehrspieler;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Messung für die Darstellung (Auftrag Feuer v7, 09.12.2026): Wann springt ein Feuer aufs Nachbarhaus über? Gemessen mit den echten Werten aus
/// <c>wirtschaft.json</c> (nichts geändert): Der Sprung ist beim Einschlag schon gewürfelt (<see cref="Blitzwesen.Anstehend"/>). Seit „Brandsprung später“
/// (Datenversion 106) fällt Wurf k auf 45 + 60·k Spielminuten nach dem Ausbruch plus 2,5 Minuten je Meter Abstand zum Nachbarn
/// (<see cref="BlitzSprungDaten.WurfMinute"/>), also frühestens nach 45 Minuten. Die Darstellung darf ihn deshalb einige Minuten vorher ankündigen (Flammenzunge).
/// </summary>
static class BlitzSprungZeitTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        // Suchhilfe für Bilder und Videos (nur mit Umgebungsvariable RG_SPRUNGSUCHE=<karte>:<gebäude>:<spielminute>:<von>-<bis>, sonst sofort fertig): Für welchen Startwert
        // würfelt der Einschlag im Gebäude zur Minute einen Sprung? Das Spiel zündet dann mit --startwert=<n> --blitzschlag=<gebäude>@m<minute> ein Feuer, das übergreift.
        ("Blitzsprung-Suche: Startwerte mit Sprung (nur mit RG_SPRUNGSUCHE)", () =>
        {
            var angabe = Environment.GetEnvironmentVariable("RG_SPRUNGSUCHE");
            if (string.IsNullOrEmpty(angabe)) return;
            var t = angabe.Split(':');
            var bereich = t[3].Split('-');
            var daten = Wirtschaftsdaten.AusJson(File.ReadAllText(Datenpfad.Wirtschaft()));
            for (var startwert = int.Parse(bereich[0]); startwert <= int.Parse(bereich[1]); startwert++)
            {
                var (sim, spieler) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Zufallsstartwert = startwert }, daten, new NeuePartie(), karte: Stadtkarte.AusDatei(Datenpfad.Karte(t[0])));
                sim.EntwicklerErlaubt = true;
                var w = sim.Wirtschaft!;
                while (sim.Zeit.VergangeneMinuten < long.Parse(t[2])) sim.Tick();
                var e = sim.Bote.SofortAusfuehren(spieler, new EntwicklerBlitz(t[1]));
                if (!e.Erfolg)
                {
                    var a = daten.Blitz!.Sprung!.Abstand;
                    var ziele = w.Blitz.Ziele();
                    Console.WriteLine($"[sprungsuche] Startwert {startwert}: {e.Meldung} Mögliche Ziele (Kennung = Name, Nachbarn): " +
                                      string.Join("; ", ziele.Select(z => $"{z.Kennung} = {z.Name} ({ziele.Count(x => x.Kennung != z.Kennung && z.AbstandImQuadrat(x) <= a * a)})")));
                    return;
                }
                var einschlag = w.Blitz.Einschlaege[^1];
                Console.WriteLine($"[sprungsuche] Startwert {startwert}: {einschlag.Ziel.Name} bei {einschlag.Ziel.X:0.#},{einschlag.Ziel.Z:0.#} brennt {einschlag.BrandEnde - einschlag.Minute} Minuten ab {einschlag.Minute}; Sprünge: " +
                                  (w.Blitz.Anstehend.Count == 0 ? "keine" : string.Join(", ", w.Blitz.Anstehend.Select(j => $"{j.Ziel.Kennung} bei {j.Ziel.X:0.#},{j.Ziel.Z:0.#} nach {j.Minute - einschlag.Minute} Minuten ({j.BrandEnde - j.Minute} Minuten Brand)"))));
            }
        }),

        ("Blitzsprung-Zeit: Sprünge liegen nur auf 45 + 60·k Minuten nach dem Ausbruch plus 2,5 je Meter und sind vorab lesbar (Anstehend)", () =>
        {
            var daten = Wirtschaftsdaten.AusJson(File.ReadAllText(Datenpfad.Wirtschaft()));
            var (sim, spieler) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Zufallsstartwert = 1400, Siegbedingung = Siegbedingung.Endlos },
                daten, new NeuePartie(), karte: Stadtkarte.AusDatei(Datenpfad.Karte("greybox")));
            sim.EntwicklerErlaubt = true;
            var w = sim.Wirtschaft!;
            var a = daten.Blitz!.Sprung!.Abstand;
            var ziele = w.Blitz.Ziele();
            var ziel = ziele.First(z => ziele.Any(x => x.Kennung != z.Kennung && z.AbstandImQuadrat(x) <= a * a));
            var nachbarn = ziele.Count(x => x.Kennung != ziel.Kennung && ziel.AbstandImQuadrat(x) <= a * a);
            var versuche = 120;
            var spruenge = 0;
            var jeStunde = new Dictionary<long, int>();
            for (var i = 0; i < versuche; i++)
            {
                while (sim.Zeit.VergangeneMinuten < 300 + 400L * i) sim.Tick();
                var e = sim.Bote.SofortAusfuehren(spieler, new EntwicklerBlitz(ziel.Kennung));
                Pruefe.Wahr(e.Erfolg, e.Meldung);
                var einschlag = w.Blitz.Einschlaege.Last(x => !x.IstUebersprung && x.Ziel.Kennung == ziel.Kennung);
                foreach (var j in w.Blitz.Anstehend.Where(j => j.Von == ziel.Name && j.Minute >= einschlag.Minute))
                {
                    var abstand = j.Minute - einschlag.Minute;
                    var meter = Math.Sqrt(ziel.AbstandImQuadrat(j.Ziel));
                    Pruefe.Wahr(Enumerable.Range(0, 3).Any(k => daten.Blitz.Sprung.WurfMinute(k, meter) == abstand) && abstand >= 45,
                        $"Sprung {abstand} Minuten nach dem Ausbruch ({meter:0.##} m)");
                    Pruefe.Wahr(j.Minute < einschlag.BrandEnde, "springt nur, solange es brennt");
                    jeStunde[abstand] = jeStunde.GetValueOrDefault(abstand) + 1;
                    spruenge++;
                }
            }
            Console.WriteLine($"[sprungzeit] {versuche} Einschläge mit {nachbarn} Nachbarn: {spruenge} Sprünge ({spruenge / (double)(versuche * Math.Max(nachbarn, 1)):P0} je Nachbar und Einschlag); " +
                              $"nach Minuten: {string.Join(", ", jeStunde.OrderBy(k => k.Key).Select(k => $"{k.Key}: {k.Value}"))}");
        }),
    };
}
