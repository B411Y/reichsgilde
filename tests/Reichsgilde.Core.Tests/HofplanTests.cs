using System.Numerics;
using System.Text.Json;
using Reichsgilde;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Wirtschaft;

// Höfe hinter den Werkstätten (game/daten/hoefe.json, Hofplan.cs): Jeder Eintrag passt zu Beruf, Stufe und Haus. Seine Stücke stehen in den Modellen,
// im Zaun, nicht im Haus, nicht ineinander, nicht in der Luft und nicht versunken, der Weg zur Hintertür bleibt frei; das Tor steht zwischen den
// Zaunpfosten und umschließt die Riegel, die Stufenregel rechnet richtig; Dreiecke und Stoffe bleiben in den Grenzen des Bauplans, kein Stoff trägt ein Bild.
// Die Gegenproben zeigen, dass jede Prüfung anschlägt. Gemessen wird an den GLB-Dateien selbst (Meter des Hausmodells, Straße = +z, der Hof hinten).
static class HofplanTests
{
    const float Raster = 0.05f;
    /// <summary>Der Weg von der Hintertür zum Zaun (Bauplan, um das Tor bei x −5,095): dort steht in keiner Stufe etwas.</summary>
    const float WegLinks = -5.70f, WegRechts = -4.45f;
    const int DreieckeNah = 5500, DreieckeFern = 1200, StoffeNah = 4, StoffeFern = 3;
    static readonly HashSet<string> Erlaubt = new() { "Farben", "Pflaster", "Glut", "Laub hell" };

    static string Spielordner() => Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft()))!;
    static string Datei() => Path.Combine(Spielordner(), "daten", "hoefe.json");
    static Hofplan Plan() => Hofplan.Lesen(File.ReadAllText(Datei()));

    static readonly Dictionary<string, Hausmodell> Geladen = new();
    static Hausmodell Modell(string datei)
    {
        if (!Geladen.TryGetValue(datei, out var m)) Geladen[datei] = m = new Hausmodell(datei, mitNetz: true);
        return m;
    }

    static string Glb(string datei) => Path.Combine(Spielordner(), "assets", "modelle", datei + ".glb");

    /// <summary>Die Stoffe einer GLB, die auf ein Bild zeigen (baseColorTexture und Ähnliches).</summary>
    static HashSet<string> MitBild(string datei)
    {
        var daten = File.ReadAllBytes(Glb(datei));
        using var dok = JsonDocument.Parse(new ReadOnlyMemory<byte>(daten, 20, BitConverter.ToInt32(daten, 12)));
        return dok.RootElement.GetProperty("materials").EnumerateArray().Where(m => m.GetRawText().Contains("Texture\""))
            .Select(m => m.GetProperty("name").GetString()!).ToHashSet();
    }

    /// <summary>Die Rasterzellen, die von oben gesehen unter den Dreiecken liegen (Innen und Kanten, damit auch senkrechte Flächen zählen).</summary>
    static HashSet<(int X, int Z)> Zellen(IEnumerable<(Vector3 A, Vector3 B, Vector3 C)> dreiecke)
    {
        var aus = new HashSet<(int, int)>();
        static (int, int) Zelle(float x, float z) => ((int)MathF.Floor(x / Raster), (int)MathF.Floor(z / Raster));
        foreach (var (a, b, c) in dreiecke)
        {
            foreach (var (p, q) in new[] { (a, b), (b, c), (c, a) })
            {
                var n = (int)(MathF.Max(MathF.Abs(q.X - p.X), MathF.Abs(q.Z - p.Z)) / (Raster / 2)) + 1;
                for (var i = 0; i <= n; i++) aus.Add(Zelle(p.X + (q.X - p.X) * i / n, p.Z + (q.Z - p.Z) * i / n));
            }
            var d = (b.Z - c.Z) * (a.X - c.X) + (c.X - b.X) * (a.Z - c.Z);
            if (MathF.Abs(d) < 1e-7f) continue;
            var (i0, k0) = Zelle(MathF.Min(a.X, MathF.Min(b.X, c.X)), MathF.Min(a.Z, MathF.Min(b.Z, c.Z)));
            var (i1, k1) = Zelle(MathF.Max(a.X, MathF.Max(b.X, c.X)), MathF.Max(a.Z, MathF.Max(b.Z, c.Z)));
            for (var i = i0; i <= i1; i++)
                for (var k = k0; k <= k1; k++)
                {
                    float x = (i + 0.5f) * Raster, z = (k + 0.5f) * Raster;
                    var u = ((b.Z - c.Z) * (x - c.X) + (c.X - b.X) * (z - c.Z)) / d;
                    var v = ((c.Z - a.Z) * (x - c.X) + (a.X - c.X) * (z - c.Z)) / d;
                    if (u >= 0 && v >= 0 && u + v <= 1) aus.Add((i, k));
                }
        }
        return aus;
    }

    /// <summary>
    /// Zaun und Hauswand aus dem Hausmodell: der Zaun sind die Eichen- und Honighölzer unter 1,35 m hinter dem Haus (innere Kanten links, rechts,
    /// hinten), die Hauswand je Rasterspalte die hinterste Stelle des übrigen Hauses zwischen 0,1 und 2 m.
    /// </summary>
    static (float Links, float Rechts, float Hinten, Dictionary<int, float> Wand) Haus(string datei)
    {
        var m = Modell(datei);
        var zaun = new List<Vector3>();
        var rest = new List<(Vector3, Vector3, Vector3)>();
        foreach (var (name, dreiecke) in m.Netz)
            for (var i = 0; i < dreiecke.Count; i++)
            {
                var (a, b, c) = dreiecke[i];
                float oben = MathF.Max(a.Y, MathF.Max(b.Y, c.Y)), unten = MathF.Min(a.Y, MathF.Min(b.Y, c.Y));
                if (m.Stoffe[name][i] is "Schmied_Eiche" or "Schmied_Honig" && oben < 1.35f && MathF.Max(a.Z, MathF.Max(b.Z, c.Z)) < -2.6f)
                    zaun.AddRange(new[] { a, b, c });
                else if (oben > 0.1f && unten < 2.0f) rest.Add((a, b, c));
            }
        Pruefe.Wahr(zaun.Count > 0, datei + ": kein Zaun gefunden");
        float xMin = zaun.Min(p => p.X), xMax = zaun.Max(p => p.X), zMin = zaun.Min(p => p.Z);
        var wand = Zellen(rest).GroupBy(z => z.X).ToDictionary(g => g.Key, g => (g.Min(z => z.Z) + 0.5f) * Raster);
        return (zaun.Where(p => p.X < xMin + 0.3f).Max(p => p.X), zaun.Where(p => p.X > xMax - 0.3f).Min(p => p.X), zaun.Where(p => p.Z < zMin + 0.3f).Max(p => p.Z), wand);
    }

    /// <summary>Die Dreiecke eines Stücks (nah oder fern) an seinem Platz im Haus, mit Stoff je Dreieck.</summary>
    static List<((Vector3 A, Vector3 B, Vector3 C) T, string Stoff)> Gestellt(Hausmodell m, string knoten, Hofplan.Teil teil)
    {
        var lage = Matrix4x4.CreateRotationY(teil.Dreh * MathF.PI / 180f) * Matrix4x4.CreateTranslation(teil.X, 0, teil.Z);
        return m.Netz[knoten].Select((d, i) => ((Vector3.Transform(d.A, lage), Vector3.Transform(d.B, lage), Vector3.Transform(d.C, lage)), m.Stoffe[knoten][i])).ToList();
    }

    /// <summary>Wie weit von <paramref name="o"/> in Richtung <paramref name="d"/> bis zum Dreieck (Möller–Trumbore), null ohne Treffer.</summary>
    static float? Strahl(Vector3 o, Vector3 d, (Vector3 A, Vector3 B, Vector3 C) t)
    {
        var (e1, e2) = (t.B - t.A, t.C - t.A);
        var p = Vector3.Cross(d, e2);
        var det = Vector3.Dot(e1, p);
        if (MathF.Abs(det) < 1e-9f) return null;
        var s = o - t.A;
        var u = Vector3.Dot(s, p) / det;
        if (u < -1e-4f || u > 1 + 1e-4f) return null;
        var q = Vector3.Cross(s, e1);
        var v = Vector3.Dot(d, q) / det;
        if (v < -1e-4f || u + v > 1 + 1e-4f) return null;
        var w = Vector3.Dot(e2, q) / det;
        return w >= 0 ? w : null;
    }

    /// <summary>
    /// Das Tor an seinem Platz: Knoten nah und fern vorhanden, Stoffe wie bei den Stücken, zwischen den Zaunpfosten, die drei Riegel ganz im Torflügel
    /// (vorn und hinten mindestens 1,5 cm darüber hinaus), die Fernfassung wie das Tor nah, die Sockelkante knapp hinter dem Tor, die Stufe so tief
    /// wie ein Auftritt, breit wie der Streifen und oben bündig. <paramref name="fernAendern"/>: nur für Gegenproben, verschiebt Punkte der Fernfassung.
    /// </summary>
    static List<string> TorMaengel(Hofplan.Hof hof, Hofplan.Torlage tor, Func<string, HashSet<string>> mitBild, Func<Vector3, Vector3>? fernAendern = null)
    {
        if (hof.Datei is null || !File.Exists(Glb(hof.Datei))) return new() { "Tor: keine Datei" };
        var m = Modell(hof.Datei);
        var knoten = new[] { tor.Stueck, tor.Stueck + "_Fern", tor.Stufe ?? "keine Stufe", tor.Stufe + "_Fern" };
        var fehlt = knoten.Where(k => !m.Netz.ContainsKey(k)).ToList();
        if (fehlt.Count > 0) return new() { $"Tor: {hof.Datei}.glb hat keinen Knoten {string.Join(", ", fehlt)}" };
        var aus = knoten.SelectMany(k => m.Stoffe[k]).Distinct().Where(st => !Erlaubt.Contains(st) || mitBild(hof.Datei).Contains(st)).Select(st => $"Tor: Stoff „{st}“").ToList();

        var tuer = Gestellt(m, tor.Stueck, new Hofplan.Teil(tor.Stueck, tor.X, tor.Z, 0f, null)).Select(d => d.T).ToList();
        var punkte = tuer.SelectMany(d => new[] { d.A, d.B, d.C }).ToList();
        float links = punkte.Min(p => p.X), rechts = punkte.Max(p => p.X);
        var haus = Modell(hof.Haus);
        var riegel = new List<(Vector3 A, Vector3 B, Vector3 C)>();
        foreach (var (name, dreiecke) in haus.Netz)
            for (var i = 0; i < dreiecke.Count; i++)
            {
                var (a, b, c) = dreiecke[i];
                if (haus.Stoffe[name][i] is not ("Schmied_Eiche" or "Schmied_Honig") || MathF.Max(a.Y, MathF.Max(b.Y, c.Y)) >= 1.35f) continue;
                float x0 = MathF.Min(a.X, MathF.Min(b.X, c.X)), x1 = MathF.Max(a.X, MathF.Max(b.X, c.X));
                if (MathF.Max(a.Z, MathF.Max(b.Z, c.Z)) > -6f || x1 < links - 0.3f || x0 > rechts + 0.3f) continue; // nur der hintere Zaun am Tor
                if (x1 - x0 >= 0.3f) riegel.Add((a, b, c));
                else if (x1 > links && x0 < rechts) aus.Add($"Torpfosten im Zaunpfosten bei x {x0:0.00}..{x1:0.00}");
            }
        var hoehen = new List<(float Unten, float Oben)>();
        foreach (var t in riegel.Where(t => MathF.Abs(Vector3.Normalize(Vector3.Cross(t.B - t.A, t.C - t.A)).Z) > 0.9f)
                     .Select(t => (Unten: MathF.Min(t.A.Y, MathF.Min(t.B.Y, t.C.Y)), Oben: MathF.Max(t.A.Y, MathF.Max(t.B.Y, t.C.Y)))).OrderBy(t => t.Unten))
            if (hoehen.Count > 0 && t.Unten <= hoehen[^1].Oben + 0.001f) hoehen[^1] = (hoehen[^1].Unten, MathF.Max(hoehen[^1].Oben, t.Oben));
            else hoehen.Add(t);
        if (hoehen.Count != 3) aus.Add($"Tor: {hoehen.Count} statt 3 Riegel hinter dem Tor");
        else
        {
            var alle = riegel.SelectMany(d => new[] { d.A, d.B, d.C }).ToList();
            var luft = float.MaxValue;
            foreach (var (unten, oben) in hoehen)
                foreach (var y in new[] { unten + 0.01f, (unten + oben) / 2, oben - 0.01f })
                    for (var x = tor.X - 0.57f; x < tor.X + 0.571f; x += 0.05f)
                        foreach (var (z, richtung) in new[] { (alle.Max(p => p.Z), 1f), (alle.Min(p => p.Z), -1f) })
                            luft = MathF.Min(luft, tuer.Max(t => Strahl(new Vector3(x, y, z), new Vector3(0, 0, richtung), t)) ?? -1f);
            if (luft < 0.015f) aus.Add($"Riegel schaut aus dem Tor oder liegt zu nah darin ({luft * 100:0.0} cm Luft)");
        }

        var weit = Gestellt(m, tor.Stueck + "_Fern", new Hofplan.Teil(tor.Stueck, tor.X, tor.Z, 0f, null)).Select(d => d.T);
        if (fernAendern is not null) weit = weit.Select(d => (fernAendern(d.A), fernAendern(d.B), fernAendern(d.C)));
        aus.AddRange(FernMaengel(tor, tuer, weit.ToList()));

        // Die Sockelkante liegt 20 cm hinter der Tormitte (am Spielbild und am Sockel gemessen); 3 cm Spiel.
        if (MathF.Abs(tor.Kante - (tor.Z - 0.20f)) > 0.03f) aus.Add($"Sockelkante {tor.Kante:0.00} nicht knapp hinter dem Tor");
        var stufe = Gestellt(m, tor.Stufe!, new Hofplan.Teil(tor.Stufe!, 0, 0, 0f, null)).SelectMany(d => new[] { d.T.A, d.T.B, d.T.C }).ToList();
        if (MathF.Abs(stufe.Max(p => p.Y)) > 0.001f || MathF.Abs(stufe.Max(p => p.Z) - stufe.Min(p => p.Z) - Hofplan.Auftritt) > 0.001f
            || stufe.Max(p => p.X) - stufe.Min(p => p.X) < Hofplan.Torbreite - 0.001f)
            aus.Add("Torstufe nicht oben bündig, nicht einen Auftritt tief oder schmaler als der Streifen");
        return aus;
    }

    /// <summary>
    /// Die Fernfassung des Tores gegen die Nahfassung (beim Zoomen darf nichts springen): gleiche Unter- und Oberkante an Pfosten und Blatt, in
    /// derselben Flucht. Pfosten = Punkte neben dem Torfeld, Blatt = Dreiecke mit der Mitte darin; über 1,4 m reichen nur die Pfosten.
    /// </summary>
    static List<string> FernMaengel(Hofplan.Torlage tor, List<(Vector3 A, Vector3 B, Vector3 C)> nah, List<(Vector3 A, Vector3 B, Vector3 C)> fern)
    {
        List<Vector3> Pfosten(List<(Vector3 A, Vector3 B, Vector3 C)> d) => d.SelectMany(t => new[] { t.A, t.B, t.C }).Where(p => MathF.Abs(p.X - tor.X) > 0.59f).ToList();
        List<Vector3> Blatt(List<(Vector3 A, Vector3 B, Vector3 C)> d) => d.Where(t => MathF.Abs((t.A.X + t.B.X + t.C.X) / 3 - tor.X) < 0.4f)
            .SelectMany(t => new[] { t.A, t.B, t.C }).ToList();
        var aus = new List<string>();
        foreach (var (wo, n, f) in new[] { ("Pfosten", Pfosten(nah), Pfosten(fern)), ("Blatt", Blatt(nah), Blatt(fern)) })
        {
            if (n.Count == 0 || f.Count == 0) { aus.Add($"Tor fern: {wo} nicht gefunden"); continue; }
            var (un, uf, on, of) = (n.Min(p => p.Y), f.Min(p => p.Y), n.Max(p => p.Y), f.Max(p => p.Y));
            if (MathF.Abs(un - uf) > 0.02f) aus.Add($"Tor fern: Unterkante {wo} {uf:0.00} statt {un:0.00}");
            if (MathF.Abs(on - of) > 0.02f) aus.Add($"Tor fern: Oberkante {wo} {of:0.00} statt {on:0.00}");
        }
        // Flucht: die Mitte quer zum Zaun an den Pfostenköpfen (nur sie reichen über 1,4 m) und am Blatt
        static float? Mitte(IEnumerable<Vector3> punkte) => punkte.Any() ? (punkte.Min(p => p.Z) + punkte.Max(p => p.Z)) / 2 : null;
        foreach (var (wo, n, f) in new[] { ("Pfosten", Mitte(Pfosten(nah).Where(p => p.Y > 1.4f)), Mitte(Pfosten(fern).Where(p => p.Y > 1.4f))),
                                           ("Blatt", Mitte(Blatt(nah)), Mitte(Blatt(fern))) })
            if (n is { } a && f is { } b && MathF.Abs(a - b) > 0.015f) aus.Add($"Tor fern: Flucht {wo} {(b - a) * 100:0.0} cm daneben");
        return aus;
    }

    /// <summary>Alle Mängel eines Hofes gegen die Modelle; leer heißt in Ordnung. <paramref name="hub"/>: nur für Gegenproben, hebt alle Nah- bzw. Fernstücke.</summary>
    static List<string> Maengel(Hofplan.Hof hof, Func<string, HashSet<string>>? mitBild = null, int grenzeNah = DreieckeNah, int grenzeFern = DreieckeFern,
        (float Nah, float Fern) hub = default)
    {
        mitBild ??= MitBild;
        var aus = new List<string>();
        var (links, rechts, hinten, wand) = Haus(hof.Haus);
        var nah = new List<(string Stueck, List<((Vector3 A, Vector3 B, Vector3 C) T, string Stoff)> Teile)>();
        var fern = new List<((Vector3 A, Vector3 B, Vector3 C) T, string Stoff)>();
        foreach (var teil in hof.Teile)
        {
            var datei = hof.DateiVon(teil);
            if (datei is null || !File.Exists(Glb(datei))) { aus.Add($"{teil.Stueck}: keine Datei"); continue; }
            var m = Modell(datei);
            if (!m.Netz.ContainsKey(teil.Stueck)) { aus.Add($"{teil.Stueck}: {datei}.glb hat keinen Knoten"); continue; }
            var eigen = Gehoben(Gestellt(m, teil.Stueck, teil), hub.Nah);
            nah.Add((teil.Stueck, eigen));
            var weit = m.Netz.ContainsKey(teil.Stueck + "_Fern") ? Gehoben(Gestellt(m, teil.Stueck + "_Fern", teil), hub.Fern) : null;
            if (weit is null && eigen.Count > 300) aus.Add($"{teil.Stueck}: {eigen.Count} Dreiecke, aber keine Fernfassung");
            if (weit is not null) fern.AddRange(weit);
            if (weit is not null && weit.Min(d => MathF.Min(d.T.A.Y, MathF.Min(d.T.B.Y, d.T.C.Y))) is var tief && tief > 0.06f) aus.Add($"{teil.Stueck}_Fern: schwebt ({tief:0.00} m)");
            foreach (var stoff in eigen.Concat(weit ?? new()).Select(d => d.Stoff).Distinct())
            {
                if (!Erlaubt.Contains(stoff)) aus.Add($"{teil.Stueck}: Stoff „{stoff}“ ist keiner der fünf");
                if (mitBild(datei).Contains(stoff)) aus.Add($"{teil.Stueck}: Stoff „{stoff}“ trägt ein Bild (dann kein Schnee und keine Nässe)");
            }
            if (eigen.Any(d => d.Stoff == "Glut") && !(weit?.Any(d => d.Stoff == "Glut") ?? false)) aus.Add($"{teil.Stueck}: Glut nur nah, nicht fern");
        }

        var (dn, df) = (nah.Sum(n => n.Teile.Count), fern.Count);
        if (hof.Tor is { } mitTor && hof.Datei is { } td && File.Exists(Glb(td)) && Modell(td) is var tm && mitTor.Stufe is { } ts
            && tm.Netz.ContainsKey(mitTor.Stueck) && tm.Netz.ContainsKey(ts))
        {
            // Die Grenzen gelten samt Tor, im ungünstigsten Fall mit sechs Stufen
            dn += tm.Netz[mitTor.Stueck].Count + Hofplan.Stufenmax * tm.Netz[ts].Count;
            df += (tm.Netz.GetValueOrDefault(mitTor.Stueck + "_Fern")?.Count ?? 0) + Hofplan.Stufenmax * (tm.Netz.GetValueOrDefault(ts + "_Fern")?.Count ?? 0);
        }
        if (dn > grenzeNah) aus.Add($"nah {dn} Dreiecke, Grenze {grenzeNah}");
        if (df > grenzeFern) aus.Add($"fern {df} Dreiecke, Grenze {grenzeFern}");
        var (sn, sf) = (nah.SelectMany(n => n.Teile).Select(d => d.Stoff).Distinct().Count(), fern.Select(d => d.Stoff).Distinct().Count());
        if (sn > StoffeNah || sf > StoffeFern) aus.Add($"Stoffe nah {sn} (Grenze {StoffeNah}), fern {sf} (Grenze {StoffeFern})");

        var grund = new List<(string Stueck, HashSet<(int X, int Z)> Zellen)>();
        foreach (var (name, teile) in nah)
        {
            var punkte = teile.SelectMany(d => new[] { d.T.A, d.T.B, d.T.C }).ToList();
            if (punkte.Min(p => p.Y) > 0.06f) aus.Add($"{name}: schwebt ({punkte.Min(p => p.Y):0.00} m)");
            if (punkte.Min(p => p.Y) < -0.1f) aus.Add($"{name}: steckt im Boden ({punkte.Min(p => p.Y):0.00} m)");
            if (punkte.Min(p => p.X) < links || punkte.Max(p => p.X) > rechts || punkte.Min(p => p.Z) < hinten)
                aus.Add($"{name}: ragt über den Zaun (x {punkte.Min(p => p.X):0.00}..{punkte.Max(p => p.X):0.00}, z {punkte.Min(p => p.Z):0.00}; Zaun {links:0.00}..{rechts:0.00}, {hinten:0.00})");
            if (punkte.Max(p => p.Y) < 0.1f) continue; // Platten und Pflaster liegen flach unter allem, bis an die Wand
            var zellen = Zellen(teile.Select(d => d.T));
            grund.Add((name, zellen));
            var tief = zellen.Select(z => (z.Z + 0.5f) * Raster - (wand.TryGetValue(z.X, out var w) ? w : float.MaxValue)).Max();
            if (tief > Raster) aus.Add($"{name}: {tief:0.00} m im Haus");
            // Vor der Hintertür bleibt in jeder Stufe 1 m frei, mit Tor der ganze Weg bis zum Zaun
            var versperrt = zellen.Count(z => (z.X + 0.5f) * Raster > WegLinks && (z.X + 0.5f) * Raster < WegRechts
                && (hof.Tor is not null || wand.TryGetValue(z.X, out var w) && (z.Z + 0.5f) * Raster > w - 1f));
            if (versperrt > 0) aus.Add($"{name}: steht {(hof.Tor is null ? "vor der Hintertür" : "zwischen Hintertür und Tor")} ({versperrt} Zellen)");
        }
        for (var i = 0; i < grund.Count; i++)
            for (var j = i + 1; j < grund.Count; j++)
                if (grund[i].Zellen.Overlaps(grund[j].Zellen))
                    aus.Add($"{grund[i].Stueck} und {grund[j].Stueck} stehen ineinander");

        if (hof.Rauch is { } r)
        {
            if (!nah.Any(n => n.Teile.Any(d => d.Stoff == "Glut"))) aus.Add("Rauch ohne Ofen (kein Stück mit Glut)");
            var darunter = nah.SelectMany(n => n.Teile).SelectMany(d => new[] { d.T.A, d.T.B, d.T.C })
                .Where(p => MathF.Abs(p.X - r.X) < 0.3f && MathF.Abs(p.Z - r.Z) < 0.3f).Select(p => p.Y).DefaultIfEmpty(-99f).Max();
            if (darunter > r.Y || darunter < r.Y - 0.5f) aus.Add($"Rauchpunkt {r.Y:0.00} m nicht knapp über dem Schlot ({darunter:0.00} m)");
        }
        if (hof.Boden is { } b)
        {
            var erwartet = $"hof_{hof.Beruf.ToLowerInvariant().Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss")}_{hof.Stufe}";
            if (b.Bild != erwartet) aus.Add($"Bodenbild {b.Bild} statt {erwartet}");
            if (!File.Exists(Path.Combine(Spielordner(), "assets", "texturen", "bodenflecke", b.Bild + ".png"))) aus.Add($"Bodenbild {b.Bild}.png fehlt");
            if (b.Breite <= 0 || b.Tiefe <= 0) aus.Add($"Bodenbild {b.Breite} × {b.Tiefe} m");
            var daneben = nah.Where(n => n.Teile.Any(d => new[] { d.T.A, d.T.B, d.T.C }.Any(p => MathF.Abs(p.X - b.X) > b.Breite / 2 || MathF.Abs(p.Z - b.Z) > b.Tiefe / 2)))
                .Select(n => n.Stueck).ToList();
            if (daneben.Count > 0) aus.Add($"neben dem Bodenbild: {string.Join(", ", daneben)}");
        }
        if (hof.Tor is { } tor) aus.AddRange(TorMaengel(hof, tor, mitBild));
        return aus;
    }

    static List<((Vector3 A, Vector3 B, Vector3 C) T, string Stoff)> Gehoben(List<((Vector3 A, Vector3 B, Vector3 C) T, string Stoff)> teile, float hub)
    {
        var h = new Vector3(0, hub, 0);
        return hub == 0 ? teile : teile.Select(d => ((d.T.A + h, d.T.B + h, d.T.C + h), d.Stoff)).ToList();
    }

    static Hofplan.Hof Schmied(int stufe) => Plan().Hoefe.Single(h => h.Beruf == "Schmied" && h.Stufe == stufe);
    static Hofplan.Hof Verschoben(Hofplan.Hof hof, string stueck, Func<Hofplan.Teil, Hofplan.Teil> aendern) =>
        hof with { Teile = hof.Teile.Select(t => t.Stueck == stueck ? aendern(t) : t).ToList() };

    static void Schlaegt(Hofplan.Hof hof, string erwartet, Func<string, HashSet<string>>? mitBild = null, int grenzeNah = DreieckeNah, (float Nah, float Fern) hub = default)
    {
        var maengel = Maengel(hof, mitBild, grenzeNah, hub: hub);
        Pruefe.Wahr(maengel.Any(m => m.Contains(erwartet, StringComparison.Ordinal)), $"Gegenprobe „{erwartet}“ schlägt nicht an: {string.Join("; ", maengel)}");
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Hofplan: hoefe.json wird gelesen, der Schmied hat Höfe für Stufe 1 bis 3, das Tor ab Stufe 2", () =>
        {
            var plan = Plan();
            Pruefe.Wahr(plan.Fehler is null, plan.Fehler ?? "");
            Pruefe.Wahr(plan.FuerBeruf("Schmied").Select(h => h.Stufe).SequenceEqual(new[] { 1, 2, 3 }), "Stufen 1 bis 3");
            Pruefe.Wahr(Schmied(1).Tor is null && Schmied(2).Tor is not null && Schmied(3).Tor is not null, "Tor ab Stufe 2");
            Pruefe.Wahr(Schmied(3).Rauch is not null, "der Ofen der Stufe 3 raucht");
        }),
        ("Hofplan: Beruf, Stufe und Haus jedes Eintrags passen zum Modell, das das Spiel zeigt", () =>
        {
            var daten = Wirtschaftsdaten.AusJson(Testdaten.WirtschaftJson);
            var katalog = Gebaeudekatalog.AusDatei(Path.Combine(Spielordner(), "daten", "katalog.json"));
            foreach (var hof in Plan().Hoefe)
            {
                Pruefe.Wahr(daten.Betriebsarten.Values.Any(a => a.Beruf == hof.Beruf && a.Stufe == hof.Stufe), $"{hof.Beruf} Stufe {hof.Stufe} gibt es nicht");
                var gezeigt = Schmiedmodell.Aussen(katalog.Werkstatt(hof.Beruf)?.Modell ?? "gebaeude/" + hof.Beruf.ToLowerInvariant(), hof.Stufe, false);
                Pruefe.Gleich(gezeigt, hof.Haus, $"{hof.Beruf} Stufe {hof.Stufe}: Haus");
                Pruefe.Wahr(File.Exists(Glb(hof.Haus)), hof.Haus + " fehlt");
            }
        }),
        ("Hofplan: Knoten, fünf Stoffe ohne Bild, Grenzen, im Zaun, nicht im Haus oder ineinander, Glut, Rauch und Bodenbild", () =>
        {
            foreach (var hof in Plan().Hoefe)
            {
                var maengel = Maengel(hof);
                Pruefe.Wahr(maengel.Count == 0, $"{hof.Beruf} Stufe {hof.Stufe}: {string.Join("; ", maengel)}");
            }
        }),
        ("Hofplan: Torstufen am Hang – kleinste Zahl mit höchstens 20 cm je Stufe, höchstens 6; der freie Streifen dahinter", () =>
        {
            var tor = Schmied(2).Tor!;
            foreach (var (abfall, erwartet) in new (float, int?)[] { (-0.1f, 0), (0f, 0), (0.2f, 0), (0.3f, 1), (0.74f, 3), (0.91f, 4), (1.4f, 6), (1.5f, null) })
            {
                var s = Hofplan.Torstufen(tor, (_, _) => abfall);
                Pruefe.Wahr(s?.Stufen == erwartet, $"Abfall {abfall}: {s?.Stufen.ToString() ?? "kein Tor"} statt {erwartet?.ToString() ?? "kein Tor"}");
                if (s is { Stufen: > 0 } g) Pruefe.Wahr(MathF.Abs(g.Hoehe - abfall / (g.Stufen + 1)) < 1e-4f && g.Hoehe <= 0.2005f, $"Stufenhöhe bei {abfall}: {g.Hoehe}");
            }
            // der tiefste der drei Punkte quer zählt, gemessen 15 cm hinter der letzten Stufe
            var stellen = new List<(float X, float Z)>();
            var quer = Hofplan.Torstufen(tor, (x, z) => { stellen.Add((x, z)); return x > tor.X + 0.5f ? 0.5f : 0f; });
            Pruefe.Wahr(quer?.Stufen == 2, "0,5 m nur am rechten Rand: " + quer?.Stufen);
            var dreiQuer = stellen.Take(3).Select(p => p.X - tor.X).Order().ToArray();
            Pruefe.Wahr(MathF.Abs(dreiQuer[0] + 0.65f) < 1e-3f && MathF.Abs(dreiQuer[1]) < 1e-3f && MathF.Abs(dreiQuer[2] - 0.65f) < 1e-3f && MathF.Abs(stellen[0].Z - (tor.Kante - 0.15f)) < 1e-3f, "Messpunkte");
            Pruefe.Wahr(MathF.Abs(stellen[^1].Z - (tor.Kante - 2 * Hofplan.Auftritt - 0.15f)) < 1e-3f, "Messpunkt hinter der letzten Stufe");
            var (xVon, xBis, zVon, zBis) = Hofplan.Torstreifen(tor, 0);
            Pruefe.Wahr(MathF.Abs(xBis - xVon - 1.3f) < 1e-4f && MathF.Abs((xVon + xBis) / 2 - tor.X) < 1e-4f && zBis == tor.Kante && MathF.Abs(zBis - zVon - 0.9f) < 1e-4f, "Streifen ohne Stufen");
            Pruefe.Wahr(MathF.Abs(Hofplan.Torstreifen(tor, 3).ZBis - Hofplan.Torstreifen(tor, 3).ZVon - (3 * Hofplan.Auftritt + 0.6f)) < 1e-4f, "Streifen mit drei Stufen");
        }),
        ("Hofplan: Tippfehler in Feldnamen fallen auf", () =>
        {
            Pruefe.Wahr(Plan().Unbekannt.Count == 0, "unbekannte Felder: " + string.Join("; ", Plan().Unbekannt));
            var text = File.ReadAllText(Datei());
            foreach (var (richtig, falsch) in new[] { ("dreh", "drhe"), ("boden", "bodne"), ("rauch", "Rauch"), ("stufe", "stufen"), ("tor", "torr"), ("datei", "Datei") })
            {
                var plan = Hofplan.Lesen(text.Replace($"\"{richtig}\"", $"\"{falsch}\""));
                Pruefe.Wahr(plan.Unbekannt.Any(u => u.EndsWith(": " + falsch, StringComparison.Ordinal)), $"{falsch} fällt nicht auf: {plan.Fehler} {string.Join("; ", plan.Unbekannt)}");
            }
        }),
        ("Hofplan: anderes Haus, anderer Beruf oder andere Stufe – kein Hof", () =>
        {
            var plan = Plan();
            var zwei = Schmied(2);
            Pruefe.Wahr(plan.Fuer("Schmied", 2, zwei.Haus) is not null, "das passende Haus");
            Pruefe.Wahr(plan.Fuer("Schmied", 1, Schmiedmodell.AltAussen) is null, "--schmiedalt=1: altes Haus");
            Pruefe.Wahr(plan.Fuer("Tischler", 2, zwei.Haus) is null, "anderer Beruf");
            Pruefe.Wahr(plan.Fuer("Schmied", 3, zwei.Haus) is null, "Haus der anderen Stufe");
        }),
        ("Hofplan: fehlende, leere oder kaputte Datei – leerer Plan mit Grund, keine Ausnahme", () =>
        {
            var text = File.ReadAllText(Datei());
            foreach (var (fall, inhalt) in new (string, string?)[]
                     {
                         ("fehlt", null), ("leer", ""), ("abgeschnitten", text[..(text.Length / 2)]), ("kein Objekt", "[1,2]"),
                         ("ohne hoefe", "{}"), ("Stufe ohne Haus", "{\"hoefe\":{\"Schmied\":{\"1\":{\"teile\":[]}}}}"),
                         ("Zahl als Text", "{\"hoefe\":{\"Schmied\":{\"1\":{\"haus\":\"x\",\"teile\":[{\"k\":\"a\",\"x\":\"1\",\"z\":0}]}}}}"),
                     })
            {
                var plan = Hofplan.Lesen(inhalt);
                Pruefe.Wahr(plan.Hoefe.Count == 0 && plan.Fehler is not null, fall);
                Pruefe.Wahr(plan.Fuer("Schmied", 1, "x") is null, fall + ": kein Hof");
            }
            // Pflicht sind nur haus und teile; k, x, z je Stück
            var klein = Hofplan.Lesen("{\"hoefe\":{\"Schmied\":{\"1\":{\"haus\":\"x\",\"teile\":[{\"k\":\"a\",\"x\":1,\"z\":2}]}}}}");
            Pruefe.Wahr(klein.Fehler is null && klein.Fuer("Schmied", 1, "x") is { Datei: null, Boden: null, Rauch: null, Tor: null, Teile: [{ Stueck: "a", X: 1, Z: 2, Dreh: 0 }] }, "Mindesteintrag");
        }),
        ("Hofplan Gegenproben: Stück im Haus, Stücke übereinander, falscher Knoten, Stoff mit Bild, Grenze 100 Dreiecke", () =>
        {
            var drei = Schmied(3);
            Schlaegt(Verschoben(drei, "Truhe", t => t with { Z = t.Z + 1f }), "m im Haus");
            var truhe = drei.Teile.Single(t => t.Stueck == "Truhe");
            Schlaegt(Verschoben(drei, "Bank", t => t with { X = truhe.X, Z = truhe.Z }), "stehen ineinander");
            Schlaegt(Verschoben(drei, "Truhe", t => t with { Stueck = "Truhee" }), "hat keinen Knoten");
            Schlaegt(drei, "trägt ein Bild", mitBild: _ => new HashSet<string> { "Farben" });
            Schlaegt(drei, "Grenze 100", grenzeNah: 100);
            Schlaegt(Verschoben(drei, "Truhe", t => t with { X = t.X - 2.4f }), "zwischen Hintertür und Tor");
            Schlaegt(Verschoben(drei, "Kraeuterbeet", t => t with { X = t.X - 1f }), "ragt über den Zaun");
            Schlaegt(Verschoben(Schmied(1), "Regentonne", t => t with { X = -5.1f }), "vor der Hintertür");
            var boden = drei.Boden!;
            Schlaegt(drei with { Boden = boden with { Bild = "hof_schmied_2" } }, "hof_schmied_2 statt hof_schmied_3");
            Schlaegt(drei with { Boden = boden with { Breite = 0 } }, "Bodenbild 0");
            Schlaegt(drei with { Boden = boden with { Breite = 8 } }, "neben dem Bodenbild");
            Schlaegt(drei, "_Fern: schwebt", hub: (0, 0.3f));
            Schlaegt(drei, "steckt im Boden", hub: (-0.4f, 0));
            var tor = drei.Tor!;
            Schlaegt(drei with { Tor = tor with { X = tor.X + 0.5f } }, "Torpfosten im Zaunpfosten");
            Schlaegt(drei with { Tor = tor with { Z = tor.Z + 0.01f } }, "Riegel schaut aus dem Tor");
            Schlaegt(drei with { Tor = tor with { Z = tor.Z - 0.01f } }, "Riegel schaut aus dem Tor");
            Schlaegt(drei with { Tor = tor with { Kante = tor.Z } }, "Sockelkante");
            Schlaegt(drei with { Tor = tor with { Kante = -6.99f } }, "Sockelkante");
            foreach (var (erwartet, aendern) in new (string, Func<Vector3, Vector3>)[]
                     {
                         ("Tor fern: Unterkante", v => v.Y < 0.5f ? v with { Y = v.Y + 0.30f } : v),
                         ("Tor fern: Oberkante", v => v.Y > 1.0f ? v with { Y = v.Y - 0.30f } : v),
                         ("Tor fern: Flucht", v => v with { Z = v.Z + 0.02f }),
                     })
            {
                var maengel = TorMaengel(drei, tor, MitBild, aendern);
                Pruefe.Wahr(maengel.Any(m => m.StartsWith(erwartet, StringComparison.Ordinal)), $"Gegenprobe „{erwartet}“ schlägt nicht an: {string.Join("; ", maengel)}");
            }
            Schlaegt(drei with { Tor = tor with { Stufe = "Bank" } }, "Torstufe nicht");
            Schlaegt(drei with { Tor = tor with { Stueck = "Zauntorr" } }, "hat keinen Knoten Zauntorr");
        }),
    };
}
