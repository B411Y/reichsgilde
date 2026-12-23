using System.Numerics;

namespace Reichsgilde.Core.Tests;

static class BauStaubTests
{
    // Ein Haus von 6 × 8 m mit Satteldach (Traufe 5 m, First 8 m) in einem Gerüst von 7 × 9 m.
    static BauStaub.Hoehenfeld Haus(float b = 7, float t = 9, bool turm = false)
    {
        var feld = new BauStaub.Hoehenfeld(b, t);
        void Flaeche(float x0, float z0, float y0, float x1, float z1, float y1)
        {
            feld.Dreieck((x0, y0, z0), (x1, y1, z0), (x0, y0, z1));
            feld.Dreieck((x1, y1, z0), (x1, y1, z1), (x0, y0, z1));
        }
        float hx = b / 2 - 0.5f, hz = t / 2 - 0.5f;
        Flaeche(-hx, -hz, 5, 0, hz, 8);
        Flaeche(0, -hz, 8, hx, hz, 5);
        if (turm) Flaeche(hx - 3, -hz, 16, hx, -hz + 3, 16);
        return feld;
    }

    static readonly uint[] Schluessel = { BauStaub.Schluessel(1, true), BauStaub.Schluessel(7, true), BauStaub.Schluessel(23, true) };

    static Staubwolken Neu(BauRohbauTests.Bau b, Arbeitsstelle[] stellen, uint schluessel, bool neubau = true) => new(stellen, schluessel, neubau, 2 * (b.Breite + b.Tiefe));

    static List<Staubwolken.Wolke> Leben(BauRohbauTests.Bau b, Arbeitsstelle[] stellen, uint schluessel, float schnitt, double sekunden, int stufe, bool neubau = true)
    {
        var w = Neu(b, stellen, schluessel, neubau);
        w.Setzen(schnitt, sekunden, stufe, true);
        return w.Lebende;
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Baustaub: Höhenfeld kennt Traufe, First und Turm", () =>
        {
            var feld = Haus(turm: true);
            Pruefe.Gleich(true, feld.Mittel(0, 2, 0.4f) > 7.4f);
            Pruefe.Gleich(true, Math.Abs(feld.Spitze(1.5f, -2.5f, 0.6f).Hoehe - 16) < 0.01f);
            Pruefe.Gleich(true, BauStaub.RandHoehe(feld, -3.5f, 2) < 8.1f);
            Pruefe.Gleich(0f, new BauStaub.Hoehenfeld(4, 4).Spitze(0, 0, 1).Hoehe);
        });
        yield return ("Baustaub S2-16: es sind immer Wolken in der Luft, vom ersten Bild an, je nach Hausgröße und Stufe, nie zu viele", () =>
        {
            foreach (var (b, stellen) in BauRohbauTests.Stellen.Value)
                for (int stufe = 0; stufe < 4; stufe++)
                {
                    double summe = 0;
                    int zahl = 0;
                    foreach (uint k in Schluessel)
                        foreach (float anteil in new[] { 0f, 0.3f, 0.55f, 0.85f })
                            for (double s = 0; s < 60; s += 1.1, zahl++) // jedes Mal frisch aufgestellt wie nach dem Laden
                            {
                                int n = Leben(b, stellen, k, BauHoehe.Schnitt(anteil, b.Hoehe), s, stufe).Count;
                                if (n < 2 || n > 20) throw new InvalidOperationException($"{b.Datei} Stufe {stufe} bei {anteil}, {s:0.0} s: {n} Wolken");
                                summe += n;
                            }
                    float umfang = 2 * (b.Breite + b.Tiefe);
                    Pruefe.Gleich(true, BauStaub.Plaetze(stufe, true, umfang) is >= 2 and <= BauStaub.MaxPlaetze);
                    if (stufe == 2) Pruefe.Gleich(true, summe / zahl is > 5 and < 15);
                }
            // Niedrig hat am wenigsten Wolken, dafür die größten.
            Pruefe.Gleich(true, Enumerable.Range(0, 3).All(s => BauStaub.Dichte(s).Takt > BauStaub.Dichte(s + 1).Takt && BauStaub.Dichte(s).Groesse >= BauStaub.Dichte(s + 1).Groesse));
        });
        yield return ("Baustaub S2-16: Wolken entstehen am Werkstück, steigen, treiben und wachsen, werden stetig dünner und vergehen; keine gleicht der anderen", () =>
        {
            var dauern = new List<double>();
            var radien = new List<float>();
            foreach (uint k in Schluessel)
                for (long n = -5; n < 60; n++)
                {
                    BauStaub.Flug? erste = null, vorher = null;
                    double dauer = 0, beginn = BauStaub.Beginn(k, 1, n, 2);
                    for (double s = beginn - 1; s < beginn + 8.5; s += 0.02)
                    {
                        if (BauStaub.Wolke(k, 1, n, s, 2) is not { } f) continue;
                        dauer += 0.02;
                        // Das Spiel sucht nur so weit zurück.
                        Pruefe.Gleich(true, BauStaub.Nummer(k, 1, s, 2) - n is >= 0 and < BauStaub.MaxJePlatz);
                        if (vorher is { } v)
                        {
                            Pruefe.Gleich(true, f.Hoch >= v.Hoch && f.Radius >= v.Radius && Math.Abs(f.Deckung - v.Deckung) < 0.09f && Math.Abs(f.Laengs - v.Laengs) < 0.03f);
                            Pruefe.Gleich(true, f.Spitze == v.Spitze && f.Saat == v.Saat && f.Hell == v.Hell);
                        }
                        Pruefe.Gleich(true, f.Deckung is >= 0 and <= 1 && f.Spitze is >= BauStaub.Zart and <= BauStaub.Kraeftig);
                        erste ??= f;
                        vorher = f;
                    }
                    var (a, e) = (erste!.Value, vorher!.Value);
                    Pruefe.Gleich(true, a.Deckung < 0.02f && e.Deckung < 0.02f && e.Hoch > a.Hoch + 0.3f);
                    Pruefe.Gleich(true, Math.Abs(a.Laengs) < 1.15f && Math.Abs(a.Hoch) < 0.3f && a.Aussen < 1.45f);
                    dauern.Add(dauer);
                    radien.Add(e.Radius);
                }
            Pruefe.Gleich(true, dauern.Min() is > 3.5 and < 4.1 && dauern.Max() is > 6.5 and < 7.1);
            Pruefe.Gleich(true, radien.Min() is > 1.85f and < 2.2f && radien.Max() is > 3.9f and < 4.25f);
        });
        yield return ("Baustaub S2-16: gestaubt wird an zwei bis vier offenen Stellen mit Abstand, höchstens an drei Seiten, die zweite gegenüber der ersten", () =>
        {
            foreach (var (b, stellen) in BauRohbauTests.Stellen.Value)
                foreach (float anteil in new[] { 0.05f, 0.3f, 0.5f, 0.8f, 0.85f })
                    foreach (uint k in Schluessel)
                    {
                        float schnitt = BauHoehe.Schnitt(anteil, b.Hoehe);
                        var gesehen = new HashSet<int>();
                        for (double s = 0; s < 90; s += 0.5)
                        {
                            var wahl = BauStaub.Belegung(k, stellen, schnitt, s, 4);
                            gesehen.Add(wahl[0]);
                            if (!wahl.All(i => i >= 0 && stellen[i].Offen(schnitt))) throw new InvalidOperationException($"{b.Datei} bei {anteil}, {s:0.0} s: Stellen {string.Join(",", wahl)}");
                            Pruefe.Gleich(true, wahl.Select(i => stellen[i].Seite).Where(x => x < 4).Distinct().Count() <= 3);
                            var erste = stellen[wahl[0]];
                            if (erste.Seite < 4 && stellen.Any(x => x.Offen(schnitt) && x.Seite == (erste.Seite + 2) % 4 && Vector3.Distance(x.Ort, erste.Ort) >= 3)) Pruefe.Gleich((stellen[wahl[0]].Seite + 2) % 4, stellen[wahl[1]].Seite);
                            for (int i = 0; i < 4; i++)
                                for (int j = 0; j < i; j++) Pruefe.Gleich(true, Vector3.Distance(stellen[wahl[i]].Ort, stellen[wahl[j]].Ort) >= 1.4f);
                        }
                        if (gesehen.Count < 3) throw new InvalidOperationException($"{b.Datei} bei {anteil}: nur {gesehen.Count} Stellen in 90 s"); // sie wechseln
                    }
        });
        yield return ("Baustaub S2-18: höchstens drei Zehntel der Ansicht liegen im Mittel unter sichtbarem Staub, nie mehr als die Hälfte", () =>
        {
            foreach (var (b, stellen) in BauRohbauTests.Stellen.Value)
                foreach (float anteil in new[] { 0.1f, 0.5f, 0.85f })
                    for (int stufe = 0; stufe < 4; stufe++)
                    {
                        double summe = 0;
                        int zahl = 0;
                        foreach (uint k in Schluessel)
                            for (int ecke = 0; ecke < 4; ecke++)
                                for (double s = ecke; s < 30; s += 6.1, zahl++)
                                {
                                    float schnitt = BauHoehe.Schnitt(anteil, b.Hoehe);
                                    // Schräg von oben auf eine Ecke, Kasten bis zum Schnitt. Sichtbar (ab 8 % Deckung) ist auch die kräftigste Wolke nur bis zu zwei Dritteln ihres Halbmessers (am Shader gerechnet: 0,65).
                                    var blick = Vector3.Normalize(new Vector3(ecke % 2 == 0 ? 1 : -1, 1.2f, ecke < 2 ? 1 : -1));
                                    Vector3 rechts = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, blick)), oben = Vector3.Cross(blick, rechts);
                                    var scheiben = Leben(b, stellen, k, schnitt, s, stufe).Where(w => w.Flug.Deckung * w.Flug.Spitze > 0.08f)
                                        .Select(w => (X: Vector3.Dot(w.Ort, rechts), Y: Vector3.Dot(w.Ort, oben), Tief: Vector3.Dot(w.Ort, blick), Radius: w.Flug.Radius * 0.66f)).ToArray();
                                    double staub = 0, ganz = 0;
                                    void Punkt(Vector3 p, float flaeche)
                                    {
                                        float x = Vector3.Dot(p, rechts), y = Vector3.Dot(p, oben), t = Vector3.Dot(p, blick);
                                        ganz += flaeche;
                                        if (scheiben.Any(w => w.Tief > t - w.Radius && (w.X - x) * (w.X - x) + (w.Y - y) * (w.Y - y) < w.Radius * w.Radius)) staub += flaeche;
                                    }
                                    const int n = 12;
                                    for (int i = 0; i < n; i++)
                                        for (int j = 0; j < n; j++)
                                        {
                                            float u = (i + 0.5f) / n - 0.5f, v = (j + 0.5f) / n;
                                            Punkt(new(u * b.Breite, v * schnitt, blick.Z > 0 ? b.Tiefe / 2 : -b.Tiefe / 2), b.Breite * schnitt * MathF.Abs(blick.Z));
                                            Punkt(new(blick.X > 0 ? b.Breite / 2 : -b.Breite / 2, v * schnitt, u * b.Tiefe), b.Tiefe * schnitt * MathF.Abs(blick.X));
                                            Punkt(new(u * b.Breite, schnitt, (v - 0.5f) * b.Tiefe), b.Breite * b.Tiefe * blick.Y);
                                        }
                                    if (staub > 0.5 * ganz) throw new InvalidOperationException($"{b.Datei} Stufe {stufe} bei {anteil}, {s} s: {staub / ganz:0.00}");
                                    summe += staub / ganz;
                                }
                        if (summe / zahl > 0.30) throw new InvalidOperationException($"{b.Datei} Stufe {stufe} bei {anteil}: im Mittel {summe / zahl:0.00}");
                    }
        });
        yield return ("Baustaub S2-16: gleicher Schlüssel, gleicher Verlauf, auch nach einem Sprung; andere Nummern und Umbauten stauben anders", () =>
        {
            var (b, stellen) = BauRohbauTests.Stellen.Value[0];
            float schnitt = BauHoehe.Schnitt(0.5f, b.Hoehe);
            foreach (uint k in Schluessel)
            {
                var laufend = Neu(b, stellen, k);
                for (double s = 0; s < 60; s += 0.25)
                {
                    laufend.Setzen(schnitt, s, 2, true);
                    Pruefe.Gleich(true, laufend.Lebende.SequenceEqual(Leben(b, stellen, k, schnitt, s, 2)));
                }
            }
            Pruefe.Gleich(false, BauStaub.Schluessel(4, true) == BauStaub.Schluessel(4, false));
            Pruefe.Gleich(true, Enumerable.Range(0, 200).Select(n => BauStaub.Schluessel(n, true)).Distinct().Count() == 200);
            Pruefe.Gleich(false, Leben(b, stellen, Schluessel[0], schnitt, 5, 2).SequenceEqual(Leben(b, stellen, Schluessel[1], schnitt, 5, 2)));
        });
        yield return ("Baustaub S2-16: Wolken wandern nicht mit dem Bau; am fertigen Dach kommen keine neuen, die alten treiben aus", () =>
        {
            var (b, stellen) = BauRohbauTests.Stellen.Value[0];
            var wolken = Neu(b, stellen, Schluessel[0]);
            var orte = new Dictionary<float, Vector3>();
            for (double s = 0; s < 40; s += 0.05)
            {
                wolken.Setzen(BauHoehe.Schnitt((float)(0.2 + s * 0.01), b.Hoehe), s, 2, true);
                foreach (var w in wolken.Lebende)
                {
                    if (orte.TryGetValue(w.Flug.Saat, out var alt)) Pruefe.Gleich(true, Vector3.Distance(alt, w.Ort) < 0.15f);
                    orte[w.Flug.Saat] = w.Ort;
                }
            }
            int vorher = wolken.Lebende.Count;
            for (double s = 40; s < 47.1; s += 0.05)
            {
                wolken.Setzen(b.Hoehe, s, 2, false);
                Pruefe.Gleich(true, wolken.Lebende.Count <= vorher && wolken.Lebende.All(w => orte.ContainsKey(w.Flug.Saat)));
            }
            Pruefe.Gleich(0, wolken.Lebende.Count);
        });
        yield return ("Baustaub S2-16: in der Pause steht der Staub, ein Hänger lässt keine Schläge ausfallen", () =>
        {
            Pruefe.Gleich(12.5, BauStaub.Uhr(12.5, 0.016, true));
            Pruefe.Gleich(true, Math.Abs(BauStaub.Uhr(12.5, 0.016, false) - 12.516) < 1e-9);
            Pruefe.Gleich(true, Math.Abs(BauStaub.Uhr(12.5, 8, false) - 12.6) < 1e-9);
        });
        yield return ("Baustaub S2-16: ein Wechsel der Grafikstufe lässt die gemeinsamen Plätze stehen, wo sie sind", () =>
        {
            foreach (var (b, stellen) in BauRohbauTests.Stellen.Value)
                foreach (uint k in Schluessel)
                    for (double s = 0; s < 120; s += 7)
                    {
                        float schnitt = BauHoehe.Schnitt(0.5f, b.Hoehe);
                        var ultra = BauStaub.Belegung(k, stellen, schnitt, s, 5);
                        for (int plaetze = 1; plaetze < 5; plaetze++) Pruefe.Gleich(true, BauStaub.Belegung(k, stellen, schnitt, s, plaetze).SequenceEqual(ultra.Take(plaetze)));
                    }
        });
        yield return ("Baustaub S2-16: am fertigen Dach verfliegt der letzte Staub stetig, bis 90 % ist er weg", () =>
        {
            Pruefe.Gleich(1f, BauStaub.Verfliegen(0.5f));
            Pruefe.Gleich(1f, BauStaub.Verfliegen(0.86f));
            Pruefe.Gleich(0f, BauStaub.Verfliegen(0.90f));
            Pruefe.Gleich(0f, BauStaub.Verfliegen(1));
            for (float a = 0.86f; a < 0.9f; a += 0.001f)
                Pruefe.Gleich(true, BauStaub.Verfliegen(a) - BauStaub.Verfliegen(a + 0.001f) is >= 0 and < 0.05f);
        });
        yield return ("Arbeitsstellen S2-16: jeder Bau hat vom ersten Tag bis zum Dach mehrere Stellen, fest am Werkstück und auf stehenden Bohlen", () =>
        {
            foreach (var (b, stellen) in BauRohbauTests.Stellen.Value)
            {
                for (float anteil = 0; anteil < 0.86f; anteil += 0.02f)
                {
                    int offen = stellen.Count(s => s.Offen(BauHoehe.Schnitt(anteil, b.Hoehe)));
                    if (offen < (anteil < 0.8f ? 2 : 1)) throw new InvalidOperationException($"{b.Datei} bei {anteil:0.00}: {offen} Stellen");
                }
                foreach (var art in new[] { Stellenart.Material, Stellenart.Wand, Stellenart.Bohle, Stellenart.Dach })
                    Pruefe.Gleich(true, stellen.Any(s => s.Art == art));
                foreach (var s in stellen)
                {
                    Pruefe.Gleich(true, Math.Abs(s.Laengs.Length() - 1) < 0.001f && Math.Abs(s.Aussen.Length() - 1) < 0.001f && Math.Abs(Vector3.Dot(s.Laengs, s.Aussen)) < 0.001f);
                    Pruefe.Gleich(true, Math.Abs(s.Ort.X) <= b.Breite / 2 + 0.61f && Math.Abs(s.Ort.Z) <= b.Tiefe / 2 + 0.61f && s.Ort.Y > 0.1f && s.Ort.Y < b.Hoehe && s.Bis > s.Ab);
                    if (s.Art == Stellenart.Wand) // liegt auf einer Wand
                        Pruefe.Gleich(true, BauRohbau.Wandstellen(b.Dreiecke, s.Seite % 2 == 1, s.Seite % 2 == 1 ? s.Ort.Z : s.Ort.X, s.Ort.Y, true).Any(w => Math.Abs(w - (s.Seite % 2 == 1 ? s.Ort.X : s.Ort.Z)) < 0.01f));
                    if (s.Art is Stellenart.Wand or Stellenart.Dach) Pruefe.Gleich(true, s.Ab > s.Ort.Y); // erst wenn dort gebaut ist
                    if (s.Art == Stellenart.Bohle) Pruefe.Gleich(true, b.Lagen.Any(l => l > s.Ort.Y && l - s.Ort.Y < 2.4f));
                }
            }
        });
        yield return ("Arbeitsstellen S2-16: ein Umbau hat nur Stellen auf dem Gerüst, dort staubt es an höchstens zweien", () =>
        {
            foreach (var (b, _) in BauRohbauTests.Stellen.Value)
            {
                var stellen = BauRohbauTests.StellenLesen(b, false);
                Pruefe.Gleich(true, stellen.Length > 3 && stellen.All(s => s.Art == Stellenart.Bohle && s.Offen(b.Hoehe)));
                for (double s = 0; s < 60; s += 0.5)
                    Pruefe.Gleich(true, Leben(b, stellen, BauStaub.Schluessel(3, false), b.Hoehe, s, 3, false).Count is >= 2 and <= 12);
            }
        });
    }
}
