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
                        double q = gang == 0 ? (art is 2 or 3 ? PassantenGang.Bestandsphase(art, t) : t)
                            : p.Quellphase(t, art is 2 or 3 ? .575f : .59f);
                        if (q - t > .5) q--;
                        if (q - t < -.5) q++;
                        Pruefe.Gleich(true, q > vorher, $"Art {art}, Gang {gang}, Phase {t}");
                        vorher = q;
                    }
                }
            }
        });
        yield return ("Gangprofile unterscheiden sich paarweise in Schritt, Rumpf, Arm und Lastwechsel", () =>
        {
            for (int art = 0; art < 10; art++)
            for (int a = 0; a < 2; a++)
            for (int b = a + 1; b < 3; b++)
            {
                var x = PassantenGang.Profil(art, a);
                var y = PassantenGang.Profil(art, b);
                string ort = $"Art {art}, Gang {a} und {b}";
                Pruefe.Gleich(true, Math.Abs(x.Schritt - y.Schritt) >= .08f * Math.Max(x.Schritt, y.Schritt), ort);
                Pruefe.Gleich(true, Math.Abs(x.Armschwung - y.Armschwung) >= 6, ort);
                Pruefe.Gleich(true, Math.Abs(x.Neigung - y.Neigung) >= (art < 2 ? 1.5f : 5), ort);
                Pruefe.Gleich(true, Math.Abs(x.Kippen - y.Kippen) >= .7f, ort);
                if (art < 2) continue; // Menschen behalten ihre vorhandenen Profile.
                Pruefe.Gleich(true, Math.Abs(x.Wiegen - y.Wiegen) >= .008f, ort);
                Pruefe.Gleich(true, Math.Abs(x.Kopf - y.Kopf) >= 4, ort);
                Pruefe.Gleich(true, Math.Abs(x.Abrollen - y.Abrollen) >= .25f, ort);
            }
        });
        yield return ("Standweg und VAT bleiben auch bei Taktwechsel unter einem Millimeter", () =>
        {
            for (int art = 0; art < 10; art++)
            for (int gang = 0; gang < 3; gang++)
            foreach (float mass in new[] { .64f, 1f, 1.35f })
            {
                var p = PassantenGang.Profil(art, gang);
                int n = (int)Math.Round(p.Dauer * (art < 2 ? 30 : 24));
                // Für den Bestand von Ork und Oger folgt die Wurzel der
                // Spurmarke. Bei den übrigen Gängen läuft der Fuß zurück.
                float Ort(float u) => gang == 0 && art is 2 or 3 ? p.Standweg(u) : p.Vorschub(u);
                double welt = 0, phase = 0;
                var nah = new List<double>();
                var fern = new List<double>();
                for (int i = 0; phase <= (art < 2 ? .44 : .49); i++)
                {
                    if (phase >= .13)
                    {
                        int a = (int)(phase * n);
                        double t = phase * n - a;
                        double z0 = (double)(Half)Ort(a / (float)n);
                        double z1 = (double)(Half)Ort((a + 1) / (float)n);
                        nah.Add(welt + mass * Ort((float)phase));
                        fern.Add(welt + mass * (z0 + t * (z1 - z0)));
                    }
                    double meter = p.Tempo * mass * (i % 3 == 0 ? 1.42 : .69) / 240;
                    welt += meter;
                    phase += p.Fortschritt(meter, mass);
                }
                foreach (var werte in new[] { nah, fern })
                    Pruefe.Gleich(true, werte.Count > 20 && werte.Max() - werte.Min() < .001,
                        $"Art {art}, Gang {gang}, Maß {mass}, Weg {werte.Max() - werte.Min()} m");
            }
        });
    }
}
