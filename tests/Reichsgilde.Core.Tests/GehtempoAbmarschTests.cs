using Reichsgilde;

/// <summary>
/// Später Abmarsch (Kölner Domportal, 19.12.2026): Wird ein Weg erst nach seinem Abmarsch geplant und steht die Figur sichtbar ohne Anschluss da,
/// geht sie jetzt los und braucht so lange wie geplant (<see cref="Gehtempo.AbmarschAbJetzt"/>); sonst bleibt der Plan.
/// </summary>
static class GehtempoAbmarschTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Später Abmarsch: Sichtbar ohne Anschluss geht die Figur jetzt los, die Gehzeit bleibt (Plan 100–300, jetzt 125 → 125–325)", () =>
        {
            var (start, ende) = Gehtempo.AbmarschAbJetzt(100, 300, 125, sichtbarOhneAnschluss: true);
            Pruefe.Gleich(125.0, start);
            Pruefe.Gleich(325.0, ende);
        });
        yield return ("Später Abmarsch: Unsichtbar, mit Anschluss oder noch nicht losgegangen bleibt der Plan", () =>
        {
            Pruefe.Gleich((100.0, 300.0), Gehtempo.AbmarschAbJetzt(100, 300, 125, sichtbarOhneAnschluss: false));
            Pruefe.Gleich((130.0, 300.0), Gehtempo.AbmarschAbJetzt(130, 300, 125, sichtbarOhneAnschluss: true));
            Pruefe.Gleich((125.0, 300.0), Gehtempo.AbmarschAbJetzt(125, 300, 125, sichtbarOhneAnschluss: true));
        });
    }
}
