using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;

namespace Reichsgilde.Core.Tests;

public static class MarktrechnungTests
{
    static readonly string Json = Datenpfad.OhneJahreszeiten();

    /// <summary>Ein Haus mit Grube, 10 Uhr, drei Karrenarten am Markt.</summary>
    static (Simulation Sim, Stadtwirtschaft W, Konto K, Betrieb Grube) Aufbau(double geld = 1_000_000)
    {
        var sim = new Simulation(Partieeinstellungen.Standard with
            {
                StartStatut = Fronstatut.FreieStadt, Siegbedingung = Siegbedingung.Endlos, KarrenSelbstFahren = true,
            },
            new Spielzeit(10 * 60 - Spielzeit.TagesbeginnMinute), Wirtschaftsdaten.AusJson(Json));
        var w = sim.Wirtschaft!;
        var k = w.KontoEroeffnen("Spieler", startvermoegen: geld);
        var grube = w.BetriebEroeffnen("Grube", Betriebsart.Mine, k);
        grube.Einlagern("Eisen", 100);
        foreach (var typ in w.Daten.Logistik.Karren.Keys) Ok(w.Ausfuehren(k, new KarrenKaufen("Grube", typ)));
        var alle = Enumerable.Range(0, grube.Karren.Count).ToArray();
        foreach (var nr in alle) Ok(w.Ausfuehren(k, new KarrenBeladen("Grube", nr, new Dictionary<string, int> { ["Eisen"] = 5 })));
        Ok(w.Ausfuehren(k, new KarrenLosschicken("Grube", alle, null)));
        while (grube.Karren.Any(x => x.Zustand != KarrenZustand.AmMarkt)) sim.Tick();
        return (sim, w, k, grube);
    }

    static void Ok(Befehlsergebnis e) => Pruefe.Wahr(e.Erfolg, e.Meldung);
    static readonly Dictionary<string, int> Nichts = new();

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Marktfenster: Platz für N – N Stück gehen, N + 1 nicht, für jede Karrenart", () =>
        {
            var (_, w, k, grube) = Aufbau();
            Pruefe.Wahr(grube.Karren.Select(x => x.Typ).Distinct().Count() == 3, "drei Karrenarten");
            for (var nr = 0; nr < grube.Karren.Count; nr++)
                foreach (var ware in new[] { "Eisen", "Silber" })
                {
                    var platz = Marktrechnung.Platz(grube.Karren[nr], ware);
                    if (platz > 0)
                        Pruefe.Wahr(w.KarrenHandelnVerboten(k, grube, nr, Nichts, new Dictionary<string, int> { [ware] = platz }) is null, $"{grube.Karren[nr].Typ} {ware}: {platz}");
                    Pruefe.Wahr(w.KarrenHandelnVerboten(k, grube, nr, Nichts, new Dictionary<string, int> { [ware] = platz + 1 }) is not null, $"{grube.Karren[nr].Typ} {ware}: {platz + 1}");
                }
        });

        yield return ("Marktfenster: Betrag nach Steuer und Kaufkosten sind die Änderung der Kasse", () =>
        {
            var (_, w, k, grube) = Aufbau();
            var karren = grube.Karren[0];
            var erloes = w.KarrenHandelBarerloes(karren, "Eisen", 3);
            var vorher = k.Vermoegen;
            Ok(w.Ausfuehren(k, new KarrenHandeln("Grube", 0, new Dictionary<string, int> { ["Eisen"] = 3 }, Nichts)));
            Pruefe.Wahr(Math.Abs(k.Vermoegen - vorher - erloes) < 0.001, $"Verkauf {k.Vermoegen - vorher} statt {erloes}");
            var satz = w.SteuersatzMarkt(k);
            Pruefe.Wahr(satz > 0 && Math.Abs(Marktrechnung.Steuer(erloes, satz) - (erloes / (1 - satz) - erloes)) < 0.001, "Steuer");
            var kosten = w.KarrenKaufpreis("Eisen", 2);
            vorher = k.Vermoegen;
            Ok(w.Ausfuehren(k, new KarrenHandeln("Grube", 0, Nichts, new Dictionary<string, int> { ["Eisen"] = 2 })));
            Pruefe.Wahr(Math.Abs(vorher - k.Vermoegen - kosten) < 0.001, $"Kauf {vorher - k.Vermoegen} statt {kosten}");
        });

        yield return ("Marktfenster: die Verkaufsmeldung nennt, was nach Steuer in die Kasse kam", () =>
        {
            var (_, w, k, _) = Aufbau();
            var vorher = k.Vermoegen;
            var e = w.Ausfuehren(k, new KarrenHandeln("Grube", 0, new Dictionary<string, int> { ["Eisen"] = 5 }, Nichts));
            Ok(e);
            var bar = k.Vermoegen - vorher;
            var satz = w.SteuersatzMarkt(k);
            var erwartet = $"verkauft 5 Eisen, +{Zahlenformat.Kommazahl(bar)} {w.Daten.Allgemein.Waehrung} ({Zahlenformat.Kommazahl(Marktrechnung.Steuer(bar, satz))} Steuer)";
            Pruefe.Wahr(e.Meldung.Contains(erwartet, StringComparison.Ordinal), $"„{erwartet}“ erwartet: {e.Meldung}");
            Pruefe.Wahr(e.Meldung.Contains(" verkauft ", StringComparison.Ordinal), "Meldungsart (meldungen.json) erkennt den Verkauf weiter");
            var kosten = w.KarrenKaufpreis("Eisen", 3);
            e = w.Ausfuehren(k, new KarrenHandeln("Grube", 0, Nichts, new Dictionary<string, int> { ["Eisen"] = 3 }));
            Ok(e);
            erwartet = $"gekauft 3 Eisen für {Zahlenformat.Kommazahl(kosten)} {w.Daten.Allgemein.Waehrung}";
            Pruefe.Wahr(e.Meldung.Contains(erwartet, StringComparison.Ordinal), $"„{erwartet}“ erwartet: {e.Meldung}");
        });

        yield return ("Marktfenster: kurze Warnung beim Kauf genau dann leer, wenn der Kern erlaubt", () =>
        {
            foreach (var geld in new[] { 1_000_000d, 1_600d }) // 1.600: nach den drei Karren (1.450) bleibt wenig
            {
                var (_, w, k, grube) = Aufbau(geld);
                for (var nr = 0; nr < grube.Karren.Count; nr++)
                    for (var menge = 1; menge <= 80; menge++)
                    {
                        var warnung = Marktrechnung.Warnung(false, 8, true, menge, Marktrechnung.Platz(grube.Karren[nr], "Silber"), w.KarrenKaufpreis("Silber", menge), k.Vermoegen);
                        var verboten = w.KarrenHandelnVerboten(k, grube, nr, Nichts, new Dictionary<string, int> { ["Silber"] = menge });
                        Pruefe.Wahr((warnung is null) == (verboten is null), $"{menge}: {warnung} / {verboten}");
                    }
            }
        });

        yield return ("Marktfenster: „Karren voll“ nur bei vollen Ladeflächen, sonst „Andere Ware geladen“", () =>
        {
            var (_, w, k, grube) = Aufbau();
            var karren = grube.Karren[0];
            var frei = Marktrechnung.Platz(karren, "Silber");
            Pruefe.Wahr(frei == 0 || karren.Daten.Sorten > 1, "Aufbau: erste Karrenart");
            // alle freien Flächen mit Silber füllen, die angebrochene Eisen-Fläche behält Luft
            if (frei > 0) Ok(w.Ausfuehren(k, new KarrenHandeln("Grube", 0, Nichts, new Dictionary<string, int> { ["Silber"] = frei })));
            var platz = Marktrechnung.Platz(karren, "Holz");
            Pruefe.Wahr(platz == 0 && !Marktrechnung.Voll(karren), "keine Fläche für eine neue Ware, aber nicht voll");
            var knopf = Marktrechnung.Warnung(false, 8, true, 1, platz, 10, 1000, Marktrechnung.Voll(karren));
            Pruefe.Gleich("Andere Ware geladen", knopf, "angebrochene Fläche");
            Pruefe.Wahr(Marktrechnung.Platzgrund(knopf, karren, "Holz")!.StartsWith(knopf!, StringComparison.Ordinal), "Hinweis beginnt mit den Worten des Knopfs");
            Pruefe.Wahr(Marktrechnung.Platzgrund("Es fehlen 3", karren, "Holz") is null, "Geldmangel: Grund des Kerns");
            var rest = Marktrechnung.Platz(karren, "Eisen");
            Ok(w.Ausfuehren(k, new KarrenHandeln("Grube", 0, Nichts, new Dictionary<string, int> { ["Eisen"] = rest })));
            Pruefe.Gleich("Karren voll", Marktrechnung.Warnung(false, 8, true, 1, Marktrechnung.Platz(karren, "Holz"), 10, 1000, Marktrechnung.Voll(karren)), "wirklich voll");
        });

        yield return ("Marktfenster: Größe – zwischen den Leisten, sonst mit Mindesthöhe darüber", () =>
        {
            static Marktrechnung.Fassung G(float b, float h) => Marktrechnung.Groesse(b, h, 358, 140, 1240, 640, 520, 32, 8, 620, 1100);
            Pruefe.Wahr(G(1920, 1080) == new Marktrechnung.Fassung(1240, 640, false, false), "100 %: voll");
            Pruefe.Wahr(G(1600, 1000) == new Marktrechnung.Fassung(1240, 640, false, false), "1280×800: voll");
            Pruefe.Wahr(G(1280, 720) == new Marktrechnung.Fassung(1240, 572, true, true), "150 %: Zeitleiste frei, nur die untere Leiste überdeckt");
            Pruefe.Wahr(G(960, 540) == new Marktrechnung.Fassung(952, 520, true, true, true), "200 %: Mindesthöhe, fast volle Breite");
            Pruefe.Wahr(G(800, 500) == new Marktrechnung.Fassung(792, 492, true, true, true), "nie größer als das Bild");
        });

        yield return ("Marktfenster: Liste nennt jede Ware einmal, Gruppen in fester Reihenfolge", () =>
        {
            var d = Wirtschaftsdaten.AusJson(Json);
            var liste = Marktrechnung.Liste(d);
            var waren = liste.SelectMany(x => x.Waren).ToList();
            Pruefe.Wahr(waren.Count == d.Waren.Count && waren.Distinct().Count() == d.Waren.Count, $"{waren.Count} von {d.Waren.Count}");
            Pruefe.Wahr(liste.Select(x => x.Gruppe).SequenceEqual(Marktrechnung.Gruppen.Where(g => liste.Any(x => x.Gruppe == g))), "Reihenfolge");
            Pruefe.Wahr(Marktrechnung.Lage(12, 10) == "▲ +20 %" && Marktrechnung.Lage(9.5, 10) == "▼ −5 %" && Marktrechnung.Lage(10, 10) == "±0 %", "Lage");
        });
    }
}
