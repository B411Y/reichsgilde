using Godot;

namespace Reichsgilde;

/// <summary>
/// Der Griff der rechten Hand im Raum des Skeletts: wo der Bügel in den Fingern liegt, wohin der Unterarm zeigt, wohin die Griffachse der Faust zeigt
/// (zum Daumen; null am Arbeitsmodell) und wo die Mitte eines Stiels in der Faust liegt.
/// </summary>
internal readonly record struct Handgriff(Vector3 Ort, Vector3 Arm, Vector3 Quer, Vector3 Mitte)
{
    internal static Handgriff Jetzt(Skeleton3D sk, float abstand)
    {
        var (arm, hand, finger) = Knochen(sk);
        return finger < 0 ? AmArm(sk.GetBoneGlobalPose(arm), abstand) : InHand(sk.GetBoneGlobalPose(arm), sk.GetBoneGlobalPose(hand), sk.GetBoneGlobalPose(finger), Rechtslage(sk));
    }

    /// <summary>
    /// Drehung vom rechten Handknochen zur rechten Hand. Die rechte Hand ist das Spiegelbild der linken, der Knochen hand_r steht bei Zwergen
    /// und Halblingen aber bis 11 Grad daneben. Alles, was an der Hand misst oder hängt, rechnet darum mit hand_r mal dieser Drehung.
    /// </summary>
    internal static Quaternion Rechtslage(Skeleton3D sk)
    {
        Quaternion Ruhe(string name) => sk.GetBoneGlobalRest(sk.FindBone(name)).Basis.Orthonormalized().GetRotationQuaternion();
        var l = Ruhe("hand_l");
        return (Ruhe("hand_r").Inverse() * new Quaternion(l.X, -l.Y, -l.Z, l.W)).Normalized();
    }

    // Im Raum der rechten Hand (x außen, y zu den Fingern, z zum Daumen), 1 = Handgelenk bis Knöchel des Mittelfingers. Alle Völker haben
    // dieselbe Handform, darum genügt ein Satz Werte. Buegel und Achse gehören zur geprüften Haltung „Stab 40 mm“ (tools/modelle/haende/haltungen.py):
    // Mitte des Stabs, dazu sein Radius zu den Fingern hin, denn der dünne Bügel hängt unten in den gekrümmten Fingern.
    private static readonly Vector3 Buegel = new(-0.49f, 1.0f, -0.11f), Achse = Godots(Fackelhaltung.Griffachse), Stabmitte = Godots(Fackelhaltung.Stabmitte);
    private static Vector3 Godots(System.Numerics.Vector3 v) => new(v.X, v.Y, v.Z);
    private const float Buegeldicke = 0.006f;

    internal static (int Arm, int Hand, int Finger) Knochen(Skeleton3D sk) => Traglichtregel.Griffknochen(name => sk.FindBone(name));

    internal static Handgriff AmArm(Transform3D arm, float abstand)
    {
        var ort = arm * new Vector3(0, abstand, 0);
        return new(ort, arm.Basis.Y.Normalized(), Vector3.Zero, ort);
    }

    internal static Handgriff InHand(Transform3D arm, Transform3D hand, Transform3D finger, Quaternion rechtslage)
    {
        hand *= new Transform3D(new Basis(rechtslage), Vector3.Zero);
        float laenge = (hand.AffineInverse() * finger.Origin).Y;
        var ort = hand * (Buegel * laenge - new Vector3(0, Buegeldicke, 0));
        return new(ort, (ort - arm.Origin).Normalized(), (hand.Basis * Achse).Normalized(), hand * (Stabmitte * laenge));
    }

    internal Handgriff Mischen(Handgriff b, float t) => new(Ort.Lerp(b.Ort, t), Arm.Lerp(b.Arm, t).Normalized(), Quer.Lerp(b.Quer, t).Normalized(), Mitte.Lerp(b.Mitte, t));
}

/// <summary>
/// Der Handgriff über eine ganze Schleife, aus den Spuren des Clips gerechnet. Die gebackenen Fassungen haben kein Skelett; ihre Laterne
/// findet die Hand hier. Kein Teil der Ablage, darum bleiben die Dateien der Stadtkleidung gültig.
/// </summary>
internal sealed class Handbahn
{
    private const int Stellen = 32;
    private readonly Handgriff[] _griffe = new Handgriff[Stellen], _hoch = new Handgriff[Stellen]; // hoch: mit der Fackel
    private readonly Handgriff? _stand, _standHoch;

    /// <param name="stand">Standhaltung aller Knochen (Stadtkörper), sonst null.</param>
    /// <param name="armwinkel">So viel Grad hält die Stadtkleidung den Arm zusätzlich vom Körper ab (KleiderTraeger.Armfreiheit).</param>
    internal Handbahn(Skeleton3D sk, Animation clip, float abstand, Transform3D[]? stand = null, float armwinkel = 0)
    {
        var (arm, hand, finger) = Handgriff.Knochen(sk);
        int oberarm = sk.GetBoneParent(arm);
        var fackelarm = Fackelarm.Fuer(sk);
        var rechtslage = fackelarm is null ? Quaternion.Identity : Handgriff.Rechtslage(sk);
        var abspreizen = new Basis(Vector3.Back, -Mathf.DegToRad(armwinkel));
        var spuren = new Dictionary<(int, Animation.TrackType), int>();
        for (int i = 0; i < clip.GetTrackCount(); i++)
            spuren[(sk.FindBone(clip.TrackGetPath(i).GetConcatenatedSubNames()), clip.TrackGetType(i))] = i;
        for (int i = 0; i < Stellen; i++)
        {
            double zeit = clip.Length * i / Stellen;
            (_griffe[i], _hoch[i]) = Griff(k => Pose(k, zeit));
        }
        if (stand is not null) (_stand, _standHoch) = Griff(k => stand[k]);

        (Handgriff, Handgriff) Griff(Func<int, Transform3D> pose)
        {
            Transform3D Gesamt(int k)
            {
                var lage = sk.GetBoneParent(k) is >= 0 and var eltern ? Gesamt(eltern) * pose(k) : pose(k);
                return k == oberarm ? new Transform3D(abspreizen * lage.Basis, lage.Origin) : lage;
            }
            if (fackelarm is null) return Handgriff.AmArm(Gesamt(arm), abstand) is var amArm ? (amArm, amArm) : default;
            return (Handgriff.InHand(Gesamt(arm), Gesamt(hand), Gesamt(finger), rechtslage), fackelarm.Griff(Gesamt(oberarm), pose(arm), pose(hand), pose(finger)));
        }

        Transform3D Pose(int k, double zeit)
        {
            var ruhe = sk.GetBoneRest(k);
            var dreh = spuren.TryGetValue((k, Animation.TrackType.Rotation3D), out int r) ? clip.RotationTrackInterpolate(r, zeit) : ruhe.Basis.GetRotationQuaternion();
            var ort = spuren.TryGetValue((k, Animation.TrackType.Position3D), out int p) ? clip.PositionTrackInterpolate(p, zeit) : ruhe.Origin;
            var mass = spuren.TryGetValue((k, Animation.TrackType.Scale3D), out int s) ? clip.ScaleTrackInterpolate(s, zeit) : ruhe.Basis.Scale;
            return new Transform3D(new Basis(dreh).ScaledLocal(mass), ort);
        }
    }

    /// <summary>Der Griff an der Stelle <paramref name="anteil"/> der Schleife (0 bis 1), im Übergang zum Stand gemischt wie der Körper. <paramref name="fackel"/>: wie weit der Arm mit der Fackel gehoben ist.</summary>
    internal Handgriff Bei(double anteil, float ganganteil = 1, float fackel = 0)
    {
        if (fackel > 0) return Aus(_griffe, _stand).Mischen(Aus(_hoch, _standHoch), fackel);
        return Aus(_griffe, _stand);

        Handgriff Aus(Handgriff[] griffe, Handgriff? ruhe)
        {
            float stelle = (float)((anteil % 1 + 1) % 1 * Stellen);
            int i = (int)stelle;
            var gang = griffe[i % Stellen].Mischen(griffe[(i + 1) % Stellen], stelle - i);
            return ruhe is { } stand ? stand.Mischen(gang, Math.Clamp(ganganteil, 0f, 1f)) : gang;
        }
    }
}
