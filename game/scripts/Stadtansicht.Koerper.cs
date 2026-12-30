using Godot;

namespace Reichsgilde;

public partial class Stadtansicht
{
    // Reihenfolge wie ProbeArten. Ork, Oger und Zugtiere behalten ihre eigenen Modelle.
    // Gangmaße in PassantenGang, Körperhöhen aus N-7 R5.
    private sealed record Koerperdaten(string Datei, string Gang, float Hoehe);
    private static readonly Koerperdaten?[] Koerperarten =
    {
        new("m_m1", "Walk_M", 1.804f), new("m_w1", "Walk_W", 1.663f),
        null, null,
        new("z_m1", "Walk_M", 1.325f), new("z_w1", "Walk_W", 1.283f),
        new("e_m1", "Walk_M", 1.980f), new("e_w1", "Walk_W", 1.881f),
        new("h_m1", "Walk_M", 1.100f), new("h_w1", "Walk_W", 1.046f),
    };

    // Erst für tatsächlich sichtbare Skelette anlegen. Die VAT braucht weder das Netz noch die Achselsteuerung.
    private sealed class Nahkoerper
    {
        public required Node3D Modell { get; init; }
        public required Skeleton3D Skelett { get; init; }
        public required Skeleton3D Arbeit { get; init; }
        public required AnimationPlayer Spieler { get; init; }
        public required double Dauer { get; init; }
        public required Transform3D[] Stand { get; init; }
        public required int Brust { get; init; }
        /// <summary>Uhr und Ganganteil liegen beim Fernkörper, damit der Wechsel nah ↔ fern keinen Schritt überspringt.</summary>
        public Fernkoerper? Leib { get; init; }
        private double _phase;
        private float _ganganteil = -1;
        public double Phase { get => Leib?.Phase ?? _phase; set { if (Leib != null) Leib.Phase = value; else _phase = value; } }
        public float Ganganteil { get => Leib?.Ganganteil ?? _ganganteil; set { if (Leib != null) Leib.Ganganteil = value; else _ganganteil = value; } }
        public bool Steht { get; set; }
        public KleiderTraeger? Kleid { get; init; }
        public Handansatz? Hand { get; init; }
        public Fackelarm? Fackelarm { get; init; }
    }

    /// <summary>
    /// Was eine ferne Figur braucht: eine Instanz der gebackenen Fassung und ihre Uhr. Kein Skelett, keine eigenen Kleider. Der
    /// <see cref="Nahkoerper"/> entsteht erst, wenn die Kamera nah genug ist (Stadtansicht.Einkleiden.cs).
    /// </summary>
    private sealed class Fernkoerper
    {
        public required Kleidersatz Satz { get; init; }
        public KleiderVat Vat => Satz.Vat;
        public required MeshInstance3D Fern { get; init; }
        /// <summary>Skelett des Arbeitsmodells, verborgen, solange die gebackene Fassung zu sehen ist.</summary>
        public required Skeleton3D Arbeit { get; init; }
        public required double Dauer { get; init; }
        /// <summary>Bart in der Kopfpose der gebackenen Fassung, hängt an <see cref="Fern"/> und wird mit ihr gezeigt.</summary>
        public Node3D? Bart { get; init; }
        public double Phase { get; set; }
        public float Ganganteil { get; set; } = -1;
        /// <summary>Stand des Fackelarms (Figur.Fackelarm), den die Instanz gerade zeigt.</summary>
        public float Fackelarm { get; set; }
    }

    private readonly Dictionary<string, Transform3D[]> _standposen = new();
    private readonly PassantenGangBau _gangbau = new();

    // Stadtspiel und Messfiguren nutzen denselben Schnitt und dieselben Farbplätze.
    private static bool Stadtgewand(Figur f) => f.KoerperBauen != null && f.Finger?.AnKette != true
        && FigurenLod.Stadtgewand(f.ProbeArt, f.ProbeInnen, f.ProbeRuecklast, f.KiKlip);

    private static Kleidmass KleidmassFuer(string koerper) =>
        Kleidmass.Fuer(koerper, d => Godot.FileAccess.GetFileAsString("res://daten/" + d));

    private static float Koerperfaktor(int art) =>
        Koerperarten[art] is { } k && ProbeArten[art].Hoehe > 0 ? ProbeArten[art].Hoehe / k.Hoehe : 1f;

    /// <summary>Größe der Hand dieser Art gegenüber hand.glb (haende.json).</summary>
    private static float Handmass(int art) => Koerperarten[art] is { } k ? Handansatz.Massstab(k.Datei) : 1f;

    /// <summary>
    /// Sind das Modell des Stadtkörpers und seine Hand da? Sonst bleibt die Figur auf dem alten Weg (kein Stadtkörper, kein gebackener Fernkörper), statt das Laden
    /// abzubrechen. <see cref="Modell"/> nennt die fehlende Datei einmal im Protokoll.
    /// </summary>
    private bool KoerperDa(Koerperdaten art) => Handansatz.Da && Modell($"figuren/koerper/{art.Datei}") is not null;

    /// <summary>
    /// Lädt Körper und Arbeitsmodell aller Völker hinter dem Ladebild, ein Volk und Geschlecht je Schritt; der Wert ist der Fortschritt 0–1. Ein Körper trägt gut
    /// ein Dutzend Bilder und braucht einige Zehntelsekunden: Sonst stockte das Spiel, sobald die erste Figur eines Volks auftritt.
    /// </summary>
    private IEnumerable<float> KoerperLaden()
    {
        for (var art = 0; ProbeAktiv && art < Koerperarten.Length; art++)
        {
            if (Koerperarten[art] is not { } koerper) continue;
            yield return (float)art / Koerperarten.Length;
            KoerperDa(koerper);
            Modell(ProbeArten[art].Datei);
        }
    }

    private static float GangMass(Figur f) => f.Modell.Scale.Y * Koerperfaktor(f.ProbeArt);

    private static bool Gesichtsdetail(MeshInstance3D teil)
    {
        var name = teil.Name.ToString();
        return name.Contains("_Zaehne_") || name.EndsWith("_Zunge") || name.EndsWith("_Wimpern") || name.EndsWith("_Lidschatten") || name.EndsWith("_Traenenrand");
    }

    /// <summary>Körperdatei mit Skelett, von Hand gestelltem Spieler und Achselsteuerung, gemeinsam für Straße und Räume. Noch ohne Elternknoten.</summary>
    private (Node3D Modell, Skeleton3D Skelett, AnimationPlayer Spieler, MeshInstance3D[] Teile, MeshInstance3D Rumpf, Handansatz? Hand) KoerperLaden(string datei)
    {
        var modell = Modell($"figuren/koerper/{datei}")!.Instantiate<Node3D>();
        var skelett = modell.FindChildren("*", nameof(Skeleton3D), true, false).OfType<Skeleton3D>().Single();
        var spieler = modell.FindChildren("*", nameof(AnimationPlayer), true, false).OfType<AnimationPlayer>().Single();
        var teile = modell.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>().ToArray();
        var rumpf = teile.Single(t => t.FindBlendShapeByName("Achsel_l") >= 0);
        spieler.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
        modell.AddChild(new Achselsteuerung { Skelett = skelett, Koerper = rumpf });
        var hand = Handansatz.Setzen(skelett, datei, rumpf);
        return (modell, skelett, spieler, [.. teile, .. hand?.Teile ?? []], rumpf, hand);
    }

    private Nahkoerper KoerperAnlegen(Figur f, Koerperdaten art, string frisur, Color haar, string? bartnetz, Color bartton, HaarRuhe.Schnitt schnitt)
    {
        var arbeit = f.Modell.FindChildren("*", nameof(Skeleton3D), true, false).OfType<Skeleton3D>().Single();
        var (modell, skelett, spieler, teile, rumpf, hand) = KoerperLaden(art.Datei);
        // Der Elternknoten skaliert bereits das Arbeitsmodell auf die Größe dieses Einwohners.
        var faktor = Koerperfaktor(f.ProbeArt);
        modell.Scale = Vector3.One * faktor;
        f.Modell.AddChild(modell);
        if (frisur.Length == 0 && f.ProbeArt is 6 or 7 && f.Teile.FirstOrDefault(t => t.Name == "Zub_langhaar") is { } bahnen) // mit Frisur (FR-5) trägt die Frisur das Haar
        {
            var kopf = f.Teile.First(t => t.Name.ToString().StartsWith("Nah_", StringComparison.Ordinal));
            var bahnHaar = PassantenGangHaar.Anlegen(skelett, kopf, bahnen, f.ProbeArt == 7);
            bahnHaar.CastShadow = bahnen.CastShadow;
            bahnHaar.MaterialOverlay = bahnen.MaterialOverlay;
            f.Teile.Add(bahnHaar);
        }
        foreach (var teil in teile)
        {
            // Details im Mund und am Lid sind erst in der Ego-Ansicht erkennbar.
            // Die orthogonale Stadtkamera steht 150 m vom Blickpunkt entfernt.
            if (Gesichtsdetail(teil)) teil.VisibilityRangeEnd = ProbeEgoNahRadius;
            teil.CastShadow = f.Teile[0].CastShadow;
            teil.MaterialOverlay = f.Teile[0].MaterialOverlay;
            f.Teile.Add(teil);
        }
        FrisurAnlegen(f, skelett, frisur, haar, innen: false, nah: true, schnitt);
        if (FigurenBaukasten.Nahbart(f.ProbeArt, bartnetz) is { } bart)
            NahbartAnlegen(f, skelett, bart, bartton);
        var (dauer, stand) = GangEinrichten(skelett, spieler, art, f.ProbeArt, f.Gang, f.Hinkt);
        KleiderTraeger? kleid = null;
        var leib = Stadtgewand(f) ? f.Fernleib ??= f.FernBauen!(false) : null;
        if (leib != null)
        {
            bool barett = _probeTrachten.TryGetValue(f, out var tracht) && tracht.Stadtbarett;
            kleid = new KleiderTraeger(modell, skelett, rumpf, spieler, dauer, stand,
                FigurenLod.Gewand(f.ProbeArt)!, KleidungPruefen(leib.Vat) ? null : leib.Vat, KleidmassFuer(art.Datei), KleiderKatalog.Wahl(f.Nummer,Streuung), barett);
            KleidungVergleichen(leib.Vat, kleid.Vat, $"{art.Datei} Gang {f.Gang} {f.Hinkt}");
            var kopfFrei = KopfFrei(frisur, schnitt);
            foreach (var teil in kleid.Teile)
            {
                if (kopfFrei && teil.Name == KleiderKatalog.Name(FigurenLod.Gewand(f.ProbeArt)!, 4))
                    teil.Visible = false;
                teil.CastShadow = f.Teile[0].CastShadow;
                teil.MaterialOverlay = f.Teile[0].MaterialOverlay;
                f.Teile.Add(teil);
            }
            if (f.Stoff == null)
            {
                f.Stoff = new StoffFederung { Skelett = skelett, NurKleid = true };
                _stoffFiguren.Add(f);
            }
        }
        VersehrungAnSkelett(f, skelett, rumpf);
        return new Nahkoerper
        {
            Kleid = kleid, Leib = leib, Hand = hand, Fackelarm = hand is null ? null : Fackelarm.Fuer(skelett),
            Modell = modell, Arbeit = arbeit, Skelett = skelett, Spieler = spieler, Dauer = dauer,
            Phase = leib?.Phase ?? f.Phase / f.Dauer * dauer,
            Stand = stand, Brust = skelett.FindBone("spine_03"),
        };
    }

    // In der Arbeitsdatei folgen die einzelnen Zopfglieder teils der Brust.
    // Am neuen Kopf die losen Teile einmal je Form entlang der Schwerkraft
    // überlappend setzen. Die Arbeitsnetze und die VAT bleiben unangetastet.
    private readonly Dictionary<Mesh, ArrayMesh> _nahbaerte = new();

    private ArrayMesh NahbartNetz(Mesh quelle, string bart)
    {
        if (_nahbaerte.TryGetValue(quelle, out var netz)) return netz;
        return _nahbaerte[quelle] = BartRuheNetz(quelle, bart);
    }

    internal static ArrayMesh BartRuheNetz(Mesh quelle, string bart)
    {
        using var a = quelle.SurfaceGetArrays(0);
        var p = a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        if (bart != "bart")
        {
            // Über gemeinsame Eckorte zusammenfassen, auch an geteilten Normalen.
            var index = a[(int)Mesh.ArrayType.Index].AsInt32Array();
            var gruppe = p.Distinct().ToDictionary(v => v, v => v);
            Vector3 Wurzel(Vector3 v)
            {
                while (gruppe[v] != v) v = gruppe[v];
                return v;
            }
            for (int i = 0; i < index.Length; i += 3)
            {
                var v = Wurzel(p[index[i]]);
                gruppe[Wurzel(p[index[i+1]])] = v;
                gruppe[Wurzel(p[index[i+2]])] = v;
            }
            var teile = Enumerable.Range(0, p.Length).GroupBy(i => Wurzel(p[i]));
            foreach (var teil in teile)
            {
                var grenzen = new Aabb(teil.Key, Vector3.Zero);
                foreach (int i in teil) grenzen = grenzen.Expand(p[i]);
                if (grenzen.Size.Y > .04f) continue; // zusammenhängender Kinnbart
                var mitte = grenzen.GetCenter();
                float achse = bart == "bartgabel" ? Math.Sign(mitte.X) * .017f : 0;
                float seitlich = bart == "bartgabel" ? Math.Sign(mitte.X) * .022f : 0;
                float oben = bart == "bartgabel" ? 1.323f : 1.298f;
                float tiefe = oben - mitte.Y;
                var ziel = new Vector3(achse + (mitte.X - seitlich) * .55f,
                    oben - tiefe * .76f, .177f + .022f * Mathf.SmoothStep(0, .14f, tiefe));
                foreach (int i in teil) p[i] += ziel - mitte;
            }
        }
        // Unter der Unterlippe wölbt sich das Kinn weiter vor als am Arbeitskopf.
        for (int i = 0; i < p.Length; i++)
            p[i].Z += .009f * Mathf.SmoothStep(1.35f, 1.40f, p[i].Y)
                * (1 - Mathf.SmoothStep(.018f, .05f, Mathf.Abs(p[i].X)));
        a[(int)Mesh.ArrayType.Vertex] = p;
        a[(int)Mesh.ArrayType.Bones] = default;
        a[(int)Mesh.ArrayType.Weights] = default;
        var netz = new ArrayMesh();
        netz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a);
        return netz;
    }

    // Nur an der Nahfigur. Der deckende Kern bleibt unter zwei gestaffelten
    // Strähnenlagen. Die Streifen folgen den Querschnitten des jeweiligen Bartes.
    private readonly Dictionary<Mesh, ArrayMesh> _bartStraehnen = new();

    private ArrayMesh BartStraehnen(Mesh kern)
    {
        if (_bartStraehnen.TryGetValue(kern, out var fertig)) return fertig;
        using var a = kern.SurfaceGetArrays(0);
        var v = a[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        var index = a[(int)Mesh.ArrayType.Index].AsInt32Array();
        float oben = v.Max(p => p.Y);
        var punkte = new List<Vector3>();
        var normalen = new List<Vector3>();
        var farben = new List<Color>();
        var uv = new List<Vector2>();
        var ind = new List<int>();

        // Schnitt des horizontalen Strahls mit der vordersten Lage. Der längere
        // Vollbart reicht tiefer als der Kern über den geflochtenen Zöpfen.
        Vector3? Schnitt(float y, float anteil)
        {
            var rand = new List<Vector3>();
            for (int i = 0; i < index.Length; i += 3)
            for (int j = 0; j < 3; j++)
            {
                var l = v[index[i + j]];
                var r = v[index[i + (j + 1) % 3]];
                if ((l.Y >= y) == (r.Y >= y)) continue;
                rand.Add(l.Lerp(r, (y - l.Y) / (r.Y - l.Y)));
            }
            if (rand.Count == 0) return null;
            float x = Mathf.Lerp(rand.Min(p => p.X), rand.Max(p => p.X), anteil);
            float z = float.NegativeInfinity;
            for (int i = 0; i + 1 < rand.Count; i += 2)
            {
                var l = rand[i];
                var r = rand[i + 1];
                if ((l.X - x) * (r.X - x) > 0 || Mathf.Abs(r.X - l.X) < 1e-7f) continue;
                z = Mathf.Max(z, Mathf.Lerp(l.Z, r.Z, (x - l.X) / (r.X - l.X)));
            }
            return float.IsFinite(z) ? new Vector3(x,y,z) : null;
        }

        for (int lage = 0; lage < 2; lage++)
        for (int nr = 0; nr < 24; nr++)
        {
            float u = (nr + .32f + .36f * lage) / 24;
            float seite = u * 2 - 1;
            float wurzel = oben - (.052f - .029f * Mathf.SmoothStep(.36f,.81f,Math.Abs(seite)));
            float fall = Mathf.Min(wurzel - v.Min(p => p.Y), .24f);
            fall *= .84f + .11f * Mathf.Sin(nr * 2.4f + lage) - .08f * lage;
            var normal = new Vector3(seite * .88f, .05f, 1).Normalized();
            var quer = new Vector3(normal.Z, 0, -normal.X);
            int start = punkte.Count;
            for (int j = 0; j <= 8; j++)
            {
                float t = j / 8f;
                var mitte = Schnitt(wurzel - fall * t, u + .007f * Mathf.Sin(nr + 6 * t));
                if (mitte is not { } m || j > 0 && Mathf.Abs(m.Z - punkte[^1].Z) > .04f) break;
                m += normal * (.0013f + .0017f * lage + .001f * Mathf.Sin(Mathf.Pi * t));
                var breite = quer * ((.0058f - .0013f * lage) * (1 - .86f * t * t * t));
                float ton = (.68f + .32f * t) * (lage == 0 ? .86f : 1);
                int l = punkte.Count;
                punkte.Add(m - breite); punkte.Add(m + breite);
                normalen.Add(normal); normalen.Add(normal);
                farben.Add(new Color(ton,ton,ton)); farben.Add(new Color(ton,ton,ton));
                uv.Add(new Vector2(0,t)); uv.Add(new Vector2(1,t));
                if (l > start) ind.AddRange([l-2,l-1,l,l,l-1,l+1]);
            }
        }
        using var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = punkte.ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = normalen.ToArray();
        arrays[(int)Mesh.ArrayType.Color] = farben.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV] = uv.ToArray();
        arrays[(int)Mesh.ArrayType.Index] = ind.ToArray();
        var netz = new ArrayMesh();
        netz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays);
        return _bartStraehnen[kern] = netz;
    }

    /// <summary>
    /// Kern und Strähnen eines Zwergenbarts an einem Halter im Binderaum des Stadtkopfs. Nah- und Fernfassung nehmen dieselben Netze und Stoffe,
    /// damit der Bart beim Wechsel weder springt noch die Farbe ändert.
    /// </summary>
    private void ZwergenbartAnlegen(Figur f, Node3D halter, Transform3D lage, string bart, Color ton)
    {
        var sitz = HaarSitze[f.ProbeArt];
        // Die drei Männerbärte liegen im Ruheraum des Arbeitsmodells.
        // Das Netz ohne dessen Knochenbindung auf den neuen Kopf setzen.
        var alt = f.Teile.Single(t => t.Name == "Zub_" + bart);
        var teil = new MeshInstance3D
        {
            Name = "Nah_" + bart, Mesh = NahbartNetz(alt.Mesh, bart),
            // Das Kinn liegt im neuen Kopfraum 36 mm tiefer als am Arbeitskopf.
            Transform = lage.TranslatedLocal(new Vector3(0, -.036f, .002f)) * sitz.Lage(false).AffineInverse(),
            MaterialOverride = alt.MaterialOverride, MaterialOverlay = alt.MaterialOverlay,
            CastShadow = alt.CastShadow,
        };
        halter.AddChild(teil);
        f.Teile.Add(teil);
        var lagen = new MeshInstance3D
        {
            Name = "Bartstraehnen", Transform = teil.Transform,
            Mesh = BartStraehnen(teil.Mesh), MaterialOverride = Kartenfarbe(ton),
            CastShadow = teil.CastShadow, MaterialOverlay = teil.MaterialOverlay
        };
        halter.AddChild(lagen);
        f.Teile.Add(lagen);
    }

    // Das Zubehör am Arbeitsskelett verschwindet mit ihm. Der zweite Bart hängt
    // ausschließlich am Kopf der Stufe 20 und wechselt so mit der ganzen Figur.
    private void NahbartAnlegen(Figur f, Skeleton3D sk, string bart, Color ton)
    {
        var halter = new BoneAttachment3D { Name = "Barthalter", BoneName = "Head" };
        sk.AddChild(halter);
        var sitz = HaarSitze[f.ProbeArt];
        var lage = sk.GetBoneGlobalRest(sk.FindBone("Head")).AffineInverse() * sitz.Lage(true);
        if (f.ProbeArt == 4)
        {
            ZwergenbartAnlegen(f, halter, lage, bart, ton);
            return;
        }
        ZwerginnenbartAnlegen(f, halter, lage, bart, ton);
    }

    /// <summary>
    /// Haarbänder eines Zwerginnenbarts an einem Halter im Binderaum des Stadtkopfs, für Nah- und Fernfassung dieselben. Über 1,6 m Abstand
    /// steht der Bart in beiden in der Ruheform, die Flechte hängt senkrecht.
    /// </summary>
    private static void ZwerginnenbartAnlegen(Figur f, Node3D halter, Transform3D lage, string bart, Color ton)
    {
        var kinn = new Node3D { Name = bart, Transform = lage };
        halter.AddChild(kinn);
        var regler = new HaarBartPhysik();
        kinn.AddChild(regler);
        var stoff = new ShaderMaterial { Shader = GD.Load<Shader>("res://assets/shader/haar_band.gdshader") };
        var linear = ton.SrgbToLinear();
        stoff.SetShaderParameter("haarfarbe", new Vector4(linear.R, linear.G, linear.B, 1));
        stoff.SetShaderParameter("fiber_radius", bart == "zwergin_lang" ? .00067f : .00060f);
        string form = bart == "zwergin_lang" ? "lang" : "flaum";
        if (!regler.Stadtbart(f.Modell, stoff, bart, $"res://assets/modelle/figuren/baerte/z_w1/{form}_haupt.tfx.gz"))
            GD.PushError($"Zwerginnenbart {bart} konnte nicht geladen werden.");
        f.Teile.AddRange(kinn.GetChildren().OfType<MeshInstance3D>());
    }


    // Geprüfte Standpose der Stufe 20. Gegenüberliegende Gangphasen mitteln, Arme etwas vom Becken lösen.
    // Geht in die Ablage der Kleidung ein: bei Änderung KleiderAblage.Fassung erhöhen.
    private static Transform3D[] Standpose(Skeleton3D sk, AnimationPlayer spieler, double dauer, Kleidmass mass)
    {
        var pose = new Transform3D[sk.GetBoneCount()];
        var viertel = Math.Floor(dauer * 30 / 4 + 0.001) / 30;
        spieler.Seek(viertel, true);
        for (var i = 0; i < pose.Length; i++) pose[i] = sk.GetBonePose(i);
        spieler.Seek(viertel + dauer / 2, true);
        for (var i = 0; i < pose.Length; i++)
        {
            var name = sk.GetBoneName(i).ToString().Split('_')[0];
            var ruhe = sk.GetBoneRest(i);
            pose[i] = name is "clavicle" or "upperarm" or "lowerarm" or "hand" or "thumb" or "middle" or "pinky" or "ring" or "index"
                ? pose[i].InterpolateWith(sk.GetBonePose(i), 0.5f) : ruhe;
            if (name == "upperarm") pose[i] = pose[i].InterpolateWith(ruhe, 0.038f);
        }
        // Die Beine stehen in der Ruhelage. Ist der Fuß dort gestreckt, stellt ihn erst das hier flach (Standfuss.cs).
        if (mass.SchuhNeigung == 0) return pose;
        var becken = sk.FindBone("pelvis");
        pose[becken].Origin += sk.GetBoneGlobalRest(sk.GetBoneParent(becken)).Basis.Inverse() * new Vector3(0, mass.SchuhHub, 0);
        foreach (var fuss in new[] { sk.FindBone("foot_l"), sk.FindBone("foot_r") })
        {
            static System.Numerics.Quaternion Lage(Transform3D t) => t.Basis.GetRotationQuaternion() is var q ? new(q.X, q.Y, q.Z, q.W) : default;
            var flach = Standfuss.Flach(Lage(sk.GetBoneGlobalRest(sk.GetBoneParent(fuss))), Lage(sk.GetBoneGlobalRest(fuss)), mass.SchuhNeigung);
            pose[fuss].Basis = new Basis(new Quaternion(flach.X, flach.Y, flach.Z, flach.W)).Scaled(pose[fuss].Basis.Scale);
        }
        return pose;
    }

    // Stand und Gang gehen in 0,23 s ineinander über, nach dem Arbeitsmodell sofort.
    private static float GangMischen(Figur f, float bisher, double sekunden)
    {
        float ziel = f.KiKlip == "Gehen" ? 1 : 0;
        return bisher < 0 ? ziel : Mathf.MoveToward(bisher, ziel, (float)sekunden / .23f);
    }

    /// <summary>
    /// Lahm und in Stadtkleidung, aber sein gebackener Satz fehlt noch: Bis dahin hinkt das Arbeitsmodell am Skelett, auch in der gebackenen Stufe.
    /// Die gebackenen Arbeitsfiguren kennen nur den gesunden Gang.
    /// </summary>
    private static bool HinktAmSkelett(Figur f) => f.Hinkt is not null && f.Koerper is null && f.Fernleib is null && Stadtgewand(f);

    private static bool KoerperStellen(Figur f, double sekunden, bool gebacken)
    {
        if (f.KoerperBauen is null) return false;
        f.Fackelarm = Mathf.MoveToward(f.Fackelarm, f.TraegtFackel ? 1 : 0, (float)sekunden / Fackelhaltung.Hebezeit);
        // Für Last und Werkzeug bleibt das Skelett mit den passenden Handgriffen zuständig.
        // Auch beim Warten benutzt die Kette das Arbeitsrig für Hände, Schritte
        // und Gesten. Sonst bleibt dessen letzte Pose unter dem Nahkörper stehen.
        var frei = FigurenLod.FreiePose(f.KiKlip, f.ProbeRuecklast) && f.Finger?.AnKette != true;
        f.NahWartet = false;
        if (!frei && f.Koerper is null)
        {
            if (f.Fernleib is { } ruht) { ruht.Ganganteil = -1; ruht.Arbeit.Visible = true; }
            return false;
        }
        bool gewand = Stadtgewand(f), fern = gewand && (gebacken || f.GewandFern);
        if (f.Koerper is null && !(fern && EinkleidenFern))
        {
            if (!EinkleidenSchlange) NahkoerperBauen(f);
            else
            {
                NahkoerperWuenschen(f);
                if (gewand && f.FernErlaubt) f.NahWartet = fern = true; // die gebackene Fassung steht, bis der Nahkörper fertig ist
                else
                {
                    if (f.Fernleib is { } ruht) ruht.Arbeit.Visible = true;
                    return false; // Notfall: das Arbeitsmodell
                }
            }
        }
        else if (f.Koerper is null && f.NahBald) NahkoerperWuenschen(f);
        if (fern)
        {
            if ((f.Fernleib ??= f.FernBauen!(true)) is not { } leib)
            {
                f.NahWartet = false; // seine Kleidung entsteht noch: bis dahin geht das Arbeitsmodell, gebacken oder am Skelett
                return gebacken;
            }
            if (f.GehtFrei) leib.Phase = f.Phase / f.Dauer * leib.Dauer;
            leib.Ganganteil = GangMischen(f, leib.Ganganteil, sekunden);
            if (f.Koerper is { } nah)
            {
                if (nah.Modell.Visible) { nah.Kleid?.Feder.Reset(); nah.Kleid?.ZipfelStart(); f.Zipfel?.Reset(); }
                nah.Modell.Visible = false;
            }
            leib.Arbeit.Visible = false;
            return true;
        }
        var k = f.Koerper!;
        if (f.GehtFrei) k.Phase = f.Phase / f.Dauer * k.Dauer;
        if (k.Kleid != null)
        {
            // Stand und Gang teilen sich die Uhr über beide Stufen hinweg (Phase aus dem Weg, Gangarten).
            if (frei) k.Ganganteil = GangMischen(f, k.Ganganteil, sekunden);
            if (k.Modell.Visible != frei) { k.Kleid.Feder.Reset(); k.Kleid.ZipfelStart(); f.Zipfel?.Reset(); } // Gugelzipfel (Federkette) mit der Kleiderfeder neu
        }
        // Bei erster Anlage in der VAT können beide Kinder des verborgenen
        // Modells auf sichtbar stehen. Auch bei Rückkehr in einen Arbeitsclip
        // darf immer nur eines davon erscheinen.
        if (k.Arbeit.Visible == frei || k.Modell.Visible != frei)
        {
            k.Arbeit.Visible = !frei;
            k.Modell.Visible = frei;
        }
        if (!frei) { k.Ganganteil = -1; return false; }
        if (k.Kleid != null)
        {
            k.Spieler.Seek(k.Phase, true);
            if (k.Ganganteil < 1)
            {
                for (int i = 0; i < k.Stand.Length; i++)
                    if (k.Hand?.Stellt(i) != true) k.Skelett.SetBonePose(i, k.Stand[i].InterpolateWith(k.Skelett.GetBonePose(i), k.Ganganteil));
                float winkel = Mathf.DegToRad(1.25f) * (float)Math.Sin(Math.Tau * f.Phase / f.Dauer) * (1-k.Ganganteil);
                k.Skelett.SetBonePoseRotation(k.Brust, k.Skelett.GetBonePoseRotation(k.Brust) * new Quaternion(Vector3.Right, winkel));
            }
            k.Kleid.Stellen(k.Phase / k.Dauer, k.Ganganteil, (float)sekunden);
            if (f.Fackelarm > 0) k.Fackelarm?.Stellen(k.Skelett, Mathf.SmoothStep(0, 1, f.Fackelarm));
            StoffNachPose(f);
            return true;
        }
        if (f.KiKlip == "Gehen")
        {
            k.Spieler.Seek(k.Phase, true);
            k.Steht = false;
        }
        else
        {
            if (!k.Steht)
                for (var i = 0; i < k.Stand.Length; i++) k.Skelett.SetBonePose(i, k.Stand[i]);
            k.Steht = true;
            var atem = Mathf.DegToRad(1.25f) * (float)Math.Sin(Math.Tau * f.Phase / f.Dauer);
            k.Skelett.SetBonePoseRotation(k.Brust, k.Stand[k.Brust].Basis.GetRotationQuaternion() * new Quaternion(Vector3.Right, atem));
        }
        return true;
    }
}
