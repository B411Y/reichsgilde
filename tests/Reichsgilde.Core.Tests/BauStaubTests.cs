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

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Baustaub Runde 11: Höhenfeld kennt Traufe, First und Turm", () =>
        {
            var feld = Haus(turm: true);
            Pruefe.Gleich(true, feld.Mittel(0, 2, 0.4f) > 7.4f);
            Pruefe.Gleich(true, Math.Abs(feld.Spitze(1.5f, -2.5f, 0.6f).Hoehe - 16) < 0.01f);
            Pruefe.Gleich(true, BauStaub.RandHoehe(feld, -3.5f, 2) < 8.1f);
            Pruefe.Gleich(0f, new BauStaub.Hoehenfeld(4, 4).Spitze(0, 0, 1).Hoehe);
        });
        yield return ("Baustaub Runde 11: Sockel und Flanken umschließen das Gerüst lückenlos je Lage, Ecken besetzt", () =>
        {
            foreach (int stufe in new[] { 0, 1, 2, 3 })
            {
                var q = BauStaub.Quellen(Haus(), 7, 9, 8, stufe, 4);
                float g = BauStaub.Groesse(stufe);
                var sockel = q.Where(x => x.Art == BauStaub.Art.Sockel).ToArray();
                Pruefe.Gleich(true, sockel.All(s => s.Y is >= 0.2f and <= 0.9f && s.Dauer is >= 18 and <= 30));
                foreach (var (ex, ez) in new[] { (3.5f, 4.5f), (-3.5f, 4.5f), (3.5f, -4.5f), (-3.5f, -4.5f) })
                    Pruefe.Gleich(true, sockel.Any(s => MathF.Abs(s.X - ex) < 0.6f && MathF.Abs(s.Z - ez) < 0.6f));
                // Jeder Punkt der Gerüstlinie hat bis zur Traufe eine Quelle in Reichweite ihres Halbmessers.
                for (float y = 0.4f; y < 5; y += 0.6f)
                    for (float s = -3.5f; s <= 3.5f; s += 0.5f)
                        Pruefe.Gleich(true, q.Any(a => MathF.Sqrt((a.X - s) * (a.X - s) + (a.Y - y) * (a.Y - y) + (a.Z - 4.5f) * (a.Z - 4.5f)) < a.Radius * 1.05f));
                Pruefe.Gleich(true, q.Where(a => a.Art == BauStaub.Art.Flanke).All(a => a.Dauer is >= 12 and <= 22));
                Pruefe.Gleich(true, q.All(a => a.Radius < 2.1f * g));
            }
        });
        yield return ("Baustaub Runde 11: am Turm bleibt der Staub schmal, keine gleich hohe Schicht über der Fläche", () =>
        {
            var q = BauStaub.Quellen(Haus(14, 16, turm: true), 14, 16, 16, 2, 4);
            var hoch = q.Where(a => a.Y > 10).ToArray();
            Pruefe.Gleich(true, hoch.Length >= 6);
            Pruefe.Gleich(true, hoch.All(a => a.X > 0 && a.Z < -1));
            // Höhen streuen: in keinem 20-cm-Band liegt mehr als ein Fünftel der Quellen.
            for (float y = 0; y < 16; y += 0.2f)
                Pruefe.Gleich(true, q.Count(a => a.Y >= y && a.Y < y + 0.2f) <= q.Length / 5);
        });
        yield return ("Baustaub Runde 11: Quellen erwachen mit dem Bau, Flanken bleiben, das Innere gibt nach oben ab", () =>
        {
            var q = BauStaub.Quellen(Haus(), 7, 9, 8, 2, 4);
            foreach (var a in q)
            {
                Pruefe.Gleich(true, BauStaub.Staerke(a, a.Y) > 0.99f || a.Art == BauStaub.Art.Sockel);
                if (a.Art == BauStaub.Art.Sockel) Pruefe.Gleich(1f, BauStaub.Staerke(a, 0));
                else if (a.Y > 1.5f) Pruefe.Gleich(0f, BauStaub.Staerke(a, 0.3f));
                if (a.Art != BauStaub.Art.Innen) Pruefe.Gleich(1f, BauStaub.Staerke(a, 8));
            }
            Pruefe.Gleich(true, q.Any(a => BauStaub.Staerke(a, 8) == 0));
            // Bei jedem Schnitt gibt es Nester im offenen Rohbau.
            for (float s = 0.3f; s < 8; s += 0.2f)
                Pruefe.Gleich(true, q.Count(a => a.Art == BauStaub.Art.Innen && BauStaub.Staerke(a, s) > 0.9f) >= 6);
        });
        yield return ("Baustaub Runde 11: jede Quelle hat immer eine dichte Wolke, die verblasst und nie steigt, wenn der Bau wächst", () =>
        {
            var q = BauStaub.Quellen(Haus(), 7, 9, 8, 2, 9);
            for (int i = 0; i < q.Length; i += 3)
            {
                var vorher = new BauStaub.Flug?[BauStaub.Glieder];
                for (double s = 0; s < 60; s += 0.25)
                {
                    float best = 0;
                    for (int g = 0; g < BauStaub.Glieder; g++)
                    {
                        var f = BauStaub.Bahn(9, i, q[i], g, s);
                        best = Math.Max(best, f.Deckung);
                        // Innerhalb eines Lebens sinkt die Wolke nur; die Bahn kennt den Schnitt nicht.
                        if (vorher[g] is { } v && v.Runde == f.Runde)
                        {
                            Pruefe.Gleich(true, f.Y <= v.Y + 0.0001f && v.Y - f.Y < 0.08f);
                            Pruefe.Gleich(true, Math.Abs(f.Deckung - v.Deckung) < 0.3f);
                        }
                        else if (vorher[g] != null) Pruefe.Gleich(true, f.Deckung < 0.1f);
                        Pruefe.Gleich(true, Math.Abs(f.Y - q[i].Y) < 1.1f);
                        vorher[g] = f;
                    }
                    Pruefe.Gleich(true, best > 0.9f);
                }
            }
        });
        yield return ("Baustaub Runde 12: am fertigen Dach verfliegt der Staub stetig von oben nach unten, bis 90 % ist er weg", () =>
        {
            foreach (float h in new[] { 5f, 9f, 18f })
                for (float y = 0.3f; y <= h + 0.5f; y += 0.4f)
                {
                    Pruefe.Gleich(1f, BauStaub.Verfliegen(y, 0.5f, h, 18));
                    Pruefe.Gleich(1f, BauStaub.Verfliegen(y, 0.86f, h, 18));
                    Pruefe.Gleich(true, BauStaub.Verfliegen(y, 0.8601f, h, 18) > 0.98f);
                    Pruefe.Gleich(0f, BauStaub.Verfliegen(y, 0.90f, h, 18));
                    for (float a = 0.86f; a < 0.9f; a += 0.002f)
                    {
                        Pruefe.Gleich(true, BauStaub.Verfliegen(y, a + 0.002f, h, 18) <= BauStaub.Verfliegen(y, a, h, 18));
                        Pruefe.Gleich(true, BauStaub.Verfliegen(y + 0.4f, a, h, 18) <= BauStaub.Verfliegen(y, a, h, 18));
                    }
                }
        });
        yield return ("Baustaub Runde 15: Dem Gerüst am niedrigen Rand geht der Staub nicht vor dem Hauptdach verloren, auch neben einem Turm", () =>
        {
            foreach (bool turm in new[] { false, true })
            {
                var feld = Haus(turm: turm);
                float hoehe = turm ? 16 : 8;
                float dach = BauStaub.Oertlich(feld, 0, 3.5f);
                Pruefe.Gleich(true, dach is > 7.5f and < 8.5f);
                foreach (float lage in new[] { 2.75f, 5f }) // oberste Gerüstlage bis zur Traufe
                    foreach (float rand in new[] { 0f, 2f, 5f, BauStaub.Oertlich(feld, -3.8f, 4.8f) })
                        for (float a = 0.86f; a <= 0.9f; a += 0.0002f)
                            if (BauStaub.Grenze(a, rand, hoehe) < lage) Pruefe.Gleich(true, BauStaub.Grenze(a, dach, hoehe) < lage + 0.001f);
            }
        });
        yield return ("Baustaub Runde 15: Turmspitze, Turmfenster und der Staub davor gehören zur selben Haushöhe", () =>
        {
            var feld = Haus(turm: true);
            foreach (var (x, z) in new[] { (1.5f, -2.5f), (3.85f, -2.5f), (1.5f, -4.85f), (4.1f, -4.9f) })
                Pruefe.Gleich(true, Math.Abs(BauStaub.Oertlich(feld, x, z) - 16) < 0.01f);
        });
        yield return ("Baustaub Runde 12: die unterste Lage im Inneren staubt ab dem ersten Tag voll", () =>
        {
            var q = BauStaub.Quellen(Haus(), 7, 9, 8, 2, 4).Where(a => a.Art == BauStaub.Art.Innen && a.Y < 1.1f).ToArray();
            Pruefe.Gleich(true, q.Length >= 9 && q.All(a => BauStaub.Staerke(a, 0.3f) == 1));
            // Grundnester (am Ende der Liste) sind mit 25 % Baufortschritt weg.
            float schnitt = 0.3f + 0.25f / 0.86f * (8 - 0.3f);
            Pruefe.Gleich(true, q.TakeLast(6).All(a => BauStaub.Staerke(a, schnitt) < 0.001f));
        });
        yield return ("Baustaub Runde 11: Stöße dauern 5 bis 11 s und entstehen dicht am Schnitt", () =>
        {
            for (int p = 0; p < 20; p++)
            {
                Pruefe.Gleich(true, BauStaub.StossDauer(3, p) is >= 5 and <= 11);
                for (double s = 0; s < 40; s += 0.7)
                {
                    var f = BauStaub.Stoss(3, p, s, 2);
                    Pruefe.Gleich(true, f.Y is > -1.2f and < 1.4f && Math.Abs(f.X) <= 1 && Math.Abs(f.Z) <= 1);
                    var g = BauStaub.Stoss(3, p, s, 2, 4);
                    Pruefe.Gleich(f.Y, g.Y);
                    Pruefe.Gleich(true, f.X != g.X);
                }
            }
        });
        yield return ("Baustaub Runde 11: gleiche Eingaben, gleiche Hülle; Nummern unterscheiden sich; niedrige Stufen haben weniger, größere Wolken", () =>
        {
            var feld = Haus();
            Pruefe.Gleich(true, BauStaub.Quellen(feld, 7, 9, 8, 2, 5).SequenceEqual(BauStaub.Quellen(feld, 7, 9, 8, 2, 5)));
            Pruefe.Gleich(false, BauStaub.Quellen(feld, 7, 9, 8, 2, 5).SequenceEqual(BauStaub.Quellen(feld, 7, 9, 8, 2, 6)));
            int[] n = { 0, 1, 2 };
            var zahl = n.Select(s => BauStaub.Quellen(feld, 7, 9, 8, s, 5).Length).ToArray();
            Pruefe.Gleich(true, zahl[0] < zahl[1] && zahl[1] < zahl[2]);
            var wolke = BauStaub.Quellen(feld, 7, 9, 8, 2, 5)[3];
            Pruefe.Gleich(BauStaub.Bahn(5, 3, wolke, 1, 77.5), BauStaub.Bahn(5, 3, wolke, 1, 77.5));
            // Größere Bauten bekommen mehr Quellen.
            Pruefe.Gleich(true, BauStaub.Quellen(Haus(17, 15), 17, 15, 8, 2, 5).Length > 2 * zahl[2]);
        });
    }
}
