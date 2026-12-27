using System.Numerics;
using System.Text.Json;
using Reichsgilde;

/// <summary>Laternen der Räume (game/scripts/Raumlaternen.cs): je Laterne vier Scheiben, gelesen aus den echten Modellen unter innen/.</summary>
static class RaumlaternenTests
{
    record struct Punkt(float X, float Y, float Z);

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Raumlaternen: jede Laterne aller Raummodelle hat genau vier Scheiben um ihre Mitte", JedeLaterneVierScheiben);
        yield return ("Raumlaternen: zwei Laternen nebeneinander und übereinander bleiben getrennt", LaternenBleibenGetrennt);
        yield return ("Raumlaternen: aus jedem Raum verschwindet der ganze alte Rahmen, Stange und Schlüssel bleiben", AlteRahmenVerschwinden);
        yield return ("Raumlaternen: jede hängende Laterne reicht mit ihrer Stange bis an Decke, Balken oder Halter, keine durchstößt etwas", JedeStangeReichtBisOben);
        yield return ("Raumlaternen: das Stangenstück ist ein geschlossener Vierkant, alle Flächen zeigen nach außen", StangenstueckStimmt);
        yield return ("Raumlaternen: das Modell hat alle Knoten, der Hängepunkt passt zum Code, vier gleiche Hornscheiben", ModellPasst);
    }

    static string Innen => Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft()))!, "assets", "modelle", "innen");

    /// <summary>
    /// Jede alte Laterne besteht aus Boden (12 Dreiecke), vier Pfosten (je 8 bis 12) und Dach; danach darf in ihrem Umriss nur noch stehen, was nicht zu ihr gehört:
    /// auf dem Bord der Wachstube die Schlüssel. Genau eine Laterne steht (Wachstube), fünf haben im Raummodell keine Stange (sie kommt beim Laden dazu, siehe <see cref="JedeStangeReichtBisOben"/>), alle anderen haben eine, die bleibt.
    /// </summary>
    static void AlteRahmenVerschwinden()
    {
        int laternen = 0, stehend = 0, ohneStange = 0;
        foreach (var datei in Directory.GetFiles(Innen, "*.glb").OrderBy(d => d, StringComparer.Ordinal))
        {
            var eisen = Flaechen(datei, "Eisen").ToDictionary(f => f.Netz);
            foreach (var (netz, scheiben) in Scheiben(datei))
            {
                var mitten = new List<List<Punkt>>();
                foreach (var s in scheiben)
                    if (mitten.FirstOrDefault(g => Raumlaternen.Zusammen(g[0].X - s.X, g[0].Y - s.Y, g[0].Z - s.Z)) is { } gruppe) gruppe.Add(s); else mitten.Add(new() { s });
                if (mitten.Count == 0) continue;
                var wo = $"{Path.GetFileName(datei)}, {netz}";
                var (_, ecken, dreiecke) = eisen[netz];
                var hoehe = Path.GetFileName(datei).StartsWith("schmied") ? 0.22f : 0.23f; // Höhe der Scheiben
                var orte = mitten.Select(g => new Vector3(g.Average(p => p.X), g[0].Y - hoehe / 2, g.Average(p => p.Z))).ToList();
                var (rest, stangen) = Raumlaternen.RahmenEntfernen(ecken, dreiecke, orte);
                Pruefe.Gleich(0, rest.Count % 3, wo);
                for (var l = 0; l < orte.Count; l++)
                {
                    laternen++;
                    if (stangen[l] is { } stange) Pruefe.Wahr(stange.Unten - orte[l].Y is > 0.30f and < 0.325f, $"{wo}: Stange beginnt über dem alten Dach");
                    else if (netz.StartsWith("Bedienung_")) stehend++;
                    else ohneStange++;
                    var (stellung, stand) = Raumlaternen.Aufstellen(stangen[l], orte[l].Y, netz.StartsWith("Bedienung_"));
                    Pruefe.Gleich(wo == "gardist_innen.glb, Bedienung_Wache_Karte" ? Laternenstellung.Steht : Laternenstellung.Haengt, stellung, wo);
                    Pruefe.Wahr(stand - orte[l].Y is > -0.07f and < -0.01f, $"{wo}: Boden auf der alten Höhe");
                    int ImUmriss(IReadOnlyList<int> liste) => Enumerable.Range(0, liste.Count / 3).Count(d => Enumerable.Range(0, 3).All(k => (ecken[liste[d * 3 + k]] - orte[l]) is var p && Math.Abs(p.X) < 0.125f && Math.Abs(p.Z) < 0.125f && p.Y is > -0.04f and < 0.335f));
                    Pruefe.Wahr(ImUmriss(dreiecke) >= 50, $"{wo}: alter Rahmen gefunden");
                    if (stangen[l] is not null) Pruefe.Wahr(ImUmriss(rest) is 2 or 4, $"{wo}: vom Umriss bleibt nur das untere Ende der Stange ({ImUmriss(rest)} Dreiecke)"); // Schmiede: dazu die Unterseite des Querstabs
                    else if (stellung == Laternenstellung.Haengt) Pruefe.Gleich(0, ImUmriss(rest), $"{wo}: Rest des alten Rahmens");
                    else Pruefe.Wahr(ImUmriss(rest) > 0, $"{wo}: die Schlüssel daneben bleiben");
                }
                Pruefe.Wahr(dreiecke.Length - rest.Count <= mitten.Count * 90 * 3, $"{wo}: nur der Rahmen verschwindet ({(dreiecke.Length - rest.Count) / 3} Dreiecke)");
            }
        }
        Pruefe.Gleich(40, laternen, "Laternen in allen Räumen");
        Pruefe.Gleich(1, stehend, "stehende Laternen");
        Pruefe.Gleich(5, ohneStange, "Laternen ohne Stange im Raummodell (Labor, Duftwerkstatt, Schänke und Küche)");
    }

    /// <summary>
    /// Über jeder hängenden Laterne beginnt höchstens 1 cm über dem Ende ihrer Stange (Raummodell oder Verlängerung) etwas Festes. Eine Verlängerung steckt höchstens 1 cm darin und
    /// berührt auf ihrem ganzen Weg nichts anderes, gemessen an der Mitte und den vier Kanten (eine Kante darf in der Fuge zweier Bretter liegen). Jede Zeile der Tabelle gehört zu einer Laterne, die sie braucht.
    /// </summary>
    static void JedeStangeReichtBisOben()
    {
        int haengend = 0, verlaengert = 0;
        var fehler = new List<string>();
        foreach (var datei in Directory.GetFiles(Innen, "*.glb").OrderBy(d => d, StringComparer.Ordinal))
        {
            var raum = Path.GetFileNameWithoutExtension(datei);
            var eisen = Flaechen(datei, "Eisen").ToDictionary(f => f.Netz);
            Dictionary<string, Matrix4x4>? lagen = null;
            List<(string Netz, Vector3 A, Vector3 B, Vector3 C)>? fest = null;
            foreach (var (netz, scheiben) in Scheiben(datei))
            {
                var mitten = new List<List<Punkt>>();
                foreach (var s in scheiben)
                    if (mitten.FirstOrDefault(g => Raumlaternen.Zusammen(g[0].X - s.X, g[0].Y - s.Y, g[0].Z - s.Z)) is { } gruppe) gruppe.Add(s); else mitten.Add(new() { s });
                if (mitten.Count == 0 || netz.StartsWith("Bedienung_")) continue;
                lagen ??= Lagen(datei);
                fest ??= Flaechen(datei, null).SelectMany(f => Enumerable.Range(0, f.Dreiecke.Length / 3).Select(d =>
                    (f.Netz, Vector3.Transform(f.Ecken[f.Dreiecke[d * 3]], lagen[f.Netz]), Vector3.Transform(f.Ecken[f.Dreiecke[d * 3 + 1]], lagen[f.Netz]), Vector3.Transform(f.Ecken[f.Dreiecke[d * 3 + 2]], lagen[f.Netz])))).ToList();
                var hoehe = raum.StartsWith("schmied") ? 0.22f : 0.23f;
                var orte = mitten.Select(g => new Vector3(g.Average(p => p.X), g[0].Y - hoehe / 2, g.Average(p => p.Z))).ToList();
                var (_, stangen) = Raumlaternen.RahmenEntfernen(eisen[netz].Ecken, eisen[netz].Dreiecke, orte);
                for (var l = 0; l < orte.Count; l++)
                {
                    haengend++;
                    var wo = FormattableString.Invariant($"{raum}, {netz} ({orte[l].X:0.00}/{orte[l].Y:0.000}/{orte[l].Z:0.00})");
                    var mehr = Raumlaternen.Verlaengern(raum, orte[l]);
                    if (mehr is not null) verlaengert++;
                    if ((mehr ?? stangen[l]?.Oben) is not { } ende) { fehler.Add($"{wo}: keine Stange"); continue; }
                    var ort = Vector3.Transform(orte[l], lagen[netz]);
                    ende += ort.Y - orte[l].Y;
                    // was die Lotlinie dieser Stelle über dem alten Dach trifft; Stange und Stummel selbst liegen ganz im Lot und zählen nicht
                    float Treffer(float dx, float dz)
                    {
                        var hoch = float.MaxValue;
                        foreach (var (_, a, b, c) in fest)
                        {
                            bool ImLot(Vector3 p) => Math.Abs(p.X - ort.X) < 0.02f && Math.Abs(p.Z - ort.Z) < 0.02f;
                            if (ImLot(a) && ImLot(b) && ImLot(c)) continue;
                            float x = ort.X + dx, z = ort.Z + dz, flaeche = (b.X - a.X) * (c.Z - a.Z) - (c.X - a.X) * (b.Z - a.Z);
                            if (Math.Abs(flaeche) < 1e-9f) continue;
                            var u = ((x - a.X) * (c.Z - a.Z) - (c.X - a.X) * (z - a.Z)) / flaeche;
                            var v = ((b.X - a.X) * (z - a.Z) - (x - a.X) * (b.Z - a.Z)) / flaeche;
                            if (u < 0 || v < 0 || u + v > 1) continue;
                            var y = a.Y + u * (b.Y - a.Y) + v * (c.Y - a.Y);
                            if ((b.X - a.X) * (c.Z - a.Z) < (c.X - a.X) * (b.Z - a.Z)) y -= 0.03f; // Oberseite zuerst: Den Eisenstäben fehlt die Unterseite, die Stange steckt im Stab (3 cm, Wandarm der Zelle)
                            if (y > ort.Y + 0.335f) hoch = Math.Min(hoch, y);
                        }
                        return hoch;
                    }
                    var mitte = Treffer(0.0003f, 0.0004f);
                    var kanten = new[] { (-1, -1), (-1, 1), (1, -1), (1, 1) }.Select(k => Treffer(k.Item1 * Raumlaternen.Stangenhaelfte, k.Item2 * Raumlaternen.Stangenhaelfte)).ToList();
                    if (mitte - ende > 0.01f) fehler.Add(FormattableString.Invariant($"{wo}: {(mitte - ende) * 100:0.0} cm Luft über der Stange, dort {mitte - ort.Y + orte[l].Y:0.0000}"));
                    if (mehr is not null && (Math.Abs(mitte - ende) > 0.01f || kanten.Any(k => ende - k > 0.01f))) fehler.Add($"{wo}: die Verlängerung endet nicht bündig oder stößt an ({string.Join(" / ", kanten.Append(mitte).Select(k => FormattableString.Invariant($"{(k - ende) * 100:0.0}")))} cm)");
                    if (mehr is not null && stangen[l] is { } alt && mitte - ort.Y + orte[l].Y - alt.Oben <= 0.01f) fehler.Add($"{wo}: Verlängerung unnötig");
                }
            }
        }
        Pruefe.Wahr(fehler.Count == 0, string.Join("\n", fehler));
        Pruefe.Gleich(39, haengend, "hängende Laternen");
        Pruefe.Gleich(Raumlaternen.Verlaengerungen.Length, verlaengert, "jede Zeile der Tabelle gehört zu einer Laterne");
    }

    static void StangenstueckStimmt()
    {
        var (ecken, normalen, dreiecke) = Raumlaternen.Stangenstueck(new Vector3(1, 5, 2), 2f, 2.6f);
        Pruefe.Gleich(ecken.Length, normalen.Length, "je Ecke eine Normale");
        Pruefe.Ungefaehr(2f, ecken.Min(p => p.Y), 0.0001);
        Pruefe.Ungefaehr(2.6f, ecken.Max(p => p.Y), 0.0001);
        var mitte = new Vector3(1, 2.3f, 2);
        for (var d = 0; d < dreiecke.Length; d += 3)
        {
            var (a, b, c) = (ecken[dreiecke[d]], ecken[dreiecke[d + 1]], ecken[dreiecke[d + 2]]);
            var n = normalen[dreiecke[d]];
            Pruefe.Wahr(Vector3.Dot(Vector3.Cross(b - a, c - a), n) < 0, "Uhrzeigersinn von außen (Godot)");
            Pruefe.Wahr(Vector3.Dot((a + b + c) / 3 - mitte, n) > 0, "Normale nach außen");
        }
        Pruefe.Gleich(10, dreiecke.Length / 3, "vier Seiten und Unterseite");
    }

    /// <summary>Lage jedes Netzes im Raum: die Verschiebungen, Drehungen und Größen seines Knotens und aller darüber.</summary>
    static Dictionary<string, Matrix4x4> Lagen(string datei)
    {
        var daten = File.ReadAllBytes(datei);
        using var dokument = JsonDocument.Parse(new ReadOnlyMemory<byte>(daten, 20, BitConverter.ToInt32(daten, 12)));
        var wurzel = dokument.RootElement;
        var knoten = wurzel.GetProperty("nodes").EnumerateArray().ToList();
        var eltern = new Dictionary<int, int>();
        for (var n = 0; n < knoten.Count; n++)
            if (knoten[n].TryGetProperty("children", out var kinder)) foreach (var k in kinder.EnumerateArray()) eltern[k.GetInt32()] = n;
        static float[] Werte(JsonElement e, string name, params float[] sonst) => e.TryGetProperty(name, out var w) ? w.EnumerateArray().Select(z => z.GetSingle()).ToArray() : sonst;
        Matrix4x4 Lage(int n)
        {
            var (s, r, t) = (Werte(knoten[n], "scale", 1, 1, 1), Werte(knoten[n], "rotation", 0, 0, 0, 1), Werte(knoten[n], "translation", 0, 0, 0));
            var hier = Matrix4x4.CreateScale(s[0], s[1], s[2]) * Matrix4x4.CreateFromQuaternion(new Quaternion(r[0], r[1], r[2], r[3])) * Matrix4x4.CreateTranslation(t[0], t[1], t[2]);
            return eltern.TryGetValue(n, out var oben) ? hier * Lage(oben) : hier;
        }
        var lagen = new Dictionary<string, Matrix4x4>();
        for (var n = 0; n < knoten.Count; n++)
            if (knoten[n].TryGetProperty("mesh", out var m)) lagen.TryAdd(wurzel.GetProperty("meshes")[m.GetInt32()].GetProperty("name").GetString()!, Lage(n));
        return lagen;
    }

    static void ModellPasst()
    {
        var datei = Path.Combine(Innen, Raumlaternen.Modell["innen/".Length..] + ".glb");
        var daten = File.ReadAllBytes(datei);
        using var dokument = JsonDocument.Parse(new ReadOnlyMemory<byte>(daten, 20, BitConverter.ToInt32(daten, 12)));
        var knoten = dokument.RootElement.GetProperty("nodes").EnumerateArray().ToList();
        JsonElement Knoten(string name) => knoten.Single(k => k.GetProperty("name").GetString() == name);
        float Hoehe(string name) => Knoten(name).TryGetProperty("translation", out var t) ? t[1].GetSingle() : 0;
        foreach (var name in new[] { "Koerper", "Horn", "Buegel", "Ring", "Haken", "Standflaeche", "Griff", "Haengepunkt", "Flamme", "Licht" }) Knoten(name);
        Pruefe.Ungefaehr(Raumlaternen.Haengepunkt, Hoehe("Haengepunkt"), 0.0005);
        Pruefe.Ungefaehr(0, Hoehe("Standflaeche"), 0.0005);
        var kinder = Knoten("Buegel").GetProperty("children").EnumerateArray().Select(k => knoten[k.GetInt32()].GetProperty("name").GetString()).Order(StringComparer.Ordinal);
        Pruefe.Gleich("Griff, Ring", string.Join(", ", kinder), "Ring und Griff drehen mit dem Bügel");
        Pruefe.Gleich("8, 8", string.Join(", ", new[] { "Laternenhorn_innen", "Laternenhorn_aussen" }.Select(s => Flaechen(datei, s).Single().Dreiecke.Length / 3)), "vier Scheiben, innen und außen");
        var alle = new[] { "Laterne", "Laternenhorn_innen", "Laternenhorn_aussen" }.SelectMany(s => Flaechen(datei, s)).Sum(f => f.Dreiecke.Length / 3);
        Pruefe.Wahr(alle <= 1510, $"Dreiecke: {alle}");
        Pruefe.Wahr(Raumlaternen.Winkel(Laternenstellung.Haengt).Haken && !Raumlaternen.Winkel(Laternenstellung.Steht).Haken && !Raumlaternen.Winkel(Laternenstellung.Getragen).Haken, "Haken nur hängend");
    }

    static void JedeLaterneVierScheiben()
    {
        var laternen = 0;
        foreach (var datei in Directory.GetFiles(Innen, "*.glb").OrderBy(d => d, StringComparer.Ordinal))
            foreach (var (netz, scheiben) in Scheiben(datei))
            {
                var gruppen = new List<List<Punkt>>();
                foreach (var s in scheiben)
                {
                    var gruppe = gruppen.FirstOrDefault(g => Raumlaternen.Zusammen(g[0].X - s.X, g[0].Y - s.Y, g[0].Z - s.Z));
                    if (gruppe is null) gruppen.Add(new() { s }); else gruppe.Add(s);
                }
                foreach (var g in gruppen)
                {
                    var wo = $"{Path.GetFileName(datei)}, {netz}";
                    Pruefe.Gleich(4, g.Count, $"{wo}: Scheiben je Laterne");
                    var (x, z) = (g.Average(p => p.X), g.Average(p => p.Z));
                    var weit = g.Select(p => Math.Sqrt((p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z))).ToList();
                    Pruefe.Wahr(weit.Max() - weit.Min() < 0.002, $"{wo}: die Flamme steht gleich weit von allen vier Scheiben");
                    laternen++;
                }
            }
        Pruefe.Wahr(laternen >= 30, $"Laternen gefunden: {laternen}");
    }

    static void LaternenBleibenGetrennt()
    {
        Pruefe.Wahr(Raumlaternen.Zusammen(0.17f, 0, 0) && Raumlaternen.Zusammen(0.085f, 0, 0.085f), "gegenüber und über Eck: dieselbe Laterne");
        Pruefe.Wahr(!Raumlaternen.Zusammen(0.25f, 0, 0) && !Raumlaternen.Zusammen(0, 0.25f, 0), "Laterne daneben oder darüber: eine andere");
    }

    /// <summary>Mitten der Laternenscheiben je Netz: zusammenhängende Teile der Flächen im Stoff „Glut“ (wie Bauteile in Stadtansicht.Feuer.cs).</summary>
    static IEnumerable<(string Netz, List<Punkt> Mitten)> Scheiben(string datei)
    {
        foreach (var (netz, ecken, dreiecke) in Flaechen(datei, "Glut"))
        {
            var teil = Enumerable.Range(0, ecken.Length).ToArray();
            int Finden(int n) { while (teil[n] != n) n = teil[n] = teil[teil[n]]; return n; }
            for (var n = 0; n + 2 < dreiecke.Length; n += 3) { teil[Finden(dreiecke[n])] = Finden(dreiecke[n + 1]); teil[Finden(dreiecke[n])] = Finden(dreiecke[n + 2]); }
            foreach (var stelle in Enumerable.Range(0, ecken.Length).GroupBy(n => (MathF.Round(ecken[n].X * 1000), MathF.Round(ecken[n].Y * 1000), MathF.Round(ecken[n].Z * 1000))))
                foreach (var n in stelle.Skip(1)) teil[Finden(n)] = Finden(stelle.First());
            var mitten = new List<Punkt>();
            foreach (var t in Enumerable.Range(0, ecken.Length).GroupBy(Finden))
            {
                var (a, b) = (t.Select(n => ecken[n]).Aggregate(Vector3.Min), t.Select(n => ecken[n]).Aggregate(Vector3.Max));
                if (Raumlaternen.IstScheibe(b.X - a.X, b.Y - a.Y, b.Z - a.Z)) mitten.Add(new((a.X + b.X) / 2, (a.Y + b.Y) / 2, (a.Z + b.Z) / 2));
            }
            yield return (netz, mitten);
        }
    }

    /// <summary>Ecken und Dreiecke aller Flächen einer GLB in diesem Stoff (null: in jedem), je Netz.</summary>
    static IEnumerable<(string Netz, Vector3[] Ecken, int[] Dreiecke)> Flaechen(string datei, string? gesucht)
    {
        var daten = File.ReadAllBytes(datei);
        var json = BitConverter.ToInt32(daten, 12);
        using var dokument = JsonDocument.Parse(new ReadOnlyMemory<byte>(daten, 20, json));
        var wurzel = dokument.RootElement;
        int Zahl(JsonElement e, string name) => e.TryGetProperty(name, out var w) ? w.GetInt32() : 0;
        (int Ab, int Schritt, int Anzahl, int Art) Feld(int nummer, int breite)
        {
            var a = wurzel.GetProperty("accessors")[nummer];
            var v = wurzel.GetProperty("bufferViews")[a.GetProperty("bufferView").GetInt32()];
            var art = a.GetProperty("componentType").GetInt32();
            var schritt = Zahl(v, "byteStride");
            return (28 + json + Zahl(v, "byteOffset") + Zahl(a, "byteOffset"), schritt > 0 ? schritt : breite * (art == 5123 ? 2 : 4), a.GetProperty("count").GetInt32(), art);
        }
        if (!wurzel.TryGetProperty("meshes", out var netze)) yield break;
        foreach (var netz in netze.EnumerateArray())
            foreach (var flaeche in netz.GetProperty("primitives").EnumerateArray())
            {
                if (gesucht is not null && (!flaeche.TryGetProperty("material", out var m) || !wurzel.GetProperty("materials")[m.GetInt32()].TryGetProperty("name", out var stoff) || stoff.GetString() != gesucht)) continue;
                var p = Feld(flaeche.GetProperty("attributes").GetProperty("POSITION").GetInt32(), 3);
                var ix = Feld(flaeche.GetProperty("indices").GetInt32(), 1);
                var ecken = Enumerable.Range(0, p.Anzahl).Select(n => p.Ab + n * p.Schritt).Select(o => new Vector3(BitConverter.ToSingle(daten, o), BitConverter.ToSingle(daten, o + 4), BitConverter.ToSingle(daten, o + 8))).ToArray();
                var dreiecke = Enumerable.Range(0, ix.Anzahl).Select(n => ix.Art == 5123 ? BitConverter.ToUInt16(daten, ix.Ab + n * ix.Schritt) : BitConverter.ToInt32(daten, ix.Ab + n * ix.Schritt)).ToArray();
                yield return (netz.GetProperty("name").GetString()!, ecken, dreiecke);
            }
    }
}
