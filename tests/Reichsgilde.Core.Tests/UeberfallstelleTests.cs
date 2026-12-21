using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Kartenwerkstatt;
using Reichsgilde.Core.Wirtschaft;

/// <summary>Überfallstelle draußen im Umland (Nutzer 21.12.2026, UE-1 = A; Datenversion 110): Geometrie ohne Zufall.</summary>
static class UeberfallstelleTests
{
    // Eine quadratische Stadtmauer 0..100 × 0..100
    static readonly List<Kartenmauer> Mauer = new()
    {
        new Kartenmauer { Linie = new() { new[] { 0.0, 0.0 }, new[] { 100.0, 0.0 }, new[] { 100.0, 100.0 }, new[] { 0.0, 100.0 } }, Geschlossen = true },
    };

    static List<Kartenort> Weg(params (double X, double Z)[] p) => p.Select(q => new Kartenort(q.X, q.Z)).ToList();

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Überfallstelle: hinaus bei zwei Dritteln des Außenwegs, hinein ebenso von außen gezählt", () =>
        {
            // Start in der Stadt (50|50), Tor bei x = 100 (50 m), Außenweg 150 m: Stelle bei 50 + 100 = 150 von 200 m, 100 m vor der Mauer
            var hinaus = Ueberfallstelle.Anteil(Weg((50, 50), (250, 50)), Mauer);
            Pruefe.Ungefaehr(0.75, hinaus, 0.01);
            var hinein = Ueberfallstelle.Anteil(Weg((250, 50), (50, 50)), Mauer);
            Pruefe.Ungefaehr(0.25, hinein, 0.01);
        }),
        ("Überfallstelle: entlang der Mauer weiter hinaus, bis 25 m Luftlinie; spätestens 5 m vor dem Ziel", () =>
        {
            // hinaus nach Norden, dann dicht an der Mauer (5 m) nach Osten und weg: die Stelle rückt hinaus, bis die Mauer 25 m entfernt ist
            var weg = Weg((50, 50), (50, 105), (300, 105));
            var anteil = Ueberfallstelle.Anteil(weg, Mauer);
            var meter = anteil * (55 + 250);
            var (x, z) = meter <= 55 ? (50.0, 50 + meter) : (50 + meter - 55, 105.0);
            var abstand = Math.Max(0, x - 100) is var dx && dx > 0 ? Math.Sqrt(dx * dx + (z - 100) * (z - 100)) : z - 100;
            Pruefe.Wahr(abstand >= Ueberfallstelle.MauerAbstand - 1.01, $"Abstand zur Mauer {abstand:0.0} m bei {meter:0} m");
            // kurzer Außenweg, der nie 25 m erreicht: 5 m vor dem Ziel
            var kurz = Ueberfallstelle.Anteil(Weg((50, 50), (50, 110)), Mauer);
            Pruefe.Ungefaehr((60 - 5) / 60.0, kurz, 0.02);
        }),
        ("Überfallstelle: ganz draußen bzw. ohne Mauer auf halber Strecke, ohne Weg bei der Abfahrt", () =>
        {
            Pruefe.Ungefaehr(0.5, Ueberfallstelle.Anteil(Weg((200, 0), (400, 0)), Mauer), 1e-9);
            Pruefe.Ungefaehr(0.5, Ueberfallstelle.Anteil(Weg((50, 50), (250, 50)), new List<Kartenmauer>()), 1e-9);
            Pruefe.Gleich(0.0, Ueberfallstelle.Anteil(null, Mauer));
            Pruefe.Gleich(0.0, Ueberfallstelle.Anteil(Weg((5, 5)), Mauer));
        }),
        ("Überfallstelle: gleiche Eingabe, gleiches Ergebnis (deterministisch)", () =>
        {
            var weg = Weg((50, 50), (80, 120), (140, 160), (260, 170));
            Pruefe.Gleich(Ueberfallstelle.Anteil(weg, Mauer), Ueberfallstelle.Anteil(weg.ToList(), Mauer));
        }),
    };
}
