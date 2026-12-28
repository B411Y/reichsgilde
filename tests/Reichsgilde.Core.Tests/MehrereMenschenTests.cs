using Reichsgilde.Core;
using Reichsgilde.Core.Entwickler;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

/// <summary>
/// Mehrere menschliche Spieler im Rechenkern (docs/entwuerfe/mehrspieler-plan-2712.md): eindeutige Hausnamen (0.7),
/// die Einwohner nach jedem Befehl (0.2), das Spielende je Haus (0.6).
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
    };
}
