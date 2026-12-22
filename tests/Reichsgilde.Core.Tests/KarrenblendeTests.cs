using Reichsgilde;

/// <summary>
/// Aus- und Einblenden der Karren (KW-14, <see cref="Karrenblende"/>): Dauer etwa 1 s, Reihenfolge in der Reihe und nie zwei Wagen, die an derselben Stelle
/// zugleich zu sehen sind. Drei Pferdekarren auf 120 m geradem Weg, Bild für Bild mit <see cref="Karrenblende.Fahren"/> wie im Spiel.
/// </summary>
static class KarrenblendeTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Karrenblende: ein Blenden dauert 1 s, außerhalb des Bildes sofort", () =>
        {
            float d = 0;
            int bilder = 0;
            while (d < 1f) { d = Karrenblende.Schritt(d, true, 1f / 60, false); bilder++; }
            Pruefe.Wahr(bilder is >= 59 and <= 61, $"Einblenden {bilder} Bilder");
            bilder = 0;
            while (d > 0f) { d = Karrenblende.Schritt(d, false, 1f / 60, false); bilder++; }
            Pruefe.Wahr(bilder is >= 59 and <= 61, $"Ausblenden {bilder} Bilder");
            Pruefe.Gleich(1f, Karrenblende.Schritt(0, true, 1f / 60, true), "sofort");
        });
        yield return ("Karrenblende: am Hof und am Halt verborgen, unterwegs zu sehen; jeder Wagen hält mit dem Kopf am Ende des Weges (KW-16)", () =>
        {
            var typen = new[] { "Pferdekarren", "Großer Pferdekarren" };
            var gerade = new System.Numerics.Vector2[] { new(0, 0), new(100, 0) };
            var halte = typen.Select(t => Karrenblende.Halt(t, 100)).ToArray();
            for (var i = 0; i < typen.Length; i++) Pruefe.Gleich(100 - Karrenblende.HofHeim(typen[i]), halte[i], $"Halt {typen[i]}");
            var hin = Karrenblende.Bereich(gerade, 100, "Pferdekarren", true, 80, 3.94f);
            Pruefe.Wahr(!Karrenblende.Soll(0, hin) && !Karrenblende.Soll(hin.Von, hin) && Karrenblende.Soll(hin.Von + 0.1f, hin) && !Karrenblende.Soll(80, hin), "Hinfahrt");
            var heim = Karrenblende.Bereich(gerade, 100, "Pferdekarren", false, 80, 3.94f);
            Pruefe.Wahr(!Karrenblende.Soll(80, heim) && Karrenblende.Soll(79.9f, heim) && !Karrenblende.Soll(heim.Von, heim), "Heimfahrt");
            Pruefe.Wahr(Karrenblende.Bereich(gerade, 100, "Pferdekarren", true, 3, 3.94f).Von <= 1f, "kurzer Weg: wenigstens 2 m zu sehen");
        });
        yield return ("Karrenblende: drei Wagen blenden nacheinander ein und aus, nie zwei an derselben Stelle", Reihe);
    }

    static void Reihe()
    {
        const string typ = "Pferdekarren";
        var spiel = new Reichsgilde.Core.Tests.Karrenspiel([typ, typ, typ], 120); // prüft in jedem Bild, dass keine zwei ineinander stecken
        spiel.Laufen([0, 0, 0], 60, 0, 1, 1f / 60);
        spiel.FolgePruefen(1);
        foreach (var hin in new[] { true, false })
            foreach (var ein in new[] { true, false })
            {
                var folge = spiel.Ereignisse.Where(e => e.Hin == hin && e.Ein == ein).ToList();
                var was = $"{(hin ? "Hinfahrt" : "Rückfahrt")}, {(ein ? "Einblenden" : "Ausblenden")}";
                Pruefe.Gleich(hin ? "2,1,0" : "0,1,2", string.Join(",", folge.Select(e => e.Wagen)), was);
                for (var k = 1; k < folge.Count; k++) Pruefe.Wahr(folge[k].Bild - folge[k - 1].Bild >= 60, $"{was}: Abstand {folge[k].Bild - folge[k - 1].Bild} Bilder");
            }
        Pruefe.Wahr(spiel.KleinsteLuft >= 1.4f, $"Luft zwischen den Wagen {spiel.KleinsteLuft:F2} m");
    }
}
