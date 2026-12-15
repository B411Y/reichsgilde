using Reichsgilde;
using Reichsgilde.Core.Gefahren;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Mehrspieler;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Zeit;
using static Reichsgilde.Loeschablauf.Arbeit;

static class LoeschablaufTests
{
    private static Loeschablauf Beispiel(int n, int traeger = 0, double takt = 2)
    {
        var daten = new EimerketteDaten { AufbauMinuten = 19, AbbauMinuten = 6, SchwallSekunden = takt,
            TempoVoll = 1, TempoLeer = 2, UmlaufSekunden = 4, AbstandMin = 0.8, AbstandMax = 1.2 };
        var paare = Enumerable.Range(0, n).Select(i => new Kettenplatz(new(i, n == 1 ? 0 : -0.6), new(i, n == 1 ? 0 : 0.6))).ToArray();
        Kartenort[] weg = traeger == 0 ? [new(0, 0), new(n - 1, 0)] : [new(-10, -6), new(-10, 0), new(n - 1, 0)];
        var quelle = new Wasserquelle(Wasserquellenart.Ufer, "Rhein", 0, weg[0]);
        return new(new("Haus", 30, 600, Loeschphase.Aufbau, quelle, weg, paare, traeger,
            traeger == 0 ? takt : 28.0 / traeger, 0), daten);
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Löschbild: versetzte Reihen behalten Breite und Anschlüsse, Uferplätze unterscheiden sich", () =>
        {
            foreach (var n in new[] { 1, 2, 3, 10, 25 })
            {
                var a = Beispiel(n, 4);
                for (int i = 0; i < a.Fest; i++)
                {
                    var p = a.Reihenpunkt(i);
                    Pruefe.Gleich(a.Platz(i).Z, p.Z);
                    if (i % n == 0 || i % n == n - 1) Pruefe.Gleich(a.Platz(i), p);
                    else Pruefe.Ungefaehr(0.4, Math.Abs(a.Reihenpunkt(a.Fest - 1 - i).X - p.X), 1e-7);
                    if (i % n > 0) Pruefe.Wahr(p.Abstand(a.Reihenpunkt(i - 1)) is >= 0.799999 and <= 1.200001,
                        "Abstand zwischen Gebern");
                }
            }
            Pruefe.Wahr(Enumerable.Range(0, 4).Select(Loeschablauf.Uferplatz).SequenceEqual(new[] { 0, 1, -1, 2 }),
                "vom Schöpfplatz abwechselnd nach beiden Seiten");
        }),
        ("Löschbild: Voll- und Leerreihe in Gegenrichtung, Träger bis zum Knick und Anschluss", () =>
        {
            var a = Beispiel(25, 4);
            Pruefe.Gleich(54, a.Anzahl);
            Pruefe.Wahr(a.Besetzung().Order().SequenceEqual(Enumerable.Range(0, 54)), "alle genau einmal");
            Pruefe.Gleich(24, a.Besetzung().First());
            for (int i = 0; i < 25; i++)
            {
                Pruefe.Gleich(a.Plan.Plaetze[i].Voll, a.Platz(i));
                Pruefe.Gleich(a.Plan.Plaetze[i].Leer, a.Platz(49 - i));
            }
            Pruefe.Gleich(new Kartenort(-10, 0), a.Laufweg[1]);
            Pruefe.Gleich(new Kartenort(0, 0), a.Laufweg[^1]);
            Pruefe.Gleich(a.Plan.Quelle.Ort, a.Platz(53));
            Pruefe.Gleich(Fuellen, a.AmPlatz(50, 0).Art);
            Pruefe.Gleich(Tragen, a.AmPlatz(50, 10).Art);
            Pruefe.Gleich(12, a.AmPlatz(0, 17.1).Lieferung);
            Pruefe.Gleich(Rueckweg, a.AmPlatz(50, 22).Art);
            Pruefe.Wahr(!a.AmPlatz(50, 22).MitEimer, "erster Rückweg vor der Leerreihe");
            Pruefe.Gleich(0, a.AmPlatz(51, 29).Lieferung);
            Pruefe.Ungefaehr(42, a.Schwall(12), 1e-8);
            Pruefe.Ungefaehr(7, a.Schwall(13) - a.Schwall(12), 1e-8);
        }),
        ("Löschbild: eine Hand je Eimer, Übergabe nach einem halben Takt, Leergut erst nach Ausguss", () =>
        {
            foreach (var a in new[] { Beispiel(2), Beispiel(15, takt: 3), Beispiel(25), Beispiel(25, 4), Beispiel(1, 2) })
            {
                for (int bild = -(int)(24 * a.Aufbau); bild < 24 * 120; bild++)
                {
                    var t = bild / 24.0;
                    var belegt = new HashSet<int>();
                    for (int i = 0; i < a.Anzahl; i++)
                    {
                        var p = a.AmPlatz(i, t);
                        if (!p.MitEimer) continue;
                        if (p.Art == Fuellen) Pruefe.Wahr(p.Lieferung >= a.Vorrat, "Vorrat wird mitgebracht");
                        Pruefe.Wahr(p.Anteil is >= 0 and <= 1, "gültige Pose");
                        Pruefe.Wahr(belegt.Add(p.Lieferung), "kein doppelter Besitzer");
                        if (p.Art == Rueckgabe) Pruefe.Wahr(t > a.Schwall(p.Lieferung), "erst leeren");
                    }
                }
            }
            var b = Beispiel(15, takt: 3);
            Pruefe.Gleich(1, b.AmPlatz(12, -1).Lieferung);
            Pruefe.Gleich(1, b.AmPlatz(13, 0).Lieferung);
            Pruefe.Gleich(1, b.AmPlatz(14, 3).Lieferung);
            Pruefe.Gleich(1, b.AmPlatz(15, 4.3).Lieferung);
            Pruefe.Gleich(3, Beispiel(1, 2).Anzahl);
        }),
        ("Löschbild: Leergut wartet bei ausbleibendem Nachschub und läuft in Reihenfolge zurück", () =>
        {
            var a = Beispiel(25, 4);
            Pruefe.Gleich(0, a.Leergut(25.79));
            Pruefe.Gleich(0, a.Leergut(25.8));
            Pruefe.Gleich(1, a.Leergut(27.81));
            Pruefe.Gleich(3, a.Leergut(32));
            Pruefe.Gleich(2, a.Leergut(32.8));
            for (var j = 0; j < 20; j++)
            {
                var t = a.Abholzeit(j) + 0.01;
                Pruefe.Gleich(1, Enumerable.Range(a.Fest, 4).Count(i =>
                    a.AmPlatz(i, t) is { Art: Rueckweg } p && p.Lieferung == j));
            }
        }),
        ("Löschbild: Aufbau, Pause, Abbau und Zoom ohne Zeitversatz", () =>
        {
            var a = Beispiel(12);
            Pruefe.Gleich(Loeschphase.Aufbau, a.Phase(a.Sekunden(48.9)));
            Pruefe.Gleich(Loeschphase.Loeschen, a.Phase(a.Sekunden(49)));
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
