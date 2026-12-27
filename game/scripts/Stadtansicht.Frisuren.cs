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
        new("mensch_w1", new(0, 1.471f, .022f), 1.10f, new(0, 1.5176f, -.047f), .971f),
        new("ork_m1", new(0, 1.599f, .011f), 1.29f),
        new("oger_m1", new(0, 1.640f, .026f), 1.22f),
        new("zwerg_m1", new(0, 1.433f, .033f), 1.23f, new(-.003f, 1.1693f, .0047f), 1.247f),
        new("zwerg_w1", new(0, 1.350f, .025f), 1.06f, new(-.0027f, 1.1159f, -.0432f), 1.15f),
        new("elb_m1", new(0, 1.671f, .038f), 1.24f, new(-.0012f, 1.822f, -.022f), 1.15f),
        new("elb_w1", new(0, 1.494f, .020f), 1.17f, new(-.003f, 1.7262f, 0), 1.085f),
        new("halbling_m1", new(0, 1.521f, .036f), 1.21f, new(-.0024f, .9674f, -.0018f), .968f),
        new("halbling_w1", new(0, 1.399f, .017f), 1.07f, new(-.0024f, .9012f, -.0193f), .899f),
    };

    // Der gemalte Haaransatz auf dem Stadtkopf, genauer eingepasst als die Haarkarten (HaarAnsatzSitz).
    private static Transform3D[]? _ansatzLagen;
    private static Transform3D AnsatzLage(int art) => (_ansatzLagen ??= Enumerable.Range(0, HaarSitze.Length).Select(AnsatzRechnen).ToArray())[art];

    private static Transform3D AnsatzRechnen(int art)
    {
        if (Koerperarten[art] is not { } k || HaarAnsatzSitz.Fuer(k.Datei) is not { } sitz) return HaarSitze[art].Lage(true);
        var ort = Bild(0, 0, 0);
        return new(new Basis(Bild(1, 0, 0) - ort, Bild(0, 1, 0) - ort, Bild(0, 0, 1) - ort), ort);
        Vector3 Bild(float x, float y, float z)
        {
            var p = sitz.Punkt(new(x, y, z));
            return new(p.X, p.Y, p.Z);
        }
    }

    private readonly Dictionary<string, ArrayMesh> _haarkarten = new();
    private readonly Dictionary<(Color, string, int), ShaderMaterial> _kartenFarben = new();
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

    private const string StadtZusatz = "_Stadt";

    // Pro Karte zwei Randpunkte je Querschnitt, Int16 in 1/32 mm. Keine TFX-Daten im Außenpfad.

    private static string KartenName(string id, HaarRuhe.Schnitt schnitt, HaarRuhe.Stufe stufe) =>
        $"Karten_{id}_{schnitt}_{stufe}";

    // Der Stadtkörper dieser Art braucht andere Karten als das Arbeitsmodell: eigene Kapseln oder ein gekürzter Hals.
    private static bool StadtKarten(int art) => FigurenLod.EigeneHaarkapseln(art) || HalsFuer(art) is not null;

    private static Halskuerzung? HalsFuer(int art) => art >= 0 && Koerperarten[art] is { } k ? Halskuerzung.Fuer(k.Datei) : null;

    // stadtArt: Karten zum Stufe-20-Körper dieser Art, ohne den Zopfabstand zum Arbeitsrock (nah und fern gleich), sonst -1.
    private ArrayMesh Karte(string id, HaarRuhe.Schnitt schnitt, HaarRuhe.Stufe stufe, int stadtArt = -1)
    {
        bool stadt = stadtArt >= 0;
        var hals = HalsFuer(stadtArt);
        var key = KartenName(id, schnitt, stufe) + (stadt ? StadtZusatz : "");
        if (_haarkarten.TryGetValue(key, out var fertig)) return fertig;
        var pfad = $"res://assets/modelle/figuren/frisuren/karten/{id}.karte.gz";
        var roh = HaarAnpassung.Entpacken(Godot.FileAccess.GetFileAsBytes(pfad));
        var punkte = new List<Vector3>();
        var normalen = new List<Vector3>();
        var farben = new List<Color>();
        var uv = new List<Vector2>();
        var index = new List<int>();
        var karten = HaarRuhe.Karten(roh, schnitt, stufe);
        if (!stadt && id == "em08" && schnitt == HaarRuhe.Schnitt.Frei && stufe != HaarRuhe.Stufe.Nah)
        {
            var flechten = karten.ToArray();
            HaarRuhe.Zopfabstand(flechten, KleiderKatalog.Elbenrock);
            karten = flechten;
        }
        foreach (var karte in karten)
        {
            int i = karte.Nummer, n = karte.Punkte.Length / 2, start = punkte.Count;
            bool geschlossen = karte.Deckend;
            foreach (var roherPunkt in karte.Punkte)
            {
                var v = hals?.Anheben(roherPunkt) ?? roherPunkt;
                punkte.Add(new Vector3(v.X, v.Y, v.Z));
            }
            for (int j = 0; j < n; j++)
            {
                int l = start + 2 * j;
                var quer = punkte[l + 1] - punkte[l];
                var weg = punkte[j + 1 < n ? l + 2 : l] - punkte[j > 0 ? l - 2 : l];
                var normal = weg.Cross(quer).Normalized();
                float v = (float)j / (n - 1);
                float ton = (.79f + .16f * ((i * 13) % 17) / 16f) * (.79f + .31f * v);
                if (geschlossen && i < 28) ton *= .85f;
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
        return _haarkarten[key] = mesh;
    }

    private ImageTexture? _straehnen;

    private static ImageTexture Kartenmuster()
    {
        const int n = 256;
        var bild = Image.CreateEmpty(n, n, false, Image.Format.Rgba8);
        for (int x = 0; x < n; x++)
        for (int y = 0; y < n; y++)
        {
            float v = y / 255f;
            float u = x + 3.8f * Mathf.Sin(v * 7 + x * .014f) + 1.7f * Mathf.Cos(v * 12 + .04f * x);
            float gruppe = .5f + .5f * Mathf.Sin(.24f * u + .5f * Mathf.Sin(.07f * u));
            float faser = .5f + .5f * Mathf.Sin(1.7f * u + .64f * Mathf.Sin(3.1f * u));
            float ende = .78f + .15f * gruppe + .07f * faser;
            float ton = .68f + .18f * gruppe + .14f * faser;
            float alpha = Mathf.SmoothStep(0, 33, Mathf.Min(u, 255 - u))
                * Mathf.SmoothStep(0, .13f, ende - v) * (.57f + .43f * faser);
            bild.SetPixel(x, y, new Color(ton, ton, ton, alpha));
        }
        bild.GenerateMipmaps();
        return ImageTexture.CreateFromImage(bild);
    }

    private static string HaarKleid(string id, HaarRuhe.Schnitt schnitt) => schnitt switch
    {
        HaarRuhe.Schnitt.Gugel => "gugel",
        HaarRuhe.Schnitt.Haube => "leinenhaube",
        _ => id[0] == 'f' || id[1] == 'w' ? "arbeitskleid" : "wollkittel"
    };

    // stadtArt: Art eines Stufe-20-Körpers mit eigenen Haarkapseln, sonst -1 (Arbeitsmodell und Menschen).
    private ShaderMaterial Kartenfarbe(Color farbe, string kleid = "", int stadtArt = -1)
    {
        var key = (farbe, kleid, stadtArt);
        if (_kartenFarben.TryGetValue(key, out var mat)) return mat;
        mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/haar_karten.gdshader") };
        mat.SetShaderParameter("haarton", farbe);
        mat.SetShaderParameter("muster", _straehnen ??= Kartenmuster());
        var stoff = KleiderKatalog.Kollision(kleid);
        if (stadtArt >= 0) stoff = StadtKapseln(stoff, kleid, stadtArt);
        var a = new Vector4[3];
        var b = new Vector3[3];
        for (int i = 0; i < stoff.Length; i++)
        {
            var c = stoff[i];
            a[i] = new(c.A.X, c.A.Y, c.A.Z, c.Radius);
            b[i] = new(c.B.X, c.B.Y, c.B.Z);
        }
        mat.SetShaderParameter("zahl", stoff.Length);
        mat.SetShaderParameter("anfang", a);
        mat.SetShaderParameter("ende", b);
        return _kartenFarben[key] = mat;
    }

    // Kragenkapseln vom Menschen gleichen Schnitts auf den Kragen des Zielkörpers übertragen.
    // Die Kapsel unter der Leinenhaube hängt am Kopf und gilt im Kopfraum jedes Körpers.
    private static HaarKapsel[] StadtKapseln(HaarKapsel[] vorbild, string kleid, int art)
    {
        if (kleid is not ("wollkittel" or "arbeitskleid")) return vorbild;
        int mensch = kleid == "arbeitskleid" ? 1 : 0;
        static KleiderHaarkapseln.Kopfsitz Sitz(int a) =>
            new(new System.Numerics.Vector3(HaarSitze[a].Nah.X, HaarSitze[a].Nah.Y, HaarSitze[a].Nah.Z), HaarSitze[a].NahMass);
        return KleiderHaarkapseln.Uebertragen(vorbild, KleidmassFuer(Koerperarten[mensch]!.Datei), Sitz(mensch),
            KleidmassFuer(Koerperarten[art]!.Datei), Sitz(art));
    }

    // Die Arbeitskörper benutzen andere UV als die Porträts. Für den Farbauftrag
    // das vorhandene Skalpnetz mit seinen Original-UV im selben Kopfraum laden.
    private readonly Dictionary<string, ArrayMesh> _skalpnetze = new();
    private readonly Dictionary<(string, Color), ShaderMaterial> _ansaetze = new();

    private (ArrayMesh Netz, ShaderMaterial Stoff) Haaransatz(HaarSitz sitz, string id, Color farbe)
    {
        string ordner = "res://assets/modelle/figuren/frisuren/" + (sitz.Gruppe == "w" ? "f" : sitz.Gruppe) + "/";
        if (!_skalpnetze.TryGetValue(sitz.Kopf, out var netz))
        {
            string datei = $"{sitz.Kopf[0]}_{sitz.Kopf[^2..]}.bin.gz";
            var daten = HaarAnpassung.Entpacken(Godot.FileAccess.GetFileAsBytes(ordner + datei));
            using var r = new BinaryReader(new MemoryStream(daten));
            int n = r.ReadInt32(), m = r.ReadInt32();
            if (n is <= 0 or > 8192 || m is <= 0 or > 32768 || daten.Length != 20 + 20*n + 12*m + 2197*12)
                throw new InvalidDataException(datei);
            r.BaseStream.Position = 20;
            var punkte = new Vector3[n];
            var index = new int[3*m];
            var uv = new Vector2[n];
            for (int j = 0; j < n; j++) punkte[j] = new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
            for (int j = 0; j < index.Length; j++) index[j] = r.ReadInt32();
            for (int j = 0; j < n; j++) uv[j] = new(r.ReadSingle(), r.ReadSingle());
            var a = new Godot.Collections.Array();
            a.Resize((int)Mesh.ArrayType.Max);
            a[(int)Mesh.ArrayType.Vertex] = punkte;
            a[(int)Mesh.ArrayType.TexUV] = uv;
            a[(int)Mesh.ArrayType.Index] = index;
            netz = new ArrayMesh();
            netz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a);
            _skalpnetze.Add(sitz.Kopf, netz);
        }
        if (!_ansaetze.TryGetValue((id, farbe), out var stoff))
        {
            stoff = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/haar_ansatz.gdshader") };
            stoff.SetShaderParameter("ansatz", GD.Load<Texture2D>(ordner + id + ".png"));
            var lin = farbe.SrgbToLinear();
            stoff.SetShaderParameter("haarfarbe", new Vector4(lin.R, lin.G, lin.B, 1));
            stoff.SetShaderParameter("auf_skalp", true);
            _ansaetze.Add((id, farbe), stoff);
        }
        return (netz, stoff);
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

    private void FrisurAnlegen(Figur f, Skeleton3D sk, string id, Color farbe, bool innen, bool nah, HaarRuhe.Schnitt schnitt, Color haut = default)
    {
        if (id.Length == 0) return;
        var knochen = sk.FindBone("Head");
        if (knochen < 0) return;
        var sitz = HaarSitze[f.ProbeArt];
        var halter = new BoneAttachment3D { Name = "Haarhalter", BoneName = "Head" };
        sk.AddChild(halter);
        var lage = sk.GetBoneGlobalRest(knochen).AffineInverse() * sitz.Lage(nah);
        string kleid = HaarKleid(id, schnitt);
        if (!nah && schnitt == HaarRuhe.Schnitt.Frei)
        {
            // Beim Menschenmann ragt die Kugel an Schläfe und Nacken unter dem echten Haar der Räume heraus: dort ist sie Kopfhaut. Bei den anderen
            // verdeckt sie behaarte Kopfhaut und behält die Haarfarbe.
            var grund = new MeshInstance3D
            {
                Mesh = _schaedel, Name = "Hinterkopf",
                Transform = lage * Unterhaar(f.ProbeArt),
                MaterialOverride = new StandardMaterial3D { AlbedoColor = innen && f.ProbeArt == 0 || id is "m08" or "m10" ? haut : farbe, Roughness = .9f, MetallicSpecular = .18f },
            };
            halter.AddChild(grund);
            f.Teile.Add(grund);
        }
        // Bei Kopfbedeckungen bleiben nur die zugeschnittenen Randkarten.
        if (HaarRuhe.MitAnsatz(schnitt))
        {
            var (netz, stoff) = Haaransatz(sitz, id, farbe);
            var ansatz = new MeshInstance3D
            {
                Name = "Haaransatz_" + id, Mesh = netz, MaterialOverride = stoff,
                Transform = nah ? sk.GetBoneGlobalRest(knochen).AffineInverse() * AnsatzLage(f.ProbeArt) : lage,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            halter.AddChild(ansatz);
            f.Teile.Add(ansatz);
        }
        // Gelingt das echte Haar nicht, bleiben die Haarkarten.
        if (innen && schnitt == HaarRuhe.Schnitt.Frei && KopfVorschau.HaarAnlegen(halter, lage, sitz.Kopf, id, null, farbe, kleid, hals: nah ? HalsFuer(f.ProbeArt) : null) is not null) return;
        bool stadt = nah && FigurenLod.EigeneHaarkapseln(f.ProbeArt);
        var haar = new MeshInstance3D
        {
            Name = "Haarkarten_" + id, Mesh = Karte(id, schnitt, HaarRuhe.Stufe.Nah, nah && StadtKarten(f.ProbeArt) ? f.ProbeArt : -1), Transform = lage,
            MaterialOverride = Kartenfarbe(farbe, kleid, stadt ? f.ProbeArt : -1), CastShadow = f.Teile[0].CastShadow,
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
        {
            var (netz, stoff) = Haaransatz(sitz, id, Colors.White);
            Anlegen("Haaransatz_" + id, netz, stoff);
            foreach (var schnitt in new[] { HaarRuhe.Schnitt.Frei, HaarRuhe.Schnitt.Haube })
            foreach (var stufe in new[] { HaarRuhe.Stufe.Mittel, HaarRuhe.Stufe.Fern })
            {
                Anlegen(KartenName(id, schnitt, stufe), Karte(id, schnitt, stufe), Kartenfarbe(Colors.White, HaarKleid(id, schnitt)));
                if (StadtKarten(art))
                    Anlegen(KartenName(id, schnitt, stufe) + StadtZusatz, Karte(id, schnitt, stufe, art),
                        Kartenfarbe(Colors.White, HaarKleid(id, schnitt), FigurenLod.EigeneHaarkapseln(art) ? art : -1));
            }
            if (art != 0 || !FigurenBaukasten.BarettFertig) continue; // das Barett trägt nur der Stadtmann der Menschen
            foreach (var stufe in new[] { HaarRuhe.Stufe.Mittel, HaarRuhe.Stufe.Fern })
                Anlegen(KartenName(id, HaarRuhe.Schnitt.Barett, stufe), Karte(id, HaarRuhe.Schnitt.Barett, stufe),
                    Kartenfarbe(Colors.White, HaarKleid(id, HaarRuhe.Schnitt.Barett)));
        }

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
        if (tracht.Schnitt == HaarRuhe.Schnitt.Frei) Eintragen("Hinterkopf", lage * pose * Unterhaar(tracht.Art), grund.R, grund.G, grund.B, 1);
        HaarMitAnsatzEintragen(tracht, lage * pose, lage * pose, farbe);
    }

    // Arbeitsmodell und Stadtgewand verwenden unterschiedliche Kopfposen.
    // Ansatz und Karten müssen in beiden Fällen dieselbe Pose und Farbe bekommen.
    private void HaarMitAnsatzEintragen(ProbeTracht tracht, Transform3D kopf, Transform3D ansatz, Color farbe, bool stadt = false, bool barett = false)
    {
        var schnitt = barett ? HaarRuhe.Schnitt.Barett : tracht.Schnitt;
        var stufe = _probeFern ? HaarRuhe.Stufe.Fern : HaarRuhe.Stufe.Mittel;
        if (HaarRuhe.MitAnsatz(schnitt))
            Eintragen("Haaransatz_" + tracht.Frisur, ansatz, farbe.R, farbe.G, farbe.B, 1);
        Eintragen(KartenName(tracht.Frisur, schnitt, stufe) + (stadt ? StadtZusatz : ""), kopf, farbe.R, farbe.G, farbe.B, 1);
    }
}
