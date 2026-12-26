using Reichsgilde;
using Reichsgilde.Core.Dynastie;

static class GewandfarbeTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Gewandfarbe: Hauptfarbe des Wappens für das Gewand, Zweitfarbe für die Borten, in den Tönen des Wandbehangs", () =>
        {
            var wappen = Wappen.Vorlagen[0] with { Farbe1 = Tinktur.Blau, Farbe2 = Tinktur.Gold };
            var (gewand, borte) = Gewandfarbe.Zu(wappen);
            Pruefe.Gleich(Behangfarbe.Lesen("#3b5876"), gewand);
            Pruefe.Gleich(Behangfarbe.Lesen("#b8953a"), borte);
            var (anders, _) = Gewandfarbe.Zu(wappen with { Farbe1 = Tinktur.Silber });
            Pruefe.Gleich(Behangfarbe.Lesen(Gewandfarbe.Naturwolle), anders);
        }),
        ("Gewandfarbe: Bei jedem Paar von Wappenfarben hebt sich die Borte vom Gewand ab, kein Ton ist grell oder schwarz", () =>
        {
            foreach (var a in Enum.GetValues<Tinktur>())
                foreach (var b in Enum.GetValues<Tinktur>())
                {
                    if (a == b) continue; // lehnt schon das Wappen ab
                    var (gewand, borte) = Gewandfarbe.Zu(Wappen.Vorlagen[0] with { Farbe1 = a, Farbe2 = b });
                    Pruefe.Wahr(Gewandfarbe.Abstand(gewand, borte) >= 0.15f, $"{a} und {b}: {Gewandfarbe.Abstand(gewand, borte):F3}");
                    foreach (var ton in new[] { gewand, borte })
                        Pruefe.Wahr(Gewandfarbe.Helligkeit(ton) is > 0.12f and < 0.80f, $"{a} und {b}: Helligkeit {Gewandfarbe.Helligkeit(ton):F2}");
                }
        }),
    };
}
