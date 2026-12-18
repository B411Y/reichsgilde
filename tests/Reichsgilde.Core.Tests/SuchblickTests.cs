using Blick = Reichsgilde.Loeschablauf.Suchblick;
using Hub = Reichsgilde.Loeschablauf.Brunnenhub;

static class SuchblickTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Löschbild: erst Sichtkontakt, dann Halt, dann zum Empfänger drehen", () =>
        {
            foreach (var winkel in new[] { -Math.PI, -1.6, 0, 0.5, 2.45, Math.PI })
            foreach (var saat in new[] { 0u, 749216u, uint.MaxValue })
            {
                var halt = 0;
                for (int i = 0; i <= 1000; i++)
                {
                    var p = Blick.Bei(i / 1000.0, winkel, saat);
                    if (Math.Abs(p.Blick - winkel) > Blick.HalbesSichtfeld)
                        Pruefe.Wahr(p.Kontakt == 0 && p.Wende == 0, "außer Sicht");
                    if (p.Wende > 0) Pruefe.Wahr(halt >= 80, "Blickkontakt vor dem Schritt");
                    if (p.Kontakt == 1 && p.Wende == 0) halt++;
                }
                Pruefe.Gleich(1.0, Blick.Bei(0.96, winkel, saat).Wende);
            }
            Pruefe.Wahr(Blick.Bei(0.22, 3, 0) != Blick.Bei(0.22, 3, uint.MaxValue), "verschiedene Suchpausen");
        }),
        ("Brunnen: eine zusätzliche volle Umdrehung in beide Richtungen vor dem Greifen", () =>
        {
            var grund = Hub.Bei(0.45, false);
            var rand = Hub.Bei(1, false);
            Pruefe.Ungefaehr(2.25 * Math.Tau, grund.Winkel, 1e-6);
            Pruefe.Ungefaehr(2.25 * Math.Tau + 0.18 / Hub.Radius, grund.Winkel - rand.Winkel, 1e-6);
            for (int i = 0; i <= 1000; i++)
            {
                var u = i / 1000.0;
                if (Hub.Ziehen(u) > 0) Pruefe.Wahr(rand.Hoehe > 0.15 && rand.Wasser == 1, "erst hoch, dann heranziehen");
                if (i > 540 && i < 700) Pruefe.Wahr(Hub.Ziehen(u) == 1 && Hub.Annehmen(u) == 1, "voll übernommen");
            }
        })
    };
}
