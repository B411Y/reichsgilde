using Reichsgilde;

static class KopfIdleTests
{
    static KopfPose[] Runde(int art, int hz = 60)
    {
        var idle = new KopfIdle(art);
        return Enumerable.Range(0, hz * 64 / 10).Select(_ => idle.Schritt(1d / hz)).ToArray();
    }

    static int Lidschlaege(KopfPose[] r) =>
        r.Zip(r.Skip(1)).Count(p => p.First.Lid < .8f && p.Second.Lid >= .8f);

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("KopfIdle: Ruhe, reproduzierbare Folgen und vollständige Rückkehr", () =>
        {
            Pruefe.Wahr(Runde(0).All(p => p == default), "Standbild");
            for (var i = 1; i <= 10; i++)
            {
                var r = Runde(i);
                Pruefe.Wahr(r[0] == default && r.Skip(336).All(p => p == default), "Ruhe am Übergang");
                Pruefe.Wahr(Lidschlaege(r) == (i is 1 or 2 or 6 or 7 ? 2 : 1), "Lidschlag");
                foreach (var (a, b) in r.Chunk(2).Select(p => p[1]).Zip(Runde(i, 30)))
                    Pruefe.Wahr(Math.Abs(a.Gier - b.Gier) + Math.Abs(a.Lid - b.Lid) +
                        Math.Abs(a.BlickX - b.BlickX) + Math.Abs(a.Kiefer - b.Kiefer) < .0001f, "zeitbasiert");
            }
        }),
        ("KopfIdle: Blick führt, Kopf und Braue folgen auf derselben Seite", () =>
        {
            var rechts = Runde(1);
            Pruefe.Wahr(rechts.Any(p => p.BlickX > .2 && p.Gier == 0), "erst die Augen");
            Pruefe.Wahr(rechts.Count(p => p.Gier > 10 && p.Braue > .4 && p.Schraeg < -3) >= 60, "eine Sekunde verweilen");
            Pruefe.Wahr(rechts[17].BlickX < .001 && rechts[26].BlickX > .47 && rechts[26].Gier == 0,
                "Augensprung in 150 ms");
            Pruefe.Wahr(rechts[104].Gier == 14 && rechts[200].BlickX > .28 &&
                rechts[209].BlickX < -.09 && rechts[209].Gier == 14, "Augen führen auch zurück");
            Pruefe.Wahr(rechts[269].BlickX is > -.06f and < 0 && rechts[269].Gier is > 0 and < 7,
                "Gegenblick klingt mit der Drehung ab");
            foreach (var (a, b) in rechts.Zip(Runde(7)))
                Pruefe.Wahr(a.Gier == -b.Gier && a.Braue == -b.Braue && a.Schraeg == -b.Schraeg &&
                    a.BlickX == -b.BlickX && a.Gier >= 0, "Spiegelung ohne Gegenschwung");
        }),
        ("KopfIdle: Augen folgen den Ecken, Atmen und drei Gesichtsausdrücke", () =>
        {
            var scan = Runde(2);
            Pruefe.Wahr(scan.All(p => (p with { BlickX = 0, BlickY = 0, Lid = 0, Braue = 0,
                BrauenTief = 0, Enge = 0 }) == default), "nur Augen und Brauen");
            Pruefe.Wahr(scan[85].BlickX > .4 && scan[85].BlickY > .2 && scan[240].BlickX < -.4 &&
                Lidschlaege(scan[85..240]) == 2, "Doppelblinzeln vor dem Seitenwechsel");
            Pruefe.Wahr(scan[31].BlickX > .51 && scan[31].BlickY > .23 &&
                scan[167].BlickX > .51 && scan[179].BlickX < -.43, "zwei schnelle Blicksprünge");
            var murmeln = Runde(3);
            var silben = murmeln.Zip(murmeln.Skip(1))
                .Where(p => p.First.Kiefer < .03f && p.Second.Kiefer >= .03f)
                .Select(p => p.Second.Lippen > 0);
            Pruefe.Wahr(silben.SequenceEqual(new[] { true, false, true, false, true, false }) &&
                murmeln.Max(p => p.Kiefer) is > .06f and <= .07f && murmeln.Max(p => p.Pressen) > .18 &&
                murmeln[100..106].All(p => p.Kiefer == 0), "zwei Schübe mit je drei Silben");
            var rollen = Runde(4);
            Pruefe.Wahr(rollen.Any(p => p.BlickY == .8f && p.Nicken == 0) &&
                rollen.Any(p => p.BlickY == 0 && p.Lippen == .06f), "Augen verdrehen und ausatmen");
            var atmen = Runde(6);
            Pruefe.Wahr(atmen.Max(p => p.Nase) == .045f && atmen.Any(p => p.Nase > .04 && p.Nicken < -5) &&
                atmen.Any(p => p.Nase == 0 && p.Lippen > 0), "langsames Ausatmen");
        }),
        ("KopfIdle: Mundwinkel und Wangen lächeln auf derselben Seite doppelt so stark", () =>
        {
            var r = Runde(5);
            Pruefe.Wahr(r.Any(p => p.LaechelnLinks == .70f && p.WangeLinks == .30f), "Stärke");
            foreach (var p in r)
            {
                var spiegel = p with { Laecheln = -p.Laecheln };
                Pruefe.Wahr(p.LaechelnLinks == 2 * p.LaechelnRechts && p.WangeLinks == 2 * p.WangeRechts &&
                    spiegel.LaechelnRechts == p.LaechelnLinks && spiegel.WangeRechts == p.WangeLinks &&
                    spiegel.LaechelnLinks == p.LaechelnRechts && spiegel.WangeLinks == p.WangeRechts, "Verhältnis 2:1");
            }
        }),
        ("KopfIdle: der erste Blicksprung bleibt sichtbar", () =>
        {
            for (var seed = 0; seed < 100; seed++)
            {
                var idle = new KopfIdle(zufall: new Random(seed));
                for (var n = 0; n < 120; n++)
                {
                    var p = idle.Schritt(1d / 60);
                    if (p.BlickX == 0) continue;
                    Pruefe.Wahr(p.Lid == 0, "kein freier Lidschlag beim ersten Blicksprung");
                    break;
                }
            }
        }),
        ("KopfIdle: 15 bis 18 Lidschläge pro Minute und höchstens sechs Sekunden Abstand", () =>
        {
            const int minuten = 30;
            foreach (var hz in new[] { 30, 60 })
            foreach (var seed in new[] { 3, 11, 23 })
            {
                var idle = new KopfIdle(zufall: new Random(seed));
                var anzahl = 0;
                var letzter = 0;
                var zu = false;
                var bilder = minuten * 60 * hz;
                for (var n = 1; n <= bilder; n++)
                {
                    var jetztZu = idle.Schritt(1d / hz).Lid >= .8f;
                    if (jetztZu && !zu)
                    {
                        Pruefe.Wahr(n - letzter <= 6 * hz, "Lücke beim Blinzeln");
                        Pruefe.Wahr(n - letzter >= .6 * hz, "Lidschluss und Sperrzeit");
                        letzter = n;
                        anzahl++;
                    }
                    zu = jetztZu;
                }
                Pruefe.Wahr(bilder - letzter <= 6 * hz, "Lücke am Ende");
                Pruefe.Wahr(anzahl >= 15 * minuten && anzahl <= 18 * minuten, "Blinzelrate");
            }
        }),
        ("KopfIdle: lange Pausen ohne unmittelbare Wiederholung oder Sprünge", () =>
        {
            var idle = new KopfIdle(zufall: new Random(11));
            var arten = new HashSet<int>();
            var vorher = 0;
            var frei = 0;
            var alt = default(KopfPose);
            for (var i = 0; i < 36000; i++)
            {
                var p = idle.Schritt(1d / 60);
                Pruefe.Wahr(Math.Abs(p.Gier - alt.Gier) < .32 && Math.Abs(p.Nicken - alt.Nicken) < .2 &&
                    Math.Abs(p.Schraeg - alt.Schraeg) < .2 && Math.Abs(p.Kiefer - alt.Kiefer) < .018, "kleiner Schritt");
                alt = p;
                var art = idle.AktuelleFolge;
                if (art == 0)
                {
                    frei++;
                    Pruefe.Wahr((p with { Nicken = 0, BlickX = 0, BlickY = 0, Lid = 0 }) == default,
                        "keine seitliche Bewegung in der Pause");
                    Pruefe.Wahr(Math.Abs(p.Nicken) <= .4f && p.BlickX * p.BlickX + p.BlickY * p.BlickY <= .002501f,
                        "Pausenbewegung begrenzt");
                    continue;
                }
                if (frei == 0) continue;
                Pruefe.Wahr(vorher == 0 || (frei is >= 210 and <= 480 && art != vorher), "lange Pause und neue Geste");
                arten.Add(art);
                vorher = art;
                frei = 0;
            }
            Pruefe.Wahr(arten.SetEquals(new[] { 1, 2, 3, 4, 5, 6, 8, 9, 10 }), "alle neun Folgen");
        }),
        ("KopfIdle: Atem und feste Blickziele ohne Pendeln", () =>
        {
            var r = Runde(11, 100);
            Pruefe.Wahr(r.All(p => p.Gier == 0 && p.Schraeg == 0) && Math.Abs(r[^1].Nicken) < .00001 && r[^1].BlickX == 0, "Hals und Übergang");
            Pruefe.Wahr(Math.Abs(r[99].Nicken - .4f) < .001 && Math.Abs(r[299].Nicken + .4f) < .001 &&
                Math.Abs(r[499].Nicken - .4f) < .001, "Atemzyklus von vier Sekunden");
            Pruefe.Wahr(r[179].BlickX < .001 && r[183].BlickX is > .021f and < .023f &&
                r[187..424].All(p => Math.Abs(p.BlickX - .044f) < .0001 && Math.Abs(p.BlickY - .012f) < .0001),
                "80 ms zum ersten Ziel, dann Fixation");
            Pruefe.Wahr(r[432].BlickX < -.034f && r[550].BlickX == r[432].BlickX && Lidschlaege(r) == 2,
                "zweites Ziel bleibt über den Lidschlag erhalten");
            foreach (var i in Enumerable.Range(1, 10))
            {
                var posen = Runde(i);
                Pruefe.Wahr(i is 1 or 7 ? posen.All(p => p.Gier * (i == 1 ? 1 : -1) >= 0)
                    : posen.All(p => p.Gier == 0 && p.Schraeg == 0), "kein seitliches Pendeln");
            }
        }),
        ("KopfIdle: gestaffelte Mimik und drei kurze Emotionen", () =>
        {
            Pruefe.Wahr(Runde(1).Any(p => p.Enge > .2 && p.Braue == 0), "erst konzentrieren");
            Pruefe.Wahr(Runde(4).Any(p => p.Lid is > .25f and < .31f && p.MundwinkelTief > .2), "schwere Lider");
            Pruefe.Wahr(Runde(5).Any(p => p.Enge > .3 && p.Wange > .25 && p.Laecheln > .6), "Augen lächeln");
            var denken = Runde(8);
            Pruefe.Wahr(denken.Any(p => p.BlickX > .3 && p.BlickY > .3 && p.MundX == 0) &&
                denken.Any(p => p.BrauenTief > .4 && p.MundX < -.3), "erst Blick, dann Mund zur Seite");
            var staunen = Runde(9);
            Pruefe.Wahr(staunen.Any(p => p.Weite > .2 && p.Kiefer == 0) &&
                staunen.Any(p => p.Stirn > .5 && p.BrauenHoch > .4 && p.Nicken < -1 && p.Kiefer > .07),
                "erst weite Augen, dann kurz einatmen");
            var zufrieden = Runde(10);
            Pruefe.Wahr(zufrieden.All(p => p.Kiefer == 0 && p.Lippen == 0 && p.LaechelnLinks == p.LaechelnRechts) &&
                zufrieden.Any(p => p.Freude > .4 && p.Wange > .2 && p.Pressen > .1) &&
                zufrieden.Count(p => p.Lid > .5) > 1.7 * Runde(5).Count(p => p.Lid > .5),
                "geschlossenes Lächeln und langsames Blinzeln");
            foreach (var r in new[] { denken, staunen, zufrieden })
                Pruefe.Wahr(r.Skip(240).All(p => p == default), "nach vier Sekunden abgeklungen");
        }),
    };
}
