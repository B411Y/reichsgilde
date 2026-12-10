using Reichsgilde.Core;
using Reichsgilde.Core.Gefahren;
using Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Brandsprung später (Datenversion 106, 10.12.2026): Der erste Wurf aufs Nachbarhaus fällt 45 Spielminuten nach dem Ausbruch, jeder weitere
/// 60 Minuten später, und je Meter Abstand zum Nachbarn (Kante zu Kante) 2,5 Minuten später. Daten ohne die Felder würfeln wie bisher
/// zur Mitte jeder Stunde (30, 90, 150 …).
/// </summary>
static class BrandsprungSpaeterTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Brandsprung später: Wurfminuten aus den Daten – 0 m 45, 3 m 53, 6 m 60, zweiter Wurf eine Stunde später", () =>
        {
            var sp = Wirtschaftsdaten.AusJson(File.ReadAllText(Datenpfad.Wirtschaft())).Blitz!.Sprung!;
            Pruefe.Gleich((45.0, 60.0, 2.5), (sp.ErsterWurf, sp.WurfAbstand, sp.ZuschlagJeMeter));
            Pruefe.Gleich(45L, sp.WurfMinute(0, 0));
            Pruefe.Gleich(53L, sp.WurfMinute(0, 3));   // 45 + 7,5 = 52,5 → halbe Minute auf
            Pruefe.Gleich(60L, sp.WurfMinute(0, 6));
            Pruefe.Gleich(113L, sp.WurfMinute(1, 3));
            Pruefe.Gleich(180L, sp.WurfMinute(2, 6));
        }),

        ("Brandsprung später: Ohne die Felder (ältere Daten) bleibt es bei der Mitte jeder Stunde, ohne Zuschlag", () =>
        {
            var alt = new BlitzSprungDaten();
            Pruefe.Gleich(30L, alt.WurfMinute(0, 6));
            Pruefe.Gleich(90L, alt.WurfMinute(1, 0));
            Pruefe.Gleich(150L, alt.WurfMinute(2, 3));
        }),

        ("Brandsprung später: Prüfung meldet negativen ersten Wurf, Zuschlag und Wurfabstand 0", () =>
        {
            var f = new List<string>();
            new BlitzSprungDaten().Pruefen(f);
            Pruefe.Gleich(0, f.Count, string.Join(" | ", f));
            foreach (var falsch in new[]
                     {
                         new BlitzSprungDaten { ErsterWurf = -1 }, new BlitzSprungDaten { WurfAbstand = 0 }, new BlitzSprungDaten { ZuschlagJeMeter = -0.5 },
                     })
            {
                f.Clear();
                falsch.Pruefen(f);
                Pruefe.Gleich(1, f.Count, string.Join(" | ", f));
            }
        }),
    };
}
