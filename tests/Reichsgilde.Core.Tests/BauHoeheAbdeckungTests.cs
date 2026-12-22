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
        yield return ("S2 Staub Runde 11: die Zahl der Quellen wächst mit Umfang und Höhe, ohne Obergrenze", () =>
        {
            int Zahl(float b, float t, float h, int stufe)
            {
                var feld = new BauStaub.Hoehenfeld(b, t);
                feld.Dreieck((-b / 2, h, -t / 2), (b / 2, h, -t / 2), (-b / 2, h, t / 2));
                feld.Dreieck((b / 2, h, -t / 2), (b / 2, h, t / 2), (-b / 2, h, t / 2));
                return BauStaub.Quellen(feld, b, t, h, stufe, 1).Length;
            }
            foreach (var (b, t, h) in new[] { (6.5f, 6.5f, 5f), (8.5f, 10.4f, 8f), (16.4f, 14.4f, 10f), (40f, 30f, 14f) })
                foreach (int stufe in new[] { 0, 2 })
                {
                    float g = BauStaub.Groesse(stufe);
                    // Mindestens eine Quelle je Feld am Umriss, auch bei großen Bauten.
                    Pruefe.Gleich(true, Zahl(b, t, h, stufe) >= 2 * (b + t) * h / (BauStaub.AbstandUmfang * g * BauStaub.AbstandHoehe * MathF.Sqrt(g)) * 0.9f);
                    Pruefe.Gleich(true, Zahl(b, t, h + 4, stufe) > Zahl(b, t, h, stufe));
                }
        });
    }
}
