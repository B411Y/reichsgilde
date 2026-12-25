using System.Numerics;
using Reichsgilde;

/// <summary>Die Regeln der Würfelbühne ohne Godot (<c>game/scripts/WuerfelModell.cs</c>): Augenlage, Startdrehung, Gültigkeit, Auswahl der Bahn.</summary>
static class WuerfelModellTests
{
    /// <summary>Alle 24 Lagen eines Würfels, dazu jeweils ein wenig verkantet (wie die Physik sie liefert).</summary>
    private static IEnumerable<Quaternion> Endlagen()
    {
        for (var a = 1; a <= 6; a++)
            for (var v = 0; v < 4; v++)
            {
                var lage = WuerfelModell.Startdrehung(Quaternion.Identity, a, v);
                yield return lage;
                yield return Quaternion.Normalize(Quaternion.CreateFromYawPitchRoll(0.7f, 0.02f, -0.02f) * lage);
            }
    }

    /// <summary>Breite durch Höhe des Bildes: 5:4, 4:3, 16:10, 16:9, 21:9, 32:9.</summary>
    private static readonly float[] Bildformate = { 1.25f, 4 / 3f, 1.6f, 16 / 9f, 2560 / 1080f, 32 / 9f };

    private static (Vector3, Quaternion) Liegt(float x, float y, Quaternion? d = null) => (new Vector3(x, y, 0), d ?? Quaternion.Identity);

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Würfel: Gegenseiten ergeben 7, jede Achse kommt einmal vor", () =>
        {
            for (var a = 1; a <= 6; a++)
            {
                Pruefe.Gleich(-WuerfelModell.Achse(a), WuerfelModell.Achse(7 - a));
                Pruefe.Wahr(Math.Abs(WuerfelModell.Achse(a).Length() - 1) < 1e-6, "Achse hat die Länge 1");
            }
            Pruefe.Gleich(6, Enumerable.Range(1, 6).Select(WuerfelModell.Achse).Distinct().Count());
        }),

        ("Würfel: Die Startdrehung bringt aus jeder Endlage jede Augenzahl nach oben, vier verschiedene Drehungen je Zahl", () =>
        {
            foreach (var ende in Endlagen())
                for (var augen = 1; augen <= 6; augen++)
                {
                    var bilder = new HashSet<string>();
                    for (var viertel = 0; viertel < 4; viertel++)
                    {
                        var d = WuerfelModell.Startdrehung(ende, augen, viertel);
                        Pruefe.Gleich(augen, WuerfelModell.Oben(ende * d));
                        // eine der 24 Drehungen des Würfels: jede Achse fällt wieder auf eine Achse
                        for (var a = 1; a <= 6; a++)
                        {
                            var bild = Vector3.Transform(WuerfelModell.Achse(a), d);
                            Pruefe.Wahr(Enumerable.Range(1, 6).Any(b => (bild - WuerfelModell.Achse(b)).Length() < 1e-4), "Achse trifft Achse");
                        }
                        bilder.Add(string.Join("", Enumerable.Range(1, 6).Select(a => Enumerable.Range(1, 6).MinBy(b => (Vector3.Transform(WuerfelModell.Achse(a), d) - WuerfelModell.Achse(b)).Length()))));
                    }
                    Pruefe.Gleich(4, bilder.Count);
                }
        }),

        ("Würfel: flach gilt, schräg und gestapelt nicht, draußen oder unruhig ist ein Fehler", () =>
        {
            const float h = WuerfelModell.Kante / 2;
            var schraeg = Quaternion.CreateFromAxisAngle(Vector3.UnitX, 0.5f);
            Pruefe.Gleich(Wurflage.Gueltig, WuerfelModell.Beurteilen(new[] { Liegt(0, h), Liegt(1, h - 0.005f) }, true));
            Pruefe.Gleich(Wurflage.Schraeg, WuerfelModell.Beurteilen(new[] { Liegt(0, h), Liegt(1, h * 1.3f, schraeg) }, true));
            Pruefe.Gleich(Wurflage.Gestapelt, WuerfelModell.Beurteilen(new[] { Liegt(0, h), Liegt(0.02f, h * 3) }, true));
            Pruefe.Gleich(Wurflage.Fehler, WuerfelModell.Beurteilen(new[] { Liegt(0, h), Liegt(1, h) }, false));
            Pruefe.Gleich(Wurflage.Fehler, WuerfelModell.Beurteilen(new[] { Liegt(0, h), Liegt(WuerfelModell.BrettBreite, h) }, true));
            Pruefe.Gleich(Wurflage.Fehler, WuerfelModell.Beurteilen(new[] { Liegt(0, -1), Liegt(1, h) }, true));
        }),

        ("Würfel: Gewählt wird die Bahn, die der Hand am nächsten kommt; aus leerem Vorrat keine", () =>
        {
            var vorrat = new WuerfelModell.Ansatz[] { new(-1.5f, 0, 0.5f), new(0, 0, 0.1f), new(0, 0, 0.9f), new(0, 0.5f, 0.9f), new(1.5f, 0, 0.5f) };
            Pruefe.Gleich(2, WuerfelModell.Waehlen(vorrat, new(0.1f, 0.05f, 1f)));
            Pruefe.Gleich(1, WuerfelModell.Waehlen(vorrat, new(0.1f, 0.05f, 0.2f)));
            Pruefe.Gleich(3, WuerfelModell.Waehlen(vorrat, new(0, 0.6f, 1f)));
            Pruefe.Gleich(0, WuerfelModell.Waehlen(vorrat, new(-1.8f, 0.1f, 0.5f)));
            Pruefe.Gleich(-1, WuerfelModell.Waehlen(Array.Empty<WuerfelModell.Ansatz>(), new(0, 0, 0)));
        }),

        ("Würfel: Der Kameraabstand hält alle Punkte im Bild", () =>
        {
            const float breit = 0.5f, hoch = 0.3f, anteil = 0.7f;
            var punkte = new Vector3[] { new(-1.4f, 0.2f, 0.1f), new(1.4f, -0.2f, -0.1f), new(0, 0.6f, 0.3f) };
            var d = WuerfelModell.AbstandFuer(punkte, breit, hoch, anteil);
            foreach (var p in punkte)
            {
                Pruefe.Wahr(MathF.Abs(p.X) / (d - p.Z) <= breit * anteil + 1e-4f, "seitlich im Bild");
                Pruefe.Wahr(MathF.Abs(p.Y) / (d - p.Z) <= hoch * anteil + 1e-4f, "in der Höhe im Bild");
            }
            Pruefe.Wahr(punkte.Any(p => MathF.Abs(p.X) / (d - 0.05f - p.Z) > breit * anteil || MathF.Abs(p.Y) / (d - 0.05f - p.Z) > hoch * anteil), "nicht weiter weg als nötig");
        }),

        ("Würfel: Das Brett liegt in jedem Bildformat genau in der Mitte, Becher und Kerze sind ganz zu sehen", () =>
        {
            foreach (var format in Bildformate)
            {
                var (abstand, tiefe) = WuerfelModell.RuhigerBlick(format);
                Vector2 Bild(Vector3 p) => WuerfelModell.ImBild(p, new(0, 0, tiefe), abstand, WuerfelModell.Neigung, format);
                var ecken = WuerfelModell.Brettecken().Select(Bild).ToList();
                Pruefe.Wahr(MathF.Abs(ecken.Max(e => e.Y) + ecken.Min(e => e.Y)) < 2e-3f, $"{format:0.00}: oben und unten gleich viel Tisch");
                Pruefe.Wahr(MathF.Abs(ecken.Max(e => e.X) + ecken.Min(e => e.X)) < 2e-3f, $"{format:0.00}: links und rechts gleich viel Tisch");
                var hoch = (ecken.Max(e => e.Y) - ecken.Min(e => e.Y)) / 2;
                Pruefe.Wahr(hoch <= WuerfelModell.BrettAnteil + 2e-3f && hoch > 0.42f, $"{format:0.00}: das Brett füllt {hoch:P0} der Bildhöhe");
                if (format > 1.55f) Pruefe.Wahr(hoch > WuerfelModell.BrettAnteil - 2e-3f, $"{format:0.00}: volle Größe, nur schmale Bilder brauchen Abstand");
                foreach (var p in WuerfelModell.Randpunkte().Select(Bild))
                    Pruefe.Wahr(MathF.Max(MathF.Abs(p.X), MathF.Abs(p.Y)) <= WuerfelModell.RandAnteil + 2e-3f, $"{format:0.00}: Becher oder Kerze ragt aus dem Bild ({p})");
            }
        }),

        ("Würfel: Der Tisch füllt in jedem Bildformat das ganze Bild, auch aus der Nähe", () =>
        {
            void BisZumRand(float format, Vector3 blick, float abstand, float neigung)
            {
                var (sin, cos) = MathF.SinCos(neigung * MathF.PI / 180);
                var kamera = blick + new Vector3(0, sin, cos) * abstand;
                var tan = MathF.Tan(WuerfelModell.Bildwinkel * MathF.PI / 360);
                foreach (var (x, y) in new[] { (-1, -1), (-1, 1), (1, -1), (1, 1) })
                {
                    // Strahl durch die Bildecke bis zur Tischplatte
                    var strahl = new Vector3(x * tan * format, y * tan * cos - sin, -y * tan * sin - cos);
                    Pruefe.Wahr(strahl.Y < 0, $"{format:0.00}: die Kamera sieht über den Tisch hinaus");
                    var punkt = kamera + strahl * ((-WuerfelModell.TischTiefe - kamera.Y) / strahl.Y);
                    Pruefe.Wahr(MathF.Abs(punkt.X) < WuerfelModell.TischBreite / 2 && MathF.Abs(punkt.Z) < WuerfelModell.TischLaenge / 2, $"{format:0.00}, Neigung {neigung}: der Tisch endet im Bild ({punkt})");
                }
            }
            foreach (var format in Bildformate)
            {
                var (abstand, tiefe) = WuerfelModell.RuhigerBlick(format);
                BisZumRand(format, new(0, 0, tiefe), abstand, WuerfelModell.Neigung);
                foreach (var x in new[] { -1, 1 })
                    foreach (var z in new[] { -1, 1 }) // herangefahren an Würfel in einer Ecke des Bretts, auch auf halbem Weg
                    {
                        var ecke = new Vector3(x * WuerfelModell.BrettBreite / 2, 0, z * WuerfelModell.BrettTiefe / 2);
                        BisZumRand(format, ecke, WuerfelModell.Nahabstand, WuerfelModell.NeigungNah);
                        BisZumRand(format, ecke, abstand, WuerfelModell.NeigungNah);
                        BisZumRand(format, ecke, abstand, WuerfelModell.Neigung);
                    }
            }
        }),

        ("Würfel: Kerze und Becher stehen frei neben dem Brett", () =>
        {
            const float rand = WuerfelModell.BrettBreite / 2 + WuerfelModell.RandBreite;
            Pruefe.Wahr(WuerfelModell.Kerzenplatz.X + WuerfelModell.KerzeRadius < -rand - 0.1f, "die Kerze steht links neben dem Brett");
            Pruefe.Wahr(WuerfelModell.Becherplatz.X - WuerfelModell.BecherAussen > rand, "der Becher steht rechts neben dem Brett");
            Pruefe.Wahr(-WuerfelModell.TischTiefe + WuerfelModell.KerzeHoehe + WuerfelModell.FlammeHoehe < WuerfelModell.Nahabstand * 0.9f, "die Kamera bleibt über der Flamme");
        }),

        ("Würfel: Die Kerze flackert ruhig – sichtbar, aber ohne Sprünge in Helligkeit und Licht", () =>
        {
            const float schritt = 1 / 60f;
            var vorher = WuerfelModell.Flamme(0);
            var (dunkel, hell, weit) = (vorher.Helle, vorher.Helle, 0f);
            for (var i = 1; i < 60 * 600; i++) // zehn Minuten in Bildern zu 1/60 s
            {
                var f = WuerfelModell.Flamme(i * schritt);
                Pruefe.Wahr(MathF.Abs(f.Helle - vorher.Helle) < 0.0065f, $"Sekunde {i * schritt:0.0}: Helligkeit springt um {f.Helle - vorher.Helle:P1}");
                Pruefe.Wahr(new Vector2(f.X - vorher.X, f.Z - vorher.Z).Length() < 0.35f * schritt, $"Sekunde {i * schritt:0.0}: die Flamme zuckt");
                Pruefe.Wahr(f.Hoehe is > 0.75f and < 1.1f, $"Sekunde {i * schritt:0.0}: Höhe {f.Hoehe}");
                (dunkel, hell, weit) = (MathF.Min(dunkel, f.Helle), MathF.Max(hell, f.Helle), MathF.Max(weit, new Vector2(f.X, f.Z).Length()));
                vorher = f;
            }
            Pruefe.Wahr(dunkel is > 0.85f and < 0.93f && hell is > 1.03f and < 1.06f, $"Helligkeit zwischen {dunkel} und {hell}");
            Pruefe.Wahr(weit is > 0.08f and < 0.14f, $"die Spitze neigt sich bis {weit}, sichtbar und in ihrem Kasten (WuerfelFormen.Flamme)");
        }),

        ("Würfel: Vom Rand aus wird der Winkel zum Brett hin begrenzt", () =>
        {
            Pruefe.Gleich(0.2f, WuerfelModell.WinkelBegrenzen(0, 0.2f));
            Pruefe.Wahr(WuerfelModell.WinkelBegrenzen(1.9f, 0.8f) < 0.05f, "rechts außen nicht weiter nach rechts");
            Pruefe.Wahr(WuerfelModell.WinkelBegrenzen(-1.9f, -0.8f) > -0.05f, "links außen nicht weiter nach links");
        }),
    };
}
