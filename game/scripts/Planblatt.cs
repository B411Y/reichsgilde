using System.Numerics;

namespace Reichsgilde;

/// <summary>Eine Handfarbe zum Malnehmen: 1 lässt das Pergament, wie es ist.</summary>
public readonly record struct Planfarbe(float R, float G, float B);

/// <summary>
/// Ein Blatt, auf das mit Feder und Handfarbe gezeichnet wird, ganz ohne Godot und Grafikkarte (Tests <c>StadtplanTests.cs</c>).
/// Heraus kommt ein Bild zum Malnehmen: Weiß ist blankes Pergament, dessen Bild der Shader darunterlegt (<c>wuerfelplan.gdshader</c>).
///
/// Zwei Lagen: Tinte (nur Deckung, Striche übereinander werden nicht dunkler) und Farbe (dünn lasiert). Alles, was gezeichnet wird, läuft durch dasselbe leichte
/// Zittern (<see cref="Hand"/>): Striche sind nie schnurgerade und treffen sich trotzdem an den Ecken. Der Zufall ist ein fester Streuwert, gleiche Karte, gleiches Bild.
/// </summary>
public sealed class Planblatt
{
    public int Breite { get; }
    public int Hoehe { get; }

    /// <summary>Wie weit die Hand zittert: 1 wie gezeichnet, 0 mit dem Lineal.</summary>
    public float Zittern { get; set; } = 1;

    private byte[] _tinte;
    private byte[] _farbe; // je Punkt drei
    private float[] _maske = new float[1 << 16];

    public Planblatt(int breite, int hoehe)
    {
        (Breite, Hoehe) = (breite, hoehe);
        _tinte = new byte[breite * hoehe];
        _farbe = new byte[breite * hoehe * 3];
        Array.Fill(_farbe, (byte)255);
    }

    /// <summary>Gibt die Bildpunkte frei; gemalt werden kann danach nicht mehr.</summary>
    public void Freigeben() => (_tinte, _farbe, _maske) = (Array.Empty<byte>(), Array.Empty<byte>(), Array.Empty<float>());

    // ── Streuwerte ───────────────────────────────────────────────────────────

    /// <summary>Ein fester Streuwert von 0 bis 1 zu zwei ganzen Zahlen.</summary>
    public static float Streu(int x, int y, int saat = 0)
    {
        unchecked
        {
            var h = (uint)(x * 374761393 + y * 668265263 + saat * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777215f;
        }
    }

    /// <summary>Weiches Rauschen von 0 bis 1.</summary>
    public static float Rauschen(float x, float y, int saat)
    {
        var (xi, yi) = ((int)MathF.Floor(x), (int)MathF.Floor(y));
        var (fx, fy) = (x - xi, y - yi);
        (fx, fy) = (fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy));
        var oben = Streu(xi, yi, saat) * (1 - fx) + Streu(xi + 1, yi, saat) * fx;
        var unten = Streu(xi, yi + 1, saat) * (1 - fx) + Streu(xi + 1, yi + 1, saat) * fx;
        return oben * (1 - fy) + unten * fy;
    }

    /// <summary>Wohin die Hand einen gemeinten Punkt wirklich setzt: ein weites Schwanken und ein feines Zittern, für alles auf dem Blatt dasselbe.</summary>
    private Vector2 Hand(Vector2 p)
    {
        if (Zittern <= 0) return p;
        var weit = new Vector2(Rauschen(p.X / 71, p.Y / 71, 11) - 0.5f, Rauschen(p.X / 71, p.Y / 71, 12) - 0.5f) * 5.5f;
        var fein = new Vector2(Rauschen(p.X / 15, p.Y / 15, 13) - 0.5f, Rauschen(p.X / 15, p.Y / 15, 14) - 0.5f) * 1.9f;
        return p + (weit + fein) * Zittern;
    }

    /// <summary>Teilt die Linie in kurze Stücke, damit sie dem Zittern folgen kann.</summary>
    private List<Vector2> Fein(IReadOnlyList<Vector2> punkte, bool geschlossen, float schritt)
    {
        var aus = new List<Vector2>(punkte.Count * 2) { Hand(punkte[0]) };
        for (var i = 1; i < punkte.Count + (geschlossen ? 1 : 0); i++)
        {
            var (a, b) = (punkte[i - 1], punkte[i % punkte.Count]);
            var teile = Math.Max(1, (int)MathF.Ceiling((b - a).Length() / schritt));
            for (var k = 1; k <= teile; k++) aus.Add(Hand(Vector2.Lerp(a, b, k / (float)teile)));
        }
        return aus;
    }

    // ── Feder ────────────────────────────────────────────────────────────────

    /// <summary>
    /// Ein Federstrich durch die Punkte. Der Druck schwankt leicht, an den Enden wird der Strich dünner (<paramref name="auslauf"/>: so viele Bildpunkte).
    /// <paramref name="deckung"/>: wie schwarz die Tinte steht, 0 bis 1.
    /// </summary>
    public void Strich(IReadOnlyList<Vector2> punkte, float breite, float deckung = 1, bool geschlossen = false, float auslauf = 7)
    {
        if (punkte.Count < 2) return;
        var linie = Fein(punkte, geschlossen, 6);
        var laenge = 0f;
        for (var i = 1; i < linie.Count; i++) laenge += (linie[i] - linie[i - 1]).Length();
        if (laenge < 0.5f) return;
        var saat = (int)(punkte[0].X * 7 + punkte[0].Y * 13);
        var (bei, r0) = (0f, Radius(0));
        for (var i = 1; i < linie.Count; i++)
        {
            bei += (linie[i] - linie[i - 1]).Length();
            var r1 = Radius(bei);
            Kapsel(linie[i - 1], linie[i], r0, r1, deckung);
            r0 = r1;
        }

        float Radius(float s)
        {
            var druck = 0.78f + 0.44f * Rauschen(s / 23, saat * 0.37f, 21);
            var ende = geschlossen || auslauf <= 0 ? 1 : 0.45f + 0.55f * Math.Min(1, Math.Min(s, laenge - s) / Math.Min(auslauf, laenge / 2));
            return breite / 2 * druck * ende;
        }
    }

    public void Strich(Vector2 a, Vector2 b, float breite, float deckung = 1, float auslauf = 7) => Strich(new[] { a, b }, breite, deckung, false, auslauf);

    /// <summary>Gestrichelte Linie; <paramref name="strich"/> und <paramref name="luecke"/> in Bildpunkten.</summary>
    public void Gestrichelt(IReadOnlyList<Vector2> punkte, float breite, float strich, float luecke, float deckung = 1)
    {
        var stueck = new List<Vector2>();
        var (rest, zieht) = (strich, true);
        for (var i = 1; i < punkte.Count; i++)
        {
            var (a, b) = (punkte[i - 1], punkte[i]);
            var laenge = (b - a).Length();
            if (zieht && stueck.Count == 0) stueck.Add(a);
            var bei = 0f;
            while (laenge - bei > rest)
            {
                bei += rest;
                var p = Vector2.Lerp(a, b, bei / laenge);
                if (zieht) { stueck.Add(p); Strich(stueck, breite, deckung, false, 3); stueck.Clear(); }
                else stueck.Add(p);
                zieht = !zieht;
                rest = (zieht ? strich : luecke) * (0.8f + 0.4f * Streu((int)p.X, (int)p.Y, 31));
            }
            rest -= laenge - bei;
            if (zieht) stueck.Add(b);
        }
        if (zieht && stueck.Count > 1) Strich(stueck, breite, deckung, false, 3);
    }

    /// <summary>Ein Stück Strich mit runden Enden; die Tinte wird übereinander nicht dunkler.</summary>
    private void Kapsel(Vector2 a, Vector2 b, float ra, float rb, float deckung)
    {
        var rand = Math.Max(ra, rb) + 1;
        var (x0, x1) = (Math.Max(0, (int)(Math.Min(a.X, b.X) - rand)), Math.Min(Breite - 1, (int)(Math.Max(a.X, b.X) + rand)));
        var (y0, y1) = (Math.Max(0, (int)(Math.Min(a.Y, b.Y) - rand)), Math.Min(Hoehe - 1, (int)(Math.Max(a.Y, b.Y) + rand)));
        var d = b - a;
        var quadrat = Math.Max(d.LengthSquared(), 1e-6f);
        for (var y = y0; y <= y1; y++)
            for (var x = x0; x <= x1; x++)
            {
                var p = new Vector2(x + 0.5f, y + 0.5f) - a;
                var t = Math.Clamp(Vector2.Dot(p, d) / quadrat, 0, 1);
                var frei = ra + (rb - ra) * t - (p - d * t).Length() + 0.5f;
                if (frei <= 0) continue;
                var w = (byte)(Math.Min(frei, 1) * deckung * 255);
                ref var ziel = ref _tinte[y * Breite + x];
                if (w > ziel) ziel = w;
            }
    }

    // ── Flächen ──────────────────────────────────────────────────────────────

    /// <summary>Das Rechteck, in dem <see cref="_maske"/> gerade die Deckung eines Vielecks trägt.</summary>
    private readonly record struct Kasten(int X, int Y, int B, int H);

    /// <summary>
    /// Rechnet die Deckung eines Vielecks (auch aus mehreren Umrissen mit Löchern, wie bei Buchstaben) genau aus der Fläche je Bildpunkt; das Ergebnis steht in <see cref="_maske"/>.
    /// Jede Kante trägt ihren Anteil in ihre Zeilen ein, aufsummiert von links ergibt das die Deckung.
    /// </summary>
    private Kasten? Maske(IEnumerable<IReadOnlyList<Vector2>> umrisse, bool zittert = true, Vector2 versatz = default)
    {
        var kanten = umrisse.Where(u => u.Count > 2).Select(u => (zittert ? Fein(u, true, 9) : u.Append(u[0]).ToList()).Select(p => p + versatz).ToList()).ToList();
        if (kanten.Count == 0) return null;
        var x0 = Math.Max(0, (int)MathF.Floor(kanten.Min(u => u.Min(p => p.X))));
        var y0 = Math.Max(0, (int)MathF.Floor(kanten.Min(u => u.Min(p => p.Y))));
        var b = Math.Min(Breite, (int)MathF.Ceiling(kanten.Max(u => u.Max(p => p.X)))) - x0;
        var h = Math.Min(Hoehe, (int)MathF.Ceiling(kanten.Max(u => u.Max(p => p.Y)))) - y0;
        if (b <= 0 || h <= 0) return null;
        var zeile = b + 2;
        if (_maske.Length < zeile * h) _maske = new float[zeile * h];
        Array.Clear(_maske, 0, zeile * h);
        foreach (var u in kanten)
            for (var i = 1; i < u.Count; i++) Kante(u[i - 1] - new Vector2(x0, y0), u[i] - new Vector2(x0, y0), b, h, zeile);
        for (var y = 0; y < h; y++)
        {
            var summe = 0f;
            for (var x = 0; x < b; x++)
            {
                summe += _maske[y * zeile + x];
                _maske[y * zeile + x] = Math.Min(Math.Abs(summe), 1);
            }
        }
        return new Kasten(x0, y0, b, h);
    }

    private void Kante(Vector2 a, Vector2 e, int b, int h, int zeile)
    {
        if (a.Y == e.Y) return;
        var richtung = 1f;
        if (a.Y > e.Y) (a, e, richtung) = (e, a, -1);
        var steigung = (e.X - a.X) / (e.Y - a.Y);
        var x = a.Y < 0 ? a.X - a.Y * steigung : a.X;
        for (var y = Math.Max(0, (int)a.Y); y < Math.Min(h, (int)MathF.Ceiling(e.Y)); y++)
        {
            var dy = Math.Min(y + 1, e.Y) - Math.Max(y, a.Y);
            var weiter = x + steigung * dy;
            var d = dy * richtung;
            var (l, r) = (Math.Clamp(Math.Min(x, weiter), 0, b), Math.Clamp(Math.Max(x, weiter), 0, b));
            x = weiter;
            var (li, ri) = ((int)l, (int)MathF.Ceiling(r));
            var z = y * zeile;
            if (ri <= li + 1)
            {
                var mitte = (l + r) / 2 - li;
                _maske[z + li] += d * (1 - mitte);
                _maske[z + li + 1] += d * mitte;
                continue;
            }
            var s = 1 / (r - l);
            var lf = l - li;
            var anfang = 0.5f * s * (1 - lf) * (1 - lf);
            var rf = r - ri + 1;
            var ende = 0.5f * s * rf * rf;
            _maske[z + li] += d * anfang;
            if (ri == li + 2) _maske[z + li + 1] += d * (1 - anfang - ende);
            else
            {
                var zweites = s * (1.5f - lf);
                _maske[z + li + 1] += d * (zweites - anfang);
                for (var k = li + 2; k < ri - 1; k++) _maske[z + k] += d * s;
                _maske[z + ri - 1] += d * (1 - (zweites + (ri - li - 3) * s) - ende);
            }
            _maske[z + ri] += d * ende;
        }
    }

    /// <summary>
    /// Handfarbe in ein Vieleck: dünn lasiert, etwas wolkig, am Rand dunkler, wo die Farbe zusammenläuft. Sie sitzt um <paramref name="versatz"/> neben den Linien, wie bei
    /// einem von Hand bemalten Blatt.
    /// </summary>
    public void Flaeche(IReadOnlyList<Vector2> vieleck, Planfarbe farbe, float deckung = 0.8f, Vector2? versatz = null) =>
        Bemalen(new[] { vieleck }, farbe, deckung, versatz ?? new Vector2(2.2f, 1.6f));

    /// <summary>Mehrere Vielecke in einem Zug: Wo sie sich überdecken (Bach und Fluss, Hafenbecken), wird die Farbe nicht dunkler.</summary>
    public void Flaechen(IEnumerable<IReadOnlyList<Vector2>> vielecke, Planfarbe farbe, float deckung = 0.8f) => Bemalen(vielecke.Select(GleicherUmlauf).ToList(), farbe, deckung, Vector2.Zero);

    /// <summary>Alle Umrisse im selben Umlauf: Dann zählen sie in <see cref="Maske"/> zusammen und heben sich nicht auf.</summary>
    private static IReadOnlyList<Vector2> GleicherUmlauf(IReadOnlyList<Vector2> u)
    {
        var flaeche = 0f;
        for (var i = 0; i < u.Count; i++)
        {
            var (a, b) = (u[i], u[(i + 1) % u.Count]);
            flaeche += a.X * b.Y - b.X * a.Y;
        }
        return flaeche >= 0 ? u : u.Reverse().ToList();
    }

    private void Bemalen(IReadOnlyList<IReadOnlyList<Vector2>> umrisse, Planfarbe farbe, float deckung, Vector2 versatz)
    {
        if (Maske(umrisse, true, versatz) is not { } k) return;
        Zeilen(k.H, k.B * k.H, y =>
        {
            for (var x = 0; x < k.B; x++)
            {
                var c = _maske[y * (k.B + 2) + x];
                if (c <= 0) continue;
                var (px, py) = (k.X + x, k.Y + y);
                c *= deckung * (0.62f + 0.5f * Rauschen(px / 46f, py / 38f, 41) + 0.22f * Rauschen(px / 7f, py / 7f, 42));
                Tupfen(px, py, farbe, Math.Min(c, 1));
            }
        });
    }

    /// <summary>Rechnet die Zeilen einer großen Fläche auf mehreren Kernen: Jede hängt nur von sich selbst ab, das Bild bleibt dasselbe.</summary>
    private static void Zeilen(int zahl, int punkte, Action<int> zeile)
    {
        if (punkte > 200_000) System.Threading.Tasks.Parallel.For(0, zahl, zeile);
        else for (var y = 0; y < zahl; y++) zeile(y);
    }

    private void Tupfen(int x, int y, Planfarbe f, float c)
    {
        var i = (y * Breite + x) * 3;
        _farbe[i] = (byte)(_farbe[i] * (1 - c * (1 - f.R)) + 0.5f);
        _farbe[i + 1] = (byte)(_farbe[i + 1] * (1 - c * (1 - f.G)) + 0.5f);
        _farbe[i + 2] = (byte)(_farbe[i + 2] * (1 - c * (1 - f.B)) + 0.5f);
    }

    /// <summary>Ein Pinselzug in Handfarbe entlang einer Linie, zu den Seiten weich.</summary>
    public void Pinsel(IReadOnlyList<Vector2> punkte, float breite, Planfarbe farbe, float deckung)
    {
        if (punkte.Count < 2) return;
        var linie = Fein(punkte, false, 14);
        var r = breite / 2;
        var (x0, y0) = (Math.Max(0, (int)(linie.Min(p => p.X) - r)), Math.Max(0, (int)(linie.Min(p => p.Y) - r)));
        var (b, h) = (Math.Min(Breite, (int)(linie.Max(p => p.X) + r) + 1) - x0, Math.Min(Hoehe, (int)(linie.Max(p => p.Y) + r) + 1) - y0);
        if (b <= 0 || h <= 0) return;
        if (_maske.Length < b * h) _maske = new float[b * h];
        Array.Clear(_maske, 0, b * h);
        for (var i = 1; i < linie.Count; i++) // erst die nächste Entfernung sammeln, dann einmal malen: Sonst wird es an jedem Knick dunkler
        {
            var (a, d) = (linie[i - 1], linie[i] - linie[i - 1]);
            var quadrat = Math.Max(d.LengthSquared(), 1e-6f);
            for (var y = Math.Max(y0, (int)(Math.Min(a.Y, a.Y + d.Y) - r)); y < Math.Min(y0 + h, (int)(Math.Max(a.Y, a.Y + d.Y) + r) + 1); y++)
                for (var x = Math.Max(x0, (int)(Math.Min(a.X, a.X + d.X) - r)); x < Math.Min(x0 + b, (int)(Math.Max(a.X, a.X + d.X) + r) + 1); x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f) - a;
                    var nah = 1 - (p - d * Math.Clamp(Vector2.Dot(p, d) / quadrat, 0, 1)).Length() / r;
                    ref var ziel = ref _maske[(y - y0) * b + x - x0];
                    if (nah > ziel) ziel = nah;
                }
        }
        for (var y = 0; y < h; y++)
            for (var x = 0; x < b; x++)
                if (_maske[y * b + x] is > 0 and var nah) Tupfen(x0 + x, y0 + y, farbe, nah * nah * (3 - 2 * nah) * deckung * (0.7f + 0.6f * Rauschen((x0 + x) / 31f, (y0 + y) / 31f, 43)));
    }

    /// <summary>Macht das Blatt hier wieder leer: Was davor steht, verdeckt, was dahinter schon gezeichnet ist.</summary>
    public void Frei(IReadOnlyList<Vector2> vieleck)
    {
        if (Maske(new[] { vieleck }) is not { } k) return;
        for (var y = 0; y < k.H; y++)
            for (var x = 0; x < k.B; x++)
            {
                var c = _maske[y * (k.B + 2) + x];
                if (c <= 0) continue;
                var i = (k.Y + y) * Breite + k.X + x;
                _tinte[i] = (byte)(_tinte[i] * (1 - c));
                for (var f = i * 3; f < i * 3 + 3; f++) _farbe[f] = (byte)(_farbe[f] + (255 - _farbe[f]) * c + 0.5f);
            }
    }

    /// <summary>Nimmt nur die Tinte weg, die Farbe bleibt stehen (Ufer, die quer im Wasser eines anderen Laufs lägen).</summary>
    public void TinteFrei(IReadOnlyList<Vector2> vieleck)
    {
        if (Maske(new[] { vieleck }) is not { } k) return;
        for (var y = 0; y < k.H; y++)
            for (var x = 0; x < k.B; x++)
            {
                ref var ziel = ref _tinte[(k.Y + y) * Breite + k.X + x];
                ziel = (byte)(ziel * (1 - _maske[y * (k.B + 2) + x]));
            }
    }

    /// <summary>Wie viel Tinte im Rechteck steht, 0 bis 1.</summary>
    public float TinteIn(Vector2 von, Vector2 bis)
    {
        var (x0, y0, x1, y1) = (Math.Max(0, (int)von.X), Math.Max(0, (int)von.Y), Math.Min(Breite, (int)bis.X), Math.Min(Hoehe, (int)bis.Y));
        var (summe, zahl) = (0L, 0);
        for (var y = y0; y < y1; y += 3)
            for (var x = x0; x < x1; x += 3, zahl++) summe += _tinte[y * Breite + x];
        return zahl == 0 ? 1 : summe / 255f / zahl;
    }

    /// <summary>Füllt mit Tinte (Torbogen, Buchstaben); mehrere Umrisse mit Löchern gehen auch.</summary>
    public void Schwarz(IReadOnlyList<IReadOnlyList<Vector2>> umrisse, float deckung = 1, bool zittert = true)
    {
        if (Maske(umrisse, zittert) is not { } k) return;
        for (var y = 0; y < k.H; y++)
            for (var x = 0; x < k.B; x++)
            {
                var w = (byte)(_maske[y * (k.B + 2) + x] * deckung * 255);
                ref var ziel = ref _tinte[(k.Y + y) * Breite + k.X + x];
                if (w > ziel) ziel = w;
            }
    }

    /// <summary>
    /// Der Umriss eines Buchstabens als Linienzug. Die Punkte kommen aus der Schriftdatei (Godots <c>TextServer.FontGetGlyphContours</c>): X, Y und in Z die Art, 1 auf der
    /// Linie, 0 Stützpunkt einer einfachen, 2 einer doppelten Kurve; zwischen zwei einfachen Stützpunkten liegt ein Punkt der Linie genau in der Mitte.
    /// </summary>
    public static List<Vector2> Buchstabe(IReadOnlyList<Vector3> punkte)
    {
        var aus = new List<Vector2>();
        static Vector2 Ort(Vector3 p) => new(p.X, p.Y);
        var n = punkte.Count;
        var start = 0;
        while (start < n && punkte[start].Z != 1) start++;
        if (start == n) return punkte.Select(Ort).ToList(); // kommt in den Schriften des Spiels nicht vor
        var hier = Ort(punkte[start]);
        aus.Add(hier);
        for (var i = 1; i <= n;)
        {
            var p = punkte[(start + i) % n];
            if (p.Z == 1) { aus.Add(hier = Ort(p)); i++; continue; }
            var naechster = punkte[(start + i + 1) % n];
            var (a, b) = (Ort(p), Ort(naechster));
            var doppelt = p.Z == 2;
            var ende = doppelt ? Ort(punkte[(start + i + 2) % n]) : naechster.Z == 1 ? b : (a + b) / 2;
            for (var k = 1; k <= 8; k++)
            {
                var t = k / 8f;
                aus.Add(doppelt
                    ? hier * (1 - t) * (1 - t) * (1 - t) + a * 3 * t * (1 - t) * (1 - t) + b * 3 * t * t * (1 - t) + ende * t * t * t
                    : hier * (1 - t) * (1 - t) + a * 2 * t * (1 - t) + ende * t * t);
            }
            hier = ende;
            i += doppelt ? 3 : naechster.Z == 1 ? 2 : 1;
        }
        return aus;
    }

    /// <summary>Schraffiert ein Vieleck mit gleichlaufenden Strichen in Richtung <paramref name="richtung"/>.</summary>
    public void Schraffur(IReadOnlyList<Vector2> vieleck, Vector2 richtung, float abstand, float breite, float deckung = 0.8f)
    {
        richtung = Vector2.Normalize(richtung);
        var quer = new Vector2(-richtung.Y, richtung.X);
        var (von, bis) = (vieleck.Min(p => Vector2.Dot(p, quer)), vieleck.Max(p => Vector2.Dot(p, quer)));
        for (var q = von + abstand * 0.5f; q < bis; q += abstand)
        {
            var stellen = new List<float>();
            for (var i = 0; i < vieleck.Count; i++)
            {
                var (a, b) = (vieleck[i], vieleck[(i + 1) % vieleck.Count]);
                var (qa, qb) = (Vector2.Dot(a, quer), Vector2.Dot(b, quer));
                if (qa > q == qb > q) continue;
                stellen.Add(Vector2.Dot(Vector2.Lerp(a, b, (q - qa) / (qb - qa)), richtung));
            }
            stellen.Sort();
            for (var i = 0; i + 1 < stellen.Count; i += 2)
                if (stellen[i + 1] - stellen[i] > 2) Strich(quer * q + richtung * stellen[i], quer * q + richtung * stellen[i + 1], breite, deckung, 4);
        }
    }

    // ── Alter ────────────────────────────────────────────────────────────────

    /// <summary>
    /// Lässt das Blatt alt werden: zum Rand hin nachgedunkelt, wolkige Flecken, und in den Falten (<paramref name="senkrecht"/>, <paramref name="waagerecht"/>: Lage 0 bis 1) ist
    /// die Tinte abgerieben und Staub hängengeblieben.
    /// </summary>
    public void Altern(Planfarbe farbe, IReadOnlyList<float> senkrecht, IReadOnlyList<float> waagerecht)
    {
        const int grob = 8; // gerechnet auf einem groben Raster, dazwischen gemittelt
        var (b, h) = (Breite / grob + 2, Hoehe / grob + 2);
        var alt = new float[b * h];
        for (var y = 0; y < h; y++)
            for (var x = 0; x < b; x++)
            {
                var rand = Math.Min(Math.Min(x, b - 2 - x), Math.Min(y, h - 2 - y)) * grob;
                var kante = 1 - Math.Clamp((rand + 90 * (Rauschen(x / 9f, y / 9f, 101) - 0.45f)) / 150, 0, 1);
                var fleck = Math.Clamp((0.6f * Rauschen(x / 47f, y / 41f, 102) + 0.4f * Rauschen(x / 17f, y / 19f, 103) - 0.52f) / 0.3f, 0, 1);
                alt[y * b + x] = Math.Min(1, 0.62f * kante * kante + 0.3f * fleck + 0.08f * Rauschen(x / 3f, y / 3f, 104));
            }
        Zeilen(Hoehe, _tinte.Length, y =>
        {
            var (gy, fy) = (y / grob, y % grob / (float)grob);
            var faltY = Falte(waagerecht, y / (float)Hoehe, Hoehe);
            for (var x = 0; x < Breite; x++)
            {
                var (gx, fx) = (x / grob, x % grob / (float)grob);
                var w = (alt[gy * b + gx] * (1 - fx) + alt[gy * b + gx + 1] * fx) * (1 - fy) + (alt[(gy + 1) * b + gx] * (1 - fx) + alt[(gy + 1) * b + gx + 1] * fx) * fy;
                var falte = Math.Max(faltY, Falte(senkrecht, x / (float)Breite, Breite));
                if (falte > 0.02f)
                {
                    falte *= 0.55f + 0.9f * Rauschen(x / 13f, y / 13f, 105);
                    ref var t = ref _tinte[y * Breite + x];
                    t = (byte)(t * (1 - Math.Min(0.75f, 0.7f * falte)));
                    w = Math.Min(1, w + 0.5f * falte);
                }
                Tupfen(x, y, farbe, w);
            }
        });

        static float Falte(IReadOnlyList<float> stellen, float bei, int punkte)
        {
            var nah = 0f;
            foreach (var s in stellen)
            {
                var d = Math.Abs(bei - s) * punkte;
                if (d < 9) nah = Math.Max(nah, MathF.Exp(-d * d / 9));
            }
            return nah;
        }
    }

    // ── Ergebnis ─────────────────────────────────────────────────────────────

    /// <summary>Galläpfeltinte: ein warmes Braunschwarz.</summary>
    private static readonly Planfarbe Tinte = new(0.17f, 0.105f, 0.065f);

    /// <summary>Wie viel des Blattes Tinte trägt, 0 bis 1 (Tests).</summary>
    public double Tintenanteil => _tinte.Average(t => t / 255.0);

    /// <summary>Das fertige Blatt, je Punkt drei Werte (Rot, Grün, Blau). Die Tinte steht nicht überall gleich dick.</summary>
    public byte[] Rgb()
    {
        var aus = new byte[_farbe.Length];
        Zeilen(Hoehe, _tinte.Length, y =>
        {
            for (var x = 0; x < Breite; x++)
            {
                var i = y * Breite + x;
                var t = _tinte[i] / 255f;
                if (t > 0) t *= 0.76f + 0.24f * Rauschen(x / 33f, y / 33f, 51);
                aus[i * 3] = (byte)(_farbe[i * 3] * (1 - t * (1 - Tinte.R)) + 0.5f);
                aus[i * 3 + 1] = (byte)(_farbe[i * 3 + 1] * (1 - t * (1 - Tinte.G)) + 0.5f);
                aus[i * 3 + 2] = (byte)(_farbe[i * 3 + 2] * (1 - t * (1 - Tinte.B)) + 0.5f);
            }
        });
        return aus;
    }
}
