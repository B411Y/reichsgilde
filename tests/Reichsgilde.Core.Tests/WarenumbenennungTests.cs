using System.Text.RegularExpressions;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

// ─────────────────────────────────────────────────────────────────────────────
//  Dolch statt Rapier (PR #232): Alte Spielstände mit der Ware „Rapier“ laden weiter, die Ware heißt danach überall „Dolch“.
//  Der alte Spielstand ist derselbe wie in UhrumstellungTests (Greybox, Herbst 1406, Eisenbart mit Gießerei und Schiffen).
// ─────────────────────────────────────────────────────────────────────────────

static class WarenumbenennungTests
{
    static int Anzahl(string text, string wort) => Regex.Matches(text, $@"\b{wort}\b").Count;

    static void Ticken(Simulation sim, int minuten)
    {
        for (var i = 0; i < minuten; i++) sim.Tick();
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Dolch statt Rapier: Texte mit Endungen (Rapiere → Dolche, Rapieren → Dolchen, Rapiers → Dolchs), andere Wörter bleiben", () =>
        {
            Pruefe.Gleich("Dolch", Warenumbenennung.Text("Rapier"));
            Pruefe.Gleich("3 Dolch und 2 Silberring (Wert 412)", Warenumbenennung.Text("3 Rapier und 2 Silberring (Wert 412)"));
            Pruefe.Gleich("zu Beschlägen, Dolchen und Silberringen; Dolche; des Dolchs", Warenumbenennung.Text("zu Beschlägen, Rapieren und Silberringen; Rapiere; des Rapiers"));
            Pruefe.Gleich("Giftdolch, Rapierklinge, rapier", Warenumbenennung.Text("Giftdolch, Rapierklinge, rapier"));
            Pruefe.Gleich(("Dolch", "Silberring"), (Warenumbenennung.NeuerName("Rapier"), Warenumbenennung.NeuerName("Silberring")));
        }),

        ("Dolch statt Rapier: Ein alter Spielstand mit Rapieren lädt – Daten, Werkstätten, Lager, Markt, Karren und Chronik heißen danach Dolch", () =>
        {
            var json = Testdaten.Greybox1406.Value;
            Pruefe.Wahr(Anzahl(json, "Rapier") >= 15, $"Rapier im alten Spielstand: {Anzahl(json, "Rapier")}");
            var (sim, spieler) = Speicherung.Laden(json);
            var w = sim.Wirtschaft!;
            Pruefe.Wahr(w.Daten.Waren.ContainsKey("Dolch") && !w.Daten.Waren.ContainsKey("Rapier"), "Ware in den mitgespeicherten Daten");
            Pruefe.Wahr(w.Markt.Staende.Any(m => m.Ware == "Dolch") && w.Markt.Staende.All(m => m.Ware != "Rapier"), "Marktstand");
            Pruefe.Wahr(w.Daten.Art(Betriebsart.Giesserei).Produkte.Contains("Dolch"), "Produkt der Gießerei");
            Pruefe.Wahr(w.Betriebe.Any(b => b.ImLager("Dolch") > 0), "Dolche im Lager");
            // Die alte Partie läuft mit ihren Zahlen weiter: Werte des Rapiers, Giftdolch noch aus Eisen, Schattendolch noch ohne Dolch.
            Pruefe.Gleich((141.0, 60.0), (w.Daten.Waren["Dolch"].Grundpreis, w.Daten.Waren["Dolch"].Zeit));
            Pruefe.Gleich(1, w.Daten.Waren["Giftdolch"].Zutaten["Eisen"]);
            Pruefe.Gleich((2, 2), (w.Daten.Waren["Schattendolch"].Zutaten["Eisen"], w.Daten.Waren["Schattendolch"].Zutaten["Beschlag"]));
            Pruefe.Gleich(390.0, w.Daten.Waren["Schattendolch"].Grundpreis);

            var neu = Speicherung.Speichern(sim, spieler, DateTime.UnixEpoch);
            Pruefe.Gleich(0, Anzahl(neu, "Rapier|Rapiere|Rapieren|Rapiers"), "kein Rapier mehr im neuen Spielstand");
            Pruefe.Wahr(neu.Contains("in der Gießerei zu Beschlägen, Dolchen und Silberringen"), "Berufsbeschreibung");
            Pruefe.Wahr(neu.Contains("Gießerei Eisenbart stellt von Dolch auf Silberring um"), "Chronik der KI");
        }),

        ("Dolch statt Rapier und Meinungen (PR #231): Ein alter Spielstand mit Rapieren und Gunst lädt – beides wird umgerechnet", () =>
        {
            // Der alte Spielstand ist von vor PR #231: Ulrich Wendelstein hat Gunst 6 für Konto 1, Meinungen gibt es noch nicht.
            var json = Testdaten.Greybox1406.Value;
            var alt = System.Text.Json.Nodes.JsonNode.Parse(json)!["Wirtschaft"]!;
            Pruefe.Wahr(alt["Meinungen"] is null, "alter Spielstand ohne Meinungen");
            var gunst = alt["Rat"]!["Gunst"]!.AsArray().Single()!;
            Pruefe.Gleich(("Ulrich Wendelstein", 1, 6.0), ((string)gunst["Ratsherr"]!, (int)gunst["Konto"]!, (double)gunst["Wert"]!));

            var (sim, spieler) = Speicherung.Laden(json);
            var w = sim.Wirtschaft!;
            var r = w.Rat.RatsherrNamens("Ulrich Wendelstein")!;
            Pruefe.Ungefaehr(6, w.Rat.Gunst(r, w.Konten[1]), 1e-9);
            Pruefe.Ungefaehr(6, w.Meinungen.Taten(r, w.Konten[1]), 1e-9);
            Pruefe.Wahr(w.Betriebe.Any(b => b.ImLager("Dolch") > 0), "Dolche im Lager");

            var neu = Speicherung.Speichern(sim, spieler, DateTime.UnixEpoch);
            Pruefe.Gleich(0, Anzahl(neu, "Rapier|Rapiere|Rapieren|Rapiers"), "kein Rapier mehr im neuen Spielstand");
            var (wieder, _) = Speicherung.Laden(neu);
            var ww = wieder.Wirtschaft!;
            Pruefe.Ungefaehr(6, ww.Meinungen.Taten(ww.Rat.RatsherrNamens("Ulrich Wendelstein")!, ww.Konten[1]), 1e-9);
        }),

        ("Stoff statt Lumpen: Ein alter Spielstand lädt – Daten, Lager, Ladung, Aufträge, Markt und Beschreibung heißen Stoff, Meldungen behalten ihren Text", () =>
        {
            var n = System.Text.Json.Nodes.JsonNode.Parse(Testdaten.Greybox1406.Value)!;
            const string Meldung = "Klosterhof am Osthang: 12 Lumpen auf dem Weg zum Markt.";
            var chronik = n["Wirtschaft"]!["Rivalen"]![0]!["Entscheidungen"]!.AsArray();
            chronik.Add(Meldung);
            var betrieb = n["Wirtschaft"]!["Betriebe"]!.AsArray().First(b => b!["Karren"]!.AsArray().Count > 0)!;
            betrieb["Lager"]!["Lumpen"] = 7;
            var karren = betrieb["Karren"]![0]!;
            karren["Ladung"]!["Lumpen"] = 3;
            karren["VormerkungVerkauf"] = new System.Text.Json.Nodes.JsonObject { ["Lumpen"] = 2 }; // vorgemerkter Handelsauftrag
            karren["VormerkungKauf"] = new System.Text.Json.Nodes.JsonObject();
            var json = n.ToJsonString();
            var (sim, spieler) = Speicherung.Laden(json);
            var w = sim.Wirtschaft!;
            Pruefe.Wahr(w.Daten.Waren.ContainsKey("Stoff") && !w.Daten.Waren.ContainsKey("Lumpen"), "Daten");
            Pruefe.Wahr(w.Daten.Waren["Papier"].Zutaten.ContainsKey("Stoff"), "Zutat von Papier");
            Pruefe.Wahr(w.Daten.Art(Betriebsart.Klosterhof).Rohstoffe.Contains("Stoff"), "Klosterhof");
            Pruefe.Wahr(w.Markt.Staende.Any(m => m.Ware == "Stoff") && w.Markt.Staende.All(m => m.Ware != "Lumpen"), "Markt");
            Pruefe.Wahr(w.Betriebe.Any(b => b.ImLager("Stoff") == 7 && b.Karren[0].Ladung.GetValueOrDefault("Stoff") == 3), "Lager und Ladung");
            Pruefe.Wahr(w.Betriebe.Any(b => b.Karren.Any(k => k.Vormerkung?.Verkauf.GetValueOrDefault("Stoff") == 2)), "vorgemerkter Handelsauftrag");
            Pruefe.Wahr(w.Daten.Berufe["Prediger"].Beschreibung.StartsWith("Stoff und Bienenwachs"), w.Daten.Berufe["Prediger"].Beschreibung);
            var neu = Speicherung.Speichern(sim, spieler, DateTime.UnixEpoch);
            Pruefe.Wahr(neu.Contains(Meldung), "die Chronik behält ihren Text");
            Pruefe.Gleich(1, Anzahl(neu, "Lumpen"), "Lumpen im neuen Spielstand (nur der alte Text)");
            var (wieder, ws) = Speicherung.Laden(neu);
            Pruefe.Gleich(neu, Speicherung.Speichern(wieder, ws, DateTime.UnixEpoch));
            Ticken(sim, 1200); // läuft weiter
        }),

        ("Stoff statt Lumpen: Nur der Name – dieselbe Partie mit beiden Namen verläuft bitgleich", () =>
        {
            string Partie(string daten)
            {
                var (sim, spieler) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = 1400 },
                    Wirtschaftsdaten.AusJson(daten), new NeuePartie(Rivalen: 3, Beruf: "Prediger"), karte: Stadtkarte.AusDatei(Datenpfad.Karte("greybox")));
                MitPrediger(sim.Wirtschaft!);
                Ticken(sim, 5 * Spielzeit.MinutenProTag + 500);
                var n = System.Text.Json.Nodes.JsonNode.Parse(Speicherung.Speichern(sim, spieler, DateTime.UnixEpoch))!.AsObject();
                return Spielstandfelder.MitLumpen(n).ToJsonString();
            }
            void MitPrediger(Stadtwirtschaft w) => Pruefe.Wahr(w.Betriebe.Any(b => b.Artdaten.Beruf == "Prediger"), "ein Prediger spielt mit");
            var json = File.ReadAllText(Datenpfad.Wirtschaft());
            var alt = Regex.Replace(json, @"\bStoff\b", "Lumpen");
            Pruefe.Wahr(alt != json, "Stoff in den Daten");
            Pruefe.Gleich(Partie(alt), Partie(json));
        }),

        ("Dolch statt Rapier: Umbenannt geladen = nie umbenannt – derselbe Spielstand, Wurf für Wurf gleich weiter", () =>
        {
            // Bezug: der alte Spielstand, einmal geladen und mit „Dolch“ gespeichert. Daraus wieder ein „alter“ mit Rapieren.
            var (sim, spieler) = Speicherung.Laden(Testdaten.Greybox1406.Value);
            Ticken(sim, 120);
            var bezug = Speicherung.Speichern(sim, spieler, DateTime.UnixEpoch);
            Pruefe.Wahr(!bezug.Contains("\"Dolch\": \""), "kein Giftanschlag geplant (dessen Feld heißt „Dolch“)");
            // Das Feld „Dolche“ der Giftdaten (Giftdolch, Schattendolch) hieß schon immer so – es bleibt.
            var alt = Regex.Replace(bezug, @"\bDolch(en|e|s)?\b(?!""\s*:\s*\{\s*""Giftdolch)", "Rapier$1");
            Pruefe.Wahr(Anzahl(alt, "Rapier") >= 10, $"Rapier im nachgebauten Spielstand: {Anzahl(alt, "Rapier")}");

            var (kopie, kopieSpieler) = Speicherung.Laden(alt);
            Pruefe.Gleich(bezug, Speicherung.Speichern(kopie, kopieSpieler, DateTime.UnixEpoch));
            Ticken(sim, 600);
            Ticken(kopie, 600);
            Pruefe.Gleich(Speicherung.Speichern(sim, spieler, DateTime.UnixEpoch), Speicherung.Speichern(kopie, kopieSpieler, DateTime.UnixEpoch));
        }),

        ("Dolch statt Rapier: Eine eigene Karte mit „produkt“: „Rapier“ lädt – in der Partie, in der Kartenprüfung und in der Kartenwerkstatt heißt die Ware Dolch", () =>
        {
            var pfad = Altkarte.Pfad("greybox");
            var json = File.ReadAllText(pfad);
            var alt = json.Replace("\"produkt\": \"Dolch\"", "\"produkt\": \"Rapier\"");
            Pruefe.Wahr(alt != json, "die Greybox hat einen Startbetrieb mit Dolch");
            var katalog = Gebaeudekatalog.AusDatei(Stadtkarte.KatalogZu(pfad));
            var daten = Wirtschaftsdaten.AusJson(File.ReadAllText(Datenpfad.Wirtschaft()));

            var karte = Stadtkarte.AusJson(alt, katalog); // würfe bei einem Fehler der Prüfung
            var start = karte.Startbelegung.Haeuser.SelectMany(h => h.Betriebe).Where(b => b.Produkt is not null).ToList();
            Pruefe.Wahr(start.Count > 0 && start.All(b => b.Produkt == "Dolch"), "Startbelegung der Karte");
            var (sim, _) = Partieaufbau.Erstellen(Partieeinstellungen.Standard, daten, new NeuePartie(Aufstellung: Aufstellungsart.Vorgabe), karte: karte);
            Pruefe.Wahr(sim.Wirtschaft!.Betriebe.Any(b => b.Art == Betriebsart.Giesserei && b.Produkt == "Dolch"), "Gießerei des KI-Hauses stellt Dolche her");

            var entwurf = Kartenentwurf.AusJson(alt, katalog);
            entwurf.Daten = daten;
            Pruefe.Wahr(entwurf.Start.Haeuser.SelectMany(h => h.Betriebe).Any(b => b.Produkt == "Dolch"), "Kartenwerkstatt");
            Pruefe.Wahr(entwurf.Start.Haeuser.SelectMany(h => h.Betriebe).All(b => b.Produkt != "Rapier"), "kein Rapier in der Kartenwerkstatt");
            Pruefe.Wahr(entwurf.Befunde.All(b => !b.Text.Contains("stellt")), "Kartenprüfung: " + string.Join(" | ", entwurf.Befunde.Select(b => b.Text)));
        }),

        ("Dolch statt Rapier: Die Kartenwerkstatt speichert eine Karte mit „Rapier“ wieder mit „Dolch“", () =>
        {
            var pfad = Altkarte.Pfad("greybox");
            var alt = File.ReadAllText(pfad).Replace("\"produkt\": \"Dolch\"", "\"produkt\": \"Rapier\"");
            Pruefe.Wahr(alt.Contains("Rapier"), "die Greybox hat einen Startbetrieb mit Dolch");
            var entwurf = Kartenentwurf.AusJson(alt, Gebaeudekatalog.AusDatei(Stadtkarte.KatalogZu(pfad)));
            var gespeichert = entwurf.ZuJson();
            Pruefe.Wahr(gespeichert.Contains("\"Dolch\""), "Dolch in der gespeicherten Karte");
            Pruefe.Wahr(!gespeichert.Contains("Rapier"), "kein Rapier in der gespeicherten Karte");
        }),

        ("Dolch statt Rapier: Ein Spielstand ohne Rapier bleibt zeichengleich (auch das Feld „Dolch“ eines Giftanschlags)", () =>
        {
            var knoten = System.Text.Json.Nodes.JsonNode.Parse("""{"Auftraege": [{"Dolch": "Giftdolch"}], "Lager": {"Dolch": 3}, "Text": "Ein Dolch hat ihn gestreift"}""");
            var vorher = knoten!.ToJsonString();
            Warenumbenennung.Umbenennen(knoten);
            Pruefe.Gleich(vorher, knoten.ToJsonString());
            var alt = System.Text.Json.Nodes.JsonNode.Parse("""{"Lager": {"Eisen": 1, "Rapier": 3, "Silber": 2}, "Waren": ["Beschlag", "Rapier"]}""");
            Warenumbenennung.Umbenennen(alt);
            Pruefe.Gleich("""{"Lager":{"Eisen":1,"Dolch":3,"Silber":2},"Waren":["Beschlag","Dolch"]}""", alt!.ToJsonString());
        }),
    };
}
