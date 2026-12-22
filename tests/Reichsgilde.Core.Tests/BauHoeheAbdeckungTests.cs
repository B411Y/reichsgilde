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
        yield return ("S2 Staub: die Zahl der Wolken wächst mit der Fläche, die Dichte sinkt nie unter die des Wohnhauses", () =>
        {
            Pruefe.Gleich(BauStaub.PlaetzeHoch, BauStaub.Plaetze(false, 8.5f, 10.4f));
            Pruefe.Gleich(BauStaub.PlaetzeUltra, BauStaub.Plaetze(true, 8.5f, 10.4f));
            float dichte(float b, float t) => BauStaub.Plaetze(false, b, t) / (b * t);
            float bezug = dichte(8.5f, 10.4f);
            Pruefe.Gleich(true, BauStaub.Plaetze(false, 16.4f, 14.4f) > BauStaub.Plaetze(false, 8.5f, 10.4f));
            Pruefe.Gleich(true, BauStaub.Plaetze(true, 16.4f, 14.4f) <= 2 * BauStaub.PlaetzeUltra);
            // Kleine Gebäude sind mindestens so dicht wie das Wohnhaus; große bis zur Obergrenze von 2,0 ebenfalls.
            Pruefe.Gleich(true, dichte(6.5f, 6.5f) >= bezug * 0.99f);
            Pruefe.Gleich(true, dichte(12f, 10f) >= bezug * 0.97f);
            Pruefe.Gleich(true, dichte(13.4f, 11.4f) >= bezug * 0.97f);
        });
    }
}
