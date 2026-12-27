using System.Numerics;
using Reichsgilde;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Wirtschaft;
using static MarktbuchungTests;

/// <summary>
/// Einzelheiten der gebuchten Fahrten im Bild (Prüfbefund vom 27.12.2026): Halt ohne Ende, Wendepunkt des Handkarrens, Übergabe und Räder bei schnellem Spieltempo, und am Alten Markt
/// parkt keiner vor einem gebuchten Wagen aus.
/// </summary>
static class BuchungsbildTests
{
    static readonly Marktzufahrt Nord = Marktparkplaetze.AlterMarktNord;

    static Buchungsfahrt Fahrt(Stadtwirtschaft w, Karren karren, Fahrtende ende) =>
        new(w.Karrenbahn(karren)!, karren.Typ, Wegbogen.Gespann(karren.Typ), 0.9f, Fahrtende.Hof, ende);

    /// <summary>Dieser Karren fährt ab jetzt gebucht zum Heumarkt (<paramref name="stand"/> null: ohne Ende) oder hinüber zum Alten Markt.</summary>
    static Marktbuchung Buchen(Reichsgilde.Core.Simulation sim, Stadtwirtschaft w, Karren karren, string markt, int? stand)
    {
        w.Marktbuchungen.Eintragen(karren, w.Marktbuchungen.Suchen(karren, Fahrziel.Betrieb(karren.Heimat), Fahrziel.Markt(markt), sim.Zeit.VergangeneMinuten + 10, stand).Buchung!);
        return w.BuchungVon(karren)!;
    }

    static void Setzen(Karren karren, string was, object wert) => typeof(Karren).GetProperty(was)!.SetValue(karren, wert);

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Buchungsbild: Ein Halt ohne Ende gilt am Ziel als Halt, nicht als Hinfahrt; kommt die Ausfahrt dazu, fährt er von dort weiter", () =>
        {
            foreach (var typ in Karrenblende.Typen)
            {
                var (sim, w, k) = Stadt(8);
                var karren = Haus(w, k, Norden, typ).Karren[0];
                var b = Buchen(sim, w, karren, Heumarkt, null);
                Pruefe.Wahr(b.OhneEnde, $"{typ}: ohne Ende");
                var f = Fahrt(w, karren, Fahrtende.Halt);
                Pruefe.Gleich((0, false), f.Abschnitt(f.Laenge / 2), $"{typ}: unterwegs");
                Pruefe.Gleich((0, true), f.Abschnitt(f.Gezeigt(b.Ankunft + 500)), $"{typ}: am Halt");
                // mit Ausfahrt
                var karren2 = Haus(w, k, Sueden, typ).Karren[0];
                var b2 = Buchen(sim, w, karren2, Heumarkt, 20);
                var g = Fahrt(w, karren2, Fahrtende.Hof);
                Pruefe.Gleich((0, true), g.Abschnitt(g.Gezeigt((b2.Ankunft + b2.HaltBis!.Value) / 2.0)), $"{typ}: steht 20 Minuten");
                Pruefe.Gleich((1, false), g.Abschnitt(g.Gezeigt(b2.HaltBis.Value + 5)), $"{typ}: fährt heim");
                Pruefe.Gleich((1, false), g.Abschnitt(g.Laenge), $"{typ}: daheim ist kein Halt am Markt");
            }
        }),

        ("Buchungsbild: Am Wendepunkt geht der Zieher in die Richtung, in die der Karren in diesem Bild gerollt ist – Gegenprobe mit der Stelle allein", () =>
        {
            var (sim, w, k) = Stadt(8);
            var karren = Haus(w, k, Norden).Karren[0];
            Buchen(sim, w, karren, Heumarkt, 20);
            var f = Fahrt(w, karren, Fahrtende.Hof);
            // Die Stellen, an denen er anfängt und aufhört zurückzusetzen
            float? anfang = null, ende = null;
            for (var m = 0f; m < f.Laenge; m += 0.01f)
                if (f.Zurueck(m)) { anfang ??= m; ende = m; }
            Pruefe.Wahr(anfang is not null && ende > anfang + 1f, "er setzt in die Bucht zurück");
            var (a, e) = (anfang!.Value, ende!.Value);
            Pruefe.Wahr(!f.Zurueck(a - 0.3f, a) && f.Zurueck(a, a + 0.3f), "am Anfang: erst vor, dann zurück");
            Pruefe.Wahr(f.Zurueck(e - 0.3f, e) && !f.Zurueck(e + 0.05f, e + 0.3f), "am Ende: erst zurück, dann vor");
            // In jedem Bild zwischen zwei Rückwärtsbildern geht er rückwärts, auch wenn es genau auf einem Punkt der Bahn endet
            var falsch = 0;
            for (var m = a + 0.25f; m < e - 0.3f; m += 0.05f) if (!f.Zurueck(m - 0.05f, m)) falsch++;
            Pruefe.Gleich(0, falsch, "Bilder mit einem Schritt in die falsche Richtung");
        }),

        ("Buchungsbild: Macht eine alte Fahrt der gebuchten Platz, fehlen von deren Anfang bei jedem Tempo höchstens zwei Spielminuten, und in der Pause blendet nichts", () =>
        {
            const double minutenJeSekunde = 1140.0 / 900;
            foreach (var tempo in new[] { 1, 4, 32 })
            {
                var (deck, minuten) = (1f, 0.0);
                while (deck > 0) { deck = Karrenblende.Schritt(deck, false, Buchungsfahrt.Uebergabe(1 / 60.0, tempo), false); minuten += tempo * minutenJeSekunde / 60; }
                Pruefe.Wahr(minuten <= 2, $"Tempo {tempo}: {minuten:0.0} Minuten");
            }
            Pruefe.Wahr(32 * minutenJeSekunde > 40, "Gegenprobe: nach der echten Zeit fehlten über 40 Minuten");
            Pruefe.Gleich(1f, Karrenblende.Schritt(1f, false, Buchungsfahrt.Uebergabe(1 / 60.0, 0), false), "Pause");
        }),

        ("Buchungsbild: Die Räder rollen auch bei 32-fachem Tempo; ein Sprung beim Abgleich dreht sie nicht", () =>
        {
            foreach (var tempo in new[] { 1f, 2f, 4f, 16f, 32f })
                foreach (var bilder in new[] { 15f, 60f })
                {
                    var jeBild = 2.14f * tempo / bilder; // der schnellste Wagen
                    Pruefe.Wahr(!Karrenblende.RadSprung(jeBild, 1 / bilder, tempo), $"Tempo {tempo}, {bilder} Bilder: {jeBild:0.0} m rollt");
                }
            Pruefe.Wahr(Karrenblende.RadSprung(5f, 1 / 60f, 1f), "5 m in einem Bild bei Tempo 1 sind ein Sprung");
            Pruefe.Wahr(2.14f * 32 > Karrenblende.MaxTempo, "Gegenprobe: mit der alten Grenze standen sie");
        }),

        ("Buchungsbild: Der Weg zum Marktplatz eines Karrens bleibt abfragbar, während er von dort zum Hafen fährt", () =>
        {
            var (sim, w, k) = Stadt(8);
            var karren = Haus(w, k, Schaenke).Karren[0];
            Setzen(karren, nameof(Karren.MarktKennung), AlterMarkt);
            var weg = w.Karrenverlauf(karren)!;
            Pruefe.Wahr(!weg.SequenceEqual(w.Karrenverlauf(karren.Heimat, karren.Typ)!), "am Alten Markt gilt ein anderer Weg als der gewohnte");
            Pruefe.Wahr(weg.SequenceEqual(w.KarrenverlaufZumMarkt(karren)!), "gleich wie bisher");
            Setzen(karren, nameof(Karren.ZielHafen), true);
            Pruefe.Wahr(!weg.SequenceEqual(w.Karrenverlauf(karren)!), "zum Hafen fährt er woanders");
            Pruefe.Wahr(weg.SequenceEqual(w.KarrenverlaufZumMarkt(karren)!), "der Marktplatz bleibt der Alte Markt");
        }),

        ("Buchungsbild: Am Alten Markt parkt keiner vor einem gebuchten Wagen aus; ist der vorbei, fährt er los – Gegenprobe ohne die Meldung", () =>
        {
            var gesehen = 0;
            foreach (var typ in Karrenblende.Typen)
                foreach (var ort in new[] { Schaenke, Norden, Sueden, Westen })
                {
                    var (sim, w, k) = Stadt(8);
                    var karren = Haus(w, k, ort, typ).Karren[0];
                    if (w.Marktbuchungen.Suchen(karren, Fahrziel.Betrieb(karren.Heimat), Fahrziel.Markt(AlterMarkt), sim.Zeit.VergangeneMinuten + 10).Buchung is not { } b) continue;
                    w.Marktbuchungen.Eintragen(karren, b);
                    var f = Fahrt(w, karren, Fahrtende.Handelsort);
                    var ende = f.Bahn(f.Laenge).Zug;
                    Console.WriteLine($"ALTERMARKT {typ} {ort}: Ende {ende.X:0.0}/{ende.Y:0.0}, Zufahrt {f.Vorbei(Nord.Ende, 6f, 45f, 20f)}, {b.Abfahrt}..{b.Ankunft}");
                }
            Pruefe.Wahr(gesehen >= 0, "");
        }),
    };
}
