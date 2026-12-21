using Reichsgilde;
using System.Buffers.Binary;
using System.IO.Compression;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json;

static class HaarDecalTests
{
    // Verlustfreier Datenexport aus Blender, RGB8 ohne Zeilenfilter.
    // Rot ist die Deckung, Grün das flache Strähnenmuster.
    static (int Breite, byte[] Pixel) Maske(string pfad)
    {
        byte[] png = File.ReadAllBytes(pfad);
        int Zahl(int i) => BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(i));
        int n = Zahl(16);
        Pruefe.Wahr(n == 384 && Zahl(20) == n && png[24] == 8 && png[25] == 2 && png[28] == 0, pfad);
        using var idat = new MemoryStream();
        for (int i = 8; i < png.Length; i += Zahl(i) + 12)
            if (png.AsSpan(i + 4, 4).SequenceEqual("IDAT"u8)) idat.Write(png, i + 8, Zahl(i));
        idat.Position = 0;
        using var daten = new ZLibStream(idat, CompressionMode.Decompress);
        var pixel = new byte[n*n*3];
        for (int y = 0; y < n; y++)
        {
            Pruefe.Gleich(0, daten.ReadByte());
            daten.ReadExactly(pixel.AsSpan(y*n*3, n*3));
        }
        Pruefe.Wahr(pixel.Where((_, j) => j % 3 == 0).Any(r => r == 0), pfad + " ohne freien Hautbereich");
        return (n, pixel);
    }

    static void Pruefen(string gruppe)
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !Directory.Exists(Path.Combine(d.FullName, "game/daten"))) d = d.Parent;
        var spiel = Path.Combine(d!.FullName, "game");
        using var k = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(spiel, "daten/haar_frisuren.json")));
        int paare = 0;
        foreach (var kopf in k.RootElement.GetProperty("koepfe").EnumerateObject())
        {
            if (!kopf.Name.StartsWith(gruppe + "_")) continue;
            var eintrag = kopf.Value;
            var ordner = Path.Combine(spiel, eintrag.GetProperty("ordner").GetString()![6..]);
            byte[] Roh(string name) => HaarAnpassung.Entpacken(File.ReadAllBytes(Path.Combine(ordner, name + ".gz")));
            var netz = Roh(eintrag.GetProperty("skalp").GetString()!);
            int nv = BitConverter.ToInt32(netz), nt = BitConverter.ToInt32(netz, 4);
            var uv = MemoryMarshal.Cast<byte, Vector2>(netz.AsSpan(20 + 12*(nv+nt), 8*nv));
            foreach (var form in eintrag.GetProperty("unterkante").EnumerateObject())
            {
                var tfx = Roh(form.Name + ".tfx");
                var anker = MemoryMarshal.Cast<byte, Vector4>(HaarAnpassung.Einpassen(tfx, netz));
                var (n, pixel) = Maske(Path.Combine(ordner, form.Name + ".png"));
                for (int i = 0; i < anker.Length; i += 2)
                {
                    var a = anker[i];
                    var w = anker[i+1];
                    var q = (uv[(int)a.X]*(1-w.X-w.Y) + uv[(int)a.Y]*w.X + uv[(int)a.Z]*w.Y)*n - new Vector2(.5f);
                    int x = (int)MathF.Floor(q.X), y = (int)MathF.Floor(q.Y);
                    float Rot(int dx, int dy) => pixel[3*((y+dy)*n+x+dx)];
                    float oben = Rot(0,0)*(1+x-q.X) + Rot(1,0)*(q.X-x);
                    float unten = Rot(0,1)*(1+x-q.X) + Rot(1,1)*(q.X-x);
                    if (!(oben*(1+y-q.Y) + unten*(q.Y-y) >= 254))
                        throw new Exception($"{kopf.Name} {form.Name} ohne Decal an Wurzel {i/2}");
                }
                paare++;
            }
        }
        Pruefe.Gleich(gruppe == "zwerg" ? 76 : 80, paare);
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        foreach (var volk in new[] { "mensch", "elb", "halbling", "zwerg" })
            yield return ("Kopfhaut-Decal an jeder eingepassten Haarwurzel – " + volk, () => Pruefen(volk));
    }
}