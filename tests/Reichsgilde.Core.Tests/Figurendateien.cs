using System.Security.Cryptography;
using System.Text.Json;

/// <summary>Liest die Figurendateien des Spiels für die Tests zum Charakterbaukasten (docs/CHARAKTERBAUKASTEN.md), ohne Godot und ohne Bildbibliothek.</summary>
static class Figurendateien
{
    /// <summary>Der Ordner <c>game</c> dieses Arbeitsordners.</summary>
    public static string Spielordner()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d is not null; d = d.Parent)
            if (Directory.Exists(Path.Combine(d.FullName, "game", "daten"))) return Path.Combine(d.FullName, "game");
        throw new DirectoryNotFoundException("game/daten");
    }

    public static string Figurenordner() => Path.Combine(Spielordner(), "assets", "modelle", "figuren");

    /// <summary>Pfad unterhalb von <paramref name="ordner"/>, immer mit Schrägstrich.</summary>
    public static string Kurz(string ordner, string pfad) => Path.GetRelativePath(ordner, pfad).Replace('\\', '/');

    public static string Summe(ReadOnlySpan<byte> daten) => Convert.ToHexString(SHA256.HashData(daten));
}

/// <summary>Eine GLB-Datei: Inhaltsverzeichnis (JSON) und Daten.</summary>
sealed class FigurenGlb
{
    public JsonElement Json { get; }
    private readonly byte[] _b;
    private readonly int _daten;

    public FigurenGlb(byte[] b)
    {
        _b = b;
        var n = BitConverter.ToInt32(b, 12);
        Json = JsonDocument.Parse(b.AsMemory(20, n)).RootElement;
        _daten = 20 + n + 8;
    }

    /// <summary>Nur das Inhaltsverzeichnis einer Datei, ohne die Netze und Bilder zu laden.</summary>
    public static JsonElement Verzeichnis(string pfad)
    {
        using var f = File.OpenRead(pfad);
        var kopf = new byte[20];
        f.ReadExactly(kopf);
        var json = new byte[BitConverter.ToInt32(kopf, 12)];
        f.ReadExactly(json);
        return JsonDocument.Parse(json).RootElement;
    }

    public static IEnumerable<JsonElement> Liste(JsonElement e, string name) => e.TryGetProperty(name, out var l) ? l.EnumerateArray() : [];

    public static int Zahl(JsonElement e, string name, int sonst = 0) => e.TryGetProperty(name, out var z) ? z.GetInt32() : sonst;

    /// <summary>Die Bilddatei Nummer <paramref name="nr"/>, leer, wenn sie außerhalb der GLB liegt.</summary>
    public ReadOnlySpan<byte> Bild(int nr)
    {
        if (!Json.GetProperty("images")[nr].TryGetProperty("bufferView", out var v)) return default;
        var sicht = Json.GetProperty("bufferViews")[v.GetInt32()];
        return _b.AsSpan(_daten + Zahl(sicht, "byteOffset"), sicht.GetProperty("byteLength").GetInt32());
    }

    /// <summary>Das Farbbild des Materials, dessen Name die Bedingung erfüllt.</summary>
    public byte[] Farbbild(Func<string, bool> material)
    {
        var m = Liste(Json, "materials").Single(x => material(x.GetProperty("name").GetString()!));
        var t = m.GetProperty("pbrMetallicRoughness").GetProperty("baseColorTexture").GetProperty("index").GetInt32();
        return Bild(Json.GetProperty("textures")[t].GetProperty("source").GetInt32()).ToArray();
    }

    /// <summary>Die Werte eines Zugriffs, dicht gepackt.</summary>
    public byte[] Werte(int zugriff)
    {
        var a = Json.GetProperty("accessors")[zugriff];
        var je = a.GetProperty("type").GetString() switch { "SCALAR" => 1, "VEC2" => 2, "VEC3" => 3, "VEC4" => 4, _ => 16 }
            * a.GetProperty("componentType").GetInt32() switch { 5120 or 5121 => 1, 5122 or 5123 => 2, _ => 4 };
        if (!a.TryGetProperty("bufferView", out var v)) return [];
        var sicht = Json.GetProperty("bufferViews")[v.GetInt32()];
        var ab = _daten + Zahl(sicht, "byteOffset") + Zahl(a, "byteOffset");
        var schritt = Zahl(sicht, "byteStride", je);
        var ziel = new byte[a.GetProperty("count").GetInt32() * je];
        for (var i = 0; i * je < ziel.Length; i++) _b.AsSpan(ab + i * schritt, je).CopyTo(ziel.AsSpan(i * je));
        return ziel;
    }
}
