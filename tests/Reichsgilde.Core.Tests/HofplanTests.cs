using System.Numerics;
using System.Text.Json;
using Reichsgilde;
using Reichsgilde.Core.Bauen;
using Reichsgilde.Core.Wirtschaft;

// Höfe hinter den Werkstätten (game/daten/hoefe.json, Hofplan.cs): Jeder Eintrag passt zu Beruf, Stufe und Haus. Seine Stücke stehen in den Modellen,
// im Zaun, nicht im Haus, nicht ineinander und nicht in der Luft; Dreiecke und Stoffe bleiben in den Grenzen des Bauplans, kein Stoff trägt ein Bild.
// Die Gegenproben zeigen, dass jede Prüfung anschlägt. Gemessen wird an den GLB-Dateien selbst (Meter des Hausmodells, Straße = +z, der Hof hinten).
static class HofplanTests
{
    const float Raster = 0.05f;
    const int DreieckeNah = 5500, DreieckeFern = 1200, StoffeNah = 4, StoffeFern = 3;
    static readonly HashSet<string> Erlaubt = new() { "Farben", "Pflaster", "Glut", "Pfuetze", "Laub hell" };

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

    /// <summary>Alle Mängel eines Hofes gegen die Modelle; leer heißt in Ordnung.</summary>
    static List<string> Maengel(Hofplan.Hof hof, Func<string, HashSet<string>>? mitBild = null, int grenzeNah = DreieckeNah, int grenzeFern = DreieckeFern)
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
            var eigen = Gestellt(m, teil.Stueck, teil);
            nah.Add((teil.Stueck, eigen));
            var weit = m.Netz.ContainsKey(teil.Stueck + "_Fern") ? Gestellt(m, teil.Stueck + "_Fern", teil) : null;
            if (weit is null && eigen.Count > 300) aus.Add($"{teil.Stueck}: {eigen.Count} Dreiecke, aber keine Fernfassung");
            if (weit is not null) fern.AddRange(weit);
            foreach (var stoff in eigen.Concat(weit ?? new()).Select(d => d.Stoff).Distinct())
            {
                if (!Erlaubt.Contains(stoff)) aus.Add($"{teil.Stueck}: Stoff „{stoff}“ ist keiner der fünf");
                if (mitBild(datei).Contains(stoff)) aus.Add($"{teil.Stueck}: Stoff „{stoff}“ trägt ein Bild (dann kein Schnee und keine Nässe)");
            }
            if (eigen.Any(d => d.Stoff == "Glut") && !(weit?.Any(d => d.Stoff == "Glut") ?? false)) aus.Add($"{teil.Stueck}: Glut nur nah, nicht fern");
        }

        var (dn, df) = (nah.Sum(n => n.Teile.Count), fern.Count);
        if (dn > grenzeNah) aus.Add($"nah {dn} Dreiecke, Grenze {grenzeNah}");
        if (df > grenzeFern) aus.Add($"fern {df} Dreiecke, Grenze {grenzeFern}");
        var (sn, sf) = (nah.SelectMany(n => n.Teile).Select(d => d.Stoff).Distinct().Count(), fern.Select(d => d.Stoff).Distinct().Count());
        if (sn > StoffeNah || sf > StoffeFern) aus.Add($"Stoffe nah {sn} (Grenze {StoffeNah}), fern {sf} (Grenze {StoffeFern})");

        var grund = new List<(string Stueck, HashSet<(int X, int Z)> Zellen)>();
        foreach (var (name, teile) in nah)
        {
            var punkte = teile.SelectMany(d => new[] { d.T.A, d.T.B, d.T.C }).ToList();
            if (punkte.Min(p => p.Y) > 0.06f) aus.Add($"{name}: schwebt ({punkte.Min(p => p.Y):0.00} m)");
            if (punkte.Min(p => p.X) < links || punkte.Max(p => p.X) > rechts || punkte.Min(p => p.Z) < hinten)
                aus.Add($"{name}: ragt über den Zaun (x {punkte.Min(p => p.X):0.00}..{punkte.Max(p => p.X):0.00}, z {punkte.Min(p => p.Z):0.00}; Zaun {links:0.00}..{rechts:0.00}, {hinten:0.00})");
            if (punkte.Max(p => p.Y) < 0.1f) continue; // Platten und Pflaster liegen flach unter allem, bis an die Wand
            var zellen = Zellen(teile.Select(d => d.T));
            grund.Add((name, zellen));
            var tief = zellen.Select(z => (z.Z + 0.5f) * Raster - (wand.TryGetValue(z.X, out var w) ? w : float.MaxValue)).Max();
            if (tief > Raster) aus.Add($"{name}: {tief:0.00} m im Haus");
            if (hof.Tor is { } tor) // der Weg von der Hintertür zum Tor bleibt frei (Bauplan: x −5,70 bis −4,45 um das Tor bei −5,095)
            {
                var versperrt = zellen.Count(z => (z.X + 0.5f) * Raster > tor.X - 0.605f && (z.X + 0.5f) * Raster < tor.X + 0.645f);
                if (versperrt > 0) aus.Add($"{name}: steht zwischen Hintertür und Tor ({versperrt} Zellen)");
            }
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
        if (hof.Boden is { } b && !File.Exists(Path.Combine(Spielordner(), "assets", "texturen", "bodenflecke", b.Bild + ".png")))
            aus.Add($"Bodenbild {b.Bild}.png fehlt");
        return aus;
    }

    static Hofplan.Hof Schmied(int stufe) => Plan().Hoefe.Single(h => h.Beruf == "Schmied" && h.Stufe == stufe);
    static Hofplan.Hof Verschoben(Hofplan.Hof hof, string stueck, Func<Hofplan.Teil, Hofplan.Teil> aendern) =>
        hof with { Teile = hof.Teile.Select(t => t.Stueck == stueck ? aendern(t) : t).ToList() };

    static void Schlaegt(Hofplan.Hof hof, string erwartet, Func<string, HashSet<string>>? mitBild = null, int grenzeNah = DreieckeNah)
    {
        var maengel = Maengel(hof, mitBild, grenzeNah);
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
        }),
    };
}
