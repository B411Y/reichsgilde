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
        yield return ("Raumlaternen: das Modell hat alle Knoten, der Hängepunkt passt zum Code, vier gleiche Hornscheiben", ModellPasst);
    }

    static string Innen => Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft()))!, "assets", "modelle", "innen");

    /// <summary>
    /// Jede alte Laterne besteht aus Boden (12 Dreiecke), vier Pfosten (je 8 bis 12) und Dach; danach darf in ihrem Umriss nur noch stehen, was nicht zu ihr gehört:
    /// auf dem Bord der Wachstube die Schlüssel. Genau eine Laterne steht (Wachstube), fünf hängen ohne Stange, alle anderen haben eine Stange, die bleibt.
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
                    if (stangen[l] is { } stange) Pruefe.Wahr(stange - orte[l].Y is > 0.30f and < 0.325f, $"{wo}: Stange beginnt über dem alten Dach");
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
        Pruefe.Gleich(5, ohneStange, "Laternen ohne Stange (Labor, Duftwerkstatt, Schänke und Küche)");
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

    /// <summary>Ecken und Dreiecke aller Flächen einer GLB in diesem Stoff, je Netz.</summary>
    static IEnumerable<(string Netz, Vector3[] Ecken, int[] Dreiecke)> Flaechen(string datei, string gesucht)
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
                if (!flaeche.TryGetProperty("material", out var m) || !wurzel.GetProperty("materials")[m.GetInt32()].TryGetProperty("name", out var stoff) || stoff.GetString() != gesucht) continue;
                var p = Feld(flaeche.GetProperty("attributes").GetProperty("POSITION").GetInt32(), 3);
                var ix = Feld(flaeche.GetProperty("indices").GetInt32(), 1);
                var ecken = Enumerable.Range(0, p.Anzahl).Select(n => p.Ab + n * p.Schritt).Select(o => new Vector3(BitConverter.ToSingle(daten, o), BitConverter.ToSingle(daten, o + 4), BitConverter.ToSingle(daten, o + 8))).ToArray();
                var dreiecke = Enumerable.Range(0, ix.Anzahl).Select(n => ix.Art == 5123 ? BitConverter.ToUInt16(daten, ix.Ab + n * ix.Schritt) : BitConverter.ToInt32(daten, ix.Ab + n * ix.Schritt)).ToArray();
                yield return (netz.GetProperty("name").GetString()!, ecken, dreiecke);
            }
    }
}
