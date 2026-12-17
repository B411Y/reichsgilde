using Reichsgilde;
using Reichsgilde.Core.Gefahren;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Mehrspieler;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Zeit;
using static Reichsgilde.Loeschablauf.Arbeit;

static class LoeschablaufTests
{
    private static Loeschablauf Beispiel(int n, int traeger = 1, double takt = 2)
    {
        var daten = new EimerketteDaten { AufbauMinuten = 60, AbbauMinuten = 6, SchwallSekunden = takt,
            PlaetzeJeReihe = 25, TempoVoll = 1, TempoLeer = 2, UmlaufSekunden = 4, AbstandMin = 0.8, AbstandMax = 1.2 };
        var orte = Enumerable.Range(0, n).Select(i => new Kettenplatz(new(i, 0), new(i, 0.9))).ToArray();
        Kartenort[] weg = [new(0, 0), new(n - 1, 0)];
        var quelle = new Wasserquelle(Wasserquellenart.Ufer, "Rhein", 0, weg[0]);
        return new(new("Haus", 30, 600, Loeschphase.Aufbau, quelle, weg, orte, traeger,
            Math.Max(2 * takt, (n + 3.0) / Math.Max(1, traeger)), 0), daten);
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Löschbild: eine Reihe von der Entnahme bis zur Wand, Läufer daneben", () =>
        {
            foreach (var n in new[] { 2, 3, 10, 25, 80 })
            {
                var a = Beispiel(n);
                Pruefe.Gleich(n, a.Fest);
                Pruefe.Gleich(a.Plan.Quelle.Ort, a.Platz(0));
                Pruefe.Gleich(a.Plan.Weg[^1], a.Platz(a.Schuetter));
                for (int i = 0; i < n; i++)
                {
                    Pruefe.Gleich(a.Plan.Plaetze[i].Voll, a.Platz(i));
                    Pruefe.Ungefaehr(0.9, a.Laufweg[i].Abstand(a.Platz(i)), 1e-8);
                    if (i > 0) Pruefe.Ungefaehr(1, a.Platz(i).Abstand(a.Platz(i - 1)), 1e-8);
                }
            }
        }),
        ("Löschbild: Besetzung und erste Lieferung ohne mitgebrachte volle Eimer", () =>
        {
            var a = Beispiel(25, 4);
            Pruefe.Gleich(29, a.Anzahl);
            Pruefe.Wahr(a.Besetzung().Order().SequenceEqual(Enumerable.Range(0, 29)), "alle genau einmal");
            Pruefe.Gleich(24, a.Besetzung().First());
            Pruefe.Gleich(new Kartenort(24, 0.9), a.Platz(25));
            Pruefe.Wahr(a.Besetzung().All(i => !a.AmPlatz(i, -26.21).MitEimer), "Anmarsch ohne Eimer");
            Pruefe.Gleich(Fuellen, a.AmPlatz(0, -26.2).Art);
            Pruefe.Gleich(Reichen, a.AmPlatz(1, -24.2).Art);
            Pruefe.Gleich(Schuetten, a.AmPlatz(24, -1.2).Art);
            Pruefe.Gleich(Rueckweg, a.AmPlatz(25, 0.8).Art);
            Pruefe.Gleich(AmWasser, a.AmPlatz(25, 12.81).Art);
            Pruefe.Gleich(Hinweg, a.AmPlatz(25, 14.81).Art);
            Pruefe.Wahr(!a.AmPlatz(25, 15).MitEimer, "mit freien Händen zum Feuer");
            Pruefe.Ungefaehr(7, a.Schwall(13) - a.Schwall(12), 1e-8);
        }),
        ("Löschbild: jeder Eimer genau einmal von der Quelle bis zum Rückweg", () =>
        {
            foreach (var a in new[] { Beispiel(2), Beispiel(15, takt: 3), Beispiel(25), Beispiel(25, 4), Beispiel(1, 0) })
            {
                for (int bild = -(int)(24 * a.Aufbau); bild < 24 * 120; bild++)
                {
                    var t = bild / 24.0;
                    var belegt = new HashSet<int>();
                    for (int i = 0; i < a.Anzahl; i++)
                    {
                        var p = a.AmPlatz(i, t);
                        if (!p.MitEimer) continue;
                        Pruefe.Wahr(p.Anteil is >= 0 and <= 1, "gültige Pose");
                        Pruefe.Wahr(belegt.Add(p.Lieferung), "kein doppelter Besitzer");
                        if (i >= a.Fest) Pruefe.Wahr(p.Art == Rueckweg && t > a.Schwall(p.Lieferung), "nur leer laufen");
                        if (p.Art == Fuellen) Pruefe.Gleich(0, i);
                    }
                    for (int j = 0; j <= a.LetzterSchwall(t + a.Vorlauf); j++)
                        Pruefe.Gleich(t < a.Abholzeit(j) + a.Laufzeit - 1e-8, belegt.Contains(j));
                }
            }
        }),
        ("Löschbild: Leergut nach Ausguss reihum ohne Lücke am Schütter", () =>
        {
            var a = Beispiel(25, 4);
            for (var j = 0; j < 20; j++)
            {
                var t = a.Abholzeit(j);
                Pruefe.Gleich(j, a.AmPlatz(a.Schuetter, t - 0.001).Lieferung);
                Pruefe.Gleich(j, a.AmPlatz(a.Fest + j % 4, t).Lieferung);
                Pruefe.Gleich(1, Enumerable.Range(a.Fest, 4).Count(i =>
                    a.AmPlatz(i, t) is { Art: Rueckweg } p && p.Lieferung == j));
            }
        }),
        ("Löschbild: lange Reihe und Kern zählen dieselben Schwallzeiten", () =>
        {
            var (sim, spieler) = EimerketteTests.Partie();
            EimerketteTests.Blitz(sim, spieler, "haus");
            var blitz = sim.Wirtschaft!.Blitz;
            var plan = blitz.Einschlaege.Single().Kette!;
            var a = new Loeschablauf(blitz.Eimerketten.Single(), plan.Daten);
            Pruefe.Wahr(a.Reihe > plan.Daten.PlaetzeJeReihe, "lange Reihe");
            for (var m = 0; m < 180; m++)
                Pruefe.Gleich(plan.Eimer(m), Math.Max(0, 1 + a.LetzterSchwall(a.Sekunden(a.Plan.Start + m))));
            Pruefe.Wahr(Enumerable.Range(1, a.Schuetter - 1).Any(i =>
                Math.Abs(a.Griffdauer(i, 0) - a.Griffdauer(i, 1)) > 0.15 * a.Weitergabe), "wechselnder Takt");
            for (int i = 0; i < a.Schuetter; i++)
            {
                var wechsel = a.Uebernahme(i + 1, 0);
                var soll = -1.2 * a.Schritt - (a.Schuetter - 1 - i) * a.Weitergabe;
                Pruefe.Wahr(wechsel >= soll - 1e-8 && wechsel <= soll + 0.6 * a.Weitergabe + 1e-8, "begrenztes Zögern");
                if (i == 0 || i == a.Schuetter - 1) Pruefe.Ungefaehr(soll, wechsel, 1e-8);
                Pruefe.Gleich(0, a.AmPlatz(i, wechsel - 0.001).Lieferung);
                Pruefe.Wahr(a.AmPlatz(i + 1, wechsel).MitEimer && !a.AmPlatz(i, wechsel).MitEimer, "genau ein Besitzer");
            }
        }),
        ("Löschbild: zum Geber gehen, dann übernehmen und zum eigenen Platz zurückkehren", () =>
        {
            foreach (var a in new[] { Beispiel(2), Beispiel(15), Beispiel(25, 4), Beispiel(80) })
            for (int i = 1; i < a.Fest; i++)
            for (int j = 0; j < 8; j++)
            {
                var an = a.Uebernahme(i, j);
                if (a.Schwall(j) >= a.Ende)
                {
                    Pruefe.Wahr(!a.AmPlatz(i, an).MitEimer, "nach dem letzten Schwall keine weitere Lieferung");
                    continue;
                }
                var ab = an + a.Griffdauer(i, j);
                var weg = a.Abholen(i, j, 1.15);
                Pruefe.Wahr(weg.Los < weg.Dort && weg.Dort < an && an < weg.Wenden &&
                    weg.Wenden < weg.Zurueck && weg.Zurueck < ab, "erst ankommen, dann nehmen und weiterreichen");
                var vorher = a.AmPlatz(i - 1, an - 0.001);
                Pruefe.Wahr(!a.AmPlatz(i, weg.Dort).MitEimer && !a.AmPlatz(i, an - 0.001).MitEimer &&
                    vorher.MitEimer && vorher.Lieferung == j, "der Eimer bleibt bis zur Übergabe beim Geber");
                var danach = a.AmPlatz(i, an);
                Pruefe.Wahr(danach.MitEimer && danach.Lieferung == j && !a.AmPlatz(i - 1, an).MitEimer,
                    "genau beim Wechsel übernimmt der Empfänger");
                Pruefe.Wahr(a.AmPlatz(i, weg.Wenden).MitEimer, "erst mit dem Eimer wenden");
                Pruefe.Gleich(j, a.AmPlatz(i, weg.Wenden).Lieferung);
                Pruefe.Wahr(ab < a.Abholen(i, j + 1, 0.8).Los, "kein Überschneiden mit der nächsten Lieferung");
            }
        }),
        ("Löschbild: Aufbau, Pause, Abbau und Zoom ohne Zeitversatz", () =>
        {
            var a = Beispiel(12);
            Pruefe.Gleich(Loeschphase.Aufbau, a.Phase(a.Sekunden(89.9)));
            Pruefe.Gleich(Loeschphase.Loeschen, a.Phase(a.Sekunden(90)));
            Pruefe.Gleich(Schuetten, a.AmPlatz(a.Schuetter, 0).Art);
            var pose = a.AmPlatz(1, a.Sekunden(66.625));
            Pruefe.Wahr(!Loeschablauf.Fern(49.99f, false) && Loeschablauf.Fern(50, false) && !Loeschablauf.Fern(80, true), "50 außer Ego");
            Pruefe.Gleich(pose, a.AmPlatz(1, a.Sekunden(66.625)));
            Pruefe.Gleich(Loeschphase.Abbau, a.Phase(a.Sekunden(600)));
            Pruefe.Wahr(!a.AmPlatz(a.Schuetter, a.Ende + a.Abbau).MitEimer, "kein neuer Schwall");
        }),
        ("Löschbild: echter Spielstand mitten im Brand, dieselbe Pose und unveränderte Prüfsumme", () =>
        {
            var (sim, spieler) = EimerketteTests.Partie();
            EimerketteTests.Blitz(sim, spieler, "haus");
            var blitz = sim.Wirtschaft!.Blitz;
            var daten = blitz.Daten!.Eimerkette!;
            var start = blitz.Eimerketten.Single().Start;
            while (sim.Zeit.VergangeneMinuten < start + daten.AufbauMinuten + 4) sim.Tick();
            var (neu, _) = Speicherung.Laden(Speicherung.Speichern(sim, spieler, DateTime.UnixEpoch));
            var vorher = Zustandspruefsumme.Berechnen(neu);
            var a = new Loeschablauf(blitz.Eimerketten.Single(), daten);
            var b = new Loeschablauf(neu.Wirtschaft!.Blitz.Eimerketten.Single(), neu.Wirtschaft.Blitz.Daten!.Eimerkette!);
            var e = neu.Wirtschaft.Blitz.Einschlaege.Single();
            Pruefe.Wahr(Loeschablauf.Passt(b.Plan, e) && !Loeschablauf.Passt(b.Plan, e with { Minute = start + 1 }), "Brand-ID und Start");
            foreach (var i in a.Besetzung())
            {
                Pruefe.Gleich(a.Platz(i), b.Platz(i));
                Pruefe.Gleich(a.AmPlatz(i, a.Sekunden(sim.Zeit.VergangeneMinuten)), b.AmPlatz(i, b.Sekunden(neu.Zeit.VergangeneMinuten)));
            }
            Pruefe.Gleich(vorher, Zustandspruefsumme.Berechnen(neu));
        })
    };
}
