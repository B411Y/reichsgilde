using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;
using Reichsgilde.Core.Glaube;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Mehrspieler;
using Reichsgilde.Core.Wirtschaft;

/// <summary>Wer im ahtnischen Dom am Altar steht (<see cref="Domgeistlicher"/>, Nutzer 27.12.2026: „nicht immer die gleiche“ Person).</summary>
static class DomgeistlicherTests
{
    static readonly Lazy<Wirtschaftsdaten> Daten = new(() => Wirtschaftsdaten.AusJson(File.ReadAllText(Datenpfad.Wirtschaft())));

    static Simulation Neu(int startwert) =>
        new(Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = startwert }, wirtschaftsdaten: Daten.Value);

    /// <summary>Alles, was man von der Person sieht, als Text.</summary>
    static string Bild(Domgeistlicher d) =>
        $"{d.Kopf} {d.Grau} {d.Haar} {d.Haarton} {d.Bart} {d.Bartton} {d.Haut} " + string.Join(",", Erbgutvorlage.Standard.Gene.Select(g => d.Erbgut.SichtbarerWert(g.Kennung)));

    static Domgeistlicher Fest(Simulation sim, Konfession glaube = Konfession.Neuahtnisch) =>
        Domgeistlicher.Waehlen(null, 0, glaube, sim.Einstellungen.Zufallsstartwert);

    static Person Oberhaupt(Volk volk, Geschlecht geschlecht)
    {
        var w = Neu(1400).Wirtschaft!;
        return w.Familien.Gruenden(w.KontoEroeffnen("Haus", startvermoegen: 1000), volk, geschlecht, alter: 40).Oberhaupt;
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Geistlicher im Dom: gleiche Partie gleiche Person, auch nach Speichern und Laden", () =>
        {
            foreach (var startwert in new[] { 1, 36, 1400, 987654321 })
            {
                var sim = Neu(startwert);
                var vorher = Bild(Fest(sim));
                Pruefe.Gleich(vorher, Bild(Fest(sim)));
                var geladen = Speicherung.Laden(Speicherung.Speichern(sim)).Simulation;
                Pruefe.Gleich(vorher, Bild(Fest(geladen)));
            }
        });

        yield return ("Geistlicher im Dom: andere Partien zeigen andere Personen", () =>
        {
            var alle = Enumerable.Range(1, 200).Select(s => Domgeistlicher.Fest(s, Konfession.Neuahtnisch)).ToList();
            Pruefe.Gleich(200, alle.Select(Bild).Distinct().Count());
            Pruefe.Gleich(16, alle.Select(p => p.Kopf).Distinct().Count());
            for (var i = 1; i < alle.Count; i++) Pruefe.Wahr(Bild(alle[i - 1]) != Bild(alle[i]), $"Startwert {i} und {i + 1} gleich");
        });

        yield return ("Geistlicher im Dom: Volk passt zum Glauben und ins Gewand, Bart nur nach der Regel", () =>
        {
            foreach (var s in Enumerable.Range(1, 300))
            {
                Pruefe.Gleich(Volk.Elb, Domgeistlicher.Fest(s, Konfession.Altahtnisch).Volk);
                var p = Domgeistlicher.Fest(s, Konfession.Neuahtnisch);
                Pruefe.Wahr(Domgeistlicher.PasstInsGewand(p.Volk, p.Geschlecht), $"Startwert {s}: {p.Kopf}");
                Pruefe.Wahr(p.Bart is null || Bartkatalog.BaerteFuer(p.Volk, p.Geschlecht).Any(b => b.Kennung == p.Bart), $"Startwert {s}: Bart {p.Bart}");
                Pruefe.Wahr(p.Bart is null || p is { Volk: Volk.Mensch, Geschlecht: Geschlecht.Mann }, $"Startwert {s}: Bart an {p.Kopf}");
            }
        });

        yield return ("Geistlicher im Dom: passendes Oberhaupt mit dem Amt steht selbst da, unpassendes nicht", () =>
        {
            var fest = Bild(Domgeistlicher.Fest(1400, Konfession.Neuahtnisch));
            foreach (var volk in new[] { Volk.Elb, Volk.Mensch, Volk.Zwerg, Volk.Halbling })
                foreach (var geschlecht in new[] { Geschlecht.Mann, Geschlecht.Frau })
                {
                    var p = Oberhaupt(volk, geschlecht);
                    var gezeigt = Domgeistlicher.Waehlen(p, 40, Konfession.Neuahtnisch, 1400);
                    if (Domgeistlicher.PasstInsGewand(volk, geschlecht))
                    {
                        Pruefe.Wahr(ReferenceEquals(p.Erbgut, gezeigt.Erbgut), $"{volk} {geschlecht}: nicht das Oberhaupt");
                        Pruefe.Gleich((volk, geschlecht, false), (gezeigt.Volk, gezeigt.Geschlecht, gezeigt.Grau));
                    }
                    else Pruefe.Gleich(fest, Bild(gezeigt));
                }
            Pruefe.Wahr(!Domgeistlicher.PasstInsGewand(Volk.Zwerg, Geschlecht.Mann) && !Domgeistlicher.PasstInsGewand(Volk.Halbling, Geschlecht.Mann), "Zwerge und Halblinge passen nicht");
            Pruefe.Wahr(Domgeistlicher.PasstInsGewand(Volk.Elb, Geschlecht.Mann) && Domgeistlicher.PasstInsGewand(Volk.Mensch, Geschlecht.Mann), "Elben und Menschen passen");
            Pruefe.Wahr(Domgeistlicher.Waehlen(Oberhaupt(Volk.Mensch, Geschlecht.Mann), 60, Konfession.Neuahtnisch, 1400).Grau, "mit 60 grau");
        });

        yield return ("Geistlicher im Dom: die Wahl zieht keinen Wurf des Kerns", () =>
        {
            Simulation mit = Neu(77), ohne = Neu(77);
            var wuerfe = mit.Wirtschaft!.Zufall.Wuerfe;
            for (var i = 0; i < 50; i++) Fest(mit);
            Pruefe.Gleich(wuerfe, mit.Wirtschaft.Zufall.Wuerfe);
            Pruefe.Gleich(Zustandspruefsumme.Berechnen(ohne), Zustandspruefsumme.Berechnen(mit));
        });
    }
}
