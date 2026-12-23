using System.Numerics;
using System.Text.Json;

/// <summary>GLB mit Türblättern der Zeilen. POSITION-Minima und -Maxima je Teil schließen auch Dächer und Gerüste ein.</summary>
sealed class Hausmodell
{
    readonly Dictionary<string, Vector3> knoten = new(StringComparer.Ordinal);
    readonly List<(string Name, Vector3 Ecke)> ecken = new();

    public IEnumerable<string> NetzNamen => ecken.Select(e => e.Name).Distinct();
    public readonly Dictionary<string, List<(Vector3 A, Vector3 B, Vector3 C)>> Dachflaechen = new();
    /// <summary>Alle Dreiecke je Netz (nur mit <c>mitNetz</c>).</summary>
    public readonly Dictionary<string, List<(Vector3 A, Vector3 B, Vector3 C)>> Netz = new();
    /// <summary>Stoff je Dreieck von <see cref="Netz"/>, gleiche Reihenfolge.</summary>
    public readonly Dictionary<string, List<string>> Stoffe = new();

    public bool HatAnker(string name) => knoten.ContainsKey(name);
    public Vector3 Anker(string name) => knoten.TryGetValue(name, out var p) ? p : throw new InvalidDataException($"{Datei}: {name} fehlt");
    public string Datei { get; }

    public IEnumerable<Vector3> Huelle(Func<string, bool>? auswahl = null) =>
        ecken.Where(e => auswahl is null || auswahl(e.Name)).Select(e => e.Ecke);

    public Hausmodell(string datei, bool mitDach = false, bool mitNetz = false)
    {
        Datei = datei;
        var game = Directory.GetParent(Datenpfad.Wirtschaft())!.Parent!.FullName;
        using var leser = new BinaryReader(File.OpenRead(Path.Combine(game, "assets", "modelle", datei + ".glb")));
        if (leser.ReadUInt32() != 0x46546C67 || leser.ReadUInt32() != 2) throw new InvalidDataException(datei);
        leser.ReadUInt32(); // Gesamtlänge
        int laenge = leser.ReadInt32();
        if (leser.ReadUInt32() != 0x4E4F534A) throw new InvalidDataException(datei);
        using var dokument = JsonDocument.Parse(leser.ReadBytes(laenge));
        var d = dokument.RootElement;
        var daecher = new List<(string, JsonElement, Matrix4x4)>();
        var netze = new List<(string, JsonElement, Matrix4x4)>();
        var giebel = new List<(string, JsonElement, Matrix4x4)>();
        foreach (var id in d.GetProperty("scenes")[d.GetProperty("scene").GetInt32()].GetProperty("nodes").EnumerateArray())
            Besuche(id.GetInt32(), Matrix4x4.Identity);

        // Die Zeilen haben keine eigene Tür-Materialgruppe. zeile_module.py::tuer baut
        // das Blatt als 96 × 215 cm große Holzfläche 12 cm hinter der Schwelle.
        // Beide Dreiecke samt tatsächlicher Außennormale lesen. Ein leerer Marker genügt nicht.
        if (daecher.Count > 0 || giebel.Count > 0 || netze.Count > 0)
        {
            int bytes = leser.ReadInt32();
            if (leser.ReadUInt32() != 0x004E4942) throw new InvalidDataException(datei);
            var bin = leser.ReadBytes(bytes);
            foreach (var (name, teil, transform) in daecher)
            {
                if (!Dachflaechen.TryGetValue(name, out var liste)) Dachflaechen[name] = liste = new();
                liste.AddRange(Dreiecke(teil, transform, bin));
            }
            foreach (var (name, teil, transform) in netze)
            {
                if (!Netz.TryGetValue(name, out var liste)) (Netz[name], Stoffe[name]) = (liste = new(), new());
                liste.AddRange(Dreiecke(teil, transform, bin));
                var stoff = teil.TryGetProperty("material", out var nummer) ? d.GetProperty("materials")[nummer.GetInt32()].GetProperty("name").GetString()! : "";
                Stoffe[name].AddRange(Enumerable.Repeat(stoff, liste.Count - Stoffe[name].Count));
            }
            foreach (var (name, teile, transform) in giebel)
            {
                var tuer = Anker("Tuer_" + name);
                int anzahl = 0;
                foreach (var teil in teile.EnumerateArray())
                {
                    if (d.GetProperty("materials")[teil.GetProperty("material").GetInt32()].GetProperty("name").GetString() != "Fachwerk") continue;
                    foreach (var (a, b, c) in Dreiecke(teil, transform, bin))
                    {
                        var min = Vector3.Min(a, Vector3.Min(b, c));
                        var max = Vector3.Max(a, Vector3.Max(b, c));
                        if (Vector3.Distance(max - min, new(0.96f, 2.15f, 0)) > 0.001f ||
                            Vector3.Distance((min + max) / 2, tuer + new Vector3(0, 1.075f, -0.12f)) > 0.001f) continue;
                        if (Vector3.Cross(b - a, c - a).Z < 2.06f) throw new InvalidDataException($"{datei} {name} – Türblatt zeigt nach innen");
                        anzahl++;
                    }
                }
                if (anzahl != 2) throw new InvalidDataException($"{datei} {name} – Türblatt am Anker fehlt oder ist verändert");
            }
        }

        IEnumerable<(Vector3, Vector3, Vector3)> Dreiecke(JsonElement teil, Matrix4x4 transform, byte[] bin)
        {
            var pos = d.GetProperty("accessors")[teil.GetProperty("attributes").GetProperty("POSITION").GetInt32()];
            var ind = d.GetProperty("accessors")[teil.GetProperty("indices").GetInt32()];
            var (p, schritt) = Anfang(pos, 12);
            int breite = ind.GetProperty("componentType").GetInt32() switch
            {
                5123 => 2, 5125 => 4, _ => throw new InvalidDataException(datei)
            };
            var (start, sprung) = Anfang(ind, breite);
            Vector3 Punkt(int i)
            {
                var k = start + i * sprung;
                var offset = p + schritt * (breite == 2 ? BitConverter.ToUInt16(bin, k) : BitConverter.ToInt32(bin, k));
                return Vector3.Transform(new Vector3(BitConverter.ToSingle(bin, offset), BitConverter.ToSingle(bin, offset + 4),
                    BitConverter.ToSingle(bin, offset + 8)), transform);
            }
            int ende = ind.GetProperty("count").GetInt32();
            for (int i = 0; i < ende; i += 3)
                yield return (Punkt(i), Punkt(i + 1), Punkt(i + 2));
        }

        (int, int) Anfang(JsonElement a, int schritt)
        {
            var v = d.GetProperty("bufferViews")[a.GetProperty("bufferView").GetInt32()];
            int Versatz(JsonElement e) => e.TryGetProperty("byteOffset", out var o) ? o.GetInt32() : 0;
            return (Versatz(a) + Versatz(v), v.TryGetProperty("byteStride", out var s) ? s.GetInt32() : schritt);
        }

        static Vector3 V(JsonElement v) => new(v[0].GetSingle(), v[1].GetSingle(), v[2].GetSingle());
        void Besuche(int id, Matrix4x4 eltern)
        {
            var n = d.GetProperty("nodes")[id];
            var name = n.GetProperty("name").GetString()!;
            if (n.TryGetProperty("matrix", out _)) throw new InvalidDataException($"{datei}: Matrix statt TRS in {name}");
            var m = n.TryGetProperty("scale", out var s) ? Matrix4x4.CreateScale(V(s)) : Matrix4x4.Identity;
            if (n.TryGetProperty("rotation", out var q)) m *= Matrix4x4.CreateFromQuaternion(new Quaternion(V(q), q[3].GetSingle()));
            if (n.TryGetProperty("translation", out var t)) m *= Matrix4x4.CreateTranslation(V(t));
            m *= eltern;
            knoten.Add(name, m.Translation);
            if (n.TryGetProperty("children", out var kinder))
                foreach (var kind in kinder.EnumerateArray()) Besuche(kind.GetInt32(), m);
            if (!n.TryGetProperty("mesh", out var mesh)) return;
            var teile = d.GetProperty("meshes")[mesh.GetInt32()].GetProperty("primitives");
            if (datei.StartsWith("gebaeude/zeilen/zeile_", StringComparison.Ordinal) && name.StartsWith("k_g", StringComparison.Ordinal))
                giebel.Add((name, teile, m));
            foreach (var teil in teile.EnumerateArray())
            {
                if (mitNetz) netze.Add((name, teil, m));
                if (mitDach && teil.TryGetProperty("material", out var mat) &&
                    d.GetProperty("materials")[mat.GetInt32()].GetProperty("name").GetString() is "Stroh" or "Strohdach" or "Dachziegel" or "Schiefer")
                    daecher.Add((name, teil, m));
                var a = d.GetProperty("accessors")[teil.GetProperty("attributes").GetProperty("POSITION").GetInt32()];
                var min = V(a.GetProperty("min"));
                var max = V(a.GetProperty("max"));
                for (int i = 0; i < 8; i++)
                    ecken.Add((name, Vector3.Transform(new Vector3((i & 1) == 0 ? min.X : max.X,
                        (i & 2) == 0 ? min.Y : max.Y, (i & 4) == 0 ? min.Z : max.Z), m)));
            }
        }
    }
}
