using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Politik;
using Reichsgilde.Core.Wirtschaft;

/// <summary>Code-Durchsicht Nr. 1652: In der Wiedergabe einer Wahl sitzt vor der Auszählung nicht schon der Sieger auf dem Amtsstuhl.</summary>
static class DurchsichtSitzungTests
{
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusJson(Datenpfad.OhneAktionspunkte()));

    static (Amt Amt, Konto Bisher, Konto Sieger) Aufbau()
    {
        var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = 7 }, wirtschaftsdaten: Daten.Value);
        var w = sim.Wirtschaft!;
        var bisher = StadtkasseTests.Haus(w, "Bisher", 1_000);
        var sieger = StadtkasseTests.Haus(w, "Sieger", 1_000);
        StadtkasseTests.Sitz(w, "Zöllner", sieger); // die Wahl ist im Kern schon ausgeführt
        return (w.Rat.AmtNamens("Zöllner")!, bisher, sieger);
    }

    static Sitzungspunkt Wahl(Amt amt, Konto sieger, params Wahlkandidat[] kandidaten)
    {
        var ergebnis = new Sitzungsergebnis(0, 0, 0, null, false, true, sieger.Inhaber, Array.Empty<Wahlzaehlung>(), Array.Empty<string>());
        return new Sitzungspunkt(1, Sitzungsthema.Wahl, "Wahl", "Wahl", null, "", amt, kandidaten, Array.Empty<Sitzungsstimme>(), ergebnis, ergebnis);
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Durchsicht 1652: Vor der Auszählung sitzt der bisherige Amtsinhaber auf dem Stuhl, danach der Gewählte", () =>
        {
            var (amt, bisher, sieger) = Aufbau();
            var punkt = Wahl(amt, sieger, new Wahlkandidat(bisher.Inhaber, bisher, true), new Wahlkandidat(sieger.Inhaber, sieger, false));
            Pruefe.Gleich(bisher.Inhaber, Sitzungsbesetzung.Besetzung(amt, punkt, ausgezaehlt: false).Name, "vor der Auszählung");
            Pruefe.Gleich(sieger.Inhaber, Sitzungsbesetzung.Besetzung(amt, punkt, ausgezaehlt: true).Name, "nach der Auszählung");
            var ohneBisherigen = Wahl(amt, sieger, new Wahlkandidat(sieger.Inhaber, sieger, false));
            Pruefe.Gleich<string?>(null, Sitzungsbesetzung.Besetzung(amt, ohneBisherigen, ausgezaehlt: false).Name, "ohne bisherigen Inhaber bleibt der Stuhl leer");
        }),
    };
}
