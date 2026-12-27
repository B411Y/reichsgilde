using Reichsgilde;
using Reichsgilde.Core.Zeit;

/// <summary>Das Licht der Büste folgt der Tageszeit (Portraetlicht.cs).</summary>
static class PortraetlichtTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Porträtlicht: nachts fast nur Kerze, mittags viel Fensterlicht, in jeder Jahreszeit", () =>
        {
            foreach (var jahreszeit in Enum.GetValues<Jahreszeit>())
            {
                Pruefe.Gleich(1f, Portraetlicht.Tagesanteil(12 * 60, jahreszeit), $"{jahreszeit} Mittag");
                Pruefe.Gleich(0f, Portraetlicht.Tagesanteil(22 * 60, jahreszeit), $"{jahreszeit} 22 Uhr");
            }
            var (tag, nacht) = (Portraetlicht.Fuer(12 * 60, Jahreszeit.Fruehling), Portraetlicht.Fuer(22 * 60, Jahreszeit.Fruehling));
            Pruefe.Wahr(tag.Fenster > 3 * tag.Kerze, "mittags führt das Fenster");
            Pruefe.Wahr(nacht.Kerze > 5 * nacht.Fenster, "nachts führt die Kerze");
            Pruefe.Wahr(nacht.Umgebung > 0.2f && nacht.Augen > 0, "die Schattenseite wird nicht schwarz, die Augen behalten ihren Lichtpunkt");
            var (morgen, abend) = (Portraetlicht.Fuer(6 * 60, Jahreszeit.Fruehling), Portraetlicht.Fuer(18 * 60, Jahreszeit.Fruehling));
            Pruefe.Wahr(morgen.Fenster > morgen.Kerze && morgen.Wand.B > morgen.Wand.R, "der Morgen ist kühl");
            Pruefe.Wahr(abend.Kerze > abend.Fenster && abend.Wand.R > abend.Wand.B, "abends führt die Kerze, warm");
            Pruefe.Wahr(abend.Fenster > 3 * nacht.Fenster, "abends bleibt Fensterlicht, nachts fast keines");
        }),
        ("Porträtlicht: weicher Übergang über den ganzen Spieltag, auch morgens und abends", () =>
        {
            foreach (var jahreszeit in Enum.GetValues<Jahreszeit>())
                for (var minute = Spielzeit.TagesbeginnMinute; minute < Spielzeit.TagesendeMinute; minute++)
                {
                    var (a, b) = (Portraetlicht.Fuer(minute, jahreszeit), Portraetlicht.Fuer(minute + 1, jahreszeit));
                    Pruefe.Wahr(Math.Abs(a.Kerze - b.Kerze) < 0.05f && Math.Abs(a.Fenster - b.Fenster) < 0.05f && Math.Abs(a.Wand.R - b.Wand.R) < 0.03f, $"{jahreszeit} {minute}");
                }
        }),
    };
}
