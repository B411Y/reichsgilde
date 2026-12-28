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

    static float Abstand(Vector2 p, Vector2 a, Vector2 b)
    {
        var t = Vector2.Distance(a, b) < 1e-6f ? 0f : Math.Clamp(Vector2.Dot(p - a, b - a) / Vector2.DistanceSquared(a, b), 0f, 1f);
        return Vector2.Distance(p, Vector2.Lerp(a, b, t));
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

        public IEnumerable<Vector2> Stellen(string knoten, string art)
        {
            foreach (var flaeche in J.GetProperty("meshes")[Knoten[knoten].GetProperty("mesh").GetInt32()].GetProperty("primitives").EnumerateArray())
            {
                var nummer = flaeche.GetProperty("attributes").GetProperty(art).GetInt32();
                var uv = Werte(nummer, 2);
                var zahl = J.GetProperty("accessors")[nummer].GetProperty("count").GetInt32();
                for (var i = 0; i < zahl; i++) yield return new Vector2(uv(i, 0), uv(i, 1));
            }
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
            Pruefe.Wahr(spiel.Contains("var halsstoff = (BaseMaterial3D)haubenstoff.Duplicate();") && spiel.Contains("haubenhals.MaterialOverride = halsstoff;"), "Der Hals bekommt den Stoff der Haube nicht");
            // Neben den Flächen der Haube ist ihre Verdeckung im Blatt schwarz: über UV1 gelesen gäbe das dunkle Keile auf dem Hals
            Pruefe.Wahr(spiel.Contains("halsstoff.AOOnUV2 = true;"), "Der Hals liest die Verdeckung nicht über UV2");
            var zahl = 0;
            foreach (var (name, plan) in Stuben())
            {
                if (plan.Stufe != 1) continue;
                zahl++;
                var stube = new Glb(Datei(name));
                var (feuer, zumRaum, quer) = Richtungen(stube, plan);
                var haube = new Glb(Datei(plan.KaminDatei)).Ecken(plan.Sonderhaus ? "Kamin_Mensch_S1_G1" : plan.Volk == "mensch" ? "Kamin_Mensch" : "Haube_Stufe_1").ToList();
                // Menschen, Grundform 1: eigener Kamin, dessen Oberkante weiter nach vorn und hinten reicht
                var (vorn, hinten) = plan.Sonderhaus ? (0.28f, -0.71f) : (0.12f, -0.48f);
                var naht = haube.Max(e => e.Ort.Y);
                // UV2 (dort liest das Spiel die Verdeckung) liegt an der Oberkante der Haube, also auf ihrer eigenen Fläche
                var kante = new Glb(Datei(plan.KaminDatei)).Ecken(plan.Sonderhaus ? "Kamin_Mensch_S1_G1" : plan.Volk == "mensch" ? "Kamin_Mensch" : "Haube_Stufe_1")
                    .Where(e => e.Ort.Y > naht - 0.001f).Select(e => e.Uv).ToList();
                foreach (var p in stube.Stellen("Haubenhals", "TEXCOORD_1"))
                    Pruefe.Wahr(kante.Any(a => kante.Any(b => Abstand(p, a, b) < 0.012f)), $"{name}: UV2 {p} liegt nicht an der Oberkante der Haube");
                Vector3 Kaminraum(Vector3 p) => new(Vector3.Dot(p - feuer, quer), p.Y - Kaminplan.Boden, Vector3.Dot(p - feuer, zumRaum));
                foreach (var (a, b, c) in stube.Dreiecke("Raum"))
                {
                    var (min, max) = Kasten(new[] { (Kaminraum(a), Kaminraum(b), Kaminraum(c)) });
                    Pruefe.Wahr(!(min.Y > naht - 0.01f && min.X > -0.36f && max.X < 0.36f && min.Z > hinten - 0.01f && max.Z < vorn + 0.01f), name + ": Schornstein noch in „Raum“");
                }
                var hals = stube.Ecken("Haubenhals").Select(e => (Ort: Kaminraum(e.Ort), e.Uv)).ToList();
                Pruefe.Wahr(MathF.Abs(hals.Min(e => e.Ort.Y) - (naht - 0.02f)) < 0.002f && hals.Max(e => e.Ort.Y) > naht + 1.5f, name + ": Hals sitzt nicht auf der Haube");
                // an den vier Ecken der Naht (2 cm übergreifend): dieselbe Stelle im Blatt wie die Haube (höchstens 2,5 cm und 20 Bildpunkte daneben)
                foreach (var (x, z) in new[] { (-0.35f, vorn), (0.35f, vorn), (-0.35f, hinten), (0.35f, hinten) })
                {
                    var unten = hals.Where(e => Vector3.Distance(e.Ort, new Vector3(x, naht - 0.02f, z)) < 0.006f).ToList();
                    Pruefe.Wahr(unten.Count > 0, $"{name}: Ecke {x}/{z} fehlt am Hals");
                    var daneben = haube.Where(e => Vector3.Distance(e.Ort, new Vector3(x, naht, z)) < 0.025f).ToList();
                    foreach (var e in unten)
                        Pruefe.Wahr(daneben.Any(h => Vector2.Distance(h.Uv, e.Uv) < 0.01f), $"{name}: Sprung an der Naht bei {x}/{z}, UV {e.Uv}");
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
                var uv = new Glb(Datei(name)).Ecken("Haubenhals").Select(e => e.Uv).ToList();
                // je Viereck die Fläche zwischen seinen Ecken an 8 x 8 Stellen: mittlere Helligkeit und dunkelster/hellster Ausreißer
                var mittel = new List<float>();
                // hals.py legt je Lage acht Ecken an: vier Stellen quer, je unten und oben, also drei Vierecke
                Pruefe.Gleich(0, uv.Count % 8);
                foreach (var i in Enumerable.Range(0, uv.Count / 8 * 3).Select(n => n / 3 * 8 + n % 3 * 2))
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
