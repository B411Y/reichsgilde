using System.Numerics;
using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;
using Rechteck = Reichsgilde.Marktflaeche.Rechteck;

/// <summary>
/// Der Zugpunkt der Karren läuft nie rückwärts (24.12.2026): An Rechtsknicken im Weg lag die Rechtsspur enger als der Bogen, auf dem sich der Kurs dreht. Am Brunnen des
/// Alten Markts lief der Handkarren darum 11 cm zurück und zuckte. Geprüft werden alle Fahrten in Köln auf den Marktplätzen, hin und zurück, mit jeder Karrenart; dazu, dass das Tier
/// auch bei Tempo 4 nicht herumspringt oder im Kreis läuft und dass am Hof der Gießerei an der Neusser Straße kein Wagen neu in die eigene Werkstatt gerät.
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

    /// <summary>
    /// So weit (Meter) fährt ein Wagen in einem Bild bei Tempo 4 (15 Bilder je Sekunde): langsame Heimfahrt, der Median der Fahrten zu anderen Betrieben, ihre schnellen und die
    /// schnellste (Großer, 24.12.2026 im Spiel gemessen). Mit 0,24 m allein fiel nicht auf, dass das Tier bei weiteren Schritten im Kreis lief.
    /// </summary>
    static readonly float[] Bildwege = [0.24f, 0.32f, 0.45f, 0.57f];
    /// <summary>So weit (Grad) darf sich das Tier in einem Bild höchstens drehen.</summary>
    const float DrehungMax = 10f;

    /// <summary>Größte Drehung (Grad) des Tiers in einem Bild bei Tempo 4, gefahren wie im Spiel (<see cref="Karrenblende.Ziehen"/>), wie weit es höchstens neben dem Kurs des Weges steht, und wo.</summary>
    static (float Grad, float Daneben, string Wo) Bilddrehung(Func<float, (Vector2 Zug, Vector2 Kurs)> bei, string typ, bool hin, float von, float bis, float bildweg, bool wieFrueher = false)
    {
        var (best, daneben, wo) = (0f, 0f, "");
        static float Grad(double c) => (float)(Math.Acos(Math.Clamp(c, -1, 1)) * 180 / Math.PI);
        foreach (var versatz in new[] { 0f, bildweg / 3, bildweg * 2 / 3 }) // die Bilder fallen nicht immer auf dieselbe Stelle
        {
            var l = Wegbogen.Gespann(typ);
            var vorher = 0f;
            for (var i = 0; versatz + i * bildweg <= bis - von; i++)
            {
                var meter = hin ? von + versatz + i * bildweg : bis - versatz - i * bildweg;
                var (zug, kurs) = bei(meter);
                if (!l.Bereit) { l.Setzen(zug.X, zug.Y, kurs.X, kurs.Y); vorher = meter; continue; }
                var (x, z) = (l.KursX, l.KursZ);
                if (wieFrueher)
                {
                    var (kx, kz) = Karrenblende.KursAnDeichsel(kurs.X, kurs.Y, l);
                    l.Weiter(zug.X, zug.Y, kx, kz, bildweg * 2.5);
                }
                else Karrenblende.Ziehen(l, bei, vorher, meter, bildweg * 2.5); // so weit holt es höchstens auf (Stadtansicht.KarrenPoseSetzen)
                vorher = meter;
                var grad = Grad(x * l.KursX + z * l.KursZ);
                if (grad > best) (best, wo) = (grad, $"{zug.X:0.0}/{zug.Y:0.0}");
                daneben = Math.Max(daneben, Grad(kurs.X * l.KursX + kurs.Y * l.KursZ));
            }
        }
        return (best, daneben, wo);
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
                                foreach (var bildweg in new[] { Bildwege[0], Bildwege[^1] })
                                    if (Bilddrehung(bei, typ, hin, a, z, bildweg) is var (grad, _, ort) && grad > bild) (bild, bildWo) = (grad, $"{typ}, {was} {(hin ? "hin" : "heim")}, {name}: {grad:0.0} Grad in einem Bild ({bildweg:0.00} m) bei {ort}");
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
        ("Karren-Zugpunkt: Auf allen Wegen zu den Stellplätzen am Alten Markt dreht das Tier bei Tempo 4 höchstens 10 Grad je Bild und läuft nie im Kreis, gleich wie weit die Schritte sind", () =>
        {
            var karte = Stadtkarte.AusDatei(Datenpfad.Karte("koeln"));
            var (wege, bild, daneben, wo, danebenWo, frueher, frueherDaneben) = (0, 0f, 0f, "", "", 0f, 0f);
            foreach (var (name, punkte, _) in KarrenwegBrunnenTests.Fahrten(karte))
            {
                var weg = punkte.Select(p => new Vector2((float)p.X, (float)p.Z)).ToArray(); // ohne weite Ecken: In der Stadt ist für sie meist kein Platz
                if (Marktparkplaetze.Strasse(weg) is not { } zufahrt) continue;
                wege++;
                var laenge = MarktparkTests.Lang(weg);
                foreach (var typ in Arten)
                {
                    var (an, deichsel) = (new Marktanfahrt(zufahrt, weg, 0.9f, typ), (float)Wegbogen.Gespann(typ).Deichsel);
                    foreach (var hin in new[] { true, false })
                    {
                        var (von, _) = Karrenblende.Bereich(weg, laenge, typ, hin, Karrenblende.Halt(typ, laenge), deichsel);
                        var bis = hin ? laenge - deichsel - Marktparkplaetze.WartenVon(typ, an.Ecke) : laenge - Marktparkplaetze.HeimVon(zufahrt, typ) + deichsel;
                        if (bis - von < 5) continue;
                        foreach (var bildweg in Bildwege)
                        {
                            var (g, d, ort) = Bilddrehung(m => an.Zugpunkt(m, hin, deichsel), typ, hin, von, bis, bildweg);
                            var was = $"{typ} {(hin ? "hin" : "heim")}, {name}, {bildweg:0.00} m je Bild";
                            if (g > bild) (bild, wo) = (g, $"{was}: {g:0.0} Grad bei {ort}");
                            if (d > daneben) (daneben, danebenWo) = (d, $"{was}: {d:0} Grad neben dem Weg");
                            var alt = Bilddrehung(m => an.Zugpunkt(m, hin, deichsel), typ, hin, von, bis, bildweg, wieFrueher: true);
                            (frueher, frueherDaneben) = (Math.Max(frueher, alt.Grad), Math.Max(frueherDaneben, alt.Daneben));
                        }
                    }
                }
            }
            Console.WriteLine($"ZUGPUNKT {wege} Wege zu den Stellplätzen: größte Drehung {bild:0.0} Grad je Bild ({wo}), {danebenWo}; Gegenprobe in einem Schritt {frueher:0} Grad, {frueherDaneben:0} daneben");
            Pruefe.Wahr(wege >= 3, "Wege gefunden");
            Pruefe.Wahr(bild <= DrehungMax, wo);
            Pruefe.Wahr(daneben < 120, $"läuft im Kreis: {danebenWo}");
            Pruefe.Wahr(frueher > 20 && frueherDaneben > 120, $"Gegenprobe: Ohne die Teilschritte kreist es ({frueher:0} Grad, {frueherDaneben:0} daneben)");
        }),
        ("Karren-Zugpunkt: Wer von einem anderen Betrieb zur Gießerei an der Neusser Straße kommt, fährt im Bogen vorwärts auf den Hof und rollt nicht rückwärts in den Torturm", () =>
        {
            // Der Weg des Kerns aus der Stadt durch das Eigelsteintor, 4 m am Hof vorbei und zurück zum Anker; er endet am Hof
            Vector2[] ecken = [new(24, -138), new(9.6f, -137.25f), new(-4.7f, -135), new(-18.65f, -131.25f), new(-22.35f, -142.65f), new(-23.67f, -154.5f), new(-23.674f, -154.552f), new(-24.683f, -154.446f), new(-24.43f, -150.349f)];
            var roh = new List<Vector2> { ecken[^1] };
            for (var i = ecken.Length - 1; i > 0; i--)
                for (var (k, n) = (1, Math.Max(1, (int)MathF.Ceiling(Vector2.Distance(ecken[i], ecken[i - 1])))); k <= n; k++) roh.Add(Vector2.Lerp(ecken[i], ecken[i - 1], (float)k / n));
            // Dazu das Haus an der Ecke am Eigelstein: Die Probefahrt für beide Richtungen beginnt gestreckt daneben und lehnte jeden Bogen ab
            Rechteck[] alle = [.. NeusserSperren, new(-15.606295f, -122.95043f, -0.5195782f, 0.85442287f, 3.75f, 3.5242288f), new(-12.6f, -127.3f, -0.34202015f, -0.9396926f, 0.40425047f, 0.29230163f)];
            var vorher = Wegbogen.Ausholen(roh.ToArray(), 9f, (q, rad) => alle.All(r => r.Abstand(q.X, q.Y) >= rad));
            var sperren = Wegbogen.HofSperren(vorher, 0.9f, alle);
            var weg = Wegbogen.Hofbogen(vorher, w => Wegbogen.AnkunftFrei(w, vorher, 0.9f, sperren));
            Pruefe.Wahr(!ReferenceEquals(weg, vorher), "Bogen zum Hof gefunden");
            Pruefe.Wahr(!Wegbogen.AnkunftFrei(weg, vorher, 0.9f, [new(-24.2f, -148f, 1, 0, 1, 1)]), "Gegenprobe: ein Hindernis auf dem Bogen fällt auf");
            foreach (var typ in Arten)
            {
                var (alt, neu) = (Rueckwaerts(vorher.Reverse().ToArray(), typ), Rueckwaerts(weg.Reverse().ToArray(), typ));
                Console.WriteLine($"ZUGPUNKT Ankunft Neusser Straße {typ}: Wagen rollt {alt.Rollt * 100:0} -> {neu.Rollt * 100:0} cm rückwärts, Werkstatt {alt.Werkstatt:0.00} -> {neu.Werkstatt:0.00} m berührt");
                Pruefe.Wahr(neu.Rollt <= 0.2f && neu.Werkstatt <= 0, $"{typ}: rollt {neu.Rollt:0.00} m rückwärts, berührt die Werkstatt auf {neu.Werkstatt:0.00} m");
                Pruefe.Wahr(alt.Rollt > 0.5f, $"Gegenprobe: Mit der Kehre rollt er {alt.Rollt:0.00} m zurück");
            }

            // Gefahren wird zum Hof hin, der Weg endet dort (Sonderfahrt)
            static (float Rollt, float Werkstatt) Rueckwaerts(Vector2[] weg, string typ)
            {
                var (l, laenge, rollt, beruehrt) = (Wegbogen.Gespann(typ), MarktparkTests.Lang(weg), 0f, 0f);
                var deichsel = (float)l.Deichsel;
                var (_, bis) = Karrenblende.Bereich(weg, laenge, typ, true, Karrenblende.Halt(typ, laenge), deichsel);
                for (var m = bis - 45; m <= bis; m += 0.05f)
                {
                    var (zug, kurs) = Karrenblende.Zugpunkt(weg, laenge, m, true, deichsel, 0.9f);
                    if (!l.Bereit) { l.Setzen(zug.X, zug.Y, kurs.X, kurs.Y); continue; }
                    var vor = Marktparkraum.Von(l);
                    var (kx, kz) = Karrenblende.KursAnDeichsel(kurs.X, kurs.Y, l);
                    l.Weiter(zug.X, zug.Y, kx, kz, Gespannlauf.Schnapp);
                    var nach = Marktparkraum.Von(l);
                    rollt += Math.Max(0, -(float)((nach.HintenX - vor.HintenX) * nach.WagenX + (nach.HintenZ - vor.HintenZ) * nach.WagenZ));
                    if (Marktparkraum.Abstand(Marktparkraum.Huellen(l, typ), [("Werkstatt", Werkstatt)], 1f).Abstand <= 0) beruehrt += 0.05f;
                }
                return (rollt, beruehrt);
            }
        }),
    };
}
