using Reichsgilde.Core;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Mehrere menschliche Spieler im Rechenkern (docs/entwuerfe/mehrspieler-plan-2712.md): eindeutige Hausnamen (0.7),
/// die Einwohner nach jedem Befehl (0.2).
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
    };
}
