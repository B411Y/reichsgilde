using Reichsgilde;

static class PassantenGangTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Gangwahl bleibt unabhängig von Besuchsreihenfolge und Vorzeichen", () =>
        {
            var ids = Enumerable.Range(-500, 1001).Append(int.MinValue).Append(int.MaxValue);
            var zuerst = ids.ToDictionary(i => i, PassantenGang.Wahl);
            foreach (int i in ids.Reverse()) Pruefe.Gleich(zuerst[i], PassantenGang.Wahl(i));
            foreach (int gang in Enumerable.Range(0, 3))
                Pruefe.Gleich(true, zuerst.Values.Count(g => g == gang) > 250);
            Pruefe.Gleich(true, zuerst.Values.All(g => g is >= 0 and < 3));
        });
        yield return ("Gangarten je Körper mit eigenem Schritt, Doppelstütze und stetigem Vorschub", () =>
        {
            for (int art = 0; art < 10; art++)
            {
                var alle = Enumerable.Range(0, 3).Select(g => PassantenGang.Profil(art, g)).ToArray();
                Pruefe.Gleich(3, alle.Select(p => p.Schritt).Distinct().Count());
                for (int gang = 0; gang < alle.Length; gang++)
                {
                    var p = alle[gang];
                    Pruefe.Gleich(true, p.Stuetzende is > .5f and < .67f);
                    Pruefe.Ungefaehr(1, p.Fortschritt(p.Tempo * p.Dauer, 1), .00001);
                    Pruefe.Ungefaehr(p.Vorschub(0), p.Vorschub(1), .00001);
                    double vorher = -1;
                    for (int i = 0; i <= 256; i++)
                    {
                        // Der Bestand wird direkt gespielt. Für Ork und Oger die
                        // zyklische Zeitkorrektur über den Nulldurchgang verfolgen.
                        float t = i / 256f;
                        double q = gang == 0 ? PassantenGang.Abspielphase(art, gang, t)
                            : p.Quellphase(t, art is 2 or 3 ? .575f : .59f);
                        if (q - t > .5) q--;
                        if (q - t < -.5) q++;
                        Pruefe.Gleich(true, q > vorher, $"Art {art}, Gang {gang}, Phase {t}");
                        vorher = q;
                    }
                }
            }
        });
        yield return ("Standfuß gleitet auch bei Taktwechsel und VAT-Interpolation weniger als zwei Zentimeter", () =>
        {
            for (int art = 0; art < 10; art++)
            for (int gang = 0; gang < 3; gang++)
            foreach (float mass in new[] { .64f, 1f, 1.35f })
            {
                var p = PassantenGang.Profil(art, gang);
                int n = (int)Math.Round(p.Dauer * 24);
                double welt = 0, phase = 0;
                for (int i = 0; phase <= p.Stuetzende; i++)
                {
                    int a = (int)(phase * n);
                    double nah = p.Vorschub((float)phase);
                    double fern = p.Vorschub(a / (float)n) * (1 - (phase*n-a)) + p.Vorschub((a+1) / (float)n) * (phase*n-a);
                    foreach (double z in new[] { nah, fern })
                        Pruefe.Gleich(true, Math.Abs(welt + mass * (z - p.Vorschub(0))) < .02, $"Art {art}, Gang {gang}, Phase {phase}");
                    double meter = p.Tempo * mass * (i % 3 == 0 ? 1.42 : .69) / 120;
                    welt += meter;
                    phase += p.Fortschritt(meter, mass);
                }
            }
        });
    }
}
