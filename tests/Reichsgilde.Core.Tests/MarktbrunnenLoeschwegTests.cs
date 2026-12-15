using System.Text.Json;
using Reichsgilde.Core.Gefahren;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Speichern;

static class MarktbrunnenLoeschwegTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Eimerkette: alle drei Kölner Märkte versorgen ein Nachbarhaus ohne Plätze im Brunnen", () =>
        {
            var (sim, _) = EimerketteTests.Partie("koeln");
            var w = sim.Wirtschaft!;
            var maerkte = w.Karte!.Marktplaetze;
            var ziele = w.Blitz.Ziele();
            Pruefe.Gleich(3, maerkte.Count);
            foreach (var markt in maerkte)
            {
                var mitte = Kartenort.Aus(markt.Punkt);
                // Für das nächste Haus am Heumarkt ist der Rhein günstiger. Die Nachbarhäuser mitprüfen.
                var k = ziele.OrderBy(z => mitte.Abstand(new(z.X, z.Z))).Take(5)
                    .Select(z => Loeschweg.Planen(w, z, sim.Zeit.VergangeneMinuten, w.Blitz.Daten!.Eimerkette!))
                    .FirstOrDefault(p => p?.Quelle.Kennung == markt.Kennung)
                    ?? throw new Exception($"Kein Nachbarhaus erreicht den Brunnen am {markt.Name}.");
                Pruefe.Gleich(Wasserquellenart.Marktbrunnen, k.Quelle.Art);
                Pruefe.Gleich(k.Quelle.Ort, k.Weg[0]);
                Pruefe.Ungefaehr(1.30, mitte.Abstand(k.Weg[0]), 1e-8);
                bool Frei(Kartenort p)
                {
                    var lokal = Kartengeometrie.Dreh(p.X - mitte.X, p.Z - mitte.Z, -markt.Drehung);
                    return Math.Abs(lokal.X) >= 1.20 + 0.22 || Math.Abs(lokal.Z) >= 1.05 + 0.22;
                }
                Pruefe.Wahr(k.Plaetze.Count > 1 && k.Plaetze.All(p => Frei(p.Voll) && Frei(p.Leer)), markt.Name);
            }
        });

        yield return ("Eimerkette: beim Laden bleibt der alte Marktbrunnenring bis zum Brandende erhalten", () =>
        {
            var (sim, spieler) = EimerketteTests.Partie();
            EimerketteTests.Blitz(sim, spieler, "Rathaus");
            var stand = Speicherung.Erstellen(sim, spieler, DateTime.UnixEpoch);
            var braende = stand.Wirtschaft!.Blitz!.Einschlaege;
            // Am alten Becken lag der achte Ringpunkt direkt vor dem Rathaus der Greybox.
            var quelle = new Wasserquelle(Wasserquellenart.Marktbrunnen, "Markt", 8, new(0, -3.35));
            var w = sim.Wirtschaft!;
            var alt = new Loeschweg(w.Karte!, w.Blitz.Daten!.Eimerkette!).Aufstellen(quelle, new() { quelle.Ort, new(0, -13.4) });
            braende[0] = braende[0] with { Kette = alt.Sichern() };
            var (neu, konto) = Speicherung.Laden(JsonSerializer.Serialize(stand, Speicherung.Optionen));
            var blitz = neu.Wirtschaft!.Blitz;
            var geladen = blitz.Eimerketten.Single();
            Pruefe.Gleich(quelle, geladen.Quelle);
            Pruefe.Wahr(alt.Weg.SequenceEqual(geladen.Weg) && alt.Plaetze.SequenceEqual(geladen.Plaetze), "alter Löschplan");
            EimerketteTests.Blitz(neu, konto!, "Dom");
            Pruefe.Gleich(new Wasserquelle(Wasserquellenart.Marktbrunnen, "Markt", 0, new(0, 1.30)),
                blitz.Eimerketten.Single(k => k.BrandId == "Dom").Quelle);
            Pruefe.Gleich(quelle, blitz.Eimerketten.Single(k => k.BrandId == "Rathaus").Quelle);
        });
    }
}
