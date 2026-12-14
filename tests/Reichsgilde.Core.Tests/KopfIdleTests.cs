using Reichsgilde;

static class KopfIdleTests
{
    static KopfPose[] Runde(int art)
    {
        var idle = new KopfIdle(art);
        return Enumerable.Range(0, 192).Select(_ => idle.Schritt(1d / 60)).ToArray();
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("KopfIdle: vier verschiedene Gesten, mit Lidschlag und weicher Rückkehr", () =>
        {
            Pruefe.Wahr(Runde(0).All(p => p == default), "Ruhe auch ohne Lidschlag");
            for (var i = 1; i <= 4; i++)
            {
                var r = Runde(i);
                Pruefe.Wahr(r[0] == default && r[^1] == default && r.Max(p => p.Lid) == 1, "Ruhe und Lidschlag");
                Pruefe.Wahr(r.Any(p => p.Gier > 3 && p.BlickX > 0) == (i == 1) &&
                    r.Any(p => p.Gier < -2 && p.BlickX < 0) == (i == 1), "links und rechts");
                Pruefe.Wahr(r.Any(p => p.Nicken < -2 && p.BlickY > 0) == (i == 2) &&
                    r.Any(p => p.Nicken > 1 && p.BlickY < 0) == (i == 2), "oben und unten");
                Pruefe.Wahr(r.Any(p => p.Kiefer > .08f && p.Lippen > .1f) == (i == 3), "Unterkiefer und Lippen");
                Pruefe.Wahr(r.Any(p => p.Nase > 0 && p.Braue > .3f && p.Schraeg < -3) == (i == 4), "Braue und Nase");
            }
        }),
        ("KopfIdle: Zufallswechsel ohne Sprung oder Wiederholung", () =>
        {
            var idle = new KopfIdle(zufall: new Random(11));
            var arten = new HashSet<int>();
            var vorher = 0;
            var aktiv = false;
            var alt = default(KopfPose);
            for (var i = 0; i < 7200; i++)
            {
                var p = idle.Schritt(1d / 60);
                Pruefe.Wahr(Math.Abs(p.Gier - alt.Gier) < .25 && Math.Abs(p.Nicken - alt.Nicken) < .2 &&
                    Math.Abs(p.Schraeg - alt.Schraeg) < .2 && Math.Abs(p.Kiefer - alt.Kiefer) < .01, "kleiner Schritt");
                alt = p;
                var art = p.Gier != 0 ? 1 : p.Nicken != 0 ? 2 : p.Lippen != 0 ? 3 : p.Schraeg != 0 ? 4 : 0;
                if (art != 0 && !aktiv)
                {
                    Pruefe.Wahr(art != vorher, "andere Geste");
                    arten.Add(art);
                    vorher = art;
                }
                aktiv = art != 0;
            }
            Pruefe.Wahr(arten.Count == 4, "alle vier");
        }),
    };
}
