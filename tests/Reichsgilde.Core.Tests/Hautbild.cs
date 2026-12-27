using System.Buffers.Binary;
using System.IO.Compression;

/// <summary>
/// Helligkeit eines Bildes aus einer Figurendatei, ohne Bildbibliothek: PNG (8 Bit RGB oder RGBA, ohne Verschachtelung) und einfaches JPEG (Baseline, nur der
/// Helligkeitskanal). Mehr kommt in den Kopfhäuten nicht vor; alles andere meldet einen Fehler.
/// </summary>
sealed record Hautbild(int Breite, int Hoehe, float[] Hell)
{
    public static Hautbild Lesen(byte[] datei) => datei is [0x89, (byte)'P', ..] ? Png(datei) : datei is [0xFF, 0xD8, ..] ? new Jpeg(datei).Lesen()
        : throw new InvalidDataException("weder PNG noch JPEG");

    /// <summary>Feine Zeichnung im mittleren Viertel des Bildes (Gesicht, ohne Halsrand): leicht geglättet minus stark geglättet. Farbton und weiche Übergänge fallen dabei heraus.</summary>
    public float[] FeineZeichnung()
    {
        if (Breite != Hoehe) throw new InvalidDataException($"Kopfhaut {Breite} x {Hoehe} ist nicht quadratisch");
        int von = Breite * 500 / 2048, bis = Breite * 1500 / 2048;
        var fein = Geglaettet(1);
        var grob = Geglaettet(12);
        var z = new float[(bis - von) * (bis - von)];
        for (var y = von; y < bis; y++)
            for (var x = von; x < bis; x++) z[(y - von) * (bis - von) + x - von] = fein[y * Breite + x] - grob[y * Breite + x];
        return z;
    }

    /// <summary>Mittel über ein Quadrat mit dem Radius <paramref name="r"/>, zweimal hintereinander.</summary>
    private float[] Geglaettet(int r)
    {
        var a = Hell;
        for (var lauf = 0; lauf < 2; lauf++)
        {
            var quer = new float[a.Length];
            for (var y = 0; y < Hoehe; y++)
            {
                double s = 0;
                for (var x = -r; x < Breite; x++)
                {
                    if (x + r < Breite) s += a[y * Breite + x + r];
                    if (x - r - 1 >= 0) s -= a[y * Breite + x - r - 1];
                    if (x >= 0) quer[y * Breite + x] = (float)(s / (Math.Min(Breite - 1, x + r) - Math.Max(0, x - r) + 1));
                }
            }
            var summe = new double[Breite];
            var hoch = new float[a.Length];
            for (var y = -r; y < Hoehe; y++)
            {
                var n = Math.Min(Hoehe - 1, y + r) - Math.Max(0, y - r) + 1;
                for (var x = 0; x < Breite; x++)
                {
                    if (y + r < Hoehe) summe[x] += quer[(y + r) * Breite + x];
                    if (y - r - 1 >= 0) summe[x] -= quer[(y - r - 1) * Breite + x];
                    if (y >= 0) hoch[y * Breite + x] = (float)(summe[x] / n);
                }
            }
            a = hoch;
        }
        return a;
    }

    /// <summary>Ähnlichkeit zweier Zeichnungen (Korrelation, 1 = dieselbe) und wie kräftig die erste im Vergleich zur zweiten ist (1 = gleich kräftig).</summary>
    public static (double Aehnlich, double Kraft) Vergleich(float[] a, float[] b)
    {
        if (a.Length != b.Length) throw new InvalidDataException("Die beiden Häute sind verschieden groß");
        double sa = 0, sb = 0, aa = 0, bb = 0, ab = 0;
        for (var i = 0; i < a.Length; i++) { sa += a[i]; sb += b[i]; aa += (double)a[i] * a[i]; bb += (double)b[i] * b[i]; ab += (double)a[i] * b[i]; }
        var n = a.Length;
        var (va, vb) = (aa - sa * sa / n, bb - sb * sb / n);
        return va <= 0 || vb <= 0 ? (0, 0) : ((ab - sa * sb / n) / Math.Sqrt(va * vb), Math.Sqrt(va / vb));
    }

    private static Hautbild Png(byte[] b)
    {
        int Zahl(int i) => BinaryPrimitives.ReadInt32BigEndian(b.AsSpan(i));
        var (breite, hoehe, je) = (Zahl(16), Zahl(20), b[25] switch { 2 => 3, 6 => 4, _ => 0 });
        if (b[24] != 8 || je == 0 || b[28] != 0) throw new InvalidDataException($"PNG mit Tiefe {b[24]}, Farbtyp {b[25]}, Verschachtelung {b[28]}");
        using var gepackt = new MemoryStream();
        for (var i = 8; i < b.Length; i += 12 + Zahl(i))
            if (b.AsSpan(i + 4, 4).SequenceEqual("IDAT"u8)) gepackt.Write(b, i + 8, Zahl(i));
        gepackt.Position = 0;
        using var strom = new ZLibStream(gepackt, CompressionMode.Decompress);
        var (vor, zeile, hell) = (new byte[breite * je], new byte[breite * je], new float[breite * hoehe]);
        for (var y = 0; y < hoehe; y++)
        {
            var filter = strom.ReadByte();
            strom.ReadExactly(zeile);
            for (var x = 0; x < zeile.Length; x++)
            {
                int links = x < je ? 0 : zeile[x - je], oben = vor[x], schraeg = x < je ? 0 : vor[x - je];
                zeile[x] += (byte)(filter switch { 0 => 0, 1 => links, 2 => oben, 3 => (links + oben) / 2, 4 => Paeth(links, oben, schraeg), _ => throw new InvalidDataException("PNG-Filter " + filter) });
            }
            for (var x = 0; x < breite; x++) hell[y * breite + x] = 0.299f * zeile[x * je] + 0.587f * zeile[x * je + 1] + 0.114f * zeile[x * je + 2];
            (vor, zeile) = (zeile, vor);
        }
        return new(breite, hoehe, hell);

        static int Paeth(int a, int b, int c)
        {
            int pa = Math.Abs(b - c), pb = Math.Abs(a - c), pc = Math.Abs(a + b - 2 * c);
            return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
        }
    }

    /// <summary>Baseline-JPEG. Die Farbkanäle werden nur überlesen.</summary>
    private sealed class Jpeg(byte[] b)
    {
        private readonly int[][] _mengen = new int[4][];
        private readonly (byte Laenge, byte Wert)[][] _tafeln = new (byte, byte)[32][];
        private static readonly byte[] Reihe =
        [
            0, 1, 8, 16, 9, 2, 3, 10, 17, 24, 32, 25, 18, 11, 4, 5, 12, 19, 26, 33, 40, 48, 41, 34, 27, 20, 13, 6, 7, 14, 21, 28,
            35, 42, 49, 56, 57, 50, 43, 36, 29, 22, 15, 23, 30, 37, 44, 51, 58, 59, 52, 45, 38, 31, 39, 46, 53, 60, 61, 54, 47, 55, 62, 63,
        ];
        private static readonly float[] Welle = Enumerable.Range(0, 64).Select(i => (float)((i % 8 == 0 ? Math.Sqrt(0.125) : 0.5) * Math.Cos((2 * (i / 8) + 1) * (i % 8) * Math.PI / 16))).ToArray();
        private int _ort, _bits;
        private uint _puffer;

        private int Wort(int i) => b[i] << 8 | b[i + 1];

        public Hautbild Lesen()
        {
            int breite = 0, hoehe = 0, neustart = 0;
            (int Id, int H, int V, int Menge, int Gleich, int Wechsel, int Letzter)[] kanal = [];
            for (var i = 2; ; i += 2 + Wort(i + 2))
            {
                if (b[i] != 0xFF) throw new InvalidDataException("JPEG-Marke fehlt");
                var (marke, ende) = (b[i + 1], i + 2 + Wort(i + 2));
                switch (marke)
                {
                    case 0xDB:
                        for (var k = i + 4; k < ende; k += 65)
                        {
                            if (b[k] > 3) throw new InvalidDataException("JPEG mit 16-Bit-Tafel");
                            _mengen[b[k]] = b.AsSpan(k + 1, 64).ToArray().Select(x => (int)x).ToArray();
                        }
                        break;
                    case 0xC4:
                        for (var k = i + 4; k < ende;)
                        {
                            var tafel = new (byte, byte)[65536];
                            int wert = k + 17, code = 0;
                            for (var laenge = 1; laenge <= 16; laenge++, code <<= 1)
                                for (var n = 0; n < b[k + laenge]; n++, code++, wert++) Array.Fill(tafel, ((byte)laenge, b[wert]), code << 16 - laenge, 1 << 16 - laenge);
                            _tafeln[b[k]] = tafel;
                            k = wert;
                        }
                        break;
                    case 0xC0:
                        (hoehe, breite) = (Wort(i + 5), Wort(i + 7));
                        kanal = Enumerable.Range(0, b[i + 9]).Select(k => i + 10 + 3 * k).Select(k => ((int)b[k], b[k + 1] >> 4, b[k + 1] & 15, (int)b[k + 2], 0, 0, 0)).ToArray();
                        break;
                    case > 0xC0 and <= 0xCF and not 0xC4 and not 0xC8 and not 0xCC: throw new InvalidDataException("nur einfaches JPEG (Baseline)");
                    case 0xDD: neustart = Wort(i + 4); break;
                    case 0xDA:
                        if (b[i + 4] != kanal.Length) throw new InvalidDataException("JPEG in mehreren Durchgängen");
                        for (var k = 0; k < kanal.Length; k++) (kanal[k].Gleich, kanal[k].Wechsel) = (b[i + 6 + 2 * k] >> 4, 16 + (b[i + 6 + 2 * k] & 15));
                        _ort = ende;
                        break;
                }
                if (marke == 0xDA) break;
            }
            // Einziger Kanal oder Helligkeit in voller Auflösung, die Farben höchstens gröber.
            var (h, v) = (kanal[0].H, kanal[0].V);
            if (kanal.Any(k => k.H > h || k.V > v)) throw new InvalidDataException("Helligkeit im JPEG verkleinert");
            var (spalten, zeilen) = ((breite + 8 * h - 1) / (8 * h), (hoehe + 8 * v - 1) / (8 * v));
            var hell = new float[breite * hoehe];
            var block = new float[64];
            for (var m = 0; m < spalten * zeilen; m++)
            {
                if (neustart > 0 && m > 0 && m % neustart == 0)
                {
                    (_bits, _puffer) = (0, 0);
                    while (!(b[_ort] == 0xFF && b[_ort + 1] is >= 0xD0 and <= 0xD7)) _ort++;
                    _ort += 2;
                    for (var k = 0; k < kanal.Length; k++) kanal[k].Letzter = 0;
                }
                for (var k = 0; k < kanal.Length; k++)
                    for (var t = 0; t < kanal[k].H * kanal[k].V; t++)
                    {
                        Block(ref kanal[k].Letzter, _tafeln[kanal[k].Gleich], _tafeln[kanal[k].Wechsel], _mengen[kanal[k].Menge], block);
                        if (k == 0) Zeichnen(block, hell, breite, hoehe, (m % spalten * h + t % h) * 8, (m / spalten * v + t / h) * 8);
                    }
            }
            return new(breite, hoehe, hell);
        }

        private void Fuellen()
        {
            while (_bits <= 16)
            {
                var c = _ort < b.Length ? b[_ort] : (byte)0;
                if (c == 0xFF && _ort + 1 < b.Length && b[_ort + 1] != 0) c = 0; // Marke: mit Nullen auffüllen, nicht weiterlesen
                else _ort += c == 0xFF ? 2 : 1;
                _puffer |= (uint)c << 24 - _bits;
                _bits += 8;
            }
        }

        private int Zeichen((byte Laenge, byte Wert)[] tafel)
        {
            Fuellen();
            var (laenge, wert) = tafel[_puffer >> 16];
            if (laenge == 0) throw new InvalidDataException("JPEG beschädigt");
            (_puffer, _bits) = (_puffer << laenge, _bits - laenge);
            return wert;
        }

        private int Zahl(int n)
        {
            if (n == 0) return 0;
            Fuellen();
            var w = (int)(_puffer >> 32 - n);
            (_puffer, _bits) = (_puffer << n, _bits - n);
            return w < 1 << n - 1 ? w - (1 << n) + 1 : w;
        }

        private void Block(ref int letzter, (byte, byte)[] gleich, (byte, byte)[] wechsel, int[] menge, float[] ziel)
        {
            Array.Clear(ziel);
            letzter += Zahl(Zeichen(gleich));
            ziel[0] = letzter * menge[0];
            for (var i = 1; i < 64; i++)
            {
                var z = Zeichen(wechsel);
                if (z == 0) break;
                i += z >> 4;
                if ((z & 15) != 0) ziel[Reihe[i]] = Zahl(z & 15) * menge[i];
            }
        }

        private static void Zeichnen(float[] block, float[] hell, int breite, int hoehe, int x0, int y0)
        {
            Span<float> mitte = stackalloc float[64];
            for (var y = 0; y < 8; y++)
                for (var x = 0; x < 8; x++)
                {
                    float s = 0;
                    for (var u = 0; u < 8; u++) s += block[y * 8 + u] * Welle[x * 8 + u];
                    mitte[y * 8 + x] = s;
                }
            for (var y = 0; y < 8 && y0 + y < hoehe; y++)
                for (var x = 0; x < 8 && x0 + x < breite; x++)
                {
                    float s = 128;
                    for (var u = 0; u < 8; u++) s += mitte[u * 8 + x] * Welle[y * 8 + u];
                    hell[(y0 + y) * breite + x0 + x] = Math.Clamp(s, 0, 255);
                }
        }
    }
}
