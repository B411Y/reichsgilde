using Reichsgilde;

namespace Reichsgilde.Core.Tests;

/// <summary>
/// KW-14: Reihenfolge beim Einblenden am Hof, so wie das Spiel rechnet (<c>Stadtansicht.Karren.cs</c>): Die Wagen eines Betriebs kommen nacheinander dran, und
/// „auf dem Weg“ stammt bei den später gerechneten noch aus dem letzten Bild. Der Kern schickt alle drei zugleich los. Hin muss die höchste Nummer zuerst
/// einblenden (sie hält vorn am Markt), dann die nächste: 2, 1, 0. Vorher fuhr Nummer 0 allein los (die anderen standen im Bild noch am Hof): 0, 2, 1.
/// </summary>
public static class KarrenblendeReihenfolgeTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Karrenblende: hin blenden 2, 1, 0 ein, auch wenn der Kern alle zugleich losschickt und das Bild sie nacheinander rechnet", () =>
        {
            var folge = Einblenden(mitKern: true);
            Pruefe.Wahr(folge.SequenceEqual(new[] { 2, 1, 0 }), $"Reihenfolge {string.Join(",", folge)}");
        });
        yield return ("Karrenblende: ohne den Stand des Kerns führe Nummer 0 zuerst los (so war der Fehler im Spiel)", () =>
        {
            var folge = Einblenden(mitKern: false);
            Pruefe.Gleich(0, folge[0], $"Reihenfolge {string.Join(",", folge)}");
        });
        yield return ("Karrenblende: heim blenden 0, 1, 2 ein, auch wenn der Kern alle heimschickt, während 0 am Halt noch ausblendet", () =>
        {
            var folge = Heimfahrt(warten: true);
            Pruefe.Wahr(folge.SequenceEqual(new[] { 0, 1, 2 }), $"Reihenfolge {string.Join(",", folge)}");
        });
        yield return ("Karrenblende: ohne das Warten auf die Ankunft blendete heim ein anderer vor Nummer 0 ein (im Spiel 1, 0, 2)", () =>
        {
            var folge = Heimfahrt(warten: false);
            Pruefe.Wahr(folge[0] != 0, $"Reihenfolge {string.Join(",", folge)}");
        });
        yield return ("Karrenblende: ein Wagen, der außerhalb des Bildes wartete und ins Bild springt, blendet ein (KW-14)", VonAussen);
        yield return ("Karrenblende: die Ladung bleibt, bis der sichtbare Wagen seine Fahrt im Bild beendet hat, auch wenn der Kern schon weiter ist (KW-14)", () =>
        {
            Pruefe.Wahr(Karrenblende.KernWeiter(1f, true, false, false), "hin im Bild, Kern lädt am Ziel ab");
            Pruefe.Wahr(Karrenblende.KernWeiter(0.3f, true, false, true), "hin blendet aus, Kern schon auf der Heimfahrt");
            Pruefe.Wahr(Karrenblende.KernWeiter(1f, false, false, false), "heim im Bild, Kern schon am Betrieb");
            Pruefe.Wahr(!Karrenblende.KernWeiter(1f, true, true, false), "gleiche Fahrt: Überfall unterwegs zeigt sofort");
            Pruefe.Wahr(!Karrenblende.KernWeiter(1f, false, false, true), "gleiche Heimfahrt");
            Pruefe.Wahr(!Karrenblende.KernWeiter(0f, true, false, false), "ausgeblendet gilt der Kern");
        });
        yield return ("Karrenblende: ein wartender Wagen beginnt seine Fahrt im Bild am Halt bzw. am Hof, auch wenn der Kern weit voraus ist (KW-16)", () =>
        {
            var bereich = (Von: 5f, Bis: 70f);
            Pruefe.Wahr(Karrenblende.Verborgen(70f, 30f, 0.02f, false, bereich, false) is > 69.9f and < 70f, "heim am Halt");
            Pruefe.Wahr(Karrenblende.Soll(Karrenblende.Verborgen(70f, 30f, 0.001f, false, bereich, false), bereich), "auch bei sehr kleinen Schritten zu sehen");
            Pruefe.Wahr(Karrenblende.Verborgen(68f, 30f, 0.02f, false, bereich, true) is > 69.9f and < 70f, "heim nach dem Richtungswechsel");
            Pruefe.Wahr(Karrenblende.Verborgen(0f, 40f, 0.02f, true, bereich, false) is > 5f and < 5.1f, "hin am Hof");
            Pruefe.Wahr(Karrenblende.Verborgen(5f, 60f, 0.02f, false, bereich, false) is > 69.9f and < 70f, "heim schon wieder, während er am Hof ausblendete");
            Pruefe.Gleich(2f, Karrenblende.Verborgen(0f, 2f, 0.02f, true, bereich, false), "vor dem Stück folgt er dem Kern");
            Pruefe.Gleich(70f, Karrenblende.Verborgen(70f, 70f, 0.02f, false, bereich, false), "wartet er, bleibt er am Halt");
        });
        yield return ("Karrenblende: ein Wagen im Bild springt nie, auch wenn der Kern weit voraus ist, und setzt nie zurück (KW-14)", () =>
        {
            Pruefe.Gleich(21f, Karrenblende.Vorwaerts(21.5f, 0f, 0.5f, false), "heim, Kern schon am Hof (vorher ab 12 m Abstand gesprungen)");
            Pruefe.Gleich(4.5f, Karrenblende.Vorwaerts(4f, 80f, 0.5f, true), "hin, Kern schon am Halt");
            Pruefe.Gleich(4.2f, Karrenblende.Vorwaerts(4f, 4.2f, 0.5f, true), "nicht über das Ziel hinaus");
            Pruefe.Gleich(4f, Karrenblende.Vorwaerts(4f, 2f, 0.5f, true), "hin nie zurück");
            Pruefe.Gleich(20f, Karrenblende.Vorwaerts(20f, 35f, 0.5f, false), "heim nie zurück");
        });
    }

    // Der Wagen wartet unbeobachtet, der Kern ist weiter: Im Bild steht er mit einem Sprung an der neuen Stelle. Dort muss er einblenden (KW-14, blende4).
    static void VonAussen()
    {
        const float dt = 1f / 60;
        foreach (var vorher in new[] { 0f, 1f }) // verborgen am Halt bzw. unterwegs außerhalb des Bildes schon ganz da
        {
            var deck = Karrenblende.Bildschritt(vorher, true, dt, false, false, true, 25f);
            Pruefe.Wahr(deck is > 0f and < 0.05f, $"nach dem Sprung ins Bild fast verborgen statt {deck:F2} (vorher {vorher})");
            var bilder = 1;
            while (deck < 1f) { deck = Karrenblende.Bildschritt(deck, true, dt, false, true, true, 0f); bilder++; }
            Pruefe.Wahr(bilder is >= 59 and <= 61, $"Einblenden {bilder} Bilder");
        }
        Pruefe.Gleich(1f, Karrenblende.Bildschritt(0f, true, dt, false, false, false, 25f), "unbeobachtet sofort");
        Pruefe.Gleich(0f, Karrenblende.Bildschritt(1f, false, dt, false, false, false, 25f), "unbeobachtet sofort weg");
        Pruefe.Gleich(1f, Karrenblende.Bildschritt(0f, true, dt, true, false, true, 0f), "beim ersten Setzen gleich da");
        Pruefe.Gleich(1f, Karrenblende.Bildschritt(1f, true, dt, false, false, true, 0f), "rollt er herein, bleibt er ganz da");
        Pruefe.Gleich(0f, Karrenblende.Bildschritt(1f, false, dt, false, false, true, 25f), "springt er an sein Ziel, erscheint er dort nicht mehr");
    }

    // Wie in Köln am Neumarkt: 0 und 1 blenden am Halt noch aus (1 weiter als 0), 2 ist schon verborgen; der Kern schickt alle zugleich heim. Gerechnet wird
    // nacheinander wie im Spiel, die Richtung im Bild wechselt erst, wenn der Wagen ausgeblendet ist.
    static int[] Heimfahrt(bool warten)
    {
        const int n = 3;
        const float laenge = 76.3f, dt = 1f / 60, v = 1.3f;
        var typen = Enumerable.Repeat("Großer Pferdekarren", n).ToArray();
        var weg = new System.Numerics.Vector2[] { new(0, 0), new(laenge, 0) };
        var halte = Karrenblende.Halte(laenge, typen);
        var meter = (float[])halte.Clone();
        var deck = new[] { 0.7f, 0.15f, 0f };
        var hin = new[] { true, true, true };
        var ein = new List<int>();
        var wunsch = halte[1] - 1f; // hohes Tempo: der Kern ist auf der Heimfahrt schon weiter, während 0 im Bild noch ausblendet
        for (var bild = 0; bild < 60 * 300 && ein.Count < n; bild++)
        {
            wunsch = Math.Max(0, wunsch - v * dt);
            for (var i = 0; i < n; i++)
            {
                if (hin[i] && deck[i] > 0) // zu Ende ausblenden
                {
                    deck[i] = Karrenblende.Schritt(deck[i], false, dt, false);
                    continue;
                }
                hin[i] = false;
                var vorleute = new List<Karrenblende.Vordermann>();
                var wartet = false;
                for (var j = 0; j < n; j++)
                {
                    if (j == i) continue;
                    if (warten && Karrenblende.WartetAufAnkunft(i, j, hin[j], true)) wartet = true;
                    if (hin[j] || !Karrenblende.Vorne(i, meter[i], j, meter[j], false)) continue;
                    vorleute.Add(new(typen[j], meter[j]));
                    if (deck[j] < 1f && Karrenblende.Blendet(deck[j], meter[j], Karrenblende.Bereich(weg, laenge, typen[j], false, halte[j], 3.94f))) wartet = true;
                }
                var stelle = Math.Clamp(Karrenblende.Folgen(weg, laenge, Math.Min(wunsch, halte[i]), false, typen[i], 3.94f, 0, vorleute), 0, halte[i]);
                if (wartet && meter[i] >= halte[i] - 0.02f) stelle = halte[i];
                meter[i] = deck[i] <= 0 ? stelle : stelle < meter[i] ? Math.Max(stelle, meter[i] - v * dt) : meter[i];
                var vorher = deck[i];
                deck[i] = Karrenblende.Schritt(deck[i], Karrenblende.Soll(meter[i], Karrenblende.Bereich(weg, laenge, typen[i], false, halte[i], 3.94f)), dt, false);
                if (vorher <= 0 && deck[i] > 0) ein.Add(i);
            }
        }
        Pruefe.Gleich(n, ein.Count, "jeder blendet einmal ein");
        return ein.ToArray();
    }

    static int[] Einblenden(bool mitKern)
    {
        const int n = 3;
        const float laenge = 120, dt = 1f / 60, v = 0.8f;
        var typen = Enumerable.Repeat("Pferdekarren", n).ToArray();
        var weg = new System.Numerics.Vector2[] { new(0, 0), new(laenge, 0) };
        var halte = Karrenblende.Halte(laenge, typen);
        var meter = new float[n];
        var deck = new float[n];
        var aufWeg = new bool[n]; // wie KarrenAnsicht.AufWeg: gesetzt, wenn der Wagen in diesem Bild gerechnet ist
        var ein = new List<int>();
        var wunsch = 0f;
        for (var bild = 0; bild < 60 * 300 && ein.Count < n; bild++)
        {
            wunsch = Math.Min(laenge, wunsch + v * dt); // der Kern hat alle im selben Augenblick losgeschickt
            for (var i = 0; i < n; i++)
            {
                var vorleute = new List<Karrenblende.Vordermann>();
                for (var j = 0; j < n; j++)
                {
                    if (j == i || !Karrenblende.ImZug(aufWeg[j], mitKern) || !Karrenblende.Vorne(i, meter[i], j, meter[j], true)) continue;
                    vorleute.Add(new(typen[j], meter[j]));
                }
                var stelle = Math.Clamp(Karrenblende.Folgen(weg, laenge, Math.Min(wunsch, halte[i]), true, typen[i], 3.94f, 0, vorleute), 0, laenge);
                meter[i] = deck[i] <= 0 ? stelle : stelle > meter[i] ? Math.Min(stelle, meter[i] + dt) : meter[i];
                var bereich = Karrenblende.Bereich(weg, laenge, typen[i], true, halte[i], 3.94f);
                var vorher = deck[i];
                deck[i] = Karrenblende.Schritt(deck[i], Karrenblende.Soll(meter[i], bereich), dt, false);
                if (vorher <= 0 && deck[i] > 0) ein.Add(i);
                aufWeg[i] = true; // Etappe „Hin“: ab jetzt auf dem Weg
            }
        }
        Pruefe.Gleich(n, ein.Count, "jeder blendet einmal ein");
        return ein.ToArray();
    }
}
