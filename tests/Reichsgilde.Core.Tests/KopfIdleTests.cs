using Reichsgilde;

static class KopfIdleTests
{
    static KopfPose[] Runde(int art, int hz = 60)
    {
        var idle = new KopfIdle(art);
        return Enumerable.Range(0, (int)Math.Round(idle.Fenster * hz)).Select(_ => idle.Schritt(1d / hz)).ToArray();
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
                var sekunden = i switch { 3 => 3.6, 8 => 3.8, 9 => 3.0, 10 => 4.1, _ => 5.6 };
                Pruefe.Wahr(r.Length == (int)Math.Round(60 * sekunden) &&
                    (r[0] with { Nicken = 0 }) == default && r.TakeLast(6).All(p => (p with { Nicken = 0 }) == default),
                    "Fenster und Rückkehr zum Atem");
                var ausschlag = i is 6 or 9 ? .12f : .4f;
                Pruefe.Wahr(Math.Abs(r[^1].Nicken - ausschlag * Math.Cos(Math.PI * .25 * sekunden)) < .0001,
                    "Atem bis zum letzten Bild");
                Pruefe.Wahr(Lidschlaege(r) == (i is 1 or 2 or 6 or 7 ? 2 : 1), "Lidschlag");
                foreach (var (a, b) in r.Chunk(2).Select(p => p[1]).Zip(Runde(i, 30)))
                    Pruefe.Wahr(Math.Abs(a.Gier - b.Gier) + Math.Abs(a.Lid - b.Lid) + Math.Abs(a.Nicken - b.Nicken) +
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
                BrauenTief = 0, Enge = 0, Nicken = 0 }) == default), "nur Augen, Brauen und Atem");
            Pruefe.Wahr(scan[85].BlickX > .4 && scan[85].BlickY > .2 && scan[240].BlickX < -.4 &&
                Lidschlaege(scan[85..240]) == 2, "Doppelblinzeln vor dem Seitenwechsel");
            Pruefe.Wahr(scan[31].BlickX > .51 && scan[31].BlickY > .23 &&
                scan[167].BlickX > .51 && scan[179].BlickX < -.43, "zwei schnelle Blicksprünge");
            var murmeln = Runde(3, 1000);
            var silben = Enumerable.Range(1, murmeln.Length - 2)
                .Where(i => murmeln[i].Kiefer > murmeln[i - 1].Kiefer && murmeln[i].Kiefer >= murmeln[i + 1].Kiefer &&
                    murmeln[i].Kiefer > .03f).ToArray();
            Pruefe.Wahr(silben.Select(i => murmeln[i].Lippen > 0)
                .SequenceEqual(new[] { true, false, true, false, true, false }), "sechs wechselnde Silben");
            var staerken = silben.Select(i => Math.Max(murmeln[i].Lippen / .22f, murmeln[i].Pressen / .20f)).ToArray();
            var abstaende = silben.Zip(silben.Skip(1), (a, b) => b - a).ToArray();
            Pruefe.Wahr(staerken.All(x => x is >= .749f and <= 1) && staerken.Max() - staerken.Min() > .02f &&
                abstaende[2] > 280 && abstaende.Distinct().Count() >= 3, "wechselnde Akzente und zwei Schübe");
            Pruefe.Wahr(murmeln.Max(p => p.Kiefer) is > .06f and <= .07f &&
                murmeln[silben[0]..silben[^1]].Min(p => p.Kiefer) == .015f, "Kiefer bleibt leicht offen");
            var rollen = Runde(4);
            Pruefe.Wahr(rollen[71].BlickX > .30f && rollen[119].BlickY == .8f && rollen[155].BlickX < -.25f &&
                rollen[224].BlickY == 0 && rollen[224].Lippen == .06f, "Bogen über beide Seiten, dann ausatmen");
            var atmen = Runde(6);
            Pruefe.Wahr(atmen.Max(p => p.Nase) == .045f && atmen.Any(p => p.Nase > .04 && p.Nicken < -5) &&
                atmen.Any(p => p.Nase == 0 && p.Lippen > 0), "langsames Ausatmen");
        }),
        ("KopfIdle: Mundwinkel und Wangen lächeln auf derselben Seite doppelt so stark", () =>
        {
            var r = Runde(5);
            Pruefe.Wahr(r.Any(p => p.LaechelnLinks == .80f && p.WangeLinks == .30f &&
                p.EngeLinks == .25f && p.EngeRechts == .10f), "Stärke");
            foreach (var p in r)
            {
                var spiegel = p with { Laecheln = -p.Laecheln, EngeSeite = -p.EngeSeite };
                Pruefe.Wahr(p.LaechelnLinks == 2 * p.LaechelnRechts && p.WangeLinks == 2 * p.WangeRechts &&
                    spiegel.EngeLinks == p.EngeRechts && spiegel.EngeRechts == p.EngeLinks &&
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
                    Pruefe.Wahr(Math.Abs(p.Nicken) <= .4f && p.BlickX * p.BlickX + p.BlickY * p.BlickY <= .010001f,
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
            Pruefe.Wahr(r.All(p => p.Gier == 0 && p.Schraeg == 0) && r[^1].BlickX == 0, "Hals und Übergang");
            Pruefe.Wahr(Math.Abs(r[119].Nicken + .4f) < .001 && Math.Abs(r[319].Nicken - .4f) < .001 &&
                Math.Abs(r[519].Nicken + .4f) < .001, "Atemzyklus von vier Sekunden");
            Pruefe.Wahr(r[179].BlickX < .001 && r[183].BlickX is > .043f and < .045f &&
                r[187..235].All(p => Math.Abs(p.BlickX - .088f) < .0001 && Math.Abs(p.BlickY - .024f) < .0001),
                "80 ms zum ersten Ziel, dann Fixation");
            Pruefe.Wahr(r[264].BlickX is > .043f and < .045f && Math.Abs(r[294].BlickX) < .0001 &&
                r[432].BlickX < -.069f && r[550].BlickX == r[432].BlickX && Lidschlaege(r) == 2,
                "Rückweg in 0,6 s und zweites Ziel über den Lidschlag halten");
            foreach (var i in Enumerable.Range(1, 10))
            {
                var posen = Runde(i);
                Pruefe.Wahr(i is 1 or 7 ? posen.All(p => p.Gier * (i == 1 ? 1 : -1) >= 0)
                    : posen.All(p => p.Gier == 0 && (i == 8 ? p.Schraeg is >= -2.5f and <= 0 : p.Schraeg == 0)),
                    "kein seitliches Pendeln");
            }
        }),
        ("KopfIdle: in 30 Minuten höchstens 1,5 s ohne Kopf- oder Blickbewegung", () =>
        {
            const int hz = 60;
            var idle = new KopfIdle(zufall: new Random(37));
            var anker = idle.Schritt(0);
            var still = 0;
            var laengste = 0;
            for (var n = 0; n < 30 * 60 * hz; n++)
            {
                var p = idle.Schritt(1d / hz);
                // Kleine Änderungen über mehrere Bilder zählen zusammen. Lider und Mund zählen nicht.
                if (Math.Abs(p.Nicken - anker.Nicken) > .01f || Math.Abs(p.Gier - anker.Gier) > .01f ||
                    Math.Abs(p.Schraeg - anker.Schraeg) > .01f || Math.Abs(p.BlickX - anker.BlickX) > .001f ||
                    Math.Abs(p.BlickY - anker.BlickY) > .001f)
                {
                    anker = p;
                    still = 0;
                }
                else laengste = Math.Max(laengste, ++still);
            }
            Pruefe.Wahr(laengste <= 1.5 * hz, $"längste Starre {laengste} Bilder");
        }),
        ("KopfIdle: Atemphase läuft über die Folgengrenze", () =>
        {
            var idle = new KopfIdle(2);
            for (var n = 1; n <= 720; n++)
            {
                var p = idle.Schritt(1d / 60);
                var soll = .4 * Math.Cos(Math.Tau * .25 * (n / 60d - 2.8));
                Pruefe.Wahr(Math.Abs(p.Nicken - soll) < .0001, "durchgehender Atem");
            }
        }),
        ("KopfIdle: gestaffelte Mimik und drei kurze Emotionen", () =>
        {
            Pruefe.Wahr(Runde(1).Any(p => p.Enge > .2 && p.Braue == 0), "erst konzentrieren");
            Pruefe.Wahr(Runde(4).Any(p => p.Lid is > .25f and < .31f && p.MundwinkelTief > .2), "schwere Lider");
            Pruefe.Wahr(Runde(5).Any(p => p.EngeLinks > .24 && p.EngeRechts <= .10f && p.Wange > .25 && p.Laecheln > .7), "Augen lächeln");
            var denken = Runde(8);
            Pruefe.Wahr(denken.Any(p => p.BlickX > .3 && p.BlickY > .3 && p.MundX == 0) &&
                denken.Any(p => p.BrauenTief > .4 && p.MundX == -.55f && p.Schraeg == -2.5f), "erst Blick, dann Mund zur Seite");
            var staunen = Runde(9);
            Pruefe.Wahr(staunen[6].BlickX == 0 && staunen[16].BlickX == .20f && staunen[21].Weite == 0 &&
                staunen[89].BlickX == .20f && staunen[99].BlickX == 0, "Blick vor dem Erstaunen");
            Pruefe.Wahr(staunen.Any(p => p.Weite > .2 && p.Kiefer == 0) &&
                staunen.Any(p => p.Stirn > .5 && p.BrauenHoch > .4 && p.Nicken < -1 && p.Kiefer > .07),
                "erst weite Augen, dann kurz einatmen");
            var zufrieden = Runde(10);
            Pruefe.Wahr(zufrieden.All(p => p.Kiefer == 0 && p.Lippen == 0 && p.LaechelnLinks == p.LaechelnRechts) &&
                zufrieden.Any(p => p.Freude == .55f && p.Wange > .2 && p.Pressen > .1 && p.Nicken > 1.3) &&
                zufrieden.Count(p => p.Lid > .5) > 1.7 * Runde(5).Count(p => p.Lid > .5),
                "geschlossenes Lächeln und langsames Blinzeln");
            foreach (var r in new[] { denken, staunen, zufrieden })
                Pruefe.Wahr(r.TakeLast(17).All(p => (p with { Nicken = 0 }) == default && Math.Abs(p.Nicken) <= .4f),
                    "letzte 0,3 Sekunden nur Atem");
        }),
    };
}
