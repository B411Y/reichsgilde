using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json;
using Reichsgilde;

/// <summary>Die vorab gerechneten Kragendateien (game/daten/kragen_*.json) müssen zu den Körpern und Maßen im Projekt passen.</summary>
static class KleiderKragenplanTests
{
    private static readonly string[] Koerper = ["m_m1", "m_w1", "z_m1", "z_w1", "e_m1", "e_w1", "h_m1", "h_w1"];
    private static readonly string Daten = Path.GetDirectoryName(Datenpfad.Wirtschaft())!;

    private static string Text(string name) => File.ReadAllText(Path.Combine(Daten, name + ".json"));

    // Rumpf (Netz mit Achselformen), Kopf und Schultergelenke aus dem GLB, wie sie KleiderKragen.Bauen aus dem Import bekommt.
    internal static (Vector3[][] Lagen, int[][] Index, Vector3[] Schultern) Lesen(string id)
    {
        using var leser = new BinaryReader(File.OpenRead(Path.Combine(Daten, "..", "assets", "modelle", "figuren", "koerper", id + ".glb")));
        leser.ReadBytes(12);
        int laenge = leser.ReadInt32();
        leser.ReadInt32();
        using var dokument = JsonDocument.Parse(leser.ReadBytes(laenge));
        var bin = leser.ReadBytes(leser.ReadInt32() + 4)[4..];
        var d = dokument.RootElement;
        T[] Feld<T>(int nummer, int breite) where T : struct
        {
            var a = d.GetProperty("accessors")[nummer];
            var v = d.GetProperty("bufferViews")[a.GetProperty("bufferView").GetInt32()];
            Pruefe.Wahr(!v.TryGetProperty("byteStride", out var s) || s.GetInt32() == breite, id + ": Daten liegen dicht");
            int ab = (v.TryGetProperty("byteOffset", out var o) ? o.GetInt32() : 0) + (a.TryGetProperty("byteOffset", out o) ? o.GetInt32() : 0);
            return MemoryMarshal.Cast<byte, T>(bin.AsSpan(ab, a.GetProperty("count").GetInt32() * breite)).ToArray();
        }
        var knoten = d.GetProperty("nodes").EnumerateArray().ToArray();
        JsonElement Netz(JsonElement k) => d.GetProperty("meshes")[k.GetProperty("mesh").GetInt32()].GetProperty("primitives");
        var mitNetz = knoten.Where(k => k.TryGetProperty("mesh", out _)).ToArray();
        var rumpf = mitNetz.Single(k => Netz(k)[0].TryGetProperty("targets", out _) && !k.GetProperty("name").GetString()!.EndsWith("_Kopf"));
        var kopf = mitNetz.Single(k => k.GetProperty("name").GetString()!.EndsWith("_Kopf"));
        var teile = Netz(rumpf).EnumerateArray().Append(Netz(kopf)[0]).ToArray();
        var haut = d.GetProperty("skins")[rumpf.GetProperty("skin").GetInt32()];
        var umkehr = Feld<Matrix4x4>(haut.GetProperty("inverseBindMatrices").GetInt32(), 64);
        var gelenke = haut.GetProperty("joints").EnumerateArray().Select(j => knoten[j.GetInt32()].GetProperty("name").GetString()).ToArray();
        return (teile.Select(t => Feld<Vector3>(t.GetProperty("attributes").GetProperty("POSITION").GetInt32(), 12)).ToArray(),
            teile.Select(t => t.GetProperty("indices").GetInt32()).Select(i => d.GetProperty("accessors")[i].GetProperty("componentType").GetInt32() == 5123
                ? Array.ConvertAll(Feld<ushort>(i, 2), x => (int)x) : Feld<int>(i, 4)).ToArray(),
            new[] { "upperarm_l", "upperarm_r" }.Select(n => Matrix4x4.Invert(umkehr[Array.IndexOf(gelenke, n)], out var m) ? m.Translation : throw new InvalidDataException(id)).ToArray());
    }

    private static Dictionary<ulong, int> Kanten(int[] runde) =>
        runde.Chunk(3).ToDictionary(k => KleiderKragenplan.Kante(k[0], k[1]), k => k[2]);

    public static IEnumerable<(string, Action)> Alle() => Koerper.Select(id => ($"Kragendatei {id} stimmt mit frischer Rechnung überein", (Action)(() =>
    {
        var mass = Kleidmass.Lesen(Text("kleidmass_" + id));
        var (lagen, index, schultern) = Lesen(id);
        var neu = KleiderKragenplan.Rechnen(lagen, index, schultern, mass);
        var datei = KleiderKragenplan.Lesen(Text("kragen_" + id))!;
        const string abhilfe = " (neu schreiben mit tools/modelle/g1_kragendatei.py)";
        Pruefe.Wahr(datei.Passt(id, neu.Pruefsumme, neu.Punkte), id + ": Prüfsumme" + abhilfe);
        // Spielraum für die Reihenfolge der Dreiecke im Import und für letzte Stellen der Gleitkommazahlen
        var (a, b) = (datei.AnteilListe(), neu.AnteilListe());
        Pruefe.Gleich(b.Length, a.Length);
        Pruefe.Wahr(a.Zip(b).All(x => Math.Abs(x.First - x.Second) <= 2), id + ": Achselanteile" + abhilfe);
        var (w, v) = (datei.WegListe(), neu.WegListe());
        int schlimm = Enumerable.Range(0, w.Length).Max(p => Math.Abs(v[p]) < 5000 ? Math.Abs(w[p] - v[p]) : 0);
        Pruefe.Wahr(schlimm <= 10, $"{id}: Weg am Kragen weicht um {schlimm / 100f} mm ab{abhilfe}");
        Pruefe.Gleich(2, datei.Kanten.Length);
        var (k, l) = (Kanten(datei.Kanten[0]), Kanten(neu.Kanten[0]));
        int gemeinsam = k.Count(e => l.TryGetValue(e.Key, out int weg) && Math.Abs(weg - e.Value) <= 10);
        Pruefe.Wahr(Math.Max(k.Count, l.Count) - gemeinsam <= 3, $"{id}: {gemeinsam} von {l.Count} geteilten Kanten gleich{abhilfe}");
        Pruefe.Wahr(Math.Abs(datei.Kanten[1].Length - neu.Kanten[1].Length) <= 9, id + ": zweite Teilung" + abhilfe);
    }))).Concat(Koerper.Select(id => ($"Fertiges Oberteil {id} gehört zu Maßen und Bauart", (Action)(() =>
    {
        const string abhilfe = " (neu schreiben mit tools/modelle/g1_kragendatei.py)";
        var datei = KleiderKragenplan.Lesen(Text("kragen_" + id))!;
        Pruefe.Wahr(datei.Bauart == KleiderKragenplan.Fassung, $"{id}: Bauart {datei.Bauart}{abhilfe}");
        var namen = new List<string> { $"kleidmass_{id}.json" };
        string[] fertig = [$"oberteil_{id}.res", $"hals_{id}.res"];
        // Mit Kleiderdatei wären die fertigen Netze dieselbe Kleidung ein zweites Mal
        if (!File.Exists(Path.Combine(Daten, "..", "assets", "modelle", "figuren", "kleidung", $"kleid_{id}.glb"))) namen.AddRange(fertig);
        else foreach (string name in fertig) Pruefe.Wahr(!File.Exists(Path.Combine(Daten, name)), name + " liegt neben der Kleiderdatei doppelt im Projekt, bitte löschen");
        // Männer mit Gugel: Ohne die passenden Anteile läge sie falsch auf der Schulter, das Spiel selbst merkt es nicht
        if (id.EndsWith("_m1") && Kleidmass.Lesen(Text("kleidmass_" + id)).Kopfschnitt is { } schnitt) namen.Add($"kopfbindung_{schnitt}.json");
        foreach (string name in namen)
        {
            var roh = File.ReadAllBytes(Path.Combine(Daten, name));
            if (name.EndsWith(".json")) roh = roh.Where(b => b != (byte)'\r').ToArray();
            Pruefe.Wahr(datei.Netze.GetValueOrDefault(name) == Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(roh)), name + abhilfe);
        }
    })))).Append(("Gugel der Menschen: je Punkt ein Anteil für die obere Brust", () =>
    {
        var anteile = JsonSerializer.Deserialize<float[]>(Text("kopfbindung_m_m1"))!;
        using var schnitt = JsonDocument.Parse(Text("schnitt_m_m1"));
        Pruefe.Gleich(schnitt.RootElement.GetProperty("Punkte").GetArrayLength(), anteile.Length);
        Pruefe.Wahr(anteile.All(x => x is >= 0 and <= 1) && anteile.Any(x => x > .5f) && anteile.Any(x => x == 0), "Anteile von 0 bis 1, am Kopf null");
    })).Append(("Kragendatei: veraltete oder kaputte Dateien fallen auf", () =>
    {
        var plan = KleiderKragenplan.Lesen(Text("kragen_m_m1"))!;
        Pruefe.Wahr(plan.Passt("m_m1", plan.Pruefsumme, plan.Punkte), "unverändert");
        Pruefe.Wahr(!plan.Passt("m_w1", plan.Pruefsumme, plan.Punkte) && !plan.Passt("m_m1", plan.Pruefsumme, plan.Punkte + 1) && !plan.Passt("m_m1", "0", plan.Punkte), "anderer Körper");
        Pruefe.Wahr(KleiderKragenplan.Lesen("{") == null && KleiderKragenplan.Lesen("{}") == null, "kaputte Datei");
        var mass = Kleidmass.Lesen(Text("kleidmass_m_m1"));
        var (lagen, index, _) = Lesen("m_m1");
        lagen[0][0].Y += .001f;
        var (punkt, schluessel) = KleiderKragenplan.Nummerieren(lagen);
        Pruefe.Wahr(KleiderKragenplan.Summe(schluessel, punkt, index, mass) != plan.Pruefsumme, "ein Punkt 1 mm verschoben");
    }));
}
