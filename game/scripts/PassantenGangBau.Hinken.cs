using Godot;

namespace Reichsgilde;

// Der Hinkgang (VS-1): eigener Clip je Körper, Gangart und Seite aus dem gesunden Gang. Zeitplan und Wege rechnet Hinkgang.cs.
internal sealed partial class PassantenGangBau
{
    private readonly Einmalvorrat<(int Art, int Gang, bool Arbeit, bool Links, int Mass), Animation> _hinkvorrat = new();

    /// <summary>
    /// Legt den Hinkclip an und gibt seinen Namen zurück. <paramref name="mass"/>: Maßstab des Skeletts gegen die Gangmaße (Arbeitsmodell: Koerperfaktor).
    /// Phase 0 ist wie im gesunden Gang (ungefähr) der Aufsatz des linken Fußes.
    /// </summary>
    internal string HinkenEinrichten(Skeleton3D sk, AnimationPlayer spieler, int art, int gang, bool links, float mass = 1)
    {
        var name = new Ergebnis<string>();
        HinkenSchritte(sk, spieler, art, gang, links, name, mass).Durchlaufen();
        return name.Wert;
    }

    /// <summary>Dasselbe in Schritten, wie <see cref="EinrichtenSchritte"/>.</summary>
    internal IEnumerable<string> HinkenSchritte(Skeleton3D sk, AnimationPlayer spieler, int art, int gang, bool links, Ergebnis<string> aus, float mass = 1)
    {
        var arbeit = sk.FindBone("Hips") >= 0;
        var name = $"Hinken{gang}{(links ? "l" : "r")}";
        aus.Wert = name + "/Schritt";
        if (spieler.HasAnimation(aus.Wert)) yield break;
        var key = (art, gang, arbeit, links, Mathf.RoundToInt(mass * 10000));
        if (!_hinkvorrat.Da(key, out var clip))
        {
            var neu = new Ergebnis<Animation>();
            foreach (var schritt in HinkenBauen(sk, spieler.GetAnimation(arbeit ? "Gehen" : art % 2 == 0 ? "Walk_M" : "Walk_W"), art, gang, arbeit, links, mass, neu)) yield return schritt;
            clip = _hinkvorrat.Ablegen(key, neu.Wert);
        }
        var bib = new AnimationLibrary();
        bib.AddAnimation("Schritt", clip);
        spieler.AddAnimationLibrary(name, bib);
    }

    /// <summary>Fuß eines Beins im gesunden Clip: Lage im Skelettraum, Ballenhaltung und Knierichtung.</summary>
    private readonly record struct Fussbild(Transform3D Fuss, Vector3 Ballen, Quaternion Zehen, Vector3 Knie);

    // Geht in die Ablage der Kleidung ein: bei Änderung KleiderAblage.Fassung erhöhen.
    private static IEnumerable<string> HinkenBauen(Skeleton3D sk, Animation quelle, int art, int gang, bool arbeit, bool links, float mass, Ergebnis<Animation> aus)
    {
        const int bilder = 128;
        var gesund = PassantenGang.Profil(art, gang);
        var plan = Hinkgang.Aus(gesund);
        plan = plan with { Schrittpaar = plan.Schrittpaar * mass };
        var abheben = arbeit ? .575f : PassantenGang.Profil(art, 0).Stuetzende;
        int becken = sk.FindBone(arbeit ? "Hips" : "pelvis"), brust = sk.FindBone(arbeit ? "Spine" : "spine_01"), kopf = sk.FindBone("Head");
        int[] fuss = [sk.FindBone(arbeit ? "LeftFoot" : "foot_l"), sk.FindBone(arbeit ? "RightFoot" : "foot_r")];
        int[] ballen = [sk.FindBone(arbeit ? "LeftToes" : "ball_l"), sk.FindBone(arbeit ? "RightToes" : "ball_r")];
        var knie = fuss.Select(sk.GetBoneParent).ToArray();
        var schenkel = knie.Select(sk.GetBoneParent).ToArray();
        var vorher = Enumerable.Range(0, sk.GetBoneCount()).Select(sk.GetBonePose).ToArray();
        var clip = new Animation { Length = plan.Dauer, LoopMode = Animation.LoopModeEnum.Linear };
        var spuren = new List<(int Spur, int Knochen, Animation.TrackType Typ)>();
        for (var i = 0; i < quelle.GetTrackCount(); i++)
        {
            var k = sk.FindBone(quelle.TrackGetPath(i).GetConcatenatedSubNames());
            var typ = quelle.TrackGetType(i);
            if (k < 0 || typ is not (Animation.TrackType.Rotation3D or Animation.TrackType.Position3D or Animation.TrackType.Scale3D)) continue;
            clip.TrackSetPath(clip.AddTrack(typ), quelle.TrackGetPath(i));
            spuren.Add((i, k, typ));
        }
        sk.ResetBonePoses();
        void QuelleStellen(double phase)
        {
            var zeit = (phase - Math.Floor(phase)) * quelle.Length;
            foreach (var (i, k, typ) in spuren)
            {
                if (typ == Animation.TrackType.Rotation3D) sk.SetBonePoseRotation(k, quelle.RotationTrackInterpolate(i, zeit));
                if (typ == Animation.TrackType.Position3D) sk.SetBonePosePosition(k, quelle.PositionTrackInterpolate(i, zeit));
                if (typ == Animation.TrackType.Scale3D) sk.SetBonePoseScale(k, quelle.ScaleTrackInterpolate(i, zeit));
            }
        }
        Fussbild Bild(int s, float v)
        {
            QuelleStellen(v - s * .5f);
            return new(sk.GetBoneGlobalPose(fuss[s]), sk.GetBoneGlobalPose(ballen[s]).Origin, sk.GetBonePoseRotation(ballen[s]).Normalized(),
                sk.GetBoneGlobalPose(knie[s]).Origin - sk.GetBoneGlobalPose(schenkel[s]).Origin);
        }

        // Flache Standhaltung je Fuß (Mitte der Stützphase): Ballen und Ferse als feste Punkte des Fußes
        var flach = new Fussbild[2];
        var ballenImFuss = new Vector3[2];
        var ferseImFuss = new Vector3[2];
        for (var s = 0; s < 2; s++)
        {
            flach[s] = Bild(s, abheben * .5f);
            var zu = flach[s].Fuss.AffineInverse();
            ballenImFuss[s] = zu * flach[s].Ballen;
            ferseImFuss[s] = zu * (flach[s].Fuss.Origin + new Vector3(0, flach[s].Ballen.Y - flach[s].Fuss.Origin.Y, -.045f * mass));
        }

        // Stand: Der Fuß dreht erst um die liegende Ferse, dann um den liegenden Ballen; beide Punkte wandern mit dem Pflaster.
        (Basis Basis, Vector3 Ort, float Flach) Stand(int s, float u, bool lahm, Fussbild b)
        {
            var last = Hinkgang.Last(lahm);
            var f = Mathf.SmoothStep(.05f, .11f, u) * (1 - Mathf.SmoothStep(last - .20f, last - .06f, u));
            var basis = new Basis(b.Fuss.Basis.GetRotationQuaternion().Slerp(flach[s].Fuss.Basis.GetRotationQuaternion(), f));
            var weg = new Vector3(0, 0, plan.Standweg(u, lahm));
            var fest = flach[s].Fuss;
            var punkt = u < .11f ? ferseImFuss[s] : ballenImFuss[s];
            return (basis, fest * punkt + weg - basis * punkt, f);
        }
        (Basis Basis, Vector3 Ort, Fussbild Bild, float Flach) Ziel(int s, float u, bool lahm)
        {
            var last = Hinkgang.Last(lahm);
            var b = Bild(s, Hinkgang.Quellphase(u, lahm, abheben));
            if (u <= last) { var st = Stand(s, u, lahm, b); return (st.Basis, st.Ort, b, st.Flach); }
            // Schwung: Bahn des gesunden Clips plus weicher Ausgleich zwischen Abheben und nächstem Aufsatz (Lage und Geschwindigkeit stetig)
            const float e = .004f;
            Vector3 Rest(float x) => Stand(s, x, lahm, Bild(s, Hinkgang.Quellphase(x, lahm, abheben))).Ort;
            Vector3 Quell(float x) => Bild(s, Hinkgang.Quellphase(x, lahm, abheben)).Fuss.Origin;
            Vector3 q0 = Quell(last), q1 = Quell(0);
            Vector3 d0 = Rest(last) - q0, d1 = Rest(0) - q1;
            var m0 = ((Rest(last) - Rest(last - e)) - (Quell(last + e) - q0)) / e * (1 - last);
            var m1 = ((Rest(e) - Rest(0)) - (q1 - Quell(1 - e))) / e * (1 - last);
            float w = (u - last) / (1 - last), w2 = w * w, w3 = w2 * w;
            var aus = (2 * w3 - 3 * w2 + 1) * d0 + (w3 - 2 * w2 + w) * m0 + (3 * w2 - 2 * w3) * d1 + (w3 - w2) * m1;
            var hub = Mathf.Sin(Mathf.Pi * w);
            aus.Y += (lahm ? .012f : .004f) * mass * hub * hub; // den lahmen Fuß frei führen
            var basis = b.Fuss.Basis.Orthonormalized();
            // Der lahme Fuß wird leicht nach außen gedreht nach vorn geholt
            if (lahm) basis = new Basis(Vector3.Up, Mathf.DegToRad(5) * hub * hub * (s == 0 ? 1 : -1)) * basis;
            return (basis, b.Fuss.Origin + aus, b, 0);
        }

        var lahmerFuss = links ? 0 : 1;
        for (var j = 0; j <= bilder; j++)
        {
            // p zählt ab dem Aufsatz des lahmen Fußes; Clipphase 0 bleibt der linke Aufsatz
            var p = (j % bilder) / (float)bilder + (links ? 0 : Hinkgang.AufsatzGesund);
            p -= Mathf.Floor(p);
            var ziele = new (Basis Basis, Vector3 Ort, Fussbild Bild, float Flach)[2];
            for (var s = 0; s < 2; s++) ziele[s] = Ziel(s, Hinkgang.Eigenphase(p, s == lahmerFuss), s == lahmerFuss);
            QuelleStellen(Hinkgang.Rumpfphase(p) - lahmerFuss * .5f);
            // Becken zum tragenden Bein (über dem gesunden länger), auf dem lahmen sinkt es ein; Schultern gegengleich
            var huefte = sk.GetBoneGlobalPose(becken);
            var rumpf = sk.GetBoneGlobalPose(brust);
            var blick = sk.GetBoneGlobalPose(kopf);
            var seite = links ? 1f : -1f; // +X ist links
            var g = Hinkgang.Gewicht(p, true);
            var g2 = Hinkgang.Gewicht(p - .035f, true);  // der Rumpf folgt etwas später
            var traeger = (.5f * (g + g2) * 1.35f - 1f) * seite; // -1 … +0,35: ruht auf der gesunden Seite, kommt nur kurz herüber
            huefte.Origin.X += .028f * mass * traeger;
            huefte.Origin.Y -= .024f * mass * Mathf.Sin(Mathf.Pi * Mathf.Clamp(p / Hinkgang.LastLahm, 0, 1));
            var roll = Mathf.DegToRad(3.2f) * (g - .5f) * 2 * seite;
            huefte.Basis = new Basis(Vector3.Back, roll) * huefte.Basis;
            sk.SetBoneGlobalPose(becken, huefte);
            float senken = 0;
            var ziel = new Transform3D[2];
            for (var s = 0; s < 2; s++)
            {
                ziel[s] = new Transform3D(ziele[s].Basis, ziele[s].Ort);
                var d = sk.GetBoneGlobalPose(schenkel[s]).Origin - ziel[s].Origin;
                var l = sk.GetBoneRest(knie[s]).Origin.Length() + sk.GetBoneRest(fuss[s]).Origin.Length();
                var a = d.Y - Mathf.Sqrt(Math.Max(0, l * l * .998f - d.X * d.X - d.Z * d.Z)) - senken;
                senken += .5f * (a + Mathf.Sqrt(a * a + .000036f));
            }
            huefte.Origin.Y -= senken;
            sk.SetBoneGlobalPose(becken, huefte);
            void Drehen(int k, Basis basis) => sk.SetBoneGlobalPose(k, new Transform3D(basis, sk.GetBoneGlobalPose(k).Origin));
            var gegen = new Basis(Vector3.Back, -Mathf.DegToRad(4f) * (g2 - .5f) * 2 * seite);
            Drehen(brust, gegen * new Basis(Vector3.Right, Mathf.DegToRad(gesund.Neigung * .6f + 4f)) * rumpf.Basis);
            Drehen(kopf, new Basis(Vector3.Right, Mathf.DegToRad(3)) * blick.Basis);
            for (var s = 0; s < 2; s++)
            {
                BeinStellen(sk, schenkel[s], knie[s], fuss[s], ziel[s], ziele[s].Bild.Knie);
                sk.SetBonePoseRotation(ballen[s], ziele[s].Bild.Zehen.Slerp(flach[s].Zehen, ziele[s].Flach));
            }
            var t = (double)j * plan.Dauer / bilder;
            for (var n = 0; n < spuren.Count; n++)
            {
                var (_, k, typ) = spuren[n];
                if (typ == Animation.TrackType.Rotation3D) clip.RotationTrackInsertKey(n, t, sk.GetBonePoseRotation(k));
                if (typ == Animation.TrackType.Position3D) clip.PositionTrackInsertKey(n, t, sk.GetBonePosePosition(k));
                if (typ == Animation.TrackType.Scale3D) clip.ScaleTrackInsertKey(n, t, sk.GetBonePoseScale(k));
            }
            yield return "Hinkclip";
        }
        for (var i = 0; i < vorher.Length; i++) sk.SetBonePose(i, vorher[i]);
        aus.Wert = clip;
    }

    /// <summary>
    /// Misst am fertigen Clip (240 Zeitpunkte, zwischen den Bildern interpoliert), wie weit der belastete Ballen auf dem Pflaster wandert und
    /// wie hoch er steht. Nur für die Entwicklerprobe (Log).
    /// </summary>
    internal static string HinkenMessen(Skeleton3D sk, Animation clip, int art, int gang, bool links, float mass)
    {
        var aus = new Ergebnis<string>();
        HinkenMessenSchritte(sk, clip, art, gang, links, mass, aus).Durchlaufen();
        return aus.Wert;
    }

    internal static IEnumerable<string> HinkenMessenSchritte(Skeleton3D sk, Animation clip, int art, int gang, bool links, float mass, Ergebnis<string> aus)
    {
        var arbeit = sk.FindBone("Hips") >= 0;
        var plan = Hinkgang.Aus(PassantenGang.Profil(art, gang));
        var vorher = Enumerable.Range(0, sk.GetBoneCount()).Select(sk.GetBonePose).ToArray();
        int[] ballen = [sk.FindBone(arbeit ? "LeftToes" : "ball_l"), sk.FindBone(arbeit ? "RightToes" : "ball_r")];
        var orte = new[] { new List<Vector3>(), new List<Vector3>() };
        sk.ResetBonePoses();
        for (var j = 0; j < 240; j++)
        {
            var t = (j + .37) / 240; // absichtlich zwischen den Bildern
            for (var i = 0; i < clip.GetTrackCount(); i++)
            {
                var k = sk.FindBone(clip.TrackGetPath(i).GetConcatenatedSubNames());
                if (clip.TrackGetType(i) == Animation.TrackType.Rotation3D) sk.SetBonePoseRotation(k, clip.RotationTrackInterpolate(i, t * clip.Length));
                if (clip.TrackGetType(i) == Animation.TrackType.Position3D) sk.SetBonePosePosition(k, clip.PositionTrackInterpolate(i, t * clip.Length));
            }
            for (var s = 0; s < 2; s++)
            {
                var lahm = s == (links ? 0 : 1);
                var p = (float)t + (links ? 0 : Hinkgang.AufsatzGesund);
                var u = Hinkgang.Eigenphase(p, lahm);
                if (u < .12f || u > Hinkgang.Last(lahm) - .01f) continue;
                orte[s].Add(sk.GetBoneGlobalPose(ballen[s]).Origin + new Vector3(0, 0, plan.Schrittpaar * mass * u));
            }
            if (j % 10 == 9) yield return "Hinkmessung";
        }
        for (var i = 0; i < vorher.Length; i++) sk.SetBonePose(i, vorher[i]);
        static float Spanne(List<Vector3> o) => o.SelectMany(a => o.Select(b => new Vector2(a.X - b.X, a.Z - b.Z).Length())).Max() * 1000;
        static float Hoehe(List<Vector3> o) => (o.Max(a => a.Y) - o.Min(a => a.Y)) * 1000;
        aus.Wert = System.FormattableString.Invariant($"Ballen unter Last links {Spanne(orte[0]):0.00} mm, rechts {Spanne(orte[1]):0.00} mm; Höhe {Hoehe(orte[0]):0.00} / {Hoehe(orte[1]):0.00} mm; Tempo {plan.Tempo:0.0000} m/s, gesund {PassantenGang.Profil(art, gang).Tempo:0.0000} m/s");
    }
}
