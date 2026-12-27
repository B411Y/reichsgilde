using System.Numerics;
using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Wirtschaft;
using static MarktbuchungTests;
using Rechteck = Reichsgilde.Marktflaeche.Rechteck;

/// <summary>
/// Was die Tests an den alten Marktplätzen in Köln prüfen, sinngemäß am Heumarkt mit Ringfahrbahn: jedes Stück der Fahrt genau (mit Gegenprobe), Durchfahrten in beiden
/// Richtungen, Wege von Halt zu Halt um den Brunnen und mehrere Wagen vom selben Hof.
/// </summary>
static class HeumarktPruefzielTests
{
    static readonly string[] Pferde = ["Pferdekarren", "Großer Pferdekarren"];

    /// <summary>Höfe vor den beiden Zufahrten (Salzgasse im Norden, Filzengraben im Süden): Wer von dem einen zum anderen will, fährt mit dem Pferdewagen über den Platz.</summary>
    static readonly (Kartenort, Kartenort)[] Noerdlich = [Ort(16, 52), Ort(10, 57), Ort(22, 57), Ort(16, 60)], Suedlich = [Ort(16, 143), Ort(10, 137.75), Ort(22, 137.75), Ort(16, 135)];

    static readonly Lazy<List<(string Name, string Typ, Buchungsfahrt F)>> _durch = new(() => DurchfahrtenRechnen().ToList());
    /// <summary>Gebuchte Durchfahrten über den Heumarkt, jeder Pferdewagen in beide Richtungen.</summary>
    internal static IReadOnlyList<(string Name, string Typ, Buchungsfahrt F)> Durchfahrten() => _durch.Value;

    static IEnumerable<(string, string, Buchungsfahrt)> DurchfahrtenRechnen()
    {
        foreach (var typ in Pferde)
            foreach (var (richtung, von, nach) in new[] { ("Nord nach Süd", Noerdlich, Suedlich), ("Süd nach Nord", Suedlich, Noerdlich) })
            {
                var zahl = 0;
                foreach (var a in von)
                    foreach (var b in nach)
                    {
                        var (sim, w, k) = Stadt(8);
                        if (w.Marktwege!.Fahrt(Fahrort.VomHof(a), Fahrort.VomHof(b), Karrenmasse.Klasse(typ)) is not { Ring: not null, Von: >= 0, Nach: >= 0 }) continue;
                        var (start, ziel) = (Haus(w, k, a, typ), Haus(w, k, b, typ));
                        var karren = start.Karren[0];
                        var buchung = w.Marktbuchungen.Suchen(karren, Fahrziel.Betrieb(start), Fahrziel.Betrieb(ziel), sim.Zeit.VergangeneMinuten + 10, null).Buchung!;
                        w.Marktbuchungen.Eintragen(karren, buchung);
                        zahl++;
                        yield return ($"{typ}, Durchfahrt {richtung} {a.Item1} -> {b.Item1}", typ, new(w.Karrenbahn(karren)!, typ, Wegbogen.Gespann(typ), 0.9f, Fahrtende.Hof, Fahrtende.Hof, null, null, BuchungsfahrtTests.Spur));
                    }
                Pruefe.Wahr(zahl > 0, $"{typ}: keine Durchfahrt {richtung}");
            }
    }

    /// <summary>Alle Fahrten des Kerns am Heumarkt: jede Karrenart, jeder Hof, jeder Halt, hin und zurück, dazu die Durchfahrten.</summary>
    static List<(string Name, Platzfahrt Fahrt)> Kernfahrten(Marktwege wege)
    {
        var liste = new List<(string, Platzfahrt)>();
        foreach (var typ in BuchungsfahrtTests.Arten)
        {
            var klasse = Karrenmasse.Klasse(typ);
            foreach (var (name, ort) in BuchungsfahrtTests.Hoefe)
                foreach (var h in wege.Halte(ort, klasse))
                {
                    liste.Add(($"{typ}, {name} -> Halt {h.Halt}", h.Hin));
                    liste.Add(($"{typ}, Halt {h.Halt} -> {name}", h.Zurueck));
                }
            foreach (var a in Noerdlich)
                foreach (var b in Suedlich)
                    foreach (var (von, nach) in new[] { (a, b), (b, a) })
                        if (wege.Fahrt(Fahrort.VomHof(von), Fahrort.VomHof(nach), klasse) is { } f) liste.Add(($"{typ}, {von.Item1} -> {nach.Item1}", f));
        }
        return liste;
    }

    /// <summary>Der Platz und die beiden Zufahrten, wo die Buchung gilt (wie in <see cref="BuchungsfahrtTests"/>).</summary>
    static bool InZone(Gespannlauf l) => l.ZugZ is > 62.5 and < 132.5 && l.ZugX is > -6 and < 34.5;

    /// <summary>Stand vom 27.12.2026 vor den Zufahrten, über alle Höfe mit ein, zwei und drei Wagen: Minuten, in denen sich zwei Wagen überdecken, und größter Winkel des Tiers zum Weg.</summary>
    static readonly Dictionary<string, (double Minuten, double Grad)> Heute = new() { ["Handkarren"] = (33.5, 10), ["Pferdekarren"] = (26, 27), ["Großer Pferdekarren"] = (63, 27) };

    static float Luft(Rechteck brunnen, Vector2[] weg) =>
        Enumerable.Range(0, weg.Length - 1).Min(i => Enumerable.Range(0, 21).Min(t => { var p = Vector2.Lerp(weg[i], weg[i + 1], t / 20f); return brunnen.Abstand(p.X, p.Y); }));

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Heumarkt: Jedes Stück jeder Fahrt ist einzeln genau; zwei gegenläufige Änderungen von 0,0001 m und 0,1 m fallen auf jeder Bahn auf", () =>
        {
            var (_, w, _) = Stadt(8);
            var wege = w.Marktwege!;
            var (ring, zufahrt, durch, proben) = (0, 0, 0, 0);
            foreach (var (name, f) in Kernfahrten(wege))
            {
                var (r, z) = Testdaten.LaengenPassen(f.Stuecke, f.Punkte, f, name, wege.Ring);
                (ring, zufahrt) = (ring + r, zufahrt + z);
                if (f.Von >= 0 && f.Nach >= 0) durch++;
                foreach (var b in f.Bahnen.Where(b => b.BisStueck - b.VonStueck >= 2))
                    foreach (var fehler in new[] { 0.0001, 0.1 })
                    {
                        // am Anfang, in der Mitte und am Ende des Abschnitts zwei Nachbarn gegenläufig verändert: Die Summe bleibt gleich
                        foreach (var i in new[] { b.VonStueck, (b.VonStueck + b.BisStueck - 2) / 2, b.BisStueck - 2 }.Distinct())
                        {
                            var falsch = f.Stuecke.ToList();
                            falsch[i] = falsch[i] with { Laenge = falsch[i].Laenge + fehler };
                            falsch[i + 1] = falsch[i + 1] with { Laenge = falsch[i + 1].Laenge - fehler };
                            Pruefe.WirftMitMeldung(() => Testdaten.LaengenPassen(falsch, f.Punkte, f, name, wege.Ring), $"Stück {i} (");
                            proben++;
                        }
                    }
            }
            Console.WriteLine($"HEUMARKT {ring} Stücke im Ring, {zufahrt} auf Zufahrten, {durch} Durchfahrten, {proben} Gegenproben");
            Pruefe.Wahr(ring > 500 && zufahrt > 50 && durch >= 4 && proben > 200, $"{ring}, {zufahrt}, {durch}, {proben}");
        }),

        ("Heumarkt: Durchfahrten zwischen Salzgasse und Filzengraben, jeder Pferdewagen in beide Richtungen, bleiben im Bild von Ständen und Brunnen frei; Handkarren fahren nie über den Platz", () =>
        {
            Pruefe.Wahr(Durchfahrten().Count >= 4, $"{Durchfahrten().Count} Durchfahrten");
            BuchungsfahrtTests.FreiAmRing();
            // der Handkarren hat hier keine Durchfahrt: Sein Weg zwischen den Straßen berührt das Pflaster nicht
            var (_, w, _) = Stadt(8);
            foreach (var a in Noerdlich)
                foreach (var b in Suedlich)
                    foreach (var (von, nach) in new[] { (a, b), (b, a) })
                    {
                        var f = w.Marktwege!.Fahrt(Fahrort.VomHof(von), Fahrort.VomHof(nach), Karrenklasse.Handkarren)!;
                        Pruefe.Wahr(f.Ring is null && f.Punkte.All(p => Math.Abs(p.X - 16) >= 18 || Math.Abs(p.Z - 97.5) >= 19), $"Handkarren {von.Item1} -> {nach.Item1} über den Platz");
                    }
        }),

        ("Heumarkt: Von jedem Halt zu jedem anderen führt der Weg des Kerns um den Brunnen; die Gerade ginge hindurch", () =>
        {
            var (_, w, _) = Stadt(8);
            var wege = w.Marktwege!;
            var brunnen = BuchungsfahrtTests.Aufbauten[^1].Ort;
            var (paare, gerade, eng) = (0, 0, float.MaxValue);
            foreach (var typ in BuchungsfahrtTests.Arten)
                foreach (var (name, ort) in BuchungsfahrtTests.Hoefe)
                {
                    var halte = wege.Halte(ort, Karrenmasse.Klasse(typ));
                    Pruefe.Gleich(typ == "Handkarren" ? 2 : 4, halte.Count, $"{typ}, {name}");
                    foreach (var a in halte)
                        foreach (var b in halte.Where(b => b != a))
                        {
                            // der Kern kennt keine Fahrt von Halt zu Halt, ein Wagen bucht jeden Halt neu: zurück zum Hof und wieder hin
                            Pruefe.Wahr(wege.Fahrt(Fahrort.AmHalt(a.Halt), Fahrort.AmHalt(b.Halt), Karrenmasse.Klasse(typ)) is null, "keine Fahrt von Halt zu Halt");
                            var weg = a.Zurueck.Punkte.Concat(b.Hin.Punkte).Select(p => new Vector2((float)p.X, (float)p.Z)).ToArray();
                            var luft = Luft(brunnen, weg);
                            Pruefe.Wahr(luft >= 2f, $"{typ}, {name}, Halt {a.Halt} -> {b.Halt}: {luft:0.00} m am Brunnen");
                            (paare, eng) = (paare + 1, Math.Min(eng, luft));
                            if (Luft(brunnen, [weg[0], weg[^1]]) <= 0) gerade++;
                        }
                }
            Console.WriteLine($"HEUMARKT {paare} Haltpaare, mindestens {eng:0.00} m am Brunnen; gerade durch den Brunnen gingen {gerade}");
            Pruefe.Wahr(gerade > 0, "Gegenprobe: Keine Gerade zwischen zwei Haltepunkten geht durch den Brunnen");
        }),

        ("Heumarkt: Ein, zwei und drei Wagen vom selben Hof fahren hin, halten und fahren heim, ohne Berührung untereinander, mit Ständen oder Brunnen und ohne Querdrift", () =>
        {
            var fehler = new List<string>();
            foreach (var typ in BuchungsfahrtTests.Arten)
            {
                var (nachbar, stand, brunnen, tier, tierWo, draussen, draussenWo) = (float.MaxValue, float.MaxValue, float.MaxValue, 0.0, "", 0.0, "");
                var (tierDraussen, tierDraussenWo) = (0.0, "");
                var drift = new KarrenDriftTests.Querdrift();
                foreach (var (hof, ort) in BuchungsfahrtTests.Hoefe)
                    foreach (var anzahl in new[] { 1, 2, 3 })
                    {
                        var (sim, w, k) = Stadt(8);
                        var wagen = Enumerable.Range(0, anzahl).Select(_ => Haus(w, k, ort, typ).Karren[0]).ToList();
                        var fahrten = wagen.Select(x =>
                        {
                            w.Marktbuchungen.Eintragen(x, w.Marktbuchungen.Suchen(x, Fahrziel.Betrieb(x.Heimat), Fahrziel.Markt(Heumarkt), sim.Zeit.VergangeneMinuten + 10, 20).Buchung!);
                            return new Buchungsfahrt(w.Karrenbahn(x)!, typ, Wegbogen.Gespann(typ), 0.9f, Fahrtende.Hof, Fahrtende.Hof, null, BuchungsfahrtTests.Hofbogen(ort.Item1, true), BuchungsfahrtTests.Spur);
                        }).ToList();
                        var laeufe = wagen.Select(_ => Wegbogen.Gespann(typ)).ToList();
                        var (an, ein, aus) = (new bool[anzahl], new int[anzahl], new int[anzahl]);
                        var schritt = 0.05 / wagen[0].Daten.MeterJeMinute; // alle 5 cm ein Bild
                        for (double m = sim.Zeit.VergangeneMinuten; m <= wagen.Max(x => w.BuchungVon(x)!.Daheim!.Value) + 2; m += schritt)
                            for (var i = 0; i < anzahl; i++)
                            {
                                var (f, l) = (fahrten[i], laeufe[i]);
                                var da = f.Sichtbar(m);
                                if (da && !an[i]) ein[i]++;
                                if (!da && an[i]) aus[i]++;
                                var neu = da && !an[i];
                                an[i] = da;
                                if (!da) continue;
                                var (vx, vz, hx, hz, dx, dz, wx, wz, zx, zz) = (l.VorneX, l.VorneZ, l.HintenX, l.HintenZ, l.DeichselX, l.DeichselZ, l.WagenX, l.WagenZ, l.ZugX, l.ZugZ);
                                f.Stellen(l, f.Gezeigt(m));
                                var wo = $"{typ}, {hof} x{anzahl}, Wagen {i} bei {l.ZugX:0.0}/{l.ZugZ:0.0}";
                                var z = Math.Sqrt((l.ZugX - zx) * (l.ZugX - zx) + (l.ZugZ - zz) * (l.ZugZ - zz));
                                if (!neu && z > 1e-3)
                                {
                                    drift.Erfassen(KarrenFahrtTests.Mm(vx, vz, l.VorneX, l.VorneZ, dx, dz, l.DeichselX, l.DeichselZ, z), wo);
                                    if (l.Radstand > 0) drift.Erfassen(KarrenFahrtTests.Mm(hx, hz, l.HintenX, l.HintenZ, wx, wz, l.WagenX, l.WagenZ, z), wo + " hinten");
                                }
                                var kurs = f.Bahn(f.Gezeigt(m)).Kurs;
                                var quer = Math.Acos(Math.Clamp(l.KursX * kurs.X + l.KursZ * kurs.Y, -1, 1)) * 180 / Math.PI;
                                if (InZone(l) && quer > tier) (tier, tierWo) = (quer, wo);
                                if (!InZone(l) && quer > tierDraussen) (tierDraussen, tierDraussenWo) = (quer, wo);
                                KarrenEndlichTests.Pruefen(l, typ == "Handkarren" ? new((float)l.KursX, (float)l.KursZ) : new((float)l.DeichselX, (float)l.DeichselZ), 1f / 60, wo);
                                var huellen = Marktparkraum.Huellen(l, typ);
                                if (Math.Abs(l.ZugX - 16) <= 26 && Math.Abs(l.ZugZ - 97.5) <= 27)
                                {
                                    stand = Math.Min(stand, Marktparkraum.Abstand(huellen, BuchungsfahrtTests.Aufbauten.SkipLast(1).ToList(), 9f).Abstand);
                                    brunnen = Math.Min(brunnen, Marktparkraum.Abstand(huellen, [BuchungsfahrtTests.Aufbauten[^1]], 9f).Abstand);
                                    Pruefe.Wahr(stand > 0 && brunnen > 0.15f, $"{wo}: Stand {stand:0.00} m, Brunnen {brunnen:0.00} m");
                                }
                                for (var j = 0; j < i; j++)
                                {
                                    if (!an[j]) continue;
                                    var (kasten, zug) = Marktparkraum.Huellen(laeufe[j], typ);
                                    var d = Marktparkraum.Abstand(huellen, [("Kasten", kasten), ("Zugtier", zug)], 9f).Abstand;
                                    // die Buchung hält die Wagen auf dem Platz und in den Zufahrten auseinander; draußen fährt jeder für sich (offen, docs/bereiche/kern.md)
                                    if (!InZone(l) || !InZone(laeufe[j]))
                                    {
                                        if (d <= 0) (draussen, draussenWo) = (draussen + schritt, draussenWo.Length > 0 ? draussenWo : $"{wo}, Wagen {j} bei {laeufe[j].ZugX:0.0}/{laeufe[j].ZugZ:0.0}");
                                        continue;
                                    }
                                    nachbar = Math.Min(nachbar, d);
                                    Pruefe.Wahr(d > 0, $"{wo} und Wagen {j} bei {laeufe[j].ZugX:0.0}/{laeufe[j].ZugZ:0.0} übereinander (Minute {m - sim.Zeit.VergangeneMinuten:0.0})");
                                }
                            }
                        for (var i = 0; i < anzahl; i++)
                        {
                            var b = w.BuchungVon(wagen[i])!;
                            Pruefe.Gleich((1, 1), (ein[i], aus[i]), $"{typ}, {hof} x{anzahl}, Wagen {i}: erscheint und verschwindet einmal");
                            Pruefe.Wahr(b.Halt is not null && fahrten[i].Sichtbar(b.Ankunft) && fahrten[i].Sichtbar(b.HaltBis!.Value), $"{typ}, {hof} x{anzahl}, Wagen {i}: am Halt zu sehen");
                        }
                    }
                Console.WriteLine($"HEUMARKT {typ}: zwischen Wagen {nachbar:0.00} m, Stand {stand:0.00} m, Brunnen {brunnen:0.00} m, Tier {tier:0.0} Grad ({tierWo}), Querdrift {drift}");
                Console.WriteLine($"HEUMARKT {typ} außerhalb der Buchung: {draussen:0.0} Minuten übereinander ({draussenWo}), Tier {tierDraussen:0.0} Grad ({tierDraussenWo})");
                if (!(drift.Groesste < 20 && drift.UeberZweiMm <= 0.02 * drift.Schritte + 1)) fehler.Add($"Querdrift {typ}: {drift}");
                if (tier >= 10) fehler.Add($"Tier quer {typ}: {tier:0.0} Grad ({tierWo})");
                // Offen (docs/bereiche/kern.md): Vor den Zufahrten halten die Fahrten die Ziele der alten Plätze (keine Berührung, Tier unter 10 Grad) nicht ein. Hier darf es nur nicht schlechter werden
                var (minuten, grad) = Heute[typ];
                if (draussen > minuten) fehler.Add($"{typ} außerhalb der Buchung: {draussen:0.0} statt höchstens {minuten} Minuten übereinander ({draussenWo})");
                if (tierDraussen > grad) fehler.Add($"{typ} außerhalb der Buchung: Tier {tierDraussen:0.0} statt höchstens {grad} Grad neben dem Weg ({tierDraussenWo})");
            }
            Pruefe.Wahr(fehler.Count == 0, string.Join("; ", fehler));
        }),
    };
}
