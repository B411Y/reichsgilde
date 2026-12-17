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
        ("Brunnen: mehr als eine volle Umdrehung in beide Richtungen vor dem Greifen", () =>
        {
            var grund = Hub.Bei(0.18, 0);
            var rand = Hub.Bei(0.4, 0);
            Pruefe.Wahr(grund.Winkel >= Math.Tau && grund.Winkel - rand.Winkel >= Math.Tau, "voller Kurbelweg");
            for (int i = 0; i <= 1000; i++)
            {
                var h = Hub.Bei(i / 1000.0, 0);
                if (h.Auszug > 0) Pruefe.Wahr(h.Hoehe > 0.15, "erst hoch, dann heranziehen");
                if (i > 540 && i < 700) Pruefe.Wahr(h.Kippen > 0 && h.Auszug > 0.75, "Guss am Rand");
            }
        })
    };
}
