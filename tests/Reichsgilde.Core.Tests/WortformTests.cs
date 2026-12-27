using System.Text.Json.Nodes;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

/// <summary>Gebeugte Namen (<see cref="Wortform"/>): alle Straßen und Plätze der Karten, alle Einrichtungen der Daten – ein neuer Name muss hier geprüft werden.</summary>
static class WortformTests
{
    static readonly string[] Karten = { "greybox", "koeln", "probestadt", "messstadt" };

    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()));

    /// <summary>Was „am“ bekommt oder sich sonst nicht aus „an der“ + Name ergibt. Jeder andere Name der Karten heißt „an der …“.</summary>
    static readonly Dictionary<string, string> Besonders = new()
    {
        ["Hohe Straße"] = "an der Hohen Straße", ["Breite Straße"] = "an der Breiten Straße", ["Alter Markt"] = "am Alten Markt", ["Unter Fettenhennen"] = "Unter Fettenhennen",
        ["Heumarkt"] = "am Heumarkt", ["Neumarkt"] = "am Neumarkt", ["Marktplatz"] = "am Marktplatz", ["Eigelstein"] = "am Eigelstein", ["Malzbüchel"] = "am Malzbüchel", ["Malzbüchel Ost"] = "am Malzbüchel Ost", ["Filzengraben"] = "am Filzengraben",
        ["Kartäuserwall"] = "am Kartäuserwall", ["Kunibertswall"] = "am Kunibertswall", ["Mauritiuswall"] = "am Mauritiuswall", ["Mülheimer Weg"] = "am Mülheimer Weg",
        ["Leinpfad Nord"] = "am Leinpfad Nord", ["Leinpfad Süd"] = "am Leinpfad Süd", ["Weinmarktgässchen"] = "am Weinmarktgässchen",
        ["Fußweg Feld"] = "am Fußweg Feld", ["Fußweg Wald"] = "am Fußweg Wald", ["Fußweg Weide"] = "am Fußweg Weide", ["Domweg"] = "am Domweg", ["Waldweg"] = "am Waldweg",
        ["Feldweg Ost-Nord"] = "am Feldweg Ost-Nord", ["Feldweg Ost-Süd"] = "am Feldweg Ost-Süd", ["Feldweg West-Nord"] = "am Feldweg West-Nord",
        ["Feldweg West-Süd"] = "am Feldweg West-Süd", ["Umlandweg Nord"] = "am Umlandweg Nord", ["Umlandweg Süd"] = "am Umlandweg Süd",
        ["Weg nach Süden"] = "am Weg nach Süden", ["Weg zum Hafen"] = "am Weg zum Hafen", ["Weg zur Fähre"] = "am Weg zur Fähre",
    };

    /// <summary>Alle Straßenwörter, die auf den Karten mit „an der“ stehen dürfen.</summary>
    static readonly string[] Weiblich = { "gasse", "straße", "brücke", "pforte", "freiheit" };

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Wortform: Jede Straße und jeder Marktplatz der vier Karten steht richtig gebeugt da („an der Hohen Straße“, „am Alten Markt“)", () =>
        {
            var gesehen = new HashSet<string>();
            foreach (var karte in Karten.Select(k => Stadtkarte.AusDatei(Datenpfad.Karte(k))))
                foreach (var name in karte.Wege.Select(w => w.Name).Concat(karte.Marktplaetze.Select(m => m.Name)).Where(n => n != "").Distinct())
                {
                    gesehen.Add(name);
                    var lage = Bauwesen.Lagebezeichnung(name);
                    if (Besonders.TryGetValue(name, out var soll)) { Pruefe.Gleich(soll, lage, name); continue; }
                    if (name.StartsWith("Weg zu", StringComparison.Ordinal)) continue; // Zufahrten nennen ihr Ziel (Test „Greybox: Neue Werkstätten heißen nach der Straße“)
                    Pruefe.Gleich("an der " + name, lage, name);
                    Pruefe.Wahr(name.ToLowerInvariant().Split(' ').Any(w => Weiblich.Any(e => w.EndsWith(e, StringComparison.Ordinal))), $"„{lage}“: neuer Straßenname – hier prüfen und eintragen");
                }
            Pruefe.Gleich("", string.Join(", ", Besonders.Keys.Where(n => !gesehen.Contains(n))), "steht auf keiner Karte mehr");
        }),

        ("Wortform: Die Regel gilt auch für Namen, die es noch nicht gibt – Eigenschaftswörter werden gebeugt, Ortsnamen und Hauptwörter nicht", () =>
        {
            foreach (var (name, soll) in new[]
            {
                ("Neue Gasse", "an der Neuen Gasse"), ("Kleine Alte Gasse", "an der Kleinen Alten Gasse"), ("Neues Tor", "am Neuen Tor"), ("Großer Graben", "am Großen Graben"),
                ("Bonner Tor", "am Bonner Tor"), ("Mainzer Hohe Straße", "an der Mainzer Hohen Straße"), ("Gasse Weinmarkt", "an der Gasse Weinmarkt"), ("Am Hof", "Am Hof"),
                ("Landstraße nach Osten", "an der Landstraße nach Osten"), ("Trankgasse", "an der Trankgasse"),
            })
                Pruefe.Gleich(soll, Wortform.AnDerStrasse(name));
        }),

        ("Wortform: Einrichtungen in der Mehrzahl „kosten“, die übrigen „kostet“ – alle Namen aus wirtschaft.json", () =>
        {
            var namen = new SortedSet<string>(StringComparer.Ordinal);
            void Sammeln(JsonNode? n)
            {
                if (n is JsonObject o)
                {
                    if (o["kennung"] is not null && o["name"] is JsonValue name) namen.Add((string)name!);
                    foreach (var (_, kind) in o) Sammeln(kind);
                }
                else if (n is JsonArray a) foreach (var kind in a) Sammeln(kind);
            }
            var daten = JsonNode.Parse(Testdaten.WirtschaftJson)!;
            Sammeln(daten["werkstatt"]!["einrichtung"]);
            Sammeln(daten["wohnen"]!["einrichtung"]);
            Sammeln(daten["wohnen"]!["raeume"]);
            Pruefe.Wahr(namen.Count > 45, $"nur {namen.Count} Namen gefunden");
            Pruefe.Gleich("Armbrüste, Bücherregale, Dietriche, Eiserne Riegel, Fassregale, Flakonregale, Gänsekiele und Lapislazuli, Hauptbücher, Hellebarden, Kettenhemden, Kräuterregale, " +
                          "Lederhandschuhe, Lederschürzen, Leimofen und Zwingen, Meisterdietriche, Rechenbretter, Regale, Venezianische Glasflakons, Wachhunde",
                string.Join(", ", namen.Where(Wortform.IstMehrzahl)), "Mehrzahl");
            Pruefe.Gleich("Athanor, Bibliothek, Drechselbank, Enfleurage-Kammer, Festsaal, Flaschenzug, Gewölbekeller, Goldwaage, Großer Blasebalg, Gute Stube, Gutes Werkzeug, Hausapotheke, " +
                          "Hauswächter, Hehlerkammer, Hinterzimmer, Hofhund, Holzgestell, Kassenschrank, Kupferne Braupfanne, Kupferner Destillierhelm, Küche, Ladentheke, Lehrlingsstube, Löschfass, " +
                          "Meisterwerkzeug, Pfandkammer, Skriptorium, Steingestell, Steinsäge, Tretrad-Schleifstein, Verkleidungstruhe, Verstärkte Eichentür, Vorratskammer, Waffenkammer, " +
                          "Wappen über der Tür, Wohnstube",
                string.Join(", ", namen.Where(n => !Wortform.IstMehrzahl(n))), "Einzahl – ein neuer Name: hier eintragen, bei Mehrzahl in Wortform ergänzen");

            // am Stück: die Ablehnung in Werkstatt und Wohnhaus
            var (sim, spieler) = Partieaufbau.Erstellen(Partieeinstellungen.Standard, Daten.Value, new NeuePartie(Startvermoegen: 1));
            var w = sim.Wirtschaft!;
            var betrieb = w.Betriebe.First(b => b.Konto == spieler);
            Pruefe.Wahr(w.Werkstaetten.EinrichtungVerboten(betrieb, "Regale")!.StartsWith("Regale kosten ", StringComparison.Ordinal), w.Werkstaetten.EinrichtungVerboten(betrieb, "Regale")!);
            Pruefe.Wahr(w.Werkstaetten.EinrichtungVerboten(betrieb, "Loeschfass")!.StartsWith("Löschfass kostet ", StringComparison.Ordinal), w.Werkstaetten.EinrichtungVerboten(betrieb, "Loeschfass")!);
        }),
    };
}
