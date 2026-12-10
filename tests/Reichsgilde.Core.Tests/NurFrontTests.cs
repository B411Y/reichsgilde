using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Ki;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// H12 (freie Bauform abschaffen, 09.12.2026): Mit Häuserzeilen baut die KI nur noch an den Fronten. Sind alle Stellen an den Fronten belegt,
/// baut sie nicht – auch wenn auf dem freien Raster noch Platz wäre (früher der Rückfall in <c>KiRivale.KiBauorte</c>).
/// </summary>
static class NurFrontTests
{
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()));

    static Stadtwirtschaft Greybox()
    {
        var karte = "greybox";
        var rivalen = Kartenhaeuser.Anzahl(File.ReadAllText(Datenpfad.Karte(karte)));
        var (sim, _) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Zufallsstartwert = 1400, Siegbedingung = Siegbedingung.Endlos },
            Daten.Value, new NeuePartie(Rivalen: rivalen), karte: Stadtkarte.AusDatei(Datenpfad.Karte(karte)));
        sim.Tick();
        return sim.Wirtschaft!;
    }

    static Konto Reich(Stadtwirtschaft w, string name)
    {
        var k = w.KontoEroeffnen(name, startvermoegen: 1_000_000);
        k.Stand = 3;
        k.BerufLernen("Schmied");
        return k;
    }

    /// <summary>Hauptstraße West–Ost (z = 0) mit Kern im Norden und Mauerring im Süden (wie in ZeilenBauenTests, ohne schräge Gasse).</summary>
    const string KarteJson = """
    {
      "format": 2, "kennung": "nurfront", "stadt": "Frontstadt", "raster": 2.0,
      "mauern": [ { "name": "Stadtmauer", "linie": [[-150, -150], [150, -150], [150, 150], [-150, 150]] } ],
      "wege": [ { "name": "Hauptstraße", "klasse": "haupt", "linie": [[-100, 0], [100, 0]] } ],
      "bauzonen": [
        { "kennung": "N", "art": "kern", "flaeche": [[-90, -42], [90, -42], [90, -4], [-90, -4]] },
        { "kennung": "S", "art": "mauerring", "flaeche": [[-90, 4], [90, 4], [90, 42], [-90, 42]] }
      ],
      "gebaeude": [ { "kennung": "Markt", "katalog": "markt", "name": "Markt", "punkt": [0, -80] } ]
    }
    """;

    static Stadtwirtschaft Frontstadt(Wirtschaftsdaten daten, string karte = KarteJson)
    {
        var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos }, wirtschaftsdaten: daten);
        sim.Wirtschaft!.KarteSetzen(Stadtkarte.AusJson(karte, Gebaeudekatalog.AusJson(BauenTests.KatalogJson)));
        return sim.Wirtschaft;
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("H12 Bauen mit der Maus: An der Front rastet das Haus ein; weit weg von jeder Front heißt es „Hier ist keine Häuserzeile.“ statt der freien Form", () =>
        {
            var w = Frontstadt(Wirtschaftsdaten.AusJson(Datenpfad.OhneAktionspunkte()));
            var b = w.Bauen;
            var k = Reich(w, "Haus Maus");
            var nah = b.MausBefehl(new WohnhausBauen(0, 0, -8, 0));
            Pruefe.Wahr(nah.Front is not null, "an der Front eingerastet");
            Pruefe.Gleich(null, b.KeineZeile(nah));
            Pruefe.Gleich(null, b.BauVerboten(k, nah), "an der Front darf gebaut werden");
            var fern = b.MausBefehl(new WohnhausBauen(0, 0, -38, 0));
            Pruefe.Wahr(fern.Front is null, "keine Front in der Nähe");
            Pruefe.Gleich(Bauwesen.KeineZeileText, b.KeineZeile(fern));
            Pruefe.Gleich("Hier ist keine Häuserzeile.", Bauwesen.KeineZeileText);
            // Ohne Häuserzeilen bleibt die freie Form auf dem Raster
            var ohne = Frontstadt(Wirtschaftsdaten.AusJson(BauenTests.OhneZeilen(Datenpfad.OhneAktionspunkte())));
            var frei = ohne.Bauen.MausBefehl(new WohnhausBauen(0, 0, -38, 0));
            Pruefe.Wahr(frei.Front is null, "ohne Zeilen auf dem Raster");
            Pruefe.Gleich(null, ohne.Bauen.KeineZeile(frei));
        }),

        ("H12 KI nur an der Front: Sind die Fronten voll, bietet KiBauorte keine Stelle auf dem freien Raster an", () =>
        {
            var w = Greybox();
            var vorlage = new WerkstattBauen(Betriebsart.Giesserei, 0, 0, 0);
            // Werkstätten an allen Stellen der Fronten, bis keine mehr frei ist (je Haus eine Baustelle)
            var gebaut = 0;
            for (var i = 0; i < 400; i++)
            {
                var k = Reich(w, $"Haus Fuell{i}");
                if (w.Bauen.Frontorte(k, vorlage).FirstOrDefault() is not { } ort) break;
                Pruefe.Wahr(w.Ausfuehren(k, ort).Erfolg, $"Bau an der Front {i}");
                gebaut++;
            }
            Pruefe.Wahr(gebaut > 0, "an der Front gebaut");
            var ki = w.KiAnmelden(Reich(w, "Haus Spaet"), new KiProfil(MaxBetriebe: 1));
            Pruefe.Gleich(0, w.Bauen.Frontorte(ki.Konto, vorlage).Count);
            Pruefe.Gleich(0, w.Bauen.Bauorte(ki.Konto, vorlage).Count, "Bauorte sind mit Zeilen die Frontorte (H12 Schritt 3)");
            Pruefe.Gleich(0, ki.KiBauorte(vorlage, double.MaxValue).Count);
            // die freie Form auf dem Raster gibt es mit Zeilen nicht mehr (H12 Schritt 3). Gegenprobe: dieselbe Karte mit Daten ohne Zeilen hat
            // eine Rasterstelle, die frei ist und keines der Häuser dieser Partie überdeckt – mit Zeilen wird genau sie abgewiesen.
            var ohneZeilen = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos }, wirtschaftsdaten: BauenTests.SpieldatenOhneZeilen.Value).Wirtschaft!;
            ohneZeilen.KarteSetzen(Stadtkarte.AusDatei(Datenpfad.Karte("greybox")));
            var haeuser = w.Bauen.Grundstuecke.Select(Bauwesen.RechteckVon).ToList();
            var frei = ohneZeilen.Bauen.Bauorte(Reich(ohneZeilen, "Haus Raster"), vorlage)
                .FirstOrDefault(o => haeuser.All(h => !ohneZeilen.Bauen.RechteckVon(o).Ueberlappt(h)));
            Pruefe.Wahr(frei is not null && frei.Front is null, "ohne Zeilen gibt es eine freie Rasterstelle neben allen Häusern");
            Pruefe.Gleich(null, ohneZeilen.Bauen.PlatzVerboten(frei!), "ohne Zeilen frei");
            Pruefe.Gleich(Bauwesen.KeineZeileText, w.Bauen.PlatzVerboten(frei!));
            Pruefe.Gleich(Bauwesen.KeineZeileText, w.Bauen.BauVerboten(ki.Konto, frei));
            Pruefe.Wahr(!w.Ausfuehren(ki.Konto, frei).Erfolg, "kein Bau auf dem Raster");
        }),

        ("H12 Laden und Aufbau: Findet eine Werkstatt ohne Platz keine Front, bleibt sie ohne Grundstück und steht in der Liste „ohne“ – keine Ausnahme", () =>
        {
            // Nur eine Gasse: Werkstätten brauchen eine Karrenstraße, an dieser Stadt gibt es für sie keine Front
            var w = Frontstadt(Wirtschaftsdaten.AusJson(Datenpfad.OhneAktionspunkte()), KarteJson.Replace("\"klasse\": \"haupt\"", "\"klasse\": \"gasse\""));
            Pruefe.Wahr(w.Bauen.ZeilenAktiv && w.Bauen.Zeilenplaetze.Count > 0, "Zeilen an der Gasse");
            var vorlage = new WerkstattBauen(Betriebsart.Giesserei, 0, 0, 0);
            Pruefe.Gleich(0, w.Bauen.Startfrontorte(vorlage, nurInnen: false).Count, "keine Front für eine Werkstatt");
            var ohne = w.Bauen.OhnePlatzEinordnen(new[] { ("Gießerei ohne Platz", Betriebsart.Giesserei) });
            Pruefe.Gleich("Gießerei ohne Platz", string.Join(",", ohne));
            Pruefe.Wahr(w.Bauen.PlatzVon("Gießerei ohne Platz") is null, "ohne Grundstück");
            // derselbe Weg beim Aufbau einer Partie (zweite Stadtwerkstatt bei „Schwer“)
            var k = Reich(w, "Haus Schwer");
            w.BetriebEroeffnen("Gießerei an der Gasse", Betriebsart.Giesserei, k);
            w.StartbetriebeEinordnen();
            Pruefe.Wahr(w.Bauen.PlatzVon("Gießerei an der Gasse") is null, "beim Aufbau ohne Grundstück");
            Pruefe.Wahr(w.Betriebe.Any(b => b.Name == "Gießerei an der Gasse"), "der Betrieb bleibt");
        }),
    };
}
