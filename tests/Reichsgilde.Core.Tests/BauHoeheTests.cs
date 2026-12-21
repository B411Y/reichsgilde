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
            Pruefe.Gleich(5.3f, BauHoehe.Schnitt(0.43f, 10.3f));
            Pruefe.Gleich(10.3f, BauHoehe.Schnitt(0.86f, 10.3f));
            Pruefe.Gleich(10.3f, BauHoehe.Schnitt(1, 10.3f));
        });
        yield return ("Gerüst erscheint am fertigen Dach und weicht vor dem Einzug von oben nach unten", () =>
        {
            Pruefe.Gleich(0f, BauHoehe.GeruestRest(0.85f));
            Pruefe.Gleich(1f, BauHoehe.GeruestRest(0.86f));
            Pruefe.Gleich(1f, BauHoehe.GeruestRest(0.90f));
            var vorher = 1f;
            for (int minute = 91; minute <= 100; minute++)
            {
                var anteil = BauHoehe.Anteil(minute, 100, 100);
                var rest = BauHoehe.GeruestRest(anteil);
                Pruefe.Gleich(true, rest < vorher && rest >= 0);
                Pruefe.Gleich(100 - minute, (int)MathF.Round(rest * 10));
                Pruefe.Gleich(10.3f, BauHoehe.Schnitt(anteil, 10.3f));
                vorher = rest;
            }
            Pruefe.Gleich(0f, BauHoehe.GeruestRest(1f));
            Pruefe.Gleich(0f, BauHoehe.GeruestRest(1.1f));
        });
    }
}
