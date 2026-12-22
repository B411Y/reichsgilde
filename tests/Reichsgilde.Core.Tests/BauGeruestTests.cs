namespace Reichsgilde.Core.Tests;

static class BauGeruestTests
{
    sealed record Bau(string Datei, float Giebel, float[,] Haus);

    // Haushöhen hinter den vier Feldern einer Seite: links, Mitte, rechts je Feld. Alle vier Seiten sehen gleich aus, nur der Versatz unterscheidet sich.
    static readonly Bau[] Bauten =
    {
        new("gebaeude/prediger", 18, new[,] { { 7.2f, 9f, 9f }, { 9f, 12f, 7.2f }, { 3f, 18f, 18f }, { 18f, 18f, 0f } }), // Schiff, Turm, Kirchhof
        new("gebaeude/schmied", 10, new[,] { { 6.1f, 7f, 8f }, { 8f, 10f, 8f }, { 8f, 3f, 2.4f }, { 2.4f, 0.5f, 0.5f } }),
        new("gebaeude/neubau/wohnhaus_mensch_s2_g1", 9, new[,] { { 6f, 7.5f, 9f }, { 9f, 9f, 7f }, { 7f, 9f, 9f }, { 9f, 7.5f, 6f } }),
        new("gebaeude/unbekannt", 5.5f, new[,] { { 3f, 4f, 5f }, { 4f, 5.5f, 5.5f }, { 5.5f, 5.5f, 4f }, { 5f, 4f, 3f } }),
    };

    const float Minute = 1f / 1140; // ein Bild je Spielminute bei einem Jahr Bauzeit

    // Dieselbe Aufteilung wie im Spiel (BauGeruest.Seite, Pfosten, Teil); hier kommen nur die Hölzer aus einer Liste statt aus dem Modell.
    static (float[] Lagen, List<(GeruestFeld[] Seite, int Feld, GeruestHolz Holz)> Hoelzer) Aufbau(Bau b)
    {
        var lagen = BauHoehe.Geruestlagen(b.Datei, b.Giebel);
        var liste = new List<(GeruestFeld[], int, GeruestHolz)>();
        for (int seite = 0; seite < 4; seite++)
        {
            var felder = BauGeruest.Seite(lagen, seite, (f, stelle) => b.Haus[f, stelle + 1]);
            for (int p = 0; p < 5; p++) liste.Add((felder, p, BauGeruest.Pfosten(felder, p, 9.2f)));
            for (int s = 0; s < lagen.Length; s++)
                for (int f = 0; f < 4; f++)
                    foreach (var (art, tiefer) in new[] { (Holzart.Handlauf, 0f), (Holzart.Bohle, 0.9f), (Holzart.Querbalken, 1f), (Holzart.Strebe, 1.1f) })
                        liste.Add((felder, f, BauGeruest.Teil(felder[f], lagen[s] - tiefer, art, s)));
        }
        return (lagen, liste);
    }

    static float[] Bild(Bau b, float anteil, bool neubau = true)
    {
        var (lagen, hoelzer) = Aufbau(b);
        return Bild(b, lagen, hoelzer, anteil, neubau);
    }

    static float[] Bild(Bau b, float[] lagen, List<(GeruestFeld[] Seite, int Feld, GeruestHolz Holz)> hoelzer, float anteil, bool neubau = true)
    {
        float hoehe = BauHoehe.GeruestHoehe(anteil, b.Giebel, lagen);
        return hoelzer.Select(h => BauGeruest.Laenge(h.Holz, lagen, hoehe, neubau)).ToArray();
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Baugerüst: ohne Staub ändert sich am fertigen Dach (86 %) kein Holz", () =>
        {
            foreach (var b in Bauten)
            {
                var vorher = Bild(b, 0.8599f);
                Pruefe.Gleich(true, vorher.Any(l => l > 0));
                Pruefe.Gleich(true, vorher.SequenceEqual(Bild(b, 0.86f)));
                Pruefe.Gleich(true, vorher.SequenceEqual(Bild(b, 0.90f)));
            }
        });
        yield return ("Baugerüst S2-16: kein Holz steht höher als das Haus hinter seinem Feld, auch nicht kurz vor dem fertigen Dach", () =>
        {
            foreach (var b in Bauten)
            {
                var (_, hoelzer) = Aufbau(b);
                foreach (float a in new[] { 0f, 0.3f, 0.6f, 0.85f, 0.86f, 0.87f, 0.9f })
                {
                    var bild = Bild(b, a);
                    for (int i = 0; i < bild.Length; i++)
                        if (bild[i] > 0 && hoelzer[i].Holz.Art != Holzart.Pfosten) Pruefe.Gleich(true, bild[i] <= hoelzer[i].Seite[hoelzer[i].Feld].Haus);
                }
            }
        });
        yield return ("Baugerüst: ohne Staub hat bei jedem Baufortschritt jedes Holz auf beiden Seiten tragende Pfosten, höchstens bis zum Ende seines Feldes", () =>
        {
            foreach (var b in Bauten)
            {
                var (lagen, hoelzer) = Aufbau(b);
                for (float a = 0; a <= 1; a += 0.0025f)
                {
                    var bild = Bild(b, lagen, hoelzer, a);
                    for (int i = 0; i < bild.Length; i++)
                    {
                        if (bild[i] <= 0 || hoelzer[i].Holz.Art == Holzart.Pfosten) continue;
                        var (seite, f, holz) = hoelzer[i];
                        int links = hoelzer.FindIndex(h => h.Seite == seite && h.Holz.Art == Holzart.Pfosten && h.Feld == f);
                        Pruefe.Gleich(true, bild[links] >= bild[i] - 0.002f && bild[links + 1] >= bild[i] - 0.002f);
                        Pruefe.Gleich(true, bild[i] <= holz.Feld);
                    }
                }
            }
        });
        yield return ("Baugerüst: ohne Staub kommt oder geht keine Holzart einer Lage in einem Bild, höchstens ein Viertel ihrer Felder", () =>
        {
            foreach (var b in Bauten)
            {
                var (lagen, hoelzer) = Aufbau(b);
                var vorher = Bild(b, lagen, hoelzer, 0);
                int wechsel = 0;
                for (int m = 1; m < 1140; m++)
                {
                    var bild = Bild(b, lagen, hoelzer, m * Minute);
                    var gruppen = Enumerable.Range(0, bild.Length).Where(i => hoelzer[i].Holz.Art != Holzart.Pfosten && bild[i] > 0 != vorher[i] > 0)
                        .GroupBy(i => (hoelzer[i].Holz.Stock, hoelzer[i].Holz.Art)).Select(g => g.Count()).ToArray();
                    wechsel += gruppen.Sum();
                    Pruefe.Gleich(true, gruppen.All(n => n <= 4));
                    // Pfosten wachsen und schrumpfen stetig, höchstens einen halben Meter je Minute.
                    for (int i = 0; i < bild.Length; i++)
                        if (hoelzer[i].Holz.Art == Holzart.Pfosten) Pruefe.Gleich(true, Math.Abs(bild[i] - vorher[i]) < 0.5f);
                    vorher = bild;
                }
                Pruefe.Gleich(true, wechsel > 20);
            }
        });
        yield return ("Baugerüst: Felder einer Seite – die Mitte bestimmt das Ende, die niedrigste Stelle die Lagen ohne Staub", () =>
        {
            var lagen = new[] { 3f, 6f, 9f };
            var felder = BauGeruest.Seite(lagen, 0, (f, stelle) => f == 0 ? 8f : f == 1 && stelle > 0 ? 3.5f : f == 3 ? 0.5f : 9f);
            Pruefe.Gleich((9f, 8f, 6f), (felder[0].Ende, felder[0].Haus, felder[0].Traegt));
            Pruefe.Gleich((9f, 3.5f, 3f), (felder[1].Ende, felder[1].Haus, felder[1].Traegt));
            Pruefe.Gleich((3f, 0.5f, 0f), (felder[3].Ende, felder[3].Haus, felder[3].Traegt));
            Pruefe.Gleich(6f, BauGeruest.Pfosten(felder, 1, 9).Traegt);
            Pruefe.Gleich(0f, BauGeruest.Pfosten(felder, 4, 9).Traegt);
            Pruefe.Gleich(16, Enumerable.Range(0, 4).SelectMany(s => BauGeruest.Seite(lagen, s, (_, _) => 9f)).Select(f => f.Versatz).Distinct().Count());
        });
        yield return ("Rohbau: Innenraum, Fundament und waagrechte Flächen gehen bis 86 % stetig in das fertige Haus über", () =>
        {
            Pruefe.Gleich(1f, BauHoehe.Offen(true, 0));
            Pruefe.Gleich(1f, BauHoehe.Offen(true, 0.80f));
            Pruefe.Gleich(0f, BauHoehe.Offen(true, 0.86f));
            Pruefe.Gleich(0f, BauHoehe.Offen(false, 0.5f));
            for (float a = 0; a < 1; a += Minute)
            {
                float d = BauHoehe.Offen(true, a) - BauHoehe.Offen(true, a + Minute);
                Pruefe.Gleich(true, d is >= 0 and < 0.03f);
            }
        });
        yield return ("Baugerüst: am Umbau steht das Gerüst rundum bis zur obersten Lage jedes Feldes", () =>
        {
            foreach (var b in Bauten)
            {
                var (_, hoelzer) = Aufbau(b);
                var bild = Bild(b, BauHoehe.DachFertig, neubau: false);
                for (int i = 0; i < bild.Length; i++)
                    if (hoelzer[i].Holz.Art != Holzart.Pfosten) Pruefe.Gleich(hoelzer[i].Holz.Oberkante <= hoelzer[i].Holz.Feld + 0.001f, bild[i] > 0);
            }
        });
    }
}
