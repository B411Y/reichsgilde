using Reichsgilde;
using Reichsgilde.Core.Gefahren;
using Reichsgilde.Core.Kartenwerkstatt;
using Hub = Reichsgilde.Loeschablauf.Brunnenhub;

static class BodenreiheTests
{
    private static Loeschablauf Ablauf(int anzahl)
    {
        var daten = new EimerketteDaten { SchwallSekunden = 2, TempoLeer = 2.6, UmlaufSekunden = 4,
            PlaetzeJeReihe = 25, TraegerMin = 2, TraegerMax = 4 };
        var orte = Enumerable.Range(0, anzahl).Select(i => new Kartenort(0, i * 1.4)).ToArray();
        var p = new Loeschplan(new(Wasserquellenart.Marktbrunnen, "Markt", 0, orte[0]), orte,
            orte.Select(o => new Kettenplatz(o, o)).ToArray(), orte[0].Abstand(orte[^1]), daten);
        return new(new("Haus", 30, 6000, Loeschphase.Aufbau, p.Quelle, p.Weg, p.Plaetze,
            p.Traeger, p.Lieferabstand, 0), daten);
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Bodenreihe: Entnahme und Rückkehr wechseln nur den eigenen Platz, auch rückwärts gelesen", () =>
        {
            foreach (var n in new[] { 1, 2, 15, 50, 100 })
            {
                var a = Ablauf(n);
                if (n <= 15) Pruefe.Gleich(3, a.Stellplaetze);
                int[] Belegt(double t) => Enumerable.Range(0, a.Vorrat(t)).Select(i => a.BelegterPlatz(t, i)).Order().ToArray();
                for (int j = 20; j >= 0; j--)
                {
                    var ab = a.Entnahme(j);
                    var an = a.Rueckgabe(j);
                    var platz = a.Stellplatz(j);
                    Pruefe.Wahr(Belegt(ab - 0.001).SequenceEqual(Belegt(ab).Append(platz).Distinct().Order()), "Entnahme");
                    Pruefe.Wahr(Belegt(an).SequenceEqual(Belegt(an - 0.001).Append(platz).Distinct().Order()), "Rückkehr");
                    Pruefe.Wahr(!Belegt(ab).Contains(platz) && !Belegt(an - 0.001).Contains(platz), "Platz bleibt frei");
                    if (a.Plan.Traeger > 0) Pruefe.Gleich(j, a.LaeuferLieferung(j % a.Plan.Traeger, an + 0.1));
                }
            }
        }),
        ("Bodenreihe: erst abgeben, dann den stehenden Bügel greifen, einhängen und loslassen", () =>
        {
            foreach (var n in new[] { 2, 15, 50 })
            {
                var a = Ablauf(n);
                Pruefe.Ungefaehr(0.48, a.Wechselphase(0.48 * 2 * a.Schritt), 1e-8);
                Pruefe.Ungefaehr(Hub.Nehmen, a.Wechselphase(a.Entnahme(0) - a.Uebernahme(0, 0)), 1e-8);
                Pruefe.Ungefaehr(Hub.WechselEnde, a.Wechselphase(a.Wechselzeit), 1e-8);
                Pruefe.Wahr(a.Wechselzeit < a.Plan.LieferabstandSekunden, "Zeit für die Winde");
                for (int i = 0; i < 500; i++)
                {
                    var u = a.Wechselphase(i / 100.0);
                    Pruefe.Wahr(u < a.Wechselphase((i + 1) / 100.0), "kein Rücksprung");
                    if (u >= Hub.Nehmen && u <= 1.15) Pruefe.Gleich(1f, Hub.Halten(u));
                }
            }
        })
    };
}
