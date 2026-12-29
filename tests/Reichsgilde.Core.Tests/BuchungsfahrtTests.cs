using System.Numerics;
using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Wirtschaft;
using static MarktbuchungTests;
using Rechteck = Reichsgilde.Marktflaeche.Rechteck;

/// <summary>
/// Gebuchte Fahrten zum Heumarkt im Bild (<see cref="Buchungsfahrt"/>): Der gezeichnete Zugpunkt steht dort, wo die Karrenbahn des Kerns ihn hat, kein festes Stück ist gerundet,
/// er steht zur richtigen Minute sichtbar am Halt, läuft nicht rückwärts (außer beim Zurücksetzen des Handkarrens), dreht sich nicht auf der Stelle, und das Bild hängt nur an der Minute.
/// </summary>
static class BuchungsfahrtTests
{
    internal static readonly string[] Arten = ["Handkarren", "Pferdekarren", "Großer Pferdekarren"];
    internal static readonly (string Name, (Kartenort, Kartenort) Ort)[] Hoefe =
        [("Schänke", Schaenke), ("Norden", Norden), ("Westen", Westen), ("Süden", Sueden), ("Severinstraße", MarktbuchungTests.Ort(-10.7, 88))];

    /// <summary>Jede Karrenart von jedem Hof: die ganze Fahrt hin, 20 Minuten Halt und heim.</summary>
    internal static IReadOnlyList<Probefahrt> Fahrten() => _fahrten.Value;
    /// <summary>Der Versatz auf den Straßen der Karte wie im Spiel (Stadtansicht.Karrenbahn).</summary>
    internal static Func<Vector2, float> Spur => _spur.Value;
    static readonly Lazy<Func<Vector2, float>> _spur = new(() => Buchungsfahrt.SpurAuf(Stadt(8).W.Karte!.Wege, 0.9f));
    static readonly Lazy<IReadOnlyList<Probefahrt>> _fahrten = new(() => Rechnen().ToList());
    internal record Probefahrt(string Name, string Typ, (Kartenort, Kartenort) Hof, Marktbuchung B, IReadOnlyList<Bahnpunkt> Bahn, Buchungsfahrt F);

    static IEnumerable<Probefahrt> Rechnen()
    {
        foreach (var typ in Arten)
            foreach (var (name, ort) in Hoefe)
            {
                var (sim, w, k) = Stadt(8);
                var karren = Haus(w, k, ort, typ).Karren[0];
                w.Marktbuchungen.Eintragen(karren, w.Marktbuchungen.Suchen(karren, Fahrziel.Betrieb(karren.Heimat), Fahrziel.Markt(Heumarkt), sim.Zeit.VergangeneMinuten + 10, 20).Buchung!);
                var bahn = w.Karrenbahn(karren)!;
                yield return new($"{typ}, {name}", typ, ort, w.BuchungVon(karren)!, bahn, new(bahn, typ, Wegbogen.Gespann(typ), 0.9f, Fahrtende.Hof, Fahrtende.Hof, null, null, Spur));
            }
    }

    /// <summary>Der Große Pferdekarren von einem Hof an der engen Straße (Prüfkarte, 8,5/111,5 am Malzbüchel).</summary>
    static Probefahrt EngsterHof()
    {
        var (sim, w, k) = Ringstadt(8);
        const string typ = "Großer Pferdekarren";
        var ort = MarktbuchungTests.Ort(8.5, 111.5);
        var karren = Haus(w, k, ort, typ).Karren[0];
        w.Marktbuchungen.Eintragen(karren, w.Marktbuchungen.Suchen(karren, Fahrziel.Betrieb(karren.Heimat), Fahrziel.Markt(Heumarkt), sim.Zeit.VergangeneMinuten + 10, 20).Buchung!);
        var bahn = w.Karrenbahn(karren)!;
        return new($"{typ}, Malzbüchel", typ, ort, w.BuchungVon(karren)!, bahn, new(bahn, typ, Wegbogen.Gespann(typ), 0.9f, Fahrtende.Hof, Fahrtende.Hof));
    }

    /// <summary>Was auf dem Heumarkt steht (Plan des Platzes, Mitte 16/97,5): acht Stände am Mittelgang, vier Eckstände mit ihren Planen (3,30 × 2 m) und der Ziehbrunnen.</summary>
    internal static readonly List<(string Name, Rechteck Ort)> Aufbauten = Staende().ToList();

    static IEnumerable<(string, Rechteck)> Staende()
    {
        const float x = 16f, z = 97.5f, h = 0.70710678f;
        foreach (var (a, b) in new[] { (-1, -1), (-1, 1), (1, -1), (1, 1) })
        {
            foreach (var weit in new[] { 2.80f, 6.25f }) yield return ($"Stand {4 * a}/{weit * b}", new(x + 4 * a, z + weit * b, 0, 1, 1.65f, 1f));
            yield return ($"Eckstand {a}/{b}", new(x + 15.95f * a, z + 16.95f * b, h, -h * a * b, 1.65f, 1f));
        }
        yield return ("Brunnen", new(x, z, 1, 0, 1.1f, 1.1f));
    }

    /// <summary>Fährt jede gebuchte Fahrt nach, wie das Bild sie zeigt: Kein Wagen berührt Stände oder Brunnen des Platzes. Gibt den kleinsten Abstand zurück.</summary>
    internal static float FreiAmRing() => _frei.Value;
    static readonly Lazy<float> _frei = new(FreiRechnen); // mehrere Tests fragen danach
    static float FreiRechnen()
    {
        var (luft, brunnen) = (9f, 9f);
        foreach (var (name, typ, f) in Fahrten().Select(p => (p.Name, p.Typ, p.F)).Concat(HeumarktPruefzielTests.Durchfahrten()))
        {
            var lauf = Wegbogen.Gespann(typ);
            for (var s = f.Bereich.Von; s <= f.Bereich.Bis; s += 0.1f)
            {
                f.Stellen(lauf, s);
                if (Math.Abs(lauf.ZugX - 16) > 26 || Math.Abs(lauf.ZugZ - 97.5) > 27) continue;
                var huellen = Marktparkraum.Huellen(lauf, typ);
                var hier = Marktparkraum.Abstand(huellen, Aufbauten, 1f).Abstand;
                var amBrunnen = Marktparkraum.Abstand(huellen, [Aufbauten[^1]], 9f).Abstand;
                Pruefe.Wahr(amBrunnen > 0.15f, $"{name}: {amBrunnen:0.00} m neben dem Brunnen bei {lauf.ZugX:0.0}/{lauf.ZugZ:0.0}"); // dieselbe Grenze wie an den alten Plätzen
                brunnen = Math.Min(brunnen, amBrunnen);
                Pruefe.Wahr(hier > 0.1f, $"{name}: {hier:0.00} m neben einem Stand bei {lauf.ZugX:0.0}/{lauf.ZugZ:0.0}");
                luft = Math.Min(luft, hier);
            }
        }
        Console.WriteLine($"HEUMARKT Brunnen {brunnen:0.00} m, alles {luft:0.00} m");
        return luft;
    }

    /// <summary>Die Ecken eines freien Stücks wie im Spiel ausgeholt (Stadtansicht.KarrenWegAusholen): enge Straßenecken und, mit <paramref name="bogen"/>, der Bogen bis an den Hofanker.</summary>
    internal static Func<Vector2[], Vector2[]> Hofbogen(Kartenort hof, bool bogen) => linie =>
    {
        var weg = Wegbogen.Ausholen(linie, 9f, (_, _) => true);
        if (!bogen) return weg;
        var ort = new Vector2((float)hof.X, (float)hof.Z);
        if (Vector2.Distance(weg[0], ort) < 3f) weg = Wegbogen.Hofbogen(weg, _ => true);
        if (Vector2.Distance(weg[^1], ort) < 3f) weg = Wegbogen.Hofbogen(weg.Reverse().ToArray(), _ => true).Reverse().ToArray();
        return weg;
    };

    /// <summary>Dieselben Fahrten mit den Hofwegen, die das Spiel neben seinen Hindernissen wirklich ausgeholt hat (<see cref="KarrenhofwegeImSpiel"/>), hin und heim eingesetzt wie dort.</summary>
    static IEnumerable<(string, string, Marktbuchung, string, Buchungsfahrt)> WieImSpiel()
    {
        foreach (var typ in Arten)
            foreach (var (name, wege) in KarrenhofwegeImSpiel.Hoefe)
            {
                var (sim, w, k) = Stadt(8);
                var (anker, tor) = (wege[0].Roh[0], wege[0].Roh[1]);
                var karren = Haus(w, k, (new(anker.X, anker.Y), new(tor.X, tor.Y)), typ).Karren[0];
                w.Marktbuchungen.Eintragen(karren, w.Marktbuchungen.Suchen(karren, Fahrziel.Betrieb(karren.Heimat), Fahrziel.Markt(Heumarkt), sim.Zeit.VergangeneMinuten + 10, 20).Buchung!);
                var (einsetzen, enden) = (Buchungsfahrt.Hofwege(wege), 0);
                var f = new Buchungsfahrt(w.Karrenbahn(karren)!, typ, Wegbogen.Gespann(typ), 0.9f, Fahrtende.Hof, Fahrtende.Hof, null, linie =>
                {
                    var neu = einsetzen(linie);
                    if (!neu.SequenceEqual(linie)) enden++;
                    return neu;
                }, Spur);
                Pruefe.Wahr(enden >= 2, $"{typ}, {name}: Der Weg aus dem Spiel passt nur an {enden} Enden");
                yield return ($"{typ}, {name}", typ, w.BuchungVon(karren)!, "Hofwege aus dem Spiel", f);
            }
    }

    /// <summary>
    /// Dreht sich das Tier auf den gebuchten Fahrten, hin und zurück und auf der ganzen Strecke, bei Tempo 4 und 15 Bildern je Sekunde höchstens so weit (Grad) in einem Bild: der Kurs und bei Pferden auch die Deichsel? Mit und ohne
    /// die Bögen an Hof und Straßenecken, mit drei Startphasen; dazu jeder Wagen mit 0,57 m je Bild (der Große, 24.12.2026 im Spiel gemessen).
    /// </summary>
    internal static void RuhigAmRing(float grad)
    {
        var (schlimm, wo, amKurs, anDerDeichsel) = (0f, "", 0f, 0f);
        foreach (var (name, typ, b, was, f) in Fahrten().SelectMany(p => new[]
                {
                    (p.Name, p.Typ, p.B, "ohne Bögen", p.F),
                    (p.Name, p.Typ, p.B, "Straßenecken ausgeholt", new Buchungsfahrt(p.Bahn, p.Typ, Wegbogen.Gespann(p.Typ), 0.9f, Fahrtende.Hof, Fahrtende.Hof, null, Hofbogen(p.Hof.Item1, false), Spur)),
                    (p.Name, p.Typ, p.B, "mit Hofbogen", new Buchungsfahrt(p.Bahn, p.Typ, Wegbogen.Gespann(p.Typ), 0.9f, Fahrtende.Hof, Fahrtende.Hof, null, Hofbogen(p.Hof.Item1, true), Spur)),
                }).Concat(WieImSpiel()))
            {
                var (hier, hierWo) = (0f, "");
                foreach (var weit in new[] { (float)b.Karren!.Daten.Tempo * 4 / 15, 0.57f })
                    for (var phase = 0; phase < 3; phase++)
                    {
                        var lauf = Wegbogen.Gespann(typ);
                        (Vector2 Kurs, Vector2 Deichsel)? vor = null;
                        var bild = weit / b.Karren!.Daten.MeterJeMinute; // Bild für Bild nach der Uhr, wie im Spiel
                        for (var m = b.Abfahrt + phase * bild / 3; m <= b.Daheim!.Value; m += bild)
                        {
                            if (!f.Sichtbar(m)) continue;
                            var schritt = Math.Abs(f.Gezeigt(m) - f.Gezeigt(Math.Max(m - bild, b.Abfahrt)));
                            Pruefe.Wahr(schritt <= weit * 1.4f, $"{name}, {was}: springt {schritt:0.00} m statt {weit:0.00} m bei {f.Bahn(f.Gezeigt(m)).Zug}");
                            f.Stellen(lauf, f.Gezeigt(m));
                            // Der Zieher geht in Richtung des Kurses, Pferde stehen in Richtung der Deichsel (Stadtansicht.GespannKurs)
                            var (kurs, deichsel) = (new Vector2((float)lauf.KursX, (float)lauf.KursZ), new Vector2((float)lauf.DeichselX, (float)lauf.DeichselZ));
                            if (vor is { } v)
                            {
                                var (k, d) = (Grad(kurs, v.Kurs), typ == "Handkarren" ? 0f : Grad(deichsel, v.Deichsel));
                                amKurs = Math.Max(amKurs, k);
                                anDerDeichsel = Math.Max(anDerDeichsel, d);
                                if (Math.Max(k, d) is var dreht && dreht > hier)
                                    (hier, hierWo) = (dreht, $"{name}, {was}: {(d > k ? "Die Deichsel" : "Der Kurs")} dreht {dreht:0.0} Grad in einem Bild ({weit:0.00} m) bei {lauf.ZugX:0.0}/{lauf.ZugZ:0.0}");
                            }
                            vor = (kurs, deichsel);
                        }
                    }
                if (hier > grad) Console.WriteLine($"RUHIG {hierWo}");
                if (hier > schlimm) (schlimm, wo) = (hier, hierWo);
            }
        Console.WriteLine($"RUHIG größte Drehung: {wo}; Kurs {amKurs:0.0}, Deichsel der Pferdekarren {anDerDeichsel:0.0} Grad");
        Pruefe.Wahr(schlimm <= grad, wo);
    }

    static float Grad(Vector2 a, Vector2 b) => MathF.Acos(Math.Clamp(Vector2.Dot(a, b) / a.Length() / b.Length(), -1, 1)) * 180 / MathF.PI;

    static Vector2 Ort(Bahnpunkt p) => new((float)p.X, (float)p.Z);

    static Vector2 Kernort(IReadOnlyList<Bahnpunkt> bahn, int i, double minute)
    {
        var (a, b) = (bahn[i], bahn[i + 1]);
        return Vector2.Lerp(Ort(a), Ort(b), (float)((minute - a.Minute) / (b.Minute - a.Minute)));
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Buchungsfahrt: Bild und Karrenbahn liegen auf enger Straße und Platz höchstens 0,05 m auseinander, kein fester Punkt ist gerundet", () =>
        {
            foreach (var (name, _, _, _, bahn, f) in Fahrten())
            {
                var (weit, wo, fest) = (0f, "", 0);
                for (var i = 0; i + 1 < bahn.Count; i++)
                {
                    if (!bahn[i].Fest || !bahn[i + 1].Fest || bahn[i + 1].Minute - bahn[i].Minute < 1e-9) continue;
                    fest++;
                    foreach (var t in new[] { 0.001, 0.25, 0.5, 0.75, 0.999 })
                    {
                        var minute = bahn[i].Minute + (bahn[i + 1].Minute - bahn[i].Minute) * t;
                        var d = Vector2.Distance(f.Bahn(f.MeterBei(minute)).Zug, Kernort(bahn, i, minute));
                        if (d > weit) (weit, wo) = (d, $"{bahn[i].X:0.0}/{bahn[i].Z:0.0}");
                    }
                }
                Pruefe.Wahr(fest > 100, $"{name}: {fest} feste Stücke");
                Pruefe.Wahr(weit <= 0.05f, $"{name}: {weit:0.000} m bei {wo}");
            }
        }),

        ("Buchungsfahrt: Der Karren steht von der Ankunft bis zur Abfahrt sichtbar am Halt; vor der Abfahrt und nach der Heimkehr ist er nicht zu sehen", () =>
        {
            foreach (var (name, _, _, b, bahn, f) in Fahrten())
            {
                var halt = Ort(bahn.Last(p => p.Minute <= b.Ankunft + 1e-6));
                for (double m = b.Ankunft; m <= b.HaltBis; m += 0.5)
                {
                    Pruefe.Wahr(f.Sichtbar(m), $"{name}: Minute {m - b.Ankunft:0.0} nach der Ankunft nicht zu sehen");
                    Pruefe.Wahr(Vector2.Distance(f.Bahn(f.Gezeigt(m)).Zug, halt) < 0.05f, $"{name}: Minute {m - b.Ankunft:0.0} nach der Ankunft nicht am Halt");
                }
                Pruefe.Wahr(!f.Sichtbar(b.Abfahrt - 1) && !f.Sichtbar(b.Daheim!.Value + 1), $"{name}: daheim zu sehen");
                Pruefe.Gleich(2, f.Abschnitte.Count);
            }
        }),

        ("Buchungsfahrt: Der Zugpunkt springt nicht und läuft nur beim Zurücksetzen des Handkarrens rückwärts; kein Zugtier dreht sich auf der Stelle", () =>
        {
            foreach (var (name, typ, _, _, _, f) in Fahrten())
            {
                var (rueck, sprung, dreh, wo) = (0f, 0f, 0f, "");
                var lauf = Wegbogen.Gespann(typ);
                (Vector2 Zug, Vector2 Kurs, Vector2 Tier)? vor = null;
                for (var s = f.Bereich.Von; s <= f.Bereich.Bis; s += 0.05f)
                {
                    var (zug, kurs) = f.Bahn(s);
                    f.Stellen(lauf, s);
                    var tier = new Vector2((float)lauf.KursX, (float)lauf.KursZ);
                    if (vor is { } v)
                    {
                        var vorwaerts = Vector2.Dot(zug - v.Zug, Vector2.Normalize(kurs + v.Kurs));
                        if (f.Zurueck(s)) Pruefe.Wahr(typ == "Handkarren", $"{name}: fährt rückwärts");
                        else if (!f.Zurueck(s - 0.05f) && vorwaerts < 0) rueck -= vorwaerts;
                        sprung = Math.Max(sprung, Vector2.Distance(zug, v.Zug));
                        var grad = MathF.Acos(Math.Clamp(Vector2.Dot(Vector2.Normalize(tier), Vector2.Normalize(v.Tier)), -1, 1)) * 180 / MathF.PI;
                        if (grad > dreh) (dreh, wo) = (grad, $"{zug.X:0.0}/{zug.Y:0.0}");
                    }
                    vor = (zug, kurs, tier);
                }
                Pruefe.Wahr(rueck < 0.01f, $"{name}: {rueck:0.000} m rückwärts");
                Pruefe.Wahr(sprung < 0.08f, $"{name}: Sprung {sprung:0.00} m auf 0,05 m");
                Pruefe.Wahr(dreh <= 10f, $"{name}: dreht {dreh:0.0} Grad auf 0,05 m bei {wo}");
            }
        }),

        ("Buchungsfahrt: Das Bild hängt nur an der Minute – nach dem Laden, Vorspulen oder Tempowechsel steht das Gespann genau wie ohne", () =>
        {
            foreach (var (name, typ, _, b, _, f) in Fahrten())
            {
                var (laufend, neu) = (Wegbogen.Gespann(typ), Wegbogen.Gespann(typ));
                for (double m = b.Abfahrt; m <= b.Daheim!.Value; m += 0.37) f.Stellen(laufend, f.Gezeigt(m)); // Bild für Bild
                foreach (var teil in new[] { 0.9, 0.2, 0.55, 0.7 }) // hin und her
                {
                    var meter = f.Laenge * (float)teil;
                    f.Stellen(laufend, meter);
                    f.Stellen(neu = Wegbogen.Gespann(typ), meter);
                    Pruefe.Wahr(laufend.KursX == neu.KursX && laufend.DeichselX == neu.DeichselX && laufend.ZugX == neu.ZugX && laufend.ZugZ == neu.ZugZ, $"{name}: andere Haltung bei {meter:0} m");
                }
            }
        }),

        ("Buchungsfahrt: Der größte Wagen kommt aus dem engsten Hof (Malzbüchel) – sichtbar erst nach seiner ganzen Länge, ohne die eigene Hauswand zu berühren", () =>
        {
            // Köln hat seit dem 27.12.2026 kein Bauland mehr an den engen Straßen: der Hof an der engen Straße der Prüfkarte
            var (name, typ, _, _, _, f) = EngsterHof();
            var (vorn, hinten) = Karrenabstand.KarrenGespann(typ);
            Pruefe.Wahr(Math.Abs(f.Bereich.Von - (vorn + hinten)) < 0.05f, $"{name}: sichtbar ab {f.Bereich.Von:0.00} m");
            Rechteck[] haus = [new(8.5f, 119f, 1, 0, 8, 6)]; // Grundstück 16 × 14 m, Hauswand 2 m hinter der Straßenkante (z 113)
            var (lauf, wagen, ladung) = (Wegbogen.Gespann(typ), float.MaxValue, float.MaxValue);
            for (var s = f.Bereich.Von; s <= f.Bereich.Bis; s += 0.05f)
            {
                f.Stellen(lauf, s);
                wagen = Math.Min(wagen, Marktparkraum.Abstand(Wegbogen.Umrisse(lauf, typ), [("Haus", haus[0])], 1f).Abstand);
                ladung = Math.Min(ladung, Marktparkraum.Abstand(Marktparkraum.Huellen(lauf, typ), [("Haus", haus[0])], 1f).Abstand);
            }
            // Der Kern verlangt 0,10 m bis zur eigenen Wand (WandAbstandEigen in Marktring.Pruefung.cs); die höchste Ladung ragt hinten 0,47 m weiter hinaus
            Pruefe.Wahr(wagen >= 0.10f, $"{name}: Wagen {wagen:0.00} m vor der Hauswand");
            Pruefe.Wahr(ladung > 0f, $"{name}: Die Ladung steckt in der Hauswand");
            Console.WriteLine($"        {name}: Wagen {wagen:0.00} m, mit höchster Ladung {ladung:0.00} m vor der eigenen Hauswand");
        }),

        ("Buchungsfahrt: Kein Wagen berührt auf dem Heumarkt Stände oder Brunnen", () => FreiAmRing()),

        ("Buchungsfahrt: Wagen, die sich am Heumarkt begegnen, stecken im Bild nie ineinander – auch nicht in der engen Straße und an den Halten", () =>
        {
            var (sim, w, k) = Stadt(8);
            var wagen = new List<(Karren Karren, string Typ, Buchungsfahrt F)>();
            foreach (var typ in Arten.Concat(Arten))
                foreach (var (_, ort) in Hoefe.Skip(1).Take(3))
                {
                    var karren = Haus(w, k, ort, typ).Karren[0];
                    if (w.Marktbuchungen.Suchen(karren, Fahrziel.Betrieb(karren.Heimat), Fahrziel.Markt(Heumarkt), sim.Zeit.VergangeneMinuten + 10, 20).Buchung is not { } b) continue;
                    w.Marktbuchungen.Eintragen(karren, b);
                    wagen.Add((karren, typ, new(w.Karrenbahn(karren)!, typ, Wegbogen.Gespann(typ), 0.9f, Fahrtende.Hof, Fahrtende.Hof, null, null, Spur)));
                }
            Pruefe.Wahr(wagen.Count >= 12, $"nur {wagen.Count} Wagen");
            var laeufe = wagen.Select(x => Wegbogen.Gespann(x.Typ)).ToList();
            var (begegnungen, ende) = (0, wagen.Max(x => w.BuchungVon(x.Karren)!.Daheim!.Value));
            for (double m = sim.Zeit.VergangeneMinuten; m < ende; m += 0.25)
            {
                var da = new List<int>();
                for (var i = 0; i < wagen.Count; i++)
                {
                    if (!wagen[i].F.Sichtbar(m)) continue;
                    wagen[i].F.Stellen(laeufe[i], wagen[i].F.Gezeigt(m));
                    if (laeufe[i].ZugZ is > 62.5 and < 132.5 && laeufe[i].ZugX is > -6 and < 34.5) da.Add(i); // enge Straßen (je 16 m) und Platz: hier gilt die Buchung; draußen fährt jeder für sich
                }
                foreach (var i in da)
                    foreach (var j in da.Where(j => j > i))
                    {
                        var (kasten, zug) = Marktparkraum.Huellen(laeufe[j], wagen[j].Typ);
                        var luft = Marktparkraum.Abstand(Marktparkraum.Huellen(laeufe[i], wagen[i].Typ), [("Kasten", kasten), ("Zugtier", zug)], 3f).Abstand;
                        if (luft < 3f) begegnungen++;
                        Pruefe.Wahr(luft > 0.05f, $"Minute {m:0.00}: {wagen[i].Karren.Heimat.Name} ({wagen[i].Typ}) und {wagen[j].Karren.Heimat.Name} ({wagen[j].Typ}) {luft:0.00} m bei {laeufe[i].ZugX:0.0}/{laeufe[i].ZugZ:0.0}");
                    }
            }
            Pruefe.Wahr(begegnungen > 20, $"nur {begegnungen} Begegnungen");
        }),

        ("Karren schicken: Ein Karren, der auf seine gebuchte Abfahrt wartet, zählt nicht als frei; ohne Buchung wieder", () =>
        {
            var (sim, w, k) = Stadt(10);
            var b = Haus(w, k, Norden);
            var zutat = b.Artdaten.Produkte.First();
            Pruefe.Wahr(Marktrechnung.FreierKarren(w, k, b, zutat, out _, out _) == 0, "ohne Buchung frei");
            w.Marktbuchungen.Eintragen(b.Karren[0], w.Marktbuchungen.Suchen(b.Karren[0], Fahrziel.Betrieb(b), Fahrziel.Markt(Heumarkt), sim.Zeit.VergangeneMinuten + 60, 20).Buchung!);
            Pruefe.Wahr(Marktrechnung.FreierKarren(w, k, b, zutat, out var grund, out _) is null && grund.Length > 0, "wartet auf die Abfahrt");
            w.Marktbuchungen.Streichen(b.Karren[0]);
            Pruefe.Wahr(Marktrechnung.FreierKarren(w, k, b, zutat, out _, out _) == 0, "Buchung gestrichen: wieder frei");
        }),

        ("Losschicken: Sind alle Stellplätze ohne Ende vergeben, ist es mit Grund gesperrt, und der Stand der Tafel ändert sich; wird einer frei, öffnet es wieder", () =>
        {
            var (_, w, k) = Stadt(10, hafen: false);
            var karren = Haus(w, k, Schaenke).Karren[0];
            var steht = Haus(w, k, Norden).Karren[0];
            var frei = w.Marktbuchungen.FreieHalte(karren);
            Pruefe.Wahr(frei > 0 && w.KarrenLosschickenVerboten(k, karren.Heimat, [0], null) is null, "frei");
            Besetzen(w, steht, 4);
            Besetzen(w, Haus(w, k, Sueden).Karren[0], 5);
            Besetzen(w, Haus(w, k, Westen).Karren[0], 6);
            Pruefe.Gleich(0, w.Marktbuchungen.FreieHalte(karren));
            Pruefe.Wahr(w.KarrenLosschickenVerboten(k, karren.Heimat, [0], null) is { } grund && grund.Contains("kein Halt frei"), "gesperrt mit Grund");
            w.Marktbuchungen.Streichen(steht);
            Pruefe.Wahr(w.Marktbuchungen.FreieHalte(karren) == 1 && w.KarrenLosschickenVerboten(k, karren.Heimat, [0], null) is null, "wieder frei");
        }),
    };
}
