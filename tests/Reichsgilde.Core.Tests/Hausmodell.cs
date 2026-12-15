using System.Numerics;
using System.Text.Json;

/// <summary>Nur der JSON-Block der GLB. POSITION-Minima und -Maxima je Teil schließen auch Dächer und Gerüste ein.</summary>
sealed class Hausmodell
{
    readonly Dictionary<string, Vector3> knoten = new(StringComparer.Ordinal);
    readonly List<(string Name, Vector3 Ecke)> ecken = new();

    public Vector3 Anker(string name) => knoten.TryGetValue(name, out var p) ? p : throw new InvalidDataException($"{Datei}: {name} fehlt");
    public string Datei { get; }

    public IEnumerable<Vector3> Huelle(Func<string, bool>? auswahl = null) =>
        ecken.Where(e => auswahl is null || auswahl(e.Name)).Select(e => e.Ecke);

    public Hausmodell(string datei)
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
        foreach (var id in d.GetProperty("scenes")[d.GetProperty("scene").GetInt32()].GetProperty("nodes").EnumerateArray())
            Besuche(id.GetInt32(), Matrix4x4.Identity);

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
            foreach (var teil in d.GetProperty("meshes")[mesh.GetInt32()].GetProperty("primitives").EnumerateArray())
            {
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
