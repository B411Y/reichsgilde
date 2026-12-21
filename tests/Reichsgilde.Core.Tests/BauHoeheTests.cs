namespace Reichsgilde.Core.Tests;

static class BauHoeheTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Bauhöhe folgt Spielminuten, begrenzt vor Beginn und nach dem Einzug", () =>
        {
            Pruefe.Gleich(0f, BauHoehe.Anteil(2, 200, 100));
            Pruefe.Gleich(0.5f, BauHoehe.Anteil(150, 200, 100));
            Pruefe.Gleich(1f, BauHoehe.Anteil(202, 200, 0));
        });
        yield return ("Staub und Deck wandern vom Fundament bis zum Giebel", () =>
        {
            Pruefe.Gleich(0.3f, BauHoehe.Schnitt(-1, 10.3f));
            Pruefe.Gleich(5.3f, BauHoehe.Schnitt(0.5f, 10.3f));
            Pruefe.Gleich(10.3f, BauHoehe.Schnitt(1, 10.3f));
        });
    }
}
