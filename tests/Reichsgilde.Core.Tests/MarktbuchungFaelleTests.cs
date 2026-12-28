using System.Numerics;
using Reichsgilde;
using Reichsgilde.Core.Mehrspieler;
using Reichsgilde.Core.Speichern;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Partie;
using Reichsgilde.Core.Wirtschaft;
using Reichsgilde.Core.Zeit;
using static MarktbuchungTests;

/// <summary>
/// Weitere Fälle der Buchungen am Kölner Heumarkt (Datenversion 117): mehrere Karren und Häuser, Reihenfolge, Ausweichen, Klappbrücke, Haus am Ende, Laden
/// und zufällige Partien, in denen kein Paar von Buchungen eine Regel verletzt. Aufbau wie in <see cref="MarktbuchungTests"/>.
/// </summary>
static class MarktbuchungFaelleTests
{
    static readonly Fahrziel Platz = Fahrziel.Markt(Heumarkt);
    static readonly Dictionary<string, int> Leer = new(), Kauf = new() { ["Eisen"] = 5 };

    /// <summary>Ein Halt am Stellplatz, der zu einer bestimmten Minute endet (ohne Straße).</summary>
    static void Bis(Stadtwirtschaft w, Karren karren, int halt, long bis)
    {
        w.KarrennummerGeben(karren);
        var an = w.Uhr.VergangeneMinuten - 400;
        w.Marktbuchungen.Eintragen(karren, new Marktbuchung
        {
            Karrennummer = karren.Karrennummer, Klasse = Karrenmasse.Klasse(karren.Typ), Art = Buchungsart.Halt, Halt = halt, Start = Fahrziel.Betrieb(karren.Heimat),
            Ziel = Fahrziel.Betrieb(karren.Heimat), Abfahrt = an - 100, Ankunft = an, HaltBis = bis, Daheim = bis + 100, Losgefahren = true,
        });
    }

    static Konto Neues(Stadtwirtschaft w, string name) => w.KontoEroeffnen(name, startvermoegen: 100_000);

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Marktbuchung: ein Befehl an drei Handkarren – geht bei freien Halten, sonst abgelehnt mit dem ersten ohne Halt; wer schon wartet, zählt nicht doppelt", () =>
        {
            var (sim, w, k) = Ringstadt(10);
            var b = Haus(w, k, Schaenke);
            Ok(w.Ausfuehren(k, new KarrenKaufen(b.Name, "Handkarren")));
            Ok(w.Ausfuehren(k, new KarrenKaufen(b.Name, "Handkarren")));
            Ok(Los(w, b, null, false, 0, 1, 2));
            Pruefe.Gleich("4,5,6", string.Join(",", b.Karren.Select(x => w.BuchungVon(x)!.Halt!.Value).OrderBy(x => x)));

            (sim, w, k) = Ringstadt(10);
            b = Haus(w, k, Schaenke);
            Ok(w.Ausfuehren(k, new KarrenKaufen(b.Name, "Handkarren")));
            Ok(w.Ausfuehren(k, new KarrenKaufen(b.Name, "Handkarren")));
            var fremd = Haus(w, Neues(w, "Haus Zwei"), Westen).Karren[0];
            Besetzen(w, fremd, 6);
            Nein(Los(w, b, null, false, 0, 1, 2), "Für Handkarren 3 ist am Heumarkt kein Halt frei.");
            Pruefe.Wahr(b.Karren.All(x => w.BuchungVon(x) is null), "abgelehnt heißt: keiner fährt");
            // zwei warten schon mit gebuchtem Halt: Der neue Befehl ersetzt ihre Buchungen
            w.Marktbuchungen.Streichen(fremd);
            foreach (var x in b.Karren.Take(2).ToList())
                w.Marktbuchungen.Eintragen(x, w.Marktbuchungen.Suchen(x, Fahrziel.Betrieb(b), Platz, sim.Zeit.VergangeneMinuten + 30).Buchung!);
            Ok(Los(w, b, null, false, 0, 1, 2));
        }),

        ("Marktbuchung: zwei Spieler in derselben Minute um den letzten Stellplatz – der zuerst ausgeführte Befehl bekommt ihn", () =>
        {
            var (_, w, k) = Ringstadt(10);
            var zwei = Neues(w, "Haus Zwei");
            var (a, b) = (Haus(w, k, Schaenke), Haus(w, zwei, Schaenke));
            Besetzen(w, Haus(w, k, Sueden).Karren[0], 5);
            Besetzen(w, Haus(w, k, Westen).Karren[0], 6);
            Ok(Los(w, b));
            Nein(Los(w, a), "Für Handkarren 1 ist am Heumarkt kein Halt frei.");
        }),

        ("Marktbuchung: Reihenfolge in einer Minute – Rückfahrten vor Hinfahrten, sonst die kleinere Karrennummer", () =>
        {
            var (sim, w, k) = Ringstadt(10, hafen: false);
            Besetzen(w, Haus(w, k, Sueden).Karren[0], 5);
            Besetzen(w, Haus(w, k, Westen).Karren[0], 6);
            var (h1, h2, h3) = (Neues(w, "Haus Eins"), Neues(w, "Haus Zwei"), Neues(w, "Haus Drei"));
            var steht = Haus(w, h2, Schaenke);
            steht.Karren[0].Karrennummer = 909;
            Ok(Los(w, steht));
            Ticken(sim, Um(sim, 12));
            Pruefe.Gleich(KarrenZustand.AmMarkt, steht.Karren[0].Zustand);
            // zwei wollen in dieser Minute hin, einer nach Hause – mit der höchsten Nummer
            var (eins, drei) = (Haus(w, h1, Schaenke), Haus(w, h3, Schaenke));
            (eins.Karren[0].Karrennummer, drei.Karren[0].Karrennummer) = (901, 902);
            foreach (var h in new[] { h1, h2, h3 }) w.KiAnmelden(h);
            var jetzt = sim.Zeit.VergangeneMinuten;
            sim.Tick();
            Pruefe.Gleich((KarrenZustand.ZumBetrieb, jetzt), (steht.Karren[0].Zustand, w.BuchungVon(steht.Karren[0])!.HaltBis!.Value), "die Rückfahrt zuerst");
            var (be, bd) = (w.BuchungVon(eins.Karren[0])!, w.BuchungVon(drei.Karren[0])!);
            Pruefe.Gleich((4, true), (be.Halt!.Value, be.Abfahrt >= jetzt), "dann die kleinere Nummer");
            Pruefe.Wahr(bd.Art == Buchungsart.DurchfahrtHin || bd.Ankunft > be.HaltBis, $"dann die größere ({bd.Art}, an {Uhr(bd.Ankunft)}, der erste {Zeiten(be)})");
        }),

        ("Marktbuchung: Handelsauftrag weicht zum Alten Markt aus und wird nach der Marktzeit abgelehnt; ist ein Stellplatz nur für Stunden belegt, bleibt es beim Heumarkt", () =>
        {
            (Simulation, Stadtwirtschaft, Betrieb) Voll(int stunde, int minute, bool ganz)
            {
                var (s, x, k) = Ringstadt(stunde, minute, hafen: false);
                var haus = Haus(x, k, Schaenke);
                Besetzen(x, Haus(x, k, Sueden).Karren[0], 4);
                Besetzen(x, Haus(x, k, Sueden).Karren[0], 5);
                if (ganz) Besetzen(x, Haus(x, k, Westen).Karren[0], 6);
                else Bis(x, Haus(x, k, Westen).Karren[0], 6, s.Zeit.VergangeneMinuten + 360);
                x.KarrenAutomatisch = true;
                return (s, x, haus);
            }
            var (sim, w, b) = Voll(10, 0, true);
            var anderer = w.AndererMarktVon(b, "Handkarren")!;
            var hin = w.Reisezeit(anderer.Hin, b.Karren[0]);
            Ok(w.Ausfuehren(b.Konto, new Handelsauftrag(b.Name, 0, Leer, Kauf)), $"an {new Spielzeit(sim.Zeit.VergangeneMinuten + hin).UhrzeitText}");
            Pruefe.Gleich(AlterMarkt, b.Karren[0].MarktKennung);
            var spaet = 20 * 60 + 1 - hin;
            (_, w, b) = Voll(spaet / 60, spaet % 60, true);
            Nein(w.Ausfuehren(b.Konto, new Handelsauftrag(b.Name, 0, Leer, Kauf)), "20:01");

            (sim, w, b) = Voll(10, 0, false);
            var (ziel, suche) = w.HinfahrtSuchen(b.Karren[0], sim.Zeit.VergangeneMinuten)!.Value;
            Pruefe.Gleich((Platz, 6), (ziel, suche.Buchung!.Halt!.Value));
            Pruefe.Wahr(suche.Buchung.Ankunft > sim.Zeit.VergangeneMinuten + 360, "wartet, bis der andere fort ist");
        }),

        ("Marktbuchung: jede Uhrzeit – auch nachts wird gebucht und angekommen, gehandelt erst ab 8 Uhr; die Fahrt dauert höchstens 360 Minuten", () =>
        {
            foreach (var stunde in new[] { 5, 21 })
            {
                var (sim, w, k) = Ringstadt(stunde);
                var b = Haus(w, k, Schaenke);
                Ok(Los(w, b), $"an {stunde:00}:32");
                Durch(sim, Um(sim, stunde, 32));
                Pruefe.Gleich(KarrenZustand.AmMarkt, b.Karren[0].Zustand);
                Nein(w.Ausfuehren(k, new KarrenHandeln(b.Name, 0, Leer, Kauf)), "");
            }
            var (s, x, konto) = Ringstadt(10);
            var weit = Haus(x, konto, Ort(-153.5, -81.3), art: Betriebsart.Mine);
            var fern = new[] { -81.3, -200, -280, -330, -380 }.SelectMany(z => new[] { -153.5, 0, 150, -300 }.Select(q => Ort(q, z))).FirstOrDefault(o =>
            {
                x.WegeFuerTestSetzen(weit, o);
                return x.HalteFuer(weit.Karren[0], Fahrziel.Betrieb(weit)).ToList() is { Count: > 0 } l && l.Min(h => x.Reisezeit(h.Hin, weit.Karren[0])) == 360;
            });
            Pruefe.Wahr(fern != default, "ein Hof mit Höchstdauer");
            x.WegeFuerTestSetzen(weit, fern);
            var jetzt = Um(s, 8);
            var bu = x.Marktbuchungen.Suchen(weit.Karren[0], Fahrziel.Betrieb(weit), Platz, jetzt).Buchung!;
            Pruefe.Gleich(jetzt + 360, bu.Ankunft);
            // in der engen Straße zählt sein Tempo, nicht die gekürzte Dauer
            var norden = x.HalteFuer(weit.Karren[0], Fahrziel.Betrieb(weit)).Any(h => h.Halt == 4 && h.Hin.Von == 0) && bu.Halt == 4;
            Pruefe.Wahr(!norden || bu.Fenster.Any(f => f.Strasse == 0 && (Math.Abs(bu.Ankunft - f.Von - 48.5) < 0.15 || Math.Abs(bu.Ankunft - f.Von - 37.05) < 0.15)), $"Straße 48,5 Minuten (aus der Bayenstraße 37,1) vor der Ankunft belegt: {string.Join("; ", bu.Fenster.Select(f => $"{f.Strasse} {f.Von - bu.Ankunft:0.0} {f.Bis - bu.Ankunft:0.0}"))} {fern}");
        }),

        ("Marktbuchung: großer Wagen zum Hafen – die Ausfahrt nach Norden wartet auf den Handkarren in der engen Straße (ab 665)", () =>
        {
            var (sim, w, k) = Ringstadt(12);
            var t = sim.Zeit.VergangeneMinuten / 1140 * 1140;
            var n = Haus(w, k, Norden).Karren[0];
            Besetzen(w, Haus(w, k, Sueden).Karren[0], 5);
            Besetzen(w, Haus(w, k, Westen).Karren[0], 6);
            var hinweg = w.Reisezeit(w.HalteFuer(n, Fahrziel.Betrieb(n.Heimat)).First(h => h.Halt == 4).Hin, n);
            var g = Haus(w, k, Ort(35.5, -8), "Großer Pferdekarren").Karren[0]; // ein anderer Hof: Vom selben käme der Abstand davor dazu (HofabstandTests)
            Bis(w, g, 0, t + 100_000);
            var s = w.Marktbuchungen.Suchen(n, Fahrziel.Betrieb(n.Heimat), Platz, t + 690 - hinweg, 20).Buchung!;
            Pruefe.Gleich((t + 690, t + 710), (s.Ankunft, s.HaltBis!.Value));
            w.Marktbuchungen.Eintragen(n, s);
            // die Ausfahrt nach Norden, wie sie auch zum Hafen führt
            var heim = w.Marktbuchungen.Suchen(g, Platz, Fahrziel.Betrieb(g.Heimat), t + 630, stand: null, spaetestens: null).Buchung!;
            Pruefe.Gleich((0, 665L), (heim.Nach, heim.HaltBis!.Value - t)); // der Plan nennt 666: Unsere Bahn endet Millimeter neben seiner, das kippt genau diese Rundung
        }),

        ("Marktbuchung: drei Pferdewagen stehen lange ohne Ende – am vierten Halt und auf der Durchfahrt ist alles frei", () =>
        {
            var (sim, w, k) = Ringstadt(12);
            var steht = new[] { 0, 1, 2 }.Select(h => Besetzen(w, Haus(w, k, Norden, h == 1 ? "Pferdekarren" : "Großer Pferdekarren").Karren[0], h)).ToList();
            foreach (var ort in new[] { Norden, Sueden, Westen })
                foreach (var typ in new[] { "Pferdekarren", "Großer Pferdekarren" })
                {
                    var karren = Haus(w, k, ort, typ).Karren[0];
                    var jetzt = sim.Zeit.VergangeneMinuten;
                    var hin = w.Marktbuchungen.Suchen(karren, Fahrziel.Betrieb(karren.Heimat), Platz, jetzt, 20).Buchung!;
                    Pruefe.Gleich((3, jetzt, 20L), (hin.Halt!.Value, hin.Abfahrt, hin.HaltBis!.Value - hin.Ankunft), typ);
                    var durch = w.Marktbuchungen.Suchen(karren, Fahrziel.Betrieb(karren.Heimat), Fahrziel.Markt(AlterMarkt), jetzt);
                    Pruefe.Wahr(durch.Ausgang == Suchausgang.BrauchtKeine || durch.Buchung!.Abfahrt == jetzt, "Durchfahrt");
                    foreach (var b in steht) Pruefe.Wahr(w.Marktbuchungen.Verletzt(b, hin) is null, "keine Regel verletzt");
                }
        }),

        ("Marktbuchung: Klappbrücke – eine Abfahrt, die vor der offenen Brücke stehen müsste, entfällt", () =>
        {
            var (sim, w, k) = Ringstadt(8);
            Pruefe.Wahr(w.Klappbruecke.Gibt, "Köln hat eine Klappbrücke");
            var b = Haus(w, k, Schaenke);
            var karren = b.Karren[0];
            w.WegeFuerTestSetzen(b, Ort(100, -200));
            Pruefe.Wahr(w.HalteFuer(karren, Fahrziel.Betrieb(b)).ToList() is { Count: > 0 } halte && halte.All(h => w.Klappbruecke.FuehrtUeber(h.Hin.Stuecke)), "ein Hof hinter der Brücke");
            var gehalten = 0;
            for (var o = w.Klappbruecke.NaechsteOeffnung(sim.Zeit.VergangeneMinuten)!.Value; gehalten < 3; o = w.Klappbruecke.NaechsteOeffnung(o.Bis)!.Value, gehalten++)
                foreach (var ab in Enumerable.Range(-6, 12).Select(i => o.Von + i * 5))
                {
                    if (ab < sim.Zeit.VergangeneMinuten) continue;
                    var s = w.Marktbuchungen.Suchen(karren, Fahrziel.Betrieb(b), Platz, ab).Buchung!;
                    var hin = w.HalteFuer(karren, Fahrziel.Betrieb(b)).First(h => h.Halt == s.Halt).Hin;
                    var minuten = w.Reisezeit(hin, karren);
                    Pruefe.Gleich(s.Abfahrt + minuten, s.Ankunft);
                    Pruefe.Wahr(w.Klappbruecke.Halt(hin.Stuecke, s.Abfahrt, minuten) is null, "steht nie vor der offenen Brücke");
                    if (s.Abfahrt > ab) Pruefe.Wahr(w.Klappbruecke.Halt(hin.Stuecke, s.Abfahrt - 1, minuten) is not null, "wartet nicht länger als nötig");
                }
        }),

        ("Marktbuchung: ein KI-Haus verkauft einen wartenden Karren nicht und gibt ihm keinen zweiten Auftrag", () =>
        {
            var (sim, w, _) = Ringstadt(10);
            var k = Neues(w, "Haus Rivale");
            var ki = w.KiAnmelden(k);
            var b = Haus(w, k, Schaenke);
            Ok(w.Ausfuehren(k, new KarrenKaufen(b.Name, "Handkarren")));
            Pruefe.Gleich("0,1", string.Join(",", ki.Verkaeufliche(b).Select(x => x.Nummer)));
            var karren = b.Karren[0];
            w.Marktbuchungen.Eintragen(karren, w.Marktbuchungen.Suchen(karren, Fahrziel.Betrieb(b), Platz, sim.Zeit.VergangeneMinuten + 30, 20).Buchung!);
            Pruefe.Gleich("1", string.Join(",", ki.Verkaeufliche(b).Select(x => x.Nummer)));
            Pruefe.Wahr(w.HandelsauftragVerboten(b, 0, Leer, Kauf) is not null, "kein zweiter Auftrag");
        }),

        ("Marktbuchung: ein Haus scheidet aus, sein Karren fährt gerade oder steht ohne Ende – in derselben Minute sind Straße und Halt frei", () =>
        {
            foreach (var steht in new[] { false, true })
            {
                var (sim, w, k) = Ringstadt(10);
                var zwei = Neues(w, "Haus Zwei");
                var (a, b) = (Haus(w, zwei, Schaenke), Haus(w, k, Schaenke));
                Besetzen(w, Haus(w, k, Sueden).Karren[0], 5);
                Besetzen(w, Haus(w, k, Westen).Karren[0], 6);
                Ok(Los(w, a));
                Ticken(sim, Um(sim, steht ? 11 : 10, 20));
                Pruefe.Gleich(steht ? KarrenZustand.AmMarkt : KarrenZustand.ZumMarkt, a.Karren[0].Zustand);
                Nein(Los(w, b), "kein Halt frei");
                zwei.IstBankrott = true;
                w.ToteBetriebeFreigeben();
                Ok(Los(w, b), "fährt zum Markt");
                Pruefe.Gleich((4, sim.Zeit.VergangeneMinuten), (w.BuchungVon(b.Karren[0])!.Halt!.Value, w.BuchungVon(b.Karren[0])!.Abfahrt));
            }
        }),

        ("Fahrweite zur Stadtmitte: Haustür an der Rheingasse Nord, 6 m bis zur Straßenmitte und 20 m bis zur Platzkante – 34 Minuten", () =>
        {
            var (_, w, _) = Ringstadt(10);
            // Eingang (Mitte der Vorderkante) bei 31/64,5: die Straßenmitte liegt bei x = 37, die Platzkante bei z = 84,5
            var haus = new[] { 0.0, 90, 180, 270 }.Select(d => new Hausflaeche(27, 64.5, 8, 8, d)).First(f => Math.Abs(f.Eingang.X - 31) < 0.01);
            Pruefe.Gleich(34, w.MinutenZurStadtmitte(haus)!.Value);
        }),

        ("Heumarkt: keine Fahrt zum neuen Platz wird um einen Brunnen umgeleitet, und keine findet einen Parkplatz des alten Platzes", () =>
        {
            var (_, w, k) = Stadt(10);
            var alte = w.Karte!.Marktplaetze.Where(m => m.Katalog != Stadtkarte.MarktringKatalog).ToList();
            Pruefe.Gleich("MarktNord,MarktDeutz", string.Join(",", alte.Select(m => m.Kennung)));
            Pruefe.Wahr(Marktring.Fuer(w.Karte!) is not null, "der neue Platz");
            foreach (var typ in new[] { "Handkarren", "Pferdekarren", "Großer Pferdekarren" })
                foreach (var ort in new[] { Schaenke, Norden, Sueden, Westen, Nah })
                {
                    var karren = Haus(w, k, ort, typ).Karren[0];
                    foreach (var (halt, hin, heim) in w.HalteFuer(karren, Fahrziel.Betrieb(karren.Heimat)))
                    {
                        // auf dem Pflaster liegt nur die Bahn des Ringes
                        var klasse = Karrenmasse.Klasse(typ);
                        if (hin.Ring is { } r)
                            foreach (var p in hin.Punkte.Where(p => Math.Abs(p.X - 16) < 12 && Math.Abs(p.Z - 97.5) < 13))
                                Pruefe.Wahr(r.Ganz.Punkte.Any(q => Math.Abs(q.X - p.X) < 0.3 && Math.Abs(q.Z - p.Z) < 0.3), $"{typ} nach Halt {halt}: {p.X:0.0}/{p.Z:0.0}");
                        else Pruefe.Wahr(klasse == Karrenklasse.Handkarren, "Pferdewagen fahren den Ring");
                        foreach (var f in new[] { hin, heim })
                            Pruefe.Wahr(Marktparkplaetze.Zufahrt(f.Punkte.Select(p => new Vector2((float)p.X, (float)p.Z)).ToArray(), typ) is null, "kein Parkplatz am Heumarkt");
                    }
                }
        }),

        ("Marktbuchung: Speichern und Laden mitten in einer Partie in Köln – beim Warten, Fahren und Halten läuft sie gleich weiter", () =>
        {
            var (sim, spieler) = Koelnpartie(7);
            var w = sim.Wirtschaft!;
            var gesehen = new HashSet<string>();
            for (var i = 0; i < 4 * 1140 && gesehen.Count < 3; i++)
            {
                Fahren(w, spieler, i);
                sim.Tick();
                var jetzt = sim.Zeit.VergangeneMinuten;
                string? Lage(Marktbuchung b) => b.Erledigt ? null : !b.Losgefahren ? "wartet" : b.Halt is null || jetzt < b.Ankunft ? "fährt" : b.OhneEnde ? "steht ohne Ende" : null;
                if (w.Marktbuchungen.Alle.Select(Lage).FirstOrDefault(l => l is not null && !gesehen.Contains(l)) is not { } lage) continue;
                gesehen.Add(lage);
                var text = Speicherung.Speichern(sim, spieler, new DateTime(2026, 1, 1));
                var (kopie, k2) = Speicherung.Laden(text);
                Pruefe.Gleich(text, Speicherung.Speichern(kopie, k2, new DateTime(2026, 1, 1)), $"{lage}: gleich gespeichert");
                for (var j = 0; j < 1140; j++)
                {
                    sim.Tick();
                    kopie.Tick();
                }
                Pruefe.Gleich(Zustandspruefsumme.Berechnen(sim), Zustandspruefsumme.Berechnen(kopie), $"{lage}: nach einem Tag");
            }
            Pruefe.Gleich("fährt,steht ohne Ende,wartet", string.Join(",", gesehen.OrderBy(x => x, StringComparer.Ordinal)));
        }),

        ("Marktbuchung: zufällige Partie in Köln, 20 Jahre, alle Karren automatisch – kein Paar von Buchungen verletzt eine Regel", () => Partielauf(11, false)),
        ("Marktbuchung: zufällige Partie in Köln, 20 Jahre, ein Haus fährt selbst und lässt Karren stehen – kein Paar von Buchungen verletzt eine Regel", () => Partielauf(7, true)),
        ("Marktbuchung: dichter Verkehr am Heumarkt, 20 Jahre, 13 Betriebe mit allen Karrenarten, einer selbst gefahren – kein Paar von Buchungen verletzt eine Regel", () => DichterVerkehr()),

        ("Marktbuchung: dichter Verkehr am Heumarkt in Köln, 20 Jahre, 13 Betriebe mit allen Karrenarten, einer selbst gefahren – kein Paar von Buchungen verletzt eine Regel", () => DichterVerkehr(koeln: true)),
    };

    static readonly Lazy<Stadtkarte> Koeln = new(() => Stadtkarte.AusDatei(Datenpfad.Karte("koeln")));

    static (Simulation Sim, Konto Spieler) Koelnpartie(int startwert) => Partieaufbau.Erstellen(
        Partieeinstellungen.Standard with { Siegbedingung = Siegbedingung.Endlos, Zufallsstartwert = startwert }, Wirtschaftsdaten.AusDatei(Datenpfad.Wirtschaft()), new NeuePartie(Rivalen: 7), karte: Koeln.Value);

    /// <summary>Der Spieler fährt selbst: morgens und mittags hin, heim nach 60 Minuten, am nächsten Tag oder (jeder dritte Karren) lange nicht.</summary>
    internal static void Fahren(Stadtwirtschaft w, Konto spieler, int minute)
    {
        if (!spieler.IstAktiv) return;
        w.KarrenAutomatisch = false;
        if (minute % 30 != 0) return;
        foreach (var b in w.Betriebe.Where(b => b.Konto == spieler && b.Karren.Count > 0).ToList())
            for (var i = 0; i < b.Karren.Count; i++)
            {
                var karren = b.Karren[i];
                if (karren.Zustand == KarrenZustand.AmBetrieb && karren.Buchung is null) w.Ausfuehren(spieler, new KarrenLosschicken(b.Name, new[] { i }, null));
                else if (karren.Zustand == KarrenZustand.AmMarkt && karren.Buchung is { OhneEnde: true } bu
                         && w.Uhr.VergangeneMinuten - bu.Ankunft >= (bu.Nummer % 3) switch { 0 => 60, 1 => 1140, _ => 5000 })
                    w.Ausfuehren(spieler, new KarrenZurueck(b.Name, new[] { i }));
            }
    }

    /// <summary>Zählt und prüft nach jeder Minute die neuen Buchungen gegen alle anderen.</summary>
    sealed class Zaehler
    {
        private readonly HashSet<Marktbuchung> _gesehen = new(ReferenceEqualityComparer.Instance);
        private readonly List<Marktbuchung> _offen = new();
        public int Zahl, Direkt, OhneEnde, Daheim;
        public long Paare;

        public void Pruefen(Simulation sim)
        {
            var w = sim.Wirtschaft!;
            var alle = w.Marktbuchungen.Alle;
            foreach (var b in alle)
            {
                if (!_gesehen.Add(b)) continue;
                Zahl++;
                if (b.OhneEnde) OhneEnde++;
                if (b.Abfahrt == b.Anfrage) Direkt++;
                foreach (var a in alle)
                {
                    if (ReferenceEquals(a, b) || a.Karrennummer == b.Karrennummer) continue;
                    Paare++;
                    Pruefe.Wahr(w.Marktbuchungen.Verletzt(a, b) is null && w.Marktbuchungen.Verletzt(b, a) is null,
                        $"{sim.Zeit.DatumText}: {w.Marktbuchungen.Verletzt(a, b)}{w.Marktbuchungen.Verletzt(b, a)} zwischen {a.Nummer} ({a.Klasse}, Halt {a.Halt}, {Zeiten(a)}) und {b.Nummer} ({b.Klasse}, Halt {b.Halt}, {Zeiten(b)})");
                }
            }
            // unabhängig von den Regeln der Suche: je Karren eine Buchung, je Halt ein Karren (aus den gerechneten Bahnen), und jede endliche Fahrt kommt an
            var jetzt = sim.Zeit.VergangeneMinuten;
            Pruefe.Gleich(alle.Count(b => !b.Erledigt), alle.Where(b => !b.Erledigt).Select(b => b.Karrennummer).Distinct().Count(), $"{sim.Zeit.DatumText}: ein Karren mit zwei Buchungen");
            var stehen = alle.Where(b => !b.Erledigt && b.Losgefahren && b.Halt is not null && b.Ankunft <= jetzt && (b.OhneEnde || jetzt < b.HaltBis)).ToList();
            for (var i = 0; i < stehen.Count; i++)
                for (var j = 0; j < i; j++)
                    if (Steht(w, stehen[i]) is var p && Steht(w, stehen[j]) is var q)
                        Pruefe.Wahr(Math.Abs(p.X - q.X) + Math.Abs(p.Z - q.Z) > 2, $"{sim.Zeit.DatumText}: {stehen[i].Nummer} und {stehen[j].Nummer} stehen beide bei {p.X:0.0}/{p.Z:0.0}");
            // eine gebuchte Abfahrt, auch eine verschobene, bleibt nie überfällig liegen
            foreach (var b in alle)
                if (!b.Erledigt && !b.Losgefahren && b.Karren is { } wer && w.KarrenGibtEs(wer) && ReferenceEquals(w.BuchungVon(wer), b))
                    Pruefe.Wahr(jetzt <= b.Abfahrt + 1, $"{sim.Zeit.DatumText}: {wer.Heimat.Name} wartet seit {jetzt - b.Abfahrt} Minuten über seine Abfahrt hinaus ({Zeiten(b)})");
            _offen.AddRange(alle.Where(b => !_offen.Contains(b) && !b.Erledigt && b.Losgefahren));
            foreach (var b in _offen.ToList())
            {
                if (b.Karren is not { } k || !w.KarrenGibtEs(k) || !ReferenceEquals(w.BuchungVon(k), b)) _offen.Remove(b); // ausgeschieden, ersetzt (Ausfahrt nachgebucht) oder am Ziel
                else if ((b.Halt is null ? b.Ankunft : b.Daheim) is { } ende)
                {
                    Pruefe.Wahr(jetzt <= ende + 1, $"{sim.Zeit.DatumText}: {k.Heimat.Name} ist seit {jetzt - ende} Minuten überfällig ({Zeiten(b)})");
                    if (jetzt >= ende) Daheim++;
                }
            }
            // wer am Heumarkt steht, hat einen gebuchten Halt
            foreach (var karren in w.Betriebe.SelectMany(b => b.Karren))
                if (karren.Zustand == KarrenZustand.AmMarkt && karren.MarktKennung == Heumarkt)
                    Pruefe.Wahr(karren.Buchung is { Halt: not null }, $"{sim.Zeit.DatumText}: {karren.Heimat.Name} steht ohne Buchung am Heumarkt");
        }

        /// <summary>Wo der Karren laut seiner Bahn steht.</summary>
        private static Bahnpunkt Steht(Stadtwirtschaft w, Marktbuchung b) => w.Karrenbahn(b.Karren!)!.MinBy(p => Math.Abs(p.Minute - b.Ankunft));

        public string Text => $"{Zahl} Buchungen, {Direkt} ohne Warten, {Paare} Paare, {OhneEnde} ohne Ende";
    }

    static void Partielauf(int startwert, bool selbst)
    {
        var (sim, spieler) = Koelnpartie(startwert);
        var z = new Zaehler();
        for (var i = 0; i < 20 * 1140; i++)
        {
            if (selbst) Fahren(sim.Wirtschaft!, spieler, i);
            sim.Tick();
            z.Pruefen(sim);
        }
        Pruefe.Wahr(z.Zahl > 100 && z.Paare > 100 && (!selbst || z.OhneEnde > 4), z.Text); // gemessen 281 bzw. 440 Buchungen, 6 ohne Ende (die Karren stehen im Mittel zwei Tage)
    }

    /// <summary>Betriebe rund um den Platz, die ihre Karren den ganzen Tag schicken – viel mehr Verkehr als in einer Partie.</summary>
    static void DichterVerkehr(bool koeln = false)
    {
        var (sim, w, k) = koeln ? Stadt(8) : Ringstadt(8);
        // in Köln Höfe an der Rheingasse (Westen und Osten), der Hohen Straße, der Severinstraße und der Bayenstraße; auf der Prüfkarte dazu die in der engen Straße
        var orte = koeln ? new[] { Schaenke, Norden, Sueden, Westen, Ort(38.5, 110), Ort(-10.7, 88), Ort(18, 55.5) }
            : new[] { Schaenke, Norden, Sueden, Westen, Ort(35.5, 74), Ort(4.5, 111.5), Ort(8.5, 111.5) };
        var arten = new[] { "Handkarren", "Pferdekarren", "Großer Pferdekarren" };
        var haeuser = Enumerable.Range(0, 13).Select(i => Haus(w, i == 0 ? k : Neues(w, $"Haus {i + 1}"), orte[i % orte.Length], arten[i % 3])).ToList();
        foreach (var b in haeuser.Skip(1)) w.KiAnmelden(b.Konto);
        var z = new Zaehler();
        var wuerfel = new Random(5);
        var leer = new Dictionary<string, int>();
        var ware = new Dictionary<string, int> { ["Silberring"] = 1 };
        for (var i = 0; i < 20 * 1140; i++)
        {
            Fahren(w, k, i);
            foreach (var b in haeuser.Skip(1))
                if (b.Konto.IstAktiv && b.Karren.Count > 0 && b.Karren[0] is { Zustand: KarrenZustand.AmBetrieb, Buchung: null } && wuerfel.Next(60) == 0)
                {
                    if (b.ImLager("Silberring") == 0) b.Einlagern("Silberring", 1);
                    w.Ausfuehren(b.Konto, new Handelsauftrag(b.Name, 0, ware, leer));
                }
            sim.Tick();
            z.Pruefen(sim);
        }
        Pruefe.Wahr(z.Zahl > (koeln ? 450 : 800) && z.Direkt < z.Zahl / 5 && z.OhneEnde > 4, z.Text); // Köln: gemessen 529 Buchungen (die Fahrten sind dort doppelt so lang), 36 ohne Warten, 7 ohne Ende; Prüfkarte: gemessen 993 Buchungen, nur 93 ohne Warten, 7 ohne Ende
    }
}
