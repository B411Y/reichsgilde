using Godot;

namespace Reichsgilde;

public partial class Stadtansicht
{
    // Reihenfolge wie ProbeArten. Ork, Oger und Zugtiere behalten ihre eigenen Modelle.
    // Meter pro Sekunde bei unverändertem Modellmaßstab aus der Gangmessung N-7 R5.
    private sealed record Koerperdaten(string Datei, string Gang, float Tempo, float Hoehe);
    private static readonly Koerperdaten?[] Koerperarten =
    {
        new("m_m1", "Walk_M", 1.233341f, 1.804f), new("m_w1", "Walk_W", 1.109679f, 1.663f),
        null, null,
        new("z_m1", "Walk_M", 0.671384f, 1.325f), new("z_w1", "Walk_W", 0.572889f, 1.283f),
        new("e_m1", "Walk_M", 1.343291f, 1.980f), new("e_w1", "Walk_W", 1.263831f, 1.881f),
        new("h_m1", "Walk_M", 0.557415f, 1.100f), new("h_w1", "Walk_W", 0.466799f, 1.046f),
    };

    // Erst für tatsächlich sichtbare Skelette anlegen. Die VAT braucht weder das Netz noch die Achselsteuerung.
    private sealed class Nahkoerper
    {
        public required Node3D Modell { get; init; }
        public required Skeleton3D Skelett { get; init; }
        public required Skeleton3D Arbeit { get; init; }
        public required AnimationPlayer Spieler { get; init; }
        public required double Dauer { get; init; }
        public required float Taktfaktor { get; init; }
        public required Transform3D[] Stand { get; init; }
        public required int Brust { get; init; }
        public double Phase { get; set; }
        public bool Steht { get; set; }
        public KleiderTraeger? Kleid { get; init; }
        public MeshInstance3D? Fern { get; init; }
        public float Ganganteil { get; set; } = -1;
    }

    private readonly Dictionary<string, Transform3D[]> _standposen = new();
    private readonly Dictionary<string, KleiderVat> _kleiderVat = new();

    // Stadtspiel und Messfiguren nutzen denselben Schnitt und dieselben Farbplätze.
    private static bool Stadtgewand(Figur f) => f.KoerperBauen != null
        && FigurenLod.Stadtgewand(f.ProbeArt, f.ProbeInnen, f.ProbeRuecklast, f.KiKlip);

    private Nahkoerper KoerperAnlegen(Figur f, Koerperdaten art, string frisur, Color haar, string? bartnetz, Color bartton)
    {
        var arbeit = f.Modell.FindChildren("*", nameof(Skeleton3D), true, false).OfType<Skeleton3D>().Single();
        var modell = Modell($"figuren/koerper/{art.Datei}")!.Instantiate<Node3D>();
        var skelett = modell.FindChildren("*", nameof(Skeleton3D), true, false).OfType<Skeleton3D>().Single();
        var spieler = modell.FindChildren("*", nameof(AnimationPlayer), true, false).OfType<AnimationPlayer>().Single();
        var teile = modell.FindChildren("*", nameof(MeshInstance3D), true, false).OfType<MeshInstance3D>().ToArray();
        var rumpf = teile.Single(t => t.FindBlendShapeByName("Achsel_l") >= 0);
        var daten = ProbeArten[f.ProbeArt];
        // Der Elternknoten skaliert bereits das Arbeitsmodell auf die Größe dieses Einwohners.
        var faktor = daten.Hoehe > 0 ? daten.Hoehe / art.Hoehe : 1f;
        modell.Scale = Vector3.One * faktor;
        modell.AddChild(new Achselsteuerung { Skelett = skelett, Koerper = rumpf });
        f.Modell.AddChild(modell);
        foreach (var teil in teile)
        {
            // Details im Mund und am Lid sind erst in der Ego-Ansicht erkennbar.
            // Die orthogonale Stadtkamera steht 150 m vom Blickpunkt entfernt.
            var name = teil.Name.ToString();
            if (name.Contains("_Zaehne_") || name.EndsWith("_Zunge") || name.EndsWith("_Wimpern")
                || name.EndsWith("_Lidschatten") || name.EndsWith("_Traenenrand"))
                teil.VisibilityRangeEnd = ProbeEgoNahRadius;
            teil.CastShadow = f.Teile[0].CastShadow;
            teil.MaterialOverlay = f.Teile[0].MaterialOverlay;
            f.Teile.Add(teil);
        }
        FrisurAnlegen(f, skelett, frisur, haar, innen: false, nah: true);
        if (FigurenBaukasten.Nahbart(f.ProbeArt, bartnetz) is { } bart)
            NahbartAnlegen(f, skelett, bart, bartton);
        spieler.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
        var gang = spieler.GetAnimation(art.Gang);
        gang.LoopMode = Animation.LoopModeEnum.Linear;
        spieler.Play(art.Gang);
        var dauer = gang.Length;
        if (!_standposen.TryGetValue(art.Datei, out var stand))
            _standposen[art.Datei] = stand = Standpose(skelett, spieler, dauer);
        KleiderTraeger? kleid = null;
        MeshInstance3D? fern = null;
        if (Stadtgewand(f))
        {
            kleid = new KleiderTraeger(modell, skelett, rumpf, spieler, dauer, stand,
                f.ProbeArt == 1, _kleiderVat.GetValueOrDefault(art.Datei),KleiderKatalog.Wahl(f.Nummer,Streuung));
            _kleiderVat[art.Datei] = kleid.Vat;
            foreach (var teil in kleid.Teile)
            {
                if (frisur.Length > 0 && teil.Name == KleiderKatalog.Name(kleid.Lang, 4))
                    teil.Visible = false;
                teil.CastShadow = f.Teile[0].CastShadow;
                teil.MaterialOverlay = f.Teile[0].MaterialOverlay;
                f.Teile.Add(teil);
            }
            fern = kleid.Vat.Instanz(f.Modell.GetParent<Node3D>(),kleid.Auswahl);
            fern.SetInstanceShaderParameter("kopf_frei", frisur.Length > 0);
            f.Teile.Add(fern);
            if (f.Stoff == null)
            {
                f.Stoff = new StoffFederung { Skelett = skelett, NurKleid = true };
                _stoffFiguren.Add(f);
            }
        }
        return new Nahkoerper
        {
            Kleid = kleid, Fern = fern,
            Modell = modell, Arbeit = arbeit, Skelett = skelett, Spieler = spieler, Dauer = dauer,
            Taktfaktor = daten.GehTempo / (art.Tempo * faktor), Phase = (Streuung(f.Nummer, 131) & 0xFFFF) / 65536.0 * dauer,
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
        netz = new ArrayMesh();
        netz.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a);
        return _nahbaerte[quelle] = netz;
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
            return;
        }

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
    private static Transform3D[] Standpose(Skeleton3D sk, AnimationPlayer spieler, double dauer)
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
        return pose;
    }

    private static bool KoerperStellen(Figur f, double sekunden, bool gebacken)
    {
        if (f.KoerperBauen is null) return false;
        // Für Last und Werkzeug bleibt das Skelett mit den passenden Handgriffen zuständig.
        var frei = FigurenLod.FreiePose(f.KiKlip, f.ProbeRuecklast);
        if (!frei && f.Koerper is null) return false;
        var k = f.Koerper ??= f.KoerperBauen();
        if (k.Kleid != null)
        {
            if (k.Modell.Visible != frei || gebacken) k.Kleid.Feder.Reset();
            if (frei && f.KiKlip == "Gehen")
                k.Phase = (k.Phase + sekunden * f.Takt * k.Taktfaktor) % k.Dauer;
            if (gebacken) { k.Ganganteil = -1; return true; }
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
            float ziel = f.KiKlip == "Gehen" ? 1 : 0;
            k.Ganganteil = k.Ganganteil < 0 ? ziel : Mathf.MoveToward(k.Ganganteil, ziel, (float)sekunden / .23f);
            k.Spieler.Seek(k.Phase, true);
            if (k.Ganganteil < 1)
            {
                for (int i = 0; i < k.Stand.Length; i++)
                    k.Skelett.SetBonePose(i, k.Stand[i].InterpolateWith(k.Skelett.GetBonePose(i), k.Ganganteil));
                float winkel = Mathf.DegToRad(1.25f) * (float)Math.Sin(Math.Tau * f.Phase / f.Dauer) * (1-k.Ganganteil);
                k.Skelett.SetBonePoseRotation(k.Brust, k.Skelett.GetBonePoseRotation(k.Brust) * new Quaternion(Vector3.Right, winkel));
            }
            k.Kleid.Stellen(k.Phase / k.Dauer, k.Ganganteil, (float)sekunden);
            StoffNachPose(f);
            return true;
        }
        if (f.KiKlip == "Gehen")
        {
            k.Phase = (k.Phase + sekunden * f.Takt * k.Taktfaktor) % k.Dauer;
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
