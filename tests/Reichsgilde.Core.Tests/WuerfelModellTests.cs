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

        ("Würfel: Vom Rand aus wird der Winkel zum Brett hin begrenzt", () =>
        {
            Pruefe.Gleich(0.2f, WuerfelModell.WinkelBegrenzen(0, 0.2f));
            Pruefe.Wahr(WuerfelModell.WinkelBegrenzen(1.9f, 0.8f) < 0.05f, "rechts außen nicht weiter nach rechts");
            Pruefe.Wahr(WuerfelModell.WinkelBegrenzen(-1.9f, -0.8f) > -0.05f, "links außen nicht weiter nach links");
        }),
    };
}
