using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde.Core.Tests;

// S2 (Baustelle mit Gerüst und Staub) gilt für alles, was gebaut werden kann: Jedes Modell eines baubaren Gebäudes hat eine eigene
// Geschosstabelle (BauHoehe), und der Staub wächst mit der Fläche, ohne dünner zu werden.
static class BauHoeheAbdeckungTests
{
    static string Datenordner => Path.GetDirectoryName(Datenpfad.Wirtschaft())!;

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("S2 Abdeckung: jede in der Stadt baubare Werkstatt hat ein Modell mit Geschosstabelle", () =>
        {
            var katalog = Gebaeudekatalog.AusDatei(Path.Combine(Datenordner, "katalog.json"));
            var daten = BauenTests.SpieldatenOhneZeilen.Value;
            int geprueft = 0;
            foreach (var (art, d) in daten.Betriebsarten)
            {
                // Neu gebaut wird nur Stufe 1 in der Stadt (Bauwesen.BauVerboten); höhere Stufen sind Umbauten desselben Modells.
                if (!d.InDerStadt) continue;
                var modell = katalog.Werkstatt(d.Beruf)?.Modell;
                Pruefe.Gleich(true, modell != null);
                Pruefe.Gleich(true, BauHoehe.Bekannt(modell!));
                geprueft++;
            }
            Pruefe.Gleich(true, geprueft >= 30);
        });
        yield return ("S2 Abdeckung: jedes Wohnhaus aller Stufen und Völker hat eine Geschosstabelle", () =>
        {
            var katalog = Gebaeudekatalog.AusDatei(Path.Combine(Datenordner, "katalog.json"));
            for (int stufe = 0; stufe < 5; stufe++)
                Pruefe.Gleich(true, BauHoehe.Bekannt(katalog.Wohnhaus(stufe)!.Modell!));
            var ordner = Path.Combine(Datenordner, "..", "assets", "modelle", "gebaeude", "neubau");
            var haeuser = Directory.GetFiles(ordner, "wohnhaus_*.glb").Select(Path.GetFileNameWithoutExtension)
                .Where(n => !n!.EndsWith("_innen") && !n.Contains("_bibliothek") && !n.Contains("_hinterzimmer")).ToList();
            Pruefe.Gleich(true, haeuser.Count >= 40);
            foreach (var name in haeuser)
                Pruefe.Gleich(true, BauHoehe.Bekannt(name!));
        });
        yield return ("S2 Abdeckung: ohne Tabelle gelten feste Lagen, jedes Modell bekommt ein Gerüst bis unter den First", () =>
        {
            Pruefe.Gleich(false, BauHoehe.Bekannt("gebaeude/unbekannt"));
            foreach (var hoehe in new[] { 2.5f, 6f, 9f, 14f })
            {
                var lagen = BauHoehe.Geruestlagen("gebaeude/unbekannt", hoehe);
                Pruefe.Gleich(true, lagen.Length >= 1);
                Pruefe.Gleich(hoehe * 0.84f, lagen[^1]);
            }
        });
        yield return ("S2 Staub: Wolkenzahl nach Fläche wie im Plan S2-8 (Klein, Bürgerhaus, mittlerer Bau, Werkstatt/Kirche)", () =>
        {
            foreach (var (b, t, hoch, ultra) in new[] { (6.5f, 6.5f, 32, 44), (8.5f, 10.4f, 54, 73), (12f, 10f, 72, 99), (16.4f, 14.4f, 142, 194) })
            {
                Pruefe.Gleich(hoch, BauStaub.Plaetze(false, b, t));
                Pruefe.Gleich(ultra, BauStaub.Plaetze(true, b, t));
            }
        });
        yield return ("S2 Staub: keine Obergrenze mehr, die Dichte je m² hält auch bei 176, 236 und 320 m² auf beiden Stufen", () =>
        {
            foreach (var (b, t) in new[] { (16f, 11f), (16f, 14.75f), (20f, 16f), (40f, 30f) })
            {
                float a = b * t;
                Pruefe.Gleich(true, BauStaub.Plaetze(false, b, t) >= 0.60f * a - 0.001f);
                Pruefe.Gleich(true, BauStaub.Plaetze(true, b, t) >= 0.82f * a - 0.001f);
                // Höchstens eine Wolke über dem Satz: kein Aufblähen.
                Pruefe.Gleich(true, BauStaub.Plaetze(false, b, t) < 0.60f * a + 1);
            }
            Pruefe.Gleich(106, BauStaub.Plaetze(false, 16f, 11f));
            Pruefe.Gleich(145, BauStaub.Plaetze(true, 16f, 11f));
            Pruefe.Gleich(192, BauStaub.Plaetze(false, 20f, 16f));
            Pruefe.Gleich(263, BauStaub.Plaetze(true, 20f, 16f));
            // Die frühere Kappung bei Faktor 2 (88 bzw. 120) gilt nicht mehr.
            Pruefe.Gleich(true, BauStaub.Plaetze(false, 20f, 16f) > 88 && BauStaub.Plaetze(true, 20f, 16f) > 120);
            // Untergrenze für kleine Häuser.
            Pruefe.Gleich(32, BauStaub.Plaetze(false, 3f, 3f));
            Pruefe.Gleich(44, BauStaub.Plaetze(true, 3f, 3f));
        });
    }
}
