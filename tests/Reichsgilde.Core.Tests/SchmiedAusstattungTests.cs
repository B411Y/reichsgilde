using System.Numerics;
using System.Text.Json;
using Reichsgilde;

/// <summary>Die feine Einrichtung der Schmiede Stufe 2 (<c>innen/schmied_s2_ausstattung.glb</c>, Stadtansicht.SchmiedAusstattung.cs), gemessen am Netz.</summary>
static class SchmiedAusstattungTests
{
    sealed record Teil(string Knoten, string Stoff, Vector3[] Ecken); // je drei Ecken ein Dreieck, im Maß des Raums

    sealed record Modell(List<string> Namen, List<Teil> Teile, Dictionary<string, (Vector3 Ort, string Art)> Lichter, HashSet<string> Stoffe, HashSet<string> Verschoben);

    static string Modelle() => Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft()))!, "assets", "modelle");

    static Modell Lesen(string datei)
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
        var modell = new Modell(new(), new(), new(), stoffnamen.ToHashSet(), new());
        foreach (var k in j.GetProperty("nodes").EnumerateArray())
        {
            var name = k.TryGetProperty("name", out var n) ? n.GetString()! : "";
            modell.Namen.Add(name);
            var versatz = k.TryGetProperty("translation", out var t) ? new Vector3(t[0].GetSingle(), t[1].GetSingle(), t[2].GetSingle()) : Vector3.Zero;
            if (versatz != Vector3.Zero || k.TryGetProperty("rotation", out _) || k.TryGetProperty("scale", out _) || k.TryGetProperty("matrix", out _)) modell.Verschoben.Add(name);
            if (k.TryGetProperty("extras", out var extras) && extras.TryGetProperty("art", out var art)) modell.Lichter[name] = (versatz, art.GetString()!);
            if (!k.TryGetProperty("mesh", out var m)) continue;
            foreach (var p in j.GetProperty("meshes")[m.GetInt32()].GetProperty("primitives").EnumerateArray())
            {
                var (ea, es, ez, _) = Zugriff(p.GetProperty("attributes").GetProperty("POSITION").GetInt32());
                var orte = Enumerable.Range(0, ez).Select(i => new Vector3(BitConverter.ToSingle(bytes, ea + i * es), BitConverter.ToSingle(bytes, ea + i * es + 4), BitConverter.ToSingle(bytes, ea + i * es + 8))).ToArray();
                var (ia, ischritt, izahl, ityp) = Zugriff(p.GetProperty("indices").GetInt32());
                var ecken = Enumerable.Range(0, izahl).Select(i => orte[ityp switch { 5121 => bytes[ia + i * ischritt], 5123 => BitConverter.ToUInt16(bytes, ia + i * ischritt), _ => BitConverter.ToInt32(bytes, ia + i * ischritt) }]).ToArray();
                modell.Teile.Add(new Teil(name, stoffnamen[p.GetProperty("material").GetInt32()], ecken));
            }
        }
        return modell;
    }

    static readonly string[] Netze = { "Ausstattung_Halle", "Ausstattung_Fluegel", "Blasebalg_Klein", "Blasebalg_Gross", "Schuerzen" };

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

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Schmiede-Ausstattung: Knoten, Laternen und Stoffe des Raums, Netze ohne Versatz", () =>
        {
            var m = Lesen(Schmiedmodell.Ausstattung);
            var haus = Lesen(Schmiedmodell.Zwei);
            Pruefe.Gleich(string.Join(",", Netze.Append("Licht_10").Append("Licht_9").Order(StringComparer.Ordinal)), string.Join(",", m.Namen.Order(StringComparer.Ordinal)), "Knoten");
            foreach (var netz in Netze) Pruefe.Wahr(!m.Verschoben.Contains(netz), netz + " steht ohne Versatz im Raum (wird an die Stelle des alten Netzes gehängt)");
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
        ("Schmiede-Ausstattung: Dreiecke unter der Grenze (mit den Büchern unter 10 000)", () =>
        {
            var m = Lesen(Schmiedmodell.Ausstattung);
            foreach (var gekauft in new[] { false, true })
            {
                var dreiecke = Sichtbar(m, gekauft).Sum(t => t.Ecken.Length / 3);
                Pruefe.Wahr(dreiecke <= 6300, $"{(gekauft ? "gekauft" : "ohne Kauf")}: {dreiecke} Dreiecke"); // Bücher im Spiel: rund 3 670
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
            };
            foreach (var gekauft in new[] { false, true })
                foreach (var teil in Sichtbar(m, gekauft))
                    foreach (var p in Proben(teil.Ecken, 0.05f))
                        foreach (var z in zonen)
                            if (p.X > z.X0 && p.X < z.X1 && p.Z > z.Z0 && p.Z < z.Z1 && p.Y > 0.33f && p.Y < z.Y1 && !(z.Name == "Platz 2" && teil.Knoten.StartsWith("Blasebalg")))
                                throw new Exception($"{teil.Knoten} steht in {z.Name}: {p}");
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
