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
                Pruefe.Wahr(Lidschlaege(r) == (i == 2 ? 2 : 1), "Lidschlag");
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
            Pruefe.Wahr(Runde(3).Any(p => p.Kiefer > .06 && p.Lippen > .18) &&
                Runde(3).Any(p => p.Pressen > .18 && p.Kiefer == 0), "Lippenschluss");
            Pruefe.Wahr(Runde(4).Any(p => p.BlickY > .6 && p.Nicken == 0), "Augen verdrehen");
            Pruefe.Wahr(Runde(5).Any(p => p.Laecheln > .5 && p.Wange > .2), "lächelnde Wangen");
            Pruefe.Wahr(Runde(6).Any(p => p.Nase > .12 && p.Nicken < -5) &&
                Runde(6).Any(p => p.Nase == 0 && p.Lippen > 0), "langsames Ausatmen");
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
                Pruefe.Wahr(Math.Abs(p.Gier - alt.Gier) < .25 && Math.Abs(p.Nicken - alt.Nicken) < .2 &&
                    Math.Abs(p.Schraeg - alt.Schraeg) < .2 && Math.Abs(p.Kiefer - alt.Kiefer) < .01, "kleiner Schritt");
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
