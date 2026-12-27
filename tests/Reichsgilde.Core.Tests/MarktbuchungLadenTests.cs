using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;
using static MarktbuchungTests;

/// <summary>
/// Die gebuchte Bahn folgt ganz aus der Buchung: vor und nach dem Laden dieselbe, auch wenn sich Belag oder Jahreszeit unterwegs geändert haben. Dazu Fälle am
/// Rand der Suche (Karte ohne Ringfahrbahn, Vorschau ändert nichts, Durchfahrt aufs Land, Fahrt ohne Standzeit).
/// </summary>
static class MarktbuchungLadenTests
{
    static readonly DateTime Datum = new(2026, 1, 1);
    static readonly Lazy<Stadtkarte> Koeln = new(() => Stadtkarte.AusDatei(Datenpfad.Karte("koeln")));

    /// <summary>In welchem Abschnitt der Fahrt er gerade ist.</summary>
    static string Phase(Marktbuchung b, long t) => b.TorVon <= t && t < b.TorBis ? "Tor" : b.BrueckeVon <= t && t < b.BrueckeBis ? "Brücke" : !b.Losgefahren ? "wartet"
        : b.Halt is null ? "Durchfahrt" : t < b.Ankunft ? "hin" : b.OhneEnde ? "steht ohne Ende" : t < b.HaltBis ? "steht" : "heim";

    static List<(string Name, Marktbuchung B, List<Bahnpunkt> Bahn)> Bahnen(Stadtwirtschaft w) => w.Betriebe.SelectMany(b => b.Karren)
        .Where(k => w.BuchungVon(k) is { Erledigt: false }).Select(k => ($"{k.Heimat.Name}/{k.Name}", w.BuchungVon(k)!, w.Karrenbahn(k)!.ToList())).ToList();

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Marktbuchung laden: Köln, drei Jahre mit eigenen und fremden Karren – jede Bahn ist nach dem Laden dieselbe, in jedem Abschnitt der Fahrt und über den Jahreswechsel, und sie endet zur gebuchten Minute", () =>
        {
            var (sim, spieler) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = 7 },
                Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()), new NeuePartie(Rivalen: 7), karte: Koeln.Value);
            var w = sim.Wirtschaft!;
            var phasen = new SortedSet<string>(StringComparer.Ordinal);
            var ueberJahr = 0;
            for (var i = 0; i < 3 * 1140 + 60; i++)
            {
                MarktbuchungFaelleTests.Fahren(w, spieler, i);
                sim.Tick();
                var t = sim.Zeit.VergangeneMinuten;
                var bahnen = Bahnen(w); // jede Bahn zum ersten Mal gleich nach dem Buchen
                foreach (var (name, b, bahn) in bahnen)
                    if (bahn.Count > 0) Pruefe.Ungefaehr(b.Daheim ?? b.Ankunft, bahn[^1].Minute, 1e-6);
                var neu = bahnen.Select(x => Phase(x.B, t)).Any(p => !phasen.Contains(p));
                if (!neu && t % 1140 is not (0 or 5) || bahnen.Count == 0) continue;
                foreach (var x in bahnen)
                {
                    phasen.Add(Phase(x.B, t));
                    if (x.B.Anfrage / 1140 != t / 1140 && x.B.Losgefahren && !x.B.OhneEnde) ueberJahr++;
                }
                var text = Speicherung.Speichern(sim, spieler, Datum);
                var (kopie, k2) = Speicherung.Laden(text);
                Pruefe.Gleich(text, Speicherung.Speichern(kopie, k2, Datum), "gleich gespeichert");
                var geladen = Bahnen(kopie.Wirtschaft!);
                Pruefe.Gleich(bahnen.Count, geladen.Count);
                for (var j = 0; j < bahnen.Count; j++)
                    Pruefe.Wahr(bahnen[j].Bahn.SequenceEqual(geladen[j].Bahn), $"{sim.Zeit.DatumText}, {bahnen[j].Name}, {Phase(bahnen[j].B, t)}: andere Bahn nach dem Laden");
            }
            foreach (var p in new[] { "heim", "hin", "steht", "steht ohne Ende", "wartet" }) Pruefe.Wahr(phasen.Contains(p), $"{p} fehlt: {string.Join(", ", phasen)}");
            Pruefe.Wahr(ueberJahr > 0, "keine Fahrt über den Jahreswechsel");
        }),

        ("Marktbuchung laden: Der Belag ändert sich unterwegs – dieselbe Bahn, auch nach der Ausfahrt aus einem offenen Halt", () =>
        {
            var (sim, w, k) = MitWegebau();
            var b = Haus(w, k, Sueden, "Pferdekarren");
            var karren = b.Karren[0];
            Ok(Los(w, b));
            var vorher = w.Karrenbahn(karren)!.ToList();
            // unterwegs wird die Straße schlechter: Die Buchung gilt weiter
            var netz = w.BuchungVon(karren)!;
            var stuecke = w.WegDerBuchung(netz, false)!.Stuecke;
            var frisch = w.Fahrminuten(stuecke, 1);
            for (var j = 0; j < 20; j++)
            {
                for (var i = 0; i < 3000; i++) w.Wegebau.FahrtZaehlen(b, fahrt: new Fahrtart(Karrenklasse.Pferdekarren, Heumarkt, netz.Halt!.Value, false));
                w.Wegebau.Jahresende();
            }
            Pruefe.Wahr(Math.Abs(w.Fahrminuten(stuecke, 1) - frisch) > 1, "der Weg ist ausgetreten");
            netz.BahnHin = netz.Bahn = null; // wie nach dem Laden
            Pruefe.Wahr(vorher.SequenceEqual(w.Karrenbahn(karren)!), "hin");
            Ticken(sim, netz.Ankunft + 30);
            Ok(w.Ausfuehren(k, new KarrenZurueck(b.Name, new[] { 0 })));
            var mitHeim = w.Karrenbahn(karren)!.ToList();
            Pruefe.Wahr(mitHeim.Take(vorher.Count).SequenceEqual(vorher), "die Punkte bis zum Halt bleiben");
        }),

        ("Marktbuchung laden: Der Betrieb, von dem die Fahrt kam, wird verkauft, während der Karren am Halt steht – die Bahn bleibt, abgefragt oder nicht, geladen oder nicht, mit und ohne Ausfahrt", () =>
        {
            List<Bahnpunkt>? hin = null, ganz = null; // die Bahnen des ersten Laufs: vor dem Verkauf abgefragt
            foreach (var art in new[] { "Handkarren", "Pferdekarren" })
            {
                (hin, ganz) = (null, null);
                foreach (var (abgefragt, geladen) in new[] { (true, false), (true, true), (false, false), (false, true) })
                {
                    var fall = $"{art}, {(abgefragt ? "vorher" : "nicht")} abgefragt, {(geladen ? "geladen" : "nicht geladen")}";
                    var (sim, w, k) = MitWegebau();
                    var (a, start) = (Haus(w, k, Sueden, art), Haus(w, k, Westen));
                    var karren = a.Karren[0];
                    Ok(Los(w, a, start.Name));
                    Ticken(sim, karren.Ankunft + 2);
                    Pruefe.Gleich(start.Name, karren.StandortBetrieb);
                    Ok(Los(w, a));
                    var b = w.BuchungVon(karren)!;
                    Pruefe.Gleich(Fahrziel.Betrieb(start), b.Start);
                    if (abgefragt)
                    {
                        var vorher = w.Karrenbahn(karren)!.ToList();
                        Pruefe.Wahr(vorher.Count > 10, $"{vorher.Count} Punkte");
                        if (hin is null) hin = vorher;
                        else Pruefe.Wahr(hin.SequenceEqual(vorher), $"{fall}: gleicher Ablauf, andere Bahn");
                    }
                    Ticken(sim, b.Ankunft + 30);
                    Ok(w.Ausfuehren(k, new BetriebVerkaufen(start.Name)));
                    Pruefe.Wahr(w.BetriebMitName(start.Name) is null && w.BuchungVon(karren) is { OhneEnde: true }, $"{fall}: verkauft, der Karren steht weiter");

                    void Laden()
                    {
                        // (nur die Buchungen vergleichen: Betriebe ohne Platz bekommen beim Laden erst einen)
                        string Stand() => System.Text.Json.JsonSerializer.Serialize(w.Marktbuchungen.Sichern());
                        var vorher = Stand();
                        (sim, k) = Speicherung.Laden(Speicherung.Speichern(sim, k, Datum));
                        w = sim.Wirtschaft!;
                        Pruefe.Gleich(vorher, Stand(), "gleich gespeichert");
                        a = w.BetriebMitName(a.Name)!;
                        w.WegeFuerTestSetzen(a, Sueden);
                        karren = a.Karren[0];
                    }
                    if (geladen) Laden();
                    Pruefe.Wahr(hin!.SequenceEqual(w.Karrenbahn(karren)!), $"{fall}: andere Bahn nach dem Verkauf ({w.Karrenbahn(karren)!.Count} statt {hin!.Count} Punkte)");
                    Ok(w.Ausfuehren(k, new KarrenZurueck(a.Name, new[] { 0 })));
                    if (geladen) Laden(); // die Ausfahrt ist gebucht, noch nie abgefragt
                    var mitHeim = w.Karrenbahn(karren)!.ToList();
                    Pruefe.Wahr(mitHeim.Count > hin!.Count && mitHeim.Take(hin.Count).SequenceEqual(hin), $"{fall}: die Punkte bis zum Halt bleiben");
                    if (ganz is null) ganz = mitHeim;
                    else Pruefe.Wahr(ganz.SequenceEqual(mitHeim), $"{fall}: andere Bahn mit Ausfahrt");
                    Ticken(sim, w.BuchungVon(karren)!.Daheim!.Value + 2);
                    Pruefe.Gleich(KarrenZustand.AmBetrieb, karren.Zustand);
                }
            }
        }),

        ("Marktbuchung: aus der Stadt aufs Land gilt die Bahn ab der Abfahrt, auch wenn die Fahrzeit gekappt ist", () =>
        {
            var knoten = System.Text.Json.Nodes.JsonNode.Parse(OhneHafen.Value)!.AsObject();
            knoten["logistik"]!["weglaenge"]!["hoechstMinuten"] = 155;
            var (sim, w, k) = HafenAufschlagTests.Koeln(knoten.ToJsonString(), HafenAufschlagTests.Minute(1, 10), Ringpruefkarte.Neu()); // in Köln führt der Weg nach Süden seit dem 27.12.2026 nicht mehr am Platz vorbei
            w.KarrenAutomatisch = false;
            var (stadt, land) = (Haus(w, k, Schaenke, "Pferdekarren"), Haus(w, k, Sueden, art: Betriebsart.Mine));
            var karren = stadt.Karren[0];
            var ab = sim.Zeit.VergangeneMinuten;
            var s = w.Marktbuchungen.Suchen(karren, Fahrziel.Betrieb(stadt), Fahrziel.Betrieb(land), ab);
            Pruefe.Gleich(Suchausgang.Gefunden, s.Ausgang);
            var b = s.Buchung!;
            w.Marktbuchungen.Eintragen(karren, b);
            var weg = w.WegDerBuchung(b, false)!;
            var roh = w.Fahrminuten(weg.Stuecke, karren.Daten.MeterJeMinute);
            Pruefe.Wahr(roh > 156 && b.Ankunft - b.Abfahrt == 155, $"gekappt: {roh:0.0} auf {b.Ankunft - b.Abfahrt} Minuten");
            // Am Ende der engen Straße fragt die Regel das Fenster, dort muss die Bahn zur selben Minute sein: Meter und Minuten zählen ab der Abfahrt
            var stueck = weg.Teile[^1].BisStueck;
            var ort = weg.Punkte[stueck];
            var soll = b.Abfahrt + w.Fahrminuten(weg.Stuecke.Take(stueck).ToList(), karren.Daten.MeterJeMinute);
            var bahn = w.Karrenbahn(karren)!;
            // die Straße läuft hier gerade nach Süden, er fährt rechts der Mitte
            var minuten = bahn.Zip(bahn.Skip(1)).Where(x => Math.Abs(x.First.X - ort.X) < 2 && x.First.Z < ort.Z && x.Second.Z >= ort.Z)
                .Select(x => x.First.Minute + (x.Second.Minute - x.First.Minute) * (ort.Z - x.First.Z) / (x.Second.Z - x.First.Z)).ToList();
            Pruefe.Gleich(1, minuten.Count, $"die Bahn führt über {ort.X:0.0}/{ort.Z:0.0}");
            Pruefe.Wahr(Math.Abs(soll - minuten[0]) < 0.05, $"nach {soll - ab:0.00} Minuten, in der Bahn nach {minuten[0] - ab:0.00}");
            Pruefe.Wahr(bahn.Zip(bahn.Skip(1)).All(x => x.Second.Minute >= x.First.Minute - 1e-9), "die Zeit läuft vorwärts");
        }),

        ("Marktbuchung: Karte ohne Ringfahrbahn – die Suche braucht keine Buchung, freie Halte gibt es keine", () =>
        {
            var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos }, new Spielzeit(400), Wirtschaftsdaten.AusJson(Json.Value));
            var w = sim.Wirtschaft!;
            w.KarteSetzen(Testdaten.Partiekarte("greybox"));
            var karren = w.BetriebEroeffnen("Werkstatt", Betriebsart.Giesserei, w.KontoEroeffnen("Haus Probe", startvermoegen: 1000), "Handkarren").Karren[0];
            Pruefe.Wahr(w.Marktring is null, "ohne Ring");
            Pruefe.Gleich(Suchausgang.BrauchtKeine, w.Marktbuchungen.Suchen(karren, Fahrziel.Betrieb(karren.Heimat), Fahrziel.Markt("Markt"), 0).Ausgang);
            Pruefe.Gleich(0, w.Marktbuchungen.FreieHalte(karren));
        }),

        ("Marktbuchung: Eine Vorschau ändert nichts – keine neue Karrennummer, und verwaiste Buchungen räumt erst die nächste Minute weg", () =>
        {
            var (sim, w, k) = Stadt(10);
            var (b, alt) = (Haus(w, k, Schaenke), Haus(w, Neu(w), Westen));
            var karren = b.Karren[0];
            Besetzen(w, alt.Karren[0], 4);
            alt.Konto.IstBankrott = true;
            karren.Karrennummer = 0; // sonst bekommt er sie beim Kauf
            var s = w.Marktbuchungen.Suchen(karren, Fahrziel.Betrieb(b), Fahrziel.Markt(Heumarkt), sim.Zeit.VergangeneMinuten);
            Pruefe.Gleich(4, s.Buchung!.Halt!.Value, "der verwaiste Halt zählt schon als frei");
            Pruefe.Gleich((0, 1), (karren.Karrennummer, w.Marktbuchungen.Alle.Count), "nach der Suche");
            w.Marktbuchungen.FreieHalte(karren);
            Pruefe.Gleich((0, 1), (karren.Karrennummer, w.Marktbuchungen.Alle.Count), "nach dem Zählen");
            Ok(Los(w, b));
            Pruefe.Wahr(karren.Karrennummer > 0 && w.BuchungVon(karren)!.Karrennummer == karren.Karrennummer, "die Nummer kommt mit der Buchung");
        }),

        ("Marktbuchung: ohne Standzeit fährt der Karren genau zur gebuchten Minute wieder ab und ist zur gebuchten Minute daheim", () =>
        {
            var knoten = System.Text.Json.Nodes.JsonNode.Parse(OhneHafen.Value)!.AsObject();
            foreach (var teil in knoten.Where(x => x.Value is System.Text.Json.Nodes.JsonObject o && o.ContainsKey("verweilenMinuten"))) teil.Value!["verweilenMinuten"] = 0;
            var (sim, w, k) = HafenAufschlagTests.Koeln(knoten.ToJsonString(), HafenAufschlagTests.Minute(1, 10));
            var b = Haus(w, k, Schaenke);
            w.KarrenAutomatisch = true;
            Ok(w.Ausfuehren(k, new Handelsauftrag(b.Name, 0, new Dictionary<string, int>(), new Dictionary<string, int> { ["Eisen"] = 5 })));
            var karren = b.Karren[0];
            var (ab, daheim) = (w.BuchungVon(karren)!.HaltBis!.Value, w.BuchungVon(karren)!.Daheim!.Value);
            Pruefe.Gleich(w.BuchungVon(karren)!.Ankunft, ab, "keine Standzeit");
            Durch(sim, ab);
            Pruefe.Gleich((KarrenZustand.ZumBetrieb, daheim), (karren.Zustand, karren.Ankunft));
        }),

        ("Marktbuchung: Ein vorgemerkter Auftrag nennt den Tag, wenn der Karren erst am nächsten zurück ist", () =>
        {
            var (sim, w, k) = Stadt(10);
            var b = Haus(w, k, Schaenke);
            var karren = b.Karren[0];
            w.KarrenAutomatisch = true;
            var morgen = Um(sim, 5, 10, tage: 1);
            w.Marktbuchungen.Eintragen(karren, new Marktbuchung
            {
                Klasse = Karrenklasse.Handkarren, Art = Buchungsart.Halt, Halt = 4, Start = Fahrziel.Betrieb(b), Ziel = Fahrziel.Betrieb(b),
                Abfahrt = morgen - 90, Ankunft = morgen - 60, HaltBis = morgen - 40, Daheim = morgen, Automatisch = true,
            });
            Ok(w.Ausfuehren(k, new Handelsauftrag(b.Name, 0, new Dictionary<string, int>(), new Dictionary<string, int> { ["Eisen"] = 5 })), "(etwa morgen 05:10)");
        }),

        ("Marktbuchung: Der Überfall trifft auf dem gebuchten Weg, auch von einem anderen Halt aus", () =>
        {
            var (_, w, k) = Stadt(10);
            var land = Haus(w, k, Sueden, art: Betriebsart.Mine);
            var karren = land.Karren[0];
            var anteile = new List<double>();
            foreach (var (_, _, heim) in w.HalteFuer(karren, Fahrziel.Betrieb(land)))
            {
                var soll = Ueberfallstelle.Anteil(heim.Punkte, w.Karte!.Mauern);
                anteile.Add(soll);
                Pruefe.Ungefaehr(soll, w.UeberfallAnteil(karren, null, land, heim), 1e-12);
            }
            Pruefe.Wahr(anteile.Max() - anteile.Min() > 0.01, $"von jedem Halt ein anderer Anteil: {string.Join(" ", anteile.Select(a => $"{a:0.000}"))}");
        }),
    };

    /// <summary>Köln mit allen Daten (Wegebau, Jahreszeiten), nur ohne Karrenfahrten zum Hafen.</summary>
    internal static (Simulation Sim, Stadtwirtschaft W, Konto K) MitWegebau(Stadtkarte? karte = null)
    {
        var knoten = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(Datenpfad.Wirtschaft()))!.AsObject();
        knoten["schiffshandel"]!["karrenZumHafen"] = false;
        var (sim, w, k) = HafenAufschlagTests.Koeln(knoten.ToJsonString(), HafenAufschlagTests.Minute(1, 10), karte);
        w.KarrenAutomatisch = false;
        return (sim, w, k);
    }

    static Konto Neu(Stadtwirtschaft w) => w.KontoEroeffnen("Haus Zwei", startvermoegen: 100_000);
}
