using System.Text.Json;
using System.Text.RegularExpressions;

/// <summary>
/// Sperre zum Charakterbaukasten (docs/CHARAKTERBAUKASTEN.md, Schritt 1): Unter <c>figuren</c> liegt nichts doppelt, weder eine ganze Datei noch ein Bild oder Netz in
/// zwei Modellen. Verglichen wird der Inhalt, nicht der Name. Neu gerechnete oder umgefärbte Kopien findet der Test nicht, für die Kopfhaut gibt es <see cref="KopfhautTests"/>.
/// </summary>
static class FigurenDoppelteTests
{
    /// <summary>Die bekannten Doppelten: was | Ordner der Kopie &lt; Ordner des Originals | Anzahl der Kopien. DIE LISTE DARF NUR KÜRZER WERDEN.</summary>
    private const string Bekannt = """
        # Der Stadtkörper trägt eine eigene Kopie des Kopfs samt Augen, Zähnen und Zunge. Fällt mit Schritt 2 weg.
        Bild auge | koerper < koepfe | 6
        Bild auge_e2a | koerper < koepfe | 2
        Bild glanz | koerper < koepfe | 8
        Bild zaehne_farbe | koerper < koepfe | 8
        Bild zaehne_normal | koerper < koepfe | 8
        Bild zunge_farbe | koerper < koepfe | 8
        Bild zunge_normal | koerper < koepfe | 8
        Bild Schattenbild | koerper < koepfe | 8
        Bild kopf_norm | koerper < koerper | 3
        # Die Kleiderdatei trägt das Kopfnetz des Körpers noch einmal, für den Halsausschnitt.
        Netz Kopf | kleidung < koerper | 8
        # Jede Kopfdatei bringt Zunge, Lidschatten und ein leeres Relief selbst mit. Kleine Bilder, zusammen unter 2 MB.
        Bild Schattenbild | koepfe < koepfe | 34
        Bild haut_normal | koepfe < koepfe | 19
        Bild zaehne_normal | koepfe < koepfe | 1
        Bild zunge_farbe | koepfe < koepfe | 34
        Bild zunge_normal | koepfe < koepfe | 27
        # Kurzbart und Vollbart des Zwergs teilen sich Kinn, Schnauzer und Wange.
        Datei kinn.anker.gz | baerte < baerte | 1
        Datei kinn.tfx.gz | baerte < baerte | 1
        Datei schnauzer.tfx.gz | baerte < baerte | 1
        Datei wange.anker.gz | baerte < baerte | 1
        Datei wange.tfx.gz | baerte < baerte | 1
        # Ausnahme, Nutzer 27.12.2026, BK-2: Zopfteile von Bartzopf und Gabelbart. Gleiche Dreiecke, andere Form: Die Punkte liegen bis zu 41 mm (Kern) und 22 mm (Leder) auseinander.
        Netz kern | baerte < baerte | 1
        Netz leder | baerte < baerte | 1
        """;

    /// <summary>Ab so vielen Dreiecken zählt ein Netz auch verschoben oder vergrößert als dasselbe (gleiche Dreiecke, gleiche Lage auf der Textur).</summary>
    private const int GrossesNetz = 1000;

    /// <summary>
    /// Alle Kopien, benannt wie in <see cref="Bekannt"/>. Das Original ist der Fund im wichtigsten Ordner: erst koepfe, dann koerper, dann die übrigen nach dem Alphabet.
    /// </summary>
    internal static List<(string Was, string Kopie, string Original)> Kopien(IEnumerable<(string Pfad, byte[] Inhalt)> dateien)
    {
        var funde = new List<(string Summe, string Was, string Pfad)>();
        var bilder = new List<(string Summe, string Pfad)>();
        foreach (var (pfad, inhalt) in dateien)
        {
            var name = Path.GetFileName(pfad);
            var summe = Figurendateien.Summe(inhalt);
            funde.Add((summe, "Datei " + Regex.Replace(name, @"^[^.]*_", ""), pfad));
            if (pfad.EndsWith(".png") || pfad.EndsWith(".jpg")) bilder.Add((summe, pfad));
            if (!pfad.EndsWith(".glb")) continue;
            var g = new FigurenGlb(inhalt);
            var nr = 0;
            foreach (var b in FigurenGlb.Liste(g.Json, "images"))
            {
                var bild = g.Bild(nr++);
                if (bild.Length > 0) funde.Add((Figurendateien.Summe(bild), "Bild " + Rolle(b), pfad));
            }
            foreach (var m in FigurenGlb.Liste(g.Json, "meshes"))
            {
                var teile = m.GetProperty("primitives").EnumerateArray().Select(p => (Ecken: p.GetProperty("attributes"), Dreiecke: FigurenGlb.Zahl(p, "indices", -1))).ToList();
                var zahl = teile.Sum(t => t.Dreiecke < 0 ? 0 : g.Json.GetProperty("accessors")[t.Dreiecke].GetProperty("count").GetInt32() / 3);
                var gross = zahl >= GrossesNetz && teile.All(t => t.Ecken.TryGetProperty("TEXCOORD_0", out _));
                var daten = teile.SelectMany(t => (t.Dreiecke < 0 ? [] : g.Werte(t.Dreiecke)).Concat(g.Werte(t.Ecken.GetProperty(gross ? "TEXCOORD_0" : "POSITION").GetInt32()))).ToArray();
                funde.Add((Figurendateien.Summe(daten), "Netz " + Rolle(m), pfad));
            }
        }
        // Eine Bilddatei neben den Modellen kann auch in einem Modell stecken. Legt Godot sie beim Import selbst neben das Modell (<modell>_<bild>.png), zählt sie nicht.
        var inModellen = funde.Where(f => f.Was.StartsWith("Bild ")).ToLookup(f => f.Summe);
        foreach (var (summe, pfad) in bilder)
            if (inModellen[summe].Any(f => pfad.StartsWith(f.Pfad[..^4] + "_"))) funde.RemoveAll(f => f.Pfad == pfad);
            else if (inModellen[summe].FirstOrDefault() is { Was: not null } f) funde.Add((summe, f.Was, pfad));

        static string Rolle(JsonElement e) => Regex.Replace(e.TryGetProperty("name", out var n) ? n.GetString()! : "ohne Namen", @"^[a-z]+_[mw]\d_|(_\d+)?(\.\d+)?$", "");
        static int Rang(string pfad) => pfad.StartsWith("koepfe/") ? 0 : pfad.StartsWith("koerper/") ? 1 : 2;
        return funde.GroupBy(f => (f.Summe, Art: f.Was[..5])).SelectMany(g =>
        {
            var folge = g.DistinctBy(f => f.Pfad).OrderBy(f => Rang(f.Pfad)).ThenBy(f => f.Pfad, StringComparer.Ordinal).ToList();
            return folge.Skip(1).Select(f => (folge[0].Was, f.Pfad, folge[0].Pfad));
        })
        // Knochenlisten der Haare hängen nur von der Zahl der Strähnen ab: Gleich viele Strähnen, gleiche Datei. Das ist keine doppelte Figur.
        .Where(k => !k.Item2.EndsWith(".tfxbone.gz")).ToList();
    }

    private static string Zeile((string Was, string Kopie, string Original) k) => $"{k.Was} | {Ordner(k.Kopie)} < {Ordner(k.Original)}";
    private static string Ordner(string pfad) => pfad.Contains('/') ? pfad[..pfad.IndexOf('/')] : "figuren";

    internal static string? Abweichung(List<(string Was, string Kopie, string Original)> kopien, Dictionary<string, int> bekannt)
    {
        var heute = kopien.GroupBy(Zeile).ToDictionary(g => g.Key, g => g.ToList());
        var neu = heute.Where(h => h.Value.Count > bekannt.GetValueOrDefault(h.Key)).OrderBy(h => h.Key, StringComparer.Ordinal)
            .Select(h => $"  {h.Key} | {h.Value.Count} (erlaubt {bekannt.GetValueOrDefault(h.Key)}): {string.Join(", ", h.Value.Take(6).Select(k => $"{k.Kopie} = {k.Original}"))}{(h.Value.Count > 6 ? " …" : "")}").ToList();
        var weg = bekannt.Where(b => b.Value > (heute.TryGetValue(b.Key, out var l) ? l.Count : 0)).Select(b => $"  {b.Key} | {b.Value} (gefunden {(heute.TryGetValue(b.Key, out var l) ? l.Count : 0)})").Order(StringComparer.Ordinal).ToList();
        var text = "";
        if (neu.Count > 0)
            text += "Neue doppelte Figurendaten:\n" + string.Join("\n", neu) + "\nWas tun: das vorhandene Teil benutzen und die Kopie nicht einchecken (docs/CHARAKTERBAUKASTEN.md). Die Liste nicht verlängern.\n";
        if (weg.Count > 0)
            text += "Weniger Doppelte als in der Liste:\n" + string.Join("\n", weg) + "\nWas tun: gut so. Die Zahl in FigurenDoppelteTests.Bekannt auf den gefundenen Wert senken oder die Zeile löschen.\n";
        return text == "" ? null : text.TrimEnd();
    }

    internal static Dictionary<string, int> Liste(string text) => text.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Where(z => !z.StartsWith('#'))
        .ToDictionary(z => z[..z.LastIndexOf(" | ")], z => int.Parse(z[(z.LastIndexOf(" | ") + 3)..]));

    /// <summary>Ein kleines Modell mit einem Netz und einem Bild für die Gegenprobe.</summary>
    private static byte[] Modell(byte[] netz, byte[] bild)
    {
        var json = JsonSerializer.SerializeToUtf8Bytes(new Dictionary<string, object>
        {
            ["images"] = new[] { new { name = "m_w1_auge_512", bufferView = 1 } },
            ["meshes"] = new[] { new { name = "m_w1_Auge_L.001", primitives = new[] { new { attributes = new { POSITION = 0 } } } } },
            ["accessors"] = new[] { new { bufferView = 0, componentType = 5126, count = netz.Length / 12, type = "VEC3" } },
            ["bufferViews"] = new[] { new { byteOffset = 0, byteLength = netz.Length }, new { byteOffset = netz.Length, byteLength = bild.Length } },
        });
        return [.. "glTF"u8, .. new byte[8], .. BitConverter.GetBytes(json.Length), .. "JSON"u8, .. json, .. new byte[8], .. netz, .. bild];
    }

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Charakterbaukasten: unter modelle/figuren liegt nichts Neues doppelt", () =>
        {
            var figuren = Figurendateien.Figurenordner();
            var dateien = Directory.EnumerateFiles(figuren, "*", SearchOption.AllDirectories).Where(d => !d.EndsWith(".import") && !d.EndsWith(".uid"))
                .Select(d => (Pfad: Figurendateien.Kurz(figuren, d), Voll: d)).OrderBy(d => d.Pfad, StringComparer.Ordinal).Select(d => (d.Pfad, File.ReadAllBytes(d.Voll)));
            if (Abweichung(Kopien(dateien), Liste(Bekannt)) is { } fehler) throw new Exception(fehler);
        }),
        ("Charakterbaukasten: Gegenprobe – gleiche Datei, gleiches Netz und gleiches Bild fallen auf", () =>
        {
            byte[] netzA = Enumerable.Range(0, 36).Select(i => (byte)i).ToArray(), netzB = Enumerable.Range(50, 36).Select(i => (byte)i).ToArray(), bildA = [1, 2, 3, 4], bildB = [5, 6, 7];
            string[] Zeilen(params (string, byte[])[] d) => Kopien(d).Select(Zeile).Order(StringComparer.Ordinal).ToArray();
            void Gleich(string was, string[] ist, params string[] soll) => Pruefe.Gleich(string.Join("; ", soll), string.Join("; ", ist), was);
            var a = Modell(netzA, bildA);
            Gleich("verschieden", Zeilen(("koerper/a.glb", a), ("koepfe/b.glb", Modell(netzB, bildB)), ("x.json", bildA)));
            Gleich("gleiches Bild", Zeilen(("koerper/a.glb", a), ("koepfe/b.glb", Modell(netzB, bildA))), "Bild auge | koerper < koepfe");
            Gleich("gleiches Netz", Zeilen(("probe/a.glb", a), ("koerper/b.glb", Modell(netzA, bildB))), "Netz Auge_L | probe < koerper");
            Gleich("ganze Datei unter anderem Namen", Zeilen(("probe/a.txt", bildA), ("geleit/b.txt", bildA)), "Datei b.txt | probe < geleit");
            Gleich("Bild aus dem Modell als Datei", Zeilen(("koerper/a.glb", a), ("kleidung/stoff.png", bildA)), "Bild auge | kleidung < koerper");
            Gleich("Bilder, die Godot neben das Modell legt", Zeilen(("koerper/a.glb", a), ("koerper/a_m_w1_auge_512.png", bildA)));
            Gleich("Knochenlisten der Haare", Zeilen(("frisuren/f/a.tfxbone.gz", bildA), ("frisuren/m/b.tfxbone.gz", bildA)));
            var kopien = Kopien([("koerper/a.glb", a), ("koepfe/b.glb", Modell(netzB, bildA))]);
            Pruefe.Wahr(Abweichung(kopien, Liste("Bild auge | koerper < koepfe | 1")) is null, "bekannter Fall");
            Pruefe.Wahr(Abweichung(kopien, [])!.Contains("Neue doppelte"), "neuer Fall");
            Pruefe.Wahr(Abweichung(kopien, Liste("Bild auge | koerper < koepfe | 2"))!.Contains("Zahl in FigurenDoppelteTests.Bekannt"), "ein Fall weniger");
            Pruefe.Wahr(Abweichung([], Liste("Bild auge | koerper < koepfe | 1"))!.Contains("Weniger Doppelte"), "Fall verschwunden");
        }),
    };
}
