using Godot;

namespace Reichsgilde;

/// <summary>Erweitert den Spieler um lokale Schleifen. GLB und geteilte Quellbibliothek bleiben unverändert.</summary>
internal sealed partial class PassantenGangBau
{
    private readonly Einmalvorrat<(int Art, int Gang, bool Arbeit), Animation> _vorrat = new();

    internal string Einrichten(Skeleton3D sk, AnimationPlayer spieler, int art, int gang, float mass = 1)
    {
        var name = new Ergebnis<string>();
        EinrichtenSchritte(sk, spieler, art, gang, name, mass).Durchlaufen();
        return name.Wert;
    }

    /// <summary>Dasselbe in Schritten, ein Clipbild je Schritt. Zwischen den Schritten darf niemand sonst die Pose von <paramref name="sk"/> ändern.</summary>
    internal IEnumerable<string> EinrichtenSchritte(Skeleton3D sk, AnimationPlayer spieler, int art, int gang, Ergebnis<string> aus, float mass = 1)
    {
        bool arbeit = sk.FindBone("Hips") >= 0;
        string quelle = arbeit ? "Gehen" : art % 2 == 0 ? "Walk_M" : "Walk_W";
        string name = $"Gang{gang}";
        aus.Wert = gang == 0 && !arbeit ? quelle : name + "/Schritt";
        if (gang == 0 && !arbeit || spieler.HasAnimation(aus.Wert)) yield break;
        var key = (art, gang, arbeit);
        if (!_vorrat.Da(key, out var clip))
        {
            var neu = new Ergebnis<Animation>();
            foreach (var schritt in Bauen(sk, spieler.GetAnimation(quelle), art, gang, arbeit, mass, neu)) yield return schritt;
            clip = _vorrat.Ablegen(key, neu.Wert);
        }
        var bib = new AnimationLibrary();
        bib.AddAnimation("Schritt", clip);
        spieler.AddAnimationLibrary(name, bib);
    }

    // Geht in die Ablage der Kleidung ein: bei Änderung KleiderAblage.Fassung erhöhen.
    private static IEnumerable<string> Bauen(Skeleton3D sk, Animation quelle, int art, int gang, bool arbeit, float mass, Ergebnis<Animation> aus)
    {
        var alt = PassantenGang.Profil(art, 0);
        var neu = PassantenGang.Profil(art, gang);
        neu = neu with { Schritt = neu.Schritt * mass };
        int becken = sk.FindBone(arbeit ? "Hips" : "pelvis");
        int brust = sk.FindBone(arbeit ? "Spine" : "spine_01");
        int kopf = sk.FindBone("Head");
        int[] arme = [sk.FindBone(arbeit ? "LeftUpperArm" : "upperarm_l"), sk.FindBone(arbeit ? "RightUpperArm" : "upperarm_r")];
        int[] fuss = [sk.FindBone(arbeit ? "LeftFoot" : "foot_l"), sk.FindBone(arbeit ? "RightFoot" : "foot_r")];
        var knie = fuss.Select(sk.GetBoneParent).ToArray();
        var schenkel = knie.Select(sk.GetBoneParent).ToArray();
        var vorher = Enumerable.Range(0, sk.GetBoneCount()).Select(sk.GetBonePose).ToArray();
        var clip = new Animation { Length = neu.Dauer, LoopMode = Animation.LoopModeEnum.Linear };
        var spuren = new List<(int Spur, int Knochen, Animation.TrackType Typ)>();
        for (int i = 0; i < quelle.GetTrackCount(); i++)
        {
            var pfad = quelle.TrackGetPath(i);
            int k = sk.FindBone(pfad.GetConcatenatedSubNames());
            var typ = quelle.TrackGetType(i);
            if (k < 0 || typ is not (Animation.TrackType.Rotation3D or Animation.TrackType.Position3D or Animation.TrackType.Scale3D))
                throw new InvalidOperationException($"Unerwartete Gangspur {pfad}");
            clip.TrackSetPath(clip.AddTrack(typ), pfad);
            spuren.Add((i, k, typ));
        }

        // Der Abstand zwischen zwei Kontaktbildern darf auch beim Backen nicht gerundet werden.
        bool bestand = arbeit && gang == 0 && art is 2 or 3;
        int bilder = arbeit ? 128 : 64;
        int[] ballen = [sk.FindBone(arbeit ? "LeftToes" : "ball_l"), sk.FindBone(arbeit ? "RightToes" : "ball_r")];
        var anker = new Vector3[2];
        var ziel = new Transform3D[2];
        var richtung = new Vector3[2];
        // Im Arbeitsrig liegt die Sohle je nach Volk um bis zu 13 cm
        // über oder unter dem lokalen Ursprung. Am tatsächlichen Netz messen.
        Vector3[] sohle = [];
        if (arbeit && !bestand)
        {
            string name = art is 2 or 3 ? "Fuss_barfuss" : "Fuss_halb";
            var schuh = (MeshInstance3D)sk.FindChild(name, true, false);
            sohle = schuh.Mesh.SurfaceGetArrays(0)[(int)Mesh.ArrayType.Vertex].AsVector3Array();
        }
        sk.ResetBonePoses();
        void QuelleStellen(double phase)
        {
            double zeit = phase * quelle.Length;
            foreach (var (i, k, typ) in spuren)
            {
                if (typ == Animation.TrackType.Rotation3D) sk.SetBonePoseRotation(k, quelle.RotationTrackInterpolate(i, zeit));
                if (typ == Animation.TrackType.Position3D) sk.SetBonePosePosition(k, quelle.PositionTrackInterpolate(i, zeit));
                if (typ == Animation.TrackType.Scale3D) sk.SetBonePoseScale(k, quelle.ScaleTrackInterpolate(i, zeit));
            }
        }

        // Der Ballen der mittleren Standpose setzt die Spurmarke. Die
        // Doppelstütze bleibt frei für den Wechsel von Ferse zu Zehen.
        if (bestand || !arbeit && art >= 4)
            for (int s = 0; s < 2; s++)
            {
                double mitte = .25 + s * .5;
                QuelleStellen(bestand ? PassantenGang.Bestandsphase(art, mitte) : mitte);
                anker[s] = sk.GetBoneGlobalPose(ballen[s]).Origin;
                if (!bestand) anker[s].Z += neu.Vorschub(.25f) - alt.Vorschub(.25f);
            }

        for (int j = 0; j <= bilder; j++)
        {
            float p = (j % bilder) / (float)bilder;
            if (bestand)
            {
                // Keine IK am alten Ork und Oger. Nur die Wurzel nachführen,
                // sämtliche Gelenkwinkel aus dem zeitlich angeglichenen Original.
                QuelleStellen(PassantenGang.Bestandsphase(art, p));
                var wurzel = sk.GetBoneGlobalPose(becken);
                for (int s = 0; s < 2; s++)
                {
                    float u = (p + s * .5f) % 1;
                    float last = Mathf.SmoothStep(.045f, .105f, u) * (1 - Mathf.SmoothStep(.5f, .55f, u));
                    wurzel.Origin += last * Versatz(s, u);
                }
                sk.SetBoneGlobalPose(becken, wurzel);
            }
            else
            {
                float q = neu.Quellphase(p, arbeit ? .575f : alt.Stuetzende);
                QuelleStellen(q);
                VarianteStellen(p, q);
            }
            double t = (double)j * neu.Dauer / bilder;
            foreach (var (i, k, typ) in spuren)
            {
                if (typ == Animation.TrackType.Rotation3D) clip.RotationTrackInsertKey(i, t, sk.GetBonePoseRotation(k));
                if (typ == Animation.TrackType.Position3D) clip.PositionTrackInsertKey(i, t, sk.GetBonePosePosition(k));
                if (typ == Animation.TrackType.Scale3D) clip.ScaleTrackInsertKey(i, t, sk.GetBonePoseScale(k));
            }
            yield return "Gangclip";
        }
        for (int i = 0; i < vorher.Length; i++) sk.SetBonePose(i, vorher[i]);
        aus.Wert = clip;
        yield break;

        Vector3 Versatz(int s, float u)
        {
            var delta = anker[s] - sk.GetBoneGlobalPose(ballen[s]).Origin;
            return new Vector3(delta.X, 0, delta.Z + neu.Standweg(u));
        }

        void VarianteStellen(float p, float q)
        {
            var huefte = sk.GetBoneGlobalPose(becken);
            var rumpf = sk.GetBoneGlobalPose(brust);
            var blick = sk.GetBoneGlobalPose(kopf);
            var winkel = Mathf.Tau * p;
            for (int s = 0; s < 2; s++)
            {
                ziel[s] = sk.GetBoneGlobalPose(fuss[s]);
                richtung[s] = sk.GetBoneGlobalPose(knie[s]).Origin - sk.GetBoneGlobalPose(schenkel[s]).Origin;
                float u = (p + s * .5f) % 1;
                float v = (q + s * .5f) % 1;
                float schwung = Mathf.Clamp((u - neu.Stuetzende) / (1 - neu.Stuetzende), 0, 1);
                float hub = Mathf.Sin(Mathf.Pi * schwung);
                if (!arbeit)
                {
                    // Menschen behalten den ursprünglichen Differenzvorschub.
                    // Sonst unter Last auf die mittlere Spurmarke einblenden.
                    float weg = neu.Vorschub(u) - alt.Vorschub(v);
                    float last = art < 2 ? 0 : Mathf.SmoothStep(.06f, .12f, u) * (1 - Mathf.SmoothStep(.45f, .52f, u));
                    ziel[s].Origin += (Vector3.Back * weg).Lerp(Versatz(s, u), last);
                    // Bei kurzen Beinen liegt die Spitze in der Schwungmitte
                    // bereits knapp über dem Pflaster. Den flachen Abstoß des
                    // Arbeitsmodells hier nicht als Abwärtsdrehung übernehmen.
                    if (art >= 4)
                    {
                        float spitze = (gang == 1 ? .035f : .115f) * hub * hub;
                        ziel[s].Basis = new Basis(Vector3.Right, -spitze) * ziel[s].Basis;
                        ziel[s].Origin.Y += Math.Max(.005f, neu.Hub) * hub * hub;
                    }
                    else ziel[s].Origin.Y += neu.Hub * hub * hub;
                }
                else
                {
                    // Das zweite Rig hat längere Beine und seine eigene Ruheachse.
                    // Die Fußplatte rollt um die Ferse und anschließend um den Ballen.
                    var ruhe = sk.GetBoneGlobalRest(fuss[s]);
                    float breite = (art is 2 or 3 ? .125f : Mathf.Abs(ruhe.Origin.X) * .68f) + neu.Wiegen * .54f;
                    float an = 1 - Mathf.SmoothStep(0, .11f, u);
                    float ab = Mathf.SmoothStep(neu.Stuetzende - .10f, neu.Stuetzende, u);
                    float roll = neu.Abrollen * Mathf.Lerp(.18f * an - .39f * ab, .18f, Mathf.SmoothStep(.6f, 1, schwung));
                    var dreh = new Basis(Vector3.Right, -roll);
                    float tief = float.PositiveInfinity;
                    foreach (var ecke in sohle)
                        tief = Math.Min(tief, (dreh * (ecke - ruhe.Origin)).Y);
                    float hoehe = -tief + (.085f + neu.Hub) * hub * hub;
                    // Den Fuß um den Ballen drehen. So bleiben auch die
                    // Zwischenbilder der VAT beim frühen Abrollen ortsfest.
                    var hebel = sk.GetBoneGlobalRest(ballen[s]).Origin - ruhe.Origin;
                    float z = neu.Vorschub(u) + hebel.Z - (dreh * hebel).Z;
                    if (art is 2 or 3) z -= .08f * neu.Schritt;
                    ziel[s] = new Transform3D(dreh * ruhe.Basis, new Vector3(s == 0 ? breite : -breite, hoehe, z));
                    sk.ResetBonePose(ballen[s]);
                }
            }

            // Gewichtsübernahme, Rumpfvorlage und ein ruhigerer Blick als die Schulterachse.
            var kippen = new Basis(Vector3.Back, Mathf.DegToRad(neu.Kippen) * Mathf.Sin(winkel));
            var vor = new Basis(Vector3.Right, Mathf.DegToRad(neu.Neigung));
            float lastseite = Mathf.Sin(winkel - (art is 2 or 3 ? .56f : .19f));
            huefte.Origin.X += mass * neu.Wiegen * lastseite;
            huefte.Basis = kippen * huefte.Basis;
            float senken = 0;
            sk.SetBoneGlobalPose(becken, huefte);
            for (int s = 0; s < 2; s++)
            {
                var d = sk.GetBoneGlobalPose(schenkel[s]).Origin - ziel[s].Origin;
                float l = sk.GetBoneRest(knie[s]).Origin.Length() + sk.GetBoneRest(fuss[s]).Origin.Length();
                float grenze = Mathf.Sqrt(Math.Max(0, l*l*.998f - d.X*d.X - d.Z*d.Z));
                float a = d.Y - grenze - senken;
                senken += .5f * (a + Mathf.Sqrt(a*a + .000036f));
            }
            huefte.Origin.Y -= senken;
            sk.SetBoneGlobalPose(becken, huefte);
            void Drehen(int k, Basis basis) => sk.SetBoneGlobalPose(k, new Transform3D(basis, sk.GetBoneGlobalPose(k).Origin));
            var seitlage = new Basis(Vector3.Back, -1.65f * neu.Wiegen * lastseite);
            Drehen(brust, seitlage * vor * rumpf.Basis);
            float nicken = neu.Kopf * (1 + .21f * Mathf.Cos(2 * winkel - .45f));
            Drehen(kopf, new Basis(Vector3.Right, Mathf.DegToRad(nicken)) * blick.Basis);
            for (int s = 0; s < 2; s++)
            {
                var arm = sk.GetBoneGlobalPose(arme[s]);
                float bogen = (1-2*s) * Mathf.Cos(winkel - .2f) * neu.Armschwung;
                Drehen(arme[s], new Basis(Vector3.Right, Mathf.DegToRad(bogen)) * vor.Inverse() * seitlage.Inverse() * arm.Basis);
                BeinStellen(sk, schenkel[s], knie[s], fuss[s], ziel[s], richtung[s]);
            }
        }
    }

    // Kosinussatz in der Ebene aus Hüfte, Ziel und Knierichtung. Keine Knochen strecken.
    private static void BeinStellen(Skeleton3D sk, int oben, int knie, int fuss, Transform3D ziel, Vector3 richtung)
    {
        var h = sk.GetBoneGlobalPose(oben);
        var k = sk.GetBoneGlobalPose(knie);
        var f = sk.GetBoneGlobalPose(fuss);
        var achse = ziel.Origin - h.Origin;
        float d = achse.Length(), a = k.Origin.DistanceTo(h.Origin), b = f.Origin.DistanceTo(k.Origin);
        achse /= d;
        float x = (a*a - b*b + d*d) / (2*d);
        var pol = (richtung - achse * richtung.Dot(achse));
        if (pol.Z < .035f) pol = new Vector3(pol.X * .25f, 0, .06f).Slide(achse);
        var punkt = h.Origin + x * achse + Mathf.Sqrt(Math.Max(0, a*a - x*x)) * pol.Normalized();
        static Basis Bogen(Vector3 von, Vector3 nach) => new(new Quaternion(von.Normalized(), nach.Normalized()));
        h.Basis = Bogen(k.Origin - h.Origin, punkt - h.Origin) * h.Basis;
        k.Basis = Bogen(f.Origin - k.Origin, ziel.Origin - punkt) * k.Basis;
        sk.SetBoneGlobalPose(oben, h);
        sk.SetBonePoseRotation(knie, (h.Basis.Inverse() * k.Basis).GetRotationQuaternion());
        sk.SetBonePoseRotation(fuss, (k.Basis.Inverse() * ziel.Basis).GetRotationQuaternion());
    }
}