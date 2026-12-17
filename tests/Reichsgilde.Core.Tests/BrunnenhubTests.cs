using Reichsgilde;
using Hub = Reichsgilde.Loeschablauf.Brunnenhub;

static class BrunnenhubTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Brunnen: aus der Ruhe unter den Wasserspiegel, voll über den Kranz, leer zurück", () =>
        {
            foreach (var vor in new[] { 0, 0.25, 0.85 })
            {
                Pruefe.Gleich(default(Hub), Hub.Bei(-vor, vor));
                var tief = Hub.Bei(0.46 * (0.40 + vor) - vor, vor);
                Pruefe.Wahr(1.104 + tief.Hoehe < 0.35 && tief.Wasser == 1, "unter Wasser");
                var oben = Hub.Bei(0.4, vor);
                Pruefe.Wahr(0.85 + oben.Hoehe > 0.92 && oben.Wasser == 1, "voll über dem Rand");
                var guss = Hub.Bei(0.62, vor);
                Pruefe.Wahr(guss.Kippen > 0.8 && guss.Auszug > 0.65 && guss.Wasser is > 0 and < 1, "umfüllen");
                Pruefe.Gleich(default(Hub), Hub.Bei(1, vor));
            }
        }),
        ("Brunnen: Kurbelweg und Seillänge stimmen auch nach Zeitsprüngen überein", () =>
        {
            for (int i = 100; i >= -90; i--)
            {
                var h = Hub.Bei(i / 100.0, 0.85);
                var seil = 0.376 + 0.123 * h.Winkel;
                Pruefe.Ungefaehr((0.376 - h.Hoehe) * (0.376 - h.Hoehe) + h.Auszug * h.Auszug, seil * seil, 1e-6);
                if (h.Auszug > 0.50) Pruefe.Wahr(h.Hoehe > 0.15, "über dem Steinrand");
            }
        })
    };
}
