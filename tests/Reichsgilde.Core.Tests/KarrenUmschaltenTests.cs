using System.Numerics;
using Reichsgilde;
using Rechteck = Reichsgilde.Marktflaeche.Rechteck;

/// <summary>
/// KW-11: Beim Umschalten auf einen (neuen) Plan springt der Wagen nicht. Am Hof steht er schon vorher in der Lage, mit der der Plan beginnt
/// (Karrenfreiraum.Hofstellung), und ein neu gerechneter Plan schließt an die Lage des alten an (Karrenfreiraum.Anschliessen), auch wenn der
/// alte Wagen auf der Rückfahrt noch am Halt seiner Hinfahrt steht.
/// </summary>
static class KarrenUmschaltenTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Karren warten am Hof in der Lage, mit der ihr Plan beginnt", Hofstellung);
        yield return ("Karren springen beim Umschalten auf einen neuen Plan nicht", NeuerPlan);
    }

    static readonly Vector2[] Weg = { new(0, 0), new(0, 12), new(80, 12) };

    static Karrenfreiraum Plan(Gespannlauf lauf, Vector2 hofAchse)
    {
        var frei = new Karrenfreiraum(lauf);
        frei.Planen(Weg, 0, hofAchse, Weg[0], Gespannlauf.Wendeabstand("Pferdekarren"), 0, 7.3f, new List<Rechteck>(), new List<Rechteck>());
        return frei;
    }

    static void Hofstellung()
    {
        foreach (var achse in new[] { new Vector2(0, 1), new Vector2(0, -1), Vector2.Normalize(new Vector2(1, 1)) })
        {
            var lauf = new Gespannlauf(3.94, 0, 30, 3, 40);
            var plan = Plan(lauf, achse);
            var lage = new Karrenfreiraum(lauf).Hofstellung(Weg, achse, Weg[0], Gespannlauf.Wendeabstand("Pferdekarren"), 7.3f);
            Pruefe.Wahr(lage is { } l && l == plan.Hof, $"Hofstellung {achse}: {lage} statt {plan.Hof}");
        }
        // Auf kurzen Wegen beginnt die Fahrt auf der Gasse: keine Hofstellung
        var kurz = new Karrenfreiraum(new Gespannlauf(3.94, 0, 30, 3, 40)).Hofstellung(new[] { new Vector2(0, 0), new Vector2(0, 20) }, new(0, 1), Vector2.Zero, 2, 7.3f);
        Pruefe.Wahr(kurz is null, "kurzer Weg ohne Hofstellung");
    }

    static void NeuerPlan()
    {
        var lauf = new Gespannlauf(3.94, 0, 30, 3, 40);
        var achse = new Vector2(0, 1);
        // Hinfahrt mitten auf dem Weg, Halt am Ende der Hinfahrt (Rückfahrt hat gerade begonnen) und Rückfahrt unterwegs
        foreach (var (anteil, hin, zurueckAnteil) in new[] { (0.4f, true, -1f), (1f, true, 0.97f), (1f, true, 0.6f) })
        {
            var alt = Plan(lauf, achse);
            alt.Fahren(anteil, true, 1000, [], null);
            var pose = zurueckAnteil >= 0 && zurueckAnteil < 0.9f ? alt.Fahren(zurueckAnteil, false, 1000, [], null) : alt.Bild!.Value;
            float kern = zurueckAnteil >= 0 ? zurueckAnteil : anteil;
            var neu = Plan(lauf, achse);
            var hinterachse = alt.Achse(pose) - pose.Wagen * (float)lauf.Radstand;
            Pruefe.Wahr(neu.Anschliessen(hinterachse, pose.Wagen, kern, zurueckAnteil < 0), $"Anschluss bei {anteil}/{zurueckAnteil}");
            var danach = neu.Fahren(kern, zurueckAnteil < 0, 0, [], null);
            var sprung = Vector2.Distance(neu.Achse(danach), alt.Achse(pose));
            var drehung = MathF.Acos(Math.Clamp(Vector2.Dot(danach.Wagen, pose.Wagen), -1, 1));
            Pruefe.Wahr(sprung < 0.01f && drehung < 0.01f, $"Sprung {sprung:F3} m, {drehung * 180 / MathF.PI:F1} Grad bei {anteil}/{zurueckAnteil}");
            // und fährt von dort weiter, ohne zu springen
            var weiter = neu.Fahren(kern, zurueckAnteil < 0, 0.2f, [], null);
            Pruefe.Wahr(Vector2.Distance(neu.Achse(weiter), neu.Achse(danach)) <= 0.25f, "weiter ohne Sprung");
        }
    }
}
