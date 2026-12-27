using System.Text.Json.Nodes;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Ki;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

/// <summary>
/// Die KI-Häuser rechnen mit dem Hafen wie der Spieler: Die Ware einer Werkstatt und die Förderung eines Umlandbetriebs, deren Karren am Hafen
/// verkaufen, zählen mit dem Aufschlag auf Ausfuhrware (derselbe Wert wie im Bedienfeld, <see cref="Kalkulation.GewinnJeArbeitsminute"/> mit Betrieb);
/// Karrenkauf und Pacht rechnen die Fahrt zum näheren Handelsort (im Mittel der Jahre, im Winter ist der Hafen zu), nicht immer zum Marktplatz.
/// Die Proben stehen in Köln im Sommer wie in <see cref="HafenAufschlagTests"/>. Keine Liegenschaft der mitgelieferten Karten liegt näher am Hafen
/// als an einem Markt; für das Umland rechnen die Tests deshalb mit Köln ohne den Neumarkt in Deutz und ohne den Heumarkt.
/// </summary>
static class KiHafenRechnungTests
{
    const string Grube = "Grube am Silberberg";

    static readonly long Sommer = HafenAufschlagTests.Minute(1, 9);

    /// <summary>Die KI kauft keine Betriebe und stellt jede Stunde um, sobald eine Ware auch nur etwas mehr bringt.</summary>
    static readonly KiProfil Profil = new(Wechselschwelle: 0, MindestStundenJeProdukt: 0, MaxBetriebe: 0);

    /// <summary>Das KI-Haus der Probe mit einer Gießerei an diesem Bauort.</summary>
    static (Stadtwirtschaft W, KiRivale Ki, Betrieb B) Giesserei(string json, WerkstattBauen ort)
    {
        var (_, w, k) = HafenAufschlagTests.Koeln(json, Sommer);
        var e = w.Ausfuehren(k, ort);
        Pruefe.Wahr(e.Erfolg, e.Meldung);
        var b = w.Betriebe.Single(x => x.Konto == k);
        return (w, w.KiAnmelden(k, Profil), b);
    }

    /// <summary>Den Marktpreis einer Ware über ihre Nachfrage auf diesen Wert bringen (Preis ~ Wurzel der Nachfrage).</summary>
    static void PreisSetzen(Stadtwirtschaft w, string ware, double ziel)
    {
        for (var i = 0; i < 20; i++)
            if (ziel / w.Markt[ware].Preis is var f) w.Markt[ware].Jahreszeitfaktor *= f * f;
        Pruefe.Ungefaehr(ziel, w.Markt[ware].Preis, 1e-6);
    }

    /// <summary>
    /// Köln ohne Neumarkt (Deutz) und Heumarkt: Aus Deutz ist der Rheinhafen der nächste Handelsort. Silber ist auf Wunsch Ausfuhrware (Weidenmünd
    /// kauft es) mit diesem Aufschlag; in den Spieldaten ist kein Rohstoff Ausfuhrware.
    /// </summary>
    static (Stadtwirtschaft W, KiRivale Ki, Konto K) OhneNeumarkt(double? silberaufschlag = null, bool zumHafen = true, bool heutigesTempo = false)
    {
        var knoten = JsonNode.Parse(HafenAufschlagTests.Daten(silberaufschlag ?? 0.03, zumHafen))!;
        // mit dem Karrentempo bis Datenversion 116: Seit die Karren schneller sind, schaffen sie von dieser Grube auch ohne Hafen alles weg
        if (!heutigesTempo) foreach (var (typ, tempo) in new[] { ("Handkarren", 1.0), ("Pferdekarren", 0.8), ("Großer Pferdekarren", 1.3) }) knoten["logistik"]!["karren"]![typ]!["tempo"] = tempo;
        if (silberaufschlag is not null)
            knoten["schiffshandel"]!["staedte"]!.AsArray().Single(s => (string)s!["name"]! == "Weidenmünd")!["kauft"]!["Silber"] =
                new JsonObject { ["faktor"] = 1.3, ["menge"] = 50 };
        var karte = JsonNode.Parse(File.ReadAllText(Datenpfad.Karte("koeln")))!;
        var gebaeude = karte["gebaeude"]!.AsArray();
        foreach (var g in gebaeude.Where(g => (string?)g!["kennung"] is "MarktDeutz" or "MarktSued").ToList()) gebaeude.Remove(g);
        var katalog = File.ReadAllText(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "katalog.json"));

        var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = 1400 },
            new Spielzeit(Sommer), Wirtschaftsdaten.AusJson(knoten.ToJsonString()));
        var w = sim.Wirtschaft!;
        w.KarteSetzen(Stadtkarte.AusJson(karte.ToJsonString(), Gebaeudekatalog.AusJson(katalog)));
        w.EinwohnerZaehlen();
        var k = w.KontoEroeffnen("Haus Probe", startvermoegen: 1_000_000);
        k.Stand = 1;
        k.WohnhausStufe = 1;
        k.BerufLernen("Schmied");
        w.Wohnen.HauswertAktualisieren(k);
        return (w, w.KiAnmelden(k, Profil), k);
    }

    static int Markt(Stadtwirtschaft w, Betrieb b, string typ) => w.Fahrzeit(b, typ, true) + w.Fahrzeit(b, typ, false);

    static int Hafen(Stadtwirtschaft w, Betrieb b, string typ) => w.FahrzeitZumHafen(b, typ, true)!.Value + w.FahrzeitZumHafen(b, typ, false)!.Value;

    /// <summary>Drei von vier Jahren zum Hafen, im Winter zum Marktplatz, dazu das Verweilen am Handelsort.</summary>
    static double Rundfahrt(Stadtwirtschaft w, Betrieb b, string typ) =>
        0.75 * Hafen(w, b, typ) + 0.25 * Markt(w, b, typ) + w.Daten.Logistik.VerweilenMinuten;

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("KI-Hafenrechnung: Die Ware einer Werkstatt am Hafen wählt die KI mit dem Aufschlag – Silberringe, die ohne ihn etwas weniger brächten als " +
         "Beschläge; Gegenproben: ohne Aufschlag in den Daten und am Marktplatz bleibt sie bei Beschlägen", () =>
        {
            foreach (var (aufschlag, ort, erwartet, fall) in new[]
                     {
                         (0.03, HafenAufschlagTests.NahAmHafen.Value, "Silberring", "am Hafen"),
                         (0.0, HafenAufschlagTests.NahAmHafen.Value, "Beschlag", "am Hafen ohne Aufschlag"),
                         (0.03, HafenAufschlagTests.NahAmMarkt.Value, "Beschlag", "am Marktplatz"),
                     })
            {
                var (w, ki, b) = Giesserei(HafenAufschlagTests.Daten(aufschlag), ort);
                Pruefe.Wahr(w.Ausfuehren(b.Konto, new ProduktWaehlen(b.Name, "Beschlag")).Erfolg, "Beschlag gewählt");
                // Dolche billig; Silberringe bringen ohne Aufschlag je Minute 2 % weniger als Beschläge, mit 3 % auf den Erlös rund 2–3 % mehr
                PreisSetzen(w, "Dolch", w.Markt["Dolch"].Preis * 0.55);
                var ring = w.Daten.Waren["Silberring"];
                var zutaten = ring.Zutaten.Sum(z => w.Markt[z.Key].Preis * z.Value);
                PreisSetzen(w, "Silberring", (0.98 * ki.GewinnJeArbeitsminute("Beschlag") * ring.Zeit + zutaten) / (1 - w.Umsatzsteuer));
                Pruefe.Gleich(ort == HafenAufschlagTests.NahAmHafen.Value, w.FaehrtZumHafen(b, b.Karren[0].Typ), $"{fall}: Karren zum Hafen");
                ki.Stunde();
                Pruefe.Gleich(erwartet, b.Produkt, fall);
            }
        }),

        ("KI-Hafenrechnung: Eine Schänke am Hafen rechnet den Teil, den der Karren verkauft, mit dem Aufschlag – ohne ki.schaenke die ganze Ware, " +
         "mit ki.schaenke nur, was nicht an die Gäste geht", () =>
        {
            foreach (var gaesteanteil in new double?[] { null, 0.01, 1 })
            {
                var knoten = JsonNode.Parse(HafenAufschlagTests.Daten(0.03))!;
                if (gaesteanteil is { } g) knoten["ki"]!["schaenke"] = new JsonObject { ["gaesteanteil"] = g };
                var (_, w, k) = HafenAufschlagTests.Koeln(knoten.ToJsonString(), Sommer);
                k.BerufLernen("Wirt");
                var hafen = HafenAufschlagTests.NahAmHafen.Value;
                var e = w.Ausfuehren(k, hafen with { Art = Betriebsart.Schaenke });
                Pruefe.Wahr(e.Erfolg, e.Meldung);
                var b = w.Betriebe.Single(x => x.Konto == k);
                w.Einstellen(b, "Geselle", 1);
                var ki = w.KiAnmelden(k);
                Pruefe.Ungefaehr(1.03, w.HafenFaktor(b, "Dünnbier"), 1e-12);
                var ware = w.Daten.Waren["Dünnbier"];
                var stueck = Kalkulation.Leistung(w, b) * b.Arbeitsminuten / b.MinutenJeStueck("Dünnbier");
                var gaeste = gaesteanteil is { } a ? Math.Min(1, w.Gastwirtschaft.ErwarteteGaeste(b) * a / stueck) : 0;
                var preis = gaeste * w.Gastwirtschaft.Ausschankpreis("Dünnbier") + (1 - gaeste) * w.Markt["Dünnbier"].Preis * 1.03;
                var zutaten = ware.Zutaten.Sum(z => w.Markt[z.Key].Preis * z.Value);
                Pruefe.Ungefaehr((preis * (1 - w.Umsatzsteuer) - zutaten) / ware.Zeit, ki.SchankwertJeArbeitsminute(b, "Dünnbier"), 1e-9);
            }
        }),

        ("KI-Hafenrechnung: Die Förderung einer Grube, deren Karren zum Hafen fahren, teilt die KI mit dem Aufschlag auf – mehr Silber, wenn es " +
         "Ausfuhrware ist; ohne Aufschlag und ohne Karren zum Hafen hälftig", () =>
        {
            foreach (var (aufschlag, zumHafen, erwartet) in new[] { (0.05, true, 0.65), (0.0, true, 0.5), (0.05, false, 0.5) })
            {
                var (w, ki, k) = OhneNeumarkt(aufschlag, zumHafen);
                // (der langsame Pferdekarren führe zu beiden an der Höchstdauer: Gleichstand, also zum Marktplatz)
                var b = w.BetriebEroeffnen(Grube, Betriebsart.Mine, k, startkarren: "Großer Pferdekarren");
                Pruefe.Gleich(zumHafen, w.FaehrtZumHafen(b, b.Karren[0].Typ), "Karren zum Hafen");
                Pruefe.Wahr(w.Ausfuehren(k, new FoerderungAufteilen(b.Name, 0.5)).Erfolg, "hälftig");
                // Silber bringt je Minute 20 % mehr als Eisen (Vorsprung 0,09, unter der Stufe 0,10), mit 5 % Aufschlag 26 % (0,115)
                PreisSetzen(w, "Silber", 1.2 * w.Markt["Eisen"].Preis / w.Daten.Waren["Eisen"].Zeit * w.Daten.Waren["Silber"].Zeit);
                ki.Stunde();
                Pruefe.Ungefaehr(erwartet, b.Silberanteil, 1e-9);
            }
        }),

        ("KI-Hafenrechnung: Karrenkauf an einer Werkstatt am Hafen – Durchfluss nach der Fahrt zum Hafen (im Winter zum Marktplatz), jede Karrenart; " +
         "am Marktplatz und ohne Karren zum Hafen weiter die Rechnung des Kerns", () =>
        {
            var (w, ki, b) = Giesserei(HafenAufschlagTests.Daten(0.03), HafenAufschlagTests.NahAmHafen.Value);
            var arten = w.Daten.Logistik.Karren.Keys.OrderBy(x => x, StringComparer.Ordinal).ToList();
            foreach (var typ in arten)
            {
                Pruefe.Wahr(Hafen(w, b, typ) < Markt(w, b, typ), $"{typ}: Hafen näher");
                var ladung = Math.Min(w.Daten.Logistik.Karren[typ].Gesamtkapazitaet, b.LagerKapazitaetJeWare * Math.Max(b.WarenInArbeit.Count, b.Zutaten.Count));
                Pruefe.Ungefaehr(ladung / Rundfahrt(w, b, typ), ki.Durchfluss(b, typ), 1e-9);
            }
            // Der Karrenplan nimmt diesen Durchfluss
            var alt = b.Karren.Sum(x => ki.Durchfluss(b, x.Typ));
            foreach (var p in ki.Karrenplaene(b, 0.5))
                Pruefe.Ungefaehr(DetMathe.Pow(0.5, (alt + ki.Durchfluss(b, p.Typ)) / alt), p.StillstandNachher, 1e-9);

            var (wm, kim, bm) = Giesserei(HafenAufschlagTests.Daten(0.03), HafenAufschlagTests.NahAmMarkt.Value);
            var (wo, kio, bo) = Giesserei(HafenAufschlagTests.Daten(0.03, zumHafen: false), HafenAufschlagTests.NahAmHafen.Value);
            foreach (var typ in arten)
            {
                Pruefe.Gleich(wm.Werkstaetten.Durchfluss(bm, typ, bm.LagerKapazitaetJeWare), kim.Durchfluss(bm, typ), $"am Marktplatz {typ}");
                Pruefe.Gleich(wo.Werkstaetten.Durchfluss(bo, typ, bo.LagerKapazitaetJeWare), kio.Durchfluss(bo, typ), $"ohne Karren zum Hafen {typ}");
            }
        }),

        ("KI-Hafenrechnung: Dieselbe Grube mit dem heutigen Karrentempo – die KI schätzt die Fahrt wie der Kern nach der Pacht; die schnelleren Karren schaffen mit und ohne Hafen die ganze Förderung", () =>
        {
            var (w, ki, k) = OhneNeumarkt(heutigesTempo: true);
            var (_, kio, _) = OhneNeumarkt(zumHafen: false, heutigesTempo: true);
            Pruefe.Gleich((1.1, 0.88, 1.43), (w.Daten.Logistik.Karren["Handkarren"].Tempo, w.Daten.Logistik.Karren["Pferdekarren"].Tempo, w.Daten.Logistik.Karren["Großer Pferdekarren"].Tempo));
            var mit = ki.UmlandSchaetzen(Grube, Betriebsart.Mine)!.Value;
            var ohne = kio.UmlandSchaetzen(Grube, Betriebsart.Mine)!.Value;
            Console.WriteLine($"      mit Hafen {mit}, ohne {ohne}");
            Pruefe.Gleich(ohne.Wert, mit.Wert, "gleicher Wert der Förderung");
            Pruefe.Ungefaehr(1, mit.Anteil, 1e-9);
            Pruefe.Ungefaehr(1, ohne.Anteil, 1e-9);
            var b = w.BetriebEroeffnen(Grube, Betriebsart.Mine, k);
            Pruefe.Wahr(Hafen(w, b, mit.Typ) < Markt(w, b, mit.Typ), $"Hafen {Hafen(w, b, mit.Typ)}, Markt {Markt(w, b, mit.Typ)}");
            var ladung = Math.Min(w.Daten.Logistik.Karren[mit.Typ].Gesamtkapazitaet, b.LagerKapazitaetJeWare * 2);
            Pruefe.Ungefaehr(ladung / Rundfahrt(w, b, mit.Typ), ki.Durchfluss(b, mit.Typ), 1e-9);
        }),

        ("KI-Hafenrechnung: Pacht im Umland – liegt der Hafen näher, schätzt die KI Karren und weggebrachte Förderung nach der Fahrt dorthin (dieselbe, " +
         "die der Kern nach der Pacht rechnet) und zählt den Aufschlag, wenn der Rohstoff Ausfuhrware ist", () =>
        {
            var (w, ki, k) = OhneNeumarkt();
            var (wo, kio, _) = OhneNeumarkt(zumHafen: false);
            var mit = ki.UmlandSchaetzen(Grube, Betriebsart.Mine)!.Value;
            var ohne = kio.UmlandSchaetzen(Grube, Betriebsart.Mine)!.Value;
            var gewinn = Kalkulation.ErwarteterJahresgewinn(w, Betriebsart.Mine);
            var nachWeg = ki.NachDemWeg(Grube, Betriebsart.Mine, gewinn);
            var nachWegOhne = kio.NachDemWeg(Grube, Betriebsart.Mine, gewinn);
            Pruefe.Wahr(nachWeg.Gewinn - nachWeg.Karrenkosten / 6 > nachWegOhne.Gewinn - nachWegOhne.Karrenkosten / 6,
                $"mit Hafen {nachWeg}, ohne {nachWegOhne}");
            Pruefe.Gleich(ohne.Wert, mit.Wert, "Eisen und Silber sind keine Ausfuhrware: gleicher Wert");

            // Mit Silber als Ausfuhrware und etwas teurer als Eisen: drei von vier Jahren 5 % mehr auf den Wert der Förderung
            var (ws, kis, _) = OhneNeumarkt(0.05);
            var (w0, ki0, _) = OhneNeumarkt(0);
            foreach (var x in new[] { ws, w0 }) PreisSetzen(x, "Silber", 1.2 * x.Markt["Eisen"].Preis / x.Daten.Waren["Eisen"].Zeit * x.Daten.Waren["Silber"].Zeit);
            var (s5, s0) = (kis.UmlandSchaetzen(Grube, Betriebsart.Mine)!.Value, ki0.UmlandSchaetzen(Grube, Betriebsart.Mine)!.Value);
            Pruefe.Ungefaehr(s0.Wert * (1 + 0.75 * 0.05), s5.Wert, 1e-6);
            Pruefe.Ungefaehr(ki0.NachDemWeg(Grube, Betriebsart.Mine, gewinn).Gewinn + s5.Wert - s0.Wert - (1 - s0.Anteil) * (s5.Wert - s0.Wert),
                kis.NachDemWeg(Grube, Betriebsart.Mine, gewinn).Gewinn, 1e-6);

            // Dieselbe Fahrt wie nach der Pacht: Anteil = Karren × Ladung ÷ Rundfahrt × Fahrminuten ÷ Förderung, höchstens 1
            var b = w.BetriebEroeffnen(Grube, Betriebsart.Mine, k);
            Pruefe.Wahr(Hafen(w, b, mit.Typ) < Markt(w, b, mit.Typ), $"Hafen {Hafen(w, b, mit.Typ)}, Markt {Markt(w, b, mit.Typ)}");
            var bO = wo.BetriebEroeffnen(Grube, Betriebsart.Mine, wo.Konten.Single(x => x.Inhaber == "Haus Probe"));
            var ladung = Math.Min(w.Daten.Logistik.Karren[mit.Typ].Gesamtkapazitaet, w.Daten.Logistik.LagerJeWare * 2);
            var foerderungOhne = ohne.Karren * ladung / (double)(Markt(wo, bO, ohne.Typ) + w.Daten.Logistik.VerweilenMinuten) * KiRivale.FahrminutenJeKarrenUndJahr / ohne.Anteil;
            Pruefe.Wahr(ohne.Anteil < 1, $"ohne Hafen schaffen {ohne.Karren} Karren nicht alles ({ohne.Anteil:0.00})");
            Pruefe.Gleich(ohne.Typ, mit.Typ);
            Pruefe.Ungefaehr(Math.Min(1, mit.Karren * ladung / Rundfahrt(w, b, mit.Typ) * KiRivale.FahrminutenJeKarrenUndJahr / foerderungOhne), mit.Anteil, 1e-9);
        }),
    };
}
