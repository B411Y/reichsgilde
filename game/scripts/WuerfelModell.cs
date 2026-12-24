using System.Numerics;

namespace Reichsgilde;

/// <summary>Wie eine Wurfbahn endet. <see cref="Fehler"/> (durch das Brett, außerhalb, nicht zur Ruhe gekommen) wird nie gezeigt, sondern verworfen und gezählt.</summary>
public enum Wurflage { Gueltig, Schraeg, Gestapelt, Fehler }

/// <summary>
/// Die Rechenregeln der Würfelbühne ohne Godot (Tests: <c>WuerfelModellTests.cs</c>): welche Augen wohin zeigen, welche der 24 Drehungen die
/// ausgelosten Augen nach oben bringt, wann ein Wurf gilt und welche Bahn des Vorrats am besten zur Handbewegung passt.
/// Längen in Bühneneinheiten: 1 Einheit = 10 cm in echt (zehnfach vergrößert, weil sehr kleine Körper der Physik schwerfallen; die Schwerkraft wächst mit).
/// </summary>
public static class WuerfelModell
{
    /// <summary>Bühneneinheiten je Meter der Modelle.</summary>
    public const float Massstab = 10f;

    // ── ALLE Maße der Bühne stehen hier (Physik, Platzhalter, Kamera und Becherführung rechnen damit) ──

    /// <summary>Würfelkante 16 mm.</summary>
    public const float Kante = 0.16f;

    /// <summary>Brett: Spielfläche innen 300 × 215 mm (Nutzer 23.12.2026, WU-13: kleiner, damit die Augen gut zu lesen sind; vorher 480 × 340), Rand 35 mm über der
    /// Spielfläche und 24 mm breit, Spielfläche 22 mm über dem Tisch. Außen also 348 × 263 × 57 mm.</summary>
    public const float BrettBreite = 3.0f, BrettTiefe = 2.15f, RandHoehe = 0.35f, RandBreite = 0.24f, TischTiefe = 0.22f;

    /// <summary>Becher: 85 mm hoch, Öffnung 70 mm, unten innen 54 mm, Boden 5 mm dick, am Wulst außen 80 mm. Innen oben rechnet das Klappern mit 65 mm, damit kein Würfel durch das Leder ragt.</summary>
    public const float BecherHoehe = 0.85f, BecherBoden = 0.05f, BecherInnenUnten = 0.27f, BecherInnenOben = 0.325f, BecherAussen = 0.4f;

    public const float Schwerkraft = 98.1f;
    public const int SchritteJeSekunde = 240;
    public const float Hoechstdauer = 5f, Ruhezeit = 0.35f, RuheTempo = 0.1f, RuheDrehung = 0.15f, HoechstNeigungGrad = 5f;

    /// <summary>
    /// DIE EINE Stelle für die Augenlage des Würfelmodells: in welche Achsrichtung (Godot, Y oben) die Augen 1 bis 6 zeigen. Gegenseiten ergeben 7.
    /// Kommt <c>wuerfel.glb</c>, hier die mitgelieferte Liste eintragen; der Platzhalter aus Code richtet sich nach derselben Tabelle.
    /// </summary>
    private static readonly Vector3[] Achsen =
    {
        new(0, 1, 0),  // 1
        new(0, 0, 1),  // 2
        new(1, 0, 0),  // 3
        new(-1, 0, 0), // 4
        new(0, 0, -1), // 5
        new(0, -1, 0), // 6
    };

    public static Vector3 Achse(int augen) => Achsen[augen - 1];

    /// <summary>Welche Augen ein Würfelmodell in dieser Drehung oben zeigt.</summary>
    public static int Oben(Quaternion drehung) => Enumerable.Range(1, 6).MaxBy(a => Vector3.Transform(Achse(a), drehung).Y);

    /// <summary>Um wie viel Grad die oberste Fläche von der Waagerechten abweicht.</summary>
    public static float NeigungGrad(Quaternion drehung) =>
        MathF.Acos(Math.Clamp(Enumerable.Range(1, 6).Max(a => Vector3.Transform(Achse(a), drehung).Y), -1f, 1f)) * 180f / MathF.PI;

    /// <summary>
    /// Die Drehung des Modells im Stoßkörper, mit der am Ende der Bahn <paramref name="augen"/> oben liegen. Der Stoßkörper ist ein vollkommen gleichmäßiger
    /// Würfel, darum passt jede der 24 Drehungen zur selben Bahn; vier zeigen dieselben Augen (<paramref name="viertel"/> 0 bis 3). Gezeigt wird
    /// <c>Körperdrehung · Ergebnis</c> – vom ersten Bild an, nie unterwegs gewechselt.
    /// </summary>
    public static Quaternion Startdrehung(Quaternion ende, int augen, int viertel)
    {
        var hoch = Vector3.Transform(Vector3.UnitY, Quaternion.Conjugate(ende)); // oben, vom Körper aus gesehen
        var ziel = Achsen.MaxBy(a => Vector3.Dot(a, hoch));
        var von = Achse(augen);
        var gleich = Vector3.Dot(von, ziel);
        var kippen = gleich > 0.5f ? Quaternion.Identity
            : gleich < -0.5f ? Quaternion.CreateFromAxisAngle(MathF.Abs(von.X) > 0.5f ? Vector3.UnitY : Vector3.UnitX, MathF.PI)
            : Quaternion.CreateFromAxisAngle(Vector3.Cross(von, ziel), MathF.PI / 2);
        return Quaternion.Normalize(Quaternion.CreateFromAxisAngle(ziel, viertel * MathF.PI / 2) * kippen);
    }

    /// <summary>Liegt ein Würfel innerhalb des Bretts (nie darunter, nie hinter dem Rand)?</summary>
    public static bool ImBrett(Vector3 ort) =>
        ort.Y > Kante * 0.35f && MathF.Abs(ort.X) < BrettBreite / 2 - Kante * 0.35f && MathF.Abs(ort.Z) < BrettTiefe / 2 - Kante * 0.35f;

    /// <summary>Gilt der Wurf? Beide Würfel müssen flach und unmittelbar auf dem Brett liegen.</summary>
    public static Wurflage Beurteilen(IReadOnlyList<(Vector3 Ort, Quaternion Drehung)> ende, bool ruhig)
    {
        if (!ruhig || ende.Any(w => !ImBrett(w.Ort))) return Wurflage.Fehler;
        if (ende.Any(w => NeigungGrad(w.Drehung) > HoechstNeigungGrad)) return Wurflage.Schraeg;
        return ende.Any(w => w.Ort.Y > Kante * 0.6f) ? Wurflage.Gestapelt : Wurflage.Gueltig;
    }

    /// <summary>Womit ein Wurf beginnt: Stelle vor dem Brett, Winkel zur Tiefe (Bogenmaß, rechts positiv), Stärke 0 bis 1.</summary>
    public readonly record struct Ansatz(float X, float Winkel, float Staerke);

    /// <summary>Die Bahn, die der Handbewegung am nächsten kommt. Gültig oder nicht spielt hier keine Rolle – die Auswahl bekommt es gar nicht zu sehen.</summary>
    public static int Waehlen(IReadOnlyList<Ansatz> vorrat, Ansatz hand)
    {
        var (beste, abstand) = (-1, float.MaxValue);
        for (var i = 0; i < vorrat.Count; i++)
        {
            var (x, w, s) = ((vorrat[i].X - hand.X) / (BrettBreite * 0.31f), (vorrat[i].Winkel - hand.Winkel) / 0.5f, vorrat[i].Staerke - hand.Staerke);
            var a = x * x + 2 * w * w + 1.5f * s * s;
            if (a < abstand) (beste, abstand) = (i, a);
        }
        return beste;
    }

    /// <summary>Hält den Winkel so, dass der Wurf von dieser Stelle aus auf das Brett zielt und nicht gleich an die Seitenwand.</summary>
    public static float WinkelBegrenzen(float x, float winkel)
    {
        const float tiefe = BrettTiefe * 0.76f, breite = BrettBreite / 2 - 0.3f;
        return Math.Clamp(winkel, MathF.Atan((-breite - x) / tiefe), MathF.Atan((breite - x) / tiefe));
    }

    /// <summary>
    /// Wie weit die Kamera mindestens vom Blickpunkt weg sein muss, damit alle Punkte im Bild liegen. Punkte in Achsen der Kamera, vom Blickpunkt aus (Z zur Kamera hin);
    /// <paramref name="halbBreit"/> und <paramref name="halbHoch"/>: Tangens des halben Bildwinkels; <paramref name="anteil"/>: bis zu welchem Teil des halben Bildes (1 = Bildrand).
    /// </summary>
    public static float AbstandFuer(IEnumerable<Vector3> punkte, float halbBreit, float halbHoch, float anteil) =>
        punkte.Max(p => p.Z + MathF.Max(MathF.Abs(p.X) / (halbBreit * anteil), MathF.Abs(p.Y) / (halbHoch * anteil)));
}
