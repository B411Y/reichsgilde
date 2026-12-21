namespace Reichsgilde.Core.Tests;

static class DunstzeitTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Dunst: Wasser, Ufersaum und feuchte Senken", () =>
        {
            Pruefe.Gleich(1f, Dunstzeit.Ortsanteil(0, -1));
            Pruefe.Gleich(0.5f, Dunstzeit.Ortsanteil(4.5f, 0));
            Pruefe.Gleich(0.5f, Dunstzeit.Ortsanteil(10, 1));
        });
        yield return ("Dunst: freie Wiese, Kuppe und trockene Senke bleiben klar", () =>
        {
            Pruefe.Gleich(0f, Dunstzeit.Ortsanteil(10, 0));
            Pruefe.Gleich(0f, Dunstzeit.Ortsanteil(4, -1));
            Pruefe.Gleich(0f, Dunstzeit.Ortsanteil(20, 2));
            Pruefe.Gleich(0f, Dunstzeit.Ortsanteil(float.PositiveInfinity, 2));
        });
        yield return ("Dunst: Morgen und Abend mit weichem Übergang an beiden Enden", () =>
        {
            Pruefe.Gleich(0f, Dunstzeit.Anteil(4, 1, null));
            Pruefe.Gleich(1f, Dunstzeit.Anteil(7, 1, null));
            Pruefe.Gleich(0.5f, Dunstzeit.Anteil(8.5f, 1, null));
            Pruefe.Gleich(0f, Dunstzeit.Anteil(12, 1, null));
            Pruefe.Gleich(1f, Dunstzeit.Anteil(18, 1, null));
            Pruefe.Gleich(0f, Dunstzeit.Anteil(22, 1, null));
        });
        yield return ("Dunst: Wind, Regen und Vorgabe begrenzen den Anteil", () =>
        {
            Pruefe.Gleich(0f, Dunstzeit.Anteil(7, 0, null));
            Pruefe.Gleich(0f, Dunstzeit.Anteil(18, 1, 0));
            Pruefe.Gleich(0.25f, Dunstzeit.Anteil(18, 0.5f, 0.5f));
        });
    }
}
