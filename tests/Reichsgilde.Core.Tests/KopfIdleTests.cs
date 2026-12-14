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
            for (var i = 1; i <= 7; i++)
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
            Pruefe.Wahr(scan.All(p => (p with { BlickX = 0, BlickY = 0, Lid = 0 }) == default), "nur die Augen");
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
            var art = 0;
            var alt = default(KopfPose);
            for (var i = 0; i < 36000; i++)
            {
                var p = idle.Schritt(1d / 60);
                Pruefe.Wahr(Math.Abs(p.Gier - alt.Gier) < .32 && Math.Abs(p.Nicken - alt.Nicken) < .2 &&
                    Math.Abs(p.Schraeg - alt.Schraeg) < .2 && Math.Abs(p.Kiefer - alt.Kiefer) < .018, "kleiner Schritt");
                alt = p;
                if ((p with { Lid = 0 }) == default)
                {
                    frei++;
                    continue;
                }
                // Ein kurzer Lidschlag kann den Blick vollständig verdecken.
                if (frei > 60 && art != 0)
                {
                    Pruefe.Wahr(frei >= 210 && art != vorher, "lange Pause und neue Geste");
                    arten.Add(art);
                    vorher = art;
                    art = 0;
                }
                frei = 0;
                if (p.Gier != 0) art = 1;
                else if (p.Pressen > 0) art = 3;
                else if (p.Enge > 0) art = 4;
                else if (p.Laecheln != 0) art = 5;
                else if (p.Nicken != 0) art = 6;
                else if (art == 0 && p.BlickX != 0) art = 2;
            }
            Pruefe.Wahr(arten.Count == 6, "alle sechs Folgen");
        }),
    };
}
