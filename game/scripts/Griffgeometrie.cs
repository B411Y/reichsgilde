using System.Numerics;

namespace Reichsgilde;

/// <summary>Alle Punkte in Stadtmetern, alle Drehungen ohne Maßstab. Dieselbe Rechnung
/// läuft im Spiel und im Bildzeitprüfer ohne Godot. Jeder Aufruf beginnt beim Clip.</summary>
internal static class Griffgeometrie
{
    internal static Quaternion Einheit(Quaternion q) =>
        q.LengthSquared() is > 1e-12f and < float.PositiveInfinity ? Quaternion.Normalize(q) : Quaternion.Identity;

    private static Vector3 Richtung(Vector3 v, Vector3 ersatz) =>
        v.LengthSquared() is > 1e-12f and < float.PositiveInfinity ? Vector3.Normalize(v) : ersatz;

    private static Vector3 Quer(Vector3 achse, Vector3 pol)
    {
        var v = Vector3.Cross(achse, Vector3.Cross(pol, achse));
        if (v.LengthSquared() < 1e-8f)
            v = Vector3.Cross(achse, MathF.Abs(achse.Y) < 0.8f ? Vector3.UnitY : Vector3.UnitX);
        return Vector3.Normalize(v);
    }

    // Beim Sampeln zwischen zwei Schlüsseln können die drei Skalen unterschiedlich
    // sein. Vor jeder Drehung neu rechtwinklig aufbauen, auch bei fast parallelen Achsen.
    internal static Quaternion Rahmen(Vector3 x, Vector3 y)
    {
        x = Richtung(x, Vector3.UnitX);
        var z = Vector3.Normalize(Vector3.Cross(x, Quer(x, y)));
        y = Vector3.Cross(z, x);
        return Einheit(Quaternion.CreateFromRotationMatrix(new Matrix4x4(
            x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1)));
    }

    // Der übliche Kurzweg (Kreuzprodukt, 1 + Skalarprodukt) verliert bei knapp
    // 180 Grad Genauigkeit. Dort die halbe Drehung aus der Gegenrichtung bestimmen.
    internal static Quaternion Ausrichten(Vector3 von, Vector3 nach)
    {
        var a = Richtung(von, Vector3.UnitY);
        var b = Richtung(nach, a);
        var d = Vector3.Dot(a, b);
        if (d >= -0.95f) return Einheit(new Quaternion(Vector3.Cross(a, b), 1 + d));
        // Erst die kleine Differenz bilden. Sonst bleibt beim Subtrahieren der
        // Produkte im Kreuzprodukt eine merkliche Komponente längs des Arms.
        var c = Vector3.Cross(a, a + b);
        var s = c.Length();
        if (s < 1e-7f) return Einheit(new Quaternion(Quer(a, Vector3.UnitZ), 0));
        return Einheit(new Quaternion(c / s * (1 - d), s));
    }

    internal static Quaternion Lokal(Quaternion eltern, Quaternion welt) =>
        Einheit(Quaternion.Conjugate(Einheit(eltern)) * Einheit(welt));

    // Im Griffraum liegt der Bügel auf X. Die vier Grundglieder laufen ohne
    // seitliche Spreizung bis vor die Stange. Ab dort schließt sich jeder Finger
    // entlang der Tangente seines eigenen Kontaktkreises um den Bügel.
    internal static (Vector3 Grund, Vector3 Ende) Beugen(Vector3 von, float laenge, float radius)
    {
        var y = Math.Clamp((radius + 0.003f - von.Y) / MathF.Max(0.001f, laenge), -0.18f, 0.65f);
        var grund = new Vector3(0, y, MathF.Sqrt(1 - y * y));
        var p = von + grund * laenge;
        var r = MathF.Sqrt(p.Y * p.Y + p.Z * p.Z);
        var winkel = MathF.Atan2(p.Z, p.Y) + MathF.Acos(radius / MathF.Max(radius, r));
        winkel = Math.Clamp(winkel, 0.38f, 1.52f);
        return (grund, new Vector3(0, -MathF.Sin(winkel), MathF.Cos(winkel)));
    }

    // Die Reichweite gilt für das Handgelenk. Mit Hand- und Bügelversatz
    // verschiebt sich die Kugel so, dass sie die erlaubten Bügelmitten beschreibt.
    internal readonly record struct Bereich(Vector3 Mitte, float Radius)
    {
        internal Vector3 Begrenzen(Vector3 ziel)
        {
            var v = ziel - Mitte;
            return v.LengthSquared() <= Radius * Radius ? ziel : Mitte + Vector3.Normalize(v) * Radius;
        }

        internal bool Enthaelt(Vector3 p) => Vector3.DistanceSquared(p, Mitte) <= Radius * Radius;
    }

    internal static Vector3 Gemeinsam(Vector3 wunsch, Bereich a, Bereich b)
    {
        var p = a.Begrenzen(wunsch);
        if (b.Enthaelt(p)) return p;
        p = b.Begrenzen(wunsch);
        if (a.Enthaelt(p)) return p;
        var v = b.Mitte - a.Mitte;
        var d = v.Length();
        if (d <= MathF.Abs(a.Radius - b.Radius) + 1e-6f)
            return (a.Radius < b.Radius ? a : b).Begrenzen(wunsch);
        var achse = v / d;
        if (d >= a.Radius + b.Radius) return a.Mitte + achse * a.Radius;
        // Beide Grenzen sind aktiv. Nächster Punkt auf dem Schnittkreis.
        var x = (d * d + a.Radius * a.Radius - b.Radius * b.Radius) / (2 * d);
        var mitte = a.Mitte + achse * x;
        var r = MathF.Sqrt(MathF.Max(0, a.Radius * a.Radius - x * x));
        return mitte + Quer(achse, wunsch - mitte) * r;
    }

    internal readonly record struct Arm(Quaternion Oben, Quaternion Unten, Quaternion Hand);

    internal static Arm Loesen(Vector3 schulter, Vector3 beuge, Vector3 hand, Vector3 ziel, Vector3 pol,
        Quaternion eltern, Quaternion oben, Quaternion unten, Quaternion faust)
    {
        var a = Vector3.Distance(schulter, beuge);
        var b = Vector3.Distance(beuge, hand);
        var v = ziel - schulter;
        var achse = Richtung(v, -Vector3.UnitY);
        var laenge = Math.Clamp(v.Length(), MathF.Abs(a - b) + 0.0001f, a + b - 0.0001f);
        var x = (a * a + laenge * laenge - b * b) / (2 * laenge);
        var arm = achse * x + Quer(achse, pol) * MathF.Sqrt(MathF.Max(0, a * a - x * x));
        var oberarm = Einheit(Ausrichten(beuge - schulter, arm) * oben);
        var unterarm = Einheit(Ausrichten(hand - beuge, achse * laenge - arm) * unten);
        return new(Lokal(eltern, oberarm), Lokal(oberarm, unterarm), Lokal(unterarm, faust));
    }
}
