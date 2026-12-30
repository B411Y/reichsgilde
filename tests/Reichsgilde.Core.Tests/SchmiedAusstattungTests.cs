using System.Numerics;
using System.Text.Json;
using Reichsgilde;
using Reichsgilde.Core;

/// <summary>Die feine Einrichtung der Schmiede Stufe 2 (<c>innen/schmied_s2_ausstattung.glb</c>, Stadtansicht.SchmiedAusstattung.cs), gemessen am Netz.</summary>
static class SchmiedAusstattungTests
{
    internal sealed record Teil(string Knoten, string Stoff, Vector3[] Ecken, string Pfad); // je drei Ecken ein Dreieck, im Maß des Raums

    internal sealed record Modell(List<string> Namen, List<Teil> Teile, Dictionary<string, (Vector3 Ort, string Art)> Lichter, HashSet<string> Stoffe, HashSet<string> Verschoben,
        Dictionary<string, Vector3> Orte); // Orte: Ursprung je Knoten

    static string Modelle() => Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft()))!, "assets", "modelle");

    internal static Modell Lesen(string datei)
    {
        var bytes = File.ReadAllBytes(Path.Combine(Modelle(), datei + ".glb"));
        var lang = BitConverter.ToInt32(bytes, 12);
        using var dok = JsonDocument.Parse(new ReadOnlyMemory<byte>(bytes, 20, lang));
        var j = dok.RootElement;
        var roh = 28 + lang; // Anfang des Binärteils
        var stoffnamen = j.GetProperty("materials").EnumerateArray().Select(m => m.GetProperty("name").GetString()!).ToList();
        (int Anfang, int Schritt, int Anzahl, int Typ) Zugriff(int nr)
        {
            var a = j.GetProperty("accessors")[nr];
            var v = j.GetProperty("bufferViews")[a.GetProperty("bufferView").GetInt32()];
            var typ = a.GetProperty("componentType").GetInt32();
            var breite = typ switch { 5121 => 1, 5123 => 2, _ => 4 } * (a.GetProperty("type").GetString() == "VEC3" ? 3 : 1);
            var anfang = roh + (v.TryGetProperty("byteOffset", out var o) ? o.GetInt32() : 0) + (a.TryGetProperty("byteOffset", out var p) ? p.GetInt32() : 0);
            return (anfang, v.TryGetProperty("byteStride", out var s) ? s.GetInt32() : breite, a.GetProperty("count").GetInt32(), typ);
        }
        var modell = new Modell(new(), new(), new(), stoffnamen.ToHashSet(), new(), new());
        var knoten = j.GetProperty("nodes").EnumerateArray().ToList();
        var eltern = new int?[knoten.Count];
        for (var i = 0; i < knoten.Count; i++)
            if (knoten[i].TryGetProperty("children", out var kinder))
                foreach (var kind in kinder.EnumerateArray()) eltern[kind.GetInt32()] = i;
        static string Name(JsonElement k) => k.TryGetProperty("name", out var n) ? n.GetString()! : "";
        static Vector3 Versatz(JsonElement k) => k.TryGetProperty("translation", out var t) ? new Vector3(t[0].GetSingle(), t[1].GetSingle(), t[2].GetSingle()) : Vector3.Zero;
        for (var nr = 0; nr < knoten.Count; nr++)
        {
            var k = knoten[nr];
            var (name, versatz) = (Name(k), Versatz(k));
            modell.Namen.Add(name);
            var (pfad, ursprung) = (name, versatz);
            for (var e = eltern[nr]; e is { } o; e = eltern[o]) (pfad, ursprung) = (Name(knoten[o]) + "/" + pfad, ursprung + Versatz(knoten[o]));
            modell.Orte[name] = ursprung;
            if (versatz != Vector3.Zero || k.TryGetProperty("rotation", out _) || k.TryGetProperty("scale", out _) || k.TryGetProperty("matrix", out _)) modell.Verschoben.Add(name);
            if (k.TryGetProperty("extras", out var extras) && extras.TryGetProperty("art", out var art)) modell.Lichter[name] = (ursprung, art.GetString()!);
            if (!k.TryGetProperty("mesh", out var m)) continue;
            foreach (var p in j.GetProperty("meshes")[m.GetInt32()].GetProperty("primitives").EnumerateArray())
            {
                var (ea, es, ez, _) = Zugriff(p.GetProperty("attributes").GetProperty("POSITION").GetInt32());
                var orte = Enumerable.Range(0, ez).Select(i => ursprung + new Vector3(BitConverter.ToSingle(bytes, ea + i * es), BitConverter.ToSingle(bytes, ea + i * es + 4), BitConverter.ToSingle(bytes, ea + i * es + 8))).ToArray();
                var (ia, ischritt, izahl, ityp) = Zugriff(p.GetProperty("indices").GetInt32());
                var ecken = Enumerable.Range(0, izahl).Select(i => orte[ityp switch { 5121 => bytes[ia + i * ischritt], 5123 => BitConverter.ToUInt16(bytes, ia + i * ischritt), _ => BitConverter.ToInt32(bytes, ia + i * ischritt) }]).ToArray();
                modell.Teile.Add(new Teil(name, stoffnamen[p.GetProperty("material").GetInt32()], ecken, pfad));
            }
        }
        return modell;
    }

    static readonly string[] Netze = { "Ausstattung_Halle", "Ausstattung_Fluegel", "Blasebalg_Klein", "Blasebalg_Gross", "Schuerzen", "Ausstattung_Griff", "Ausstattung_Riemen" };

    /// <summary>Was im Raum zu sehen ist: ohne Kauf der kleine Balg, mit allen Käufen der große und die Schürzen.</summary>
    static IEnumerable<Teil> Sichtbar(Modell m, bool gekauft) => m.Teile.Where(t => t.Knoten.StartsWith("Ausstattung_") || (gekauft ? t.Knoten is "Blasebalg_Gross" or "Schuerzen" : t.Knoten == "Blasebalg_Klein"));

    /// <summary>Punkte auf den Dreiecken, höchstens <paramref name="abstand"/> auseinander.</summary>
    static IEnumerable<Vector3> Proben(Vector3[] ecken, float abstand)
    {
        for (var i = 0; i + 2 < ecken.Length; i += 3)
        {
            Vector3 a = ecken[i], b = ecken[i + 1], c = ecken[i + 2];
            var n = Math.Max(1, (int)MathF.Ceiling(Math.Max((b - a).Length(), Math.Max((c - a).Length(), (c - b).Length())) / abstand));
            for (var u = 0; u <= n; u++)
                for (var v = 0; v <= n - u; v++)
                    yield return a + (b - a) * (u / (float)n) + (c - a) * (v / (float)n);
        }
    }

    /// <summary>Der Innenraum der Stufe 2 (Halle, Flügel, Durchgang): dahinter beginnen Wände, Boden und Decke.</summary>
    static readonly (Vector3 Von, Vector3 Bis)[] Innen =
        [(new(-7.06f, 0.314f, -1.81f), new(1.96f, 3.79f, 4.70f)), (new(2.26f, 0.314f, -1.30f), new(7.05f, 2.82f, 4.30f)), (new(1.96f, 0.314f, 0.48f), new(2.26f, 2.82f, 2.14f))];

    /// <summary>Erlaubtes Eindringen und größter Spalt beim Berühren (5 mm).</summary>
    const float Spiel = 0.005f;

    static (Vector3 Lo, Vector3 Hi) Kasten(IEnumerable<Vector3> ecken) => ecken.Aggregate((Lo: new Vector3(float.MaxValue), Hi: new Vector3(float.MinValue)),
        (k, e) => (Vector3.Min(k.Lo, e), Vector3.Max(k.Hi, e)));

    static bool Ueberlappen((Vector3 Lo, Vector3 Hi) a, (Vector3 Lo, Vector3 Hi) b, float rand) =>
        a.Lo.X <= b.Hi.X + rand && a.Hi.X >= b.Lo.X - rand && a.Lo.Y <= b.Hi.Y + rand && a.Hi.Y >= b.Lo.Y - rand && a.Lo.Z <= b.Hi.Z + rand && a.Hi.Z >= b.Lo.Z - rand;

    /// <summary>Wie tief der Punkt im Kasten liegt (negativ: draußen).</summary>
    static float Tiefe(Vector3 p, (Vector3 Lo, Vector3 Hi) k)
    {
        var d = Vector3.Min(p - k.Lo, k.Hi - p);
        return MathF.Min(d.X, MathF.Min(d.Y, d.Z));
    }

    /// <summary>Die zusammenhängenden Stücke eines Netzes (gemeinsame Orte), je drei Ecken ein Dreieck.</summary>
    static List<Vector3[]> Stuecke(Vector3[] ecken)
    {
        var nummer = new Dictionary<(int, int, int), int>();
        var ort = ecken.Select(e => (int)(nummer.TryGetValue(((int)MathF.Round(e.X * 1e5f), (int)MathF.Round(e.Y * 1e5f), (int)MathF.Round(e.Z * 1e5f)), out var n)
            ? n : nummer[((int)MathF.Round(e.X * 1e5f), (int)MathF.Round(e.Y * 1e5f), (int)MathF.Round(e.Z * 1e5f))] = nummer.Count)).ToArray();
        var wurzel = Enumerable.Range(0, nummer.Count).ToArray();
        int Wurzel(int x) { while (wurzel[x] != x) x = wurzel[x] = wurzel[wurzel[x]]; return x; }
        for (var i = 0; i + 2 < ecken.Length; i += 3)
        {
            wurzel[Wurzel(ort[i + 1])] = Wurzel(ort[i]);
            wurzel[Wurzel(ort[i + 2])] = Wurzel(ort[i]);
        }
        var stuecke = new Dictionary<int, List<Vector3>>();
        var reihenfolge = new List<List<Vector3>>();
        for (var i = 0; i + 2 < ecken.Length; i += 3)
        {
            var w = Wurzel(ort[i]);
            if (!stuecke.TryGetValue(w, out var s)) reihenfolge.Add(stuecke[w] = s = new List<Vector3>());
            s.AddRange([ecken[i], ecken[i + 1], ecken[i + 2]]);
        }
        return reihenfolge.Select(s => s.ToArray()).ToList();
    }

    /// <summary>Berühren sich zwei Dreiecksmengen (Schnitt oder Abstand höchstens <see cref="Spiel"/>)?</summary>
    internal static bool Beruehrt(Vector3[] a, Vector3[] b)
    {
        var kb = Kasten(b);
        for (var i = 0; i + 2 < a.Length; i += 3)
        {
            var da = a.AsSpan(i, 3);
            var ka = (Lo: Vector3.Min(da[0], Vector3.Min(da[1], da[2])), Hi: Vector3.Max(da[0], Vector3.Max(da[1], da[2])));
            if (!Ueberlappen(ka, kb, Spiel)) continue;
            for (var j = 0; j + 2 < b.Length; j += 3)
            {
                var db = b.AsSpan(j, 3);
                if (Ueberlappen(ka, (Vector3.Min(db[0], Vector3.Min(db[1], db[2])), Vector3.Max(db[0], Vector3.Max(db[1], db[2]))), Spiel) && DreieckeNah(da, db)) return true;
            }
        }
        return false;
    }

    static bool DreieckeNah(ReadOnlySpan<Vector3> a, ReadOnlySpan<Vector3> b)
    {
        for (var i = 0; i < 3; i++)
        {
            if ((a[i] - Naechster(a[i], b[0], b[1], b[2])).Length() <= Spiel || (b[i] - Naechster(b[i], a[0], a[1], a[2])).Length() <= Spiel) return true;
            if (Durchstoesst(a[i], a[(i + 1) % 3], b[0], b[1], b[2]) || Durchstoesst(b[i], b[(i + 1) % 3], a[0], a[1], a[2])) return true;
            for (var j = 0; j < 3; j++)
                if (Strecken(a[i], a[(i + 1) % 3], b[j], b[(j + 1) % 3]) <= Spiel) return true;
        }
        return false;
    }

    /// <summary>Nächster Punkt des Dreiecks abc zu p (Ericson, Real-Time Collision Detection 5.1.5).</summary>
    static Vector3 Naechster(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 ab = b - a, ac = c - a, ap = p - a;
        float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap);
        if (d1 <= 0 && d2 <= 0) return a;
        var bp = p - b;
        float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp);
        if (d3 >= 0 && d4 <= d3) return b;
        var vc = d1 * d4 - d3 * d2;
        if (vc <= 0 && d1 >= 0 && d3 <= 0) return a + ab * (d1 / (d1 - d3));
        var cp = p - c;
        float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
        if (d6 >= 0 && d5 <= d6) return c;
        var vb = d5 * d2 - d1 * d6;
        if (vb <= 0 && d2 >= 0 && d6 <= 0) return a + ac * (d2 / (d2 - d6));
        var va = d3 * d6 - d5 * d4;
        if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0) return b + (c - b) * ((d4 - d3) / (d4 - d3 + (d5 - d6)));
        var s = va + vb + vc;
        return s > 1e-20f ? a + ab * (vb / s) + ac * (vc / s) : a; // entartetes Dreieck: die Kanten prüft Strecken
    }

    /// <summary>Kleinster Abstand zweier Strecken.</summary>
    static float Strecken(Vector3 p1, Vector3 q1, Vector3 p2, Vector3 q2)
    {
        Vector3 d1 = q1 - p1, d2 = q2 - p2, r = p1 - p2;
        float a = d1.LengthSquared(), e = d2.LengthSquared(), f = Vector3.Dot(d2, r), c = Vector3.Dot(d1, r), b = Vector3.Dot(d1, d2), nenner = a * e - b * b;
        var s = nenner > 1e-14f ? Math.Clamp((b * f - c * e) / nenner, 0, 1) : 0;
        var t = (b * s + f) / MathF.Max(e, 1e-14f);
        var t2 = Math.Clamp(t, 0, 1);
        if (t != t2) s = Math.Clamp((t2 * b - c) / MathF.Max(a, 1e-14f), 0, 1);
        return (p1 + d1 * s - p2 - d2 * t2).Length();
    }

    /// <summary>Geht die Strecke pq durch das Dreieck abc (Möller–Trumbore)?</summary>
    static bool Durchstoesst(Vector3 p, Vector3 q, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 d = q - p, e1 = b - a, e2 = c - a, h = Vector3.Cross(d, e2);
        var k = Vector3.Dot(e1, h);
        if (MathF.Abs(k) < 1e-14f) return false;
        var s = p - a;
        var u = Vector3.Dot(s, h) / k;
        var g = Vector3.Cross(s, e1);
        float v = Vector3.Dot(d, g) / k, t = Vector3.Dot(e2, g) / k;
        return u >= 0 && v >= 0 && u + v <= 1 && t >= 0 && t <= 1;
    }

    /// <summary>Liegt der Punkt im geschlossenen Körper? Ein schräger Strahl zählt die durchstoßenen Dreiecke.</summary>
    static bool Drin(Vector3 p, Vector3[] koerper)
    {
        var ziel = p + new Vector3(3, 0.71f, 0.43f);
        var n = 0;
        for (var i = 0; i + 2 < koerper.Length; i += 3)
            if (Durchstoesst(p, ziel, koerper[i], koerper[i + 1], koerper[i + 2])) n++;
        return n % 2 == 1;
    }

    /// <summary>Wie tief <paramref name="a"/> im geschlossenen Körper <paramref name="b"/> steckt (Meter, 0 ohne Eindringen).</summary>
    static float Eindringen(Vector3[] a, Vector3[] b) => Proben(a, 0.005f).Where(p => Drin(p, b))
        .Select(p => Enumerable.Range(0, b.Length / 3).Min(i => (p - Naechster(p, b[3 * i], b[3 * i + 1], b[3 * i + 2])).Length())).DefaultIfEmpty(0).Max();

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Schmiede-Ausstattung: Knoten, Laternen und Stoffe des Raums, Netze ohne Versatz", () =>
        {
            var m = Lesen(Schmiedmodell.Ausstattung);
            var haus = Lesen(Schmiedmodell.Zwei);
            Pruefe.Gleich(string.Join(",", Netze.Append("Licht_10").Append("Licht_9").Order(StringComparer.Ordinal)), string.Join(",", m.Namen.Order(StringComparer.Ordinal)), "Knoten");
            foreach (var netz in Netze.Where(n => n != "Ausstattung_Riemen")) // der Riemen hat seinen Ursprung im Aufhängepunkt
                Pruefe.Wahr(!m.Verschoben.Contains(netz), netz + " steht ohne Versatz im Raum (wird an die Stelle des alten Netzes gehängt)");
            foreach (var licht in new[] { "Licht_9", "Licht_10" })
            {
                Pruefe.Gleich("Lampe", m.Lichter[licht].Art, licht);
                Pruefe.Wahr(!haus.Namen.Contains(licht), licht + " gibt es im Haus noch nicht");
            }
            var fremd = m.Teile.Select(t => t.Stoff).Where(s => s != "schmied_sammelbild" && !haus.Stoffe.Contains(s)).Distinct().ToList();
            Pruefe.Wahr(fremd.Count == 0, "Stoffe nur aus dem Raum oder dem Sammelbild, nicht: " + string.Join(", ", fremd));
        }),
        ("Schmiede-Ausstattung: jeder ersetzte Knoten steht im Haus, ohne Versatz", () =>
        {
            var m = Lesen(Schmiedmodell.Ausstattung);
            var haus = Lesen(Schmiedmodell.Zwei);
            foreach (var (raum, ersatz) in Schmiedmodell.AusstattungsTausch)
            {
                Pruefe.Wahr(haus.Namen.Contains(raum) && !haus.Verschoben.Contains(raum), raum);
                Pruefe.Wahr(m.Namen.Contains(ersatz), ersatz);
            }
            Pruefe.Gleich("Blasebalg", Schmiedmodell.ErsetztDurch("Grundausstattung"), "der große Balg ersetzt den kleinen");
        }),
        ("Schmiede-Ausstattung: Dreiecke unter der Grenze (je Bild höchstens 10 000 mehr)", () =>
        {
            var m = Lesen(Schmiedmodell.Ausstattung);
            foreach (var gekauft in new[] { false, true })
            {
                var dreiecke = Sichtbar(m, gekauft).Sum(t => t.Ecken.Length / 3);
                Pruefe.Wahr(dreiecke <= 6800, $"{(gekauft ? "gekauft" : "ohne Kauf")}: {dreiecke} Dreiecke"); // im Spiel mit den Büchern dann höchstens 7 700 mehr je Bild
            }
        }),
        ("Schmiede-Ausstattung: Wege, Arbeitsplätze und Kaufplätze bleiben frei", () =>
        {
            var m = Lesen(Schmiedmodell.Ausstattung);
            // X von/bis, Z von/bis, Höhe bis (über dem Boden bei 0,314). Der Balg ragt wie der alte 10 cm in den Armraum von Platz 2.
            var zonen = new (string Name, float X0, float X1, float Z0, float Z1, float Y1)[]
            {
                ("Torweg", -5.46f, -2.74f, 1.35f, 4.70f, 2.2f), ("Querweg", -5.60f, 1.45f, 1.35f, 2.35f, 2.2f), ("Durchgang", 1.45f, 2.80f, 0.48f, 2.14f, 2.35f),
                ("Weg zum Hoftor", 2.60f, 3.90f, 0.48f, 4.30f, 2.2f), ("Hoftor innen", 4.0f, 6.0f, 3.10f, 4.30f, 2.5f), ("Hintertür und Treppenfuß", -5.70f, -4.48f, -1.80f, -0.58f, 2.2f),
                ("Weg zur Hintertür", -5.60f, -4.90f, -0.56f, 1.35f, 2.2f), ("Platz 1", -4.65f, -3.85f, -0.45f, 0.35f, 2.1f), ("Platz 2", -2.05f, -1.25f, -0.45f, 0.35f, 2.1f),
                ("Platz 3", 4.50f, 5.60f, 2.25f, 3.05f, 2.1f), ("Amboss Nord", -3.35f, -2.35f, 0.05f, 1.35f, 2.1f), ("Vor der Werkbank", -1.30f, -0.20f, 3.30f, 4.00f, 2.0f),
                ("Vor den Kaufplätzen", 0.10f, 1.80f, -1.05f, 0.35f, 2.0f), ("Stufe 3 im Flügel", 4.05f, 6.60f, -1.25f, 1.80f, 2.4f),
                ("Hammerweg", -4.40f, -3.45f, -0.70f, 0.55f, 9f), // erst ab 0,95 m: dort schwingt an Platz 1 der Hammer, auch bei kleinen Figuren
            };
            foreach (var gekauft in new[] { false, true })
                foreach (var teil in Sichtbar(m, gekauft))
                    foreach (var p in Proben(teil.Ecken, 0.05f))
                        foreach (var z in zonen)
                            if (p.X > z.X0 && p.X < z.X1 && p.Z > z.Z0 && p.Z < z.Z1 && p.Y > (z.Name == "Hammerweg" ? 0.95f : 0.33f) && p.Y < z.Y1
                                && !(z.Name == "Platz 2" && teil.Knoten.StartsWith("Blasebalg")))
                                throw new Exception($"{teil.Knoten} steht in {z.Name}: {p}");
        }),
        ("Schmiede-Ausstattung: nichts steckt in Wand, Esse, Schleifbock oder auf einem Kaufplatz", () =>
        {
            var m = Lesen(Schmiedmodell.Ausstattung);
            var haus = Lesen(Schmiedmodell.Zwei);
            // Feste Körper im Raum (je zusammenhängendes Stück, die Steine sind Quader) und die Kästen der Kaufplätze
            var koerper = haus.Teile.Where(t => t.Knoten is "Esse" or "Rauchfang" or "Schleifbock").SelectMany(t => Stuecke(t.Ecken).Select(s => (t.Knoten, Kasten: Kasten(s))))
                .Concat(haus.Teile.Where(t => t.Knoten.StartsWith("Einrichtung_")).GroupBy(t => t.Knoten).Select(g => (Knoten: g.Key, Kasten: Kasten(g.SelectMany(t => t.Ecken)))))
                .ToList();
            Pruefe.Wahr(koerper.Any(k => k.Knoten == "Einrichtung_Loeschfass") && koerper.Any(k => k.Knoten == "Esse"), "Kaufplätze und Esse gefunden");
            foreach (var teil in m.Teile)
                for (var i = 0; i + 2 < teil.Ecken.Length; i += 3)
                {
                    var ecken = teil.Ecken.AsSpan(i, 3).ToArray();
                    var (lo, hi) = Kasten(ecken);
                    var nahe = koerper.Where(k => Ueberlappen((lo, hi), k.Kasten, -Spiel) && !(k.Knoten == "Einrichtung_Blasebalg" && teil.Knoten.StartsWith("Blasebalg"))
                        && !(k.Knoten == "Einrichtung_Schuerzen" && teil.Knoten == "Schuerzen")).ToList(); // die neuen Netze ersetzen diese beiden
                    var innen = Innen.Any(k => Vector3.Min(lo, k.Von - new Vector3(Spiel)) == k.Von - new Vector3(Spiel) && Vector3.Max(hi, k.Bis + new Vector3(Spiel)) == k.Bis + new Vector3(Spiel));
                    if (innen && nahe.Count == 0) continue;
                    foreach (var p in Proben(ecken, 0.02f))
                    {
                        if (!innen && Innen.All(k => (p - Vector3.Clamp(p, k.Von, k.Bis)).Length() > Spiel)) throw new Exception($"{teil.Knoten} steckt in Wand, Boden oder Decke: {p}");
                        foreach (var k in nahe)
                            if (Tiefe(p, k.Kasten) > Spiel) throw new Exception($"{teil.Knoten} steckt in {k.Knoten}: {p}, {Tiefe(p, k.Kasten) * 1000:0} mm");
                    }
                }
        }),
        ("Schmiede-Ausstattung: nichts schwebt (jedes Stück hängt über berührende Stücke am Raum)", () =>
        {
            var m = Lesen(Schmiedmodell.Ausstattung);
            var haus = Lesen(Schmiedmodell.Zwei);
            var raum = haus.Teile.Where(t => (t.Pfad.StartsWith("Raum_Werk") || t.Knoten is "Stufe2" or "Nahdetails" or "Decke_Werk")
                && t.Knoten != "Grundausstattung" && !t.Knoten.StartsWith("Einrichtung_")).SelectMany(t => Enumerable.Range(0, t.Ecken.Length / 3).Select(i => t.Ecken.AsSpan(i * 3, 3).ToArray()))
                .Select(e => (Ecken: e, Kasten: Kasten(e))).ToList();
            foreach (var gekauft in new[] { false, true })
            {
                var stuecke = Sichtbar(m, gekauft).SelectMany(t => Stuecke(t.Ecken).Select(s => (t.Knoten, Ecken: s, Kasten: Kasten(s)))).ToList();
                var haengt = new bool[stuecke.Count];
                var offen = new Stack<int>();
                for (var i = 0; i < stuecke.Count; i++)
                {
                    var a = stuecke[i];
                    if (!raum.Any(r => Ueberlappen(a.Kasten, r.Kasten, Spiel) && Beruehrt(a.Ecken, r.Ecken))) continue;
                    haengt[i] = true;
                    offen.Push(i);
                }
                while (offen.TryPop(out var i))
                    for (var j = 0; j < stuecke.Count; j++)
                        if (!haengt[j] && Ueberlappen(stuecke[i].Kasten, stuecke[j].Kasten, Spiel) && Beruehrt(stuecke[i].Ecken, stuecke[j].Ecken))
                        {
                            haengt[j] = true;
                            offen.Push(j);
                        }
                var frei = Enumerable.Range(0, stuecke.Count).Where(i => !haengt[i]).Select(i => $"{stuecke[i].Knoten} {stuecke[i].Kasten.Lo}..{stuecke[i].Kasten.Hi}").ToList();
                Pruefe.Wahr(frei.Count == 0, $"{(gekauft ? "gekauft" : "ohne Kauf")}: {frei.Count} Stücke schweben, z. B. {string.Join("; ", frei.Take(3))}");
            }
        }),
        ("Schmiede-Ausstattung: der Riemen hängt am Hebel beider Bälge, der Griff am Riemen (das Spiel verstellt beide)", () =>
        {
            var m = Lesen(Schmiedmodell.Ausstattung);
            var oben = m.Orte["Ausstattung_Riemen"];
            var (riemenLo, riemenHi) = Kasten(m.Teile.Where(t => t.Knoten == "Ausstattung_Riemen").SelectMany(t => t.Ecken));
            var (griffLo, griffHi) = Kasten(m.Teile.Where(t => t.Knoten == "Ausstattung_Griff").SelectMany(t => t.Ecken));
            Pruefe.Wahr(MathF.Abs(riemenHi.Y - oben.Y) < 0.001f && MathF.Abs((riemenLo.X + riemenHi.X) / 2 - oben.X) < 0.001f && MathF.Abs((riemenLo.Z + riemenHi.Z) / 2 - oben.Z) < 0.001f,
                $"Riemen hängt senkrecht unter seinem Ursprung: {riemenLo}..{riemenHi}, Ursprung {oben}");
            Pruefe.Wahr(riemenLo.Y < griffHi.Y && riemenLo.Y > griffHi.Y - 0.03f && new Vector2((griffLo.X + griffHi.X) / 2 - oben.X, (griffLo.Z + griffHi.Z) / 2 - oben.Z).Length() < 0.005f,
                $"Riemen reicht in den Griff darunter: Griff {griffLo}..{griffHi}");
            foreach (var balg in new[] { "Blasebalg_Klein", "Blasebalg_Gross" })
                Pruefe.Wahr(m.Teile.Where(t => t.Knoten == balg).SelectMany(t => Stuecke(t.Ecken)).Select(Kasten).Any(k => Tiefe(oben, k) > -0.001f), balg + ": der Aufhängepunkt liegt im Hebel");
        }),
        ("Schmiede-Ausstattung: die Luppen liegen nebeneinander, keine in der anderen", () =>
        {
            var m = Lesen(Schmiedmodell.Ausstattung);
            // Die drei Luppen liegen auf zwei Balken am Boden vor dem Gestell der Stabeisen
            var luppen = m.Teile.Where(t => t.Knoten == "Ausstattung_Halle" && t.Stoff == "schmied_sammelbild").SelectMany(t => Stuecke(t.Ecken))
                .Where(s => Kasten(s) is var (lo, hi) && lo.X > 1.40f && hi.X < 1.85f && hi.Y < 0.75f && lo.Z > 3.1f && hi.Z < 4.2f).ToList();
            Pruefe.Gleich(3, luppen.Count, "Luppen");
            for (var i = 0; i < luppen.Count; i++)
                for (var j = 0; j < luppen.Count; j++)
                    if (i != j && Eindringen(luppen[i], luppen[j]) is var tief && tief > Spiel)
                        throw new Exception($"Luppe {i + 1} steckt {tief * 1000:0} mm in Luppe {j + 1}");
        }),
        ("Schmiede-Ausstattung: ohne Zug hängt der Griff senkrecht; wer zieht, hat Riemen und Griff als einen geraden Zug in der Hand, höchstens 22 Grad", () =>
        {
            var m = Lesen(Schmiedmodell.Ausstattung);
            var aufhaengung = m.Orte["Ausstattung_Riemen"];
            var (griffLo, griffHi) = Kasten(m.Teile.Where(t => t.Knoten == "Ausstattung_Griff").SelectMany(t => t.Ecken));
            var (riemenLo, _) = Kasten(m.Teile.Where(t => t.Knoten == "Ausstattung_Riemen").SelectMany(t => t.Ecken));
            var oben = new Vector3((griffLo.X + griffHi.X) / 2, griffHi.Y, (griffLo.Z + griffHi.Z) / 2); // wie das Spiel: Oberkante, halbe Höhe, Länge des Riemens
            var (halb, lang) = ((griffHi.Y - griffLo.Y) / 2, aufhaengung.Y - riemenLo.Y);
            foreach (var volk in Enum.GetValues<Volk>())
                foreach (var frau in new[] { false, true })
                {
                    var wer = $"{volk} {(frau ? "Frau" : "Mann")}";
                    foreach (var ohne in new[] { "Stehen", "Gebeugt", "Haemmern" })
                        Pruefe.Wahr(Schmiedmodell.BalgGriffHand(volk, frau, ohne) is null, $"{wer}: {ohne} zieht nicht");
                    var ruhe = Schmiedmodell.BalgZug(aufhaengung, null, griffHi.Y, halb, lang);
                    Pruefe.Wahr(ruhe.Drehung.IsIdentity && ruhe.Riemen == lang && (ruhe.GriffOben - oben).Length() < 0.001f, wer + ": ohne Zug senkrecht wie gebaut");

                    if (Schmiedmodell.BalgGriffHand(volk, frau, "Blasebalg") is not { } hand) continue; // Orks: senkrecht
                    var zug = Schmiedmodell.BalgZug(aufhaengung, hand, griffHi.Y, halb, lang);
                    // Wie im Spiel: der Riemen dreht um seinen Aufhängepunkt und wird länger, der Griff dreht mit und rückt mit seiner Oberkante
                    Vector3 Griff(Vector3 p) => zug.GriffOben + Vector3.Transform(p - oben, zug.Drehung);
                    Vector3 Riemen(Vector3 p) => aufhaengung + Vector3.Transform((p - aufhaengung) * new Vector3(1, zug.Riemen / lang, 1), zug.Drehung);
                    var ziel = new Vector3(aufhaengung.X + hand.X, hand.Y, aufhaengung.Z + hand.Z);
                    var richtung = Vector3.Normalize(ziel - aufhaengung);
                    float Neben(Vector3 p) => Vector3.Cross(p - aufhaengung, richtung).Length();
                    float Weit(Vector3 p) => Vector3.Dot(p - aufhaengung, richtung);
                    var mitte = Griff(oben - new Vector3(0, halb, 0)); // 1 cm über der Hand: so weit reicht der Riemen in den Griff
                    var (griffOben, griffUnten, riemenEnde) = (Griff(oben), Griff(oben - new Vector3(0, 2 * halb, 0)), Riemen(new(aufhaengung.X, riemenLo.Y, aufhaengung.Z)));
                    Pruefe.Wahr((mitte - ziel).Length() < 0.012f, $"{wer}: Griffmitte {mitte} an der Hand {ziel}");
                    Pruefe.Wahr(Neben(griffOben) < 0.001f && Neben(griffUnten) < 0.001f && Neben(riemenEnde) < 0.001f, $"{wer}: Riemen und Griff auf einer Linie");
                    Pruefe.Wahr(Weit(riemenEnde) - Weit(griffOben) is >= 0 and < 0.03f, $"{wer}: der Riemen reicht in den Griff");
                    var winkel = MathF.Acos(Vector3.Dot(richtung, -Vector3.UnitY)) * 180 / MathF.PI;
                    Pruefe.Wahr(MathF.Round(winkel) <= 22, $"{wer}: {winkel:0.0} Grad schräg");
                }
        }),
        ("Schmiede-Ausstattung: jede Laterne hat vier Scheiben, die das Spiel als Laterne erkennt", () =>
        {
            var m = Lesen(Schmiedmodell.Ausstattung);
            // Scheiben = zusammenhängende Glut-Flächen (gemeinsame Ecken), wie in Stadtansicht.Feuer.cs: höchstens 1 cm dick, 14–18 cm breit, 20–26 cm hoch,
            // alle vier weniger als 16 cm auseinander (sonst gruppiert das Spiel sie nicht und eine Scheibe bliebe glühend)
            var scheiben = new List<(Vector3 Mitte, Vector3 Groesse)>();
            foreach (var teil in m.Teile.Where(t => t.Stoff == "Glut"))
            {
                var gruppen = new List<List<Vector3>>();
                for (var i = 0; i + 2 < teil.Ecken.Length; i += 3)
                {
                    var dreieck = teil.Ecken.Skip(i).Take(3).ToList();
                    var treffer = gruppen.Where(g => g.Any(e => dreieck.Any(d => (d - e).Length() < 1e-4f))).ToList();
                    foreach (var g in treffer.Skip(1)) { treffer[0].AddRange(g); gruppen.Remove(g); }
                    if (treffer.Count > 0) treffer[0].AddRange(dreieck); else gruppen.Add(dreieck);
                }
                foreach (var g in gruppen)
                {
                    var (lo, hi) = (g.Aggregate(Vector3.Min), g.Aggregate(Vector3.Max));
                    scheiben.Add(((lo + hi) / 2, hi - lo));
                }
            }
            Pruefe.Gleich(4 * m.Lichter.Count, scheiben.Count, "nur Laternenscheiben als Glut");
            foreach (var (name, (ort, _)) in m.Lichter)
            {
                var vier = scheiben.Where(s => (s.Mitte - ort).Length() < 0.15f).ToList();
                Pruefe.Gleich(4, vier.Count, name + ": vier Scheiben um das Licht");
                foreach (var (mitte, g) in vier)
                {
                    Pruefe.Wahr(MathF.Min(g.X, g.Z) < 0.01f && MathF.Max(g.X, g.Z) is >= 0.14f and <= 0.18f && g.Y is >= 0.2f and <= 0.26f, $"{name}: Scheibe {g}");
                    Pruefe.Wahr(vier.All(s => new Vector2(s.Mitte.X - mitte.X, s.Mitte.Z - mitte.Z).Length() < 0.16f), name + ": Scheiben weniger als 16 cm auseinander");
                }
            }
        }),
    };
}
