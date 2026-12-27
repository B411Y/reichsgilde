using Godot;

namespace Reichsgilde;

/// <summary>Der Griff der rechten Hand im Raum des Skeletts: wo der Bügel sitzt und wohin der Unterarm zeigt.</summary>
internal readonly record struct Handgriff(Vector3 Ort, Vector3 Arm)
{
    /// <summary>Der Griff des Skeletts in seiner jetzigen Haltung. Am Arbeitsmodell gibt <paramref name="abstand"/> die Handmitte ab dem Ellbogen an, am Stadtkörper sitzt der Bügel in den Fingern.</summary>
    internal static Handgriff Jetzt(Skeleton3D sk, float abstand)
    {
        var (arm, finger) = Knochen(sk);
        return finger < 0 ? AmArm(sk.GetBoneGlobalPose(arm), abstand) : InHand(sk.GetBoneGlobalPose(arm), sk.GetBoneGlobalPose(sk.FindBone(Hand)), sk.GetBoneGlobalPose(finger));
    }

    private static readonly string[] Arbeitsarme = { "Unterarm_R", "RightLowerArm" }; // altes Rig, Passanten-Skelett (Baukasten)

    // Im Raum des Handknochens, 1 = Länge bis zum Mittelfinger. Zwerge und Halblinge halten den Bügel etwas weiter vorn, sonst streift der Stiel den Rock mehr
    private static readonly Vector3 Gross = new(-0.09f, 1, 0.045f), Klein = new(-0.03f, 1, 0.15f);
    internal const string Hand = "hand_r";

    internal static (int Arm, int Finger) Knochen(Skeleton3D sk)
    {
        foreach (var name in Arbeitsarme)
            if (sk.FindBone(name) is >= 0 and var arm) return (arm, -1);
        return (sk.FindBone("lowerarm_r"), sk.FindBone("middle_02_r"));
    }

    internal static Handgriff AmArm(Transform3D arm, float abstand) => new(arm * new Vector3(0, abstand, 0), arm.Basis.Y.Normalized());
    /// <summary>Der Bügel hängt außen an der Hand, so weit vorn wie der Mittelfinger. Direkt am Fingerknochen stäche der Fackelstiel durch die Finger bis in den Rock.</summary>
    internal static Handgriff InHand(Transform3D arm, Transform3D hand, Transform3D finger)
    {
        float laenge = (hand.AffineInverse() * finger.Origin).Y, unterarm = (hand.AffineInverse() * arm.Origin).Length();
        var ort = hand * ((laenge > 0.75f * unterarm ? Klein : Gross) * laenge); // Hand zu Unterarm: Menschen und Elben 0,62, Zwerge und Halblinge ab 0,86
        return new(ort, (ort - arm.Origin).Normalized());
    }

    internal Handgriff Mischen(Handgriff b, float t) => new(Ort.Lerp(b.Ort, t), Arm.Lerp(b.Arm, t).Normalized());
}

/// <summary>
/// Der Handgriff über eine ganze Schleife, aus den Spuren des Clips gerechnet. Die gebackenen Fassungen haben kein Skelett; ihre Laterne
/// findet die Hand hier. Kein Teil der Ablage, darum bleiben die Dateien der Stadtkleidung gültig.
/// </summary>
internal sealed class Handbahn
{
    private const int Stellen = 32;
    private readonly Handgriff[] _griffe = new Handgriff[Stellen];
    private readonly Handgriff? _stand;

    /// <param name="stand">Standhaltung aller Knochen (Stadtkörper), sonst null.</param>
    /// <param name="armwinkel">So viel Grad hält die Stadtkleidung den Arm zusätzlich vom Körper ab (KleiderTraeger.Armfreiheit).</param>
    internal Handbahn(Skeleton3D sk, Animation clip, float abstand, Transform3D[]? stand = null, float armwinkel = 0)
    {
        var (arm, finger) = Handgriff.Knochen(sk);
        int oberarm = sk.GetBoneParent(arm);
        var abspreizen = new Basis(Vector3.Back, -Mathf.DegToRad(armwinkel));
        var spuren = new Dictionary<(int, Animation.TrackType), int>();
        for (int i = 0; i < clip.GetTrackCount(); i++)
            spuren[(sk.FindBone(clip.TrackGetPath(i).GetConcatenatedSubNames()), clip.TrackGetType(i))] = i;
        for (int i = 0; i < Stellen; i++)
        {
            double zeit = clip.Length * i / Stellen;
            _griffe[i] = Griff(k => Pose(k, zeit));
        }
        if (stand is not null) _stand = Griff(k => stand[k]);

        Handgriff Griff(Func<int, Transform3D> pose)
        {
            Transform3D Gesamt(int k)
            {
                var lage = sk.GetBoneParent(k) is >= 0 and var eltern ? Gesamt(eltern) * pose(k) : pose(k);
                return k == oberarm ? new Transform3D(abspreizen * lage.Basis, lage.Origin) : lage;
            }
            return finger < 0 ? Handgriff.AmArm(Gesamt(arm), abstand) : Handgriff.InHand(Gesamt(arm), Gesamt(sk.FindBone(Handgriff.Hand)), Gesamt(finger));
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

    /// <summary>Der Griff an der Stelle <paramref name="anteil"/> der Schleife (0 bis 1), im Übergang zum Stand gemischt wie der Körper.</summary>
    internal Handgriff Bei(double anteil, float ganganteil = 1)
    {
        float stelle = (float)((anteil % 1 + 1) % 1 * Stellen);
        int i = (int)stelle;
        var gang = _griffe[i % Stellen].Mischen(_griffe[(i + 1) % Stellen], stelle - i);
        return _stand is { } stand ? stand.Mischen(gang, Math.Clamp(ganganteil, 0f, 1f)) : gang;
    }
}
