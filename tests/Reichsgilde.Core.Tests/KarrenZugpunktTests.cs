using System.Numerics;
using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;
using Rechteck = Reichsgilde.Marktflaeche.Rechteck;

/// <summary>
/// Der Zugpunkt der Karren läuft nie rückwärts (24.12.2026): An Rechtsknicken im Weg lag die Rechtsspur enger als der Bogen, auf dem sich der Kurs dreht. Am Brunnen des
/// Alten Markts lief der Handkarren darum 11 cm zurück und zuckte. Geprüft werden alle Fahrten in Köln auf den Marktplätzen, hin und zurück, mit jeder Karrenart; dazu, dass das Tier
/// auch bei Tempo 4 nicht herumspringt und dass am Hof der Gießerei an der Neusser Straße kein Wagen neu in die eigene Werkstatt gerät.
/// </summary>
static class KarrenZugpunktTests
{
    static readonly string[] Arten = ["Handkarren", "Pferdekarren", "Großer Pferdekarren"];
    const float Schritt = 0.02f;

    /// <summary>Meter rückwärts (gegen den Kurs), größter Schritt des Zugpunkts je Schritt auf dem Weg und größte Drehung des Kurses je 10 cm, und die schlimmste Stelle.</summary>
    static (float Rueck, float Sprung, float Dreh, string Wo) Messen(Func<float, (Vector2 Zug, Vector2 Kurs)> bei, bool hin, float von, float bis)
    {
        var (rueck, sprung, dreh, wo, tief) = (0f, 0f, 0f, "", -0.0005f);
        (Vector2 Zug, Vector2 Kurs)? vor = null;
        var kurse = new Queue<Vector2>();
        for (var i = 0; i * Schritt <= bis - von; i++)
        {
            var (zug, kurs) = bei(hin ? von + i * Schritt : bis - i * Schritt);
            if (vor is { } v)
            {
                var weit = Vector2.Dot(zug - v.Zug, Vector2.Normalize(kurs + v.Kurs));
                if (weit < 0) rueck -= weit;
                if (weit < tief) (tief, wo) = (weit, $"{zug.X:0.0}/{zug.Y:0.0}");
                sprung = Math.Max(sprung, Vector2.Distance(zug, v.Zug));
            }
            kurse.Enqueue(kurs);
            if (kurse.Count > 5) dreh = Math.Max(dreh, MathF.Acos(Math.Clamp(Vector2.Dot(kurse.Dequeue(), kurs), -1, 1)) * 180 / MathF.PI);
            vor = (zug, kurs);
        }
        return (rueck, sprung, dreh, wo);
    }

    /// <summary>Weg (Meter) eines Wagens in einem Bild des Films bei Tempo 4 (15 Bilder je Sekunde), und so weit (Grad) darf sich das Tier dabei höchstens drehen.</summary>
    const float Bildweg = 0.24f, DrehungMax = 10f;

    /// <summary>Größte Drehung (Grad) des Tiers in einem Bild bei Tempo 4, gefahren mit der Schleppkurve wie im Spiel, und wo.</summary>
    static (float Grad, string Wo) Bilddrehung(Func<float, (Vector2 Zug, Vector2 Kurs)> bei, string typ, bool hin, float von, float bis)
    {
        var (best, wo) = (0f, "");
        foreach (var versatz in new[] { 0f, Bildweg / 3, Bildweg * 2 / 3 }) // die Bilder fallen nicht immer auf dieselbe Stelle
        {
            var l = Wegbogen.Gespann(typ);
            for (var i = 0; versatz + i * Bildweg <= bis - von; i++)
            {
                var (zug, kurs) = bei(hin ? von + versatz + i * Bildweg : bis - versatz - i * Bildweg);
                if (!l.Bereit) { l.Setzen(zug.X, zug.Y, kurs.X, kurs.Y); continue; }
                var (x, z) = (l.KursX, l.KursZ);
                var (kx, kz) = Karrenblende.KursAnDeichsel(kurs.X, kurs.Y, l);
                l.Weiter(zug.X, zug.Y, kx, kz, Bildweg * 2.5); // so weit holt es höchstens auf (Stadtansicht.KarrenPoseSetzen)
                var grad = (float)(Math.Acos(Math.Clamp(x * l.KursX + z * l.KursZ, -1, 1)) * 180 / Math.PI);
                if (grad > best) (best, wo) = (grad, $"{zug.X:0.0}/{zug.Y:0.0}");
            }
        }
        return (best, wo);
    }

    // Hof der Gießerei an der Neusser Straße in Köln, wie das Spiel ihn sperrt: die Werkstatt, die Stadtmauer und die beiden Seiten des Eigelsteintors
    static readonly Rechteck Werkstatt = new(-31.143f, -153.731f, -0.10996f, -0.99394f, 6f, 5f);
    static readonly Rechteck[] NeusserSperren =
    [
        Werkstatt,
        new(-12.914f, -145.255f, -0.96608f, 0.25826f, 2.0185f, 1.08f), new(-24.054f, -142.084f, -0.93408f, 0.35706f, 1.9586f, 1.08f),
        new(-27.721f, -140.682f, -0.93408f, 0.35706f, 1.9587f, 1.08f), new(-31.392f, -139.279f, -0.93408f, 0.35706f, 1.9589f, 1.08f),
        new(-17.563f, -144.883f, -0.96608f, 0.25826f, 2.701f, 4.681f), new(-27.612f, -142.197f, -0.96608f, 0.25826f, 2.701f, 4.681f),
    ];

    /// <summary>Kasten und Zug bei der Ausfahrt mit dem gewohnten Kurs, alle 0,25 m, in der Reihenfolge von <see cref="Wegbogen.Hoffahrt"/>.</summary>
    static IEnumerable<Rechteck> Gewohnt(Vector2[] weg, string typ)
    {
        var laenge = MarktparkTests.Lang(weg);
        var l = Wegbogen.Gespann(typ);
        var deichsel = (float)l.Deichsel;
        var (von, bis) = Karrenblende.Bereich(weg, laenge, typ, true, Karrenblende.Halt(typ, laenge), deichsel);
        for (var k = 0; von + k * 0.25f < bis; k++)
        {
            var (zug, kurs) = Karrenblende.Zugpunkt(weg, laenge, von + k * 0.25f, true, deichsel, 0.9f, ruhig: false);
            if (k == 0) l.Setzen(zug.X, zug.Y, kurs.X, kurs.Y);
            else
            {
                var (kx, kz) = Karrenblende.KursAnDeichsel(kurs.X, kurs.Y, l);
                l.Weiter(zug.X, zug.Y, kx, kz, 1);
            }
            var (kasten, zugtier) = Wegbogen.Umrisse(l, typ);
            yield return kasten;
            yield return zugtier;
        }
    }

    /// <summary>Auf wie vielen Metern der Ausfahrt berühren Kasten oder Zug die Werkstatt?</summary>
    static float Beruehrung(Vector2[] weg, string typ, bool ruhig)
    {
        var laenge = MarktparkTests.Lang(weg);
        var l = Wegbogen.Gespann(typ);
        var deichsel = (float)l.Deichsel;
        var (von, bis) = Karrenblende.Bereich(weg, laenge, typ, true, Karrenblende.Halt(typ, laenge), deichsel);
        var meter = 0f;
        for (var m = von; m <= Math.Min(bis, von + 25); m += 0.05f)
        {
            var (zug, kurs) = Karrenblende.Zugpunkt(weg, laenge, m, true, deichsel, 0.9f, ruhig);
            if (!l.Bereit) l.Setzen(zug.X, zug.Y, kurs.X, kurs.Y);
            else
            {
                var (kx, kz) = Karrenblende.KursAnDeichsel(kurs.X, kurs.Y, l);
                l.Weiter(zug.X, zug.Y, kx, kz, Gespannlauf.Schnapp);
            }
            if (Marktparkraum.Abstand(Marktparkraum.Huellen(l, typ), [("Werkstatt", Werkstatt)], 1f).Abstand <= 0) meter += 0.05f;
        }
        return meter;
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Karren-Zugpunkt: Auf keinem Weg über einen Marktplatz in Köln läuft er rückwärts oder springt, und das Tier dreht bei Tempo 4 höchstens 10 Grad je Bild", () =>
        {
            var karte = Stadtkarte.AusDatei(Datenpfad.Karte("koeln"));
            var maerkte = karte.Marktplaetze.Select(m =>
            {
                var (staende, markisen) = KarrenFahrtTests.Staende(m);
                return (Mitte: new Vector2((float)m.Punkt[0], (float)m.Punkt[1]), Sperren: (IReadOnlyList<Rechteck>)staende.Concat(markisen).Concat(KarrenFahrtTests.Moebel(m)).ToList());
            }).ToList();
            // Jeder Weg nur einmal: Viele Fahrten laufen am Platz über dieselben Punkte
            var gesehen = new HashSet<string>();
            var (strecken, schlimm, meldung, dreh, sprung) = (0, 0f, "", 0f, 0f);
            var (bild, bildWo) = (0f, "");
            foreach (var (name, punkte, _) in KarrenwegBrunnenTests.Fahrten(karte))
            {
                var weg = punkte.Select(p => new Vector2((float)p.X, (float)p.Z)).ToArray();
                var laenge = MarktparkTests.Lang(weg);
                foreach (var m in maerkte)
                {
                    var (von, bis) = (float.MaxValue, float.MinValue);
                    for (var s = 0f; s <= laenge; s += 0.5f)
                        if (Vector2.Distance(Karrenblende.Verlaengert(weg, s, laenge), m.Mitte) < 25) (von, bis) = (Math.Min(von, s), Math.Max(bis, s));
                    if (bis - von < 2) continue;
                    if (!gesehen.Add(string.Join(";", new[] { von, (von + bis) / 2, bis }.Concat(Enumerable.Range(0, 20).Select(i => von + (bis - von) * i / 20)).Select(s => Karrenblende.Verlaengert(weg, s, laenge)).Select(p => $"{p.X:0.0}/{p.Y:0.0}")))) continue;
                    strecken++;
                    foreach (var typ in Arten)
                    {
                        var deichsel = (float)Wegbogen.Gespann(typ).Deichsel;
                        var platz = new Platzspur(typ, weg, laenge, 0.9f, [m]);
                        foreach (var hin in new[] { true, false })
                        {
                            // Nur, was im Bild gefahren wird: Vor scharfen Ecken gleich am Hof ist der Wagen verborgen
                            var (ab, ende) = Karrenblende.Bereich(weg, laenge, typ, hin, Karrenblende.Halt(typ, laenge), deichsel);
                            var (a, z) = (Math.Max(von, ab), bis);
                            if (ende <= ab || z <= a) continue;
                            foreach (var (was, bei) in new (string, Func<float, (Vector2, Vector2)>)[]
                            {
                                ("Rechtsspur", s => Karrenblende.Zugpunkt(weg, laenge, s, hin, deichsel, 0.9f)),
                                ("Platzspur", s => platz.Zugpunkt(s, hin, deichsel)),
                            })
                            {
                                var (r, sp, d, wo) = Messen(bei, hin, a, z);
                                (dreh, sprung) = (Math.Max(dreh, d), Math.Max(sprung, sp));
                                if (Bilddrehung(bei, typ, hin, a, z) is var (grad, ort) && grad > bild) (bild, bildWo) = (grad, $"{typ}, {was} {(hin ? "hin" : "heim")}, {name}: {grad:0.0} Grad in einem Bild bei {ort}");
                                if (r > 0.001f) Console.WriteLine($"ZUGPUNKT {typ} {was} {(hin ? "hin" : "heim")} {name}: {r * 100:0.0} cm rückwärts bei {wo}");
                                if (r > schlimm) (schlimm, meldung) = (r, $"{typ}, {was}, {name}: {r * 100:0.0} cm rückwärts bei {wo}");
                            }
                        }
                    }
                }
            }
            Console.WriteLine($"ZUGPUNKT {strecken} verschiedene Strecken an Marktplätzen: höchstens {schlimm * 100:0.0} cm rückwärts, größter Schritt {sprung * 100:0.0} cm je 2 cm, größte Drehung {dreh:0} Grad je 10 cm, je Bild bei Tempo 4 {bild:0.0} ({bildWo})");
            Pruefe.Wahr(strecken >= 20, "Strecken gefunden");
            Pruefe.Wahr(schlimm <= 0.001f, meldung);
            Pruefe.Wahr(bild <= DrehungMax, bildWo);
            // Außen am Knick holt der Zugpunkt weiter aus als der Weg (vor der Änderung ebenso 10,6 cm)
            Pruefe.Wahr(sprung < 0.11f, $"Sprung {sprung:0.00} m");
        }),
        ("Karren-Zugpunkt: Bei der Ausfahrt vom Hof der Gießerei an der Neusser Straße gerät kein Wagen neu in die eigene Werkstatt, und der Hof behält seinen Bogen", () =>
        {
            var karte = Stadtkarte.AusDatei(Datenpfad.Karte("koeln"));
            var (fahrten, boegen) = (0, 0);
            foreach (var (name, punkte, _) in KarrenwegBrunnenTests.Fahrten(karte))
            {
                if (Vector2.Distance(new((float)punkte[0].X, (float)punkte[0].Z), new(-24.43f, -150.35f)) > 1) continue;
                fahrten++;
                // Wie das Spiel (Stadtansicht.KarrenWegAusholen)
                var vorher = Wegbogen.Ausholen(punkte.Select(p => new Vector2((float)p.X, (float)p.Z)).ToArray(), 9f, (q, rad) => NeusserSperren.All(r => r.Abstand(q.X, q.Y) >= rad));
                var sperren = Wegbogen.HofSperren(vorher, 0.9f, NeusserSperren);
                var weg = Wegbogen.Hofbogen(vorher, w => Wegbogen.HofFrei(w, 0.9f, sperren));
                if (!ReferenceEquals(weg, vorher)) boegen++;
                // Der Weg am Hof wird mit dem gewohnten Kurs gesucht: Mit dem ruhigen verlor dieser Hof seinen Bogen, und die Wagen fuhren die scharfe Kehre vor der Werkstatt
                var suche = Wegbogen.Hoffahrt(vorher, 0.9f);
                var i = 0;
                foreach (var u in Gewohnt(vorher, Karrenblende.Typen[0]).Take(150)) Pruefe.Wahr(u == suche[i++], $"{name}: Suche am Hof mit gewohntem Kurs, Lage {i}");
                foreach (var typ in Arten)
                    foreach (var (was, w) in new[] { ("mit Hofbogen", weg), ("ohne Hofbogen", vorher) })
                    {
                        var (alt, neu) = (Beruehrung(w, typ, false), Beruehrung(w, typ, true));
                        if (neu > 0 || alt > 0) Console.WriteLine($"ZUGPUNKT Neusser Straße {name} {was} {typ}: {alt:0.00} -> {neu:0.00} m");
                        Pruefe.Wahr(neu <= alt + 0.001f, $"{typ}, {name}, {was}: berührt die eigene Werkstatt auf {neu:0.00} statt {alt:0.00} m");
                    }
            }
            Console.WriteLine($"ZUGPUNKT Neusser Straße: {fahrten} Fahrten, {boegen} mit Hofbogen");
            Pruefe.Wahr(fahrten >= 3, "Fahrten gefunden");
            Pruefe.Gleich(fahrten, boegen, "Fahrten, die den Bogen am Hof nehmen (wie vorher)");
        }),
    };
}
