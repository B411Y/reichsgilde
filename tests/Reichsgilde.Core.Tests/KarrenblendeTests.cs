using Reichsgilde;

/// <summary>
/// Aus- und Einblenden der Karren (KW-14, <see cref="Karrenblende"/>): Dauer etwa 1 s, Reihenfolge in der Reihe und nie zwei Wagen, die an derselben Stelle
/// zugleich zu sehen sind. Drei Pferdekarren auf 120 m geradem Weg, Bild für Bild wie in <c>Stadtansicht.Karren.cs</c>.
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
            var halte = Karrenblende.Halte(100, typen);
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
        const int n = 3;
        const float laenge = 120, dt = 1f / 60, v = 0.8f;
        var typen = Enumerable.Repeat("Pferdekarren", n).ToArray();
        var weg = new System.Numerics.Vector2[] { new(0, 0), new(laenge, 0) };
        var halte = Karrenblende.Halte(laenge, typen);
        var meter = new float[n];
        var deck = new float[n];
        foreach (var hin in new[] { true, false })
        {
            var ein = new List<(int Wagen, int Bild, float Meter)>();
            var aus = new List<(int Wagen, int Bild)>();
            var wunsch = hin ? 0f : laenge;
            if (!hin) for (int i = 0; i < n; i++) meter[i] = halte[i];
            for (int bild = 0; bild < 60 * 600; bild++)
            {
                wunsch = hin ? Math.Min(laenge, wunsch + v * dt) : Math.Max(0, wunsch - v * dt);
                for (int i = 0; i < n; i++)
                {
                    var vorleute = new List<Karrenblende.Vordermann>();
                    var warten = false;
                    for (int j = 0; j < n; j++)
                    {
                        if (j == i || Karrenblende.Angekommen(typen[j], meter[j], halte[j], deck[j], hin) || !Karrenblende.Vorne(i, meter[i], j, meter[j], hin)) continue;
                        vorleute.Add(new(typen[j], meter[j]));
                        if (!hin && deck[j] < 1) warten = true;
                    }
                    var stelle = Math.Clamp(Karrenblende.Folgen(weg, laenge, Math.Min(wunsch, halte[i]), hin, typen[i], 3.94f, 0, vorleute), 0, hin ? laenge : halte[i]);
                    if (!hin && warten && meter[i] >= halte[i] - 0.02f) stelle = halte[i];
                    var bereich = Karrenblende.Bereich(weg, laenge, typen[i], hin, halte[i], 3.94f);
                    meter[i] = deck[i] <= 0 ? Karrenblende.Verborgen(meter[i], stelle, dt, hin, bereich, false) : hin ? (stelle > meter[i] ? Math.Min(stelle, meter[i] + dt) : meter[i]) : (stelle < meter[i] ? Math.Max(stelle, meter[i] - dt) : meter[i]);
                    var vorher = deck[i];
                    deck[i] = Karrenblende.Schritt(deck[i], Karrenblende.Soll(meter[i], bereich), dt, false);
                    if (vorher <= 0 && deck[i] > 0) ein.Add((i, bild, Math.Clamp(meter[i], bereich.Von, bereich.Bis)));
                    if (vorher > 0 && deck[i] <= 0) aus.Add((i, bild));
                    // KW-16: hin verschwindet keiner vor dem Halt, heim erscheint jeder dort
                    if (hin && deck[i] < vorher) Pruefe.Wahr(meter[i] >= halte[i] - 0.02f, $"Hinfahrt: Wagen {i} blendet schon bei {meter[i]:F2} m aus, Halt {halte[i]:F2} m");
                    if (!hin && vorher <= 0 && deck[i] > 0) Pruefe.Wahr(meter[i] >= halte[i] - 0.2f, $"Heimfahrt: Wagen {i} erscheint erst bei {meter[i]:F2} m, Halt {halte[i]:F2} m");
                }
                // nie zwei zu sehen, deren Drehpunkte näher als eine Gespannlänge beieinander sind
                for (int i = 0; i < n; i++)
                    for (int j = i + 1; j < n; j++)
                        if (deck[i] > 0 && deck[j] > 0)
                            Pruefe.Wahr(Math.Abs(meter[i] - meter[j]) >= 4.75f + 1.75f, $"{(hin ? "hin" : "zurück")} Bild {bild}: Wagen {i} und {j} bei {meter[i]:F2} und {meter[j]:F2} m");
            }
            var richtung = hin ? "Hinfahrt" : "Rückfahrt";
            Pruefe.Gleich(n, ein.Count, $"{richtung}: jeder blendet einmal ein");
            Pruefe.Gleich(n, aus.Count, $"{richtung}: jeder blendet einmal aus");
            // hin fährt der vorderste (höchste Nummer) zuerst, zurück der hinterste (Nummer 0); jeweils mit mindestens 1 s Abstand
            var folge = ein.Select(e => e.Wagen).ToArray();
            Pruefe.Wahr(folge.SequenceEqual(hin ? new[] { 2, 1, 0 } : new[] { 0, 1, 2 }), $"{richtung}: Reihenfolge {string.Join(",", folge)}");
            for (int k = 1; k < n; k++)
                Pruefe.Wahr(ein[k].Bild - ein[k - 1].Bild >= 60, $"{richtung}: Abstand beim Einblenden {ein[k].Bild - ein[k - 1].Bild} Bilder");
            // Ausblenden ebenfalls nacheinander, am eigenen Ziel
            Pruefe.Wahr(aus.Select(a => a.Wagen).SequenceEqual(hin ? new[] { 2, 1, 0 } : new[] { 0, 1, 2 }), $"{richtung}: Ausblenden {string.Join(",", aus.Select(a => a.Wagen))}");
            for (int i = 0; i < n; i++)
                Pruefe.Wahr(hin ? meter[i] >= halte[i] - 0.02f : meter[i] <= Karrenblende.HofHeim(typen[i]) + 0.02f, $"{richtung}: Wagen {i} am Ziel ({meter[i]:F2} m)");
            if (hin) Pruefe.Wahr(ein.All(e => Math.Abs(e.Meter - Karrenblende.HofHin("Pferdekarren")) < 0.05f), $"Einblenden am Hof: {string.Join(", ", ein.Select(e => e.Meter.ToString("F2")))}");
        }
    }
}
