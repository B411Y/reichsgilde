using System.Numerics;
using System.Text.Json;
using Reichsgilde;

/// <summary>
/// Kamin mit Eisenarm in den 56 Wohnstuben (27.12.2026, Kaminplan.cs, Stadtansicht.Kamin.cs): genau ein Kamin je Stube, der Kessel über der
/// Feuermitte, die Flamme auf der Platte des Volks, nichts vom alten Herd übrig und nichts im Kamin. Liest die Modelldateien selbst.
/// </summary>
static class KaminTests
{
    static string Modelle() => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Datenpfad.Wirtschaft())!, "..", "assets", "modelle"));

    static string Datei(string name) => Path.Combine(Modelle(), name + ".glb");

    static readonly string[] Voelker = { "mensch", "elb", "zwerg", "halbling" };

    static IEnumerable<(string Name, Kaminplan Plan)> Stuben()
    {
        foreach (var volk in Voelker)
            for (var stufe = 1; stufe <= 5; stufe++)
                for (var form = 1; form <= (stufe <= 3 ? 4 : 1); form++)
                {
                    var name = $"gebaeude/neubau/wohnhaus_{volk}_s{stufe}_g{form}_innen";
                    yield return (name, Kaminplan.Fuer(name)!);
                }
    }

    /// <summary>
    /// Wie viele Fußpunkte der Zungen (beide Flammen, Lage wie in <c>Feuer.Zunge</c>: ungedreht in der Stube) von oben gesehen neben der Glut stehen.
    /// Die Glut steht gedreht und gespiegelt wie der Kamin, deshalb rechnet die Probe jeden Fußpunkt in ihre Achsen um.
    /// </summary>
    static int Daneben(Kaminplan plan, Vector3 zumRaum, List<(Vector3, Vector3, Vector3)> glut, float radius)
    {
        var quer = new Vector3(-zumRaum.Z, 0, zumRaum.X);   // wie in Stadtansicht.Neubau.cs
        var xAchse = new Vector3(zumRaum.Z, 0, -zumRaum.X) * (plan.Gespiegelt ? -1 : 1);
        var daneben = 0;
        foreach (var d in new[] { -Kaminplan.Flammenquer, Kaminplan.Flammenquer })
            for (var i = 0; i < Kaminplan.Flammenzungen; i++)
            {
                var (x, z) = Kaminplan.Zungenlage(i, Kaminplan.Flammenzungen, radius * Kaminplan.Flammenfaktor);
                var ab = quer * d + new Vector3(x, 0, z);
                var p = new Vector2(Vector3.Dot(ab, xAchse), Vector3.Dot(ab, zumRaum));
                if (!glut.Any(t => ImDreieck(p, t.Item1, t.Item2, t.Item3))) daneben++;
            }
        return daneben;
    }

    static bool ImDreieck(Vector2 p, Vector3 a, Vector3 b, Vector3 c)
    {
        float Seite(Vector3 von, Vector3 nach) => (nach.X - von.X) * (p.Y - von.Z) - (nach.Z - von.Z) * (p.X - von.X);
        var (u, v, w) = (Seite(a, b), Seite(b, c), Seite(c, a));
        var flaeche = (b.X - a.X) * (c.Z - a.Z) - (b.Z - a.Z) * (c.X - a.X);
        return MathF.Abs(flaeche) > 1e-9f && ((u >= 0 && v >= 0 && w >= 0) || (u <= 0 && v <= 0 && w <= 0));
    }

    sealed record Ecke(Vector3 Ort, Vector2 Uv);

    /// <summary>Obere Kanten der Haube vorn und an den Seiten (ohne Rückseite und Inneres) im Raum des Kamins, wie hals.py sie nimmt.</summary>
    static List<(Ecke A, Ecke B)> Haubenkanten(Kaminplan plan, float vorn)
    {
        var (orte, dreiecke) = new Glb(Datei(plan.KaminDatei)).Netz(plan.Sonderhaus ? "Kamin_Mensch_S1_G1" : plan.Volk == "mensch" ? "Kamin_Mensch" : "Haube_Stufe_1");
        var oben = orte.Max(e => e.Ort.Y);
        var kanten = new Dictionary<(Vector3, Vector3), (Ecke, Ecke)>();
        foreach (var (a, b, c) in dreiecke)
        {
            var e = new[] { a, b, c }.Where(i => orte[i].Ort.Y > oben - 0.001f).Select(i => orte[i]).ToList();
            if (e.Count != 2) continue;
            var mitte = (e[0].Ort + e[1].Ort) / 2;
            if ((MathF.Abs(mitte.X) < 0.335f && mitte.Z < vorn - 0.015f) || Vector3.Distance(e[0].Ort, e[1].Ort) < 0.0001f) continue;
            if (!kanten.ContainsKey((e[1].Ort, e[0].Ort))) kanten[(e[0].Ort, e[1].Ort)] = (e[0], e[1]);
        }
        return kanten.Values.ToList();
    }

    /// <summary>Nächster Punkt einer Kante zu <paramref name="p"/>, waagrecht gemessen.</summary>
    static ((Ecke A, Ecke B) Kante, float T, float Abstand) Naechste((Ecke A, Ecke B) kante, Vector3 p)
    {
        Vector2 a = new(kante.A.Ort.X, kante.A.Ort.Z), b = new(kante.B.Ort.X, kante.B.Ort.Z), q = new(p.X, p.Z);
        var t = Math.Clamp(Vector2.Dot(q - a, b - a) / Vector2.DistanceSquared(a, b), 0f, 1f);
        return (kante, t, Vector2.Distance(q, Vector2.Lerp(a, b, t)));
    }

    /// <summary>Bis hierher reichte der alte Schornstein (Höhe in der Stube, m), also bis unter das Dach der jeweiligen Stube.</summary>
    static float Schornsteinende(Kaminplan plan) => (plan.Volk, plan.Form) switch
    {
        ("elb", 2) => 6.478f, ("elb", _) => 4.221f, ("halbling", 2) => 6.628f, ("halbling", _) => 4.371f,
        ("mensch" or "zwerg", 2) => 6.26f, ("mensch" or "zwerg", 4) => 4.377f, _ => 6.231f,
    };

    /// <summary>In diesen Stuben reichen die Seiten des Schornsteins oben bis zur Wand.</summary>
    static bool BisZurWand(Kaminplan plan) => (plan.Volk, plan.Form) is ("mensch", 3) or ("zwerg", 1) or ("zwerg", 3);

    /// <summary>Die Bereiche des Blatts, aus denen der Hals je Volk und Seite liest (u von, u bis, v von, v bis).</summary>
    static bool Erlaubt(Kaminplan plan, List<(Ecke A, Ecke B)> kanten, Vector3 ort, Vector2 uv)
    {
        var bereiche = plan.Volk switch
        {
            "elb" => new (string, float, float, float, float)[] { ("vorn", 0.400f, 0.525f, 0.380f, 0.598f), ("links", 0.7048f, 0.8167f, 0.0017f, 0.330f), ("rechts", 0.4631f, 0.599f, 0.3743f, 0.600f) },
            "halbling" => new[] { ("vorn", 0.010f, 0.890f, 0.012f, 0.173f), ("links", 0.010f, 0.890f, 0.012f, 0.150f), ("rechts", 0.010f, 0.890f, 0.012f, 0.150f) },
            "zwerg" => new[] { ("vorn", 0.800f, 0.972f, 0.465f, 0.620f), ("links", 0.800f, 0.916f, 0.465f, 0.620f), ("rechts", 0.856f, 0.972f, 0.465f, 0.620f) },
            _ => plan.Sonderhaus
                ? new[] { ("vorn", 0.010f, 0.890f, 0.555f, 0.683f), ("links", 0.010f, 0.890f, 0.555f, 0.665f), ("rechts", 0.010f, 0.890f, 0.555f, 0.665f) }
                : new[] { ("vorn", 0.010f, 0.550f, 0.565f, 0.693f), ("links", 0.010f, 0.550f, 0.565f, 0.675f), ("rechts", 0.010f, 0.550f, 0.565f, 0.675f) },
        };
        var vorn = plan.Sonderhaus ? 0.28f : 0.12f;
        return bereiche.Any(b => (b.Item1 == "vorn" ? ort.Z > vorn - 0.012f : MathF.Abs(ort.X - (b.Item1 == "links" ? -0.35f : 0.35f)) < 0.012f)
            && uv.X > b.Item2 - 0.001f && uv.X < b.Item3 + 0.001f && uv.Y > b.Item4 - 0.001f && uv.Y < b.Item5 + 0.001f);
    }

    sealed class Glb
    {
        readonly byte[] _b;
        readonly int _bin;
        public readonly JsonElement J;
        public readonly Dictionary<string, JsonElement> Knoten;

        public Glb(string pfad)
        {
            _b = File.ReadAllBytes(pfad);
            var n = BitConverter.ToInt32(_b, 12);
            _bin = 28 + n;
            J = JsonDocument.Parse(new ReadOnlyMemory<byte>(_b, 20, n)).RootElement;
            Knoten = J.GetProperty("nodes").EnumerateArray().ToDictionary(k => k.GetProperty("name").GetString()!);
        }

        public Vector3 Lage(string knoten) =>
            Knoten[knoten].TryGetProperty("translation", out var t) ? new Vector3(t[0].GetSingle(), t[1].GetSingle(), t[2].GetSingle()) : Vector3.Zero;

        /// <summary>Alle Dreiecke eines Netzknotens, mit seiner Verschiebung (die Stuben und Kamine haben keine gedrehten Netze).</summary>
        public IEnumerable<(Vector3 A, Vector3 B, Vector3 C)> Dreiecke(string knoten)
        {
            var lage = Lage(knoten);
            foreach (var flaeche in J.GetProperty("meshes")[Knoten[knoten].GetProperty("mesh").GetInt32()].GetProperty("primitives").EnumerateArray())
            {
                var ort = Werte(flaeche.GetProperty("attributes").GetProperty("POSITION").GetInt32(), 3);
                var index = Werte(flaeche.GetProperty("indices").GetInt32(), 1);
                Vector3 Punkt(int i) => new Vector3(ort(i, 0), ort(i, 1), ort(i, 2)) + lage;
                var zahl = J.GetProperty("accessors")[flaeche.GetProperty("indices").GetInt32()].GetProperty("count").GetInt32();
                for (var i = 0; i + 2 < zahl; i += 3)
                    yield return (Punkt((int)index(i, 0)), Punkt((int)index(i + 1, 0)), Punkt((int)index(i + 2, 0)));
            }
        }

        /// <summary>Alle Eckpunkte eines Netzknotens mit ihrer Stelle im Blatt.</summary>
        public IEnumerable<(Vector3 Ort, Vector2 Uv)> Ecken(string knoten)
        {
            var lage = Lage(knoten);
            foreach (var flaeche in J.GetProperty("meshes")[Knoten[knoten].GetProperty("mesh").GetInt32()].GetProperty("primitives").EnumerateArray())
            {
                var attribute = flaeche.GetProperty("attributes");
                var ort = Werte(attribute.GetProperty("POSITION").GetInt32(), 3);
                var uv = Werte(attribute.GetProperty("TEXCOORD_0").GetInt32(), 2);
                var zahl = J.GetProperty("accessors")[attribute.GetProperty("POSITION").GetInt32()].GetProperty("count").GetInt32();
                for (var i = 0; i < zahl; i++)
                    yield return (new Vector3(ort(i, 0), ort(i, 1), ort(i, 2)) + lage, new Vector2(uv(i, 0), uv(i, 1)));
            }
        }

        /// <summary>Eine Fläche eines Netzknotens: Ecken mit Ort, Stelle im Blatt (UV, UV2) und Deckkraft, dazu die Dreiecke.</summary>
        public (List<(Vector3 Ort, Vector2 Uv, Vector2 Uv2, float Gewicht, float Weg)> Ecken, List<(int, int, int)> Dreiecke) Flaeche(string knoten, int nummer)
        {
            var flaeche = J.GetProperty("meshes")[Knoten[knoten].GetProperty("mesh").GetInt32()].GetProperty("primitives")[nummer];
            var attribute = flaeche.GetProperty("attributes");
            int Zahl(int n) => J.GetProperty("accessors")[n].GetProperty("count").GetInt32();
            var ort = Werte(attribute.GetProperty("POSITION").GetInt32(), 3);
            var uv = Werte(attribute.GetProperty("TEXCOORD_0").GetInt32(), 2);
            var uv2 = attribute.TryGetProperty("TEXCOORD_1", out var u) ? Werte(u.GetInt32(), 2) : null;
            var farbe = attribute.TryGetProperty("COLOR_0", out var f) ? Werte(f.GetInt32(), 4) : null;
            var lage = Lage(knoten);
            var ecken = Enumerable.Range(0, Zahl(attribute.GetProperty("POSITION").GetInt32()))
                .Select(i => (new Vector3(ort(i, 0), ort(i, 1), ort(i, 2)) + lage, new Vector2(uv(i, 0), uv(i, 1)),
                              uv2 is null ? default : new Vector2(uv2(i, 0), uv2(i, 1)), farbe?.Invoke(i, 0) ?? 0f, farbe?.Invoke(i, 1) ?? 0f)).ToList();
            var index = Werte(flaeche.GetProperty("indices").GetInt32(), 1);
            var dreiecke = Enumerable.Range(0, Zahl(flaeche.GetProperty("indices").GetInt32()) / 3)
                .Select(i => ((int)index(3 * i, 0), (int)index(3 * i + 1, 0), (int)index(3 * i + 2, 0))).ToList();
            return (ecken, dreiecke);
        }

        public (List<Ecke> Ecken, List<(int, int, int)> Dreiecke) Netz(string knoten)
        {
            var (ecken, dreiecke) = Flaeche(knoten, 0);
            return (ecken.Select(e => new Ecke(e.Ort, e.Uv)).ToList(), dreiecke);
        }

        public IEnumerable<string> Netze => Knoten.Where(k => k.Value.TryGetProperty("mesh", out _)).Select(k => k.Key);

        Func<int, int, float> Werte(int nummer, int felder)
        {
            var a = J.GetProperty("accessors")[nummer];
            var v = J.GetProperty("bufferViews")[a.GetProperty("bufferView").GetInt32()];
            var ab = _bin + (v.TryGetProperty("byteOffset", out var o) ? o.GetInt32() : 0) + (a.TryGetProperty("byteOffset", out var q) ? q.GetInt32() : 0);
            var art = a.GetProperty("componentType").GetInt32();
            var breite = art == 5126 || art == 5125 ? 4 : 2;
            var schritt = v.TryGetProperty("byteStride", out var s) ? s.GetInt32() : felder * breite;
            return (i, k) =>
            {
                var p = ab + i * schritt + k * breite;
                return art == 5126 ? BitConverter.ToSingle(_b, p) : art == 5125 ? BitConverter.ToUInt32(_b, p) : BitConverter.ToUInt16(_b, p);
            };
        }
    }

    /// <summary>Richtungen einer Stube: vom Feuer zum Raum und „quer“ zur Seite des Arms (+x des Kamins, gespiegelt umgedreht).</summary>
    static (Vector3 Feuer, Vector3 ZumRaum, Vector3 Quer) Richtungen(Glb stube, Kaminplan plan)
    {
        var feuer = stube.Lage("Feuer_Herd");
        var zumRaum = stube.Lage("Licht_Herd") - feuer;
        zumRaum = Vector3.Normalize(new Vector3(zumRaum.X, 0, zumRaum.Z));
        var quer = new Vector3(zumRaum.Z, 0, -zumRaum.X);
        return (feuer, zumRaum, plan.Gespiegelt ? -quer : quer);
    }

    static (Vector3 Min, Vector3 Max) Kasten(IEnumerable<(Vector3 A, Vector3 B, Vector3 C)> dreiecke)
    {
        var min = new Vector3(float.MaxValue);
        var max = new Vector3(float.MinValue);
        foreach (var (a, b, c) in dreiecke)
        {
            min = Vector3.Min(min, Vector3.Min(a, Vector3.Min(b, c)));
            max = Vector3.Max(max, Vector3.Max(a, Vector3.Max(b, c)));
        }
        return (min, max);
    }

    /// <summary>Kessel im Raum des Arms (Ursprung wie der Kamin) bei einem Schwenkwinkel in Grad.</summary>
    static Vector3 Kesselort(Glb arme, Kaminplan plan, float grad)
    {
        var mehrzahl = plan.Drehteil["Drehteil_".Length..];
        var q = arme.Knoten["Arm_" + mehrzahl].GetProperty("rotation");
        var arm = new Quaternion(q[0].GetSingle(), q[1].GetSingle(), q[2].GetSingle(), q[3].GetSingle());
        var amArm = Vector3.Transform(arme.Lage("Kessel_" + mehrzahl), arm);
        return arme.Lage(plan.Drehteil) + Vector3.Transform(amArm, Quaternion.CreateFromAxisAngle(Vector3.UnitY, grad * MathF.PI / 180f));
    }

    private const float Fremdschwelle = 30f;

    public static IEnumerable<(string, Action)> Alle() => new (string, Action)[]
    {
        ("Kamin: Jede der 56 Wohnstuben hat genau einen Kamin, Arm und Glut; die Dateien tragen alle Teile", () =>
        {
            var zahl = 0;
            foreach (var (name, plan) in Stuben())
            {
                zahl++;
                Pruefe.Wahr(File.Exists(Datei(name)), "Stube fehlt: " + name);
                var kamin = new Glb(Datei(plan.KaminDatei));
                foreach (var teil in plan.KaminTeile)
                    Pruefe.Wahr(kamin.Knoten.ContainsKey(teil), $"{name}: {plan.KaminDatei} ohne {teil}");
                Pruefe.Gleich(1, plan.KaminTeile.Count(t => t.StartsWith("Kamin_")));
                Pruefe.Gleich(plan.Stufe == 1 ? 0 : 1, plan.KaminTeile.Count(t => t.StartsWith("Hals_")));
                Pruefe.Wahr(File.Exists(Datei(plan.GlutDatei)), "Glut fehlt: " + plan.GlutDatei);
                var stube = new Glb(Datei(name));
                Pruefe.Wahr(!stube.Knoten.Keys.Any(k => k.StartsWith("Kamin") || k.StartsWith("Kessel")), name + ": eigener Kamin oder Kessel in der Stube");
            }
            Pruefe.Gleich(56, zahl);
            Pruefe.Wahr(Kaminplan.Fuer("gebaeude/neubau/wohnhaus_elb_s2_g1_bibliothek_innen") is null, "Bibliothek hat keinen Kamin mit Arm");
        }),

        ("Kamin: Der Kessel hängt über der Feuermitte und schwenkt mit dem Winkel des Volks an den Rand, auf die Seite der Köchin", () =>
        {
            var arme = new Glb(Datei(Kaminplan.ArmDatei));
            var rand = new Dictionary<string, (float X, float Z)> { ["mensch"] = (0.40f, 0.381f), ["elb"] = (0.46f, 0.436f), ["zwerg"] = (0.43f, 0.421f), ["halbling"] = (0.44f, 0.431f) };
            foreach (var volk in Voelker)
            {
                var plan = new Kaminplan(volk, 2, 1);
                var innen = Kesselort(arme, plan, 0);
                Pruefe.Wahr(MathF.Abs(innen.X) < 0.01f && MathF.Abs(innen.Z) < 0.01f, $"{volk}: Kessel nicht über dem Feuer: {innen}");
                Pruefe.Wahr(innen.Y - (volk is "mensch" or "elb" ? 0.30f : 0.20f) > plan.Plattenhoehe + Kaminplan.Flammenfuss, $"{volk}: Kessel steht in der Glut: {innen}");
                var aussen = Kesselort(arme, plan, plan.Schwenkwinkel);
                Pruefe.Wahr(MathF.Abs(aussen.X - rand[volk].X) < 0.015f && MathF.Abs(aussen.Z - rand[volk].Z) < 0.015f, $"{volk}: Rührstelle {aussen}");
            }
            // gespiegelt oder nicht: Die Köchin steht auf der Seite des Arms
            foreach (var (name, plan) in Stuben())
            {
                var stube = new Glb(Datei(name));
                var (feuer, _, quer) = Richtungen(stube, plan);
                Pruefe.Wahr(Vector3.Dot(stube.Lage("Platz_Partner") - feuer, quer) > 0.6f, name + ": Köchin auf der falschen Seite");
            }
        }),

        ("Kamin: Die Flamme sitzt in jeder Stube auf der Platte des Volks, die Glut liegt darunter", () =>
        {
            var platten = new Dictionary<string, float>();
            foreach (var (name, plan) in Stuben())
            {
                if (!platten.TryGetValue(plan.KaminDatei, out var platte))
                {
                    // Oberkante der Herdplatte mitten im Kamin: höchste Fläche unter dem Kessel, die ein Lot bei x = 0, z = 0 trifft
                    var kamin = new Glb(Datei(plan.KaminDatei));
                    platte = 0;
                    foreach (var (a, b, c) in kamin.Dreiecke(plan.KaminTeile[0]))
                    {
                        float Seite(Vector3 p, Vector3 q) => (q.X - p.X) * (0 - p.Z) - (q.Z - p.Z) * (0 - p.X);
                        float s1 = Seite(a, b), s2 = Seite(b, c), s3 = Seite(c, a);
                        if (!(s1 >= 0 && s2 >= 0 && s3 >= 0) && !(s1 <= 0 && s2 <= 0 && s3 <= 0)) continue;
                        var summe = s1 + s2 + s3;
                        if (MathF.Abs(summe) < 1e-9f) continue;
                        var y = (s2 * a.Y + s3 * b.Y + s1 * c.Y) / summe;
                        if (y < 0.6f) platte = MathF.Max(platte, y);
                    }
                    platten[plan.KaminDatei] = platte;
                }
                Pruefe.Wahr(MathF.Abs(platte - plan.Plattenhoehe) < 0.015f, $"{name}: Platte bei {platte}, erwartet {plan.Plattenhoehe}");
                var feuer = new Glb(Datei(name)).Lage("Feuer_Herd");
                Pruefe.Wahr(MathF.Abs(feuer.Y - (Kaminplan.Boden + plan.Plattenhoehe + Kaminplan.Flammenfuss)) < 0.001f, $"{name}: Flammenfuß bei {feuer.Y}");
            }
        }),

        ("Kamin: Vom alten Herd und Rauchfang ist nichts übrig, aus Herd_Set bleibt nur der Hocker davor", () =>
        {
            foreach (var (name, plan) in Stuben())
            {
                var stube = new Glb(Datei(name));
                var (feuer, zumRaum, quer) = Richtungen(stube, plan);
                Pruefe.Wahr(stube.Knoten.ContainsKey("Herd_Set"), name + ": Hocker fehlt");
                foreach (var (a, b, c) in stube.Dreiecke("Herd_Set"))
                    Pruefe.Wahr(MathF.Min(Vector3.Dot(a - feuer, zumRaum), MathF.Min(Vector3.Dot(b - feuer, zumRaum), Vector3.Dot(c - feuer, zumRaum))) > 0.55f, name + ": Rest vom alten Herd");
                if (plan.Stufe == 1 || !stube.Knoten.ContainsKey("Fensterseiten")) continue;
                // der alte Rauchfang: Flächen 1,18 m breit und 0,76 m tief mittig über dem Feuer
                foreach (var (a, b, c) in stube.Dreiecke("Fensterseiten"))
                {
                    var (min, max) = Kasten(new[] { (a, b, c) });
                    var breit = MathF.Abs(Vector3.Dot(max - min, quer));
                    var tief = MathF.Abs(Vector3.Dot(max - min, zumRaum));
                    var mitte = Vector3.Dot((max + min) / 2 - feuer, quer);
                    Pruefe.Wahr(!(MathF.Abs(breit - 1.18f) < 0.011f && MathF.Abs(mitte) < 0.02f && min.Y > 1.5f && tief < 0.77f), name + ": alter Rauchfang");
                }
            }
        }),

        ("Kamin: Unter dem Kessel bleiben Flammen und Funken unter seinem Boden, herangezogen brennt das Feuer voll", () =>
        {
            foreach (var (datei, stelle) in new[]
                     {
                         ("Stadtansicht.Feuer.cs", "_stubenfeuer.Hoehe = Kaminplan.Flammenhoehe;"), ("Stadtansicht.Kamin.cs", "plan.Flammenstauchung(anteil)"),
                         ("Stadtansicht.Neubau.cs", ".SetMeta(StubenflammeMeta, true)"), ("Stadtansicht.Neubau.cs", "KesselSchwenken(wurzel, kamin, KesselschwenkStart)"),
                     })
                Pruefe.Wahr(File.ReadAllText(Path.Combine(Modelle(), "..", "..", "scripts", datei)).Contains(stelle), $"{datei}: \"{stelle}\" fehlt");
            // Erst die Flammen aufbauen, dann stauchen: andersherum fände KesselSchwenken keine und das volle Feuer stünde im Kessel
            var aufbau = File.ReadAllText(Path.Combine(Modelle(), "..", "..", "scripts", "Stadtansicht.Neubau.cs"));
            var beleben = aufbau.IndexOf("NeubauInnenBeleben(wurzel, kamin);", StringComparison.Ordinal);
            Pruefe.Wahr(beleben >= 0 && beleben < aufbau.IndexOf("KesselSchwenken(wurzel, kamin, KesselschwenkStart)", StringComparison.Ordinal), "KesselSchwenken läuft vor NeubauInnenBeleben");
            var bild = JsonDocument.Parse(File.ReadAllText(Path.Combine(Modelle(), "..", "texturen", "feuer", "flamme_ruhig.json"))).RootElement;
            var gipfel = (1f - bild.GetProperty("fuss").GetSingle()) / bild.GetProperty("flamme_hoehe").GetSingle();
            Pruefe.Wahr(gipfel <= Kaminplan.Flammengipfel + 0.005f, $"Das Flammenbild reicht {gipfel} Zungenhöhen hoch");
            var arm = new Glb(Datei(Kaminplan.ArmDatei));
            foreach (var volk in Voelker)
            {
                var plan = new Kaminplan(volk, 2, 1);
                var dreh = arm.Lage(plan.Drehteil);
                var kessel = plan.Drehteil.Replace("Drehteil", "Kessel");
                var netz = arm.Dreiecke(kessel).SelectMany(d => new[] { d.A, d.B, d.C }).ToList();   // mit der Lage des Kessels im Drehteil
                var boden = dreh.Y + netz.Min(p => p.Y);   // Drehungen um die Hochachse ändern die Höhe nicht
                Pruefe.Wahr(MathF.Abs(boden - plan.Kesselboden) < 0.005f, $"{volk}: Kesselboden {boden} m, im Plan {plan.Kesselboden} m");
                var arm_ = MathF.Sqrt(dreh.X * dreh.X + dreh.Z * dreh.Z);   // Drehachse bis Feuermitte = Ausladung des Kessels
                for (var a = 0f; a <= 1.001f; a += 0.02f)
                {
                    var weg = 2 * arm_ * MathF.Sin(plan.Schwenkwinkel * a * MathF.PI / 360);
                    // Kessel 19 cm Halbmesser; Flammen bis 3 cm quer + 9 cm Streuung + 8 cm halbe Zungenbreite um die Feuermitte
                    var oben = Kaminplan.Flammenhoehe * Kaminplan.Flammenfaktor * gipfel * plan.Flammenstauchung(a);
                    Pruefe.Wahr(weg > 0.39f || oben <= plan.FreieHoehe, $"{volk}: bei Schwenk {a} reichen die Flammen {oben} m hoch, Platz {plan.FreieHoehe} m");
                }
                Pruefe.Wahr(plan.FreieHoehe > 0.1f && plan.Flammenstauchung(0) > 0.2f && plan.Flammenstauchung(1) == 1f, $"{volk}: Feuer unter dem Kessel oder herangezogen falsch");
            }
        }),

        ("Kamin: In Stufe 1 aller Völker setzt der Hals über der Haube sie ohne Sprung fort; vom grauen Schornstein ist nichts übrig", () =>
        {
            var spiel = File.ReadAllText(Path.Combine(Modelle(), "..", "..", "scripts", "Stadtansicht.Kamin.cs"));
            foreach (var wert in new[] { "AlbedoTexture", "NormalTexture", "AOTexture" })
                Pruefe.Wahr(spiel.Contains("haubenstoff." + wert), "Der Hals bekommt nicht den Stoff der Haube: " + wert);
            Pruefe.Wahr(spiel.Contains("res://assets/shader/haubenhals.gdshader") && spiel.Contains("hals.MaterialOverride = stoff;"), "Der Hals bekommt den Stoff der Haube nicht");
            var shader = File.ReadAllText(Path.Combine(Modelle(), "..", "shader", "haubenhals.gdshader"));
            // undurchsichtig (sonst fehlt ihm die Umgebungsverdeckung und an der Naht steht ein Helligkeitssprung), an der Naht wie die Haube
            Pruefe.Wahr(!shader.Contains("ALPHA") && shader.Contains("mix(ruhig, wie_haube, COLOR.r)") && shader.Contains("UV2 + vec2(0.0, COLOR.g * 0.1)"), "Übergang an der Naht fehlt im Shader");
            // Fehlt Hals, Haube oder Stoff, meldet das Spiel den Dateinamen, statt still grau zu bleiben
            foreach (var meldung in new[] { "Haubenhals fehlt in der Stube {wurzel.SceneFilePath}", "{plan.KaminDatei}: Haube fehlt", "{plan.KaminDatei}: die Haube hat keinen Stoff" })
                Pruefe.Wahr(spiel.Contains("GD.PushError($\"[kamin] ") && spiel.Contains(meldung), "Meldung fehlt: " + meldung);
            // In Stufe 1 ruft das Einsetzen des Kamins das Einkleiden auch auf, erst nachdem der Kamin mit seiner Haube im Halter hängt
            var ab = spiel.IndexOf("private void KaminEinsetzen(", StringComparison.Ordinal);
            var einsetzen = ab < 0 ? "" : spiel[ab..spiel.IndexOf("private void KaminBlickPlanen(", ab, StringComparison.Ordinal)];
            var aufruf = System.Text.RegularExpressions.Regex.Match(einsetzen, @"^[ \t]*if \(plan\.Stufe == 1\) HaubenhalsEinkleiden\(wurzel, halter, plan\);", System.Text.RegularExpressions.RegexOptions.Multiline);
            var haengt = einsetzen.IndexOf("halter.AddChild(kamin);", StringComparison.Ordinal);
            Pruefe.Wahr(aufruf.Success && haengt >= 0 && aufruf.Index > haengt, "KaminEinsetzen kleidet den Hals in Stufe 1 nicht (nach dem Einsetzen des Kamins) ein");
            // Neben den Flächen der Haube ist ihre Verdeckung im Blatt schwarz: über UV1 gelesen gäbe das dunkle Keile auf dem Hals
            Pruefe.Wahr(shader.Contains("AO = texture(verdeckung, UV2).r;"), "Der Hals liest die Verdeckung nicht über UV2");
            var zahl = 0;
            foreach (var (name, plan) in Stuben())
            {
                if (plan.Stufe != 1) continue;
                zahl++;
                var stube = new Glb(Datei(name));
                var (feuer, zumRaum, quer) = Richtungen(stube, plan);
                // Menschen, Grundform 1: eigener Kamin, dessen Oberkante weiter nach vorn und hinten reicht
                var (vorn, hinten) = plan.Sonderhaus ? (0.28f, -0.71f) : (0.12f, -0.48f);
                var kanten = Haubenkanten(plan, vorn);
                var naht = kanten.Max(k => k.A.Ort.Y);
                Vector3 Kaminraum(Vector3 p) => new(Vector3.Dot(p - feuer, quer), p.Y - Kaminplan.Boden, Vector3.Dot(p - feuer, zumRaum));

                // Vom alten Schornstein liegt nichts mehr in den drei Flächen über der Haube, auch nicht zum Teil
                foreach (var (a, b, c) in stube.Dreiecke("Raum"))
                {
                    var (min, max) = Kasten(new[] { (Kaminraum(a), Kaminraum(b), Kaminraum(c)) });
                    if (max.Y < naht + 0.02f) continue;
                    var front = MathF.Abs(min.Z - vorn) < 0.011f && MathF.Abs(max.Z - vorn) < 0.011f && min.X < 0.33f && max.X > -0.33f;
                    var seite = new[] { -0.35f, 0.35f }.Any(x => MathF.Abs(min.X - x) < 0.011f && MathF.Abs(max.X - x) < 0.011f) && min.Z < vorn - 0.02f && max.Z > hinten + 0.02f;
                    Pruefe.Wahr(!front && !seite, $"{name}: Rest des Schornsteins in „Raum“ bei {min} bis {max}");
                }

                var hals = stube.Flaeche("Haubenhals", 0);
                var oben = hals.Ecken.Max(e => Kaminraum(e.Ort).Y);
                Pruefe.Wahr(MathF.Abs(oben + Kaminplan.Boden - Schornsteinende(plan)) < 0.01f, $"{name}: Hals endet bei {oben + Kaminplan.Boden}, der Schornstein reichte bis {Schornsteinende(plan)}");
                var flaechen = new Dictionary<string, float>();
                const float spiel2 = 0.0045f;       // oben 3 mm vor der Haube (an Ecken schräg), an der Naht bündig
                foreach (var e in hals.Ecken)
                    {
                        var ort = Kaminraum(e.Ort);
                        if (ort.Z < hinten - 0.002f)
                        {
                            // Seiten bis zur Wand, nur wo der alte Schornstein dort auch so tief war
                            Pruefe.Wahr(e.Gewicht == 0f && BisZurWand(plan) && MathF.Abs(MathF.Abs(ort.X) - 0.35f) < 0.0045f && ort.Z > -0.701f && ort.Y > naht + 0.599f,
                                $"{name}: Hals ragt nach hinten über die Haube hinaus bei {ort}");
                            var ende = kanten.SelectMany(k => new[] { k.A, k.B }).Where(k => MathF.Abs(k.Ort.X - ort.X) < 0.0045f).MinBy(k => k.Ort.Z)!;
                            Pruefe.Wahr(Vector2.Distance(e.Uv2, ende.Uv) < 0.003f, $"{name}: UV2 {e.Uv2} liegt nicht am Ende der Haubenkante bei {ort}");
                            Pruefe.Wahr(Erlaubt(plan, kanten, ort, e.Uv), $"{name}: UV {e.Uv} liegt neben dem erlaubten Bereich des Blatts, Ecke {ort}");
                            continue;
                        }
                        // jede Ecke liegt auf dem Umriss der Haube: nichts steht vor (Saum: 0,5 mm davor)
                        var (kante, t, abstand) = kanten.Select(k => Naechste(k, ort)).MinBy(n => n.Abstand);
                        Pruefe.Wahr(abstand < spiel2, $"{name}: Hals steht {abstand * 1000:0.0} mm neben der Haube bei {ort}");
                        var unter = ort.Y < naht - 0.001f;
                        // Elb vorn liest 0,0028 tiefer im Blatt: an der Kante selbst liegt der Randfüllstreifen (hals.py, SCHUB)
                        // an einer Ecke liegen zwei Kanten: die eigene ist die, zu der die UV2 passt
                        var eigene = kanten.Select(k => (k, n: Naechste(k, ort))).Where(x => x.n.Abstand < spiel2)
                            .MinBy(x => Vector2.Distance(e.Uv2, Vector2.Lerp(x.k.A.Uv, x.k.B.Uv, x.n.T))).k;
                        var schub = plan.Volk == "elb" && MathF.Abs(eigene.A.Ort.Z - vorn) < 0.002f && MathF.Abs(eigene.B.Ort.Z - vorn) < 0.002f ? 0.0028f : 0f;
                        if (unter) // nur Elb vorn: 12 mm bündig über die Rille in der Normalmap der Haube, knapp davor, mit ihrem Stoff
                            Pruefe.Wahr(plan.Volk == "elb" && ort.Z > vorn - 0.002f && ort.Y > naht - 0.0125f && abstand < 0.0016f
                                && e.Gewicht > 0.99f && (e.Weg / 10 - schub) / (naht - ort.Y) is > 0.15f and < 0.30f, $"{name}: Übergriff unter der Naht falsch bei {ort} ({abstand * 1000:0.0} mm, Weg {e.Weg / 10})");
                        else if (ort.Y < naht + 0.001f) Pruefe.Wahr(abstand < 0.0006f, $"{name}: Absatz an der Naht bei {ort}");
                        // oben liegt der Schornstein des Außenmodells in der Ebene der Haube: der Hals muss davor stehen
                        if (ort.Y > naht + 0.119f) Pruefe.Wahr(abstand > 0.0022f, $"{name}: Hals in der Ebene des Außenschornsteins bei {ort}");
                        // UV2 ist die Stelle der Haube an derselben Kante, also auf der richtigen Seite
                        var haubenUv = Vector2.Lerp(kante.A.Uv, kante.B.Uv, t);
                        var passend = kanten.Select(k => (k, n: Naechste(k, ort))).Where(x => x.n.Abstand < spiel2)
                            .Any(x => Vector2.Distance(e.Uv2, Vector2.Lerp(x.k.A.Uv, x.k.B.Uv, x.n.T)) < 0.003f);
                        Pruefe.Wahr(passend, $"{name}: UV2 {e.Uv2} liegt nicht an der Kante der Haube bei {ort} (dort {haubenUv})");
                        // Im Übergriff läuft UV1 unter den Anfang der ruhigen Stelle weiter, in gleicher Richtung und Dichte wie darüber (hals.py)
                        var uv1 = e.Uv;
                        if (unter)
                        {
                            Pruefe.Wahr(MathF.Abs(e.Uv.Y - (0.380f - 0.187f * (naht - ort.Y))) < 0.0002f, $"{name}: UV1 {e.Uv} läuft unter der Naht nicht mit der Höhe mit, Ecke {ort}");
                            uv1 = e.Uv with { Y = 0.380f };
                        }
                        Pruefe.Wahr(Erlaubt(plan, kanten, ort, uv1), $"{name}: UV {e.Uv} liegt neben dem erlaubten Bereich des Blatts, Ecke {ort}");
                        // an der Naht ganz der Stoff der Haube (COLOR.r = 1, Weg im Blatt 0), darüber von ihrer Kante abwärts und ausgeblendet
                        var h = ort.Y - naht;
                        var fahne = plan.Volk == "zwerg" ? 0.02f : 0.12f;
                        if (unter) continue;
                        if (h < 0.001f) Pruefe.Wahr(e.Gewicht > 0.99f && MathF.Abs(e.Weg / 10 - schub) < 0.0001f, $"{name}: an der Naht nicht der Stoff der Haube bei {ort}");
                        if (h > fahne - 0.001f) Pruefe.Wahr(e.Gewicht < 0.001f, $"{name}: Stoff der Naht reicht bis {h} m");
                        var je = (e.Weg / 10 - schub) / MathF.Max(1e-4f, MathF.Min(h, fahne));
                        Pruefe.Wahr(h < 0.001f || e.Gewicht < 0.001f || (je > 0.15f && je < 0.30f), $"{name}: Weg im Blatt {e.Weg / 10} passt nicht zur Höhe {h}");
                    }
                var uebergriff = plan.Volk == "elb" ? 0.012f : 0f;
                Pruefe.Wahr(MathF.Abs(hals.Ecken.Min(e => Kaminraum(e.Ort).Y) - naht + uebergriff) < 0.001f, name + ": Hals schließt nicht an der Oberkante der Haube an");
                // geschlossen bis oben: die Dreiecke des Halses ergeben genau Umriss mal Höhe, je Kante der Haube
                foreach (var kante in kanten)
                {
                    var flaeche = 0f;
                    foreach (var (a, b, c) in hals.Dreiecke)
                        if (new[] { a, b, c }.All(i => Naechste(kante, Kaminraum(hals.Ecken[i].Ort)).Abstand < 0.0045f))
                            flaeche += Vector3.Cross(hals.Ecken[b].Ort - hals.Ecken[a].Ort, hals.Ecken[c].Ort - hals.Ecken[a].Ort).Length() / 2;
                    var soll = Vector3.Distance(kante.A.Ort with { Y = 0 }, kante.B.Ort with { Y = 0 }) * (oben - naht + (MathF.Abs(kante.A.Ort.Z - vorn) < 0.002f && MathF.Abs(kante.B.Ort.Z - vorn) < 0.002f ? uebergriff : 0f));
                    Pruefe.Wahr(MathF.Abs(flaeche - soll) < 0.02f * soll + 0.0035f * (oben - naht)   /* oben steht er 3 mm vor, die Kante wird so viel länger */, $"{name}: Hals bei {kante.A.Ort} nicht geschlossen ({flaeche} statt {soll} m²)");
                }
                if (BisZurWand(plan))
                    foreach (var x in new[] { -0.35f, 0.35f })
                    {
                        var flaeche = 0f;
                        foreach (var (a, b, c) in hals.Dreiecke)
                            if (new[] { a, b, c }.Select(i => Kaminraum(hals.Ecken[i].Ort)).ToList() is var p && p.All(o => MathF.Abs(o.X - x) < 0.0045f && o.Z < hinten + 0.001f))
                                flaeche += Vector3.Cross(p[1] - p[0], p[2] - p[0]).Length() / 2;
                        var soll = (hinten + 0.70f) * (oben - naht - 0.6f);
                        Pruefe.Wahr(MathF.Abs(flaeche - soll) < 0.02f * soll, $"{name}: Seite {x} bis zur Wand nicht geschlossen ({flaeche} statt {soll} m²)");
                    }
            }
            Pruefe.Gleich(16, zahl);
        }),

        ("Kamin: Der Hals über der Haube zeigt nach außen, hat kein Loch und kein doppeltes Dreieck, jedes Dreieck hat eine Fläche im Blatt", () =>
        {
            const float genau = 0.00002f;    // gröber fängt die lange schräge Kante eines schmalen Vierecks eine Ecke der Nachbarreihe mit ein
            var zahl = 0;
            foreach (var (name, plan) in Stuben())
            {
                if (plan.Stufe != 1) continue;
                zahl++;
                var stube = new Glb(Datei(name));
                var (feuer, zumRaum, quer) = Richtungen(stube, plan);
                var (vorn, hinten) = plan.Sonderhaus ? (0.28f, -0.71f) : (0.12f, -0.48f);
                var naht = Haubenkanten(plan, vorn).Max(k => k.A.Ort.Y);
                var hals = stube.Flaeche("Haubenhals", 0);
                // gleiche Stellen zu einer Ecke zusammenfassen
                var orte = new List<Vector3>();
                var nummer = hals.Ecken.Select(ecke =>
                {
                    var i = orte.FindIndex(o => Vector3.Distance(o, ecke.Ort) < genau);
                    if (i < 0) { i = orte.Count; orte.Add(ecke.Ort); }
                    return i;
                }).ToList();
                Vector3 Kaminraum(Vector3 p) => new(Vector3.Dot(p - feuer, quer), p.Y - Kaminplan.Boden, Vector3.Dot(p - feuer, zumRaum));
                var oben = orte.Max(o => Kaminraum(o).Y);
                var dreiecke = new HashSet<(int, int, int)>();
                var kanten = new Dictionary<(int, int), int>();
                foreach (var (a, b, c) in hals.Dreiecke)
                {
                    var (pa, pb, pc) = (hals.Ecken[a].Ort, hals.Ecken[b].Ort, hals.Ecken[c].Ort);
                    var mitte = (pa + pb + pc) / 3;
                    // Außen ist weg von der senkrechten Achse mitten im Schacht. In der Lage der Stube gerechnet, so stimmt es auch in gespiegelten Stuben;
                    // vorn ist in der Datei gegen den Uhrzeigersinn (glTF).
                    var achse = feuer + zumRaum * ((vorn + hinten) / 2);
                    var weg = new Vector3(mitte.X - achse.X, 0, mitte.Z - achse.Z);
                    var flaeche = Vector3.Cross(pb - pa, pc - pa);
                    Pruefe.Wahr(flaeche.Length() > 1e-6f, $"{name}: Dreieck ohne Fläche bei {Kaminraum(mitte)}");
                    Pruefe.Wahr(Vector3.Dot(flaeche, weg) > 0, $"{name}: Dreieck zeigt nach innen bei {Kaminraum(mitte)}");
                    var (u, v) = (hals.Ecken[b].Uv - hals.Ecken[a].Uv, hals.Ecken[c].Uv - hals.Ecken[a].Uv);
                    Pruefe.Wahr(MathF.Abs(u.X * v.Y - u.Y * v.X) > 1e-7f, $"{name}: Dreieck ohne Fläche im Blatt (UV) bei {Kaminraum(mitte)}");
                    var drei = new[] { nummer[a], nummer[b], nummer[c] };
                    var sortiert = drei.Order().ToArray();
                    Pruefe.Wahr(dreiecke.Add((sortiert[0], sortiert[1], sortiert[2])), $"{name}: doppeltes Dreieck bei {Kaminraum(mitte)}");
                    // Die Seiten sind verschieden in Reihen geteilt: jede Kante an den Ecken zerlegen, die auf ihr liegen, dann zählen
                    for (var k = 0; k < 3; k++)
                    {
                        var (von, bis) = (drei[k], drei[(k + 1) % 3]);
                        var lauf = orte[bis] - orte[von];
                        var teile = Enumerable.Range(0, orte.Count)
                            .Select(i => (i, t: Vector3.Dot(orte[i] - orte[von], lauf) / lauf.LengthSquared()))
                            .Where(x => x.i == von || x.i == bis || (x.t > 0 && x.t < 1 && Vector3.Distance(orte[x.i], orte[von] + lauf * x.t) < genau))
                            .OrderBy(x => x.t).Select(x => x.i).ToList();
                        for (var i = 1; i < teile.Count; i++)
                        {
                            var kante = (Math.Min(teile[i - 1], teile[i]), Math.Max(teile[i - 1], teile[i]));
                            kanten[kante] = kanten.GetValueOrDefault(kante) + 1;
                        }
                    }
                }
                var uebergriff = plan.Volk == "elb" ? 0.012f : 0f;
                foreach (var ((von, bis), anzahl) in kanten)
                {
                    var (p, q) = (Kaminraum(orte[von]), Kaminraum(orte[bis]));
                    Pruefe.Wahr(anzahl <= 2, $"{name}: Kante {p} bis {q} liegt in {anzahl} Flächen");
                    if (anzahl == 2) continue;
                    bool Beide(Func<Vector3, bool> wo) => wo(p) && wo(q);
                    var haube = Beide(o => MathF.Abs(o.Y - naht) < 0.001f) || Beide(o => MathF.Abs(o.Y - (naht - uebergriff)) < 0.001f)
                        || (uebergriff > 0 && Beide(o => o.Y < naht + 0.001f && o.Z > vorn - 0.001f));   // die Enden des Übergriffs liegen auf der Haube
                    var decke = Beide(o => MathF.Abs(o.Y - oben) < 0.001f);
                    // hinten: die Seiten enden an der Rückseite der Haube, in den tiefen Stuben darüber bis zur Wand (unten ab 60 cm über der Naht)
                    var wand = Beide(o => MathF.Abs(o.Z - hinten) < 0.001f) || (BisZurWand(plan)
                        && (Beide(o => MathF.Abs(o.Z + 0.70f) < 0.001f) || Beide(o => o.Z < hinten + 0.001f && MathF.Abs(o.Y - naht - 0.6f) < 0.001f)));
                    Pruefe.Wahr(haube || decke || wand, $"{name}: offene Kante (Loch) {p} bis {q}");
                }
            }
            Pruefe.Gleich(16, zahl);
        }),

        ("Kamin: Der Hals über der Haube zeigt an jeder Stelle den Stoff der Haube, keine dunklen oder fremden Flecken aus dem Blatt", () =>
        {
            var blaetter = new Dictionary<string, Hautbild>();
            var zahl = 0;
            foreach (var (name, plan) in Stuben())
            {
                if (plan.Stufe != 1) continue;
                zahl++;
                var bild = plan.KaminDatei + "_farbe.png";
                if (!blaetter.TryGetValue(bild, out var blatt)) blaetter[bild] = blatt = Hautbild.Lesen(File.ReadAllBytes(Path.Combine(Modelle(), bild)));
                var uv = new Glb(Datei(name)).Flaeche("Haubenhals", 0).Ecken.Select(e => e.Uv).ToList();
                // je Viereck die Fläche zwischen seinen Ecken an 8 x 8 Stellen (hals.py legt je Viereck vier Ecken an)
                var mittel = new List<float>();
                Pruefe.Gleich(0, uv.Count % 4);
                for (var i = 0; i < uv.Count; i += 4)
                {
                    var summe = 0f;
                    for (var a = 0; a < 8; a++)
                        for (var b = 0; b < 8; b++)
                        {
                            var p = Vector2.Lerp(Vector2.Lerp(uv[i], uv[i + 2], (a + 0.5f) / 8), Vector2.Lerp(uv[i + 1], uv[i + 3], (a + 0.5f) / 8), (b + 0.5f) / 8);
                            summe += blatt.Hell[(int)(p.Y * blatt.Hoehe) * blatt.Breite + (int)(p.X * blatt.Breite)];
                        }
                    mittel.Add(summe / 64);
                }
                var mitte = mittel.Order().ElementAt(mittel.Count / 2);
                var fremd = mittel.Count(m => MathF.Abs(m - mitte) > Fremdschwelle);
                Pruefe.Wahr(fremd == 0, $"{name}: {fremd} Flächen des Halses liegen neben dem Stoff (Helligkeit {mittel.Min():0} bis {mittel.Max():0}, üblich {mitte:0})");
            }
            Pruefe.Gleich(16, zahl);
        }),

        ("Kamin: Jeder Fußpunkt der Zungen beider Flammen steht über der Glut", () =>
        {
            // Die Zahlen kommen aus Kaminplan, wie beim Spiel; dass das Spiel sie auch einsetzt, prüft der Blick in seine Quellen
            foreach (var (datei, stelle) in new[]
                     {
                         ("Stadtansicht.Feuer.cs", "_stubenfeuer.Zungen = Kaminplan.Flammenzungen;"), ("Stadtansicht.Feuer.cs", "_stubenfeuer.Radius = Kaminplan.Flammenradius;"),
                         ("Stadtansicht.Neubau.cs", "-Kaminplan.Flammenquer, Kaminplan.Flammenquer"), ("Stadtansicht.Neubau.cs", "Kaminplan.Flammenfaktor, () => NeubauInnenAktiv, wurzel, art: Stubenfeuer("),
                         ("Feuer.cs", "Kaminplan.Zungenlage(i, n, radius)"),
                     })
                Pruefe.Wahr(File.ReadAllText(Path.Combine(Modelle(), "..", "..", "scripts", datei)).Contains(stelle), $"{datei}: \"{stelle}\" fehlt");

            var netze = new Dictionary<string, List<(Vector3, Vector3, Vector3)>>();
            foreach (var (name, plan) in Stuben())
            {
                if (!netze.TryGetValue(plan.GlutDatei, out var glut))
                {
                    var datei = new Glb(Datei(plan.GlutDatei));
                    netze[plan.GlutDatei] = glut = datei.Netze.Where(n => !n.EndsWith("_fern")).SelectMany(datei.Dreiecke).ToList();
                }
                var (_, zumRaum, _) = Richtungen(new Glb(Datei(name)), plan);
                var daneben = Daneben(plan, zumRaum, glut, Kaminplan.Flammenradius);
                Pruefe.Wahr(daneben == 0, $"{name}: {daneben} Zungen stehen neben der Glut");
                // Gegenproben: verschobene Glut und der weite Radius der Esse (FeuerArt.cs: 0,18) müssen auffallen
                var verschoben = glut.Select(d => (d.Item1 + new Vector3(0.08f, 0, 0), d.Item2 + new Vector3(0.08f, 0, 0), d.Item3 + new Vector3(0.08f, 0, 0))).ToList();
                Pruefe.Wahr(Daneben(plan, zumRaum, verschoben, Kaminplan.Flammenradius) > 0, name + ": verschobene Glut fällt nicht auf");
                Pruefe.Wahr(Daneben(plan, zumRaum, glut, 0.18f) > 0, name + ": Radius der Esse fällt nicht auf");
            }
        }),

        ("Kamin: Regal, Vorratsbrett, Eimer und übrige Möbel stehen nicht im Kamin, auch nicht in Haube und Hals", () =>
        {
            var umrisse = new Dictionary<string, (float Breit, float Vorn)[]>();
            foreach (var (name, plan) in Stuben())
            {
                // Umriss des Kamins in Scheiben von 10 cm Höhe über alle Teile: halbe Breite und Tiefe nach vorn
                var schluessel = plan.KaminDatei + "/" + string.Join(",", plan.KaminTeile);
                if (!umrisse.TryGetValue(schluessel, out var umriss))
                {
                    umrisse[schluessel] = umriss = new (float, float)[30];
                    var kamin = new Glb(Datei(plan.KaminDatei));
                    foreach (var teil in plan.KaminTeile)
                        foreach (var (a, b, c) in kamin.Dreiecke(teil))
                        {
                            var (min, max) = Kasten(new[] { (a, b, c) });
                            for (var i = Math.Max(0, (int)(min.Y * 10)); i <= Math.Min(29, (int)(max.Y * 10)); i++)
                                umriss[i] = (MathF.Max(umriss[i].Breit, MathF.Max(-min.X, max.X)), MathF.Max(umriss[i].Vorn, max.Z));
                        }
                }
                var stube = new Glb(Datei(name));
                var (feuer, zumRaum, quer) = Richtungen(stube, plan);
                if (plan.Volk == "halbling" && plan.Stufe >= 2) // auf der Seite der Köchin verdeckt der Kaminhals das Wappen
                {
                    var (min, max) = Kasten(stube.Dreiecke("Einrichtung_Hauswappen"));
                    Pruefe.Wahr(Vector3.Dot((min + max) / 2 - feuer, quer) < -0.4f, name + ": Wappen hinter dem Kaminhals");
                }
                foreach (var netz in stube.Netze)
                {
                    if (netz is "Raum" or "Decke" or "Glas" or "Fensterseiten" or "Herd_Set" or "Haubenhals") continue; // der Hals sitzt auf der Haube
                    foreach (var (a, b, c) in stube.Dreiecke(netz))
                    {
                        Vector3 Kaminraum(Vector3 p) => new(Vector3.Dot(p - feuer, quer), p.Y - Kaminplan.Boden, Vector3.Dot(p - feuer, zumRaum));
                        var (min, max) = Kasten(new[] { (Kaminraum(a), Kaminraum(b), Kaminraum(c)) });
                        for (var i = Math.Max(0, (int)(min.Y * 10)); i <= Math.Min(29, (int)(max.Y * 10)); i++)
                        {
                            var (breit, vorn) = umriss[i];
                            var drin = breit > 0 && min.X < breit - 0.01f && max.X > 0.01f - breit && min.Z < vorn - 0.01f && max.Z > -0.47f;
                            Pruefe.Wahr(!drin, $"{name}: {netz} ragt in den Kamin in {i * 10} cm Höhe ({min} bis {max})");
                        }
                    }
                }
                if (name.EndsWith("wohnhaus_mensch_s1_g1_innen"))
                {
                    var (min, max) = Kasten(stube.Dreiecke("Eimer_Tripo"));
                    var eimer = (min + max) / 2 - (feuer + quer * 0.92f + zumRaum * 0.581f); // Rührstelle der Köchin am herausgezogenen Kessel
                    Pruefe.Wahr(new Vector2(eimer.X, eimer.Z).Length() > 0.3f, "Eimer steht am Platz der Köchin");
                }
            }
        }),
    };
}
