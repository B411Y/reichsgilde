namespace Reichsgilde.Core.Tests;

static class SchwarmzeitTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Glühwürmchen: nur im Umland auf der trockenen Uferseite", () =>
        {
            Pruefe.Wahr(Schwarmzeit.AmUfer(7, false, false), "Uferwiese");
            Pruefe.Wahr(!Schwarmzeit.AmUfer(7, true, false) && !Schwarmzeit.AmUfer(7, false, true)
                && !Schwarmzeit.AmUfer(18, false, false), "Stadt, Wasser, außerhalb");
        });
        yield return ("Fensterstaub und Glühwürmchen wechseln bei Dämmerung", () =>
        {
            Pruefe.Gleich(1f, Schwarmzeit.Nacht(22));
            Pruefe.Gleich(0.5f, Schwarmzeit.Nacht(5.25f));
            Pruefe.Gleich(0f, Schwarmzeit.Nacht(13));
            Pruefe.Gleich(1f, Schwarmzeit.Sonne(13, 0));
            Pruefe.Gleich(0f, Schwarmzeit.Sonne(13, 1));
            Pruefe.Gleich(0f, Schwarmzeit.Sonne(22, 0));
        });
    }
}
