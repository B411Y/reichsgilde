using Reichsgilde;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;

static class FrisurFarbTests
{
    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Frisuren: Nur Editorfiguren übernehmen den genauen Haarfarbton ins Rezept", () =>
        {
            foreach (var volk in Enum.GetValues<Volk>())
            {
                var p = new Person(7, "Grete", "Weber", volk, Geschlecht.Mann, 1370);
                FigurRezept Rezept() => FigurenBaukasten.Von(p, 1400, true, true, default);
                Pruefe.Wahr(Rezept().EditorHaar is null, volk.ToString());
                p.Kopf = 1101;
                var erwartet = new Bartfarbe(p.Erbgut.SichtbarerWert("haar_helligkeit"), p.Erbgut.SichtbarerWert("haar_rot"));
                Pruefe.Wahr(Rezept().EditorHaar == erwartet, volk.ToString());
            }
        }),
    };
}
