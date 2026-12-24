using System.Numerics;
using Reichsgilde;
using Huelle = Reichsgilde.Marktflaeche.Rechteck;

/// <summary>
/// Figuren weichen Wagen aus (<see cref="Karrenausweichen"/>, Plan vom 24.12.2026, Schritt 1): gleiche Richtung und Gegenverkehr auf Straßen von 3 bis 5 m Breite, alle Karrenarten,
/// Tempo 1 und 4, bei 15, 30 und 60 Bildern je Sekunde. Gegenprobe: die frühere Regel (1 m nach rechts ab 4,5 m).
/// </summary>
static class KarrenausweichenTests
{
    const float Radius = 0.26f; // der größte Mensch

    readonly record struct Fall(string Typ, bool Gegen, float Halb, float Spur, float Geht, float Faehrt, int Bilder, bool Frueher = false, float Kurve = 0f);
    readonly record struct Verlauf(int Beruehrt, float Abstand, float Schritt, int Wechsel, float Ende);

    // Der Weg der Figur: gerade entlang +x oder (Kurve) ein Kreisbogen; Rechts = (−Fz, Fx)
    static (Vector2 Ort, Vector2 Vor) Weg(float m, float halbmesser)
    {
        if (halbmesser == 0f) return (new(m, 0), new(1, 0));
        var w = m / halbmesser;
        return (new(MathF.Sin(w) * halbmesser, (1 - MathF.Cos(w)) * halbmesser), new(MathF.Cos(w), MathF.Sin(w)));
    }

    static Huelle Bild(float m, float quer, float dreht, float hinten, float vorn, float halb, float kurve)
    {
        var (o, v) = Weg(m, kurve);
        var r = new Vector2(-v.Y, v.X);
        var mitte = o + r * quer + v * dreht * (vorn + hinten) / 2;
        return new(mitte.X, mitte.Y, v.X * dreht, v.Y * dreht, (vorn - hinten) / 2, halb);
    }

    static Verlauf Lauf(Fall f, int wagenZahl = 1)
    {
        var dt = 1f / f.Bilder;
        var (q, winkel, seite, weg) = (f.Spur, 0f, 0, 60f);
        var (hinten, vorn, halb) = f.Typ switch { "Handkarren" => (-0.88f, 2.94f, 0.8f), "Großer Pferdekarren" => (-1.69f, 7.27f, 1.2f), _ => (-1.75f, 4.75f, 1.1f) };
        // Wagen fahren 0,9 m rechts der Wegmitte in ihrer Richtung; sie starten außer Sicht
        var dreht = f.Gegen ? -1f : 1f;
        var quer = 0.9f * dreht;
        var start = f.Faehrt == 0f ? weg + 15f : f.Gegen ? weg + 45f : f.Faehrt > f.Geht ? weg - 25f : weg + 20f;
        var wo = Enumerable.Range(0, wagenZahl).Select(i => start + i * 14f).ToArray();
        var streifen = wo.Select(_ => new Karrenausweichen.Streifen { Tempo = f.Faehrt }).ToList();
        var proben = new Karrenausweichen.Probe[Karrenausweichen.Sicht + 2];
        var (beruehrt, abstand, schritt, wechsel, richtung, zuletzt) = (0, 99f, 0f, 0, 0, q);
        for (var i = 0; i * dt < (f.Geht > 2.5f ? 40f : 150f); i++)
        {
            for (var w = 0; w < wo.Length; w++)
            {
                var s = streifen[w];
                s.Leeren();
                s.Teile.Add(Bild(wo[w], quer, dreht, hinten, 1f, halb, f.Kurve));
                s.Teile.Add(Bild(wo[w], quer, dreht, 1f, vorn, halb, f.Kurve));
                if (f.Faehrt > 0) for (var m = 0; m < 14; m++) s.Teile.Add(Bild(wo[w] + dreht * (vorn + f.Faehrt * dt + m + 0.5f), quer, dreht, -0.6f, 0.6f, halb, f.Kurve));
            }
            var rand = f.Halb - Passantenspur.Wandabstand;
            for (var k = -1; k <= Karrenausweichen.Sicht; k++)
            {
                var (o, v) = Weg(weg + k, f.Kurve);
                proben[k + 1] = new(o.X, o.Y, -v.Y, v.X);
            }
            var spur = f.Spur + 0.12f * MathF.Sin(weg * 1.7f); // die Spur schwankt sanft
            var vorher = q;
            Karrenausweichen.Ergebnis e;
            if (f.Frueher)
            {
                var naht = wo.Any(x => MathF.Abs(x - weg) < 4.5f);
                e = default;
                q = Math.Min(rand, spur + Passantenspur.SeitSchritt(q - spur, naht ? 1f : 0f, f.Geht, winkel, dt, naht ? Passantenspur.KarrenSeitMindestens : Passantenspur.SeitKriechen));
            }
            else
            {
                e = Karrenausweichen.Rechnen(proben, streifen, Radius, spur, q, -rand, rand, seite, f.Geht);
                seite = e.Seite;
                q = Math.Clamp(spur + Karrenausweichen.Schritt(q - spur, e.Ziel - spur, e, f.Geht, winkel, dt), -rand, rand);
                Pruefe.Wahr(!e.Not || MathF.Abs(q - vorher) <= (Karrenausweichen.NotAnteil * f.Geht + 0.25f * f.Geht) * dt + 1e-4f, "Notschritt zu weit");
                if (!e.Not) schritt = Math.Max(schritt, (MathF.Abs(q - vorher) - 0.21f * f.Geht * dt) / (f.Geht * dt)); // 0,21: so schnell schwankt die Spur
            }
            var seitwaerts = q - vorher;
            winkel = Passantenspur.Drehen(winkel, Passantenspur.Ausweichwinkel(f.Geht, seitwaerts / dt), dt * Math.Max(1f, f.Geht / 1.3f));
            // Hin und Her von über einem halben Meter: hinaus und zurück sind zwei
            if (richtung == 0 ? MathF.Abs(q - zuletzt) > 0.5f : (zuletzt - q) * richtung > 0.5f) (richtung, zuletzt, wechsel) = (q > zuletzt ? 1 : -1, q, wechsel + 1);
            else if (richtung != 0 && (q - zuletzt) * richtung > 0) zuletzt = q;
            var (ort, vor) = Weg(weg, f.Kurve);
            var hier = ort + new Vector2(-vor.Y, vor.X) * q;
            foreach (var s in streifen)
                for (var t = 0; t < 2; t++) abstand = Math.Min(abstand, s.Teile[t].Abstand(hier.X, hier.Y) - Radius);
            if (streifen.Any(s => Math.Min(s.Teile[0].Abstand(hier.X, hier.Y), s.Teile[1].Abstand(hier.X, hier.Y)) <= Radius)) beruehrt++;
            weg += f.Geht * dt;
            for (var w = 0; w < wo.Length; w++) wo[w] += dreht * f.Faehrt * dt;
        }
        return new(beruehrt, abstand, schritt, wechsel, q - f.Spur);
    }

    static IEnumerable<Fall> Faelle(bool gegen)
    {
        foreach (var typ in Karrenblende.Typen)
            foreach (var halb in new[] { 1.5f, 2f, 2.5f })
                foreach (var spur in new[] { 0.35f, 0.6f, 0.9f, 1.2f, 1.4f })
                    foreach (var (geht, faehrt) in new[] { (0.7f, 1f), (1.3f, 1f), (1.3f, 2f), (1f, 0f) })
                        foreach (var tempo in new[] { 1f, 4f })
                            foreach (var bilder in new[] { 15, 30, 60 })
                                if (spur <= halb - 0.6f) yield return new(typ, gegen, halb, spur, geht * tempo, faehrt * tempo, bilder);
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        foreach (var gegen in new[] { false, true })
            yield return ($"Karrenausweichen: {(gegen ? "Im Gegenverkehr" : "In gleicher Richtung")} berührt keine Figur einen Wagen, mit ruhigem Schritt und ohne Pendeln", () =>
            {
                var (faelle, frueher, enger) = (0, 0, 99f);
                foreach (var f in Faelle(gegen))
                {
                    var v = Lauf(f);
                    faelle++;
                    enger = Math.Min(enger, v.Abstand);
                    Pruefe.Wahr(v.Beruehrt == 0, $"{f}: {v.Beruehrt} Bilder Berührung");
                    Pruefe.Wahr(v.Schritt <= 0.28f, $"{f}: seitlich {v.Schritt:0.00} m je Meter Weg");
                    Pruefe.Wahr(v.Wechsel <= 2, $"{f}: {v.Wechsel} Richtungswechsel");
                    Pruefe.Wahr(MathF.Abs(v.Ende) < 0.3f, $"{f}: am Ende {v.Ende:0.00} m neben der Spur");
                    if (Lauf(f with { Frueher = true }).Beruehrt > 0) frueher++;
                }
                Console.WriteLine($"KARRENAUSWEICHEN {(gegen ? "entgegen" : "gleich")}: {faelle} Fälle, kleinster Abstand {enger:0.00} m, frühere Regel berührt in {frueher}");
                Pruefe.Wahr(frueher > faelle / (gegen ? 20 : 2), $"Gegenprobe: die frühere Regel berührt in {frueher} Fällen");
            });

        yield return ("Karrenausweichen: Auch in der Kurve und vor einer Schlange aus drei Wagen berührt sie keinen", () =>
        {
            foreach (var typ in Karrenblende.Typen)
                foreach (var gegen in new[] { false, true })
                    foreach (var tempo in new[] { 1f, 4f })
                    {
                        foreach (var kurve in new[] { 25f, -25f })
                            if (Lauf(new(typ, gegen, 2f, 0.6f, 1.3f * tempo, 2f * tempo, 30, Kurve: kurve)) is { Beruehrt: > 0 } v) Pruefe.Wahr(false, $"{typ}, gegen {gegen}, Tempo {tempo}, Kurve {kurve}: {v}");
                        var s = Lauf(new(typ, gegen, 2f, 0.6f, 1.3f * tempo, 0f, 30), wagenZahl: 3);
                        Pruefe.Wahr(s.Beruehrt == 0 && s.Wechsel <= 2, $"{typ}, gegen {gegen}, Schlange: {s.Beruehrt} Berührungen, {s.Wechsel} Wechsel");
                    }
        });

        yield return ("Karrenausweichen: Wer quer zum Wagen geht oder weit weg ist, bleibt auf seiner Spur; vor zwei Wagen gilt nur eine Lücke ab 0,3 m", () =>
        {
            var proben = Enumerable.Range(-1, Karrenausweichen.Sicht + 2).Select(k => new Karrenausweichen.Probe(k, 0, 0, 1)).ToArray();
            Karrenausweichen.Streifen Wagen(params Huelle[] teile) { var s = new Karrenausweichen.Streifen(); s.Teile.AddRange(teile); return s; }
            Karrenausweichen.Ergebnis Rechne(float spur, params Karrenausweichen.Streifen[] w) => Karrenausweichen.Rechnen(proben, w, Radius, spur, spur, -3f, 3f, 0, 1.3f);
            Pruefe.Wahr(!Rechne(0.5f, Wagen(new Huelle(5, 0, 0, 1, 2, 1))).Aktiv, "quer");
            Pruefe.Wahr(!Rechne(0.5f, Wagen(new Huelle(25, 0, 1, 0, 2, 1))).Aktiv, "weit weg");
            var allein = Rechne(0.5f, Wagen(new Huelle(5, 1, 1, 0, 2, 1)));
            Pruefe.Ungefaehr(-0.66f, allein.Ziel, 0.01);
            // Neuer Weg neben dem Wagen (Kehre): Ohne gemerkte Seite bleibt sie auf der, auf der sie steht; mit der alten Seite ginge sie durch ihn hindurch
            var neben = Wagen(new Huelle(0, 1, 1, 0, 2, 1));
            Pruefe.Ungefaehr(2.66f, Karrenausweichen.Rechnen(proben, new[] { neben }, Radius, 0.5f, 2.5f, -3f, 3f, 0, 1.3f).Ziel, 0.01);
            Pruefe.Ungefaehr(-0.66f, Karrenausweichen.Rechnen(proben, new[] { neben }, Radius, 0.5f, 2.5f, -3f, 3f, -1, 1.3f).Ziel, 0.01);
            // Ein zweiter Wagen links: Die Lücke dazwischen ist enger als 0,3 m, also rechts vorbei
            var zwei = Rechne(0.5f, Wagen(new Huelle(5, 1, 1, 0, 2, 1)), Wagen(new Huelle(6, -2.4f, 1, 0, 2, 1)));
            Pruefe.Ungefaehr(2.66f, zwei.Ziel, 0.01);
        });
    }
}
