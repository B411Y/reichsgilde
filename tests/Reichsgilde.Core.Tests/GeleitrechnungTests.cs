using Reichsgilde.Core;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// W-3 (P6), Paket 2: Die eine Formel des Begleitschutzes (<see cref="Geleitrechnung"/>) rechnet bitgleich wie die drei alten Stellen
/// (Zufallsüberfall, bestellter Hinterhalt, Vorschau der Fahrtkosten); die KI wählt dieselbe Eskorte wie vorher.
/// Die alten Formeln stehen hier wörtlich als Vergleich.
/// </summary>
static class GeleitrechnungTests
{
    static readonly string Json = File.ReadAllText(Datenpfad.Wirtschaft());

    static readonly double[] Staerken = [0.6, 0.73, 0.8, 1.0, 1.4];
    static readonly double[] Eskorten = [0, 0.6, 0.8, 0.85];
    static readonly double[] Hausschutz = [0, 0.05, 0.1, 0.13, 0.2];
    static readonly double[] Wachfaktoren = [1, 0.8];
    static readonly double[] Lebensfaktoren = [1, 0.85, 0.7];

    static void Bitgleich(double alt, double neu, string was) =>
        Pruefe.Wahr(BitConverter.DoubleToInt64Bits(alt) == BitConverter.DoubleToInt64Bits(neu), $"{was}: alt {alt:R}, neu {neu:R}");

    // Wörtlich aus Kalkulation.ErwarteteFahrtkosten vor W-3.
    static double KostenAlt(Stadtwirtschaft w, string eskorte, double ladungswert, double vorsicht = 1)
    {
        var l = w.Daten.Logistik;
        var schutz = l.Eskorten[eskorte].Schutz;
        var faktor = w.Wache.UeberfallFaktor(l.Eskorten[eskorte]);
        var gewichte = l.Banden.Sum(b => b.Gewicht);
        var erfolg = gewichte <= 0 ? 0 : l.Banden.Sum(b => b.Gewicht * Math.Min(1, b.Staerke * (1 - schutz) * faktor)) / gewichte;
        var verlust = Math.Min(1, l.Ueberfall.ChanceTag) * erfolg * ladungswert;
        return l.Eskorten[eskorte].KostenJeFahrt + verlust * vorsicht;
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Geleitrechnung: Zufallsüberfall und Hinterhalt bitgleich wie vorher (Stärke, Eskorte, Hausschutz, Kettenhemden, Wegekundig)", () =>
        {
            foreach (var staerke in Staerken)
            foreach (var eskorte in Eskorten)
            foreach (var haus in Hausschutz)
            foreach (var wf in Wachfaktoren)
            foreach (var lf in Lebensfaktoren)
            {
                var schutzAlt = Math.Min(0.95, eskorte + haus);
                var schutz = Geleitrechnung.Schutz(eskorte, haus);
                Bitgleich(schutzAlt, schutz, "Schutz");
                Bitgleich(Math.Min(1, staerke * (1 - schutzAlt) * wf * lf),
                    Geleitrechnung.Erfolgschance(staerke, schutz, wf, lf, hoechstensEins: true), "Zufallsüberfall");
                Bitgleich(staerke * (1 - schutzAlt) * wf * lf,
                    Geleitrechnung.Erfolgschance(staerke, schutz, wf, lf, hoechstensEins: false), "Hinterhalt");
            }
        });

        yield return ("Geleitrechnung: Hinterhalt bleibt ohne Deckel bei 1, Überfall mit (Stärke 1,4 ohne Schutz)", () =>
        {
            Pruefe.Gleich(1.4, Geleitrechnung.Erfolgschance(1.4, 0, 1, 1, hoechstensEins: false));
            Pruefe.Gleich(1.0, Geleitrechnung.Erfolgschance(1.4, 0, 1, 1, hoechstensEins: true));
            Pruefe.Gleich(0.95, Geleitrechnung.Schutz(0.85, 0.2));
        });

        yield return ("Geleitrechnung: Angriffschance bitgleich wie vorher (Tag, Nacht, Landstraßenfaktor, Deckel bei 1)", () =>
        {
            foreach (var chanceTag in new[] { 0.08, 0.6, 1.0 })
            foreach (var faktorNacht in new[] { 2.0, 1.5 })
            foreach (var landstrasse in new[] { 1.0, 0.7, 0.55 })
            foreach (var nacht in new[] { false, true })
            {
                var daten = new UeberfallDaten { ChanceTag = chanceTag, FaktorNacht = faktorNacht };
                var alt = chanceTag * landstrasse;
                if (nacht) alt *= faktorNacht;
                Bitgleich(Math.Min(1, alt), Geleitrechnung.Angriffschance(daten, landstrasse, nacht), "Angriff");
            }
        });

        yield return ("Geleitrechnung: Fahrtkosten und Wahl der KI wie vorher (Ladung 50 bis 3000, mit und ohne Geleitstube)", () =>
        {
            foreach (var geleitstube in new[] { false, true })
            {
                var sim = new Simulation(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = 1400 },
                    wirtschaftsdaten: Wirtschaftsdaten.AusJson(Json));
                var w = sim.Wirtschaft!;
                if (geleitstube)
                {
                    var k = w.KontoEroeffnen("Familie Wacker", startvermoegen: 10_000);
                    var b = w.BetriebEroeffnen($"{w.Daten.Art(Betriebsart.Wachhaus).Name} Familie Wacker", Betriebsart.Wachhaus, k, startkarren: "");
                    w.Einstellen(b, "Geselle", 4);
                }
                Pruefe.Gleich(geleitstube, w.Wache.EskorteVerfuegbar("Stadtwache"));
                var namen = w.Daten.Logistik.Eskorten.Keys.Where(w.Wache.EskorteVerfuegbar).ToList();
                foreach (var wert in new double[] { 50, 200, 500, 1000, 3000 })
                {
                    foreach (var vorsicht in new[] { 1.0, 1.7 })
                    foreach (var e in namen)
                        Bitgleich(KostenAlt(w, e, wert, vorsicht), Kalkulation.ErwarteteFahrtkosten(w, e, wert, vorsicht), $"{e} bei {wert}");
                    var alt = namen.OrderBy(e => KostenAlt(w, e, wert)).First();
                    var neu = namen.OrderBy(e => Kalkulation.ErwarteteFahrtkosten(w, e, wert)).First();
                    Pruefe.Gleich(alt, neu);
                }
            }
        });
    }
}
