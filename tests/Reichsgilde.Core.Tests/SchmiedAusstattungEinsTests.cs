using System.Numerics;
using System.Text.Json;
using Reichsgilde;
using Reichsgilde.Core;

/// <summary>Die Einrichtung der Schmiede Stufe 1 (<c>innen/schmied_s1_ausstattung.glb</c>, Stadtansicht.SchmiedAusstattungEins.cs), gemessen am Netz.</summary>
static class SchmiedAusstattungEinsTests
{
    /// <summary>Ein Knoten: Ursprung im Raum, Elternknoten, Ecken (je drei ein Dreieck, im Maß des Raums), Stoffnummer,
    /// zweite Form (leer ohne), Drehung um die Hochachse in Grad; Rein: weder er noch ein Elternknoten ist gekippt oder skaliert, kein Elternknoten gedreht.</summary>
    sealed record Teil(string Name, Vector3 Ort, string? Eltern, Vector3[] Ecken, int Stoff, Vector3[] Zu, float Grad, bool Rein);

    static string Ordner() => Path.Combine(Path.GetDirectoryName(Path.GetDirectoryName(Datenpfad.Wirtschaft()))!, "assets", "modelle");

    static (JsonElement Json, List<Teil> Teile) Lesen(string datei)
    {
        var bytes = File.ReadAllBytes(Path.Combine(Ordner(), datei + ".glb"));
        var lang = BitConverter.ToInt32(bytes, 12);
        var j = JsonDocument.Parse(new ReadOnlyMemory<byte>(bytes, 20, lang)).RootElement;
        var (knoten, teile) = (j.GetProperty("nodes"), new List<Teil>());
        void Lauf(int nr, Vector3 ort, string? eltern, bool rein)
        {
            var k = knoten[nr];
            if (k.TryGetProperty("translation", out var t)) ort += new Vector3(t[0].GetSingle(), t[1].GetSingle(), t[2].GetSingle());
            rein &= !k.TryGetProperty("scale", out _) && !k.TryGetProperty("matrix", out _);
            var grad = 0f;
            if (k.TryGetProperty("rotation", out var r))
            {
                grad = 2 * MathF.Atan2(r[1].GetSingle(), r[3].GetSingle()) * 180 / MathF.PI;
                rein &= MathF.Abs(r[0].GetSingle()) + MathF.Abs(r[2].GetSingle()) < 1e-4f;
            }
            var zu = new List<Vector3>();
            var (name, ecken, stoff) = (k.TryGetProperty("name", out var n) ? n.GetString()! : "", new List<Vector3>(), -1);
            if (k.TryGetProperty("mesh", out var m))
                foreach (var p in j.GetProperty("meshes")[m.GetInt32()].GetProperty("primitives").EnumerateArray())
                {
                    stoff = p.GetProperty("material").GetInt32();
                    var (oa, os, _, _) = Zugriff(p.GetProperty("attributes").GetProperty("POSITION").GetInt32(), 12);
                    var za = p.TryGetProperty("targets", out var formen) ? Zugriff(formen[0].GetProperty("POSITION").GetInt32(), 12) : default;
                    var (ia, _, zahl, typ) = Zugriff(p.GetProperty("indices").GetInt32(), 0);
                    for (var i = 0; i < zahl; i++)
                    {
                        var ecke = typ switch { 5121 => bytes[ia + i], 5123 => BitConverter.ToUInt16(bytes, ia + 2 * i), _ => BitConverter.ToInt32(bytes, ia + 4 * i) };
                        Vector3 Punkt(int e) => new(BitConverter.ToSingle(bytes, e), BitConverter.ToSingle(bytes, e + 4), BitConverter.ToSingle(bytes, e + 8));
                        ecken.Add(ort + Punkt(oa + os * ecke));
                        if (za.Schritt > 0) zu.Add(ecken[^1] + Punkt(za.Anfang + za.Schritt * ecke));
                    }
                }
            teile.Add(new Teil(name, ort, eltern, ecken.ToArray(), stoff, zu.ToArray(), grad, rein));
            if (k.TryGetProperty("children", out var kinder)) foreach (var kind in kinder.EnumerateArray()) Lauf(kind.GetInt32(), ort, name, rein && grad == 0);
        }
        (int Anfang, int Schritt, int Zahl, int Typ) Zugriff(int nr, int breite)
        {
            var a = j.GetProperty("accessors")[nr];
            var v = j.GetProperty("bufferViews")[a.GetProperty("bufferView").GetInt32()];
            int Wert(JsonElement x, string name, int sonst) => x.TryGetProperty(name, out var w) ? w.GetInt32() : sonst;
            return (28 + lang + Wert(v, "byteOffset", 0) + Wert(a, "byteOffset", 0), Wert(v, "byteStride", breite), a.GetProperty("count").GetInt32(), a.GetProperty("componentType").GetInt32());
        }
        foreach (var w in j.GetProperty("scenes")[0].GetProperty("nodes").EnumerateArray()) Lauf(w.GetInt32(), Vector3.Zero, null, true);
        return (j, teile);
    }

    /// <summary>Je Netz die Dreiecke mit Ort und Ecknormale (nur Dateien aus bau.py: Fließkommazahlen dicht hintereinander, Indizes 16 oder 32 Bit).</summary>
    static IEnumerable<(string Name, List<(Vector3 Ort, Vector3 Normale)[]> Flaechen)> Normalen(string pfad)
    {
        var bytes = File.ReadAllBytes(pfad);
        var lang = BitConverter.ToInt32(bytes, 12);
        var j = JsonDocument.Parse(new ReadOnlyMemory<byte>(bytes, 20, lang)).RootElement;
        (int Anfang, JsonElement A) Feld(int nr)
        {
            var a = j.GetProperty("accessors")[nr];
            return (28 + lang + j.GetProperty("bufferViews")[a.GetProperty("bufferView").GetInt32()].GetProperty("byteOffset").GetInt32(), a);
        }
        Vector3 Punkt(int e) => new(BitConverter.ToSingle(bytes, e), BitConverter.ToSingle(bytes, e + 4), BitConverter.ToSingle(bytes, e + 8));
        foreach (var netz in j.GetProperty("meshes").EnumerateArray())
        {
            var p = netz.GetProperty("primitives")[0];
            var (ort, normale, index) = (Feld(p.GetProperty("attributes").GetProperty("POSITION").GetInt32()), Feld(p.GetProperty("attributes").GetProperty("NORMAL").GetInt32()), Feld(p.GetProperty("indices").GetInt32()));
            var kurz = index.A.GetProperty("componentType").GetInt32() == 5123;
            var ecken = Enumerable.Range(0, index.A.GetProperty("count").GetInt32()).Select(i => kurz ? BitConverter.ToUInt16(bytes, index.Anfang + 2 * i) : BitConverter.ToInt32(bytes, index.Anfang + 4 * i))
                .Select(e => (Punkt(ort.Anfang + 12 * e), Punkt(normale.Anfang + 12 * e))).ToArray();
            yield return (netz.GetProperty("name").GetString()!, ecken.Chunk(3).ToList());
        }
    }

    static Teil Finde(List<Teil> teile, string name) => teile.Single(t => t.Name == name);

    static (Vector3 Lo, Vector3 Hi) Kasten(IEnumerable<Vector3> ecken) => ecken.Aggregate((Lo: new Vector3(float.MaxValue), Hi: new Vector3(float.MinValue)),
        (k, e) => (Vector3.Min(k.Lo, e), Vector3.Max(k.Hi, e)));

    /// <summary>Punkte auf den Dreiecken, höchstens 4 cm auseinander.</summary>
    static IEnumerable<Vector3> Proben(Vector3[] ecken)
    {
        for (var i = 0; i + 2 < ecken.Length; i += 3)
        {
            Vector3 a = ecken[i], b = ecken[i + 1], c = ecken[i + 2];
            var n = Math.Max(1, (int)MathF.Ceiling(Math.Max((b - a).Length(), Math.Max((c - a).Length(), (c - b).Length())) / 0.04f));
            for (var u = 0; u <= n; u++)
                for (var v = 0; v <= n - u; v++) yield return a + (b - a) * (u / (float)n) + (c - a) * (v / (float)n);
        }
    }

    /// <summary>Teile mit Fernstufen und die ohne (Glut, Rauchfang und Wasser gibt es nur einmal).</summary>
    static readonly string[] MitFern =
    [
        "Esse", "Ausstattung_Amboss", "Ausstattung_Werkbank", "Ausstattung_Stabeisen", "Ausstattung_Kohle", "Ausstattung_Trog", "Ausstattung_Zangen",
        "Blasebalg_Gestell", "Blasebalg_Hebel", "Blasebalg_Zug", "Blasebalg_Koerper", "Blasebalg_Oberbrett", "Blasebalg_Falten", "Blasebalg_Griff", "Blasebalg_Riemen",
    ], OhneFern = ["Glutbett", "Rauchfang", "Ausstattung_Trog_Wasser"];

    /// <summary>Um wie viel Grad jemand am Platz mit dieser Drehung am Ziel vorbeischaut (Figuren schauen nach −Z, wie Godots Kameras).</summary>
    static float Vorbei(Vector3 platz, float grad, Vector3 ziel)
    {
        var (w, d) = (grad * MathF.PI / 180, Vector3.Normalize((ziel - platz) with { Y = 0 }));
        return MathF.Acos(Math.Clamp(Vector3.Dot(new Vector3(-MathF.Sin(w), 0, -MathF.Cos(w)), d), -1, 1)) * 180 / MathF.PI;
    }

    // Der Blasebalg (tools/modelle/schmied_s1_ausstattung/balg.py): Achse 13° schräg im Raum, das Oberbrett dreht sich zum Schließen 10° um sein Scharnier
    static readonly Vector3 BalgLaengs = new(MathF.Cos(13 * MathF.PI / 180), 0, MathF.Sin(13 * MathF.PI / 180)), BalgAchse = new(-BalgLaengs.Z, 0, BalgLaengs.X);

    static Vector3 Schliessen(Vector3 p, Vector3 scharnier) => scharnier + Vector3.Transform(p - scharnier, Quaternion.CreateFromAxisAngle(BalgAchse, -10 * MathF.PI / 180));

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Schmiede 1, Einrichtung: alle Teile da, Fernstufen als Kinder mit demselben Stoff und weniger Dreiecken", () =>
        {
            var (_, teile) = Lesen(Schmiedmodell.AusstattungEins);
            Pruefe.Gleich(string.Join(",", MitFern.SelectMany(n => new[] { n, n + "_40", n + "_15" }).Concat(OhneFern).Order(StringComparer.Ordinal)),
                string.Join(",", teile.Select(t => t.Name).Order(StringComparer.Ordinal)), "Knoten");
            foreach (var name in MitFern)
            {
                var nah = Finde(teile, name);
                var (mittel, grob) = (Finde(teile, name + "_40"), Finde(teile, name + "_15"));
                Pruefe.Wahr(nah.Eltern is null && mittel.Eltern == name && grob.Eltern == name, name + ": die Fernstufen hängen am Teil");
                Pruefe.Wahr(mittel.Stoff == nah.Stoff && grob.Stoff == nah.Stoff, name + ": ein Stoff für alle Stufen");
                Pruefe.Wahr(nah.Ecken.Length > mittel.Ecken.Length && mittel.Ecken.Length > grob.Ecken.Length, name + ": jede Stufe hat weniger Dreiecke");
            }
        }),
        ("Schmiede 1, Einrichtung: Esse, Rauchfang und Glutbett ersetzen gleichnamige Knoten des Hauses ohne Versatz und etwa im alten Umriss", () =>
        {
            var (haus, neu) = (Lesen(Schmiedmodell.Eins).Teile, Lesen(Schmiedmodell.AusstattungEins).Teile);
            foreach (var name in Schmiedmodell.AusstattungEinsTausch.Append(Schmiedmodell.AusstattungEinsGlut))
            {
                var (alt, teil) = (Finde(haus, name), Finde(neu, name));
                Pruefe.Wahr(alt.Eltern == "Raum_Werk" && alt.Ort == Vector3.Zero && teil.Ort == Vector3.Zero, name + " steht ohne Versatz im Werkraum");
                var (a, b) = (Kasten(alt.Ecken), Kasten(teil.Ecken));
                var weg = Vector3.Max(Vector3.Abs(a.Lo - b.Lo), Vector3.Abs(a.Hi - b.Hi));
                Pruefe.Wahr(MathF.Max(weg.X, weg.Z) < 0.1f && weg.Y < 0.16f, $"{name}: Umriss weicht um {weg} ab");
            }
            Pruefe.Wahr(!haus.Any(t => t.Name.StartsWith("Ausstattung_") || t.Name.StartsWith("Blasebalg_")), "die neuen Teile gibt es im Haus noch nicht");
        }),
        ("Schmiede 1, Einrichtung: Arbeitsplatz und Werkstück stehen am Amboss", () =>
        {
            var (haus, neu) = (Lesen(Schmiedmodell.Eins).Teile, Lesen(Schmiedmodell.AusstattungEins).Teile);
            var amboss = Kasten(Finde(neu, "Ausstattung_Amboss").Ecken);
            var orte = Schmiedmodell.AusstattungEinsAnker.ToDictionary(a => a.Anker, a => a.Ort);
            foreach (var (name, ort) in orte)
            {
                var alt = Finde(haus, name);
                Pruefe.Wahr(alt.Eltern == "Raum_Werk" && Finde(haus, "Raum_Werk").Ort == Vector3.Zero, name + " hängt am Werkraum im Ursprung");
                Pruefe.Wahr(alt.Rein && Finde(haus, "Raum_Werk").Rein && Finde(haus, "Raum_Werk").Grad == 0, name + ": Werkraum weder gedreht noch skaliert, der Code setzt den Anker im Maß des Raums");
                Pruefe.Wahr(MathF.Abs(alt.Ort.Y - ort.Y) < 0.001f, name + " bleibt auf seiner Höhe");
            }
            var stueck = orte["Werkstueck_1"];
            Pruefe.Wahr(stueck.X > amboss.Lo.X && stueck.X < amboss.Hi.X && stueck.Z > amboss.Lo.Z && stueck.Z < amboss.Hi.Z, "das Werkstück liegt über dem Amboss");
            Pruefe.Wahr(stueck.Y - amboss.Hi.Y is > 0.03f and < 0.05f, $"Mitte des Werkstücks {stueck.Y - amboss.Hi.Y:0.000} m über der Bahn");
            var abstand = (orte["Arbeit_1_Haemmern"] - stueck) with { Y = 0 };
            Pruefe.Wahr(abstand.Length() is > 0.6f and < 0.9f, $"der Schmied steht {abstand.Length():0.00} m vom Werkstück");
            // Er schaut zum Werkstück, wie am alten Platz; mit umgedrehtem Vorzeichen oder Rücken zum Amboss fiele der Test
            var (platz, grad) = (orte["Arbeit_1_Haemmern"], Schmiedmodell.AusstattungEinsAnker.Single(a => a.Anker == "Arbeit_1_Haemmern").Grad);
            var altPlatz = Finde(haus, "Arbeit_1_Haemmern");
            Pruefe.Wahr(Vorbei(altPlatz.Ort, altPlatz.Grad, Finde(haus, "Werkstueck_1").Ort) < 2, "alter Platz: Blick genau auf das Werkstück, die Richtung ist richtig gerechnet");
            Pruefe.Wahr(Vorbei(platz, grad, stueck) < 20, $"der Schmied schaut {Vorbei(platz, grad, stueck):0} Grad am Werkstück vorbei");
            Pruefe.Wahr(Vorbei(platz, grad + 180, stueck) > 150 && Vorbei(platz, -grad, stueck) > 60, "Gegenprobe: +150 und +30 Grad fallen durch");
        }),
        ("Schmiede 1, Einrichtung: Türen, Treppe, Fenster und Arbeitsplätze bleiben frei", () =>
        {
            var (haus, neu) = (Lesen(Schmiedmodell.Eins).Teile, Lesen(Schmiedmodell.AusstattungEins).Teile);
            // X von/bis, Z von/bis, Höhe von/bis; der Boden liegt bei 0,314
            var zonen = new List<(string Name, Vector3 Lo, Vector3 Hi)>
            {
                ("Weg vom Tor in den Raum", new(-5.21f, 0.33f, 1.80f), new(-2.99f, 2.4f, 4.80f)), ("Weg zum Hoftor", new(-0.90f, 0.33f, 1.20f), new(2.10f, 2.4f, 2.13f)),
                ("Hintertür", new(-5.54f, 0.33f, -1.80f), new(-4.58f, 2.4f, -0.60f)), ("Weg zur Hintertür", new(-5.60f, 0.33f, -0.60f), new(-4.30f, 2.4f, 4.70f)),
                ("Platz 1", new(-3.765f, 0.33f, 1.204f), new(-3.265f, 2.1f, 1.704f)), ("Platz 2", new(-1.90f, 0.33f, -0.10f), new(-1.40f, 2.1f, 0.265f)),
            };
            var treppe = Kasten(Finde(haus, "Tuer_Werk_Lager").Ecken);
            zonen.Add(("Treppe", treppe.Lo with { Y = 0.95f }, treppe.Hi with { Y = 2.45f }));
            foreach (var fenster in haus.Where(t => t.Name is "Licht_3" or "Licht_4" or "Licht_5" or "Licht_6"))
                zonen.Add(("vor dem Fenster " + fenster.Name, fenster.Ort - new Vector3(0.5f, 0.2f, 0.5f), fenster.Ort + new Vector3(0.5f)));
            foreach (var teil in neu)
                foreach (var p in Proben(teil.Ecken))
                    foreach (var z in zonen)
                        if (p == Vector3.Clamp(p, z.Lo, z.Hi)) throw new Exception($"{teil.Name} steht in {z.Name}: {p}");
        }),
        ("Schmiede 1, Einrichtung: nichts ragt aus dem Raum, alles Stehende steht auf dem Boden", () =>
        {
            var neu = Lesen(Schmiedmodell.AusstattungEins).Teile;
            foreach (var teil in neu)
            {
                var (lo, hi) = Kasten(teil.Ecken);
                Pruefe.Wahr(lo.X > -7.07f && hi.X < 1.97f && lo.Z > -1.82f && hi.Z < 4.71f && lo.Y > 0.29f && hi.Y < 3.64f, $"{teil.Name} ragt aus dem Raum: {lo} bis {hi}");
                if (teil.Name.Split('_') is ["Ausstattung", "Amboss" or "Werkbank" or "Stabeisen" or "Kohle" or "Trog", ..] && teil.Name != "Ausstattung_Trog_Wasser" || teil.Name.StartsWith("Blasebalg_Gestell"))
                    Pruefe.Wahr(MathF.Abs(lo.Y - 0.31f) < 0.01f, $"{teil.Name} steht auf dem Boden, nicht bei {lo.Y:0.000}");
            }
        }),
        ("Schmiede 1, Einrichtung: der Blasebalg hält in jeder Stufe zusammen, Drehpunkte am eigenen Netz, noch keine Kopplung an die Hand", () =>
        {
            var neu = Lesen(Schmiedmodell.AusstattungEins).Teile;
            foreach (var stufe in new[] { "", "_40", "_15" })
            {
                foreach (var (a, b) in new[]
                         {
                             ("Hebel", "Gestell"), ("Zug", "Hebel"), ("Zug", "Oberbrett"), ("Riemen", "Hebel"), ("Riemen", "Griff"), ("Koerper", "Gestell"),
                             ("Oberbrett", "Koerper"), ("Falten", "Oberbrett"), ("Falten", "Koerper"),
                         })
                    Pruefe.Wahr(SchmiedAusstattungTests.Beruehrt(Finde(neu, $"Blasebalg_{a}{stufe}").Ecken, Finde(neu, $"Blasebalg_{b}{stufe}").Ecken), $"{a} berührt {b} (Stufe {stufe})");
                foreach (var name in new[] { "Hebel", "Zug", "Oberbrett", "Riemen" })
                {
                    var (ort, ecken) = (Finde(neu, "Blasebalg_" + name).Ort, Finde(neu, $"Blasebalg_{name}{stufe}").Ecken);
                    // Abstand zum Netz, nicht zum Umriss: der Drehpunkt liegt im Bolzen, am Knoten der Seile oder an der Brettkante
                    var weit = Proben(ecken).Min(p => (p - ort).Length());
                    Pruefe.Wahr(ort != Vector3.Zero && weit < 0.05f, $"{name}{stufe}: Drehpunkt {weit * 1000:0} mm vom Netz");
                }
            }
            Pruefe.Wahr(!neu.Any(t => t.Name is "Ausstattung_Griff" or "Ausstattung_Riemen"), "unter diesen Namen dreht SchmiedBalgGriffStellen sie zur Hand");
        }),
        ("Schmiede 1, Einrichtung: geschlossen liegen die Falten am gedrehten Oberbrett und am festen Unterbrett, ohne durch eines zu gehen", () =>
        {
            var neu = Lesen(Schmiedmodell.AusstattungEins).Teile;
            var scharnier = Finde(neu, "Blasebalg_Oberbrett").Ort;
            Pruefe.Wahr(neu.Where(t => t.Zu.Length > 0).Select(t => t.Name).Order(StringComparer.Ordinal).SequenceEqual(["Blasebalg_Falten", "Blasebalg_Falten_15", "Blasebalg_Falten_40"]), "nur die Falten haben eine zweite Form");
            foreach (var stufe in new[] { "", "_40", "_15" })
            {
                var falten = Finde(neu, "Blasebalg_Falten" + stufe);
                var boden = falten.Ecken.Min(e => e.Y);
                var weit = falten.Ecken.MaxBy(e => e.Y); // breites Ende, Unterseite des Oberbretts
                var steigung = (weit.Y - scharnier.Y) / Vector3.Dot(weit - scharnier, BalgLaengs);
                float Ueber(Vector3 p) => p.Y - scharnier.Y - steigung * Vector3.Dot(p - scharnier, BalgLaengs); // über der Unterseite des offenen Oberbretts
                var (oben, unten) = (0, 0);
                for (var i = 0; i < falten.Ecken.Length; i++)
                {
                    var (offen, zu) = (falten.Ecken[i], falten.Zu[i]);
                    var zurueck = scharnier + Vector3.Transform(zu - scharnier, Quaternion.CreateFromAxisAngle(BalgAchse, 10 * MathF.PI / 180));
                    Pruefe.Wahr(Ueber(offen) < 0.001f && Ueber(zurueck) < 0.001f && zu.Y > boden - 0.001f, $"Falten{stufe} gehen durch ein Brett: {offen} / {zu}");
                    // Ränder nur am breiten Teil suchen (ab 25 cm vom Scharnier), am schmalen liegen die Reihen zu dicht; das Leder steht am Rand bis 1 cm über, darum 3,5 mm Spiel
                    if (Vector3.Dot(offen - scharnier, BalgLaengs) < 0.25f) continue;
                    if (Ueber(offen) > -0.0035f) { oben++; Pruefe.Wahr((zu - Schliessen(offen, scharnier)).Length() < 0.001f, $"Falten{stufe}: Oberkante reißt ab bei {offen}"); }
                    if (offen.Y < boden + 0.0005f) { unten++; Pruefe.Wahr((zu - offen).Length() < 0.001f, $"Falten{stufe}: Unterkante wandert bei {offen}"); }
                }
                Pruefe.Wahr(oben >= 20 && unten >= 20, $"Ränder gefunden: {oben}, {unten}");
                var brett = Finde(neu, "Blasebalg_Oberbrett" + stufe).Ecken.Select(e => Schliessen(e, scharnier)).ToArray();
                Pruefe.Wahr(SchmiedAusstattungTests.Beruehrt(falten.Zu, brett), $"geschlossen: Falten{stufe} am Oberbrett");
            }
        }),
        ("Schmiede 1, Einrichtung: in den Fernstufen zeigt keine Fläche gegen ihre Ecknormalen", () =>
        {
            var pfad = Path.Combine(Ordner(), Schmiedmodell.AusstattungEins + ".glb");
            foreach (var (name, flaechen) in Normalen(pfad).Where(t => t.Name.EndsWith("_40") || t.Name.EndsWith("_15")))
            {
                var falsch = flaechen.Count(f => Vector3.Dot(Vector3.Cross(f[1].Ort - f[0].Ort, f[2].Ort - f[0].Ort), f[0].Normale + f[1].Normale + f[2].Normale) < 0);
                Pruefe.Gleich(0, falsch, name + ": verdrehte Dreiecke");
            }
        }),
        ("Schmiede 1, Einrichtung: die Vorladeliste nennt genau die Bilder des Modells, zusammen unter 21 MB", () =>
        {
            var (j, _) = Lesen(Schmiedmodell.AusstattungEins);
            var bilder = j.GetProperty("images").EnumerateArray().Select(i => i.GetProperty("uri").GetString()!).Order(StringComparer.Ordinal).ToList();
            Pruefe.Gleich(string.Join(",", bilder), string.Join(",", Schmiedmodell.AusstattungEinsBilder.Order(StringComparer.Ordinal)), "Bilder");
            long summe = new FileInfo(Path.Combine(Ordner(), Schmiedmodell.AusstattungEins + ".glb")).Length;
            foreach (var bild in bilder)
            {
                var pfad = Path.Combine(Ordner(), "innen", bild);
                Pruefe.Wahr(File.Exists(pfad), bild);
                Pruefe.Wahr(Vorladeregel.ImHintergrund(Schmiedmodell.AusstattungEinsOrdner + bild), bild + " darf im Hintergrund laden");
                summe += new FileInfo(pfad).Length;
            }
            Pruefe.Wahr(summe < 21_000_000, $"zusammen {summe / 1e6:0.0} MB");
        }),
        ("Schmiede 1, Einrichtung: Dreiecke unter der Grenze", () =>
        {
            var neu = Lesen(Schmiedmodell.AusstattungEins).Teile;
            var nah = neu.Where(t => t.Eltern is null).Sum(t => t.Ecken.Length / 3);
            Pruefe.Wahr(nah <= 32_000, $"{nah} Dreiecke nah");
        }),
    };
}
