using System.Numerics;
using Reichsgilde;

/// <summary>Ausholen an engen Straßenecken (Wegbogen.cs): Der Zugpunkt fährt Bögen ab Deichsel / sin(KnickMax), die Räder rutschen nicht.</summary>
static class WegbogenTests
{
    static Vector2[] Punkte(List<(double X, double Z)> weg) => weg.Select(p => new Vector2((float)p.X, (float)p.Z)).ToArray();

    // Auf 5 cm Abstand zurückrechnen (Strasse erwartet einen Punkt je 5 cm).
    static List<(double X, double Z)> Fein(Vector2[] weg)
    {
        var liste = new List<(double X, double Z)> { (weg[0].X, weg[0].Y) };
        for (int i = 1; i < weg.Length; i++)
        {
            float l = Vector2.Distance(weg[i - 1], weg[i]);
            int n = Math.Max(1, (int)Math.Ceiling(l / 0.05f));
            for (int k = 1; k <= n; k++)
            {
                var p = Vector2.Lerp(weg[i - 1], weg[i], (float)k / n);
                liste.Add((p.X, p.Y));
            }
        }
        return liste;
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Wegbogen: Pferd holt in engen Ecken aus, die Räder rutschen danach nicht seitlich", () =>
        {
            foreach (var (name, neu) in KarrenDriftTests.Gespanne())
            {
                var g = neu();
                float rmin = Wegbogen.KleinsterHalbmesser(g);
                foreach (var r in new[] { 3.0, 4.0, 6.0 })
                foreach (var links in new[] { true, false })
                {
                    var alt = KarrenDriftTests.Kurve(r, links);
                    var bogen = Fein(Wegbogen.Ausholen(Punkte(alt), rmin, (_, _) => true));
                    var vorher = KarrenDriftTests.Strasse(neu(), alt);
                    var nachher = KarrenDriftTests.Strasse(neu(), bogen);
                    Console.WriteLine($"  {name} Halbmesser {r} {(links ? "links" : "rechts")}: vorher {vorher.Groesste:F2} mm, nachher {nachher.Groesste:F2} mm, rmin {rmin:F2}");
                    if (r < rmin - 0.5)
                        Pruefe.Wahr(nachher.Groesste < Math.Max(2.0, vorher.Groesste / 3), $"Ausholen {name} Halbmesser {r}: {nachher.Groesste:F2} mm statt {vorher.Groesste:F2} mm");
                    Pruefe.Wahr(nachher.Groesste < 4.0, $"Querdrift nach dem Ausholen {name} Halbmesser {r}: {nachher}");
                }
            }
        });
        yield return ("Wegbogen: Ohne freien Platz bleibt der Weg, wie er ist", () =>
        {
            var g = new Gespannlauf(3.94, 0, 30, 3.0);
            var alt = Punkte(KarrenDriftTests.Kurve(4, true));
            var gleich = Wegbogen.Ausholen(alt, Wegbogen.KleinsterHalbmesser(g), (_, _) => false);
            Pruefe.Gleich(alt.Length, gleich.Length, "Punktzahl");
            for (int i = 0; i < alt.Length; i++) Pruefe.Wahr(alt[i] == gleich[i], $"Punkt {i} verändert");
        });
        yield return ("Wegbogen: Der neue Bogen schneidet kein Hindernis an der Innenseite der Ecke", () =>
        {
            var g = new Gespannlauf(3.94, 0, 30, 3.0);
            var alt = Punkte(KarrenDriftTests.Kurve(4, true)); // Ecke nach links: das Haus steht innen
            var haus = new Vector2(-4.5f, 24.5f);
            bool Frei(Vector2 p, float radius) => Vector2.Distance(p, haus) > radius;
            var neu = Wegbogen.Ausholen(alt, Wegbogen.KleinsterHalbmesser(g), Frei);
            foreach (var p in neu) Pruefe.Wahr(Frei(p, 2.6f) || alt.Contains(p), $"Punkt {p} zu nah am Haus");
        });
    }
}
