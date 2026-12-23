using System.IO.Compression;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Reichsgilde;

/// <summary>Eine TFX-Ruheform je Frisur. Beim ersten Anlegen für diesen Kopf die Wurzeln
/// im UV-Netz des Zielkopfs suchen und die Längen mit einem glatten Verschiebungsfeld mitnehmen.</summary>
internal static class HaarAnpassung
{
    internal static byte[] Entpacken(byte[] daten)
    {
        using var g = new GZipStream(new MemoryStream(daten), CompressionMode.Decompress);
        using var aus = new MemoryStream();
        g.CopyTo(aus);
        return aus.ToArray();
    }

    private const int Raster = 32;
    private static int Zelle(float x) => Math.Clamp((int)(Raster * x), 0, Raster - 1);
    private static float Kreuz(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

    // 13³ Vektoren in Metern. Außerhalb des Kopfs die letzte Verschiebung beibehalten.
    private static Vector3 Verschiebung(Vector3[] feld, Vector3 p)
    {
        var q = Vector3.Clamp(p * 50 + new Vector3(6, 3, 6), Vector3.Zero, new Vector3(12));
        int x = Math.Min(11, (int)q.X), y = Math.Min(11, (int)q.Y), z = Math.Min(11, (int)q.Z);
        Vector3 Zeile(int a, int b)
        {
            int i = (a * 13 + b) * 13 + z;
            return Vector3.Lerp(feld[i], feld[i + 1], q.Z - z);
        }
        Vector3 Ebene(int a) => Vector3.Lerp(Zeile(a, y), Zeile(a, y + 1), q.Y - y);
        return Vector3.Lerp(Ebene(x), Ebene(x + 1), q.X - x);
    }

    /// <summary>Verändert ausschließlich die entpackte Arbeitskopie. Rückgabe sind zwei RGBA-Texel je Leitsträhne.</summary>
    internal static byte[] Einpassen(byte[] tfx, byte[] kopf, bool fremd = false)
    {
        if (tfx.Length < 160 || kopf.Length < 20) throw new InvalidDataException("Kopfhaar ohne Dateikopf");
        int n = BitConverter.ToInt32(tfx, 4), schritte = BitConverter.ToInt32(tfx, 8);
        int nv = BitConverter.ToInt32(kopf, 0), nt = BitConverter.ToInt32(kopf, 4);
        if (n is <= 0 or > 8192 || schritte != 32 || nv is <= 0 or > 8192 || nt is <= 0 or > 32768 ||
            kopf.Length != 20 + nv * 20 + nt * 12 + 2197 * 12 ||
            BitConverter.ToSingle(tfx, 0) != 4 || BitConverter.ToInt32(tfx, 12) != 160 ||
            BitConverter.ToInt32(tfx, 16) != 160 + n * 512 || tfx.Length != 160 + n * 520)
            throw new InvalidDataException("Unpassende Skalp- oder TFX-Daten");

        var v = MemoryMarshal.Cast<byte, Vector3>(kopf.AsSpan(20, nv * 12));
        var index = MemoryMarshal.Cast<byte, int>(kopf.AsSpan(20 + nv * 12, nt * 12));
        var uv = MemoryMarshal.Cast<byte, Vector2>(kopf.AsSpan(20 + nv * 12 + nt * 12, nv * 8));
        var feld = MemoryMarshal.Cast<byte, Vector3>(kopf.AsSpan(kopf.Length - 2197 * 12)).ToArray();
        var punkte = MemoryMarshal.Cast<byte, Vector4>(tfx.AsSpan(160, n * 512));
        var wurzeln = MemoryMarshal.Cast<byte, Vector2>(tfx.AsSpan(160 + n * 512));
        var roh = new byte[n * 32];
        var anker = MemoryMarshal.Cast<byte, Vector4>(roh);
        var zellen = new List<int>?[Raster * Raster];
        for (int j = 0; j < index.Length; j += 3)
        {
            int a = index[j], b = index[j + 1], c = index[j + 2];
            if ((uint)a >= nv || (uint)b >= nv || (uint)c >= nv) throw new InvalidDataException("Skalpindex");
            var min = Vector2.Min(uv[a], Vector2.Min(uv[b], uv[c]));
            var max = Vector2.Max(uv[a], Vector2.Max(uv[b], uv[c]));
            for (int x = Zelle(min.X); x <= Zelle(max.X); x++)
                for (int y = Zelle(min.Y); y <= Zelle(max.Y); y++)
                    (zellen[x + y * Raster] ??= new()).Add(j);
        }
        for (int i = 0; i < n; i++)
        {
            var u = wurzeln[i];
            var treffer = zellen[Zelle(u.X) + Raster * Zelle(u.Y)];
            int start = i * schritte;
            var ziel = Vector3.Zero;
            float beste = float.NegativeInfinity;
            if (treffer != null)
                foreach (int j in treffer)
                {
                    int a = index[j], b = index[j + 1], c = index[j + 2];
                    var e = uv[b] - uv[a];
                    var f = uv[c] - uv[a];
                    float det = Kreuz(e, f);
                    if (Math.Abs(det) < 1e-12f) continue;
                    float h = Kreuz(u - uv[a], f) / det, k = Kreuz(e, u - uv[a]) / det;
                    float innen = Math.Min(Math.Min(h, k), 1 - h - k);
                    if (innen <= beste) continue;
                    beste = innen;
                    ziel = v[a] * (1 - h - k) + v[b] * h + v[c] * k;
                    anker[i * 2] = new Vector4(a, b, c, 1);
                    anker[i * 2 + 1] = new Vector4(h, k, 0, 1);
                }
            // An den geänderten Ohrnähten der Elben fehlen einige UV-Dreiecke.
            // Bei Fremdformen den nächstgelegenen Rand im UV-Raum benutzen.
            if (fremd && (beste < -0.001f || !float.IsFinite(beste)))
            {
                float abstand = float.PositiveInfinity;
                for (int j = 0; j < index.Length; j += 3)
                for (int seite = 0; seite < 3; seite++)
                {
                    int a = index[j + seite], b = index[j + (seite + 1) % 3], c = index[j + (seite + 2) % 3];
                    var e = uv[b] - uv[a];
                    float h = Math.Clamp(Vector2.Dot(u - uv[a], e) / Math.Max(1e-12f, e.LengthSquared()), 0, 1);
                    float d = Vector2.DistanceSquared(u, uv[a] + h * e);
                    if (d >= abstand) continue;
                    abstand = d;
                    beste = 0;
                    ziel = Vector3.Lerp(v[a], v[b], h);
                    anker[i * 2] = new Vector4(a, b, c, 1);
                    anker[i * 2 + 1] = new Vector4(h, 0, 0, 1);
                }
            }
            if (beste < -0.001f || !float.IsFinite(beste)) throw new InvalidDataException($"Wurzel {i} außerhalb der Kopfhaut");
            var rest = Vector3.Zero;
            for (int j = 0; j < schritte; j++)
            {
                ref var p = ref punkte[start + j];
                var ort = new Vector3(p.X, p.Y, p.Z);
                var neu = ort + Verschiebung(feld, ort);
                if (j == 0) rest = ziel - neu;
                float t = Math.Min(1, j / 9f);
                p = new Vector4(neu + rest * (1 - t * t * (3 - 2 * t)), p.W);
            }
        }
        return roh;
    }
}

// Katalog, TFX, Karten und Tests rechnen im selben lokalen Kopfraum in Metern.
internal static class HaarRuhe
{
    internal static HaarKapsel[] Lesen(System.Text.Json.JsonElement kopf)
    {
        var daten = kopf.GetProperty("kapseln");
        if (daten.GetArrayLength() != 7) throw new InvalidDataException("Schädel, Hinterkopf, Hals, Nacken, Schulter, Rücken, Brust");
        return daten.EnumerateArray().Select(c =>
        {
            var a = new Vector3(c[0].GetSingle(), c[1].GetSingle(), c[2].GetSingle());
            var b = new Vector3(c[3].GetSingle(), c[4].GetSingle(), c[5].GetSingle());
            var r = c[6].GetSingle();
            if (!(r > 0 && r < .15f && Vector3.DistanceSquared(a,b) > 1e-9f))
                throw new InvalidDataException("Ungültige Haarkapsel");
            return new HaarKapsel(a, b, r);
        }).ToArray();
    }

    // Nach dem UV-Transfer verbleibende Kontakte auflösen. Hautanker bleiben unverändert.
    internal static void Setzen(byte[] tfx, ReadOnlySpan<HaarKapsel> koerper)
    {
        var p = MemoryMarshal.Cast<byte,Vector4>(tfx.AsSpan(160, BitConverter.ToInt32(tfx,4) * 512));
        for (int i = 1; i < p.Length; i++)
        {
            if (i % 32 == 0) continue;
            var ort = new Vector3(p[i].X, p[i].Y, p[i].Z);
            for (int r = 0; r < 8; r++)
            {
                var alt = ort;
                foreach (var k in koerper) ort = k.Aussen(ort, .0014f);
                if (ort == alt) break;
            }
            p[i] = new(ort, p[i].W);
        }
    }

    internal enum Schnitt { Frei, Haube, Gugel, Barett }
    internal enum Stufe { Nah, Mittel, Fern }
    internal readonly record struct Karte(int Nummer, bool Deckend, Vector3[] Punkte);

    internal static bool MitAnsatz(Schnitt schnitt) => schnitt is Schnitt.Frei or Schnitt.Barett;

    // Die Flechten bestehen aus mehreren Streifen mit gemeinsamen Nahtpunkten.
    // Jeden Querschnitt gemeinsam hinter die waagerechte Rückenkapsel legen,
    // damit der Stoff weder die Flechten plättet noch ihre Nähte aufreißt.
    internal static void Zopfabstand(Karte[] karten, HaarKapsel ruecken)
    {
        var straenge = karten.Where(k => k.Punkte[^1].Y < ruecken.A.Y).Select(k => k.Punkte).ToArray();
        if (straenge.Length == 0) return;
        float radius = ruecken.Radius + .003f;
        float versatz = 0;
        for (int j = straenge[0].Length - 2; j >= 0; j -= 2)
        {
            // Über der Schulter allmählich zur ursprünglichen Lage zurückkehren.
            if (j + 2 < straenge[0].Length)
                versatz = Math.Max(0, versatz - .75f * Math.Abs(straenge[0][j].Y - straenge[0][j+2].Y));
            foreach (var strang in straenge)
            for (int i = j; i < j + 2; i++)
            {
                var p = strang[i];
                var lot = ruecken.Lot(p);
                var d = p - lot;
                float z2 = radius * radius - d.X * d.X - d.Y * d.Y;
                if (z2 > 0) versatz = Math.Max(versatz, d.Z + MathF.Sqrt(z2));
            }
            foreach (var strang in straenge)
            {
                strang[j].Z -= versatz;
                strang[j+1].Z -= versatz;
            }
        }
    }

    // Unter der Gugel bleibt das Kopfhaar vollständig verdeckt. Bei Leinen und Hüten
    // dürfen zusätzlich Nackenhaar und freie Längen unter dem Saum austreten.
    internal static bool Freigabe(Vector3 p, Schnitt schnitt) =>
        schnitt == Schnitt.Frei || schnitt == Schnitt.Barett && p.Y <= Barettrand + .0001f || schnitt == Schnitt.Haube &&
            (p.Y <= -.016f || p.Y <= .048f && p.Z >= .023f && Math.Abs(p.X) >= .033f ||
             p.Y <= .091f && p.Y >= .062f && p.Z >= .067f);

    // Das Barett sitzt mit waagerechtem Rand auf dem Scheitel (Kopfraum der Frisuren, 7 mm unter die Krempe gezogen).
    internal const float Barettrand = .070f;

    // Teilt eine Karte am Barettrand und behält nur die Abschnitte darunter. Der Schnitt liegt genau auf dem Rand.
    private static IEnumerable<Vector3[]> UnterBarett(Vector3[] p)
    {
        var lauf = new List<Vector3>();
        for (int j = 0; j < p.Length / 2; j++)
        {
            float hoehe = Hoehe(j);
            if (j > 0 && Hoehe(j - 1) <= Barettrand != hoehe <= Barettrand)
            {
                float t = (Barettrand - Hoehe(j - 1)) / (hoehe - Hoehe(j - 1));
                lauf.Add(Vector3.Lerp(p[2*j-2], p[2*j], t));
                lauf.Add(Vector3.Lerp(p[2*j-1], p[2*j+1], t));
                if (hoehe > Barettrand)
                {
                    if (lauf.Count >= 4) yield return lauf.ToArray();
                    lauf.Clear();
                }
            }
            if (hoehe <= Barettrand) { lauf.Add(p[2*j]); lauf.Add(p[2*j+1]); }
        }
        if (lauf.Count >= 4) yield return lauf.ToArray();

        float Hoehe(int j) => Math.Max(p[2*j].Y, p[2*j+1].Y);
    }

    internal static IEnumerable<Karte> Karten(byte[] daten, Schnitt schnitt, Stufe stufe)
    {
        if (schnitt == Schnitt.Gugel) yield break;
        using var r = new BinaryReader(new MemoryStream(daten));
        int zahl = r.ReadInt32();
        int schritt = 1 << (int)stufe;
        for (int i = 0; i < zahl; i++)
        {
            int typ = r.ReadByte(), n = typ & 127;
            bool kern = (typ & 128) != 0;
            var p = new Vector3[2 * n];
            for (int j = 0; j < p.Length; j++) p[j] = new Vector3(r.ReadInt16(), r.ReadInt16(), r.ReadInt16()) / 32000;
            if (schnitt == Schnitt.Haube && i < 28)
            {
                // Schmale Härchen aus der tatsächlichen Schläfenkontur,
                // keine verdeckte Kuppe. Beide Seiten der Stirn aussparen.
                var v = (p[^1] + p[^2]) * .5f;
                if (Math.Abs(v.X) < .042f && v.Z > .072f && v.Y > .065f)
                {
                    var q = new Vector3(.003f, 0, -.0008f * Math.Sign(v.X));
                    var unten = v - new Vector3(.002f, .006f + (i % 3) * .001f, -.002f);
                    Vector3[] stirn = [v-q, v+q, unten-q*.4f, unten+q*.4f];
                    if (stirn.All(x => Freigabe(x, schnitt))) yield return new(i, false, stirn);
                    continue;
                }
                if (Math.Abs(v.X) < .043f || v.Z < .031f || v.Z > .086f) continue;
                v.Y = Math.Min(.048f, v.Y);
                var spitze = v - new Vector3(.003f * Math.Sign(v.X), .018f + .002f * (i % 4), .004f);
                var quer = new Vector3(.002f * Math.Sign(v.X), 0, -.003f);
                p = [v - quer, v + quer, spitze - quer * .3f, spitze + quer * .3f];
                if (p.All(x => Freigabe(x, schnitt))) yield return new(i, false, p);
                continue;
            }
            if (schnitt == Schnitt.Haube && i < 56) continue;
            if (stufe == Stufe.Fern && !kern && i < 56) continue;
            if (stufe != Stufe.Nah && !kern && i >= 56 && i % schritt != 0) continue;
            int ab = n;
            if (schnitt is Schnitt.Frei or Schnitt.Barett) ab = 0;
            else while (ab > 0 && p[2*ab-2].Y <= -.016f && p[2*ab-1].Y <= -.016f) ab--;
            if (n - ab < 2) continue;
            var aus = new List<Vector3>();
            for (int j = ab; j < n - 1; j += schritt)
            {
                aus.Add(p[2*j]); aus.Add(p[2*j+1]);
            }
            aus.Add(p[^2]); aus.Add(p[^1]);
            if (schnitt == Schnitt.Barett)
            {
                foreach (var teil in UnterBarett(aus.ToArray()))
                {
                    for (int j = 0; j < teil.Length; j++) teil[j].Y = Math.Min(teil[j].Y, Barettrand);
                    yield return new(i, kern, teil);
                }
                continue;
            }
            yield return new(i, kern, aus.ToArray());
        }
    }
}

/// <summary>Der Ursprung bestimmt den Dateipfad, der Zielkopf die Bindung.
/// Die bisherigen zehn Intervallmitten bleiben für die eigenen Formen belegt.
/// Acht weitere Werte pro Intervall bezeichnen die Herkunft bei freier Wahl.</summary>
internal static class Frisurwahl
{
    private static readonly string[] Gruppen = ["m", "w", "zwerg_m", "zwerg_w", "elb_m", "elb_w", "halbling_m", "halbling_w"];

    internal static IEnumerable<(string Id, string Name)> Alle(System.Text.Json.JsonElement katalog, string ziel)
    {
        var formen = katalog.GetProperty("formen");
        if (!formen.TryGetProperty(ziel, out _)) yield break;
        foreach (var gruppe in Gruppen.OrderBy(g => g != ziel))
            foreach (var form in formen.GetProperty(gruppe).EnumerateObject())
                yield return (form.Name, form.Value.GetString()!);
    }

    private static string Herkunft(string id) => Gruppen.First(g => Kennung(g, 1)[..^2] == id[..^2]);
    private static string Kennung(string g, int nummer) =>
        (g switch { "m" => "m", "w" => "f", _ => $"{g[0]}{g[^1]}" }) + nummer.ToString("00", System.Globalization.CultureInfo.InvariantCulture);

    internal static string Ordner(System.Text.Json.JsonElement katalog, string id)
    {
        var gruppe = Herkunft(id);
        var kopf = (gruppe.Length == 1 ? "mensch_" : "") + gruppe + "1";
        return katalog.GetProperty("koepfe").GetProperty(kopf).GetProperty("ordner").GetString()!;
    }

    internal static int? Gen(string ziel, string id)
    {
        if (id.Length == 0) return null;
        var gruppe = Herkunft(id);
        int index = int.Parse(id[^2..], System.Globalization.CultureInfo.InvariantCulture) - 1;
        return gruppe == ziel ? (index * 256 + 128) / 10 :
            (index * 256 + 9) / 10 + 1 + Array.IndexOf(Gruppen, gruppe);
    }

    internal static string Form(System.Text.Json.JsonElement katalog, string ziel, int wert, bool editor)
    {
        var formen = katalog.GetProperty("formen");
        if (!formen.TryGetProperty(ziel, out var eigene)) return "";
        int index = wert * 10 / 256;
        int quelle = wert - (index * 256 + 9) / 10 - 1;
        if (editor && (uint)quelle < Gruppen.Length)
        {
            string g = Gruppen[quelle], id = Kennung(g, index + 1);
            if (formen.GetProperty(g).TryGetProperty(id, out _)) return id;
        }
        // Der bisherige zweite Zwergenschnitt ist jetzt der gemeinsame Topfschnitt.
        var lokal = Kennung(ziel, index + 1);
        return eigene.TryGetProperty(lokal, out _) ? lokal : editor ? "m01" : "zm01";
    }
}
