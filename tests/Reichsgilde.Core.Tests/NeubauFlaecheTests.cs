namespace Reichsgilde.Core.Tests;

/// <summary>Grundfläche von Stadtpalais (Stufe 4) und Stadthof (Stufe 5): Größe nach dem Dateinamen und Lage von Punkten, auch bei Drehung (reine Rechnung).</summary>
static class NeubauFlaecheTests
{
    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("NeubauFlaeche: Größe nur für Stufe 4 (12 x 10) und 5 (16 x 14), alle Völker", () =>
        {
            foreach (var volk in new[] { "mensch", "zwerg", "elb", "halbling" })
            {
                Pruefe.Gleich((12.0, 10.0), Reichsgilde.NeubauFlaeche.Groesse($"gebaeude/neubau/wohnhaus_{volk}_s4_g1")!.Value);
                Pruefe.Gleich((16.0, 14.0), Reichsgilde.NeubauFlaeche.Groesse($"gebaeude/neubau/wohnhaus_{volk}_s5_g1")!.Value);
                Pruefe.Wahr(Reichsgilde.NeubauFlaeche.Groesse($"gebaeude/neubau/wohnhaus_{volk}_s3_g1") is null, $"{volk} S3 hat keine eigene Sperrfläche");
            }
            Pruefe.Wahr(Reichsgilde.NeubauFlaeche.Groesse("gebaeude/steinhaus") is null, "alte Modelle nicht");
        });
        yield return ("NeubauFlaeche: Punkte in und neben der Fläche, mit Drehung 0, 90, 180 und 270 Grad", () =>
        {
            var s4 = (12.0, 10.0);
            Pruefe.Wahr(Reichsgilde.NeubauFlaeche.Enthaelt(s4, 40, 20, 0, 40, 20), "Mitte");
            Pruefe.Wahr(Reichsgilde.NeubauFlaeche.Enthaelt(s4, 40, 20, 0, 45.9, 24.9), "Ecke innen");
            Pruefe.Wahr(!Reichsgilde.NeubauFlaeche.Enthaelt(s4, 40, 20, 0, 46.5, 20), "rechts daneben (halbe Breite 6 plus Rand 0,3)");
            Pruefe.Wahr(!Reichsgilde.NeubauFlaeche.Enthaelt(s4, 40, 20, 0, 40, 25.5), "hinter der Tiefe (halbe Tiefe 5 plus Rand)");
            // um 90 Grad gedreht tauschen Breite und Tiefe die Achsen
            Pruefe.Wahr(Reichsgilde.NeubauFlaeche.Enthaelt(s4, 40, 20, Math.PI / 2, 40, 25.9), "90 Grad: die lange Seite liegt in z");
            Pruefe.Wahr(!Reichsgilde.NeubauFlaeche.Enthaelt(s4, 40, 20, Math.PI / 2, 45.9, 20), "90 Grad: in x nur noch die halbe Tiefe");
            Pruefe.Wahr(Reichsgilde.NeubauFlaeche.Enthaelt(s4, 40, 20, Math.PI, 45.9, 24.9), "180 Grad wie 0 Grad");
            Pruefe.Wahr(Reichsgilde.NeubauFlaeche.Enthaelt(s4, 40, 20, 3 * Math.PI / 2, 40, 25.9), "270 Grad wie 90 Grad");
            Pruefe.Wahr(Reichsgilde.NeubauFlaeche.Enthaelt((16.0, 14.0), 0, 0, 0, 7.9, 6.9), "Stadthof Ecke innen");
            Pruefe.Wahr(!Reichsgilde.NeubauFlaeche.Enthaelt((16.0, 14.0), 0, 0, 0, 8.5, 0), "Stadthof rechts daneben");
        });
    }
}
