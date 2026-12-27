using System.Text.Json.Nodes;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;

/// <summary>
/// Fehlerhafte Anschlüsse des Marktplatzes mit Ringfahrbahn, wie sie beim Bearbeiten einer Karte entstehen: Sie werden mit ihrem Ort gemeldet, statt die
/// Prüfung aufzuhalten oder abstürzen zu lassen. Dazu der Freiraum der Bögen von und zu den Höfen.
/// </summary>
static class MarktringRandfaelleTests
{
    static readonly Lazy<Gebaeudekatalog> Katalog = new(() => Gebaeudekatalog.AusDatei(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "katalog.json")));
    static readonly Lazy<string> Text = new(() =>
    {
        var k = JsonNode.Parse(File.ReadAllText(Datenpfad.Karte("koeln")))!.AsObject();
        k.Remove("hoehen");
        return k.ToJsonString();
    });

    static JsonObject Koeln(Action<JsonObject, JsonObject> aendern)
    {
        var k = JsonNode.Parse(Text.Value)!.AsObject();
        aendern(k, k["gebaeude"]!.AsArray().Select(g => g!.AsObject()).First(g => (string?)g["katalog"] == Stadtkarte.MarktringKatalog));
        return k;
    }

    static JsonObject Nord(JsonObject platz) => platz["anschluesse"]![0]!.AsObject();
    static string Liste(IEnumerable<Befund> b) => string.Join(" | ", b.Select(x => $"{x.Schwere} {x.Text} @ {x.Ort?.X:0.0}/{x.Ort?.Z:0.0}"));

    static List<Befund> Pruefen(JsonObject k)
    {
        var karte = Stadtkarte.AusJson(k.ToJsonString(), Katalog.Value);
        return Marktring.Pruefen(karte, karte.Marktplaetze.Single(m => m.Katalog == Stadtkarte.MarktringKatalog)).ToList();
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Marktplatz: Eine Ausfahrt, an der kein Wagen vorbeikommt, ist ein roter Befund an ihrem Ort, und die Bahn bricht ab statt endlos zu kreisen", () =>
        {
            // Der Bogen nach Norden endet 6,75 m hinter der Mitte des Platzes, die Ausfahrt läge bei 7 m
            var k = Koeln((_, platz) => Nord(platz)["ausfahrt"] = new JsonArray(-15.75, 7));
            var karte = Stadtkarte.AusJson(k.ToJsonString(), Katalog.Value);
            var m = karte.Marktplaetze.Single(x => x.Katalog == Stadtkarte.MarktringKatalog);
            var ring = Marktring.Fuer(karte)!;
            foreach (var art in new[] { Karrenklasse.Pferdekarren, Karrenklasse.GrosserWagen })
                Pruefe.WirftMitMeldung(() => ring.Bewegung(art, -1, 0, 0), "liegt nicht auf dem Ring");
            var b = Marktring.Pruefen(karte, m);
            Pruefe.Wahr(b.Any(x => x.Schwere == Schwere.Fehler && x.Text.Contains("Geraden des Rings", StringComparison.Ordinal) && x.Ort is { } o && o.Abstand(ring.Kantenpunkt(0)) < 0.01), Liste(b));
        }),

        ("Marktplatz: Unvollständige Anschlüsse werden mit ihrem Ort gemeldet – beim Laden, in der Prüfung des Platzes und in der Werkstatt, ohne Absturz", () =>
        {
            foreach (var (was, aendern) in new (string, Action<JsonObject>)[]
                     {
                         ("einfahrt mit einer Zahl", a => a["einfahrt"] = new JsonArray(15.75)),
                         ("ohne ausfahrt", a => a.Remove("ausfahrt")),
                         ("Stellplatz ohne hinein.ab", a => a["stellplatz"]!["hinein"]!.AsObject().Remove("ab")),
                         ("Hof ohne Bahn hinaus", a => a["stellplatz"]!["hoefe"]![0]!.AsObject().Remove("hinaus")),
                     })
            {
                var k = Koeln((_, platz) => aendern(Nord(platz)));
                if (was != "ohne ausfahrt") Pruefe.WirftMitMeldung(() => Stadtkarte.AusJson(k.ToJsonString(), Katalog.Value), "Rheingasse"); // sie steht dann auf 0 | 0, mitten im Platz: erst die Prüfung meldet sie
                var entwurf = Kartenentwurf.AusJson(k.ToJsonString(), Katalog.Value);
                var b = Kartenpruefung.Pruefen(entwurf);
                Pruefe.Wahr(b.Any(x => x.Schwere == Schwere.Fehler && x.Text.Contains("Rheingasse", StringComparison.Ordinal) && x.Ort is { } o && Math.Abs(o.X - 39) < 25 && Math.Abs(o.Z - 103.5) < 25), $"{was}: {Liste(b.Where(x => x.Schwere == Schwere.Fehler))}");
            }
            // auch wenn die Karte schon geladen ist und der Platz erst danach unvollständig wird
            var karte = Stadtkarte.AusJson(Text.Value, Katalog.Value);
            var m = karte.Marktplaetze.Single(x => x.Katalog == Stadtkarte.MarktringKatalog);
            var a = m.Anschluesse![0];
            m.Anschluesse[0] = new Marktanschluss { Seite = a.Seite, Weg = a.Weg, Achse = a.Achse, Einfahrt = new[] { 15.75 }, Ausfahrt = a.Ausfahrt, Stellplatz = a.Stellplatz, Freihalten = a.Freihalten, Schwenk = a.Schwenk };
            var befunde = Marktring.Pruefen(karte, m);
            Pruefe.Wahr(befunde.Any(x => x.Schwere == Schwere.Fehler && x.Ort is not null), Liste(befunde));
        }),

        ("Marktplatz: Ein Haus im Bogen der Pferdewagen zu einem Hof ist ein roter Befund an diesem Hof, auch wenn der Pferdekarren an der gewöhnlichen Zufahrt vorbeikommt", () =>
        {
            var b = Pruefen(Koeln((k, _) => k["gebaeude"]!.AsArray().First(g => (string?)g!["kennung"] == "Rheinkran")!["punkt"] = new JsonArray(32, 70)));
            Pruefe.Wahr(b.Any(x => x.Schwere == Schwere.Fehler && x.Text.Contains("Hof 35,5/70, Pferdekarren hinein", StringComparison.Ordinal) && x.Ort is { } o && o.Abstand(new Kartenort(35.5, 70)) < 0.1), Liste(b));
            // an der gewöhnlichen Zufahrt kommt der Pferdekarren vorbei: Bei ihm zeigen nur die Bögen den Fehler
            Pruefe.Wahr(!b.Any(x => x.Text.Contains("“, Pferdekarren", StringComparison.Ordinal)), Liste(b));
        }),
    };
}
