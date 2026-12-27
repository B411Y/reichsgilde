using System.Numerics;

namespace Reichsgilde;

/// <summary>
/// Weicher Eigenschatten des Kopfhaars, einmal beim Aufbau gerechnet: Für jeden Punkt der Bänder steht fest, aus welchen Richtungen das Licht durch Haar und Kopf zu ihm
/// durchkommt. Der Bandshader fragt das je Lichtquelle ab. So liegt die Tiefe zwischen den Strähnen im Dunkeln und die abgewandte Seite im Schatten, ohne die Streifen, die
/// dünne Bänder aus einer Schattenkarte bekämen.
/// </summary>
internal sealed class HaarLicht
{
    internal const float Zelle = .006f;
    private const float Bandbreite = .0011f, Schwaechung = .55f, Schritt = .005f, Weg = .055f, KopfRand = .006f;
    private static readonly Vector3[] Richtungen = Kugel(26);

    private readonly Vector3 _unten;
    private readonly int _x, _y, _z;
    private readonly float[] _dichte;
    private readonly Vector4[] _wert;
    private readonly bool[] _da;

    /// <param name="kopf">Kapseln des Schädels, die kein Licht durchlassen.</param>
    internal HaarLicht(ReadOnlySpan<Vector4> punkte, ReadOnlySpan<HaarKapsel> kopf)
    {
        Vector3 min = new(float.MaxValue), max = new(float.MinValue);
        foreach (var p in punkte) { min = Vector3.Min(min, new(p.X, p.Y, p.Z)); max = Vector3.Max(max, new(p.X, p.Y, p.Z)); }
        _unten = min - new Vector3(2 * Zelle);
        var mass = (max - min) / Zelle;
        (_x, _y, _z) = ((int)mass.X + 5, (int)mass.Y + 5, (int)mass.Z + 5);
        if ((long)_x * _y * _z > 4_000_000) throw new InvalidDataException("Haar zu groß für das Raster");
        _dichte = new float[_x * _y * _z];
        _wert = new Vector4[_dichte.Length];
        _da = new bool[_dichte.Length];
        for (int i = 1; i < punkte.Length; i++)
        {
            if (i % 32 == 0) continue;
            Vector3 a = new(punkte[i - 1].X, punkte[i - 1].Y, punkte[i - 1].Z), b = new(punkte[i].X, punkte[i].Y, punkte[i].Z);
            _dichte[Nummer((a + b) / 2)] += Vector3.Distance(a, b) * Bandbreite / (Zelle * Zelle * Zelle) * Schwaechung;
        }
        for (int z = 0; z < _z; z++)
        for (int y = 0; y < _y; y++)
        for (int x = 0; x < _x; x++)
        {
            var p = Mitte(x, y, z);
            foreach (var k in kopf)
            {
                float r = k.Radius - KopfRand;
                if (Vector3.DistanceSquared(k.Lot(p), p) < r * r) { _dichte[Nummer(x, y, z)] = 400; break; }
            }
        }
    }

    private int Nummer(int x, int y, int z) => (z * _y + y) * _x + x;
    private Vector3 Mitte(int x, int y, int z) => _unten + new Vector3(x + .5f, y + .5f, z + .5f) * Zelle;

    private int Nummer(Vector3 p)
    {
        var q = (p - _unten) / Zelle;
        return Nummer(Math.Clamp((int)q.X, 0, _x - 1), Math.Clamp((int)q.Y, 0, _y - 1), Math.Clamp((int)q.Z, 0, _z - 1));
    }

    /// <summary>Durchlass als Mittelwert (W) und Richtung (XYZ): das Licht aus Richtung l kommt etwa zu W + XYZ · l an.</summary>
    internal Vector4 Durchlass(Vector3 p)
    {
        var q = (p - _unten) / Zelle - new Vector3(.5f);
        int x = Math.Clamp((int)q.X, 0, _x - 2), y = Math.Clamp((int)q.Y, 0, _y - 2), z = Math.Clamp((int)q.Z, 0, _z - 2);
        var t = Vector3.Clamp(q - new Vector3(x, y, z), Vector3.Zero, Vector3.One);
        Vector4 Reihe(int b, int c) => Vector4.Lerp(Wert(x, b, c), Wert(x + 1, b, c), t.X);
        return Vector4.Lerp(Vector4.Lerp(Reihe(y, z), Reihe(y + 1, z), t.Y), Vector4.Lerp(Reihe(y, z + 1), Reihe(y + 1, z + 1), t.Y), t.Z);
    }

    private Vector4 Wert(int x, int y, int z)
    {
        int nr = Nummer(x, y, z);
        if (_da[nr]) return _wert[nr];
        var mitte = Mitte(x, y, z);
        var summe = Vector4.Zero;
        foreach (var r in Richtungen)
        {
            float dicke = 0;
            for (float s = Schritt * .8f; s < Weg && dicke < 5; s += Schritt)
            {
                var q = (mitte + r * s - _unten) / Zelle;
                if (q.X < 0 || q.Y < 0 || q.Z < 0 || q.X >= _x || q.Y >= _y || q.Z >= _z) break;
                dicke += _dichte[Nummer((int)q.X, (int)q.Y, (int)q.Z)] * Schritt;
            }
            float durch = MathF.Exp(-dicke);
            summe += new Vector4(r * durch * 2, durch); // 2 statt 3: gedämpft, damit nichts überschwingt
        }
        _da[nr] = true;
        return _wert[nr] = summe / Richtungen.Length;
    }

    /// <summary>Ein ruhiger Farbton je Haarbüschel (0 bis 1), der sich über etwa einen Fingerbreit ändert. Benachbarte Strähnen teilen ihn.</summary>
    internal static float Gruppe(Vector3 p)
    {
        static float Wuerfel(int x, int y, int z)
        {
            uint h = (uint)(x * 73856093 ^ y * 19349663 ^ z * 83492791);
            h = (h ^ h >> 13) * 1274126177;
            return ((h ^ h >> 16) & 0xffff) / 65535f;
        }
        var q = p * 95 + new Vector3(500);
        int x = (int)q.X, y = (int)q.Y, z = (int)q.Z;
        var t = q - new Vector3(x, y, z);
        t = t * t * (new Vector3(3) - 2 * t);
        float Zeile(int b, int c) => float.Lerp(Wuerfel(x, b, c), Wuerfel(x + 1, b, c), t.X);
        return float.Lerp(float.Lerp(Zeile(y, z), Zeile(y + 1, z), t.Y), float.Lerp(Zeile(y, z + 1), Zeile(y + 1, z + 1), t.Y), t.Z);
    }

    private static Vector3[] Kugel(int zahl)
    {
        var aus = new Vector3[zahl];
        for (int i = 0; i < zahl; i++)
        {
            float y = 1 - (2 * i + 1f) / zahl, r = MathF.Sqrt(1 - y * y);
            var (s, c) = MathF.SinCos(i * 2.399963f);
            aus[i] = new(r * c, y, r * s);
        }
        return aus;
    }
}
