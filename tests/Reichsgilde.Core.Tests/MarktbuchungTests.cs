using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

/// <summary>
/// Buchungen am Heumarkt in Köln (Datenversion 117) in der laufenden Wirtschaft: automatische Fahrt, Handelsauftrag, selbst gefahrene Karren, volle Halte,
/// Ausweichen, Stadttor, Wechsel, Verkauf, Spielstand. Minuten zählen ab 4:00 Uhr. Die Regeln selbst prüft <see cref="MarktfensterTests"/>.
/// </summary>
static class MarktbuchungTests
{
    internal static readonly Lazy<string> Json = new(() => Datenpfad.OhneJahreszeiten());

    /// <summary>Ohne Karrenfahrten zum Hafen: Der wäre vom Heumarkt aus der nächste andere Handelsort.</summary>
    internal static readonly Lazy<string> OhneHafen = new(() =>
    {
        var knoten = System.Text.Json.Nodes.JsonNode.Parse(Json.Value)!.AsObject();
        knoten["schiffshandel"]!["karrenZumHafen"] = false;
        return knoten.ToJsonString();
    });

    // Höfe: an der Rheingasse direkt vor dem Platz, draußen im Norden, Westen und Süden, an der Mauer im Umland
    internal static readonly (Kartenort, Kartenort) Schaenke = (new(35.5, 73.7), new(35.5, 68)), Norden = Ort(35.5, -4), Westen = Ort(-35.5, 98.8), Sueden = Ort(35.5, 158), Nah = Ort(35.5, 30);
    internal static (Kartenort, Kartenort) Ort(double x, double z) => (new(x, z), new(x, z));

    internal const string Heumarkt = "MarktSued", AlterMarkt = "MarktNord";

    /// <summary>Köln am zweiten Tag zu dieser Uhrzeit, ein Haus mit Geld, noch ohne Betrieb; die Karren fahren selbst.</summary>
    internal static (Simulation Sim, Stadtwirtschaft W, Konto K) Stadt(int stunde, int minute = 0, bool hafen = true, Stadtkarte? karte = null)
    {
        var (sim, w, k) = HafenAufschlagTests.Koeln(hafen ? Json.Value : OhneHafen.Value, HafenAufschlagTests.Minute(1, stunde) + minute, karte);
        w.KarrenAutomatisch = false;
        return (sim, w, k);
    }

    /// <summary>
    /// Dasselbe auf der Prüfkarte mit drei Zufahrten, einer engen Straße und Höfen daran (<see cref="Ringpruefkarte"/>): Die Uhrzeiten dieser Tests sind für sie von Hand gerechnet,
    /// und die Regeln für enge Straßen gibt es in Köln seit dem 27.12.2026 nicht mehr zu prüfen. Die Fahrten in Köln prüft <see cref="HeumarktLageTests"/>.
    /// </summary>
    internal static (Simulation Sim, Stadtwirtschaft W, Konto K) Ringstadt(int stunde, int minute = 0, bool hafen = true) => Stadt(stunde, minute, hafen, Ringpruefkarte.Neu());

    internal static int _nummer;

    internal static Betrieb Haus(Stadtwirtschaft w, Konto k, (Kartenort, Kartenort) start, string karren = "Handkarren", Betriebsart art = Betriebsart.Giesserei)
    {
        var b = w.BetriebEroeffnen($"Betrieb {++_nummer}", art, k, karren);
        w.WegeFuerTestSetzen(b, start);
        return b;
    }

    internal static Konto Rivale(Stadtwirtschaft w)
    {
        var k = w.KontoEroeffnen("Haus Rivale", startvermoegen: 100_000);
        w.KiAnmelden(k);
        return k;
    }

    /// <summary>Bis diese Minute beginnt (noch nicht gerechnet: Befehle zu ihr).</summary>
    internal static void Ticken(Simulation sim, long bis)
    {
        while (sim.Zeit.VergangeneMinuten < bis) sim.Tick();
    }

    /// <summary>Bis diese Minute gerechnet ist.</summary>
    internal static void Durch(Simulation sim, long minute) => Ticken(sim, minute + 1);

    internal static long Um(Simulation sim, int stunde, int minute = 0, int tage = 0) => (sim.Zeit.VergangeneMinuten / 1140 + tage) * 1140 + stunde * 60 + minute - 240;

    internal static string Uhr(long? minute) => minute is { } m ? new Spielzeit(m).UhrzeitText : "–";

    internal static Befehlsergebnis Los(Stadtwirtschaft w, Betrieb b, string? ziel = null, bool hafen = false, params int[] karren)
    {
        var e = w.Ausfuehren(b.Konto, new KarrenLosschicken(b.Name, karren.Length == 0 ? new[] { 0 } : karren, ziel, Hafen: hafen));
        return e;
    }

    internal static void Ok(Befehlsergebnis e, string teil = "")
    {
        Pruefe.Wahr(e.Erfolg, e.Meldung);
        Pruefe.Wahr(e.Meldung.Contains(teil, StringComparison.Ordinal), $"„{teil}“ erwartet: {e.Meldung}");
    }

    internal static void Nein(Befehlsergebnis e, string teil)
    {
        Pruefe.Wahr(!e.Erfolg, $"abgelehnt erwartet: {e.Meldung}");
        Pruefe.Wahr(e.Meldung.Contains(teil, StringComparison.Ordinal), $"„{teil}“ erwartet: {e.Meldung}");
    }

    /// <summary>Stellt einen Karren dieses Hauses ohne Ende an den Stellplatz bzw. Halt, seit einer Zeit, die niemanden mehr stört.</summary>
    internal static Marktbuchung Besetzen(Stadtwirtschaft w, Karren karren, int halt)
    {
        w.KarrennummerGeben(karren);
        var an = w.Uhr.VergangeneMinuten - 400;
        var b = new Marktbuchung
        {
            Karrennummer = karren.Karrennummer, Klasse = Karrenmasse.Klasse(karren.Typ), Art = Buchungsart.Halt, Halt = halt, Start = Fahrziel.Betrieb(karren.Heimat),
            Ziel = Fahrziel.Markt(Heumarkt), Abfahrt = an - 100, Ankunft = an, Losgefahren = false,
        };
        w.Marktbuchungen.Eintragen(karren, b);
        return b;
    }

    internal static string Zeiten(Marktbuchung b) => $"an {Uhr(b.Ankunft)}, ab {Uhr(b.HaltBis)}, daheim {Uhr(b.Daheim)}";

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Marktbuchung: automatische Fahrt – Schänke am Hof an der Rheingasse, Anfrage 10:00: hin 32, zurück 30 Minuten; Texte und Zustände bis daheim", () =>
        {
            var (sim, w, k) = Ringstadt(10);
            w.KarrenAutomatisch = true;
            var b = Haus(w, k, Schaenke);
            var karren = b.Karren[0];
            sim.Tick();
            var buchung = w.BuchungVon(karren)!;
            Pruefe.Gleich("an 10:32, ab 10:52, daheim 11:22", Zeiten(buchung));
            Pruefe.Gleich((1, 1, Buchungsart.Halt, 4, 0, 0), (buchung.Nummer, buchung.Karrennummer, buchung.Art, buchung.Halt!.Value, buchung.Von!.Value, buchung.Nach!.Value));
            Pruefe.Gleich((KarrenZustand.ZumMarkt, true, Heumarkt), (karren.Zustand, buchung.Losgefahren, karren.MarktKennung));
            Durch(sim, Um(sim, 10, 32));
            Pruefe.Gleich("lädt am Markt (noch 19 Min.)", karren.ZustandText(sim.Zeit));
            Pruefe.Wahr(karren.Verweilt(sim.Zeit), "steht am Markt");
            Durch(sim, Um(sim, 10, 52));
            Pruefe.Gleich((KarrenZustand.ZumBetrieb, buchung.Daheim!.Value), (karren.Zustand, karren.Ankunft));
            Durch(sim, Um(sim, 11, 22));
            Pruefe.Wahr(!ReferenceEquals(w.BuchungVon(karren), buchung), "die Buchung ist erledigt");
        }),

        ("Marktbuchung: Handelsauftrag – gebuchte Ankunft in der Antwort, ZurueckEtwa, nach der Marktzeit abgelehnt, beim Warten vorgemerkt", () =>
        {
            var (sim, w, k) = Ringstadt(10);
            var b = Haus(w, k, Schaenke);
            w.KarrenAutomatisch = true;
            var leer = new Dictionary<string, int>();
            var kauf = new Dictionary<string, int> { ["Eisen"] = 5 };
            Ok(w.Ausfuehren(k, new Handelsauftrag(b.Name, 0, leer, kauf)), "an 10:32");
            Pruefe.Gleich("11:22", Uhr(b.Karren[0].ZurueckEtwa(w)));
            (sim, w, k) = Ringstadt(19, 40);
            b = Haus(w, k, Schaenke);
            w.KarrenAutomatisch = true;
            Nein(w.Ausfuehren(k, new Handelsauftrag(b.Name, 0, leer, kauf)), "um 20:12");
        }),

        ("Marktbuchung: selbst gefahren – Halt ohne Ende, handeln, Heimbefehl um 11:32, daheim 12:02", () =>
        {
            var (sim, w, k) = Ringstadt(10);
            var b = Haus(w, k, Schaenke);
            var karren = b.Karren[0];
            Ok(Los(w, b), "Handkarren 1 fährt zum Markt (an 10:32)");
            Pruefe.Gleich("an 10:32, ab –, daheim –", Zeiten(w.BuchungVon(karren)!));
            Pruefe.Wahr(w.KarrenBefehlVerboten(k, b, 0) is not null, "unterwegs kein Befehl");
            Ticken(sim, Um(sim, 11, 32));
            Pruefe.Gleich((KarrenZustand.AmMarkt, "steht am Markt"), (karren.Zustand, karren.ZustandText(sim.Zeit)));
            Ok(w.Ausfuehren(k, new KarrenHandeln(b.Name, 0, new Dictionary<string, int>(), new Dictionary<string, int> { ["Eisen"] = 1 })));
            var e = w.Ausfuehren(k, new KarrenZurueck(b.Name, new[] { 0 }));
            Ok(e, "(an 12:02)");
            Pruefe.Gleich("an 10:32, ab 11:32, daheim 12:02", Zeiten(w.BuchungVon(karren)!));
            Durch(sim, Um(sim, 12, 2));
            Pruefe.Gleich((KarrenZustand.AmBetrieb, 1), (karren.Zustand, karren.Ladung.Count));
            Pruefe.Wahr(w.BuchungVon(karren) is null, "daheim ohne Buchung");
        }),

        ("Marktbuchung: über Nacht vergessen – der Karren behält seinen Halt, Heimbefehl am nächsten Tag um 9:00; der nächste von außen frühestens 10:18 (78 Minuten nach der Abfahrt)", () =>
        {
            var (sim, w, k) = Ringstadt(10);
            var (b, n) = (Haus(w, k, Schaenke), Haus(w, k, Norden));
            Ok(Los(w, b));
            foreach (var bis in new[] { Um(sim, 23), Um(sim, 4, 1, tage: 1), Um(sim, 9, 0, tage: 1) })
            {
                Ticken(sim, bis);
                Pruefe.Gleich(KarrenZustand.AmMarkt, b.Karren[0].Zustand);
                Pruefe.Wahr(w.HalteFuer(n.Karren[0], Fahrziel.Betrieb(n)).Count() == 3 && w.Marktbuchungen.FreieHalte(n.Karren[0]) == 2, "sein Stellplatz bleibt vergeben");
            }
            Ok(w.Ausfuehren(k, new KarrenZurueck(b.Name, new[] { 0 })), "(an 09:30)");
            // nur die Rheingasse Nord: die anderen beiden Stellplätze sind vergeben
            Besetzen(w, Haus(w, k, Westen).Karren[0], 6);
            Besetzen(w, Haus(w, k, Sueden).Karren[0], 5);
            var s = w.Marktbuchungen.Suchen(n.Karren[0], Fahrziel.Betrieb(n), Fahrziel.Markt(Heumarkt), Um(sim, 8), 20);
            Pruefe.Gleich((4, "10:18"), (s.Buchung!.Halt!.Value, Uhr(s.Buchung.Ankunft)));
        }),

        ("Marktbuchung: alle Stellplätze ohne Ende belegt – der Spieler wird abgelehnt, der Rivale weicht zum Alten Markt aus, nach dem Heimbefehl geht es wieder", () =>
        {
            var (sim, w, k) = Ringstadt(10, hafen: false);
            var b = Haus(w, k, Schaenke);
            Ok(w.Ausfuehren(k, new KarrenKaufen(b.Name, "Handkarren")));
            Ok(w.Ausfuehren(k, new KarrenKaufen(b.Name, "Pferdekarren")));
            var steht = Haus(w, k, Norden);
            Besetzen(w, steht.Karren[0], 4);
            Besetzen(w, Haus(w, k, Sueden).Karren[0], 5);
            Nein(Los(w, b, null, false, 0, 1), "Für Handkarren 2 ist am Heumarkt kein Halt frei. Erst muss dort ein Karren weggeschickt werden.");
            Besetzen(w, Haus(w, k, Westen).Karren[0], 6);
            Pruefe.Gleich((0, 4), (w.Marktbuchungen.FreieHalte(b.Karren[0]), w.Marktbuchungen.FreieHalte(b.Karren[2])));
            Nein(Los(w, b, null, false, 1), "Für Handkarren 2 ist am Heumarkt kein Halt frei.");
            Pruefe.Wahr(w.KarrenLosschickenVerboten(k, b, new[] { 1 }, null) is not null && w.KarrenLosschickenVerboten(k, b, new[] { 2 }, null) is null, "Prüfung wie Ausführung");
            Pruefe.Wahr(w.BuchungVon(b.Karren[1]) is null, "abgelehnt heißt: nichts gebucht");

            // der Rivale
            var r = Haus(w, Rivale(w), Schaenke);
            var ab = Um(sim, 10);
            sim.Tick();
            var karren = r.Karren[0];
            var hin = w.AndererMarktVon(r, "Handkarren")!;
            var (mh, mz) = (w.Reisezeit(hin.Hin, karren), w.Reisezeit(hin.Zurueck, karren));
            Pruefe.Gleich((KarrenZustand.ZumMarkt, AlterMarkt), (karren.Zustand, karren.MarktKennung));
            Pruefe.Gleich(ab + mh, karren.Ankunft);
            Pruefe.Gleich(Buchungsart.DurchfahrtHin, w.BuchungVon(karren)!.Art); // aus der engen Straße heraus
            Durch(sim, ab + mh + 18);
            Pruefe.Gleich((true, AlterMarkt, true), (karren.Verweilt(sim.Zeit), karren.MarktKennung, w.BuchungVon(karren) is null));
            Durch(sim, ab + mh + 20);
            Pruefe.Gleich((KarrenZustand.ZumBetrieb, ab + mh + 20 + mz), (karren.Zustand, karren.Ankunft));

            w.Marktbuchungen.Streichen(steht.Karren[0]);
            Ok(Los(w, b, null, false, 1, 2), "Handkarren 2 fährt zum Markt");
        }),

        ("Marktbuchung: die Suche – ein Pferdekarren fährt hinaus, der Handkarren kommt danach an; vor und nach einem Halt ohne Ende", () =>
        {
            var (sim, w, k) = Ringstadt(12);
            var n = Haus(w, k, Norden);
            Besetzen(w, Haus(w, k, Sueden).Karren[0], 5);
            Besetzen(w, Haus(w, k, Westen).Karren[0], 6);
            var platz = Fahrziel.Markt(Heumarkt);
            var hinweg = w.Reisezeit(w.HalteFuer(n.Karren[0], Fahrziel.Betrieb(n)).First(h => h.Halt == 4).Hin, n.Karren[0]);
            Marktsuche Suche(long an, int? stand) => w.Marktbuchungen.Suchen(n.Karren[0], Fahrziel.Betrieb(n), platz, an - hinweg, stand);
            var t = sim.Zeit.VergangeneMinuten / 1140 * 1140;
            string Tag(Marktsuche s) => s.Buchung is { } b ? $"{b.Ankunft - t} {b.HaltBis - t}" : s.Ausgang.ToString();

            // Halt 900 bis 920 gebucht
            var anderer = Haus(w, k, Norden);
            var fest = w.Marktbuchungen.Suchen(anderer.Karren[0], Fahrziel.Betrieb(anderer), platz, t + 900 - hinweg, 20).Buchung!;
            Pruefe.Gleich((t + 900, t + 920), (fest.Ankunft, fest.HaltBis!.Value));
            w.Marktbuchungen.Eintragen(anderer.Karren[0], fest);
            Pruefe.Gleich("1021 ", Tag(Suche(t + 600, null)), "ohne Ende erst nach der letzten Buchung");
            Pruefe.Gleich("600 620", Tag(Suche(t + 600, 20)), "automatisch davor");

            // ab 600 ohne Ende vergeben
            w.Marktbuchungen.Streichen(anderer.Karren[0]);
            var ohne = w.Marktbuchungen.Suchen(anderer.Karren[0], Fahrziel.Betrieb(anderer), platz, t + 600 - hinweg).Buchung!;
            Pruefe.Gleich((t + 600, true), (ohne.Ankunft, ohne.OhneEnde));
            w.Marktbuchungen.Eintragen(anderer.Karren[0], ohne);
            Pruefe.Gleich("479 499", Tag(Suche(t + 479, 20)));
            Pruefe.Gleich(nameof(Suchausgang.KeinHalt), Tag(Suche(t + 480, 20)));
            Pruefe.Gleich(nameof(Suchausgang.KeinHalt), Tag(Suche(t + 300, null)), "ein zweiter Halt ohne Ende");

            // Pferdekarren fährt hinaus nach Norden, Kante 640: ein Halt mit dieser Ausfahrt
            w.Marktbuchungen.Streichen(anderer.Karren[0]);
            var p = Haus(w, k, Ort(35.5, -8), "Pferdekarren").Karren[0]; // ein anderer Hof: Diese Buchung von Hand hat nur Fenster, keine Fahrzeiten für den Abstand am selben Hof
            var ring = w.Marktring!;
            var kante = ring.Bewegung(Karrenklasse.Pferdekarren, -1, 2, 0);
            var q = 1 / p.Daten.MeterJeMinute;
            var hinaus = new Strassenteil(0, false, 38.5, 0, true, 0, 0, 45.3, 10.6, 0, false) { AmRing = true };
            hinaus = hinaus with
            {
                Meter = Math.Abs(ring.MeterInTiefe(kante.Ganz, 0, 38.5, false) - kante.KanteHinaus),
                ImRangierbereich = Math.Abs(ring.MeterInTiefe(kante.Ganz, 0, 10.5, false) - kante.KanteHinaus),
            };
            w.KarrennummerGeben(p);
            w.Marktbuchungen.Eintragen(p, new Marktbuchung
            {
                Karrennummer = p.Karrennummer, Klasse = Karrenklasse.Pferdekarren, Art = Buchungsart.DurchfahrtZurueck, Start = Fahrziel.Hafen, Ziel = Fahrziel.Betrieb(p.Heimat),
                Ankunft = t + 900, Fenster = new[] { Marktbuchungen.Fenster(hinaus, q, t + 640, Karrenmasse.Von(Karrenklasse.Pferdekarren), 10.5) },
            });
            Pruefe.Gleich("636 664", Tag(Suche(t + 600, 20)));
        }),

        ("Marktbuchung: neuer Befehl beim Warten ersetzt die Buchung, bei gebuchter Abfahrt vom Halt nur bis zu ihr", () =>
        {
            var (sim, w, k) = Ringstadt(14);
            var (n, m) = (Haus(w, k, Nah), Haus(w, k, Nah));
            Besetzen(w, Haus(w, k, Sueden).Karren[0], 5);
            Besetzen(w, Haus(w, k, Westen).Karren[0], 6);
            var platz = Fahrziel.Markt(Heumarkt);
            // ein Karren steht am Stellplatz und fährt erst später: der zweite wartet am Betrieb
            Ok(Los(w, n));
            Durch(sim, w.BuchungVon(n.Karren[0])!.Ankunft + 1);
            var frueh = sim.Zeit.VergangeneMinuten;
            Ok(w.Ausfuehren(k, new KarrenZurueck(n.Name, new[] { 0 })), "fährt zurück");
            // der Alte Markt liegt für diesen Hof näher; der neue Platz wird darum direkt gesucht und gebucht
            var s = w.Marktbuchungen.Suchen(m.Karren[0], Fahrziel.Betrieb(m), platz, frueh).Buchung!;
            Pruefe.Wahr(s.Abfahrt > frueh, "muss warten");
            w.Marktbuchungen.Eintragen(m.Karren[0], s);
            Pruefe.Gleich($"wartet, fährt um {Uhr(s.Abfahrt)} zum Markt", m.Karren[0].ZustandText(sim.Zeit));
            sim.Tick();
            Pruefe.Gleich(KarrenZustand.AmBetrieb, m.Karren[0].Zustand);
            m.Einlagern("Silberring", 5);
            Ok(w.Ausfuehren(k, new KarrenBeladen(m.Name, 0, new Dictionary<string, int> { ["Silberring"] = 5 })));
            Ok(Los(w, m, null, hafen: true), "zum Hafen");
            Pruefe.Wahr(!w.Marktbuchungen.Alle.Contains(s), "die alte Buchung ist weg");
            Pruefe.Gleich((KarrenZustand.ZumMarkt, true), (m.Karren[0].Zustand, m.Karren[0].ZielHafen));
        }),

        ("Marktbuchung: am Halt mit gebuchter Abfahrt – ein neuer Befehl geht nur, wenn der Weg bis dahin frei ist", () =>
        {
            var (sim, w, k) = Ringstadt(12);
            var b = Haus(w, k, Schaenke);
            var karren = b.Karren[0];
            Ok(Los(w, b));
            Ticken(sim, w.BuchungVon(karren)!.Ankunft + 5);
            var jetzt = sim.Zeit.VergangeneMinuten;
            // ein Pferdekarren kommt von Norden: Die Ausfahrt des Handkarrens muss warten
            var p = Haus(w, k, Norden, "Pferdekarren").Karren[0];
            w.KarrennummerGeben(p);
            var q = 1 / p.Daten.MeterJeMinute;
            var teil = new Strassenteil(0, true, 38.5, 0, true, 0, 0, 38.5, 10.5, 0, false) { AmRing = true };
            w.Marktbuchungen.Eintragen(p, new Marktbuchung
            {
                Karrennummer = p.Karrennummer, Klasse = Karrenklasse.Pferdekarren, Art = Buchungsart.DurchfahrtHin, Start = Fahrziel.Betrieb(p.Heimat), Ziel = Fahrziel.Hafen, Ankunft = jetzt + 200,
                Abfahrt = jetzt + 1, Fenster = new[] { Marktbuchungen.Fenster(teil, q, jetzt + 10, Karrenmasse.Von(Karrenklasse.Pferdekarren), 10.5) },
            });
            // Heck über die Kante 8,2 Minuten nach ihr, dazu 1,80 m: belegt bis 20,8 – frei ab 21
            var e = w.Ausfuehren(k, new KarrenZurueck(b.Name, new[] { 0 }));
            Ok(e, "Handkarren 1 wartet und fährt um");
            var buchung = w.BuchungVon(karren)!;
            Pruefe.Gleich(jetzt + 21, buchung.HaltBis!.Value);
            Pruefe.Gleich($"steht am Markt, fährt um {Uhr(jetzt + 21)} heim", karren.ZustandText(sim.Zeit));
            Ok(w.Ausfuehren(k, new KarrenHandeln(b.Name, 0, new Dictionary<string, int>(), new Dictionary<string, int> { ["Eisen"] = 1 })));

            // der gleiche Weg ist jetzt länger belegt: abgelehnt, die alte Abfahrt bleibt
            var p2 = Haus(w, k, Norden, "Pferdekarren").Karren[0];
            w.KarrennummerGeben(p2);
            w.Marktbuchungen.Eintragen(p2, new Marktbuchung
            {
                Karrennummer = p2.Karrennummer, Klasse = Karrenklasse.Pferdekarren, Art = Buchungsart.DurchfahrtHin, Start = Fahrziel.Betrieb(p2.Heimat), Ziel = Fahrziel.Hafen, Ankunft = jetzt + 200,
                Abfahrt = jetzt + 1, Fenster = new[] { Marktbuchungen.Fenster(teil, q, jetzt + 40, Karrenmasse.Von(Karrenklasse.Pferdekarren), 10.5) },
            });
            Nein(Los(w, b, null, hafen: true), $"Handkarren 1: Der Weg ist bis {Uhr(jetzt + 21)} nicht frei, dann fährt er heim.");
            Pruefe.Wahr(ReferenceEquals(buchung, w.BuchungVon(karren)), "die Heimfahrt bleibt");
            Durch(sim, jetzt + 21);
            Pruefe.Gleich((KarrenZustand.ZumBetrieb, buchung.Daheim!.Value), (karren.Zustand, karren.Ankunft));
        }),

        ("Marktbuchung: Wechsel zwischen selbst und automatisch – wer steht, fragt sofort; wer noch kommt, nach 20 Minuten; eine gebuchte Abfahrt gilt", () =>
        {
            (Simulation, Stadtwirtschaft, Betrieb, Karren, long) Unterwegs(bool automatisch)
            {
                var (sim, w, k) = Ringstadt(10);
                w.KarrenAutomatisch = automatisch;
                var b = Haus(w, k, Schaenke);
                if (automatisch) sim.Tick();
                else Ok(Los(w, b));
                return (sim, w, b, b.Karren[0], w.BuchungVon(b.Karren[0])!.Ankunft);
            }
            var (s1, w1, _, k1, a1) = Unterwegs(false);
            Ticken(s1, a1 + 30);
            w1.KarrenAutomatisch = true;
            s1.Tick();
            Pruefe.Gleich((KarrenZustand.ZumBetrieb, a1 + 30), (k1.Zustand, w1.BuchungVon(k1)!.HaltBis!.Value), "steht schon");
            var (s2, w2, _, k2, a2) = Unterwegs(false);
            Ticken(s2, a2 - 10);
            w2.KarrenAutomatisch = true;
            Durch(s2, a2 + 20);
            Pruefe.Gleich((KarrenZustand.ZumBetrieb, a2 + 20), (k2.Zustand, w2.BuchungVon(k2)!.HaltBis!.Value), "kommt noch");
            var (s3, w3, _, k3, a3) = Unterwegs(true);
            Ticken(s3, a3 + 10);
            w3.KarrenAutomatisch = false;
            Durch(s3, a3 + 20);
            Pruefe.Gleich((KarrenZustand.ZumBetrieb, a3 + 20), (k3.Zustand, w3.BuchungVon(k3)!.HaltBis!.Value), "die gebuchte Abfahrt gilt");
        }),

        ("Marktbuchung: Stadttor – ein Umlandkarren kommt und geht nur von 4 bis vor 20 Uhr, sonst wartet er am Hof, vor dem Tor oder am Halt", () =>
        {
            // Fahrzeit rund 130 Minuten; dass der Betrieb ins Umland gehört, entscheidet seine Art
            (Simulation Sim, Stadtwirtschaft W, Betrieb B, Karren Karren, int Hin, int Heim) Umland(int stunde, int minute, bool nachts = false)
            {
                var (sim, w, k) = Ringstadt(stunde, minute);
                var b = Haus(w, k, Ort(-32.5, 94.8), art: Betriebsart.Mine);
                b.Karren[0].NachtsFahren = nachts;
                var weg = w.HalteFuer(b.Karren[0], Fahrziel.Betrieb(b)).OrderBy(h => w.Reisezeit(h.Heim, b.Karren[0])).First(); // der Halt, den die Suche nimmt
                return (sim, w, b, b.Karren[0], w.Reisezeit(weg.Hin, b.Karren[0]), w.Reisezeit(weg.Heim, b.Karren[0]));
            }
            var platz = Fahrziel.Markt(Heumarkt);
            var (sim, w, b, karren, hin, heim) = Umland(19, 30);
            var jetzt = sim.Zeit.VergangeneMinuten;
            var morgen = Um(sim, 4, 0, tage: 1);
            Pruefe.Wahr(hin is > 30 and < 210, $"Fahrzeit {hin}");
            // käme nach 20 Uhr an: sofort los und vor dem Tor warten – die Ankunft ist 4:00
            var spaet = w.Marktbuchungen.Suchen(karren, Fahrziel.Betrieb(b), platz, jetzt).Buchung!;
            Pruefe.Gleich(morgen, spaet.Ankunft);
            Pruefe.Gleich((jetzt, (long)hin), (spaet.Abfahrt, spaet.Ankunft - spaet.Abfahrt - (spaet.TorBis!.Value - spaet.TorVon!.Value)), "sofort los, Wartezeit vor dem Tor");
            Ok(Los(w, b), "(an morgen 04:00)");
            Durch(sim, spaet.TorVon.Value);
            Pruefe.Gleich("wartet vor dem geschlossenen Stadttor bis zum Morgen", karren.ZustandText(sim.Zeit));
            Pruefe.Wahr(!karren.Faehrt(sim.Zeit), "steht vor dem Tor");
            Durch(sim, spaet.TorBis.Value);
            Pruefe.Wahr(karren.Faehrt(sim.Zeit), "fährt weiter");
            // länger unterwegs: Die Abfahrt am Hof liegt vor 20 Uhr, er wartet am Betrieb
            var weit = Haus(w, b.Konto, Ort(-153.5, -81.3), art: Betriebsart.Mine);
            var lang = w.HalteFuer(weit.Karren[0], Fahrziel.Betrieb(weit)).Min(h => w.Reisezeit(h.Hin, weit.Karren[0]));
            Pruefe.Wahr(lang is > 180 and < 900, $"Fahrzeit {lang}");
            var frage = Um(sim, 20) - lang + 5;
            var s2 = w.Marktbuchungen.Suchen(weit.Karren[0], Fahrziel.Betrieb(weit), platz, frage).Buchung!;
            Pruefe.Wahr(s2.TorVon is null && s2.Abfahrt > frage && new Spielzeit(s2.Abfahrt).UhrzeitInMinuten < 20 * 60 && s2.Ankunft >= morgen, $"ab {Uhr(s2.Abfahrt)}, an {Uhr(s2.Ankunft)}");
            // vor dem Tor heißt: draußen, 10 m vor der Mauer
            var draussen = Haus(w, b.Konto, Ort(-153.5, -81.3), art: Betriebsart.Mine);
            var weg = w.HalteFuer(draussen.Karren[0], Fahrziel.Betrieb(draussen)).First().Hin;
            var (stueck, anteil) = w.Torpunkt(weg);
            var tor = new Kartenort(weg.Punkte[stueck].X + (weg.Punkte[stueck + 1].X - weg.Punkte[stueck].X) * anteil, weg.Punkte[stueck].Z + (weg.Punkte[stueck + 1].Z - weg.Punkte[stueck].Z) * anteil);
            Pruefe.Wahr(!w.Karte!.Mauern.Any(m => m.Linie.Count >= 3 && Kartengeometrie.ImVieleck(tor, m.Linie.Select(Kartenort.Aus).ToList())) && weg.Punkte[0].Abstand(tor) > 20, $"wartet bei {tor.X:0.0}/{tor.Z:0.0}");
            Durch(sim, morgen);
            Pruefe.Gleich(KarrenZustand.AmMarkt, karren.Zustand);

            // Heimbefehl 19:50 und 21:00
            Ticken(sim, Um(sim, 19, 50));
            var frueh = w.Marktbuchungen.Suchen(karren, platz, Fahrziel.Betrieb(b), sim.Zeit.VergangeneMinuten).Buchung!;
            Pruefe.Gleich((sim.Zeit.VergangeneMinuten, sim.Zeit.VergangeneMinuten + heim), (frueh.HaltBis!.Value, frueh.Daheim!.Value));
            Ticken(sim, Um(sim, 21));
            Pruefe.Wahr(w.Marktbuchungen.Suchen(karren, platz, Fahrziel.Hafen, sim.Zeit.VergangeneMinuten).Buchung!.HaltBis == sim.Zeit.VergangeneMinuten, "zum Hafen hält kein Tor auf");
            Ok(w.Ausfuehren(b.Konto, new KarrenZurueck(b.Name, new[] { 0 })), "wartet und fährt morgen um 04:00 zurück");
            Pruefe.Gleich("steht am Markt, fährt morgen um 04:00 heim", karren.ZustandText(sim.Zeit));

            // Nachtfahrt erlaubt: auch in der Nacht, und ein späteres Verbot hält die gebuchte Fahrt nicht auf; Torgeld am Tor
            (sim, w, b, karren, hin, heim) = Umland(19, 55, nachts: true);
            Ok(Los(w, b));
            var an = w.BuchungVon(karren)!.Ankunft;
            Pruefe.Gleich(sim.Zeit.VergangeneMinuten + hin, an);
            karren.NachtsFahren = false;
            Durch(sim, an);
            Pruefe.Gleich(KarrenZustand.AmMarkt, karren.Zustand);
        }),

        ("Marktbuchung: Verkauf – mit dem Karren fallen seine Buchungen weg, in derselben Minute sind Fenster und Halt frei; am Platz lässt er sich nicht verkaufen", () =>
        {
            var (sim, w, k) = Ringstadt(12);
            var (b, n) = (Haus(w, k, Schaenke), Haus(w, k, Norden));
            Ok(Los(w, b));
            Durch(sim, w.BuchungVon(b.Karren[0])!.Ankunft);
            Nein(w.Ausfuehren(k, new KarrenVerkaufen(b.Name, 0)), "");
            var s = w.Marktbuchungen.Suchen(n.Karren[0], Fahrziel.Betrieb(n), Fahrziel.Markt(Heumarkt), sim.Zeit.VergangeneMinuten + 200).Buchung!;
            w.Marktbuchungen.Eintragen(n.Karren[0], s);
            Pruefe.Wahr(s.Abfahrt > sim.Zeit.VergangeneMinuten, "wartet noch");
            Ok(w.Ausfuehren(k, new KarrenVerkaufen(n.Name, 0)));
            Pruefe.Wahr(!w.Marktbuchungen.Alle.Contains(s), "keine Buchung mehr");
        }),

        ("Karrenbahn: ganze Fahrt mit festen Punkten in der engen Straße; Standzeit zwei Punkte; ohne Ende hört sie am Halt auf, gefahrene Punkte bleiben", () =>
        {
            var (sim, w, k) = Ringstadt(12);
            var n = Haus(w, k, Norden);
            Besetzen(w, Haus(w, k, Sueden).Karren[0], 5);
            Besetzen(w, Haus(w, k, Westen).Karren[0], 6);
            var karren = n.Karren[0];
            Pruefe.Wahr(w.Karrenbahn(karren) is null, "ohne Buchung keine Bahn");
            w.Marktbuchungen.Eintragen(karren, w.Marktbuchungen.Suchen(karren, Fahrziel.Betrieb(n), Fahrziel.Markt(Heumarkt), sim.Zeit.VergangeneMinuten).Buchung!);
            var b = w.BuchungVon(karren)!;
            var bahn = w.Karrenbahn(karren)!;
            Bahnpunkt Bei(double minute)
            {
                var i = 0;
                while (i + 2 < bahn.Count && bahn[i + 1].Minute < minute) i++;
                var (x, y) = (bahn[i], bahn[i + 1]);
                var t = y.Minute > x.Minute ? Math.Clamp((minute - x.Minute) / (y.Minute - x.Minute), 0, 1) : 1;
                return y with { X = x.X + (y.X - x.X) * t, Z = x.Z + (y.Z - x.Z) * t };
            }
            var (aussen, ende) = (Bei(b.Ankunft - 48.1), Bei(b.Ankunft));
            Pruefe.Wahr(Math.Abs(aussen.X - 36.10) < 0.05 && Math.Abs(aussen.Z - 46.00) < 0.1, $"äußeres Ende {aussen.X:0.00}/{aussen.Z:0.00}");
            Pruefe.Wahr(Math.Abs(ende.X - 47.28) < 0.02 && Math.Abs(ende.Z - 82.82) < 0.02 && Math.Abs(ende.Blick - 120) < 0.2, $"Stellplatz {ende.X:0.00}/{ende.Z:0.00} Blick {ende.Blick:0.0}");
            Pruefe.Gleich((double)b.Abfahrt, bahn[0].Minute);
            Pruefe.Gleich((double)b.Ankunft, bahn[^1].Minute);
            void Ordentlich()
            {
                for (var i = 1; i < bahn.Count; i++) Pruefe.Wahr(bahn[i].Minute >= bahn[i - 1].Minute - 1e-6, $"Punkt {i}: die Zeit läuft vorwärts");
                Pruefe.Wahr(bahn.Any(p => !p.Fest) && bahn.Any(p => p.Fest), "feste und freie Punkte");
                for (var i = 1; i < bahn.Count; i++)
                    if (bahn[i].Fest && bahn[i - 1].Fest) Pruefe.Wahr(Math.Abs(bahn[i].X - bahn[i - 1].X) + Math.Abs(bahn[i].Z - bahn[i - 1].Z) < 0.4, $"Punkt {i}: feste Punkte liegen dicht");
            }
            Ordentlich();
            Ticken(sim, b.Ankunft + 30);
            var vorher = w.Karrenbahn(karren)!;
            Ok(w.Ausfuehren(k, new KarrenZurueck(n.Name, new[] { 0 })));
            bahn = w.Karrenbahn(karren)!;
            Pruefe.Wahr(vorher.SequenceEqual(bahn.Take(vorher.Count)), "die gefahrenen Punkte bleiben gleich");
            Pruefe.Wahr(bahn[vorher.Count].Minute == b.Ankunft + 30 && Math.Abs(bahn[vorher.Count].X - vorher[^1].X) < 0.02 && Math.Abs(bahn[vorher.Count].Z - vorher[^1].Z) < 0.02, "Standzeit als zwei Punkte");
            Pruefe.Gleich((double)w.BuchungVon(karren)!.Daheim!.Value, bahn[^1].Minute);
            Ordentlich();
            Pruefe.Wahr(bahn.Skip(vorher.Count).Any(p => p.Rueckwaerts), "hinaus schiebt er zuerst zurück");

            // Pferdekarren durch den Ring
            var p = Haus(w, k, Westen, "Pferdekarren").Karren[0];
            w.Marktbuchungen.Eintragen(p, w.Marktbuchungen.Suchen(p, Fahrziel.Betrieb(p.Heimat), Fahrziel.Markt(Heumarkt), sim.Zeit.VergangeneMinuten + 300, 20).Buchung!);
            bahn = w.Karrenbahn(p)!;
            for (var i = 1; i < bahn.Count; i++) Pruefe.Wahr(bahn[i].Minute >= bahn[i - 1].Minute - 1e-6, $"Pferdekarren, Punkt {i}");
            Pruefe.Wahr(bahn.All(x => !x.Rueckwaerts), "Pferdewagen fahren nie rückwärts");
            Pruefe.Gleich(((double)w.BuchungVon(p)!.Abfahrt, (double)w.BuchungVon(p)!.Daheim!.Value), (bahn[0].Minute, bahn[^1].Minute));
        }),
    };
}
