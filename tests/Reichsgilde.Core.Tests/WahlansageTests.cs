using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Politik;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Ansage des Haushofmeisters nach einer Wahl im Rat (<c>KlangAnsagenErkennung.Wahlergebnis</c>, hier mitübersetzt): Der Kern hält die Sitzung am
/// Jahresende in einem Zug ab. Die Oberfläche sieht darum nie eine laufende Sitzung, sondern nur die abgehaltenen Punkte in
/// <see cref="Stadtrat.LetzteRatssitzung"/> – aus ihnen muss sich Sieg oder Niederlage des eigenen Hauses ergeben.
/// </summary>
static class WahlansageTests
{
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusJson(Datenpfad.OhneAktionspunkte()));

    static Konto Buerger(Stadtwirtschaft w, string name)
    {
        var k = w.KontoEroeffnen(name, startvermoegen: 1_000_000);
        StadtkasseTests.Ok(w, Wohnhaushilfe.MitWohnhaus(w, k), new StandErwerben());
        return k;
    }

    /// <summary>
    /// Zwei Häuser stehen zur Wahl um den Zöllner: „Beschenkt“ (jeder Ratsherr bekommt ein Geschenk) und „Ohne Geschenk“ – als Bewerber oder, mit
    /// <paramref name="amtsinhaber"/>, eines davon als bisheriger Zöllner. Ein drittes Haus sitzt im Rat und beantragt ein Fest. Dann läuft das Jahr zu
    /// Ende. Nach jeder Minute – nur dann kommt die Oberfläche dran – darf keine Sitzung laufen.
    /// </summary>
    static (Konto Beschenkt, Konto Ohne, Konto Zuschauer, IReadOnlyList<Sitzungspunkt> Punkte) Jahresende(string? amtsinhaber = null)
    {
        var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = 7 }, wirtschaftsdaten: Daten.Value);
        var w = sim.Wirtschaft!;
        var zuschauer = StadtkasseTests.Haus(w, "Zuschauer", 50_000);
        StadtkasseTests.Sitz(w, "Marktmeister", zuschauer);
        StadtkasseTests.KasseAuf(w, 9_000);
        StadtkasseTests.Ok(w, zuschauer, new FestBeantragen());
        var (beschenkt, ohne) = (Buerger(w, "Beschenkt"), Buerger(w, "Ohne Geschenk"));
        foreach (var k in new[] { beschenkt, ohne })
            if (k.Inhaber == amtsinhaber) StadtkasseTests.Sitz(w, "Zöllner", k);
            else StadtkasseTests.Ok(w, k, new AmtBewerben("Zöllner"));
        foreach (var r in w.Rat.Ratsherren) StadtkasseTests.Ok(w, beschenkt, new Schenken(r.Name, 1000));
        Pruefe.Wahr(w.Rat.Sitzungsvorschau().All(p => KlangAnsagenErkennung.Wahlergebnis(p, beschenkt) is null), "Vorschau ohne Ergebnis: keine Ansage");

        var jahr = sim.Zeit.Jahr;
        while (sim.Zeit.Jahr == jahr)
        {
            sim.Tick();
            Pruefe.Wahr(sim.Ratssitzung is null, "zwischen zwei Minuten läuft nie eine Sitzung – die Ansage darf nicht darauf warten");
        }
        var letzte = w.Rat.LetzteRatssitzung!;
        Pruefe.Gleich(jahr, letzte.Jahr);
        Pruefe.Wahr(letzte.Abgehalten.Any(p => p.Thema == Sitzungsthema.Fest) && letzte.Abgehalten.Any(p => p.Thema == Sitzungsthema.Wahl), "ein Antrag und eine Wahl");
        Pruefe.Gleich("Zöllner", w.Rat.AmtVon(beschenkt)?.Name, "Sieger");
        Pruefe.Wahr(w.Rat.AmtVon(ohne) is null, "der andere hat kein Amt");
        return (beschenkt, ohne, zuschauer, letzte.Abgehalten);
    }

    /// <summary>Alle Ansagen zu den Punkten der Sitzung für dieses Haus.</summary>
    static string Ansagen(IReadOnlyList<Sitzungspunkt> punkte, Konto haus) =>
        string.Join(", ", punkte.Select(p => KlangAnsagenErkennung.Wahlergebnis(p, haus)).OfType<string>());

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Wahlansage: Nach der Sitzung am Jahresende sagt der Haushofmeister dem gewählten Bewerber einmal den Sieg an, dem unterlegenen einmal die " +
         "Niederlage, einem Haus ohne Bewerbung nichts", () =>
        {
            var (beschenkt, ohne, zuschauer, punkte) = Jahresende();
            Pruefe.Gleich(KlangAnsagenErkennung.Id.WahlGewonnen, Ansagen(punkte, beschenkt));
            Pruefe.Gleich(KlangAnsagenErkennung.Id.WahlVerloren, Ansagen(punkte, ohne));
            Pruefe.Gleich("", Ansagen(punkte, zuschauer));
        }),

        ("Wahlansage: Der bisherige Amtsinhaber hört ebenso, ob er im Amt bleibt oder abgewählt ist", () =>
        {
            var bleibt = Jahresende(amtsinhaber: "Beschenkt");
            Pruefe.Gleich(KlangAnsagenErkennung.Id.WahlGewonnen, Ansagen(bleibt.Punkte, bleibt.Beschenkt));
            var abgewaehlt = Jahresende(amtsinhaber: "Ohne Geschenk");
            Pruefe.Gleich(KlangAnsagenErkennung.Id.WahlVerloren, Ansagen(abgewaehlt.Punkte, abgewaehlt.Ohne));
        }),

        // Die Verdrahtung steht in der Hauptszene, und Godot läuft in den Tests nicht: Geprüft wird ihr Quelltext
        ("Wahlansage: Die Hauptszene sagt das Ergebnis in der Wiedergabe am Jahresende an (nicht in einer laufenden Sitzung, die es nie gibt) und schweigt in einer Probepartie", () =>
        {
            var ansagen = UmzugKameraTests.Skript("Hauptszene.Ansagen.cs");
            var ergebnis = UmzugKameraTests.Methode(ansagen, "private void SitzungErgebnisAnsagen(Sitzungspunkt punkt)");
            var bedingung = ergebnis.Split('\n').TakeWhile(z => !z.Contains("KlangAnsagen.Wahlergebnis(")).Last();
            Pruefe.Wahr(bedingung.Contains("_wiedergabeJahresende") && !bedingung.Contains(".Ratssitzung"), "Bedingung der Ansage: " + bedingung.Trim());
            foreach (var kopf in new[] { "SitzungAnsagen(Ratssitzung sitzung)", "SitzungErgebnisAnsagen(Sitzungspunkt punkt)" })
                Pruefe.Wahr(UmzugKameraTests.Methode(ansagen, "private void " + kopf).Contains("if (!_probepartie && "), kopf + ": still in einer Probepartie");
            var sitzung = UmzugKameraTests.Skript("Hauptszene.Ratssitzung.cs");
            Pruefe.Wahr(UmzugKameraTests.Methode(sitzung, "private void RatssitzungBauen()").Contains("SitzungErgebnisAnsagen(punkt);"), "das gezeigte Ergebnis löst die Ansage aus");
            var pruefen = UmzugKameraTests.Methode(sitzung, "private void RatssitzungPruefen()");
            var (merkt, zeigt) = (pruefen.IndexOf("_wiedergabeJahresende = true;"), pruefen.IndexOf("WiederholungZeigen(gezeigt, gerade: true)"));
            Pruefe.Wahr(merkt >= 0 && zeigt > merkt, "die Wiedergabe am Jahresende ist gemerkt, bevor sie beginnt");
        }),
    };
}
