using Reichsgilde;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Gefahren;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Zeit;

static class GartenLoeschwegTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Eimerkette: Kölner Gartenhütten vom Rhein, Duffesbach und Marktbrunnen bis zur Wand", () =>
        {
            var (sim, _) = EimerketteTests.Partie("koeln");
            var w = sim.Wirtschaft!;
            var daten = w.Blitz.Daten!.Eimerkette!;
            var karte = w.Karte!;
            var zeit = new Spielzeit(20);
            var weg = new Loeschweg(karte, daten, w.Bauen, w.Daten.Logistik.Tore?.IstZu(zeit) == true,
                w.Klappbruecke.IstOffen(20), w.Betriebe);
            var ziele = w.Blitz.Ziele();
            foreach (var (id, quelle) in new[] { ("Kraeutergarten2", "Rhein"), ("Kraeutergarten1", "MarktDeutz"),
                ("Duftgarten1", "Duffesbach") })
            {
                var ziel = ziele.Single(z => z.Kennung == id);
                var g = karte.GebaeudeMit(id)!;
                var k = Loeschweg.Planen(w, ziel, 20, daten) ?? throw new Exception(id);
                Pruefe.Gleich(quelle, k.Quelle.Kennung);
                Pruefe.Gleich(k.Quelle.Ort, k.Weg[0]);
                for (int i = 1; i < k.Weg.Count; i++)
                    Pruefe.Wahr(weg.Frei(k.Weg[i - 1], k.Weg[i]), id);
                var bild = new Loeschablauf(k.Lesen(new(20, 200, ziel), 60), daten);
                Pruefe.Wahr(bild.Reihe > daten.Alarm!.NachtPlaetze, "Reihe über die alte Nachtgrenze hinaus");
                Pruefe.Gleich(k.Quelle.Ort, bild.Platz(0));
                Pruefe.Gleich(k.Plaetze[^1].Leer, bild.Laufweg[^1]);
                for (int i = 0; i < bild.Fest; i++)
                {
                    var p = bild.Platz(i);
                    Pruefe.Wahr(weg.Frei(p, p), id);
                    if (i == 0) continue;
                    Pruefe.Wahr(weg.Frei(bild.Laufweg[i - 1], bild.Laufweg[i]), "freier Rückweg");
                    var davor = bild.Platz(i - 1);
                    Pruefe.Wahr(weg.Frei(davor, p) && davor.Abstand(p) >= daten.AbstandMin - 1e-6 &&
                        davor.Abstand(p) <= daten.AbstandMax + 1e-6, $"{id} {i} {davor.Abstand(p)} frei={weg.Frei(davor,p)} Weg {string.Join(", ", k.Weg)}");
                }
                // Unabhängig vom Plan an den tatsächlichen Modellwänden messen.
                double ZurWand(Kartenort p)
                {
                    var ort = Kartengeometrie.Dreh(p.X - g.Punkt[0], p.Z - g.Punkt[1], -g.Drehung);
                    var (rechts, hinten, vorne) = id == "Duftgarten1" ? (-5.4, 2.0, 6.0) : (-5.2, 1.4, 5.6);
                    var dx = ort.X - Math.Clamp(ort.X, -9.4, rechts);
                    var dz = ort.Z - Math.Clamp(ort.Z, hinten, vorne);
                    return Math.Sqrt(dx * dx + dz * dz);
                }
                Pruefe.Ungefaehr(daten.Schuettabstand, ZurWand(k.Weg[^1]), 1e-6);
                var stand = bild.Platz(bild.Schuetter);
                Pruefe.Gleich(k.Weg[^1], stand);
                Pruefe.Ungefaehr(daten.Schuettabstand, ZurWand(stand), 1e-6);
            }
        });

        yield return ("Eimerkette: gedrehte Gartenhütte mit eigenem Ziehbrunnen", () =>
        {
            var (sim, _) = EimerketteTests.Partie("koeln");
            var w = sim.Wirtschaft!;
            var g = w.Karte!.GebaeudeMit("Kraeutergarten2")!;
            var ort = Kartengeometrie.Dreh(-20, 3.5, g.Drehung);
            var karte = new Stadtkarte
            {
                Gebaeude = { g, new() { Kennung = "Hof", Katalog = "ziehbrunnen",
                    Punkt = [g.Punkt[0] + ort.X, g.Punkt[1] + ort.Z], Drehung = g.Drehung + 90 } }
            };
            var daten = w.Blitz.Daten!.Eimerkette!;
            var k = new Loeschweg(karte, daten).Suchen(g.Gartenhuette!.Value, garten: true)!;
            Pruefe.Gleich(Wasserquellenart.Ziehbrunnen, k.Quelle.Art);
            Pruefe.Gleich(k.Quelle.Ort, k.Weg[0]);
            Pruefe.Gleich(1, k.Traeger);
            var wand = Kartengeometrie.Dreh(-9.4, 3.5, g.Drehung);
            Pruefe.Ungefaehr(daten.Schuettabstand, k.Weg[^1].Abstand(new(g.Punkt[0] + wand.X, g.Punkt[1] + wand.Z)), 1e-6);
        });
    }
}
