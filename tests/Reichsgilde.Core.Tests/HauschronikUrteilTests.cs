using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Justiz;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Hauschronik, Urteile (Nutzer 14.12.2026, „C1 Empfehlung“): Ein Schuldspruch des Stadtgerichts gegen ein Haus bleibt als eigener Eintrag
/// „Urteil“ in dessen Chronik, öffentlich wie die Meldung; ein Freispruch nicht. Aufbau wie in <c>GerichtTests</c>, aber mit Familie.
/// </summary>
static class HauschronikUrteilTests
{
    /// <summary>Wie die echten Daten, aber der Spitzel findet jede Spur – so hängen die Tests nicht am Zufall.</summary>
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() =>
        Wirtschaftsdaten.AusJson(Datenpfad.OhneAktionspunkte(File.ReadAllText(Datenpfad.Wirtschaft()).Replace("\"spitzelChance\": 0.5", "\"spitzelChance\": 1.0"))));

    /// <summary>Kläger und Täter (mit Familie); der Täter besticht <paramref name="bestechungen"/> Ratsherren ohne Amt, der Spitzel findet es, das Jahr endet, Anklage.</summary>
    static (Simulation Sim, Stadtwirtschaft W, Konto Klaeger, Konto Taeter, Familie F) Angeklagt(int bestechungen, double betrag)
    {
        var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = 1400 }, wirtschaftsdaten: Daten.Value);
        var w = sim.Wirtschaft!;
        var klaeger = Haus(w, "Familie Klage");
        var taeter = Haus(w, "Familie Tat");
        var f = w.Familien.Gruenden(taeter, Volk.Mensch, Geschlecht.Mann, alter: 30);
        var nachruecker = w.Rat.Ratsherren.Where(r => w.Rat.Aemter.All(a => a.Ratsherr != r)).ToList();
        for (var i = 0; i < bestechungen; i++)
            Pruefe.Wahr(w.Ausfuehren(taeter, new Schenken(nachruecker[i % nachruecker.Count].Name, betrag)).Erfolg, "Geschenk");
        Pruefe.Wahr(w.Ausfuehren(klaeger, new SpitzelAnsetzen(taeter.Inhaber)).Erfolg, "Spitzel");
        JahrBeenden(sim);
        Pruefe.Wahr(w.Ausfuehren(klaeger, new Anklagen(taeter.Inhaber)).Erfolg, "Anklage");
        return (sim, w, klaeger, taeter, f);
    }

    static Konto Haus(Stadtwirtschaft w, string name)
    {
        var k = w.KontoEroeffnen(name, startvermoegen: 1_000_000);
        Pruefe.Wahr(w.Ausfuehren(Wohnhaushilfe.MitWohnhaus(w, k), new StandErwerben()).Erfolg, "Aufstieg fehlgeschlagen");
        k.Schaden(k.Vermoegen - 50_000);
        return k;
    }

    static void JahrBeenden(Simulation sim)
    {
        var jahr = sim.Zeit.Jahr;
        while (sim.Zeit.Jahr == jahr) sim.Tick();
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Hauschronik: Ein Schuldspruch steht als Urteil in der Chronik des Hauses – mit Jahr, Oberhaupt, Anklagepunkt und Strafe, für jeden sichtbar, und bleibt beim Speichern", () =>
        {
            var (sim, w, klaeger, taeter, f) = Angeklagt(2, 400);
            Pruefe.Wahr(Stadtgericht.IstSchuldig(w.Justiz.Prognose(w.Justiz.VerfahrenGegen(klaeger, taeter)!)), "Prognose: schuldig");
            Pruefe.Gleich(0, f.Hauschronik.Count(e => e.Art == Chronikart.Urteil)); // Gegenprobe: vor dem Gerichtstag nichts
            var jahr = sim.Zeit.Jahr;
            JahrBeenden(sim);

            Pruefe.Wahr(w.Justiz.LetzteUrteile.Single().Schuldig, "Schuldspruch erwartet");
            var e = f.Hauschronik.Single(x => x.Art == Chronikart.Urteil);
            Pruefe.Gleich(jahr + 1, e.Jahr); // der Gerichtstag liegt am Jahreswechsel: Die Uhr steht schon im neuen Jahr (wie der Amtsverlust daraus)
            Pruefe.Gleich(f.Oberhaupt.Nummer, e.Person);
            Pruefe.Wahr(!e.Vertraulich, "ein Urteil ist öffentlich");
            Pruefe.Wahr(e.Text.StartsWith("Das Stadtgericht verurteilt Familie Tat wegen Bestechung: Buße "), e.Text);
            Pruefe.Wahr(w.Familien.Chronik(f, klaeger).Any(x => x.Art == Chronikart.Urteil), "das fremde Haus sieht das Urteil");
            Pruefe.Gleich(0, w.Familien.Von(klaeger)?.Hauschronik.Count(x => x.Art == Chronikart.Urteil) ?? 0); // der Kläger bekommt keinen Eintrag
            Pruefe.Gleich(2, Familienbuch.ChronikWichtigkeit(Chronikart.Urteil)); // wie ein Geheimnis: vor Brand und Entscheidung, nach Heirat und Amt

            var (kopie, _) = Speicherung.Laden(Speicherung.Speichern(sim, taeter));
            var g = kopie.Wirtschaft!.Familien.Von(kopie.Wirtschaft.Konten.Single(k => k.Inhaber == "Familie Tat"))!;
            Pruefe.Gleich(e.Text, g.Hauschronik.Single(x => x.Art == Chronikart.Urteil).Text);
        }),

        ("Hauschronik: Ein Freispruch kommt nicht in die Chronik", () =>
        {
            var (sim, w, klaeger, taeter, f) = Angeklagt(2, 200);
            var v = w.Justiz.VerfahrenGegen(klaeger, taeter)!;
            // Wie in GerichtTests „Freispruch“: Die ersten zwei Richter so beschenken, dass sie freisprechen.
            foreach (var r in v.Richter.Take(2))
            {
                var fehlt = 12 + w.Rat.Meinung(r.Ratsherr!, klaeger) - w.Rat.Meinung(r.Ratsherr!, taeter);
                if (fehlt > 0) w.Ausfuehren(taeter, new Schenken(r.Ratsherr!.Name, Math.Ceiling(fehlt / w.Rat.GunstJeGulden(r.Ratsherr!, taeter))));
            }
            Pruefe.Wahr(!Stadtgericht.IstSchuldig(w.Justiz.Prognose(v)), "Prognose sollte Freispruch sein");
            JahrBeenden(sim);
            Pruefe.Wahr(!w.Justiz.LetzteUrteile.Single().Schuldig, "Freispruch erwartet");
            Pruefe.Gleich(0, f.Hauschronik.Count(x => x.Art == Chronikart.Urteil));
        }),
    };
}
