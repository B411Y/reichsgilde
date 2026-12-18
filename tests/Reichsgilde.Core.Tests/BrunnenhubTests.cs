using Reichsgilde;
using Reichsgilde.Core.Gefahren;
using Reichsgilde.Core.Kartenwerkstatt;
using Hub = Reichsgilde.Loeschablauf.Brunnenhub;

static class BrunnenhubTests
{
    private static Loeschplan Plan(Wasserquellenart art, double meter)
    {
        Kartenort a = new(0, 0), b = new(meter, 0);
        return new(new(art, "Quelle", 0, a), [a, b], [new(a, a), new(b, b)], meter,
            new EimerketteDaten { SchwallSekunden = 2, TempoLeer = 2, UmlaufSekunden = 4, PlaetzeJeReihe = 25 });
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Brunnen: aus der Ruhe unter den Wasserspiegel, voll über den Kranz, leer zurück", () =>
        {
            Pruefe.Gleich(default(Hub), Hub.Bei(0, false));
            foreach (var folge in new[] { false, true })
            {
                var tief = Hub.Bei(0.46, folge);
                Pruefe.Wahr(1.104 + tief.Hoehe < 0.35 && tief.Wasser == 1, "unter Wasser");
                var oben = Hub.Bei(1, folge);
                Pruefe.Wahr(0.85 + oben.Hoehe > 0.92 && oben.Wasser == 1, "voll über dem Rand");
                Pruefe.Gleich(oben with { Wasser = 0 }, Hub.Bei(0, true));
                Pruefe.Gleich(1f, Hub.Einhaengen(Hub.WechselEnde));
                Pruefe.Gleich(0f, Hub.Halten(Hub.WechselEnde));
            }
        }),
        ("Brunnen: Kurbelweg und Seillänge stimmen auch nach Zeitsprüngen überein", () =>
        {
            foreach (var folge in new[] { false, true })
            for (int i = 1100; i >= -100; i--)
            {
                var h = Hub.Bei(i / 1000.0, folge);
                var seil = 0.376 + 0.123 * h.Winkel;
                Pruefe.Ungefaehr((0.376 - h.Hoehe) * (0.376 - h.Hoehe), seil * seil, 1e-6);
                if (i > 490) Pruefe.Gleich(1f, h.Wasser);
            }
        }),
        ("Brunnen: Henkel erst anheben, gemeinsam halten und den leeren Eimer einhängen", () =>
        {
            for (int i = 0; i <= 1240; i++)
            {
                var u = i / 1000.0;
                if (Hub.Ziehen(u) is > 0 and < 1 || Hub.Einhaengen(u) is > 0 and < 1 || Hub.Anheben(u) > 0)
                    Pruefe.Gleich(1f, Hub.Halten(u));
                if (u >= 0.19 && u <= 0.57) Pruefe.Gleich(1f, Math.Max(Hub.Halten(u), Hub.Annehmen(u)));
                if (u >= 0.46 && u <= 0.48)
                    Pruefe.Wahr(Hub.Ziehen(u) == 1 && Hub.Halten(u) == 1 && Hub.Annehmen(u) == 1, "Doppelgriff");
                if (u >= 0.19 && u <= 0.22 || u >= 1.04 && u <= 1.09)
                    Pruefe.Wahr(Hub.Anheben(u) > 0.04, "über dem Haken");
            }
        }),
        ("Brunnen: kurze Wege warten auf die Winde, lange und Ufer behalten ihren Takt", () =>
        {
            foreach (var art in new[] { Wasserquellenart.Marktbrunnen, Wasserquellenart.Ziehbrunnen })
            {
                Pruefe.Gleich(6.6, Plan(art, 1).Lieferabstand);
                Pruefe.Gleich(24.0, Plan(art, 20).Lieferabstand);
            }
            Pruefe.Gleich(5.0, Plan(Wasserquellenart.Ufer, 1).Lieferabstand);
        }),
        ("Brunnen: jede Rückgabe füllt den Vorrat genau einmal, auch beim Zeitsprung", () =>
        {
            foreach (var meter in new[] { 1, 20, 45 })
            {
                var p = Plan(Wasserquellenart.Marktbrunnen, meter);
                var a = new Loeschablauf(new("Haus", 30, 600, Loeschphase.Aufbau, p.Quelle, p.Weg, p.Plaetze,
                    p.Traeger, p.Lieferabstand, 0), p.Daten);
                for (int j = 20; j >= 0; j--)
                {
                    var ab = a.Entnahme(j);
                    var an = a.Rueckgabe(j);
                    Pruefe.Wahr(a.Vorrat(ab) >= 0, "kein fehlender Eimer");
                    Pruefe.Gleich(a.Vorrat(ab) + 1, a.Vorrat(ab - 0.001));
                    Pruefe.Gleich(a.Vorrat(an) - 1, a.Vorrat(an - 0.001));
                }
            }
        })
    };
}
