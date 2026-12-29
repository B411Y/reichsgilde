using System.Text.Json.Nodes;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;

/// <summary>Die Kartenregeln des Marktplatzes mit Ringfahrbahn: Die Prüfkarte erfüllt sie alle (Köln selbst: <see cref="HeumarktLageTests"/>), und jede Regel meldet sich, wenn man sie an ihr einmal verletzt.</summary>
static class MarktringPruefungTests
{
    static readonly Lazy<Gebaeudekatalog> Katalog = new(() => Gebaeudekatalog.AusDatei(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "katalog.json")));
    static readonly Lazy<string> Text = new(() =>
    {
        var k = JsonNode.Parse(Ringpruefkarte.Text)!.AsObject();
        k.Remove("hoehen");
        return k.ToJsonString();
    });

    static IReadOnlyList<Befund> Befunde(Action<JsonObject, JsonObject>? aendern = null)
    {
        var k = JsonNode.Parse(Text.Value)!.AsObject();
        var platz = k["gebaeude"]!.AsArray().Select(g => g!.AsObject()).First(g => (string?)g["katalog"] == Stadtkarte.MarktringKatalog);
        aendern?.Invoke(k, platz);
        var karte = Stadtkarte.AusJson(k.ToJsonString(), Katalog.Value);
        return karte.Marktplaetze.Where(m => m.Katalog == Stadtkarte.MarktringKatalog).SelectMany(m => Marktring.Pruefen(karte, m)).ToList();
    }

    static JsonObject Anschluss(JsonObject platz, int i) => platz["anschluesse"]![i]!.AsObject();
    static JsonObject Weg(JsonObject karte, string name) => karte["wege"]!.AsArray().Select(w => w!.AsObject()).First(w => (string?)w["name"] == name);
    static string Liste(IEnumerable<Befund> b) => string.Join(" | ", b.Select(x => $"{x.Schwere} {x.Text} @ {x.Ort?.X:0.0}/{x.Ort?.Z:0.0}"));

    static void Rot(string enthaelt, Action<JsonObject, JsonObject> aendern)
    {
        var b = Befunde(aendern);
        Pruefe.Wahr(b.Any(x => x.Schwere == Schwere.Fehler && x.Text.Contains(enthaelt, StringComparison.Ordinal) && x.Ort is not null), $"„{enthaelt}“ fehlt: {Liste(b)}");
    }

    static void Verschieben(JsonNode punkt, double dx, double dz) =>
        (punkt[0], punkt[1]) = (JsonValue.Create(Math.Round((double)punkt[0]! + dx, 3)), JsonValue.Create(Math.Round((double)punkt[1]! + dz, 3)));

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Marktplatz prüfen: Die Prüfkarte ohne Befund", () => Pruefe.Gleich("", Liste(Befunde())));

        yield return ("Marktplatz prüfen: ohne die Bahn des Hofs 35,5/74 – genau ein roter Befund an dieser Stelle", () =>
        {
            var b = Befunde((_, platz) => Anschluss(platz, 0)["stellplatz"]!["hoefe"]!.AsArray().RemoveAt(3));
            Pruefe.Wahr(b.Count == 1 && b[0].Schwere == Schwere.Fehler && b[0].Ort is { } o && Math.Abs(o.X - 35.5) < 0.05 && Math.Abs(o.Z - 74) < 0.05, Liste(b));
        });

        yield return ("Marktplatz prüfen: Seitenstraße ohne Bahn, Stellplatz am Weg der Pferdewagen, Haus zu nah an der Straße", () =>
        {
            Rot("Kartäuserwall“ mündet", (_, platz) => Anschluss(platz, 1)["stellplatz"]!.AsObject().Remove("einmuendung"));
            Rot("neben dem Weg der Pferdewagen", (_, platz) =>
            {
                var s = Anschluss(platz, 0)["stellplatz"]!;
                Verschieben(s["punkt"]!, -1, 0);
                Verschieben(s["hinein"]!["ab"]!, -1, 0);
                Verschieben(s["hinaus"]!["bis"]!, -1, 0);
                s.AsObject().Remove("hoefe");
                s.AsObject().Remove("einmuendung");
            });
            Rot("bis zur nächsten Hauswand", (k, _) =>
            {
                var kran = k["gebaeude"]!.AsArray().First(g => (string?)g!["kennung"] == "Rheinkran")!;
                kran["punkt"] = new JsonArray(43.5, 66);
            });
        });

        yield return ("Marktplatz prüfen: Knick, enger Radius, falsche Straße, zweiter Platz, keine Straße", () =>
        {
            Rot("knickt", (k, _) => Weg(k, "Rheingasse Süd")["linie"] = JsonNode.Parse("[[37,122.5],[37,133],[60,133]]"));
            Rot("biegt vor dem Platz zu eng ab", (k, _) => Weg(k, "Rheingasse Süd")["linie"] = JsonNode.Parse("[[37,122.5],[37,136],[37.1,137],[37.35,138],[45,160]]"));
            Rot("Auf einer Bahn fehlen", (k, _) => Weg(k, "Malzbüchel")["linie"] = JsonNode.Parse("[[-15.5,130],[21,130]]"));
            Rot("schon ein Marktplatz mit Ringfahrbahn", (k, platz) =>
            {
                var zweiter = platz.DeepClone().AsObject();
                zweiter["kennung"] = "MarktDoppelt";
                k["gebaeude"]!.AsArray().Add(zweiter);
            });
            Rot("Keine Straße ist angeschlossen", (_, platz) => platz.Remove("anschluesse"));
        });

        yield return ("Marktplatz prüfen: ohne eigenen Stellplatz muss der Trichter frei sein", () =>
            Rot("Der Trichter", (k, platz) =>
            {
                Anschluss(platz, 1).Remove("stellplatz");
                k["gebaeude"]!.AsArray().First(g => (string?)g!["kennung"] == "Rheinkran")!["punkt"] = new JsonArray(43, 126);
            }));
    }
}
