using Godot;
using Reichsgilde.Core;
using Reichsgilde.Core.Dynastie;

namespace Reichsgilde;

public partial class Stadtansicht
{
    // Reihenfolge der ProbeArten. Koordinaten im Ruheraum des jeweiligen Netzes.
    // Stufe 20 aus den gemeinsamen Haut-UV der Köpfe und Körper, Arbeit aus dem Schädelumfang.
    private sealed record HaarSitz(string Kopf, Vector3 Arbeit, float Mass, Vector3 Nah = default, float NahMass = 1)
    {
        public string Gruppe => Kopf.StartsWith("mensch_") ? Kopf[^2].ToString() : Kopf[..^1];
        public Transform3D Lage(bool nah) => new(Basis.FromScale(Vector3.One * (nah ? NahMass : Mass)), nah ? Nah : Arbeit);
    }

    private static readonly HaarSitz[] HaarSitze =
    {
        new("mensch_m1", new(0, 1.606f, .036f), 1.19f, new(.001f, 1.664f, -.007f), 1.05f),
        new("mensch_w1", new(0, 1.471f, .022f), 1.10f, new(0, 1.534f, -.047f), .971f),
        new("ork_m1", new(0, 1.599f, .011f), 1.29f),
        new("oger_m1", new(0, 1.640f, .026f), 1.22f),
        new("zwerg_m1", new(0, 1.433f, .033f), 1.23f, new(-.003f, 1.1693f, .0047f), 1.247f),
        new("zwerg_w1", new(0, 1.350f, .025f), 1.06f, new(-.0027f, 1.1344f, -.0432f), 1.15f),
        new("elb_m1", new(0, 1.671f, .038f), 1.24f, new(-.0012f, 1.822f, -.022f), 1.15f),
        new("elb_w1", new(0, 1.494f, .020f), 1.17f, new(-.003f, 1.738f, 0), 1.085f),
        new("halbling_m1", new(0, 1.521f, .036f), 1.21f, new(-.0024f, .9674f, -.0018f), .968f),
        new("halbling_w1", new(0, 1.399f, .017f), 1.07f, new(-.0024f, .9268f, -.0193f), .899f),
    };

    private readonly Dictionary<string, ArrayMesh> _haarkarten = new();
    private readonly Dictionary<Color, StandardMaterial3D> _kartenFarben = new();
    private readonly Dictionary<int, Transform3D[]> _haarPosen = new();
    private readonly Dictionary<ArrayMesh, ArrayMesh> _ohneHaube = new();

    // Die alten Varianten tragen das Haar und bei Frauen die Haube im selben Netz wie die Tracht.
    // Nur an unbedeckten Köpfen die entsprechenden Dreiecke auslassen. Das Original bleibt gemeinsam nutzbar.
    private ArrayMesh FreierKopf(ArrayMesh netz)
    {
        if (_ohneHaube.TryGetValue(netz, out var fertig)) return fertig;
        var a = netz.SurfaceGetArrays(0);
        var uv = a[(int)Mesh.ArrayType.TexUV].AsVector2Array();
        var index = a[(int)Mesh.ArrayType.Index].AsInt32Array();
        var farben = a[(int)Mesh.ArrayType.Color].AsColorArray();
        var behalten = new List<int>(index.Length);
        for (int i = 0; i < index.Length; i += 3)
        {
            int zone = Mathf.RoundToInt(uv[index[i]].X);
            // Der Leinenrand der Haube ist eine feste Farbe (Zone 0) in allen vier Frauenmodellen.
            var f = farben[index[i]];
            if (zone is 4 or 5 || zone == 0 && Mathf.Abs(f.R - .863f) < .006f &&
                Mathf.Abs(f.G - .831f) < .006f && Mathf.Abs(f.B - .753f) < .006f) continue;
            behalten.Add(index[i]);
            behalten.Add(index[i+1]);
            behalten.Add(index[i+2]);
        }
        a[(int)Mesh.ArrayType.Index] = behalten.ToArray();
        var neu = new ArrayMesh { BlendShapeMode = netz.BlendShapeMode };
        for (int i = 0; i < netz.GetBlendShapeCount(); i++) neu.AddBlendShape(netz.GetBlendShapeName(i));
        neu.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a, netz.SurfaceGetBlendShapeArrays(0));
        neu.CustomAabb = netz.CustomAabb;
        return _ohneHaube[netz] = neu;
    }

    // Pro Karte zwei Randpunkte je Querschnitt, Int16 in 1/32 mm. Keine TFX-Daten im Außenpfad.
    private ArrayMesh Karte(string id)
    {
        if (_haarkarten.TryGetValue(id, out var fertig)) return fertig;
        var pfad = $"res://assets/modelle/figuren/frisuren/karten/{id}.karte.gz";
        using var r = new BinaryReader(new MemoryStream(HaarAnpassung.Entpacken(Godot.FileAccess.GetFileAsBytes(pfad))));
        var anzahl = r.ReadInt32();
        var punkte = new List<Vector3>();
        var normalen = new List<Vector3>();
        var farben = new List<Color>();
        var uv = new List<Vector2>();
        var index = new List<int>();
        for (int i = 0; i < anzahl; i++)
        {
            // Bit 7 kennzeichnet geschlossene Karten an Kappe, Knoten und Flechten.
            int kennung = r.ReadByte(), n = kennung & 127, start = punkte.Count;
            bool geschlossen = (kennung & 128) != 0;
            for (int j = 0; j < n * 2; j++)
                punkte.Add(new Vector3(r.ReadInt16(), r.ReadInt16(), r.ReadInt16()) / 32000f);
            for (int j = 0; j < n; j++)
            {
                int l = start + 2 * j;
                var quer = punkte[l + 1] - punkte[l];
                var weg = punkte[j + 1 < n ? l + 2 : l] - punkte[j > 0 ? l - 2 : l];
                var normal = weg.Cross(quer).Normalized();
                float v = (float)j / (n - 1);
                float ton = .92f + .07f * ((i * 13) % 17) / 16f;
                for (int seite = 0; seite < 2; seite++)
                {
                    var p = punkte[l + seite];
                    // Die ersten beiden Kränze folgen der Kopfrundung, auch an den Kartenstößen.
                    normalen.Add(i < 56 ? (p - new Vector3(0, .036f, .01f)).Normalized() : normal);
                    farben.Add(new Color(ton, ton, ton));
                    uv.Add(geschlossen ? new Vector2(.24f + .52f * seite, v * .61f) : new Vector2(seite, v));
                }
                // Der Kranz der Halbglatze endet an den Schläfen. Seine vorderen
                // Verbindungsstücke würden quer über Augen und Nasenrücken laufen.
                if (id == "m10" && i < 56 && (punkte[l].Z + punkte[l+1].Z) * .5f > .065f) continue;
                if (j > 0) index.AddRange(new[] { l-2, l-1, l, l, l-1, l+1 });
            }
        }
        // Gemeinsame Ränder der gerundeten Zöpfe und Knoten erhalten dieselbe Normale.
        var summe = new Dictionary<Vector3, Vector3>();
        for (int i = 0; i < punkte.Count; i++)
            summe[punkte[i]] = summe.GetValueOrDefault(punkte[i]) + normalen[i];
        for (int i = 0; i < punkte.Count; i++)
            normalen[i] = summe[punkte[i]].Normalized();
        var a = new Godot.Collections.Array();
        a.Resize((int)Mesh.ArrayType.Max);
        a[(int)Mesh.ArrayType.Vertex] = punkte.ToArray();
        a[(int)Mesh.ArrayType.Normal] = normalen.ToArray();
        a[(int)Mesh.ArrayType.Color] = farben.ToArray();
        a[(int)Mesh.ArrayType.TexUV] = uv.ToArray();
        a[(int)Mesh.ArrayType.Index] = index.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a);
        return _haarkarten[id] = mesh;
    }

    private ImageTexture? _straehnen;

    private static ImageTexture Kartenmuster()
    {
        var bild = Image.CreateEmpty(64, 64, false, Image.Format.Rgba8);
        for (int x = 0; x < 64; x++)
        {
            float spitze = .85f + .15f * ((x * 19) % 31) / 30;
            for (int y = 0; y < 64; y++)
            {
                float u = x + 1.4f * Mathf.Sin(y * .14f + x * .03f);
                float ton = .94f + .04f * Mathf.Sin(2.4f * u) + .02f * Mathf.Sin(.63f * u);
                var rand = Mathf.SmoothStep(0, 12, Mathf.Min(u, 63 - u));
                var ende = Mathf.SmoothStep(0, .15f, spitze - y / 64f);
                bild.SetPixel(x, y, new Color(ton, ton, ton, rand * ende));
            }
        }
        bild.GenerateMipmaps();
        return ImageTexture.CreateFromImage(bild);
    }

    private StandardMaterial3D Kartenfarbe(Color farbe)
    {
        var key = farbe;
        if (_kartenFarben.TryGetValue(key, out var mat)) return mat;
        return _kartenFarben[key] = new StandardMaterial3D
        {
            VertexColorUseAsAlbedo = true, AlbedoColor = farbe,
            AlbedoTexture = _straehnen ??= Kartenmuster(), Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor,
            AlphaScissorThreshold = .29f, AlphaAntialiasingEdge = .21f,
            AlphaAntialiasingMode = BaseMaterial3D.AlphaAntiAliasing.AlphaToCoverage,
            TextureRepeat = false, CullMode = BaseMaterial3D.CullModeEnum.Disabled,
            Roughness = .86f, MetallicSpecular = .18f,
        };
    }

    // Beim alten Arbeitsmodell ersetzt die Haube einen Teil des Schädels.
    // Den fehlenden Bereich unter dem Scheitel im selben Kopfraum schließen.
    private readonly SphereMesh _schaedel = new() { Radius = 1, Height = 2, Rings = 10, RadialSegments = 24 };

    private static Transform3D Unterhaar(int art) => art switch
    {
        2 => new(Basis.FromScale(new Vector3(.065f, .074f, .064f)), new Vector3(0, .036f, .005f)),
        3 => new(Basis.FromScale(new Vector3(.069f, .076f, .067f)), new Vector3(0, .036f, .001f)),
        6 or 7 => new(Basis.FromScale(new Vector3(.062f, .083f, .076f)), new Vector3(0, .039f, .002f)),
        _ => new(Basis.FromScale(new Vector3(.076f, .092f, .086f)), new Vector3(0, .033f, .004f)),
    };

    private void FrisurAnlegen(Figur f, Skeleton3D sk, string id, Color farbe, bool innen, bool nah, Color haut = default)
    {
        if (id.Length == 0) return;
        var knochen = sk.FindBone("Head");
        if (knochen < 0) return;
        var sitz = HaarSitze[f.ProbeArt];
        var halter = new BoneAttachment3D { Name = "Haarhalter", BoneName = "Head" };
        sk.AddChild(halter);
        var lage = sk.GetBoneGlobalRest(knochen).AffineInverse() * sitz.Lage(nah);
        if (!nah)
        {
            var grund = new MeshInstance3D
            {
                Mesh = _schaedel, Name = "Hinterkopf",
                Transform = lage * Unterhaar(f.ProbeArt),
                MaterialOverride = new StandardMaterial3D { AlbedoColor = id is "m08" or "m10" ? haut : farbe, Roughness = .9f, MetallicSpecular = .18f },
            };
            halter.AddChild(grund);
            f.Teile.Add(grund);
        }
        if (innen)
        {
            KopfVorschau.HaarAnlegen(halter, lage, sitz.Kopf, id, null, farbe);
            return;
        }
        var haar = new MeshInstance3D
        {
            Name = "Haarkarten_" + id, Mesh = Karte(id), Transform = lage,
            MaterialOverride = Kartenfarbe(farbe), CastShadow = f.Teile[0].CastShadow,
            MaterialOverlay = f.Teile[0].MaterialOverlay,
        };
        halter.AddChild(haar);
        f.Teile.Add(haar);
    }

    // Die gebackene Stufe braucht nur eine Kopfpose je Bild und Art, keine zweite Animation je Frisur.
    private void KartenVorbereiten(int art, Skeleton3D sk, Transform3D wurzel, List<Transform3D[]> posen)
    {
        var sitz = HaarSitze[art];
        int kopf = sk.FindBone("Head");
        if (kopf < 0) return;
        var ruhe = (wurzel * sk.GetBoneGlobalRest(kopf)).AffineInverse() * sitz.Lage(false);
        _haarPosen[art] = posen.Select(p => p[kopf] * ruhe).ToArray();
        // Eine gemeinsame Unterlage für alle Arbeitsmodelle, auch bei der gebackenen Animation.
        if (!_probeVatNetze!.ContainsKey("Hinterkopf"))
            Anlegen("Hinterkopf", _schaedel, new StandardMaterial3D { VertexColorUseAsAlbedo = true, Roughness = .9f, MetallicSpecular = .18f });
        foreach (var (id, _) in KopfVorschau.FrisurenFuer(sitz.Gruppe))
            Anlegen("Karten_" + id, Karte(id), Kartenfarbe(Colors.White));

        void Anlegen(string name, Mesh netz, Material stoff)
        {
            var mm = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, Mesh = netz,
                CustomAabb = new Aabb(new Vector3(-5000, -500, -5000), new Vector3(10000, 1000, 10000)),
            };
            var knoten = new MultiMeshInstance3D
            {
                Name = name, Multimesh = mm, MaterialOverride = stoff, TopLevel = true,
            };
            AddChild(knoten);
            knoten.GlobalTransform = Transform3D.Identity;
            _probeVatNetze![name] = new ProbeVatNetz { Name = name, Knoten = knoten, Stoff = null };
        }
    }

    private void KartenEintragen(ProbeTracht tracht, Transform3D lage, int klip, float bild)
    {
        if (tracht.Frisur.Length == 0 || !_haarPosen.TryGetValue(tracht.Art, out var posen)) return;
        var (start, n) = _probeKlipZeilen[tracht.Art][klip];
        if (n <= 0) return;
        int i = (int)bild % n;
        var pose = posen[start+i].InterpolateWith(posen[start+(i+1)%n], bild % 1);
        // Wie beim Skelett direkt aus dem Aussehen, auch wenn die begrenzte Trachtpalette voll ist.
        var farbe = tracht.HaarTon.SrgbToLinear();
        var grund = tracht.Frisur is "m08" or "m10" ? _probePalette[tracht.Haut].SrgbToLinear() : farbe;
        Eintragen("Hinterkopf", lage * pose * Unterhaar(tracht.Art), grund.R, grund.G, grund.B, 1);
        Eintragen("Karten_" + tracht.Frisur, lage * pose, farbe.R, farbe.G, farbe.B, 1);
    }
}
