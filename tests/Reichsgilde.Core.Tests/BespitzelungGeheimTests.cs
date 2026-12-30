using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Glaube;
using Reichsgilde.Core.Ki;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

static class BespitzelungGeheimTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("KI beauftragt einen Spitzel auf ein Haus vertraulich", () => Computer(false));
        yield return ("KI beauftragt einen Spitzel auf einen Ratsherrn vertraulich", () => Computer(true));
        yield return ("Zwei Spielerhäuser erhalten nur ihre eigenen Spitzelantworten", Spieler);
        yield return ("Das Ziel erfährt erst am Gerichtstag von der Beobachtung", Gerichtstag);
    }

    static void Computer(bool rat)
    {
        // Aufbau und Startwert wie KiSpitzelTests.
        var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = 1400 },
            wirtschaftsdaten: GeheimnisTests.DatenMit());
        var w = sim.Wirtschaft!;
        Konto Haus(string name, int geld)
        {
            var k = w.KontoEroeffnen(name, startvermoegen: geld);
            var f = w.Familien.Gruenden(k, Volk.Mensch, Geschlecht.Mann, alter: 30, glaube: Konfession.Katholisch);
            f.Oberhaupt.ZuegeLeeren();
            f.Oberhaupt.ZugHinzufuegen(w.Daten.Charakterzuege!.Zug("Geduldig")!);
            return k;
        }
        var ziel = Haus("Haus Ziel", 80_000);
        ziel.Stand = 1;
        var ki = Haus("Haus Lauscher", 20_000);
        ki.Aktionspunkte.Setzen(12);
        for (var i = 1; i <= (rat ? 1 : 2); i++)
            w.BetriebEroeffnen($"Schmiede {ki.Inhaber} {i}", Betriebsart.Schmiede, ki, startkarren: "");
        w.KiAnmelden(ki, Partieaufbau.ProfilFuer(KiCharakter.Ausgewogen) with { MaxBetriebe = 0 });
        var ordnung = Meldungsordnung.AusJson(File.ReadAllText(Path.Combine(
            Path.GetDirectoryName(Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft())))!, "game", "daten", "meldungen.json")));
        var funde = new List<Meldung>();
        var verborgen = true;
        w.Gemeldet += m =>
        {
            if (!m.Text.StartsWith("Haus Lauscher: setzt einen Spitzel auf ", StringComparison.Ordinal)) return;
            funde.Add(m);
            verborgen &= ordnung.Einstufen(w, ziel, m.Text, m).Verwerfen
                && !w.Rivalen.Single(r => r.Konto == ki).OeffentlicheEntscheidungen.Contains(m.Text);
        };
        var ende = sim.Zeit.Jahr + (rat ? 4 : 1);
        while (sim.Zeit.Jahr < ende && funde.Count == 0) sim.Tick();
        Pruefe.Wahr(verborgen && funde.Count > 0, "Auftrag live vor Ziel und im Rivalenbericht verborgen");
        var spieler = w.KontoEroeffnen("Haus Dritter", startvermoegen: 1000);
        foreach (var m in funde)
        {
            Pruefe.Wahr(m.Text.Contains(rat ? "seine Stimme fehlt" : "auf Haus Ziel an"), "Richtiges Ziel");
            Pruefe.Wahr(m.Vertraulich && w.HausVon(m) == ki, "Auftraggeber hinterlegt");
            Pruefe.Wahr(!ordnung.Einstufen(w, ki, m.Text, m).Verwerfen, "Auftraggeber sieht seinen Zug");
            Pruefe.Wahr(ordnung.Einstufen(w, spieler, m.Text, m).Verwerfen, "Drittes Haus sieht nichts");
        }
    }

    static Simulation ZweiSpieler()
    {
        var daten = Wirtschaftsdaten.AusJson(Datenpfad.OhneAktionspunkte());
        var berufe = Startaufstellung.Berufe(daten);
        var menschen = new[] { new Spielerhaus("Kranich", Beruf: berufe[0], Kennung: "eins"),
            new Spielerhaus("Falkner", Beruf: berufe[1], Kennung: "zwei") };
        return Partieaufbau.Erstellen(Partieeinstellungen.Standard with { Zufallsstartwert = 7, Siegbedingung = Siegbedingung.Endlos },
            daten, new NeuePartie(Startvermoegen: 50000, Rivalen: 0, Menschen: menschen)).Simulation;
    }

    static void Spieler()
    {
        var sim = ZweiSpieler();
        var w = sim.Wirtschaft!;
        var a = sim.Menschen[0].Konto;
        var b = sim.Menschen[1].Konto;
        var rat = w.Rat.Ratsherren[0];
        var meldungen = new List<Meldung>();
        w.Gemeldet += meldungen.Add;
        var antwortA = new List<Befehlsergebnis>();
        var antwortB = new List<Befehlsergebnis>();
        sim.Bote.Einreihen(a, new SpitzelAnsetzen(b.Inhaber), antwortA.Add);
        sim.Bote.Einreihen(b, new SpitzelAnsetzen(rat.Kennung), antwortB.Add);
        Pruefe.Wahr(antwortA.Single().Erfolg && antwortA.Single().Meldung.Contains(b.Inhaber), "Hausauftrag");
        Pruefe.Wahr(antwortB.Single().Erfolg && antwortB.Single().Meldung.Contains(rat.Name), "Ratsauftrag");
        Pruefe.Wahr(!meldungen.Any(m => m.Text.Contains("Spitzel")), "Keine zusätzliche Stadtmeldung");
    }

    static void Gerichtstag()
    {
        var sim = ZweiSpieler();
        var w = sim.Wirtschaft!;
        var a = sim.Menschen[0].Konto;
        var b = sim.Menschen[1].Konto;
        Pruefe.Wahr(w.Ausfuehren(a, new SpitzelAnsetzen(b.Inhaber)).Erfolg, "Auftrag");
        Pruefe.Wahr(!w.Justiz.WurdeBeobachtet(b), "Kein vorzeitiger Hinweis");
        w.Justiz.Gerichtstag();
        Pruefe.Wahr(w.Justiz.WurdeBeobachtet(b), "Hinweis im Gerichtssaal");
        Pruefe.Wahr(w.Justiz.LetzterGerichtstagFuer(a).Any(z => z.StartsWith("Der Spitzel von ")), "Eigener Bericht");
        Pruefe.Wahr(!w.Justiz.LetzterGerichtstagFuer(b).Any(z => z.StartsWith("Der Spitzel von ")), "Ziel sieht keinen Bericht");
    }
}
