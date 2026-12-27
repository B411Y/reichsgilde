using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;

static class FesteBrunnenTests
{
    static Gebaeudekatalog Katalog() => Gebaeudekatalog.AusDatei(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "katalog.json"));

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Marktbrunnen – Werkstatthinweis nur ohne Markt und Gewässer", () =>
        {
            static bool Warnung(Kartenentwurf e) => Kartenpruefung.Pruefen(e)
                .Any(b => b.Regel == "marktbrunnen" && b.Schwere == Schwere.Hinweis);
            var e = Kartenentwurf.Neu("probe", "Probe", 300, 300, Katalog());
            Pruefe.Wahr(Warnung(e), "Ohne Wasser warnen");
            e.Setzen("ziehbrunnen", -40, 0);
            Pruefe.Wahr(Warnung(e), "Ein Gassenbrunnen ersetzt den Markt nicht.");
            e.Setzen("markt", 0, 0);
            Pruefe.Wahr(!Warnung(e), "Der Markt bringt einen Brunnen mit");
            foreach (var art in new[] { "see", "teich" })
            {
                var see = Kartenentwurf.Neu(art, "Weiher", 300, 300, Katalog());
                see.SeeAnlegen(new[] { new Kartenort(-20, -20), new Kartenort(20, -20), new Kartenort(0, 20) }, art);
                Pruefe.Wahr(!Warnung(see), $"Ein {art} allein genügt");
            }
            var fluss = Kartenentwurf.Neu("fluss", "Fluss", 300, 300, Katalog());
            fluss.FlussAnlegen(new[] { new Kartenort(0, -150), new Kartenort(0, 150) }, breite: 10);
            Pruefe.Wahr(!Warnung(fluss), "Am Fluss ist keine Warnung nötig");
        });
        yield return ("Marktbrunnen – Köln mit Neumarkt, vier Gassenbrunnen und mindestens 50 m Abstand", () =>
        {
            var k = Stadtkarte.AusDatei(Datenpfad.Karte("koeln"));
            var maerkte = k.Marktplaetze.ToArray();
            Pruefe.Gleich(3, maerkte.Length);
            Pruefe.Wahr(maerkte.Any(m => m.Name == "Neumarkt" && m.Kennung == "MarktDeutz"), "Neumarkt in Deutz");
            // der Heumarkt hat seit 26.12.2026 den Baustein mit Ringfahrbahn (sein Modell bestimmt der Katalog), die anderen das alte Marktmodell
            Pruefe.Wahr(maerkte.All(m => m.Katalog == Stadtkarte.MarktringKatalog || m.Baustein?.Modell == "gebaeude/marktplatz"), "Alle anderen Marktplätze nutzen das Marktmodell");
            var ring = maerkte.Single(m => m.Katalog == Stadtkarte.MarktringKatalog); // genau ein Platz mit Ringfahrbahn
            Pruefe.Gleich("gebaeude/markt_ring", ring.Baustein?.Modell, "der Ring hat sein eigenes Modell");
            var glb = Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft())!)!, "assets", "modelle", ring.Baustein!.Modell + ".glb");
            Pruefe.Wahr(File.Exists(glb), $"Das Modell des Rings fehlt: {glb}");
            // die Darstellung stellt die Stände an diese Anker (Stadtansicht.Markt)
            var modell = System.Text.Encoding.UTF8.GetString(File.ReadAllBytes(glb));
            for (var n = 1; n <= 12; n++) Pruefe.Wahr(modell.Contains($"\"Anker_Stand{n}\""), $"Anker_Stand{n} fehlt im Modell des Rings");
            var gassen = k.Gebaeude.Where(g => g.Katalog == "ziehbrunnen").ToArray();
            Pruefe.Gleich(4, gassen.Length);
            Pruefe.Wahr(gassen.All(g => g.Art == Bausteinart.Sonderbau && g.Baustein?.Modell == "gebaeude/ziehbrunnen"), "Fester Sonderbau der Werkstatt");
            var orte = maerkte.Concat(gassen).ToArray();
            for (var i = 0; i < orte.Length; ++i)
            foreach (var b in orte.Skip(i + 1))
            {
                var x = orte[i].Punkt[0] - b.Punkt[0];
                var z = orte[i].Punkt[1] - b.Punkt[1];
                Pruefe.Wahr(x * x + z * z >= 50 * 50, $"{orte[i].Name} und {b.Name}");
            }
        });
    }
}
