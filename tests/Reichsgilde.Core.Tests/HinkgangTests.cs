using Reichsgilde;

/// <summary>Hinkgang „Lahm“ (VS-1): Zeitplan und Wege aus game/scripts/Hinkgang.cs.</summary>
static class HinkgangTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Hinkgang: gleiches Tempo und gleiche Ankunft wie der gesunde Gang", () =>
        {
            for (int art = 0; art < 10; art++)
            for (int gang = 0; gang < 3; gang++)
            {
                var gesund = PassantenGang.Profil(art, gang);
                var lahm = Hinkgang.Aus(gesund);
                Pruefe.Ungefaehr(gesund.Tempo, lahm.Tempo, .000001);
                // 40 m Weg: dieselbe Zeit, aber mehr (kürzere) Umläufe
                Pruefe.Ungefaehr(40 / gesund.Tempo, lahm.Fortschritt(40, 1) * lahm.Dauer, .001);
                Pruefe.Ungefaehr(gesund.Fortschritt(40, 1) / Hinkgang.Kurz, lahm.Fortschritt(40, 1), .001);
            }
        });
        yield return ("Hinkgang: der lahme Fuß trägt kürzer, immer steht mindestens einer", () =>
        {
            int lahm = 0, gesund = 0, beide = 0;
            const int n = 10000;
            for (int i = 0; i < n; i++)
            {
                float p = i / (float)n;
                bool l = Hinkgang.Eigenphase(p, true) < Hinkgang.LastLahm, g = Hinkgang.Eigenphase(p, false) < Hinkgang.LastGesund;
                Pruefe.Gleich(true, l || g, $"Phase {p}: kein Fuß am Boden");
                if (l) lahm++; if (g) gesund++; if (l && g) beide++;
                Pruefe.Ungefaehr(1, Hinkgang.Gewicht(p, true) + Hinkgang.Gewicht(p, false), .00001);
                // Gewicht nur auf Füßen, die stehen
                if (!l) Pruefe.Gleich(true, Hinkgang.Gewicht(p, true) < .001f, $"Phase {p}");
                if (!g) Pruefe.Gleich(true, Hinkgang.Gewicht(p, false) < .001f, $"Phase {p}");
            }
            Pruefe.Ungefaehr(.54, lahm / (double)n, .001);
            Pruefe.Ungefaehr(.63, gesund / (double)n, .001);
            Pruefe.Ungefaehr(.17, beide / (double)n, .001);
        });
        yield return ("Hinkgang: Zeitabbildungen steigen stetig und schließen den Umlauf", () =>
        {
            foreach (bool lahm in new[] { true, false })
            foreach (float abheben in new[] { .575f, .59f })
            {
                float v = -1, r = -1;
                for (int i = 0; i <= 1000; i++)
                {
                    float x = i / 1000f, q = Hinkgang.Quellphase(x, lahm, abheben), k = Hinkgang.Rumpfphase(x);
                    Pruefe.Gleich(true, q > v && (i == 0 || q - v < .002f), $"Bein {x}");
                    Pruefe.Gleich(true, k > r && (i == 0 || k - r < .002f), $"Rumpf {x}");
                    (v, r) = (q, k);
                }
                Pruefe.Ungefaehr(0, Hinkgang.Quellphase(0, lahm, abheben), .00001);
                Pruefe.Ungefaehr(abheben, Hinkgang.Quellphase(Hinkgang.Last(lahm), lahm, abheben), .00001);
                Pruefe.Ungefaehr(1, Hinkgang.Quellphase(1, lahm, abheben), .00001);
            }
            // Ungleiche Schritte: der lahme Fuß greift weiter vor, der gesunde wird nachgesetzt; zusammen ein Schrittpaar
            var g = Hinkgang.Aus(PassantenGang.Profil(0, 0));
            Pruefe.Ungefaehr(g.Schrittpaar, g.Schritt(true) + g.Schritt(false), .0001);
            Pruefe.Gleich(true, g.Schritt(true) > 1.3f * g.Schritt(false));
            // Der gesunde Aufsatz (46 %) liegt im Rumpfclip bei der halben Schleife
            Pruefe.Ungefaehr(.5, Hinkgang.Rumpfphase(Hinkgang.AufsatzGesund), .001);
        });
        yield return ("Hinkgang: gerechneter Standweg hält den Fuß unter Last auf einem Millimeter, auch zwischen gerundeten Stützbildern (Formel, nicht der gebackene Clip)", () =>
        {
            for (int art = 0; art < 10; art++)
            for (int gang = 0; gang < 3; gang++)
            foreach (float mass in new[] { .64f, 1f, 1.35f })
            foreach (bool lahm in new[] { true, false })
            {
                var g = Hinkgang.Aus(PassantenGang.Profil(art, gang));
                int n = Math.Max(1, (int)Math.Round(g.Dauer * 30));
                double welt = 0, umlauf = 0;
                var nah = new Dictionary<int, List<double>>();
                var fern = new Dictionary<int, List<double>>();
                for (int i = 0; umlauf < 3; i++) // drei Umläufe, ungleichmäßiger Bildtakt
                {
                    // Lage des Aufsatzes: der wievielte Schritt dieses Fußes, und wie lange steht er schon?
                    double start = lahm ? umlauf : umlauf - Hinkgang.AufsatzGesund;
                    int schritt = (int)Math.Floor(start);
                    float u = (float)(start - schritt);
                    int a = (int)(u * n);
                    if (u >= .12f && (a + 1) / (float)n <= Hinkgang.Last(lahm))
                    {
                        double t = u * n - a, z0 = (double)(Half)g.Standweg(a / (float)n, lahm), z1 = (double)(Half)g.Standweg((a + 1) / (float)n, lahm);
                        if (!nah.ContainsKey(schritt)) { nah[schritt] = new(); fern[schritt] = new(); }
                        nah[schritt].Add(welt + mass * g.Standweg(u, lahm));
                        fern[schritt].Add(welt + mass * (z0 + t * (z1 - z0)));
                    }
                    double meter = g.Tempo * mass * g.Dauer / 240 * (i % 3 == 0 ? 1.42 : .79);
                    welt += meter;
                    umlauf += g.Fortschritt(meter, mass);
                }
                Pruefe.Gleich(true, nah.Count >= 3);
                foreach (var w in nah.Values.Concat(fern.Values).Where(w => w.Count > 5))
                    Pruefe.Gleich(true, w.Max() - w.Min() < .001, $"Art {art}, Gang {gang}, Maß {mass}, lahm {lahm}: {(w.Max() - w.Min()) * 1000} mm");
            }
        });
    }
}
