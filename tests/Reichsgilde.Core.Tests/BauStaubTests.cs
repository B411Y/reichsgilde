namespace Reichsgilde.Core.Tests;

static class BauStaubTests
{
    // Nummer 0 und Platz 0: der Durchgang beginnt bei Sekunde 0, die Phase ist 0.
    static BauStaub.Flug Bei(double s) => BauStaub.Bahn(0, 0, 54, s, 8, 10);
    // Platz 2 zieht frei (kein Gruppenplatz); dieselbe Phase wie Bei.
    static BauStaub.Flug Frei(double s) => BauStaub.Bahn(0, 2, 3, s - BauStaub.Dauer * 2 / 3, 8, 10);

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Arbeitsstaub entsteht: unsichtbar am Anfang, nach wenigen Sekunden dicht, über der Bauhöhe", () =>
        {
            Pruefe.Gleich(0f, Bei(0).Deckung);
            Pruefe.Gleich(true, Bei(0.1 * BauStaub.Dauer).Deckung > 0.9f);
            // Solange eine Wolke dicht ist, liegt sie über der Schnitthöhe; Gruppenwolken dicht darüber, freie höher.
            for (int i = 0; i < 20; i++)
            {
                var f = BauStaub.Bahn(3, i, 28, 5 + i * 1.3, 8, 10);
                // Füllwolken liegen absichtlich unter dem Schnitt (Rohbau und Flanken).
                if (f.Unten) { Pruefe.Gleich(true, f.Y < 0 && f.Y > -4.1f); continue; }
                if (f.Deckung > 0.5f) Pruefe.Gleich(true, f.Y > 0.1f);
                Pruefe.Gleich(true, f.Y > -0.9f);
            }
            Pruefe.Gleich(true, Bei(0.1 * BauStaub.Dauer).Y > 0.6f);
            Pruefe.Gleich(true, Frei(0.1 * BauStaub.Dauer).Y > 0.9f);
        });
        yield return ("Arbeitsstaub altert: wird größer, sinkt langsam und treibt weiter", () =>
        {
            var jung = Frei(0.1 * BauStaub.Dauer);
            var alt = Frei(0.8 * BauStaub.Dauer);
            Pruefe.Gleich(true, alt.Radius > jung.Radius);
            Pruefe.Gleich(true, alt.Y < jung.Y);
            Pruefe.Gleich(true, Math.Abs(alt.X - jung.X) + Math.Abs(alt.Z - jung.Z) > 0.5f);
            // Sinken statt Schweben: der Abstand wird kleiner, nie schlagartig.
            Pruefe.Gleich(true, Frei(0.5 * BauStaub.Dauer).Y > alt.Y);
        });
        yield return ("Arbeitsstaub löst sich über den Rest des Lebens langsam auf und ist vor dem Neustart weg", () =>
        {
            float vorher = Bei(0.25 * BauStaub.Dauer).Deckung;
            for (double a = 0.3; a < 1; a += 0.05)
            {
                float jetzt = Bei(a * BauStaub.Dauer).Deckung;
                Pruefe.Gleich(true, jetzt <= vorher + 0.0001f);
                // Jeder Schritt ändert die Deckung nur um einen kleinen Teil.
                Pruefe.Gleich(true, vorher - jetzt < 0.25f);
                vorher = jetzt;
            }
            Pruefe.Gleich(true, Bei(BauStaub.Dauer - 0.01).Deckung < 0.001f);
            Pruefe.Gleich(0f, Bei(BauStaub.Dauer).Deckung);
            Pruefe.Gleich(1, Bei(BauStaub.Dauer).Runde);
        });
        yield return ("Arbeitsstaub: Hoch hat mindestens 15 Wolken zugleich, Ultra mehr", () =>
        {
            int Sichtbar(int anzahl, double s)
            {
                int n = 0;
                for (int i = 0; i < anzahl; i++)
                    if (BauStaub.Bahn(3, i, anzahl, s, 8, 10).Deckung > 0.15f) n++;
                return n;
            }
            for (int s = 0; s < 120; s++)
            {
                int hoch = Sichtbar(BauStaub.Plaetze(false, 8, 10), s * 1.7);
                int ultra = Sichtbar(BauStaub.Plaetze(true, 8, 10), s * 1.7);
                Pruefe.Gleich(true, hoch >= 15 && hoch <= BauStaub.Plaetze(false, 8, 10));
                Pruefe.Gleich(true, ultra > hoch);
            }
        });
        yield return ("Arbeitsstaub hängt an der Baustelle und zieht in alle vier Quadranten", () =>
        {
            var a = BauStaub.Bahn(9, 2, 28, 3, 8, 10);
            Pruefe.Gleich(true, a != BauStaub.Bahn(7, 2, 28, 3, 8, 10));
            Pruefe.Gleich(true, a != BauStaub.Bahn(9, 5, 28, 3, 8, 10));
            var richtungen = new HashSet<(int, int)>();
            for (int i = 0; i < 64; i++)
            {
                var b = BauStaub.Bahn(9, 2, 28, 3 + BauStaub.Dauer * i, 8, 10);
                richtungen.Add((Math.Sign(b.X), Math.Sign(b.Z)));
            }
            Pruefe.Gleich(4, richtungen.Count);
            Pruefe.Gleich(a, BauStaub.Bahn(9, 2, 28, 3, 8, 10));
            // Der Anfang liegt über der Fläche.
            var anfang = Frei(0.2);
            Pruefe.Gleich(true, Math.Abs(anfang.X) < 8 * 0.5f && Math.Abs(anfang.Z) < 10 * 0.5f);
        });
        yield return ("Arbeitsstaub S2-8: zwei Drittel gehören zu Teilflächen, die das ganze Raster samt Ecken belegen", () =>
        {
            foreach (var (b, t) in new[] { (6.95f, 6.95f), (8.95f, 10.85f), (16.85f, 14.85f) })
                foreach (bool ultra in new[] { false, true })
                {
                    int n = BauStaub.Plaetze(ultra, b, t);
                    var (nx, nz) = BauStaub.Raster(b, t);
                    var belegt = new int[nx * nz];
                    int gruppe = 0;
                    for (int p = 0; p < n; p++)
                        if (BauStaub.Gruppe(p)) { gruppe++; belegt[BauStaub.Teilflaeche(p, b, t)]++; }
                    Pruefe.Gleich(true, Math.Abs(gruppe - n * 2 / 3) <= 1);
                    // Jede Zelle (auch die Ecken) hat mindestens drei Wolken, die Verteilung ist gleichmäßig.
                    Pruefe.Gleich(true, belegt.Min() >= 3 && belegt.Max() - belegt.Min() <= 1);
                }
        });
        yield return ("Arbeitsstaub S2-8: Gruppenwolken treiben nur kurz und bleiben über ihrer Teilfläche", () =>
        {
            float b = 16.85f, t = 14.85f;
            for (int p = 0; p < 142; p++)
            {
                if (!BauStaub.Gruppe(p)) continue;
                var (mx, mz, zx, zz) = BauStaub.ZellMitte(p, b, t);
                // Die Zellen reichen um den Rand über die Fläche hinaus (Vorderkante in der Schrägsicht).
                Pruefe.Gleich(true, Math.Abs(mx) <= b / 2 + BauStaub.Rand && Math.Abs(mz) <= t / 2 + BauStaub.Rand);
                for (double s = 0; s < 3 * BauStaub.Dauer; s += 0.7)
                {
                    var f = BauStaub.Bahn(4, p, 142, s, b, t);
                    // Viertel, Streuung, Drift und Pendeln, an Randzellen dazu der Schub nach außen.
                    Pruefe.Gleich(true, Math.Abs(f.X - mx) <= zx * 0.5f + 0.8f + 0.5f + BauStaub.AussenSchub + 0.01f);
                    Pruefe.Gleich(true, Math.Abs(f.Z - mz) <= zz * 0.5f + 0.8f + 0.5f + BauStaub.AussenSchub + 0.01f);
                }
            }
        });
        yield return ("Arbeitsstaub S2-8: jede Teilfläche hat zu jeder Zeit eine dichte Wolke (keine Lücke durch Alterung)", () =>
        {
            foreach (var (b, t) in new[] { (6.95f, 6.95f), (8.95f, 10.85f), (16.85f, 14.85f) })
                foreach (bool ultra in new[] { false, true })
                    foreach (int nummer in new[] { 1, 17, 4242 })
                    {
                        int n = BauStaub.Plaetze(ultra, b, t);
                        var (nx, nz) = BauStaub.Raster(b, t);
                        for (double s = 0; s < 2 * BauStaub.Dauer; s += 0.5)
                        {
                            var dicht = new bool[nx * nz];
                            for (int p = 0; p < n; p++)
                                if (BauStaub.Gruppe(p) && BauStaub.Bahn(nummer, p, n, s, b, t).Deckung >= 0.5f)
                                    dicht[BauStaub.Teilflaeche(p, b, t)] = true;
                            Pruefe.Gleich(true, dicht.All(d => d));
                        }
                    }
        });
        yield return ("Arbeitsstaub S2-8: Zuschlag der Frühphase bis 25 % voll, bis 35 % weich zurückgenommen", () =>
        {
            Pruefe.Gleich(11, BauStaub.Zuschlag(54));
            Pruefe.Gleich(29, BauStaub.Zuschlag(142));
            Pruefe.Gleich(1f, BauStaub.ZuschlagStaerke(0));
            Pruefe.Gleich(1f, BauStaub.ZuschlagStaerke(0.25f));
            Pruefe.Gleich(0f, BauStaub.ZuschlagStaerke(0.35f));
            Pruefe.Gleich(0f, BauStaub.ZuschlagStaerke(0.86f));
            float vorher = 1;
            for (float a = 0.25f; a <= 0.36f; a += 0.005f)
            {
                float jetzt = BauStaub.ZuschlagStaerke(a);
                Pruefe.Gleich(true, jetzt <= vorher && vorher - jetzt < 0.1f);
                vorher = jetzt;
            }
        });
        yield return ("Arbeitsstaub S2-8: Helligkeit je Wolke streut um höchstens ±18 %, fest je Durchgang", () =>
        {
            float min = 1, max = -1;
            for (int p = 0; p < 200; p++)
            {
                var f = BauStaub.Bahn(3, p, 200, 5, 8, 10);
                var g = BauStaub.Bahn(3, p, 200, 5.4, 8, 10);
                if (f.Runde == g.Runde) Pruefe.Gleich(f.Hell, g.Hell);
                min = Math.Min(min, f.Hell);
                max = Math.Max(max, f.Hell);
            }
            Pruefe.Gleich(true, min >= -0.18f && max <= 0.18f);
            Pruefe.Gleich(true, min < -0.10f && max > 0.10f);
        });
        yield return ("Arbeitsstaub Runde 10: Kuppen und Täler statt glatter Oberseite (Höhe der Gruppenwolken streut je Teilfläche)", () =>
        {
            float b = 16.85f, t = 14.85f;
            int n = BauStaub.Plaetze(true, b, t);
            for (double s = 3; s < 60; s += 7)
            {
                float min = 9, max = -9;
                for (int p = 0; p < n; p++)
                {
                    var f = BauStaub.Bahn(5, p, n, s, b, t);
                    if (!BauStaub.Gruppe(p) || f.Deckung < 0.5f) continue;
                    min = Math.Min(min, f.Y);
                    max = Math.Max(max, f.Y);
                }
                // Zwischen Tal und Kuppe liegen über einen Meter.
                Pruefe.Gleich(true, max - min > 1.0f);
            }
            // Das Kuppenfeld wechselt langsam und stetig.
            for (double s = 0; s < 140; s += 0.5)
                Pruefe.Gleich(true, Math.Abs(BauStaub.Kuppe(5, 3, s + 0.5) - BauStaub.Kuppe(5, 3, s)) < 0.03f);
        });
        yield return ("Arbeitsstaub Runde 10: ein Sechstel füllt Rohbau und Flanken unter dem Schnitt, innerhalb des Gerüsts", () =>
        {
            float b = 8.95f, t = 10.85f;
            int n = BauStaub.Plaetze(false, b, t), unten = 0;
            for (int p = 0; p < n; p++)
            {
                if (!BauStaub.Fuellung(p)) continue;
                unten++;
                Pruefe.Gleich(false, BauStaub.Gruppe(p));
                for (double s = 0; s < 48; s += 1.3)
                {
                    var f = BauStaub.Bahn(2, p, n, s, b, t);
                    Pruefe.Gleich(true, f.Unten && f.Y < 0);
                    Pruefe.Gleich(true, Math.Abs(f.X) < b / 2 + 1.2f && Math.Abs(f.Z) < t / 2 + 1.2f);
                }
            }
            Pruefe.Gleich(true, Math.Abs(unten - n / 6) <= 1);
        });
        yield return ("Arbeitsstaub S2-13: ab Niedrig, weniger und größere Wolken je Stufe, gleiche Deckungsfläche", () =>
        {
            float b = 16.85f, t = 14.85f;
            int[] n = { BauStaub.Plaetze(0, b, t), BauStaub.Plaetze(1, b, t), BauStaub.Plaetze(2, b, t), BauStaub.Plaetze(3, b, t) };
            Pruefe.Gleich(true, n[0] < n[1] && n[1] < n[2] && n[2] < n[3]);
            Pruefe.Gleich(BauStaub.Plaetze(false, b, t), n[2]);
            Pruefe.Gleich(BauStaub.Plaetze(true, b, t), n[3]);
            Pruefe.Gleich(18, BauStaub.Plaetze(0, 3, 3));
            Pruefe.Gleich(24, BauStaub.Plaetze(1, 3, 3));
            // Zahl mal Kreisfläche bleibt mindestens so groß wie auf Hoch.
            for (int st = 0; st < 2; st++)
                Pruefe.Gleich(true, n[st] * BauStaub.Groesse(st) * BauStaub.Groesse(st) >= n[2] * 0.97f);
            Pruefe.Gleich(1f, BauStaub.Groesse(2));
            Pruefe.Gleich(1f, BauStaub.Groesse(3));
            // Auch auf Niedrig hat jede Teilfläche zu jeder Zeit eine dichte Wolke.
            foreach (int st in new[] { 0, 1 })
            {
                int m = BauStaub.Plaetze(st, b, t);
                var (nx, nz) = BauStaub.Raster(b, t, st);
                for (double s = 0; s < 2 * BauStaub.Dauer; s += 0.5)
                {
                    var dicht = new bool[nx * nz];
                    for (int p = 0; p < m; p++)
                        if (BauStaub.Gruppe(p) && BauStaub.Bahn(7, p, m, s, b, t, st).Deckung >= 0.5f)
                            dicht[BauStaub.Teilflaeche(p, b, t, st)] = true;
                    Pruefe.Gleich(true, dicht.All(d => d));
                }
            }
        });
    }
}
