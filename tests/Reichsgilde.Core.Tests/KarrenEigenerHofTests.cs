using System.Numerics;
using Reichsgilde;
using Reichsgilde.Core.Kartenwerkstatt;
using Rechteck = Reichsgilde.Marktflaeche.Rechteck;

/// <summary>
/// KW-12: Der Hof eines Umlandbetriebs liegt im Spiel in der Klickfläche seines eigenen Modells (Köln, Bauernhof an der Mühle: 6 cm innen). Diese
/// Sperrfläche zählt für die Planung der eigenen Wagen nicht (Karrenfreiraum.OhneEigenenHof); sonst dockten sie mit über 2 cm Querdrift an. Die
/// Hofreihe des Umlands rechnen Spiel und Fahrprobe gleich (Karrenfreiraum.UmlandReihe, Reihenplatz).
/// </summary>
static class KarrenEigenerHofTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Karren planen ohne das eigene Gebäude, in dem ihr Hof liegt", OhneEigenesGebaeude);
        yield return ("Die Hofreihe im Umland folgt Drehung und Anker des Modells", Umlandreihe);
    }

    static void OhneEigenesGebaeude()
    {
        var hof = new Vector2(0, 0);
        var haus = new Rechteck(9.9f, 0, 1, 0, 10, 6);      // Hof 10 cm innen
        var nachbar = new Rechteck(-12, 0, 1, 0, 1.9f, 3);  // 10 cm daneben: bleibt
        var fern = new Rechteck(40, 40, 0, 1, 2, 2);
        var umfeld = new List<Rechteck> { haus, nachbar, fern };
        var frei = Karrenfreiraum.OhneEigenenHof(umfeld, new[] { hof });
        Pruefe.Gleich(2, frei.Count, "nur das eigene Gebäude fällt weg");
        Pruefe.Wahr(!frei.Contains(haus) && frei.Contains(nachbar) && frei.Contains(fern), "das Haus um den Hof fällt weg, die anderen bleiben");
        // Auch ein seitlicher Platz der Reihe zählt
        var reihe = new Vector2(0, 4);
        var seitlich = new Rechteck(0, 9.5f, 1, 0, 3, 2);   // nur der Platz +4 m liegt darin
        Pruefe.Gleich(0, Karrenfreiraum.OhneEigenenHof([seitlich], Enumerable.Range(0, 3).Select(i => Karrenfreiraum.Reihenplatz(new(0, 4), reihe, i, 3)).ToArray()).Count,
            "Hofplatz der Reihe im Gebäude");
        Pruefe.Gleich(1, Karrenfreiraum.OhneEigenenHof([seitlich], [new Vector2(0, 4)]).Count, "nur der mittlere Platz: Gebäude bleibt");
        // Das eigene Modell enthält die Mitte des Betriebs, der Hof liegt knapp davor (Köln, Grube am Silberberg: 0,9 m)
        var modell = new Rechteck(0, 9, 1, 0, 8, 7.1f);     // Hof (0|0) 1,9 m außerhalb
        Pruefe.Gleich(1, Karrenfreiraum.OhneEigenenHof([modell], [hof]).Count, "ohne Mitte bleibt das Modell");
        Pruefe.Gleich(0, Karrenfreiraum.OhneEigenenHof([modell], [hof], new Vector2(1, 8)).Count, "mit der Mitte des Betriebs fällt es weg");
        Pruefe.Gleich(1, Karrenfreiraum.OhneEigenenHof([nachbar], [hof], new Vector2(1, 8)).Count, "fremde Häuser bleiben");
    }

    static void Umlandreihe()
    {
        foreach (var grad in new[] { 0.0, 30, 97.5, -140 })
            foreach (var ankerX in new[] { -2.5f, 0f, 3f })
            {
                // Godot: Basis(Vector3.Up, Drehung) * (±4, 0, 0) = (±4 cos, 0, ∓4 sin), wie Kartengeometrie.Dreh
                var x = Kartengeometrie.Dreh(1, 0, grad);
                var reihe = Karrenfreiraum.UmlandReihe(new Vector2((float)x.X, (float)x.Z) * 1.7f, ankerX); // der Maßstab des Modells zählt nicht
                float w = (float)(grad * Math.PI / 180), s = ankerX <= 0 ? 4 : -4;
                Pruefe.Wahr(Vector2.Distance(reihe, new Vector2(s * MathF.Cos(w), -s * MathF.Sin(w))) < 1e-4f, $"Reihe bei {grad} Grad, Anker {ankerX}: {reihe}");
            }
        var mitte = Karrenfreiraum.Reihenplatz(new(5, 7), new(0, 4), 1, 3);
        Pruefe.Wahr(mitte == new Vector2(5, 7) && Karrenfreiraum.Reihenplatz(new(5, 7), new(0, 4), 0, 2) == new Vector2(5, 5), "Mitte der Reihe am Hof");
        Pruefe.Wahr(Karrenfreiraum.AusBuchten(new(4, 0.2f), new(1, 0)) && !Karrenfreiraum.AusBuchten(new(0.5f, 4), new(-1, 0.15f)), "Buchten nur, wenn das erste Stück entlang der Reihe läuft");
    }
}
