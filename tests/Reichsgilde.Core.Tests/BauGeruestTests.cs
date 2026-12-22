namespace Reichsgilde.Core.Tests;

static class BauGeruestTests
{
    sealed record Bau(string Datei, float Giebel, float[] Haus, float[] Feld);

    // Eine Gerüstseite mit vier Feldern. Haus: niedrigste, Feld: Höhe in der Mitte des Feldes, wie in Stadtansicht.GeruestBauen.
    static readonly Bau[] Bauten =
    {
        new("gebaeude/prediger", 18, new[] { 7.2f, 7.2f, 3.0f, 0f }, new[] { 9f, 12f, 18f, 18f }), // Schiff, Turm, Kirchhof
        new("gebaeude/schmied", 10, new[] { 6.1f, 8f, 2.4f, 0.5f }, new[] { 7f, 10f, 3f, 0.5f }),
        new("gebaeude/neubau/wohnhaus_mensch_s2_g1", 9, new[] { 6f, 7f, 7f, 6f }, new[] { 7.5f, 9f, 9f, 7.5f }),
        new("gebaeude/unbekannt", 5.5f, new[] { 3f, 4f, 4f, 3f }, new[] { 4f, 5.5f, 5.5f, 4f }),
    };

    static (float[] Lagen, List<(int Von, int Bis, GeruestHolz Holz)> Hoelzer) Seite(Bau b)
    {
        var lagen = BauHoehe.Geruestlagen(b.Datei, b.Giebel);
        var felder = b.Feld.Select(h => lagen.FirstOrDefault(l => l >= h - 0.8f, lagen[^1])).ToArray();
        var traegt = Enumerable.Range(0, 4).Select(f => BauGeruest.Oberste(lagen, felder[f], b.Haus[f])).ToArray();
        var liste = new List<(int, int, GeruestHolz)>();
        for (int p = 0; p < 5; p++)
        {
            int l = Math.Max(p - 1, 0), r = Math.Min(p, 3);
            liste.Add((l, r, new(9.2f, Holzart.Pfosten, 0, Math.Max(felder[l], felder[r]), Math.Min(b.Haus[l], b.Haus[r]), Math.Max(traegt[l], traegt[r]), p * 0.2f)));
        }
        for (int s = 0; s < lagen.Length; s++)
            for (int f = 0; f < 4; f++)
                foreach (var (art, tiefer) in new[] { (Holzart.Handlauf, 0f), (Holzart.Bohle, 0.9f), (Holzart.Querbalken, 1f), (Holzart.Strebe, 1.1f) })
                    liste.Add((f, f, new(lagen[s] - tiefer, art, s, felder[f], b.Haus[f], traegt[f], 0)));
        return (lagen, liste);
    }

    static float[] Bild(Bau b, float anteil, bool staub, bool neubau = true)
    {
        var (lagen, hoelzer) = Seite(b);
        float hoehe = BauHoehe.GeruestHoehe(anteil, b.Giebel, lagen);
        float deckung = staub && BauHoehe.Waechst(neubau, anteil) ? BauHoehe.Schnitt(anteil, b.Giebel) + 0.3f : float.PositiveInfinity;
        return hoelzer.Select(h => BauGeruest.Laenge(h.Holz, lagen[h.Holz.Stock], hoehe, deckung, neubau)).ToArray();
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Baugerüst: ohne Staub ändert sich am fertigen Dach (86 %) kein Holz", () =>
        {
            foreach (var b in Bauten)
            {
                var vorher = Bild(b, 0.8599f, false);
                Pruefe.Gleich(true, vorher.Any(l => l > 0));
                Pruefe.Gleich(true, vorher.SequenceEqual(Bild(b, 0.86f, false)));
                Pruefe.Gleich(true, vorher.SequenceEqual(Bild(b, 0.90f, false)));
            }
        });
        yield return ("Baugerüst: mit Staub kommt ab 86 % nur zum Vorschein, was in der Hülle stand", () =>
        {
            foreach (var b in Bauten)
            {
                var (_, hoelzer) = Seite(b);
                var frei = Bild(b, 0.86f, true);
                Pruefe.Gleich(true, frei.SequenceEqual(Bild(b, 0.86f, false)));
                for (int i = 0; i < frei.Length; i++)
                    if (frei[i] > 0) Pruefe.Gleich(true, frei[i] <= Math.Max(b.Haus[hoelzer[i].Von], b.Haus[hoelzer[i].Bis]));
            }
        });
        yield return ("Baugerüst: ohne Staub hat bei jedem Baufortschritt jedes Holz auf beiden Seiten tragende Pfosten, höchstens bis zum Ende seines Feldes", () =>
        {
            foreach (var b in Bauten)
            {
                var (_, hoelzer) = Seite(b);
                for (float a = 0; a <= 1; a += 0.0025f)
                {
                    var bild = Bild(b, a, false);
                    for (int i = 5; i < bild.Length; i++)
                    {
                        if (bild[i] <= 0) continue;
                        int f = hoelzer[i].Von;
                        Pruefe.Gleich(true, bild[f] >= bild[i] - 0.002f && bild[f + 1] >= bild[i] - 0.002f);
                        Pruefe.Gleich(true, bild[i] <= hoelzer[i].Holz.Feld);
                    }
                }
            }
        });
        yield return ("Baugerüst: ohne Staub kommt oder geht nie eine ganze Lage in einem Bild", () =>
        {
            foreach (var b in Bauten)
            {
                var (lagen, hoelzer) = Seite(b);
                var vorher = Bild(b, 0.01f, false);
                for (float a = 0.0105f; a < 0.999f; a += 0.0005f)
                {
                    var bild = Bild(b, a, false);
                    for (int s = 0; s < lagen.Length; s++)
                    {
                        var arten = Enumerable.Range(5, bild.Length - 5).Where(i => hoelzer[i].Holz.Stock == s && bild[i] > 0 != vorher[i] > 0)
                            .Select(i => hoelzer[i].Holz.Art).Distinct().Count();
                        Pruefe.Gleich(true, arten < 4);
                    }
                    vorher = bild;
                }
            }
        });
        yield return ("Baugerüst: am Umbau steht das Gerüst rundum bis zur obersten Lage jedes Feldes", () =>
        {
            foreach (var b in Bauten)
            {
                var (_, hoelzer) = Seite(b);
                var bild = Bild(b, BauHoehe.DachFertig, true, neubau: false);
                for (int i = 5; i < bild.Length; i++)
                    Pruefe.Gleich(hoelzer[i].Holz.Oberkante <= hoelzer[i].Holz.Feld + 0.001f, bild[i] > 0);
            }
        });
    }
}
