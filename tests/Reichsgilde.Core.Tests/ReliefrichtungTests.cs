using System.Buffers.Binary;
using System.IO.Compression;
using System.Numerics;
using System.Text;

/// <summary>
/// Relief richtig herum (29.12.2026, Regel in docs/architektur/darstellung.md): Tangenten und Grünkanal aller Modelle mit Normalkarte. Was noch falsch ist, steht mit Grund in
/// <c>tools/modelle/relief/offen.csv</c>. WebP und JPEG kann der Test nicht lesen: Deren Messwert steht mit Prüfsumme in <c>gruen_belege.csv</c>
/// (<c>python tools/modelle/relief/pruefen.py --belege</c>); eine neue oder geänderte Karte ohne Beleg fällt auf.
/// </summary>
static class ReliefrichtungTests
{
    static readonly string Assets = Path.Combine(Figurendateien.Spielordner(), "assets");

    static string[][] Tafel(string datei) => File.ReadAllLines(Path.Combine(Assets, "..", "..", "tools", "modelle", "relief", datei)).Skip(1).Where(z => z != "")
        .Select(z => z.Split(',', 4)).ToArray();

    static readonly Lazy<List<(string Datei, FigurenGlb Glb)>> Modelle = new(() => Directory.EnumerateFiles(Assets, "*.glb", SearchOption.AllDirectories)
        .Select(p => (Datei: Figurendateien.Kurz(Assets, p), Pfad: p)).Where(p => !p.Datei.StartsWith("privat/") && Reliefrichtung.HatNormalkarte(FigurenGlb.Verzeichnis(p.Pfad)))
        .OrderBy(p => p.Datei, StringComparer.Ordinal).Select(p => (p.Datei, new FigurenGlb(File.ReadAllBytes(p.Pfad)))).ToList());

    /// <summary>Vergleicht die gefundenen Fehler einer Art mit der offenen Liste, in beide Richtungen.</summary>
    static void Abgleich(string art, Dictionary<string, string> befunde)
    {
        var offen = Tafel("offen.csv").Where(z => z[1] == art).Select(z => z[0]).ToHashSet();
        var neu = befunde.Where(b => !offen.Contains(b.Key)).Select(b => b.Key + ": " + b.Value).ToList();
        Pruefe.Wahr(neu.Count == 0, "Relief verkehrt herum: " + string.Join("; ", neu));
        var erledigt = offen.Where(d => !befunde.ContainsKey(d)).ToList();
        Pruefe.Wahr(erledigt.Count == 0, "stimmt inzwischen, Zeile in tools/modelle/relief/offen.csv löschen: " + string.Join("; ", erledigt));
    }

    static void TangentenPruefen()
    {
        Pruefe.Wahr(Modelle.Value.Count > 100, $"nur {Modelle.Value.Count} Modelle mit Normalkarte gefunden");
        Abgleich("tangente", Modelle.Value.Select(m => (m.Datei, Wert: Reliefrichtung.Tangenten(m.Glb))).Where(m => m.Wert >= Reliefrichtung.FalschAb)
            .ToDictionary(m => m.Datei, m => $"Bitangente auf {m.Wert:P0} der Fläche nach unten"));
    }

    static void GruenPruefen()
    {
        var belege = Tafel("gruen_belege.csv").GroupBy(z => z[2]).ToDictionary(z => z.Key, z => double.Parse(z.First()[3], System.Globalization.CultureInfo.InvariantCulture));
        var werte = new Dictionary<string, double>();
        var befunde = new Dictionary<string, string>();
        foreach (var (datei, glb) in Modelle.Value)
            foreach (var (name, daten, umgekehrt) in Reliefrichtung.Karten(glb, Path.Combine(Assets, datei)))
            {
                var summe = Reliefrichtung.Summe(daten);
                if (!werte.TryGetValue(summe, out var wert))
                {
                    if (Reliefrichtung.IstPng(daten)) wert = Reliefrichtung.Gruenwert(daten);
                    else if (!belege.TryGetValue(summe, out wert))
                        Pruefe.Wahr(false, $"{datei}, {name}: kein PNG und kein Messwert, bitte python tools/modelle/relief/pruefen.py --belege laufen lassen");
                    werte[summe] = wert;
                }
                if ((umgekehrt ? -wert : wert) < Reliefrichtung.GruenAb) befunde[datei] = $"{name}, Grünkanal nach unten (Wirbelprobe {(umgekehrt ? -wert : wert):0.00})";
            }
        Abgleich("gruen", befunde);
    }

    /// <summary>Platte mit erhabener Halbkugel und Mulde. Mit w = 1 richtig; gespiegelte UV dreht Tangente und w mit.</summary>
    static double Platte(float w, bool gespiegelt)
    {
        Vector3[] ort = [new(-1, 0.5f, 0), new(1, 0.5f, 0), new(1, -0.5f, 0), new(-1, -0.5f, 0)];
        Vector2[] uv = [new(0, 0), new(1, 0), new(1, 1), new(0, 1)];
        if (gespiegelt) uv = uv.Select(u => new Vector2(1 - u.X, u.Y)).ToArray();
        var t = gespiegelt ? new Vector4(-1, 0, 0, -w) : new Vector4(1, 0, 0, w);
        return Reliefrichtung.BitangenteFalsch(ort, Enumerable.Repeat(Vector3.UnitZ, 4).ToArray(), Enumerable.Repeat(t, 4).ToArray(), uv, [0, 3, 2, 0, 2, 1]);
    }

    /// <summary>Die Karte der Platte als PNG, richtig (Grün nach oben) oder verkehrt.</summary>
    static byte[] Karte(bool gruenHoch)
    {
        const int s = 128;
        using var roh = new MemoryStream();
        for (var y = 0; y < s; y++)
        {
            roh.WriteByte(0);
            for (var x = 0; x < 2 * s; x++)
            {
                double dx = (x % s + 0.5 - s / 2.0) / (s * 0.36), dy = -(y + 0.5 - s / 2.0) / (s * 0.36), r = dx * dx + dy * dy, zeichen = x < s ? 1 : -1;
                var (nx, ny, nz) = r < 0.97 ? (zeichen * dx, zeichen * dy, Math.Sqrt(1 - r)) : (0, 0, 1);
                foreach (var k in new[] { nx, gruenHoch ? ny : -ny, nz }) roh.WriteByte((byte)Math.Clamp(k * 127.5 + 128, 0, 255));
            }
        }
        using var gepackt = new MemoryStream();
        using (var z = new ZLibStream(gepackt, CompressionLevel.Fastest, true)) z.Write(roh.ToArray());
        using var png = new MemoryStream();
        png.Write([0x89, (byte)'P', (byte)'N', (byte)'G', 13, 10, 26, 10]);
        void Block(string art, byte[] inhalt)
        {
            var zahl = new byte[4];
            BinaryPrimitives.WriteInt32BigEndian(zahl, inhalt.Length);
            png.Write(zahl);
            png.Write(Encoding.ASCII.GetBytes(art));
            png.Write(inhalt);
            png.Write(new byte[4]);   // Prüfsumme liest der Test nicht
        }
        var kopf = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(kopf, 2 * s);
        BinaryPrimitives.WriteInt32BigEndian(kopf.AsSpan(4), s);
        (kopf[8], kopf[9]) = (8, 2);
        Block("IHDR", kopf);
        Block("IDAT", gepackt.ToArray());
        Block("IEND", []);
        return png.ToArray();
    }

    public static IEnumerable<(string, Action)> Alle()
    {
        yield return ("Relief – der Testkörper wird gemeldet, wenn er falsch gebaut ist, und sonst nicht", () =>
        {
            foreach (var gespiegelt in new[] { false, true })
            {
                Pruefe.Wahr(Platte(1, gespiegelt) == 0, $"richtige Tangente gemeldet (gespiegelt {gespiegelt})");
                Pruefe.Wahr(Platte(-1, gespiegelt) > 0.99, $"verkehrte Tangente nicht gemeldet (gespiegelt {gespiegelt})");
            }
            var (richtig, verkehrt) = (Reliefrichtung.Gruenwert(Karte(true)), Reliefrichtung.Gruenwert(Karte(false)));
            Pruefe.Wahr(richtig > 0.3, $"richtige Karte: Wirbelprobe {richtig:0.00}");
            Pruefe.Wahr(verkehrt < Reliefrichtung.GruenAb, $"verkehrte Karte nicht gemeldet: Wirbelprobe {verkehrt:0.00}");
        });
        yield return ("Relief – Tangenten aller Modelle zeigen richtig herum, bis auf die offene Liste", TangentenPruefen);
        yield return ("Relief – Grünkanal aller Normalkarten zeigt nach oben, bis auf die offene Liste", GruenPruefen);
    }
}
