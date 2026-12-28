using System.Numerics;

namespace Reichsgilde;

/// <summary>
/// Der Arm eines Fackelträgers (HA-12): Der Unterarm ist angewinkelt, die Faust umschließt den Stiel. Oberarm, Unterarm und Hand haben feste Richtungen
/// im Raum des Skeletts (Y oben, Z vorn, rechte Hand bei −X); sie gelten für alle Körper und für Gang und Stand, die Schulter geht mit dem Clip mit.
/// Dieselbe Rechnung stellt den Nahkörper, die gebackene Fernfassung und die Fackel. Ohne Godot, damit Tests sie an den Körperdateien prüfen (FackelhaltungTests.cs).
/// </summary>
public static class Fackelhaltung
{
    public static readonly Vector3 Oberarm = Vector3.Normalize(new(-0.42f, -1, 0.12f)), Unterarm = Vector3.Normalize(new(-0.5f, 0.3f, 1)), Stiel = Vector3.Normalize(new(-0.3f, 1, 0.12f));
    /// <summary>Griffachse der Haltung „Stab 40 mm“ zum Daumen hin, im Raum der rechten Hand (x außen, y zu den Fingern).</summary>
    public static readonly Vector3 Griffachse = Vector3.Normalize(new(0, 0.14f, 1));
    /// <summary>Mitte des Stabs im selben Raum; 1 = Handgelenk bis Knöchel des Mittelfingers.</summary>
    public static readonly Vector3 Stabmitte = new(-0.49f, 0.79f, -0.11f);
    /// <summary>So weit unter dem Nullpunkt der Fackel (Mitte des Stiels) greift die Hand.</summary>
    public const float Tiefer = 0.18f;
    /// <summary>Zeit (s), in der der Arm sich hebt oder senkt.</summary>
    public const float Hebezeit = 0.6f;

    public readonly record struct Arm(Quaternion Ober, Quaternion Unter, Quaternion Hand);

    /// <summary>Drehungen der drei Knochen im Raum des Skeletts, aus ihren Drehungen und Orten in der Ruhelage; <paramref name="rechtslage"/> dreht vom Handknochen zur Hand (Handgriff.Rechtslage).</summary>
    public static Arm Rechnen(Quaternion ober, Quaternion unter, Quaternion hand, Quaternion rechtslage, Vector3 schulter, Vector3 ellbogen, Vector3 gelenk)
    {
        var heben = Bogen(Vector3.Normalize(ellbogen - schulter), Oberarm);
        var beugen = Bogen(Vector3.Transform(Vector3.Normalize(gelenk - ellbogen), heben), Unterarm) * heben;
        // Zum Daumen dreht sich der ganze Unterarm (Elle und Speiche), nur den Rest macht das Handgelenk
        var achse = Vector3.Transform(Griffachse, beugen * hand * rechtslage);
        var (a, b) = (achse - Vector3.Dot(achse, Unterarm) * Unterarm, Stiel - Vector3.Dot(Stiel, Unterarm) * Unterarm);
        float winkel = MathF.Atan2(Vector3.Dot(Vector3.Cross(a, b), Unterarm), Vector3.Dot(a, b));
        var drehen = Quaternion.CreateFromAxisAngle(Unterarm, winkel) * beugen;
        var greifen = Bogen(Vector3.Transform(Griffachse, drehen * hand * rechtslage), Stiel) * drehen;
        return new(Quaternion.Normalize(heben * ober), Quaternion.Normalize(drehen * unter), Quaternion.Normalize(greifen * hand));
    }

    /// <summary>Kürzeste Drehung von einer Richtung in die andere.</summary>
    private static Quaternion Bogen(Vector3 von, Vector3 nach) => Quaternion.Normalize(new Quaternion(Vector3.Cross(von, nach), 1 + Vector3.Dot(von, nach)));
}
