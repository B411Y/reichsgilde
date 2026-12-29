using Godot;
using N = System.Numerics;

namespace Reichsgilde;

/// <summary>Stellt die Fackelhaltung (<see cref="Fackelhaltung"/>) an einem Skelett ein: am Nahkörper, beim Backen der Fernfassung und für die Lage der Fackel.</summary>
internal sealed class Fackelarm
{
    /// <summary>Haltung der Finger um Stiel und Bügel (haende.json).</summary>
    internal const string Griffhaltung = "Stab 40 mm";
    private readonly int _schluesselbein, _ober, _unter, _hand;
    private readonly Quaternion _oberGesamt, _unterGesamt, _handGesamt, _unterLokal, _handLokal, _rechtslage;

    /// <summary>Null bei einem Skelett ohne Hände (Arbeitsmodell).</summary>
    internal static Fackelarm? Fuer(Skeleton3D sk) => Handgriff.Knochen(sk).Finger < 0 ? null : new(sk);

    private Fackelarm(Skeleton3D sk)
    {
        (_unter, _hand, _) = Handgriff.Knochen(sk);
        _ober = sk.GetBoneParent(_unter);
        _schluesselbein = sk.GetBoneParent(_ober);
        var (o, u, h) = (sk.GetBoneGlobalRest(_ober), sk.GetBoneGlobalRest(_unter), sk.GetBoneGlobalRest(_hand));
        _rechtslage = Handgriff.Rechtslage(sk);
        var arm = Fackelhaltung.Rechnen(Dreh(o), Dreh(u), Dreh(h), new(_rechtslage.X, _rechtslage.Y, _rechtslage.Z, _rechtslage.W), Ort(o), Ort(u), Ort(h));
        (_oberGesamt, _unterGesamt, _handGesamt) = (Zurueck(arm.Ober), Zurueck(arm.Unter), Zurueck(arm.Hand));
        (_unterLokal, _handLokal) = (_oberGesamt.Inverse() * _unterGesamt, _unterGesamt.Inverse() * _handGesamt);

        static N.Quaternion Dreh(Transform3D t) => t.Basis.Orthonormalized().GetRotationQuaternion() is var q ? new(q.X, q.Y, q.Z, q.W) : default;
        static N.Vector3 Ort(Transform3D t) => new(t.Origin.X, t.Origin.Y, t.Origin.Z);
        static Quaternion Zurueck(N.Quaternion q) => new Quaternion(q.X, q.Y, q.Z, q.W).Normalized();
    }

    /// <summary>Nach dem Clip und der Kleidung: hebt den rechten Arm um diesen Anteil (0 bis 1). Gibt die Drehungen davor zurück.</summary>
    internal (Quaternion Ober, Quaternion Unter, Quaternion Hand) Stellen(Skeleton3D sk, float anteil)
    {
        var vorher = (sk.GetBonePoseRotation(_ober), sk.GetBonePoseRotation(_unter), sk.GetBonePoseRotation(_hand));
        var ober = sk.GetBoneGlobalPose(_schluesselbein).Basis.Orthonormalized().GetRotationQuaternion().Inverse() * _oberGesamt;
        Setzen(sk, (vorher.Item1.Normalized().Slerp(ober.Normalized(), anteil), vorher.Item2.Normalized().Slerp(_unterLokal, anteil), vorher.Item3.Normalized().Slerp(_handLokal, anteil)));
        return vorher;
    }

    internal void Setzen(Skeleton3D sk, (Quaternion Ober, Quaternion Unter, Quaternion Hand) drehungen)
    {
        sk.SetBonePoseRotation(_ober, drehungen.Ober);
        sk.SetBonePoseRotation(_unter, drehungen.Unter);
        sk.SetBonePoseRotation(_hand, drehungen.Hand);
    }

    /// <summary>Der Griff bei ganz gehobenem Arm, ohne Skelett: aus der Lage des Oberarms und den Lagen der drei Knochen darunter zu ihren Eltern.</summary>
    internal Handgriff Griff(Transform3D oberarm, Transform3D unterarm, Transform3D hand, Transform3D finger)
    {
        var o = new Transform3D(new Basis(_oberGesamt).ScaledLocal(oberarm.Basis.Scale), oberarm.Origin);
        var u = new Transform3D(new Basis(_unterGesamt).ScaledLocal(o.Basis.Scale * unterarm.Basis.Scale), o * unterarm.Origin);
        var h = new Transform3D(new Basis(_handGesamt).ScaledLocal(u.Basis.Scale * hand.Basis.Scale), u * hand.Origin);
        return Handgriff.InHand(u, h, h * finger, _rechtslage);
    }
}
