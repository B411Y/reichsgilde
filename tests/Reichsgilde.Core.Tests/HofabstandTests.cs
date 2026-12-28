using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core.Wirtschaft;
using Huelle = Reichsgilde.Marktflaeche.Rechteck;
using static MarktbuchungTests;

/// <summary>
/// Der Abstand zwischen Wagen desselben Hofs auf dem Weg zum Platz und heim (<see cref="Hofabstand"/>). Ob sie sich im Bild wirklich nirgends überdecken, prüft
/// <see cref="HeumarktPruefzielTests"/>; hier geht es um die Regel selbst.
/// </summary>
static class HofabstandTests
{
    static Marktsuche Suche(Stadtwirtschaft w, Karren x, long ab) => w.Marktbuchungen.Suchen(x, Fahrziel.Betrieb(x.Heimat), Fahrziel.Markt(Heumarkt), ab, 20);

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Hofabstand: drei Wagen vom selben Hof verletzen keine Regel, der erste fährt sofort los", () =>
        {
            foreach (var typ in BuchungsfahrtTests.Arten)
                foreach (var (hof, ort) in BuchungsfahrtTests.Hoefe)
                {
                    var (sim, w, k) = Stadt(8);
                    var ab = sim.Zeit.VergangeneMinuten + 10;
                    var buchungen = new List<Marktbuchung>();
                    for (var i = 0; i < 3; i++)
                    {
                        var x = Haus(w, k, ort, typ).Karren[0];
                        var b = Suche(w, x, ab).Buchung!;
                        if (i == 0) Pruefe.Gleich(ab, b.Abfahrt, $"{typ}, {hof}: der erste fährt sofort");
                        foreach (var a in buchungen) Pruefe.Gleich(null, w.Marktbuchungen.Verletzt(a, b) ?? w.Marktbuchungen.Verletzt(b, a), $"{typ}, {hof}, Wagen {i}");
                        w.Marktbuchungen.Eintragen(x, b);
                        buchungen.Add(b);
                    }
                }
        }),

        ("Hofabstand: zur selben Minute los geht nicht, in keiner Reihenfolge; weit genug auseinander schon", () =>
        {
            foreach (var typ in BuchungsfahrtTests.Arten)
            {
                var (sim, w, k) = Stadt(8);
                var ab = sim.Zeit.VergangeneMinuten + 10;
                Hofabstand.Hoffahrt Hinweg(long wann) => w.Hofzeiten(Suche(w, Haus(w, k, BuchungsfahrtTests.Hoefe[0].Ort, typ).Karren[0], wann).Buchung!, vomHalt: false).Single();
                var (erste, zweite, spaete) = (Hinweg(ab), Hinweg(ab), Hinweg(ab + 60));
                Pruefe.Wahr(!erste.Frei(zweite) && !zweite.Frei(erste), $"{typ}: zugleich los");
                Pruefe.Wahr(erste.Frei(spaete) && spaete.Frei(erste), $"{typ}: eine Stunde später");
            }
        }),

        ("Hofabstand: nach dem Laden sucht der nächste Wagen dieselbe Fahrt", () =>
        {
            foreach (var typ in BuchungsfahrtTests.Arten)
            {
                var (sim, w, k) = Stadt(8);
                var ab = sim.Zeit.VergangeneMinuten + 10;
                var ort = BuchungsfahrtTests.Hoefe[0].Ort;
                var wagen = Enumerable.Range(0, 3).Select(_ => Haus(w, k, ort, typ).Karren[0]).ToList();
                foreach (var x in wagen.Take(2)) w.Marktbuchungen.Eintragen(x, Suche(w, x, ab).Buchung!);
                static string Text(Marktbuchung b) => $"{b.Halt} {b.Abfahrt} {b.Ankunft} {b.HaltBis} {b.Daheim}";
                var vorher = Text(Suche(w, wagen[2], ab).Buchung!);
                var (sim2, _) = Speicherung.Laden(Speicherung.Speichern(sim, k, new DateTime(2026, 1, 1)));
                var w2 = sim2.Wirtschaft!;
                foreach (var x in wagen) w2.WegeFuerTestSetzen(w2.BetriebMitName(x.Heimat.Name)!, ort); // die Höfe setzt nur der Test, gespeichert sind sie nicht
                var dritter = w2.Betriebe.Single(b => b.Name == wagen[2].Heimat.Name).Karren[0];
                Pruefe.Gleich(vorher, Text(Suche(w2, dritter, ab).Buchung!), typ);
            }
        }),

        ("Hofabstand: drei Karren auf Befehl zugleich losgeschickt – jeder fährt genau zu seiner gebuchten Minute los und kommt heim, keiner bleibt liegen", () =>
        {
            foreach (var typ in BuchungsfahrtTests.Arten)
            {
                var (sim, w, k) = Stadt(8);
                var haus = Haus(w, k, BuchungsfahrtTests.Hoefe[0].Ort, typ);
                for (var i = 0; i < 2; i++) Ok(w.Ausfuehren(k, new KarrenKaufen(haus.Name, typ)));
                w.KarrenAutomatisch = false;
                var ab = sim.Zeit.VergangeneMinuten + 1;
                var buchungen = haus.Karren.Select(x =>
                {
                    var b = w.Marktbuchungen.Suchen(x, Fahrziel.Betrieb(haus), Fahrziel.Markt(Heumarkt), ab, 20).Buchung!;
                    w.Marktbuchungen.Eintragen(x, b);
                    return b;
                }).ToList();
                Pruefe.Wahr(buchungen.Any(b => b.Abfahrt > b.Anfrage), $"{typ}: keine verschobene Abfahrt");
                while (sim.Zeit.VergangeneMinuten < buchungen.Max(b => b.Daheim!.Value) + 2)
                {
                    sim.Tick();
                    var jetzt = sim.Zeit.VergangeneMinuten;
                    foreach (var b in buchungen) Pruefe.Wahr(b.Losgefahren ? jetzt >= b.Abfahrt : jetzt <= b.Abfahrt + 1, $"{typ}: Abfahrt {b.Abfahrt}, jetzt {jetzt}, losgefahren {b.Losgefahren}");
                }
                Pruefe.Wahr(haus.Karren.All(x => x.Zustand == KarrenZustand.AmBetrieb), $"{typ}: alle wieder daheim");
            }
        }),

        ("Hofabstand: zwei Karren vom selben Betrieb, ganze Fahrt (alle neun Reihenfolgen, fünf Höfe) – nie übereinander; nur hinter einem kleineren Karren höchstens so weit wie gemessen, dafür höchstens 15 Minuten aufgehalten", () =>
        {
            var fehler = new List<string>();
            foreach (var p in BuchungsfahrtTests.Arten)
                foreach (var q in BuchungsfahrtTests.Arten)
                {
                    var (eng, tief, lang, an, heim, wo) = (float.MaxValue, 0f, 0.0, new List<long>(), new List<long>(), "");
                    foreach (var (hof, ort) in BuchungsfahrtTests.Hoefe)
                    {
                        var (sim, w, k) = Stadt(8);
                        var ab = sim.Zeit.VergangeneMinuten + 10;
                        var haus = Haus(w, k, ort, p);
                        Ok(w.Ausfuehren(k, new KarrenKaufen(haus.Name, q)));
                        var arten = new[] { p, q };
                        var (erster, zweiter) = (haus.Karren[0], haus.Karren[1]);
                        Pruefe.Wahr(erster.Typ == p && zweiter.Typ == q, "die beiden Karren");
                        Marktbuchung Buchen(Karren x) => w.Marktbuchungen.Suchen(x, Fahrziel.Betrieb(haus), Fahrziel.Markt(Heumarkt), ab, 20).Buchung!;
                        var allein = Buchen(zweiter); // solange der erste nicht gebucht ist
                        w.Marktbuchungen.Eintragen(erster, Buchen(erster));
                        Pruefe.Gleich(ab, w.BuchungVon(erster)!.Abfahrt, $"{p}, {hof}: der erste fährt sofort");
                        // ohne Abstand zu kleineren Karren, die übrigen Regeln gelten
                        var ohne = w.Marktbuchungen.Suchen(zweiter, Fahrziel.Betrieb(haus), Fahrziel.Markt(Heumarkt), ab, 20, null, w.Marktbuchungen.Alle.ToList(), null).Buchung!;
                        var mit = Buchen(zweiter);
                        w.Marktbuchungen.Eintragen(zweiter, mit);
                        an.Add(mit.Ankunft - allein.Ankunft);
                        heim.Add(mit.Daheim!.Value - allein.Daheim!.Value);
                        if (mit.Ankunft - ohne.Ankunft > 15 || mit.Daheim!.Value - ohne.Daheim!.Value > 15)
                            fehler.Add($"{p} + {q}, {hof}: {mit.Ankunft - ohne.Ankunft} / {mit.Daheim!.Value - ohne.Daheim!.Value} Minuten aufgehalten");
                        var fahrten = haus.Karren.Select(x => new Buchungsfahrt(w.Karrenbahn(x)!, x.Typ, Wegbogen.Gespann(x.Typ), 0.9f, Fahrtende.Hof, Fahrtende.Hof, null,
                            BuchungsfahrtTests.Hofbogen(ort.Item1, true), BuchungsfahrtTests.Spur)).ToList();
                        var laeufe = arten.Select(Wegbogen.Gespann).ToList();
                        var schritt = 0.05 / haus.Karren.Max(x => x.Daten.MeterJeMinute); // der schnellere alle 5 cm ein Bild
                        var (zusammen, hier, hierTief) = (0, 0.0, 0f);
                        for (double m = ab; m <= haus.Karren.Max(x => w.BuchungVon(x)!.Daheim!.Value) + 2; m += schritt)
                        {
                            if (!fahrten[0].Sichtbar(m) || !fahrten[1].Sichtbar(m)) continue;
                            zusammen++;
                            for (var i = 0; i < 2; i++) fahrten[i].Stellen(laeufe[i], fahrten[i].Gezeigt(m));
                            var (a, b) = (Marktparkraum.Huellen(laeufe[0], p), Marktparkraum.Huellen(laeufe[1], q));
                            eng = Math.Min(eng, Marktparkraum.Abstand(a, [("Kasten", b.Kasten), ("Zugtier", b.Zug)], 9f).Abstand);
                            var t = new[] { Tiefe(a.Kasten, b.Kasten), Tiefe(a.Kasten, b.Zug), Tiefe(a.Zug, b.Kasten), Tiefe(a.Zug, b.Zug) }.Max();
                            if (t <= 0) continue;
                            hier += schritt;
                            if (t > hierTief) (hierTief, wo) = (t, wo + $" {hof} {m - ab:0.0}");
                        }
                        Pruefe.Wahr(zusammen > 200, $"{p} + {q}, {hof}: nur {zusammen} Bilder mit beiden");
                        (tief, lang) = (Math.Max(tief, hierTief), Math.Max(lang, hier));
                    }
                    Console.WriteLine($"HOFABSTAND {p} + {q}: Abstand {eng:0.00} m, übereinander {tief:0.000} m und {lang:0.00} Minuten je Fahrt; der zweite später {an.Average():0.0} / {heim.Average():0.0} Minuten");
                    Pruefe.Gleich(Karrenmasse.Klasse(q) > Karrenmasse.Klasse(p), Hingenommen.ContainsKey((p, q)), $"{p} + {q}: hingenommen nur hinter einem kleineren");
                    var (hoechstTief, hoechstLang) = Hingenommen.TryGetValue((p, q), out var h) ? h : (0, 0);
                    if (tief > hoechstTief || lang > hoechstLang || hoechstTief == 0 && eng <= 0) fehler.Add($"{p} + {q}: {tief:0.000} m und {lang:0.00} Minuten übereinander ({wo})");
                }
            Pruefe.Wahr(fehler.Count == 0, string.Join("; ", fehler));
        }),
    };

    /// <summary>Hingenommene Überdeckung, wenn der zweite Karren größer ist als der erste (der erste, der zweite): gemessene Tiefe in Metern und Dauer in Spielminuten, aufgerundet. Darf nur kleiner werden.</summary>
    private static readonly Dictionary<(string, string), (double Tief, double Lang)> Hingenommen = new()
    {
        [("Handkarren", "Pferdekarren")] = (2.03, 8.7),
        [("Handkarren", "Großer Pferdekarren")] = (0.87, 7.4),
        [("Pferdekarren", "Großer Pferdekarren")] = (2.37, 38.5),
    };

    /// <summary>Wie tief zwei Rechtecke ineinander stecken (0: gar nicht): der kürzeste Weg, der sie trennt.</summary>
    private static float Tiefe(Huelle a, Huelle b)
    {
        var (dx, dz) = (b.X - a.X, b.Z - a.Z);
        var tief = float.MaxValue;
        foreach (var (ux, uz) in new[] { (a.Ux, a.Uz), (-a.Uz, a.Ux), (b.Ux, b.Uz), (-b.Uz, b.Ux) })
        {
            float Halb(Huelle h) => h.HalbU * MathF.Abs(h.Ux * ux + h.Uz * uz) + h.HalbV * MathF.Abs(-h.Uz * ux + h.Ux * uz);
            tief = Math.Min(tief, Halb(a) + Halb(b) - MathF.Abs(dx * ux + dz * uz));
        }
        return Math.Max(0, tief);
    }
}
