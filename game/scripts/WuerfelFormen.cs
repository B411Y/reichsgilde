using Godot;

namespace Reichsgilde;

/// <summary>
/// Die Modelle der Würfelbühne: Liegt eine Datei unter <c>assets/modelle/wuerfel/</c> (<c>brett.glb</c>, <c>becher.glb</c>, <c>wuerfel.glb</c>, in Metern),
/// wird sie genommen, sonst ein schlichter Platzhalter aus Code mit gemalten Flächen (Eiche, Leder, Knochen). Ursprung: Würfel in der Mitte, Brett auf der
/// Spielfläche, Becher am Boden. Den Stoßkörper legt <see cref="WuerfelVorrat"/> an, nicht das Modell.
/// </summary>
public static class WuerfelFormen
{
    private const string Ordner = "res://assets/modelle/wuerfel/";

    // „stoffe“ sammelt, was im gerechneten Kerzenlicht steht: Die Bühne gibt diesen Stoffen jedes Bild den Ort der Flamme und die Lage von Würfeln und Becher.
    // Glanz: Leder und Eiche blank gerieben, die Würfel matt, damit kein Schimmer über den Augen liegt
    public static Node3D Brett(List<ShaderMaterial> stoffe) => Datei("brett", 1, 0.92f, 0.5f, stoffe) ?? BrettAusCode();
    public static Node3D Becher(List<ShaderMaterial> stoffe) => Datei("becher", 2, 1, 0.5f, stoffe) ?? BecherAusCode();
    public static Node3D Wuerfel(int nummer, List<ShaderMaterial> stoffe) => Datei("wuerfel", 3 + nummer, 1, 0.2f, stoffe) ?? WuerfelAusCode();

    /// <summary>Das Kerzenlicht trifft diese Ebene nicht (<c>light_cull_mask</c> in der Szene): Der Leuchter steht zu nah an ihm und rechnet sein Licht selbst.</summary>
    private const uint LeuchterEbene = 2;

    /// <summary>Der Kerzenleuchter ohne Flamme. Das Wachs leuchtet von innen (<c>kerzenleuchter.gdshader</c>); <paramref name="stoff"/> nimmt Ort und Helligkeit der Flamme an.</summary>
    public static Node3D Kerze(out ShaderMaterial stoff)
    {
        var modell = GD.Load<PackedScene>(Ordner + "kerzenleuchter.glb").Instantiate<Node3D>();
        modell.Scale = Vector3.One * WuerfelModell.Massstab * WuerfelModell.KerzeMassstab;
        stoff = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/kerzenleuchter.gdshader") };
        foreach (var teil in modell.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
        {
            var geliefert = (BaseMaterial3D)teil.GetActiveMaterial(0);
            stoff.SetShaderParameter("farbe", geliefert.AlbedoTexture);
            stoff.SetShaderParameter("normale", geliefert.NormalTexture);
            stoff.SetShaderParameter("rauheit", geliefert.RoughnessTexture);
            teil.MaterialOverride = stoff;
            teil.Layers = LeuchterEbene;
            teil.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }
        return modell;
    }

    /// <summary>
    /// Erstarrte Tropfen vom Talg (Nutzer, WU-27): einige auf dem Teller, einer läuft über seinen Rand, ein paar daneben auf Plan und Tisch. Flache helle Kuppen, jede anders;
    /// ihr Licht rechnen sie wie der Leuchter selbst (<paramref name="stoff"/> nimmt Ort und Helligkeit der Flamme an). Ursprung ist der Fuß des Leuchters.
    /// </summary>
    public static MeshInstance3D Wachstropfen(out ShaderMaterial stoff)
    {
        const float teller = 0.064f; // so hoch liegt der Boden des Tellers
        var tropfen = new (float X, float Y, float Z, float Radius, float Hoch, float Lang, float Winkel)[]
        {
            (-0.176f, teller, 0.075f, 0.027f, 0.009f, 1.2f, 0.4f), (0.128f, teller, 0.143f, 0.033f, 0.011f, 1.3f, 2.3f), (0.166f, teller, 0.182f, 0.015f, 0.006f, 1.1f, 0),
            (0.30f, 0.112f, 0.118f, 0.02f, 0.012f, 1.9f, 0.35f), // auf dem Rand
            (0.405f, 0.006f, 0.182f, 0.036f, 0.010f, 1.25f, 0.5f), (0.47f, 0.006f, 0.09f, 0.017f, 0.006f, 1.05f, 1.2f), (0.216f, 0.006f, 0.45f, 0.026f, 0.008f, 1.35f, 1.9f),
        };
        const int ecken = 26;
        var profil = new (float R, float H, float Hell)[] { (1, 0, 0.5f), (0.985f, 0.4f, 0.85f), (0.86f, 0.76f, 1), (0.58f, 0.95f, 1), (0.26f, 1, 1) }; // unten dunkler, dort liegt er auf
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        var basis = 0;
        foreach (var t in tropfen)
        {
            foreach (var (r, h, hell) in profil)
                for (var k = 0; k < ecken; k++)
                {
                    var a = Mathf.Tau * k / ecken;
                    var rund = t.Radius * r * (1 + r * (0.10f * Mathf.Sin(2 * a + t.X * 40) + 0.07f * Mathf.Sin(3 * a + t.Z * 50)));
                    Punkt(new Vector3(t.X, t.Y + t.Hoch * h, t.Z) + new Vector3(Mathf.Cos(a) * rund * t.Lang, 0, Mathf.Sin(a) * rund).Rotated(Vector3.Up, t.Winkel), hell);
                }
            Punkt(new Vector3(t.X, t.Y + t.Hoch, t.Z), 1);
            for (var ring = 0; ring + 1 < profil.Length; ring++)
                for (var k = 0; k < ecken; k++)
                {
                    var (p, q) = (basis + ring * ecken + k, basis + ring * ecken + (k + 1) % ecken);
                    foreach (var i in new[] { p, q, p + ecken, q, q + ecken, p + ecken }) st.AddIndex(i);
                }
            var oben = basis + (profil.Length - 1) * ecken;
            for (var k = 0; k < ecken; k++) foreach (var i in new[] { oben + k, oben + (k + 1) % ecken, oben + ecken }) st.AddIndex(i);
            basis += profil.Length * ecken + 1;
        }
        st.GenerateNormals();
        st.GenerateTangents(); // der Shader des Leuchters liest ein Normalenbild
        void Punkt(Vector3 p, float hell) { st.SetColor(new Color(hell, hell, hell)); st.SetUV(new Vector2(p.X, p.Z)); st.AddVertex(p); }
        stoff = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/kerzenleuchter.gdshader") };
        var talg = Image.CreateEmpty(1, 1, false, Image.Format.Rgb8);
        talg.Fill(new Color(0.88f, 0.8f, 0.6f));
        stoff.SetShaderParameter("farbe", ImageTexture.CreateFromImage(talg));
        stoff.SetShaderParameter("leuchter_licht", 2.7f); // heller als das Pergament daneben: Talg lässt das Licht herein
        stoff.SetShaderParameter("blank", 0.55f);
        return new MeshInstance3D { Name = "Wachstropfen", Mesh = st.Commit(), MaterialOverride = stoff, Layers = LeuchterEbene, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    }

    /// <summary>Die Flamme (<c>kerzenflamme.gdshader</c>): ein Kasten, dessen Ursprung am Docht sitzt, mit Platz für Neigung und Höhe.</summary>
    public static MeshInstance3D Flamme(out ShaderMaterial stoff)
    {
        stoff = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/kerzenflamme.gdshader") };
        const float unten = 0.04f, hoch = unten + WuerfelModell.FlammeHoehe * 1.15f;
        var kasten = new ArrayMesh();
        var flaechen = new BoxMesh { Size = new Vector3(0.6f, hoch, 0.6f) }.GetMeshArrays();
        flaechen[(int)Mesh.ArrayType.Vertex] = flaechen[(int)Mesh.ArrayType.Vertex].AsVector3Array().Select(p => p + Vector3.Up * (hoch / 2 - unten)).ToArray();
        kasten.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, flaechen);
        return new MeshInstance3D { Name = "Flamme", Mesh = kasten, MaterialOverride = stoff, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    }

    /// <summary>
    /// Ein Stoff im gerechneten Licht der Kerze (<c>kerzenschatten.gdshaderinc</c>). <paramref name="ding"/>: 0 Tisch, 1 Brett, 2 Becher, 3 und 4 die Würfel;
    /// <paramref name="glanz"/>: Stärke des Glanzflecks. Die Maße der Schattenformen sind die der Bühne.
    /// </summary>
    private static ShaderMaterial ImKerzenlicht(string shader, int ding, float glanz, List<ShaderMaterial> stoffe)
    {
        var stoff = new ShaderMaterial { Shader = GD.Load<Shader>($"res://assets/shader/{shader}.gdshader") };
        stoff.SetShaderParameter("ding", ding);
        stoff.SetShaderParameter("glanz", glanz);
        stoff.SetShaderParameter("brett_innen", new Vector2(WuerfelModell.BrettBreite, WuerfelModell.BrettTiefe) / 2);
        stoff.SetShaderParameter("brett_rand", WuerfelModell.RandBreite);
        stoff.SetShaderParameter("brett_hoch", new Vector2(-WuerfelModell.TischTiefe, WuerfelModell.RandHoehe));
        stoff.SetShaderParameter("kante", WuerfelModell.Kante);
        stoff.SetShaderParameter("becher_hoch", WuerfelModell.BecherHoehe);
        stoffe.Add(stoff);
        return stoff;
    }

    /// <summary>Das gelieferte Modell in Bühnengröße mit seinen Texturen. <paramref name="rauheit"/>: Faktor für das Rauheitsbild (kleiner: blanker).</summary>
    private static Node3D? Datei(string name, int ding, float rauheit, float glanz, List<ShaderMaterial> stoffe)
    {
        var pfad = $"{Ordner}{name}.glb";
        if (!ResourceLoader.Exists(pfad) || GD.Load<PackedScene>(pfad)?.InstantiateOrNull<Node3D>() is not { } modell) return null;
        modell.Scale = Vector3.One * WuerfelModell.Massstab;
        foreach (var teil in modell.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>())
            if (teil.GetActiveMaterial(0) is BaseMaterial3D geliefert)
            {
                var stoff = ImKerzenlicht("wuerfelding", ding, glanz, stoffe);
                stoff.SetShaderParameter("farbe", geliefert.AlbedoTexture);
                stoff.SetShaderParameter("normale", geliefert.NormalTexture);
                stoff.SetShaderParameter("rauheit", geliefert.RoughnessTexture);
                stoff.SetShaderParameter("rauheit_mal", rauheit);
                teil.MaterialOverride = stoff;
            }
        var huelle = new Node3D();
        huelle.AddChild(modell);
        return huelle;
    }

    // ── Gemalte Flächen ──────────────────────────────────────────────────────

    private static float Streu(int x, int y, int saat)
    {
        unchecked
        {
            var h = (uint)(x * 374761393 + y * 668265263 + saat * 1274126177);
            h = (h ^ (h >> 13)) * 1274126177;
            return ((h ^ (h >> 16)) & 0xFFFFFF) / 16777215f;
        }
    }

    /// <summary>Weiches Rauschen, kachelt mit der Zahl der Felder.</summary>
    private static float Rauschen(float u, float v, int felderU, int felderV, int saat)
    {
        var (x, y) = (u * felderU, v * felderV);
        var (xi, yi) = (Mathf.FloorToInt(x), Mathf.FloorToInt(y));
        var (fx, fy) = (x - xi, y - yi);
        (fx, fy) = (fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy));
        float P(int a, int b) => Streu(Mathf.PosMod(a, felderU), Mathf.PosMod(b, felderV), saat);
        return Mathf.Lerp(Mathf.Lerp(P(xi, yi), P(xi + 1, yi), fx), Mathf.Lerp(P(xi, yi + 1), P(xi + 1, yi + 1), fx), fy);
    }

    private static ImageTexture Malen(int breite, int hoehe, Func<float, float, Color> farbe)
    {
        var daten = new byte[breite * hoehe * 3];
        for (var y = 0; y < hoehe; y++)
            for (var x = 0; x < breite; x++)
            {
                var c = farbe((x + 0.5f) / breite, (y + 0.5f) / hoehe);
                var i = (y * breite + x) * 3;
                (daten[i], daten[i + 1], daten[i + 2]) = ((byte)(Mathf.Clamp(c.R, 0, 1) * 255), (byte)(Mathf.Clamp(c.G, 0, 1) * 255), (byte)(Mathf.Clamp(c.B, 0, 1) * 255));
            }
        var bild = Image.CreateFromData(breite, hoehe, false, Image.Format.Rgb8, daten);
        bild.GenerateMipmaps();
        return ImageTexture.CreateFromImage(bild);
    }

    /// <summary>Weich gestufter Wert: sichtbare Pinselflächen statt glatter Verläufe.</summary>
    private static float Stufen(float w, int stufen)
    {
        var s = w * stufen;
        var i = Mathf.Floor(s);
        return (i + Mathf.SmoothStep(0.3f, 0.7f, s - i)) / stufen;
    }

    /// <summary>Eiche: Bretter längs (u), Maserung in langen Pinselzügen, dunkle Fugen mit hellerer Kante.</summary>
    private static ImageTexture Eiche(Color dunkel, Color hell, int bretter, int saat) => Malen(1024, 512, (u, v) =>
    {
        var brett = Mathf.FloorToInt(v * bretter);
        var im = v * bretter - brett;
        var u2 = u + Streu(brett, 7, saat);
        var welle = (Rauschen(u2, v, 5, 4 * bretter, saat) - 0.5f) * 0.05f;
        var zug = Rauschen(u2, v + welle, 6, 22 * bretter, saat + 1);
        var fein = Rauschen(u2, v + welle, 24, 64 * bretter, saat + 2);
        var fleck = Rauschen(u2, v, 8, 3 * bretter, saat + 3);
        var w = Stufen(Mathf.Clamp(0.5f * zug + 0.22f * fein + 0.36f * fleck - 0.04f, 0, 1), 6);
        var c = dunkel.Lerp(hell, w) * (0.9f + 0.2f * Streu(brett, 3, saat));
        var fuge = bretter < 2 ? 1 : Mathf.Min(im, 1 - im);
        if (bretter > 1) c *= Mathf.Lerp(0.35f, 1f, Mathf.SmoothStep(0.004f, 0.035f, fuge)) + 0.12f * Mathf.SmoothStep(0.03f, 0.05f, fuge) * (1 - Mathf.SmoothStep(0.05f, 0.11f, fuge));
        return c;
    });

    private static ImageTexture Leder() => Malen(512, 512, (u, v) =>
    {
        var gross = Rauschen(u, v, 5, 4, 41);
        var flaeche = Rauschen(u + 0.02f * Rauschen(u, v, 24, 24, 5), v, 16, 12, 42);
        var korn = Rauschen(u, v, 90, 70, 43);
        var kratzer = Mathf.SmoothStep(0.8f, 0.9f, Rauschen(u, v + u * 2, 6, 120, 44));
        var w = Stufen(Mathf.Clamp(0.55f * gross + 0.4f * flaeche, 0, 1), 6) + 0.1f * (korn - 0.5f) + 0.1f * kratzer;
        return new Color(0.19f, 0.11f, 0.065f).Lerp(new Color(0.5f, 0.31f, 0.18f), Mathf.Clamp(w, 0, 1));
    });

    private static ImageTexture Knochen() => Malen(256, 256, (u, v) =>
    {
        var w = Stufen(0.6f * Rauschen(u, v, 4, 5, 61) + 0.4f * Rauschen(u, v, 9, 14, 62), 5);
        var c = new Color(0.66f, 0.57f, 0.42f).Lerp(new Color(0.85f, 0.79f, 0.66f), w);
        if (Rauschen(u, v, 8, 60, 63) > 0.84f) c *= 0.9f; // feine Poren längs im Knochen
        var kante = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v));
        return c.Lerp(new Color(0.92f, 0.88f, 0.78f), 0.45f * (1 - Mathf.SmoothStep(0.02f, 0.12f, kante))); // abgegriffene helle Kanten
    });

    /// <summary>Gemalte Helligkeit als Eckfarbe: Eckfarben reichen nur bis 1, darum hier geteilt und in <see cref="Stoff"/> wieder aufgehoben.</summary>
    private static Color Ton(float hell) => new(hell / 1.5f, hell / 1.5f, hell / 1.5f);

    private static StandardMaterial3D Stoff(Texture2D bild, float rauheit) =>
        new() { AlbedoTexture = bild, AlbedoColor = new Color(1.5f, 1.5f, 1.5f), VertexColorUseAsAlbedo = true, Roughness = rauheit, MetallicSpecular = 0.35f, TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic };

    // ── Platzhalter ──────────────────────────────────────────────────────────

    /// <summary>Quader mit gebrochenen Kanten; die Kanten sind heller, die Unterseite dunkler gemalt. Bild längs der längeren Seite.</summary>
    private static ArrayMesh Balken(Vector3 g, float fase, float bildLaenge, float versatz = 0)
    {
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        var h = g / 2;
        var laengsX = g.X >= g.Z;
        Vector2 Uv(Vector3 p, Vector3 n)
        {
            var (l, q) = laengsX ? (p.X, Mathf.Abs(n.Z) > 0.7f ? p.Y : p.Z) : (p.Z, Mathf.Abs(n.X) > 0.7f ? p.Y : p.X);
            return new Vector2(l / bildLaenge + versatz, q / (bildLaenge / 2) + versatz * 1.7f);
        }
        void Viereck(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float hell)
        {
            var n = (b - a).Cross(d - a).Normalized();
            if (n.Dot(a + b + c + d) < 0) (b, d, n) = (d, b, -n);
            foreach (var p in new[] { a, c, b, a, d, c })
            {
                var tief = Mathf.Lerp(0.72f, 1f, Mathf.Clamp((p.Y + h.Y) / g.Y, 0, 1));
                st.SetNormal(n);
                st.SetColor(Ton(hell * tief));
                st.SetUV(Uv(p, n));
                st.AddVertex(p);
            }
        }
        for (var achse = 0; achse < 3; achse++)
            foreach (var s in new[] { -1f, 1f })
            {
                var (i, j) = ((achse + 1) % 3, (achse + 2) % 3);
                Vector3 P(float a, float b) { var p = Vector3.Zero; p[achse] = s * h[achse]; p[i] = a * (h[i] - fase); p[j] = b * (h[j] - fase); return p; }
                Viereck(P(-1, -1), P(1, -1), P(1, 1), P(-1, 1), 1f);
                foreach (var t in new[] { -1f, 1f }) // Fase zwischen den Seiten achse und i
                {
                    Vector3 K(bool erste, float b) { var p = Vector3.Zero; p[achse] = s * (h[achse] - (erste ? 0 : fase)); p[i] = t * (h[i] - (erste ? fase : 0)); p[j] = b * (h[j] - fase); return p; }
                    Viereck(K(true, -1), K(true, 1), K(false, 1), K(false, -1), 1.28f);
                }
            }
        foreach (var x in new[] { -1f, 1f }) // die acht Ecken
            foreach (var y in new[] { -1f, 1f })
                foreach (var z in new[] { -1f, 1f })
                {
                    var (a, b, c) = (new Vector3(x * h.X, y * (h.Y - fase), z * (h.Z - fase)), new Vector3(x * (h.X - fase), y * h.Y, z * (h.Z - fase)), new Vector3(x * (h.X - fase), y * (h.Y - fase), z * h.Z));
                    var n = new Vector3(x, y, z).Normalized();
                    foreach (var p in x * y * z > 0 ? new[] { a, c, b } : new[] { a, b, c })
                    {
                        st.SetNormal(n);
                        st.SetColor(Ton(1.28f));
                        st.SetUV(Uv(p, n));
                        st.AddVertex(p);
                    }
                }
        return st.Commit();
    }

    private static MeshInstance3D Teil(Mesh netz, Material stoff, Vector3 ort) => new() { Mesh = netz, MaterialOverride = stoff, Position = ort };

    private static Node3D BrettAusCode()
    {
        var wurzel = new Node3D();
        var flaeche = Stoff(Eiche(new Color(0.25f, 0.17f, 0.1f), new Color(0.6f, 0.46f, 0.3f), 3, 11), 0.72f);
        var rahmen = Stoff(Eiche(new Color(0.17f, 0.11f, 0.065f), new Color(0.44f, 0.31f, 0.19f), 1, 23), 0.6f);
        const float b = WuerfelModell.BrettBreite, t = WuerfelModell.BrettTiefe, r = WuerfelModell.RandHoehe, w = WuerfelModell.RandBreite, u = WuerfelModell.TischTiefe;
        // Spielfläche mit eingemaltem Schatten zum Rand hin
        const int nx = 24, nz = 17;
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        for (var z = 0; z <= nz; z++)
            for (var x = 0; x <= nx; x++)
            {
                var (fx, fz) = ((float)x / nx, (float)z / nz);
                var kante = Mathf.Min(Mathf.Min(fx, 1 - fx) * b, Mathf.Min(fz, 1 - fz) * t);
                var hell = Mathf.Lerp(0.55f, 1f, Mathf.SmoothStep(0, 0.3f, kante));
                st.SetNormal(Vector3.Up);
                st.SetColor(Ton(hell));
                st.SetUV(new Vector2(fx, fz));
                st.AddVertex(new Vector3((fx - 0.5f) * b, 0, (fz - 0.5f) * t));
            }
        for (var z = 0; z < nz; z++)
            for (var x = 0; x < nx; x++)
            {
                var i = z * (nx + 1) + x;
                foreach (var k in new[] { i, i + 1, i + nx + 1, i + 1, i + nx + 2, i + nx + 1 }) st.AddIndex(k);
            }
        wurzel.AddChild(Teil(st.Commit(), flaeche, Vector3.Zero));
        var lang = Balken(new Vector3(b + 2 * w, r + u, w), 0.035f, 3.6f);
        var kurz = Balken(new Vector3(w, r + u, t + 0.08f), 0.035f, 3.6f, 0.37f);
        var y = (r - u) / 2;
        wurzel.AddChild(Teil(lang, rahmen, new Vector3(0, y, t / 2 + w / 2)));
        wurzel.AddChild(Teil(lang, rahmen, new Vector3(0, y, -t / 2 - w / 2)));
        wurzel.AddChild(Teil(kurz, rahmen, new Vector3(b / 2 + w / 2, y, 0)));
        wurzel.AddChild(Teil(kurz, rahmen, new Vector3(-b / 2 - w / 2, y, 0)));
        // Holznägel an den Ecken
        var nagel = new CylinderMesh { TopRadius = 0.045f, BottomRadius = 0.05f, Height = 0.03f, RadialSegments = 20, Rings = 0 };
        var stoff = new StandardMaterial3D { AlbedoColor = new Color(0.52f, 0.4f, 0.26f), Roughness = 0.8f };
        foreach (var sx in new[] { -1, 1 })
            foreach (var sz in new[] { -1, 1 })
                foreach (var dx in new[] { 0f, 0.16f })
                    wurzel.AddChild(Teil(nagel, stoff, new Vector3(sx * (b / 2 + w / 2 - dx), r + 0.005f, sz * (t / 2 + w / 2))));
        return wurzel;
    }

    private static Node3D BecherAusCode()
    {
        var wurzel = new Node3D();
        const float h = WuerfelModell.BecherHoehe, innenOben = WuerfelModell.BecherInnenOben;
        const int n = 40;
        // Umriss von außen unten über den Wulst nach innen unten: Halbmesser, Höhe, gemalte Helligkeit
        var linie = new (float R, float Y, float Hell)[]
        {
            (0f, 0.0f, 0.4f), (0.3f, 0.0f, 0.45f), (0.335f, 0.02f, 0.6f), (0.345f, 0.06f, 1.1f), (0.335f, 0.1f, 0.6f), (0.325f, 0.13f, 0.85f), (0.33f, 0.3f, 1f),
            (0.345f, 0.5f, 1.05f), (0.362f, 0.7f, 0.95f), (0.368f, 0.74f, 0.55f), (0.392f, 0.765f, 1f), (0.4f, 0.8f, 1.3f), (0.385f, 0.84f, 1.45f), (0.36f, h, 1.35f),
            (innenOben + 0.01f, 0.835f, 1f), (innenOben, 0.78f, 0.62f), (0.31f, 0.55f, 0.42f), (0.29f, 0.3f, 0.28f), (WuerfelModell.BecherInnenUnten, WuerfelModell.BecherBoden + 0.02f, 0.17f), (0.22f, WuerfelModell.BecherBoden, 0.15f), (0f, WuerfelModell.BecherBoden, 0.2f),
        };
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        var weg = 0f;
        for (var i = 0; i < linie.Length; i++)
        {
            if (i > 0) weg += new Vector2(linie[i].R - linie[i - 1].R, linie[i].Y - linie[i - 1].Y).Length();
            for (var k = 0; k <= n; k++)
            {
                var a = Mathf.Tau * k / n;
                // Von Hand gearbeitet: leicht unrund
                var r = linie[i].R * (1 + 0.012f * Mathf.Sin(3 * a + linie[i].Y * 4) + 0.008f * Mathf.Sin(5 * a));
                var hell = linie[i].Hell;
                st.SetColor(Ton(hell));
                st.SetUV(new Vector2((float)k / n * 2, weg * 1.1f));
                st.AddVertex(new Vector3(r * Mathf.Cos(a), linie[i].Y, r * Mathf.Sin(a)));
            }
        }
        for (var i = 0; i + 1 < linie.Length; i++)
            for (var k = 0; k < n; k++)
            {
                var (p, q) = (i * (n + 1) + k, (i + 1) * (n + 1) + k);
                foreach (var v in new[] { p, p + 1, q, p + 1, q + 1, q }) st.AddIndex(v);
            }
        st.GenerateNormals();
        var leder = Stoff(Leder(), 0.62f);
        leder.CullMode = BaseMaterial3D.CullModeEnum.Disabled;
        wurzel.AddChild(Teil(st.Commit(), leder, Vector3.Zero));
        // Naht: aufgelegter Streifen mit Garnstichen
        var garn = new StandardMaterial3D { AlbedoColor = new Color(0.8f, 0.68f, 0.46f), Roughness = 0.9f };
        var stich = new BoxMesh { Size = new Vector3(0.085f, 0.018f, 0.018f) };
        for (var i = 0; i < 9; i++)
        {
            var y = 0.17f + i * 0.062f;
            var t = Teil(stich, garn, new Vector3(0, y, 0.332f + 0.035f * Mathf.Max(0, (y - 0.3f) / 0.4f)));
            t.RotationDegrees = new Vector3(0, 0, i % 2 == 0 ? 28 : -28);
            wurzel.AddChild(t);
        }
        return wurzel;
    }

    /// <summary>Der Knochenwürfel: gerundete Kanten, dunkel ausgeriebene Augen; welche Augen wohin zeigen, steht allein in <see cref="WuerfelModell.Achse"/>.</summary>
    private static Node3D WuerfelAusCode()
    {
        const int n = 8;
        const float h = WuerfelModell.Kante / 2, rund = 0.013f;
        var wurzel = new Node3D();
        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        var augen = new SurfaceTool();
        augen.Begin(Mesh.PrimitiveType.Triangles);
        var basis = 0;
        for (var zahl = 1; zahl <= 6; zahl++)
        {
            var a = WuerfelModell.Achse(zahl);
            var oben = new Vector3(a.X, a.Y, a.Z);
            var u = Mathf.Abs(oben.Y) > 0.5f ? Vector3.Right : Vector3.Up;
            var v = oben.Cross(u);
            for (var y = 0; y <= n; y++)
                for (var x = 0; x <= n; x++)
                {
                    // Netzpunkte an den Rändern dichter, dann auf die gerundete Hülle schieben
                    float Q(int i) => i == 0 ? -h : i == n ? h : Mathf.Lerp(-h + rund, h - rund, (i - 1f) / (n - 2f));
                    var p = oben * h + u * Q(x) + v * Q(y);
                    var kern = p.Clamp(Vector3.One * (rund - h), Vector3.One * (h - rund));
                    var nr = (p - kern).Normalized();
                    st.SetNormal(nr);
                    st.SetColor(Ton(1));
                    st.SetUV(new Vector2((float)x / n, (float)y / n));
                    st.AddVertex(kern + nr * rund);
                }
            for (var y = 0; y < n; y++)
                for (var x = 0; x < n; x++)
                {
                    var i = basis + y * (n + 1) + x;
                    foreach (var k in new[] { i, i + n + 1, i + 1, i + 1, i + n + 1, i + n + 2 }) st.AddIndex(k);
                }
            basis += (n + 1) * (n + 1);
            foreach (var (px, py) in Augenbild(zahl)) Auge(augen, oben, u, v, oben * (h + 0.0006f) + (u * px + v * py) * h * 0.5f, zahl == 1 ? 0.024f : 0.0175f);
        }
        wurzel.AddChild(Teil(st.Commit(), Stoff(Knochen(), 0.45f), Vector3.Zero));
        wurzel.AddChild(Teil(augen.Commit(), new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = 0.85f, MetallicSpecular = 0.2f }, Vector3.Zero));
        return wurzel;
    }

    private static IEnumerable<(float X, float Y)> Augenbild(int zahl)
    {
        if (zahl % 2 == 1) yield return (0, 0);
        if (zahl >= 2) { yield return (-1, -1); yield return (1, 1); }
        if (zahl >= 4) { yield return (-1, 1); yield return (1, -1); }
        if (zahl == 6) { yield return (-1, 0); yield return (1, 0); }
    }

    /// <summary>Ein Auge: flache Scheibe, gemalt wie eine kleine Mulde (dunkle Mitte, weicher Saum).</summary>
    private static void Auge(SurfaceTool st, Vector3 n, Vector3 u, Vector3 v, Vector3 mitte, float r)
    {
        const int ecken = 14;
        Color innen = new(0.07f, 0.045f, 0.03f), aussen = new(0.2f, 0.13f, 0.08f), saum = new(0.55f, 0.43f, 0.28f);
        void Punkt(float radius, int k, Color c)
        {
            var a = Mathf.Tau * k / ecken;
            st.SetNormal(n);
            st.SetColor(c);
            st.AddVertex(mitte + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * radius);
        }
        for (var k = 0; k < ecken; k++)
        {
            Punkt(0, 0, innen); Punkt(r * 0.8f, k + 1, aussen); Punkt(r * 0.8f, k, aussen);
            Punkt(r * 0.8f, k, aussen); Punkt(r * 0.8f, k + 1, aussen); Punkt(r, k, saum);
            Punkt(r * 0.8f, k + 1, aussen); Punkt(r, k + 1, saum); Punkt(r, k, saum);
        }
    }

    /// <summary>Die Tischplatte unter dem Brett: dunkle Eichenbohlen (<c>tools/oberflaeche/wuerfeltisch.py</c>; das Bild zeigt 14 × 7 Einheiten und kachelt), Licht und Dunkel in
    /// <c>wuerfeltisch.gdshader</c>.</summary>
    public static Node3D Tisch(List<ShaderMaterial> stoffe)
    {
        var stoff = ImKerzenlicht("wuerfeltisch", 0, 0.45f, stoffe);
        stoff.SetShaderParameter("farbe", GD.Load<Texture2D>("res://assets/texturen/wuerfel/tisch_farbe.webp"));
        stoff.SetShaderParameter("normale", GD.Load<Texture2D>("res://assets/texturen/wuerfel/tisch_normale.webp"));
        stoff.SetShaderParameter("kachel", new Vector2(WuerfelModell.TischBreite / 14, WuerfelModell.TischLaenge / 7));
        stoff.SetShaderParameter("plan", Planlage.AffineInverse());
        stoff.SetShaderParameter("plan_halb", new Vector2(WuerfelModell.PlanBreite, WuerfelModell.PlanTiefe) / 2);
        LeuchterAngeben(stoff);
        return Teil(new PlaneMesh { Size = new Vector2(WuerfelModell.TischBreite, WuerfelModell.TischLaenge) }, stoff, new Vector3(0, -WuerfelModell.TischTiefe, 0));
    }

    /// <summary>Neben dem Fuß des Leuchters ist es auf Tisch und Plan dunkler (<c>wuerfelraum.gdshaderinc</c>).</summary>
    private static void LeuchterAngeben(ShaderMaterial stoff)
    {
        stoff.SetShaderParameter("leuchter", new Vector2(WuerfelModell.Kerzenplatz.X, WuerfelModell.Kerzenplatz.Z));
        stoff.SetShaderParameter("leuchter_radius", WuerfelModell.KerzeRadius);
    }

    private static Transform3D Planlage => new(new Basis(Vector3.Up, Mathf.DegToRad(WuerfelModell.PlanDrehungGrad)), new Vector3(WuerfelModell.Planmitte.X, WuerfelModell.Planmitte.Y, WuerfelModell.Planmitte.Z));

    /// <summary>
    /// Das Blatt des Stadtplans (<c>wuerfelplan.gdshader</c>): altes Pergament mit unregelmäßig geschnittenem Rand. Unter Brett, Becher und Leuchter liegt es flach, ringsum
    /// wellt es sich ein wenig, die Ecken heben sich. Die Zeichnung setzt die Bühne ein, sobald sie fertig ist (<paramref name="stoff"/>: <c>zeichnung</c>, <c>gezeichnet</c>).
    /// </summary>
    public static Node3D Plan(List<ShaderMaterial> stoffe, out ShaderMaterial stoff)
    {
        stoff = ImKerzenlicht("wuerfelplan", 0, 0.16f, stoffe);
        stoff.SetShaderParameter("pergament", GD.Load<Texture2D>("res://assets/oberflaeche/zunftlade/tisch/pergament_mitte.webp"));
        stoff.SetShaderParameter("falten", new Vector3(Stadtplanzeichnung.FaltenSenkrecht[0], Stadtplanzeichnung.FaltenSenkrecht[1], Stadtplanzeichnung.FaltenSenkrecht[2]));
        stoff.SetShaderParameter("masse", new Vector2(WuerfelModell.PlanBreite, WuerfelModell.PlanTiefe));
        LeuchterAngeben(stoff);
        const int nx = 90, nz = 62;
        var halb = new Vector2(WuerfelModell.PlanBreite, WuerfelModell.PlanTiefe) / 2;
        var lage = Planlage;
        var (becher, kerze) = (new Vector2(WuerfelModell.Becherplatz.X, WuerfelModell.Becherplatz.Z), new Vector2(WuerfelModell.Kerzenplatz.X, WuerfelModell.Kerzenplatz.Z));

        // Der Rand ist von Hand geschnitten: Am Blattrand rücken die Punkte ein wenig herein
        Vector2 Rand(float x, float z)
        {
            float Ein(float bei, float rand, float laengs, int saat) =>
                Mathf.Sign(bei) * Mathf.SmoothStep(rand - 0.14f, rand, Mathf.Abs(bei)) * (0.034f * Planblatt.Rauschen(laengs * 1.7f + 20, 0.5f, saat) + 0.014f * Planblatt.Rauschen(laengs * 9 + 90, 0.5f, saat + 1));
            return new Vector2(x - Ein(x, halb.X, z, x > 0 ? 121 : 123), z - Ein(z, halb.Y, x, z > 0 ? 125 : 127));
        }
        float Hoehe(Vector2 p)
        {
            var o = lage * new Vector3(p.X, 0, p.Y);
            var welt = new Vector2(o.X, o.Z);
            var ab = new Vector2(Mathf.Max(0, Mathf.Abs(welt.X) - WuerfelModell.BrettBreite / 2 - WuerfelModell.RandBreite), Mathf.Max(0, Mathf.Abs(welt.Y) - WuerfelModell.BrettTiefe / 2 - WuerfelModell.RandBreite)).Length();
            var frei = Mathf.SmoothStep(0, 0.45f, ab) * Mathf.SmoothStep(0.42f, 0.8f, welt.DistanceTo(becher)) * Mathf.SmoothStep(0.36f, 0.75f, welt.DistanceTo(kerze));
            var hoch = 0.035f * Planblatt.Rauschen(p.X * 0.9f + 30, p.Y * 1.1f + 30, 131);
            foreach (var (ex, ez, wie) in new[] { (-1, 1, 0.13f), (1, 1, 0.09f), (-1, -1, 0.1f), (1, -1, 0.2f) }) // die Ecken, jede anders
            {
                var nah = 1 - Mathf.SmoothStep(0, 0.95f, p.DistanceTo(new Vector2(ex, ez) * halb));
                hoch += wie * nah * nah;
            }
            return hoch * frei;
        }

        var st = new SurfaceTool();
        st.Begin(Mesh.PrimitiveType.Triangles);
        for (var z = 0; z <= nz; z++)
            for (var x = 0; x <= nx; x++)
            {
                var p = Rand((x / (float)nx * 2 - 1) * halb.X, (z / (float)nz * 2 - 1) * halb.Y);
                const float d = 0.02f;
                st.SetNormal(new Vector3(Hoehe(p - new Vector2(d, 0)) - Hoehe(p + new Vector2(d, 0)), 2 * d, Hoehe(p - new Vector2(0, d)) - Hoehe(p + new Vector2(0, d))).Normalized());
                st.SetUV(p / halb / 2 + Vector2.One / 2);
                st.AddVertex(new Vector3(p.X, Hoehe(p), p.Y));
            }
        for (var z = 0; z < nz; z++)
            for (var x = 0; x < nx; x++)
            {
                var i = z * (nx + 1) + x;
                foreach (var k in new[] { i, i + 1, i + nx + 1, i + 1, i + nx + 2, i + nx + 1 }) st.AddIndex(k);
            }
        var blatt = Teil(st.Commit(), stoff, Vector3.Zero);
        blatt.Transform = lage;
        return blatt;
    }
}
