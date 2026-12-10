using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Häuserzeilen, Startlos an den Fronten (08.12.2026) – Befunde der Prüfung: Der gemerkte Vorrat des Loses hängt auch an den Zeilen (dieselbe
/// Karte mit und ohne Abschnitt „zeilen“), eine Karte ohne Fronten im Stadtinneren meldet verständlich, dass kein Haus Platz hat, und die
/// Meldung bei fehlendem Abriss-Geld nennt Bau und Abriss einzeln, wenn der Bau etwas kostet.
/// </summary>
static class StartfrontTests
{
    static readonly Lazy<string> DatenText = new(() => File.ReadAllText(Datenpfad.Wirtschaft()));
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusJson(DatenText.Value));

    /// <summary>Eine kleine Stadt in einer Mauer: Bauzone Kern weit weg von jeder Straße – also keine Straßenfront im Stadtinneren.</summary>
    const string OhneFrontenJson = """
    {
      "format": 2, "kennung": "ohnefronten", "stadt": "Frontlos", "raster": 2.0,
      "mauern": [ { "name": "Stadtmauer", "linie": [[-150, -150], [150, -150], [150, 150], [-150, 150]] } ],
      "wege": [ { "name": "Hauptstraße", "klasse": "haupt", "linie": [[-100, 0], [100, 0]] } ],
      "bauzonen": [ { "kennung": "K", "art": "kern", "flaeche": [[-60, 70], [60, 70], [60, 120], [-60, 120]] } ],
      "gebaeude": [ { "kennung": "Markt", "katalog": "markt", "name": "Markt", "punkt": [0, -80] } ]
    }
    """;

    /// <summary>Die Stadt von <c>ZeilenBauenTests</c>: Hauptstraße mit Kern im Norden und Mauerring im Süden.</summary>
    const string ZeilenstadtJson = """
    {
      "format": 2, "kennung": "zeilentest", "stadt": "Zeilenstadt", "raster": 2.0,
      "mauern": [ { "name": "Stadtmauer", "linie": [[-150, -150], [150, -150], [150, 150], [-150, 150]] } ],
      "wege": [ { "name": "Hauptstraße", "klasse": "haupt", "linie": [[-100, 0], [100, 0]] } ],
      "bauzonen": [
        { "kennung": "N", "art": "kern", "flaeche": [[-90, -42], [90, -42], [90, -4], [-90, -4]] },
        { "kennung": "S", "art": "mauerring", "flaeche": [[-90, 4], [90, 4], [90, 42], [-90, 42]] }
      ],
      "gebaeude": [ { "kennung": "Markt", "katalog": "markt", "name": "Markt", "punkt": [0, -80] } ]
    }
    """;

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Startfront: Dieselbe Karte mit und ohne Häuserzeilen gelost – der gemerkte Vorrat gilt nur für dieselben Zeilen (Greybox: 4 an der Front, 5 auf dem Raster, und wieder 4)", () =>
        {
            var karte = Stadtkarte.AusDatei(Datenpfad.Karte("greybox")); // eine Instanz für alle drei Lose
            var ohne = Wirtschaftsdaten.AusJson(BauenTests.OhneZeilen(DatenText.Value));
            var mit1 = Startortlos.Losen(karte, Daten.Value, 3, 4)!;
            Pruefe.Wahr(mit1.All(o => o.WohnhausOrt?.Front is not null && o.WerkstattOrt?.Front is not null), "mit Zeilen: an der Front");
            Pruefe.Gleich(4, Startortlos.Haeuser(karte, Daten.Value));
            var raster = Startortlos.Losen(karte, ohne, 3, 5)!;
            Pruefe.Wahr(raster.All(o => o.WohnhausOrt is null && o.WerkstattOrt is null), "ohne Zeilen: auf dem Raster, nicht der gemerkte Vorrat der Fronten");
            Pruefe.Gleich(5, Startortlos.Haeuser(karte, ohne));
            var mit2 = Startortlos.Losen(karte, Daten.Value, 3, 4)!;
            Pruefe.Gleich(string.Join(";", mit1), string.Join(";", mit2), "wieder mit Zeilen: dieselben Frontorte wie beim ersten Mal");
            // andere Werte der Zeilen (Abstand der Einzelhäuser) rechnen neu – das Ergebnis ist dann das einer frischen Karte
            var anders = Wirtschaftsdaten.AusJson(System.Text.Json.Nodes.JsonNode.Parse(DatenText.Value)!.AsObject().Also(j => j["zeilen"]!["einzelAbstand"] = 6).ToJsonString());
            var frisch = Startortlos.Losen(Stadtkarte.AusDatei(Datenpfad.Karte("greybox")), anders, 3, 4)!;
            Pruefe.Gleich(string.Join(";", frisch), string.Join(";", Startortlos.Losen(karte, anders, 3, 4)!), "andere Zeilenwerte: wie eine frische Karte");
        }),

        ("Startfront: Ohne Straßenfront im Stadtinneren passt kein Haus – klare Meldung statt Absturz, kein Rückfall auf das Raster (Designfrage)", () =>
        {
            var karte = Stadtkarte.AusJson(OhneFrontenJson, Gebaeudekatalog.AusJson(BauenTests.KatalogJson));
            Pruefe.Gleich(0, Startortlos.Haeuser(karte, Daten.Value));
            Pruefe.Gleich(0, Partiebesetzung.HoechstensKi(karte, daten: Daten.Value));
            Pruefe.WirftMitMeldung(() => Startortlos.Losen(karte, Daten.Value, 1, 1), "An den Häuserzeilen im Stadtinneren ist Platz für 0 Häuser");
            Pruefe.WirftMitMeldung(() => Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos }, Daten.Value,
                new NeuePartie(Rivalen: 0), karte: karte), "Straßenfronten der Bauzonen in Kern und Mauerring");
        }),

        ("Startfront: Fehlt Geld für Bau und Abriss, nennt die Meldung beide einzeln und die Summe (Werkstatt an der Hauptstraße)", () =>
        {
            var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos }, wirtschaftsdaten: Wirtschaftsdaten.AusJson(Datenpfad.OhneAktionspunkte()));
            var w = sim.Wirtschaft!;
            w.KarteSetzen(Stadtkarte.AusJson(ZeilenstadtJson, Gebaeudekatalog.AusJson(BauenTests.KatalogJson)));
            Konto Haus(string name, double geld)
            {
                var k = w.KontoEroeffnen(name, startvermoegen: geld);
                k.Stand = 1;
                k.BerufLernen("Schmied");
                w.Wohnen.HauswertAktualisieren(k);
                return k;
            }
            var reich = Haus("Haus Reich", 1e9);
            var vorlage = new WerkstattBauen(Betriebsart.Giesserei, 0, 0, 0);
            var ort = w.Bauen.Frontorte(reich, vorlage).First(o => w.Bauen.Abriss(o).Geld > 0);
            var v = w.Bauen.Vorschau(reich, ort);
            var abriss = v.Abriss;
            var bau = v.Kosten - v.Abriss + v.Unterhalt; // Bau und ein Jahr Unterhalt, wie BauherrVerboten
            Pruefe.Wahr(abriss > 0 && bau > 0, $"Abriss {abriss}, Bau {bau}");
            var arm = Haus("Haus Arm", bau + abriss - 1);
            var meldung = w.Bauen.BauVerboten(arm, ort);
            Pruefe.Wahr(meldung is not null && meldung.Contains($"Der Bau kostet {Zahlenformat.Ganz(bau)} ") && meldung.Contains($"der Abriss {Zahlenformat.Ganz(abriss)} ")
                        && meldung.Contains($"zusammen {Zahlenformat.Ganz(bau + abriss)}") && meldung.Contains("es fehlen 1"), meldung ?? "erlaubt?");
        }),
    };

    static T Also<T>(this T wert, Action<T> tun)
    {
        tun(wert);
        return wert;
    }
}
