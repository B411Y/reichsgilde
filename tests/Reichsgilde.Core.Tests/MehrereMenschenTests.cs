using System.Text.Json.Nodes;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Entwickler;
using Reichsgilde.Core.Mehrspieler;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

/// <summary>
/// Mehrere menschliche Spieler im Rechenkern (docs/entwuerfe/mehrspieler-plan-2712.md): eindeutige Hausnamen (0.7),
/// die Einwohner nach jedem Befehl (0.2), das Spielende je Haus (0.6), die Aufstellung mit mehreren
/// Menschen (1.1), der Spielstand mit mehreren Menschen (1.2); dazu: von
/// außen ändert nur ein Befehl den Zustand (0.8).
/// </summary>
static class MehrereMenschenTests
{
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()));

    static void Gelingt(Befehlsergebnis e) => Pruefe.Wahr(e.Erfolg, e.Meldung);

    /// <summary>Bitgleich, ohne das, was jeder Rechner für sich hat (wie die Prüfsumme) – mit der Stelle der ersten Abweichung.</summary>
    static void Gleich(Simulation a, Simulation b, string wann)
    {
        var (x, y) = (Dauertestregeln.Bytes(Dauertestregeln.Stand(a, true)), Dauertestregeln.Bytes(Dauertestregeln.Stand(b, true)));
        if (!x.AsSpan().SequenceEqual(y)) throw new Exception($"{wann}: {Dauertestregeln.Unterschied(x, y)}");
    }

    static void Ticken(Simulation sim, long minuten)
    {
        for (long i = 0; i < minuten; i++) sim.Tick();
    }

    /// <summary>Ohne Karte: <paramref name="menschen"/> Häuser von Menschen und drei Rivalen, mit Entwicklerbefehlen und der Regel „endet ohne Menschen“.</summary>
    static Simulation OhneKarte(int menschen, bool endet = true)
    {
        var (sim, _) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos }, Daten.Value, new NeuePartie(Rivalen: 3));
        Dauertest.ZuMenschen(sim, menschen - 1);
        sim.EntwicklerErlaubt = true;
        sim.EndetOhneMenschen = endet;
        return sim;
    }

    static readonly string[] Namen = { "Hammerschmid", "Kranich", "Falkner", "Rosenbaum", "Weidner", "Holzapfel", "Sturm", "Brandner" };

    /// <summary>So viele Menschen, jeder mit eigenem Namen und Beruf; Volk und Wurf gleich, Wappen offen.</summary>
    static List<Spielerhaus> Haeuser(int menschen) => Enumerable.Range(0, menschen)
        .Select(i => new Spielerhaus(Namen[i], Beruf: Startaufstellung.Berufe(Daten.Value)[i], ZugWurf: 2, Spielername: $"Spieler {i + 1}", Kennung: $"rechner-{i + 1}")).ToList();

    static Simulation Partie(string? karte, IReadOnlyList<Spielerhaus> menschen, int rivalen, int startwert = 7, bool wuerfeln = false, bool startwahl = false) =>
        Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Zufallsstartwert = startwert, Siegbedingung = Siegbedingung.Endlos }, Daten.Value,
            new NeuePartie(Rivalen: rivalen, Menschen: menschen, Wuerfeln: wuerfeln, Startwahl: startwahl), karte: karte is null ? null : StartreihenfolgeTests.Karte(karte)).Simulation;

    static string Beruf(Stadtwirtschaft w, Konto k) => w.Daten.Art(w.Betriebe.First(b => b.Konto == k && b.InDerStadt).Art).Beruf;

    static void Verschulden(Simulation sim, Konto k) => Gelingt(sim.Bote.SofortAusfuehren(k, new EntwicklerGulden(-1_000_000)));

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Mehrere Menschen: Einen Hausnamen gibt es nur einmal – ein zweites Konto mit demselben Namen lehnt der Kern ab, auch einen Rivalen", () =>
        {
            var w = new Simulation(Partieeinstellungen.Standard, null, Daten.Value).Wirtschaft!;
            var erstes = w.KontoEroeffnen("Haus Hammerschmid");
            Pruefe.WirftMitMeldung(() => w.KontoEroeffnen("Haus Hammerschmid"), "„Haus Hammerschmid“ heißt schon ein Haus");
            Pruefe.Gleich(1, w.Konten.Count); // das abgelehnte steht nirgends
            Pruefe.Gleich(erstes, w.Konten[0]);
            w.KontoEroeffnen("Haus Hammerschmied"); // Gegenprobe: ein ähnlicher Name geht
            Pruefe.Gleich(2, w.Konten.Count);
            // eine Partie mit Rivalen: Auch deren Namen sind vergeben
            var (sim, _) = Partieaufbau.Erstellen(Partieeinstellungen.Standard, Daten.Value, new NeuePartie(Rivalen: 3));
            foreach (var k in sim.Wirtschaft!.Konten.ToList()) Pruefe.WirftMitMeldung(() => sim.Wirtschaft.KontoEroeffnen(k.Inhaber), "heißt schon ein Haus");
        }),

        ("Mehrere Menschen: Entlässt ein Haus in der Pause die letzte Kraft und lädt jemand in derselben Minute, kostet der nächste Handel in beiden Partien gleich viel", () =>
        {
            var (sim, spieler) = Partieaufbau.Erstellen(Partieeinstellungen.Standard with { KarrenSelbstFahren = true, Siegbedingung = Siegbedingung.Endlos },
                Daten.Value, new NeuePartie(Rivalen: 3));
            var w = sim.Wirtschaft!;
            var werkstatt = w.Betriebe.First(b => b.Konto == spieler);
            for (var i = 0; i < 300; i++) sim.Tick(); // 9 Uhr: der Markt ist offen
            var dolche = new Dictionary<string, int> { ["Dolch"] = 10 };
            werkstatt.Einlagern("Dolch", 10);
            Gelingt(sim.Bote.SofortAusfuehren(spieler, new KarrenBeladen(werkstatt.Name, 0, dolche)));
            Gelingt(sim.Bote.SofortAusfuehren(spieler, new KarrenLosschicken(werkstatt.Name, new[] { 0 }, null)));
            for (var i = 0; werkstatt.Karren[0].Zustand != KarrenZustand.AmMarkt; i++) { Pruefe.Wahr(i < 400, "der Karren kommt nie an"); sim.Tick(); }

            var vorher = w.Markt.Einwohnerfaktor;
            foreach (var a in werkstatt.Arbeiter.ToList()) Gelingt(sim.Bote.SofortAusfuehren(spieler, new ArbeiterEntlassen(werkstatt.Name, a.Nummer)));
            Pruefe.Wahr(w.Markt.Einwohnerfaktor != vorher, "Die Einwohnerzahl ändert sich nicht – der Test prüft nichts");
            var (geladen, _) = Speicherung.Laden(Speicherung.Speichern(sim, spieler));
            Pruefe.Gleich(w.Markt.Einwohnerfaktor, geladen.Wirtschaft!.Markt.Einwohnerfaktor);
            var verkauf = new KarrenHandeln(werkstatt.Name, 0, dolche, new Dictionary<string, int>());
            var (hier, dort) = (sim.Bote.SofortAusfuehren(spieler, verkauf), geladen.Bote.SofortAusfuehren(geladen.Wirtschaft.Konten[0], verkauf));
            Gelingt(hier);
            Pruefe.Gleich(hier.Meldung, dort.Meldung);
            Gleich(sim, geladen, "nach dem Handel");
            for (var i = 0; i < 1200; i++) { sim.Tick(); geladen.Tick(); }
            Gleich(sim, geladen, "ein Jahr später");
        }),

        ("Mehrere Menschen: Geht ein Haus bankrott, spielt das andere weiter; erst mit dem letzten endet die Partie – im Kern, ohne Lücke im Protokoll", () =>
        {
            var sim = OhneKarte(2);
            var w = sim.Wirtschaft!;
            var (a, b) = (w.Konten[0], w.Konten[1]);
            sim.Bote.AufzeichnungBeginnen();
            Gelingt(sim.Bote.SofortAusfuehren(b, new EntwicklerGulden(1_000_000)));
            sim.Tick(); // das Protokoll ordnet sofortige Befehle derselben Minute nach dem Haus
            Verschulden(sim, a);
            Ticken(sim, 3 * Spielzeit.MinutenProTag + 5);
            Pruefe.Wahr(a.IstBankrott && !b.IstBankrott, "Haus A ist bankrott, Haus B nicht");
            Pruefe.Gleich(false, sim.IstBeendet);
            Gelingt(sim.Bote.SofortAusfuehren(b, new HauswaechterSetzen(true))); // B spielt weiter
            Verschulden(sim, b);
            Verschulden(sim, b);
            Ticken(sim, 3 * Spielzeit.MinutenProTag);
            Pruefe.Gleich(true, sim.IstBeendet);
            Pruefe.Gleich($"{b.Inhaber} konnte die Schulden nicht begleichen.", sim.Endgrund);
            var protokoll = sim.Bote.AufzeichnungBeenden();
            Pruefe.Gleich(null, protokoll.Luecke);
            var wieder = protokoll.Abspielen();
            Pruefe.Gleich(sim.Endgrund, wieder.Endgrund);
            Gleich(sim, wieder, "abgespielt");
        }),

        ("Mehrere Menschen: Das Einzelspiel endet wie bisher, als die Oberfläche es beendete – bankrott und erloschen, im selben Augenblick, mit demselben Grund", () =>
        {
            foreach (var erlischt in new[] { false, true })
            {
                var (alt, neu) = (OhneKarte(1, endet: false), OhneKarte(1));
                // so stand es bis Schritt 0.6 in der Hauptszene
                var (w, spieler) = (alt.Wirtschaft!, alt.Wirtschaft!.Konten[0]);
                w.Bankrott += k => { if (k == spieler) alt.Beenden($"{spieler.Inhaber} konnte die Schulden nicht begleichen."); };
                w.Familien.Erloschen += k => { if (k == spieler) alt.Beenden($"Das Haus {w.Familien.Von(spieler)?.Nachname ?? spieler.Inhaber} ist ohne Erben erloschen."); };
                foreach (var sim in new[] { alt, neu })
                {
                    var haus = sim.Wirtschaft!.Konten[0];
                    Ticken(sim, 100);
                    if (erlischt) Gelingt(sim.Bote.SofortAusfuehren(haus, new EntwicklerTod(sim.Wirtschaft.Familien.Von(haus)!.Oberhaupt.Nummer)));
                    else Verschulden(sim, haus);
                    Pruefe.Gleich(erlischt, sim.IstBeendet);
                    Ticken(sim, 3 * Spielzeit.MinutenProTag);
                    Pruefe.Gleich(true, sim.IstBeendet);
                }
                Pruefe.Gleich(alt.Endgrund, neu.Endgrund);
                Pruefe.Gleich(erlischt ? "Das Haus Hammerschmid ist ohne Erben erloschen." : "Haus Hammerschmid konnte die Schulden nicht begleichen.", neu.Endgrund);
                alt.EndetOhneMenschen = true; // die Regel selbst zählt zum Zustand, alles andere muss auch ohne sie gleich sein
                Gleich(alt, neu, erlischt ? "erloschen" : "bankrott");
            }
        }),

        ("Mehrere Menschen: Ein bankrotter Rivale beendet nichts; ohne die Regel rechnet der Kern auch ohne Menschen weiter; die Regel steht im Spielstand", () =>
        {
            var sim = OhneKarte(1);
            Gelingt(sim.Bote.SofortAusfuehren(sim.Wirtschaft!.Konten[0], new EntwicklerGulden(1_000_000)));
            Verschulden(sim, sim.Wirtschaft.Konten[1]);
            Ticken(sim, 3 * Spielzeit.MinutenProTag + 5);
            Pruefe.Wahr(sim.Wirtschaft.Konten[1].IstBankrott, "der Rivale ist nicht bankrott – der Test prüft nichts");
            Pruefe.Gleich(false, sim.IstBeendet);
            var geladen = Speicherung.Laden(Speicherung.Speichern(sim, sim.Wirtschaft.Konten[0])).Simulation;
            Pruefe.Gleich(true, geladen.EndetOhneMenschen);
            for (var i = 0; i < 2; i++) Verschulden(geladen, geladen.Wirtschaft!.Konten[0]);
            Ticken(geladen, 3 * Spielzeit.MinutenProTag);
            Pruefe.Gleich(true, geladen.IstBeendet);

            var ohne = OhneKarte(1, endet: false);
            Verschulden(ohne, ohne.Wirtschaft!.Konten[0]);
            Ticken(ohne, 4 * Spielzeit.MinutenProTag);
            Pruefe.Wahr(ohne.Wirtschaft.Konten[0].IstBankrott && !ohne.IstBeendet, "ohne die Regel läuft die Partie weiter");
            Pruefe.Gleich(false, Speicherung.Laden(Speicherung.Speichern(ohne)).Simulation.EndetOhneMenschen);
        }),

        ("Mehrere Menschen: Partien mit 2 und 8 Menschen stehen – eigene Konten zuerst, Namen, Wappen, Farben und Berufe eindeutig, auch gegen die Rivalen", () =>
        {
            foreach (var (karte, menschen, rivalen) in new[] { ("greybox", 2, 2), ("messstadt", 2, 6), ("koeln", 2, 3), ("koeln", 8, 0), ("koeln", 5, 3), (null, 2, 3), (null, 8, 0) })
            {
                var wo = $"{karte ?? "ohne Karte"}, {menschen} Menschen, {rivalen} Rivalen";
                var haeuser = Haeuser(menschen);
                var sim = Partie(karte, haeuser, rivalen);
                var w = sim.Wirtschaft!;
                Pruefe.Gleich(menschen + rivalen, w.Konten.Count, wo);
                Pruefe.Gleich(string.Join(",", haeuser.Select(h => "Haus " + h.Familienname)), string.Join(",", w.Konten.Take(menschen).Select(k => k.Inhaber)), wo);
                Pruefe.Wahr(sim.Menschen.Select(m => m.Konto).SequenceEqual(w.Konten.Take(menschen)), wo + ": Liste der Menschen");
                Pruefe.Gleich("Spieler 2|rechner-2", $"{sim.Menschen[1].Spielername}|{sim.Menschen[1].Kennung}", wo);
                Pruefe.Wahr(w.Konten.Select((k, i) => w.IstKiHaus(k) == (i >= menschen) && w.IstMenschenhaus(k) == (i < menschen)).All(x => x), wo + ": wer von der KI geführt wird");
                Pruefe.Gleich(w.Konten.Count, w.Konten.Select(k => k.Inhaber).Distinct().Count(), wo + ": Namen");
                Pruefe.Gleich(w.Konten.Count, w.Konten.Select(k => k.Wappen).Distinct().Count(), wo + ": Wappen");
                Pruefe.Gleich(w.Konten.Count, w.Konten.Select(k => Beruf(w, k)).Distinct().Count(), wo + ": Berufe");
                Pruefe.Gleich(string.Join(",", haeuser.Select(h => h.Beruf)), string.Join(",", w.Konten.Take(menschen).Select(k => Beruf(w, k))), wo + ": jeder seinen Beruf");
                if (karte is not null)
                {
                    StartreihenfolgeTests.AlleStehen(w, wo);
                    var start = w.Karte!.Startbelegung;
                    // Jeder Rechner fragt mit seinem eigenen Haus als „Spieler“ – die Farben sind überall dieselben
                    foreach (var ich in w.Konten.Take(menschen))
                        foreach (var k in w.Konten) Pruefe.Gleich(k.Wappen.Hausfarbe(), start.Farbe(k.Inhaber, k == ich), $"{wo}: Farbe von {k.Inhaber}");
                    if (menschen <= 6) // die Vorlagen haben nur sechs Hausfarben; wer ein Wappen wählt, darf auch eine gleiche nehmen
                        Pruefe.Gleich(w.Konten.Count, w.Konten.Select(k => start.Farbe(k.Inhaber)).Distinct().Count(), wo + ": Farben");
                }
                Pruefe.Gleich(Zustandspruefsumme.Berechnen(sim), Zustandspruefsumme.Berechnen(Partie(karte, haeuser, rivalen)), wo + ": noch einmal aufgestellt");
            }
        }),

        ("Mehrere Menschen: Ein einzelner Mensch in der Liste ergibt dieselbe Partie wie ohne Liste", () =>
        {
            foreach (var karte in new[] { "greybox", null })
                foreach (var wuerfeln in new[] { false, true })
                {
                    var neu = new NeuePartie("Kranich", Volk: Volk.Elb, Geschlecht: Geschlecht.Frau, Vorname: "Elin", Beruf: "Wirt", Rivalen: 3, Wappen: Wappen.Vorlagen[3], ZugWurf: 4, Wuerfeln: wuerfeln);
                    var einzeln = Partieaufbau.Erstellen(Partieeinstellungen.Standard, Daten.Value, neu, karte: karte is null ? null : StartreihenfolgeTests.Karte(karte)).Simulation;
                    var haus = new Spielerhaus("Kranich", Volk.Elb, Geschlecht.Frau, "Elin", "Wirt", Wappen: Wappen.Vorlagen[3], ZugWurf: 4);
                    var liste = Partieaufbau.Erstellen(Partieeinstellungen.Standard, Daten.Value, new NeuePartie(Rivalen: 3, Menschen: new[] { haus }, Wuerfeln: wuerfeln),
                        karte: karte is null ? null : StartreihenfolgeTests.Karte(karte)).Simulation;
                    Gleich(einzeln, liste, $"{karte ?? "ohne Karte"}, Würfeln {wuerfeln}");
                    Pruefe.Gleich(1, einzeln.Menschen.Count);
                    Pruefe.Gleich(einzeln.Wirtschaft!.Konten[0], einzeln.Menschen[0].Konto);
                }
        }),

        ("Mehrere Menschen: Jeder Platz würfelt seine eigenen Züge – gleiches Volk und gleicher Wurf ergeben nicht dieselben; der erste Platz bleibt wie im Einzelspiel", () =>
        {
            var d = Daten.Value;
            string Zuege(int startwert, int wurf, int platz) => string.Join(",", Partiebesetzung.SpielerZuege(d, startwert, Volk.Mensch, wurf, platz).Select(z => z.Kennung));
            var gleich = 0;
            for (var s = 1; s <= 50; s++)
            {
                Pruefe.Gleich(string.Join(",", Partiebesetzung.SpielerZuege(d, s, Volk.Mensch, 3).Select(z => z.Kennung)), Zuege(s, 3, 0));
                for (var platz = 1; platz < 8; platz++)
                {
                    Pruefe.Gleich(Zuege(s, 3, platz), Zuege(s, 3, platz), "gleich gewürfelt");
                    if (Zuege(s, 3, platz) == Zuege(s, 3, 0)) gleich++;
                }
            }
            Pruefe.Wahr(gleich < 10, $"{gleich} von 350 Plätzen würfeln dieselben Züge wie der erste");
            // und in der Partie tragen die Oberhäupter genau diese Züge
            var w = Partie(null, Haeuser(3), 0, startwert: 5).Wirtschaft!;
            for (var i = 0; i < 3; i++)
                Pruefe.Gleich(Zuege(5, 2, i), string.Join(",", w.Familien.Von(w.Konten[i])!.Oberhaupt.Zuege.Where(z => z.Art == Zugart.Persoenlichkeit).Select(z => z.Kennung)), $"Platz {i + 1}");
        }),

        ("Mehrere Menschen: Doppelte Namen, Wappen, Berufe und Kennungen, zu viele Menschen und zu viele Rivalen lehnt der Aufbau ab", () =>
        {
            var (a, b) = (Haeuser(2)[0], Haeuser(2)[1]);
            void Nein(string teil, string? karte, int rivalen, params Spielerhaus[] h) => Pruefe.WirftMitMeldung(() => Partie(karte, h, rivalen), teil);
            Nein("„Haus Hammerschmid“ heißen zwei Häuser", "greybox", 1, a, b with { Familienname = "Familie Hammerschmid" });
            Nein("dasselbe Wappen (Haus Hammerschmid und Haus Kranich)", "greybox", 1, a with { Wappen = Wappen.Vorlagen[2] }, b with { Wappen = Wappen.Vorlagen[2] });
            Nein("hat schon ein anderes Haus gewählt", "greybox", 1, a, b with { Beruf = a.Beruf });
            Nein("gehören demselben Spieler", "greybox", 1, a, b with { Kennung = a.Kennung });
            Nein("Den Beruf „Kaiser“ gibt es nicht", "greybox", 1, a, b with { Beruf = "Kaiser" });
            Nein("nicht spielbar", "greybox", 1, a, b with { Volk = Volk.Ork });
            Nein("ist schon der Name eines Rivalen", null, 1, a, b with { Familienname = "Eisenbart" });
            Nein("mindestens einen Menschen", "greybox", 1);
            Nein("höchstens acht Menschen", "messstadt", 0, Haeuser(8).Append(b with { Familienname = "Zuviel", Beruf = "Schmied" }).ToArray());
            Nein("höchstens vier Menschen", "greybox", 0, Haeuser(5).ToArray());
            Nein("null bis sechs Rivalen", "messstadt", 7, a, b);
            Nein("null bis zwei Rivalen", "greybox", 3, a, b);
            Pruefe.Gleich(6, Partiebesetzung.HoechstensKi(StartreihenfolgeTests.Karte("messstadt"), daten: Daten.Value, menschen: 2));
            Pruefe.Gleich(0, Partiebesetzung.HoechstensKi(StartreihenfolgeTests.Karte("messstadt"), daten: Daten.Value, menschen: 8));
            Pruefe.Gleich(3, Partiebesetzung.HoechstensKi(null, daten: Daten.Value, menschen: 5));
            // eine Vorgabe für einen Rivalen, die ein Mensch schon hat
            foreach (var (v, teil) in new[] { (new Hausvorgabe(Name: b.Familienname), "heißen zwei Häuser"), (new Hausvorgabe(Beruf: b.Beruf), "hat schon ein anderes Haus") })
                Pruefe.WirftMitMeldung(() => Partieaufbau.Erstellen(Partieeinstellungen.Standard, Daten.Value, new NeuePartie(Rivalen: 1, Menschen: new[] { a, b }, KiVorgaben: new[] { v }),
                    karte: StartreihenfolgeTests.Karte("greybox")), teil);
        }),

        ("Mehrere Menschen: Drei Menschen und zwei Rivalen würfeln, setzen und spielen ein Jahr; mit eigener Platzwahl beginnt jeder Mensch ohne Haus", () =>
        {
            var sim = Partie("messstadt", Haeuser(3), 2, wuerfeln: true);
            var w = sim.Wirtschaft!;
            var s = w.Startreihenfolge!;
            Pruefe.Gleich("1,1,1,0,0", string.Join(",", w.Konten.Select(k => s.IstMensch(k) ? 1 : 0)));
            Pruefe.Gleich("1,1,1,0,0", string.Join(",", w.Konten.Select(k => w.IstMenschenhaus(k) ? 1 : 0))); // schon bevor die KI angemeldet ist
            StartreihenfolgeTests.Auswuerfeln(w);
            StartreihenfolgeTests.Aussetzen(w, orte => orte[orte.Count / 2]);
            StartreihenfolgeTests.AlleStehen(w, "nach dem Setzen");
            Pruefe.Gleich("1,1,1,0,0", string.Join(",", w.Konten.Select(k => w.IstMenschenhaus(k) ? 1 : 0)));
            Ticken(sim, Spielzeit.MinutenProTag + 10);
            Pruefe.Gleich(1401, sim.Zeit.Jahr);

            var wahl = Partie("messstadt", Haeuser(3), 2, startwahl: true).Wirtschaft!;
            Pruefe.Gleich("1,1,1,0,0", string.Join(",", wahl.Konten.Select(k => wahl.Bauen.StartwahlOffen(k) ? 1 : 0)));
        }),

        ("Mehrere Menschen: Speichern und Laden – jeder Rechner findet im selben Spielstand sein Haus, die Liste steht auch im Kopf und bleibt erhalten", () =>
        {
            var sim = Partie("messstadt", Haeuser(3), 2);
            var w = sim.Wirtschaft!;
            var json = Speicherung.Speichern(sim, w.Konten[1]); // Spieler 2 ist der Gastgeber
            for (var i = 0; i < 3; i++)
            {
                var (geladen, ich) = Speicherung.Laden(json, kennung: $"rechner-{i + 1}");
                Pruefe.Gleich(w.Konten[i].Inhaber, ich!.Inhaber);
                Pruefe.Gleich(geladen.Wirtschaft!.Konten[i], ich);
                Pruefe.Gleich("Spieler 1/rechner-1,Spieler 2/rechner-2,Spieler 3/rechner-3", string.Join(",", geladen.Menschen.Select(m => $"{m.Spielername}/{m.Kennung}")));
                Pruefe.Wahr(geladen.Menschen.Select(m => m.Konto).SequenceEqual(geladen.Wirtschaft.Konten.Take(3)), "die Konten der geladenen Partie");
                Pruefe.Gleich(Zustandspruefsumme.Berechnen(sim), Zustandspruefsumme.Berechnen(geladen), "gleiche Prüfsumme auf allen Rechnern");
            }
            Pruefe.Gleich(null, Speicherung.Laden(json, kennung: "fremder Rechner").Spieler); // lieber keins als ein fremdes Haus
            Pruefe.Gleich(w.Konten[1].Inhaber, Speicherung.Laden(json).Spieler!.Inhaber); // ohne Kennung: wer gespeichert hat
            Pruefe.Gleich("0,1,2", string.Join(",", Speicherung.Kopf(json).Menschen!.Select(m => m.Konto)));
            Gleich(sim, Speicherung.Laden(Speicherung.Speichern(Speicherung.Laden(json).Simulation)).Simulation, "zweimal geladen");
        }),

        ("Mehrere Menschen: Ein Jahr mit zwei Menschen läuft mit Speichern und Laden bitgleich – beim Würfeln, beim Setzen, bei wartenden Befehlen, über den Jahreswechsel", () =>
        {
            var (a, b) = (Partie("messstadt", Haeuser(2), 3, startwert: 11, wuerfeln: true), Partie("messstadt", Haeuser(2), 3, startwert: 11, wuerfeln: true));
            var (geladen, mitWartenden) = (0, 0);
            void Laden(string wann)
            {
                if (b.Bote.Warteschlange.Count == 2) mitWartenden++;
                b = Speicherung.Laden(Speicherung.Speichern(b, b.Wirtschaft!.Konten[geladen++ % 2])).Simulation; // abwechselnd von beiden Rechnern
                b.Takt.IstPausiert = false; // nach dem Laden steht die Zeit – dann wirkten Befehle sofort statt am Ziel-Tick
                Gleich(a, b, wann);
            }
            void Beide(int haus, Befehl befehl, bool gelingt = true)
            {
                var (x, y) = (a.Bote.SofortAusfuehren(a.Wirtschaft!.Konten[haus], befehl), b.Bote.SofortAusfuehren(b.Wirtschaft!.Konten[haus], befehl));
                Pruefe.Gleich(x, y);
                if (gelingt) Gelingt(x);
            }
            Laden("vor dem Würfeln");
            var reihe = a.Wirtschaft!.Startreihenfolge!;
            while (reihe.Phase == Startphase.Wuerfeln)
            {
                Beide(reihe.MussWerfen(a.Wirtschaft.Konten[1]) ? 1 : 0, new StartWerfen());
                Laden("beim Würfeln");
            }
            while (reihe.AmZug is { } k)
            {
                if (reihe.WirdGesetzt) Beide(0, new RivalSetzen());
                else Beide(a.Wirtschaft.Konten.ToList().IndexOf(k), a.Wirtschaft.Bauen.Startorte(k)[7]);
                Laden("beim Setzen");
            }
            for (var t = 0; t < Spielzeit.MinutenProTag + 200; t++)
            {
                if (t % 90 == 10)
                    for (var haus = 0; haus < 2; haus++)
                        foreach (var sim in new[] { a, b })
                        {
                            sim.Bote.Verzoegerung = 2;
                            sim.Bote.Einreihen(sim.Wirtschaft!.Konten[haus], new HauswaechterSetzen((t / 90 + haus) % 2 == 0));
                            sim.Bote.Verzoegerung = 0;
                        }
                if (t % 90 == 11 || t is Spielzeit.MinutenProTag - 1 or Spielzeit.MinutenProTag) Laden($"Minute {t}, {b.Bote.Warteschlange.Count} Befehle warten");
                a.Tick();
                b.Tick();
            }
            Gleich(a, b, "am Ende");
            Pruefe.Gleich(2, b.Menschen.Count);
            Pruefe.Wahr(!b.Wirtschaft!.IstKiHaus(b.Menschen[1].Konto), "Haus 2 führt weiter ein Mensch");
            Pruefe.Wahr(geladen > 25 && mitWartenden > 10, $"nur {geladen}-mal geladen, {mitWartenden}-mal mit wartenden Befehlen");
        }),

        ("Mehrere Menschen: Ein Spielstand mit falscher Liste (Haus ohne Konto, zwei Spieler an einem Haus, gleiche Kennung) wird abgelehnt; ohne Liste gilt das Spielerkonto", () =>
        {
            var sim = Partie(null, Haeuser(2), 1);
            var json = Speicherung.Speichern(sim, sim.Wirtschaft!.Konten[1]);
            string Mit(Action<JsonNode> aendern)
            {
                var knoten = JsonNode.Parse(json)!;
                aendern(knoten);
                return knoten.ToJsonString();
            }
            foreach (var (aendern, teil) in new (Action<JsonNode>, string)[]
                     {
                         (k => k["Menschen"]![1]!["Konto"] = 9, "hat kein Haus"), (k => k["Menschen"]![1]!["Konto"] = -1, "hat kein Haus"), (k => k["Menschen"]![1] = null, "hat kein Haus"),
                         (k => k["Menschen"]![1]!["Konto"] = 0, "gehört im Spielstand zwei Spielern"), (k => k["Menschen"]![1]!["Kennung"] = "rechner-1", "dieselbe Kennung"),
                     })
                Pruefe.WirftMitMeldung(() => Speicherung.Laden(Mit(aendern)), teil);
            Pruefe.WirftMitMeldung(() => Speicherung.Laden(Mit(k => k["Menschen"]![0]!.AsObject().Remove("Konto"))), "hat kein Haus"); // nicht still Haus 0
            var ohneListe = Mit(k => k.AsObject().Remove("Menschen"));
            Pruefe.Gleich(null, Speicherung.Laden(ohneListe, kennung: "rechner-1").Spieler); // zwei Häuser ohne KI: Welches das eigene ist, steht nirgends
            var (ohne, spieler) = Speicherung.Laden(ohneListe);
            Pruefe.Gleich(spieler, ohne.Menschen.Single().Konto);
            Pruefe.Gleich("Haus Kranich", spieler!.Inhaber);
            // Einzelspiel: ein Mensch ohne Namen und Kennung; eine Kennung des Rechners stört nicht
            var (einzel, konto) = Partieaufbau.Erstellen(Partieeinstellungen.Standard, Daten.Value, new NeuePartie(Rivalen: 1));
            var text = Speicherung.Speichern(einzel, konto);
            Pruefe.Wahr(!text.Contains("\"Menschen\"") && !text.Contains("EndetOhneMenschen"), "ohne die Regel schreibt das Einzelspiel denselben Spielstand wie zuvor");
            // so schreibt ihn das Spiel: Die Hauptszene schaltet die Regel ein, sonst kommt nichts dazu
            einzel.EndetOhneMenschen = true;
            var (mitRegel, ohneRegel) = (JsonNode.Parse(Speicherung.Speichern(einzel, konto, DateTime.UnixEpoch))!.AsObject(), JsonNode.Parse(text)!.AsObject());
            Pruefe.Gleich("EndetOhneMenschen", string.Join(",", mitRegel.Select(f => f.Key).Except(ohneRegel.Select(f => f.Key))));
            Pruefe.Gleich(true, (bool)mitRegel["EndetOhneMenschen"]!);
            mitRegel.Remove("EndetOhneMenschen");
            mitRegel["Gespeichert"] = ohneRegel["Gespeichert"]!.DeepClone();
            Pruefe.Wahr(JsonNode.DeepEquals(mitRegel, ohneRegel), "die Regel ändert am übrigen Spielstand nichts");
            var (wieder, ich) = Speicherung.Laden(text, kennung: "rechner-1");
            Pruefe.Gleich(konto.Inhaber, ich!.Inhaber);
            Pruefe.Gleich(ich, wieder.Menschen.Single().Konto);
        }),

        ("Mehrere Menschen: Ein Spielstand, der ein KI-Haus als Haus eines Menschen ausgibt, wird abgelehnt – über die Liste, über das Spielerkonto und beim Würfeln um die Startplätze", () =>
        {
            string Mit(string json, Action<JsonNode> aendern)
            {
                var knoten = JsonNode.Parse(json)!;
                aendern(knoten);
                return knoten.ToJsonString();
            }
            foreach (var (karte, wuerfeln) in new[] { ((string?)null, false), ("messstadt", true) }) // beim Würfeln ist die KI noch nicht angemeldet
            {
                var sim = Partie(karte, Haeuser(2), 2, wuerfeln: wuerfeln);
                var konten = sim.Wirtschaft!.Konten;
                var json = Speicherung.Speichern(sim, konten[1]);
                Pruefe.Gleich(konten[1].Inhaber, Speicherung.Laden(json).Spieler!.Inhaber); // Gegenprobe: unverändert lädt er
                Pruefe.WirftMitMeldung(() => Speicherung.Laden(Mit(json, k => k["Menschen"]![1]!["Konto"] = 2), kennung: "rechner-2"), $"{konten[2].Inhaber} steht in der Liste der Spieler, wird aber von der KI geführt");
                Pruefe.WirftMitMeldung(() => Speicherung.Laden(Mit(json, k => k["Menschen"]!.AsArray().Add(new JsonObject { ["Konto"] = 3, ["Kennung"] = "fremd" }))), $"{konten[3].Inhaber} steht in der Liste");
                foreach (var kennung in new[] { null, "rechner-1" }) // auch wer sein eigenes Haus über die Kennung fände
                {
                    Pruefe.WirftMitMeldung(() => Speicherung.Laden(Mit(json, k => k["Spielerkonto"] = 2), kennung: kennung), $"{konten[2].Inhaber} soll das Haus des Spielers sein, wird aber von der KI geführt");
                    Pruefe.WirftMitMeldung(() => Speicherung.Laden(Mit(json, k => k["Spielerkonto"] = 9), kennung: kennung), "Nr. 9");
                    Pruefe.WirftMitMeldung(() => Speicherung.Laden(Mit(json, k => k["Spielerkonto"] = -1), kennung: kennung), "Nr. -1");
                }
                Pruefe.WirftMitMeldung(() => Speicherung.Laden(Mit(json, k => k["Menschen"]!.AsArray().RemoveAt(1))), $"{konten[1].Inhaber} soll das Haus des Spielers sein, fehlt aber in der Liste");
                Pruefe.WirftMitMeldung(() => Speicherung.Speichern(sim, konten[2]), "wird aber von der KI geführt"); // so ein Spielstand entsteht gar nicht erst

                // Einzelspiel: keine Liste, nur das Spielerkonto
                var einzeln = Partie(karte, new[] { new Spielerhaus("Hammerschmid") }, 2, wuerfeln: wuerfeln);
                var text = Speicherung.Speichern(einzeln, einzeln.Wirtschaft!.Konten[0]);
                Pruefe.Wahr(!text.Contains("\"Menschen\""), "das Einzelspiel schreibt keine Liste");
                Pruefe.Gleich("Haus Hammerschmid", Speicherung.Laden(text).Spieler!.Inhaber);
                Pruefe.WirftMitMeldung(() => Speicherung.Laden(Mit(text, k => k["Spielerkonto"] = 1)), "wird aber von der KI geführt");
            }
        }),

        ("Mehrere Menschen: Hat keiner von mehreren eine Kennung, bekommt kein Rechner still das Haus dessen, der gespeichert hat; im Einzelspiel bleibt es dabei", () =>
        {
            var ohneKennung = Haeuser(3).Select(h => h with { Kennung = null }).ToList();
            var sim = Partie(null, ohneKennung, 1);
            var json = Speicherung.Speichern(sim, sim.Wirtschaft!.Konten[1]);
            foreach (var kennung in new[] { null, "rechner-1", "rechner-2" })
            {
                var (geladen, spieler) = Speicherung.Laden(json, kennung: kennung);
                Pruefe.Gleich(null, spieler);
                Pruefe.Gleich("Haus Hammerschmid,Haus Kranich,Haus Falkner", string.Join(",", geladen.Menschen.Select(m => m.Konto.Inhaber))); // daraus lässt sich wählen
                Pruefe.Gleich(Zustandspruefsumme.Berechnen(sim), Zustandspruefsumme.Berechnen(geladen));
            }
            Pruefe.Gleich(1, Speicherung.Kopf(json).Spielerkonto); // wer gespeichert hat, steht weiter im Kopf
            // hat auch nur einer eine Kennung, gilt sie; die anderen bekommen kein fremdes Haus
            var eine = Partie(null, new[] { ohneKennung[0], ohneKennung[1] with { Kennung = "rechner-2" } }, 1);
            var text = Speicherung.Speichern(eine, eine.Wirtschaft!.Konten[0]);
            Pruefe.Gleich("Haus Kranich", Speicherung.Laden(text, kennung: "rechner-2").Spieler!.Inhaber);
            Pruefe.Gleich(null, Speicherung.Laden(text, kennung: "rechner-1").Spieler);
            // ein Mensch ohne Kennung, mit und ohne Spielernamen: überall sein Haus
            foreach (var haus in new[] { ohneKennung[0], ohneKennung[0] with { Spielername = null } })
            {
                var allein = Partie(null, new[] { haus }, 1);
                var stand = Speicherung.Speichern(allein, allein.Wirtschaft!.Konten[0]);
                foreach (var kennung in new[] { null, "rechner-1" }) Pruefe.Gleich("Haus Hammerschmid", Speicherung.Laden(stand, kennung: kennung).Spieler!.Inhaber);
            }
        }),

        ("Mehrere Menschen: Fehlt die Liste der Menschen oder nennt sie nicht alle, bekommt ein Rechner mit Kennung kein fremdes Haus", () =>
        {
            foreach (var mitKennung in new[] { true, false })
                foreach (var wuerfeln in new[] { false, true })
                {
                    var sim = Partie("messstadt", Haeuser(3).Select(h => mitKennung ? h : h with { Kennung = null }).ToList(), 2, wuerfeln: wuerfeln);
                    var json = Speicherung.Speichern(sim, sim.Wirtschaft!.Konten[1]);
                    var (ohne, gekuerzt) = (JsonNode.Parse(json)!.AsObject(), JsonNode.Parse(json)!.AsObject());
                    ohne.Remove("Menschen");
                    gekuerzt["Menschen"] = new JsonArray(gekuerzt["Menschen"]![1]!.DeepClone());
                    foreach (var stand in new[] { ohne, gekuerzt }) Pruefe.Gleich(null, Speicherung.Laden(stand.ToJsonString(), kennung: "rechner-1").Spieler);
                }
            // Gegenprobe Einzelspiel: ein Haus ohne KI – die Kennung des Rechners stört nicht, auch beim Würfeln
            foreach (var wuerfeln in new[] { false, true })
            {
                var sim = Partie("messstadt", new[] { new Spielerhaus("Hammerschmid") }, 3, wuerfeln: wuerfeln);
                Pruefe.Gleich("Haus Hammerschmid", Speicherung.Laden(Speicherung.Speichern(sim, sim.Wirtschaft!.Konten[0]), kennung: "rechner-1").Spieler!.Inhaber);
            }
        }),

        ("Mehrere Menschen: Beim Würfeln um die Startplätze kann ein Haus nicht zugleich einem Menschen und einem angemeldeten Rivalen gehören", () =>
        {
            var rivale = JsonNode.Parse(Speicherung.Speichern(Partie("messstadt", Haeuser(2), 2)))!["Wirtschaft"]!["Rivalen"]!.AsArray().First(r => (int)r!["Konto"]! == 2)!;
            var sim = Partie("messstadt", Haeuser(2), 2, wuerfeln: true);
            var json = Speicherung.Speichern(sim, sim.Wirtschaft!.Konten[0]);
            string Mit(bool liste, bool konto)
            {
                var k = JsonNode.Parse(json)!;
                k["Wirtschaft"]!["Rivalen"]!.AsArray().Add(rivale.DeepClone());
                k["Wirtschaft"]!["Startreihenfolge"]!["Teilnehmer"]!.AsArray().First(t => (int)t!["Konto"]! == 2)!["Profil"] = null;
                if (liste) k["Menschen"]![0]!["Konto"] = 2; else k.AsObject().Remove("Menschen");
                if (konto) k["Spielerkonto"] = 2;
                return k.ToJsonString();
            }
            var name = sim.Wirtschaft.Konten[2].Inhaber;
            Pruefe.WirftMitMeldung(() => Speicherung.Laden(Mit(true, true), kennung: "rechner-1"), $"{name} steht in der Liste der Spieler, wird aber von der KI geführt");
            Pruefe.WirftMitMeldung(() => Speicherung.Laden(Mit(false, true)), $"{name} soll das Haus des Spielers sein, wird aber von der KI geführt");
            // Gegenprobe: Gültige Stände laden in jeder Lage bis zum Ende des Setzens
            StartreihenfolgeTests.Auswuerfeln(sim.Wirtschaft);
            Pruefe.Gleich("Haus Kranich", Speicherung.Laden(Speicherung.Speichern(sim, sim.Wirtschaft.Konten[0]), kennung: "rechner-2").Spieler!.Inhaber);
            StartreihenfolgeTests.Aussetzen(sim.Wirtschaft, orte => orte[orte.Count / 2]);
            Pruefe.Gleich("Haus Kranich", Speicherung.Laden(Speicherung.Speichern(sim, sim.Wirtschaft.Konten[0]), kennung: "rechner-2").Spieler!.Inhaber);
        }),

        ("Mehrere Menschen: Die Prüfsumme merkt, wenn nur ein Rechner die Regel „endet ohne Menschen“ eingeschaltet hat – sonst bleibt sie, wie sie war", () =>
        {
            var (a, b) = (OhneKarte(2, endet: false), OhneKarte(2, endet: false));
            var vorher = Zustandspruefsumme.Berechnen(a);
            Pruefe.Gleich(vorher, Zustandspruefsumme.Berechnen(b));
            b.EndetOhneMenschen = true;
            Pruefe.Wahr(Zustandspruefsumme.Berechnen(b) != vorher, "die Regel fehlt in der Prüfsumme");
            Pruefe.Gleich(Zustandspruefsumme.Berechnen(b), Zustandspruefsumme.Berechnen(Speicherung.Laden(Speicherung.Speichern(b)).Simulation));
            a.EndetOhneMenschen = true;
            Pruefe.Gleich(Zustandspruefsumme.Berechnen(a), Zustandspruefsumme.Berechnen(b));
            a.EndetOhneMenschen = false;
            Pruefe.Gleich(vorher, Zustandspruefsumme.Berechnen(a));
        }),

        ("Mehrspieler: Von außen lässt sich an Häusern, Betrieben, Karren, Arbeitern und Uhr nichts setzen – das geht nur mit Befehlen", () =>
        {
            const System.Reflection.BindingFlags alle = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly;
            var offen = new[] { typeof(Stadtwirtschaft), typeof(Konto), typeof(Betrieb), typeof(Karren), typeof(Arbeiter), typeof(Markt), typeof(Marktstand), typeof(Spielzeit) }.SelectMany(t =>
                t.GetProperties(alle).Where(e => e.SetMethod is { IsPublic: true } set && !set.ReturnParameter.GetRequiredCustomModifiers().Any(m => m.Name == "IsExternalInit")).Select(e => $"{t.Name}.{e.Name}")
                    .Concat(t.GetMethods(alle).Where(m => m.ReturnType == typeof(void) && !m.IsSpecialName).Select(m => $"{t.Name}.{m.Name}()")));
            // KarteSetzen geht nur einmal, gleich nach dem Erzeugen (auch tools/Kartenbau baut so eine leere Stadt)
            Pruefe.Gleich("Stadtwirtschaft.KarteSetzen()", string.Join(", ", offen));
            foreach (var (typ, name) in new[] { (typeof(Stadtwirtschaft), "KiAnmelden"), (typeof(Stadtwirtschaft), "BetriebEroeffnen"), (typeof(Betrieb), "KarrenKaufen") })
                Pruefe.Gleich(null, typ.GetMethod(name, alle), $"{typ.Name}.{name} ist öffentlich");
        }),
    };
}
