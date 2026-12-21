using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;

namespace Reichsgilde;

/// <summary>
/// Testszene „Haarfarbe je Figur“ (<c>--haartest=1</c>, nur mit Vulkan sinnvoll; Etappe H1 des Plans „Haar und Bärte ins Spiel“). Obere Reihe: vier Köpfe mit einem
/// <b>nachgebauten</b> Bart (Strähnenband aus einer Positionstextur, dieselbe Form wie TressFX sie liefert – TressFX selbst kommt erst in H3), jeder mit eigener
/// Haarfarbe als Instanzparameter; die vier Köpfe teilen sich <i>ein</i> Material, Positionstextur und Mesh-Aufbau, nur <c>lod_bucket</c> und <c>haarfarbe</c> unterscheiden sich.
/// Zweite Reihe: die Farbe nach Gen (<c>haar_helligkeit</c>, <c>haar_rot</c> → <see cref="FigurenBaukasten.HaarAusGenen"/>). Untere Reihe: die übrigen Haar-Shader
/// (Decal, Zopfkern, Zopf, Zopfstrang, Zopfleder, Mundraum) auf Kugeln, damit ihr Übersetzen auffällt.
/// Startoptionen (hinter „--“): <c>--haarende=&lt;Sekunden&gt;</c> (beendet mit Ausgabe „[haar] PRUEFUNG OK“ bzw. „FEHLER“), <c>--haarstrang=&lt;n&gt;</c> (Strähnen je Kopf, Vorgabe 1200),
/// <c>--haarverlauf=1</c> (Farbverlauf der Menschenbärte), <c>--haarwert=name:zahl,…</c> (Shader-Parameter des Bartmaterials setzen, zur Abstimmung), <c>--haarnah=1..4</c> (Kamera 0,66 m vor dem Bart dieses Kopfes, wie die Werkstatt). Tasten: Esc Ende; freie Kamera: rechte Maustaste halten, W A S D Q E, H.
/// </summary>
public partial class Haartest : Node
{
    public const string Szene = "res://scenes/Haartest.tscn";
    private static bool Einzelkopf => OS.GetCmdlineUserArgs().Contains("--frisurentest=1");
    public static bool Angefordert => Einzelkopf || OS.GetCmdlineUserArgs().Any(a => a == "--haartest" || (a.StartsWith("--haartest=") && a != "--haartest=0"));

    private const int Punkte = 8;   // Eckpunkte je Strähne (verts_per_strand)
    private const int Eimer = 4;    // LOD_BUCKETS des Shaders: Strähne b + k * 4 gehört zu Netz b
    private readonly Dictionary<string, string> _optionen = new();
    private readonly List<(GeometryInstance3D Netz, Color Soll)> _pruefung = new();
    private double _ende;

    public override void _Ready()
    {
        if (Einzelkopf)
        {
            Pruefszene();
            return;
        }
        foreach (var arg in OS.GetCmdlineUserArgs())
        {
            var teile = arg.TrimStart('-').Split('=', 2);
            if (teile.Length == 2) _optionen[teile[0]] = teile[1];
        }
        var ci = System.Globalization.CultureInfo.InvariantCulture;
        double.TryParse(_optionen.GetValueOrDefault("haarende", "0"), System.Globalization.NumberStyles.Float, ci, out _ende);
        var strang = int.TryParse(_optionen.GetValueOrDefault("haarstrang", "1200"), out var s) ? Math.Clamp(s, 50, 4000) : 1200;
        var verlauf = _optionen.GetValueOrDefault("haarverlauf", "0") == "1";

        // Licht und Himmel wie die Werkstatt („Spiel-Licht“, buehne.gd _umgebung): Filmic, Umgebungslicht (0,75, 0,75, 0,80) × 0,5, Sonne 1,3 aus (−50°, −25°)
        var himmel = new ProceduralSkyMaterial
        {
            SkyTopColor = new Color(0.30f, 0.50f, 0.85f), SkyHorizonColor = new Color(0.68f, 0.78f, 0.90f),
            GroundHorizonColor = new Color(0.68f, 0.78f, 0.90f), GroundBottomColor = new Color(0.35f, 0.32f, 0.28f),
        };
        AddChild(new WorldEnvironment
        {
            Environment = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = himmel }, TonemapMode = Godot.Environment.ToneMapper.Filmic,
                AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color(0.75f, 0.75f, 0.80f), AmbientLightEnergy = 0.5f,
                ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled,
            },
        });
        AddChild(new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-50, -25, 0), LightColor = new Color(1.0f, 0.97f, 0.9f), LightEnergy = 1.3f,
            ShadowEnabled = true, DirectionalShadowMaxDistance = 6, ShadowBias = 0.01f,
        });

        // Obere Reihe: dieselben Prüftöne wie --editorbart, hier unter Werkstatt-Licht.
        var farben = new[] { HaarFarbe.AusWerten(HaarFarbe.Dunkelbraun), HaarFarbe.AusWerten(HaarFarbe.Rot), HaarFarbe.AusWerten(HaarFarbe.Blond), HaarFarbe.Grau };
        var strand = BartMaterial(strang, verlauf);
        for (var i = 0; i < Eimer; i++)
            KopfMitBart(new Vector3((i - 1.5f) * 0.62f, 1.7f, 0), i, strang, strand, farben[i]);

        // Zweite Reihe: Farbe nach Gen (Zwerge 1–4)
        var genFarben = new List<Color>();
        for (var i = 0; i < Eimer; i++)
        {
            var erbgut = FigurenBaukasten.ErbgutFuer(Volk.Zwerg, 11 + i);
            var haar = PortraetAnzeige.Farbe(FigurenBaukasten.HaarAusGenen(erbgut, Volk.Zwerg));
            genFarben.Add(HaarFarbe.Bart(haar, erbgut));
        }
        // eigener Satz Strähnen für die zweite Reihe: gleiches Material, eigene Netze (anderer Mittelpunkt, gleiche Positionstextur geht nicht – die Punkte sind Weltkoordinaten)
        var strand2 = BartMaterial(strang, verlauf, new Vector3(0, -0.62f, 0));
        for (var i = 0; i < Eimer; i++)
            KopfMitBart(new Vector3((i - 1.5f) * 0.62f, 1.08f, 0), i, strang, strand2, genFarben[i], new Vector3(0, -0.62f, 0));

        MaterialReihe();
        var kamera = new FreieKamera { Fov = 50, Current = true, Position = new Vector3(0, 1.2f, 2.9f) };
        AddChild(kamera);
        kamera.LookAt(new Vector3(0, 1.15f, 0));
        if (int.TryParse(_optionen.GetValueOrDefault("haarnah", "0"), out var nah) && nah is >= 1 and <= Eimer)   // wie die Werkstatt-Kamera: 0,66 m vor dem Bart des Kopfes <nah>
        {
            var x = (nah - 1 - 1.5f) * 0.62f;
            kamera.Position = new Vector3(x, 1.62f, 0.66f);
            kamera.LookAt(new Vector3(x, 1.57f, 0));
        }
        GD.Print($"[haar] start renderer={RenderingServer.GetCurrentRenderingMethod()} straehnen={strang} koepfe={_pruefung.Count}");
    }

    public override void _Process(double delta)
    {
        if (_ende > 0 && Time.GetTicksMsec() / 1000.0 > _ende)
        {
            Pruefen();
            GetTree().Quit();
        }
    }

    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (e is InputEventKey { Pressed: true, Keycode: Key.Escape }) GetTree().Quit();
    }

    /// <summary>Prüffall: jede Instanz trägt genau ihre eigene Farbe zurück, und es gibt mindestens zwei verschiedene.</summary>
    private void Pruefen()
    {
        var fehler = 0;
        foreach (var (netz, soll) in _pruefung)
        {
            var ist = netz.GetInstanceShaderParameter(HaarFarbe.Parameter).AsColor();
            var erwartet = HaarFarbe.Linear(soll);
            if (Math.Abs(ist.R - erwartet.R) > 0.002f || Math.Abs(ist.G - erwartet.G) > 0.002f || Math.Abs(ist.B - erwartet.B) > 0.002f) fehler++;
        }
        var verschieden = _pruefung.Select(p => p.Soll).Distinct().Count();
        if (verschieden < 2) fehler++;
        GD.Print(fehler == 0 ? $"[haar] PRUEFUNG OK ({_pruefung.Count} Koepfe, {verschieden} verschiedene Farben)" : $"[haar] PRUEFUNG FEHLER ({fehler})");
    }

    private ShaderMaterial BartMaterial(int strang, bool verlauf, Vector3? versatz = null)
    {
        var shader = GD.Load<Shader>("res://assets/shader/haar_strand.gdshader");
        var m = new ShaderMaterial { Shader = shader };
        m.SetShaderParameter("positions", PositionsTextur(strang, versatz ?? Vector3.Zero));
        m.SetShaderParameter("strand_uvs", UvTextur(strang * Eimer));
        m.SetShaderParameter("verts_per_strand", Punkte);
        HaarFarbe.WerkstattWerte(m);
        foreach (var paar in _optionen.GetValueOrDefault("haarwert", "").Split(',', StringSplitOptions.RemoveEmptyEntries))   // Abstimmung: --haarwert=name:zahl,name:zahl
        {
            var t = paar.Split(':');
            if (t.Length == 2 && float.TryParse(t[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v)) m.SetShaderParameter(t[0], v);
        }
        m.SetShaderParameter("korrektur", 0.0f);   // keine Haut-Korrektur: es gibt weder Ankerdaten noch Kopfnetz
        m.SetShaderParameter("verlauf_an", verlauf ? 1.0f : 0.0f);
        return m;
    }

    /// <summary>Ein Kopf (Kugel) mit Barthaar: Netz mit <paramref name="eimer"/> als <c>lod_bucket</c>, Farbe als Instanzparameter.</summary>
    private void KopfMitBart(Vector3 mitte, int eimer, int strang, ShaderMaterial material, Color bartSrgb, Vector3? versatz = null)
    {
        AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.11f, Height = 0.22f }, Position = mitte, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.78f, 0.58f, 0.46f), Roughness = 0.8f } });
        var netz = new MeshInstance3D { Mesh = StraehnenNetz(strang), MaterialOverride = material, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        AddChild(netz);
        netz.SetInstanceShaderParameter("lod_bucket", eimer);
        HaarFarbe.Setzen(netz, bartSrgb);
        _pruefung.Add((netz, bartSrgb));
    }

    /// <summary>Netz ohne Eckpunkt-Daten: zwei Bandpunkte je Haarpunkt, die Lage holt der Shader (VERTEX_ID) aus der Positionstextur.</summary>
    private static ArrayMesh StraehnenNetz(int strang)
    {
        var punkte = strang * Punkte * 2;
        var ecken = new Vector3[punkte];
        var index = new int[strang * (Punkte - 1) * 6];
        var n = 0;
        for (var k = 0; k < strang; k++)
            for (var j = 0; j < Punkte - 1; j++)
            {
                var a = (k * Punkte + j) * 2;
                index[n++] = a; index[n++] = a + 1; index[n++] = a + 2;
                index[n++] = a + 1; index[n++] = a + 3; index[n++] = a + 2;
            }
        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = ecken;
        arrays[(int)Mesh.ArrayType.Index] = index;
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        mesh.CustomAabb = new Aabb(new Vector3(-3, -1, -3), new Vector3(6, 5, 6));   // die Lage steht in der Textur, nicht im Netz
        return mesh;
    }

    /// <summary>Positionstextur wie TressFX sie liefert: je Haarpunkt (x, y, z) in Weltkoordinaten, w = verpackte Richtung; Strähne g gehört zu Eimer g % 4, Kopf = Eimer.</summary>
    private static ImageTexture PositionsTextur(int strang, Vector3 versatz)
    {
        const int breite = 1024;
        var gesamt = strang * Eimer;
        var hoehe = (gesamt * Punkte + breite - 1) / breite;
        var daten = new float[breite * hoehe * 4];
        var zufall = new RandomNumberGenerator { Seed = 4711 };
        for (var g = 0; g < gesamt; g++)
        {
            var kopf = g % Eimer;
            var mitte = new Vector3((kopf - 1.5f) * 0.62f, 1.7f, 0) + versatz + new Vector3(0, 0, 0);
            if (versatz != Vector3.Zero) mitte = new Vector3((kopf - 1.5f) * 0.62f, 1.08f, 0);
            var lang = zufall.RandfRange(0.15f, 0.28f);
            var lange = Mathf.DegToRad(zufall.RandfRange(-70f, 70f));
            var breitegrad = Mathf.DegToRad(zufall.RandfRange(-62f, -22f));
            var aussen = new Vector3(Mathf.Cos(breitegrad) * Mathf.Sin(lange), Mathf.Sin(breitegrad), Mathf.Cos(breitegrad) * Mathf.Cos(lange));
            var wurzel = mitte + aussen * 0.108f;
            var waag = new Vector3(aussen.X, 0, aussen.Z).Normalized();
            var seit = new Vector3(zufall.RandfRange(-1f, 1f), 0, zufall.RandfRange(-1f, 1f)) * 0.008f;
            var ps = new Vector3[Punkte];
            for (var j = 0; j < Punkte; j++)
            {
                var t = j / (float)(Punkte - 1);
                ps[j] = wurzel + waag * 0.035f * Mathf.Sin(t * Mathf.Pi * 0.5f) + Vector3.Down * lang * t + seit * t;
            }
            for (var j = 0; j < Punkte; j++)
            {
                var tang = (ps[Math.Min(j + 1, Punkte - 1)] - ps[Math.Max(j - 1, 0)]).Normalized();
                var gi = g * Punkte + j;
                daten[gi * 4] = ps[j].X; daten[gi * 4 + 1] = ps[j].Y; daten[gi * 4 + 2] = ps[j].Z; daten[gi * 4 + 3] = Verpacken(tang);
            }
        }
        var bytes = new byte[daten.Length * 4];
        Buffer.BlockCopy(daten, 0, bytes, 0, bytes.Length);
        return ImageTexture.CreateFromImage(Image.CreateFromData(breite, hoehe, false, Image.Format.Rgbaf, bytes));
    }

    private static ImageTexture UvTextur(int gesamt)
    {
        var daten = new float[gesamt * 4];
        for (var i = 0; i < gesamt; i++) { daten[i * 4] = 0.5f; daten[i * 4 + 1] = 0.5f; daten[i * 4 + 3] = 1f; }
        var bytes = new byte[daten.Length * 4];
        Buffer.BlockCopy(daten, 0, bytes, 0, bytes.Length);
        return ImageTexture.CreateFromImage(Image.CreateFromData(gesamt, 1, false, Image.Format.Rgbaf, bytes));
    }

    /// <summary>Gegenstück zu <c>unpack_tangent</c> im Shader: Oktaeder-Verpackung, 12 + 12 Bit.</summary>
    private static float Verpacken(Vector3 n)
    {
        n /= Math.Abs(n.X) + Math.Abs(n.Y) + Math.Abs(n.Z);
        var e = new Vector2(n.X, n.Y);
        if (n.Z < 0) e = new Vector2((1f - Math.Abs(n.Y)) * (n.X >= 0 ? 1f : -1f), (1f - Math.Abs(n.X)) * (n.Y >= 0 ? 1f : -1f));
        var x = (int)MathF.Round((e.X * 0.5f + 0.5f) * 4095f);
        var y = (int)MathF.Round((e.Y * 0.5f + 0.5f) * 4095f);
        return x * 4096f + y;
    }

    /// <summary>Untere Reihe: Kugeln mit den übrigen Haar-Shadern, jede in einer eigenen Haarfarbe.</summary>
    private void MaterialReihe()
    {
        var rauschen = new NoiseTexture2D { Noise = new FastNoiseLite { Frequency = 0.08f }, Width = 256, Height = 256 };
        var namen = new[] { "haar_decal", "haar_zopf_kern", "haar_zopf", "haar_zopf_strang", "haar_zopf_leder", "haar_mundraum" };
        var farben = new[] { Haarfarbe.Schwarz, Haarfarbe.Braun, Haarfarbe.Blond, Haarfarbe.Rot, Haarfarbe.Silberblond, Haarfarbe.Hellblond };
        for (var i = 0; i < namen.Length; i++)
        {
            var kugel = new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.1f, Height = 0.2f }, Position = new Vector3((i - 2.5f) * 0.45f, 0.35f, 0.2f) };
            var m = new ShaderMaterial { Shader = GD.Load<Shader>($"res://assets/shader/{namen[i]}.gdshader") };
            if (namen[i] == "haar_decal") { m.SetShaderParameter("bart", rauschen); kugel.MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(0.78f, 0.58f, 0.46f) }; kugel.MaterialOverlay = m; }
            else kugel.MaterialOverride = m;
            AddChild(kugel);
            if (namen[i] is "haar_decal" or "haar_zopf_kern" or "haar_zopf" or "haar_zopf_strang")
            {
                HaarFarbe.Setzen(kugel, PortraetAnzeige.Farbe(farben[i]));
                _pruefung.Add((kugel, PortraetAnzeige.Farbe(farben[i])));
            }
        }
    }
}
