using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Wirtschaft;
using static MarktbuchungTests;

/// <summary>
/// Der Heumarkt in Köln seit dem 27.12.2026 (HM-10 bis HM-12): westlich der Rheingasse, Karren durch Salzgasse und Filzengraben, der Malzbüchel nur zu Fuß, dazwischen und dem Rhein
/// gewöhnliche Bauplätze, die Mauer an beiden Rheinenden bis x = 57.
/// </summary>
static class HeumarktLageTests
{
    static readonly Lazy<Stadtkarte> Koeln = new(() => Stadtkarte.AusDatei(Datenpfad.Karte("koeln")));

    static Kartenweg Weg(string name) => Koeln.Value.Wege.Single(w => w.Name == name);

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Heumarkt: Er liegt westlich der Rheingasse, angeschlossen nur im Norden und Süden mit dem Stellplatz der Vorlage, ohne Befund", () =>
        {
            var r = Marktring.Fuer(Koeln.Value)!;
            Pruefe.Gleich((16.0, 97.5), (r.Platz.Punkt[0], r.Platz.Punkt[1]));
            Pruefe.Gleich("nord Salzgasse, sued Filzengraben", string.Join(", ", r.Anschluesse.Select(a => $"{a.Seite} {a.Weg}")));
            for (var a = 0; a < 2; a++)
            {
                Pruefe.Wahr(r.Anschluesse[a] is { Stellplatz: null, Schwenk: null, EngeStrasseBis: null }, "eigene Bahnen statt der Vorlage");
                Pruefe.Ungefaehr(16, r.Tiefe(a), 1e-9);
                Pruefe.Ungefaehr(17.12, r.Stellplatz(a).Hinein.Laenge, 0.02);
                Pruefe.Ungefaehr(18.31, r.Stellplatz(a).Hinaus.Laenge, 0.02);
            }
            Pruefe.Gleich("", string.Join(" | ", Marktring.Pruefen(Koeln.Value, r.Platz).Select(b => b.Text)));
            Pruefe.Wahr(r.Platz.Punkt[0] + r.HalbQuer < 37 - Weg("Rheingasse").BreiteWirksam / 2, "Der Platz reicht in die Rheingasse");
        }),

        ("Heumarkt: Die Rheingasse läuft durch, Karren fahren nicht durch den Malzbüchel", () =>
        {
            var rhein = Weg("Rheingasse").Linie;
            Pruefe.Gleich((37.0, -150.0, 37.0, 150.0), (rhein[0][0], rhein[0][1], rhein[^1][0], rhein[^1][1]));
            Pruefe.Gleich(Wegklasse.Gasse, Weg("Malzbüchel").Klasse);
            Pruefe.Gleich((Wegklasse.Gasse, 37.0, 34.0), (Weg("Malzbüchel Ost").Klasse, Weg("Malzbüchel Ost").Linie[0][0], Weg("Malzbüchel Ost").Linie[^1][0]), "zu Fuß von der Rheingasse");
            Pruefe.Wahr(Koeln.Value.Wege.All(w => w.Name != "Rheingasse Süd"), "Rheingasse Süd gibt es noch");
        }),

        ("Heumarkt: Schänke an der Rheingasse in Köln – gebuchte Fahrt durch Bayenstraße und Salzgasse, Anfrage 10:00: an 11:11, ab 11:31, daheim 12:44", () =>
        {
            var (sim, w, k) = Stadt(10);
            w.KarrenAutomatisch = true;
            var karren = Haus(w, k, Schaenke).Karren[0];
            sim.Tick();
            var b = w.BuchungVon(karren)!;
            Pruefe.Gleich("an 11:11, ab 11:31, daheim 12:44", Zeiten(b));
            var namen = w.WegDerBuchung(b, false)!.Stuecke.Where(s => s.Weg >= 0).Select(s => w.Karte!.Wege[s.Weg].Name).Distinct();
            Pruefe.Gleich("Rheingasse, Bayenstraße, Salzgasse", string.Join(", ", namen));
            MarktbuchungTests.Durch(sim, b.Daheim!.Value);
            Pruefe.Wahr(!ReferenceEquals(w.BuchungVon(karren), b), "die Buchung ist erledigt");
        }),

        ("Heumarkt: Zwischen Rheingasse und Rhein liegen gewöhnliche Bauplätze, hinter der Mauer; das Ufer bleibt bei x = 60", () =>
        {
            foreach (var z in new[] { 60.0, 97.5, 120 })
                Pruefe.Wahr(Koeln.Value.Bauzonen.Any(b => b.Enthaelt(43, z)), $"kein Bauland bei 43/{z}");
            var mauer = Koeln.Value.Mauern.Single(m => m.Name == "Stadtmauer").Linie;
            Pruefe.Gleich((57.0, 57.0), (mauer[0][0], mauer[^1][0]));
        }),

        ("Heumarkt: Wo sich Pferdewagen auf dem Weg zum Platz begegnen, sind die Straßen 5 m breit", () =>
        {
            foreach (var name in new[] { "Salzgasse", "Filzengraben", "Bayenstraße", "Kartäuserwall", "Rheingasse" })
                Pruefe.Wahr(Weg(name).BreiteWirksam >= 5, $"{name}: {Weg(name).BreiteWirksam} m");
        }),
    };
}
