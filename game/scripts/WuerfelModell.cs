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

    /// <summary>Hier steht der Becher: rechts neben dem Brett auf dem Tisch.</summary>
    public static readonly Vector3 Becherplatz = new(BrettBreite / 2 + RandBreite + BecherAussen + 0.1f, -TischTiefe, BrettTiefe / 2 * 0.45f);

    /// <summary>Hier steht die Kerze: links hinter dem Brett, weg von Wurf und Becher. Der Leuchter (<c>kerzenleuchter.glb</c>, 584 mm bis zum Docht) steht in einem Viertel seiner
    /// Größe da, also 146 mm hoch; die Flamme ist 44 mm hoch.</summary>
    public static readonly Vector3 Kerzenplatz = new(-BrettBreite / 2 - RandBreite - 0.72f, -TischTiefe, -BrettTiefe / 2 * 0.66f);
    public const float KerzeMassstab = 0.25f, KerzeHoehe = 0.584f * Massstab * KerzeMassstab, KerzeRadius = 0.132f * Massstab * KerzeMassstab, FlammeHoehe = 0.44f, FlammeBreite = 0.062f;

    /// <summary>
    /// Der alte Stadtplan unter dem Brett (Nutzer, WU-25): 530 × 360 mm, ein wenig verdreht und nach links gerückt. Dort schaut er am weitesten hervor, im hellsten Licht; Kerze
    /// und Becher stehen mit auf ihm. Oben und unten bleibt Holz frei für Titel und Zeile. Die Falten: <see cref="Stadtplanzeichnung.FaltenSenkrecht"/>.
    /// </summary>
    public const float PlanBreite = 5.3f, PlanTiefe = 3.6f, PlanDrehungGrad = 2.5f;
    public static readonly Vector3 Planmitte = new(-0.3f, -TischTiefe + 0.004f, -0.3f);

    /// <summary>Wo eine Stelle des Plans (0 bis 1, von links oben) auf dem Tisch liegt.</summary>
    public static Vector3 PlanOrt(Vector2 stelle) =>
        Planmitte + Vector3.Transform(new Vector3((stelle.X - 0.5f) * PlanBreite, 0, (stelle.Y - 0.5f) * PlanTiefe), Quaternion.CreateFromAxisAngle(Vector3.UnitY, PlanDrehungGrad * MathF.PI / 180));

    /// <summary>Tischplatte: größer als alles, was die Kamera sieht, auch in sehr breiten Bildern (Test).</summary>
    public const float TischBreite = 32f, TischLaenge = 16f;

    /// <summary>Kamera: senkrechter Bildwinkel, Neigung des ruhigen Blicks und der nahen Fahrt; wie viel der Bildhöhe das Brett füllt, wie nah Becher und Kerze an den Bildrand dürfen.</summary>
    public const float Bildwinkel = 32f, Neigung = 62f, NeigungNah = 80f, BrettAnteil = 0.62f, RandAnteil = 0.96f;

    /// <summary>Näher geht die Kamera nicht an die Würfel; sie bleibt damit über der Flamme. Und so viel des halben Bildes dürfen die beiden Würfel dann füllen.</summary>
    public const float Nahabstand = 3.2f, NahAnteil = 0.55f;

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
    /// Wo ein Punkt der Bühne im Bild liegt: −1 bis 1, rechts und oben positiv. Die Kamera steht im Abstand <paramref name="abstand"/> vom Blickpunkt und schaut um
    /// <paramref name="neigungGrad"/> nach unten; <paramref name="verhaeltnis"/>: Bildbreite durch Bildhöhe.
    /// </summary>
    public static Vector2 ImBild(Vector3 punkt, Vector3 blick, float abstand, float neigungGrad, float verhaeltnis)
    {
        var (sin, cos) = MathF.SinCos(neigungGrad * MathF.PI / 180);
        var p = punkt - blick;
        var halb = (abstand - p.Y * sin - p.Z * cos) * MathF.Tan(Bildwinkel * MathF.PI / 360);
        return new Vector2(p.X / (halb * verhaeltnis), (p.Y * cos - p.Z * sin) / halb);
    }

    /// <summary>Die äußeren Ecken des Bretts, unten auf dem Tisch und oben am Rand.</summary>
    public static IEnumerable<Vector3> Brettecken() =>
        from x in new[] { -1, 1 } from y in new[] { -TischTiefe, RandHoehe } from z in new[] { -1, 1 } select new Vector3(x * (BrettBreite / 2 + RandBreite), y, z * (BrettTiefe / 2 + RandBreite));

    /// <summary>Was außer dem Brett immer ganz im Bild sein soll: Becher und Kerze samt Flamme.</summary>
    public static IEnumerable<Vector3> Randpunkte() => new[]
    {
        Becherplatz + new Vector3(BecherAussen, 0, 0), Becherplatz + new Vector3(BecherAussen, BecherHoehe, 0),
        Kerzenplatz + new Vector3(-KerzeRadius, 0, 0), Kerzenplatz + new Vector3(-FlammeHoehe / 3, KerzeHoehe + FlammeHoehe, 0),
    };

    /// <summary>
    /// Der ruhige Blick der Vollansicht: Das Brett liegt genau in der Bildmitte (gleich viel Tisch darüber und darunter, links und rechts) und füllt
    /// <see cref="BrettAnteil"/> der Bildhöhe. In einem schmalen Bild geht die Kamera so weit zurück, dass Becher und Kerze ganz zu sehen sind.
    /// </summary>
    /// <returns>Abstand der Kamera vom Blickpunkt und dessen Lage in der Tiefe (X und Y sind 0).</returns>
    public static (float Abstand, float Tiefe) RuhigerBlick(float verhaeltnis)
    {
        var (abstand, tiefe) = (7f, 0f);
        for (var i = 0; i < 40; i++)
        {
            var blick = new Vector3(0, 0, tiefe);
            var hoehen = Brettecken().Select(e => ImBild(e, blick, abstand, Neigung, verhaeltnis).Y).ToList();
            var (oben, unten) = (hoehen.Max(), hoehen.Min());
            var rand = Randpunkte().Select(p => ImBild(p, blick, abstand, Neigung, verhaeltnis)).Max(p => MathF.Max(MathF.Abs(p.X), MathF.Abs(p.Y)));
            tiefe -= (oben + unten) / 2 * abstand * MathF.Tan(Bildwinkel * MathF.PI / 360) / MathF.Sin(Neigung * MathF.PI / 180);
            abstand *= MathF.Max((oben - unten) / 2 / BrettAnteil, rand / RandAnteil);
        }
        return (abstand, tiefe);
    }

    /// <summary>Wie die Kerze in einem Augenblick brennt: Helligkeit und Höhe um 1; X und Z: so weit steht die Spitze der Flamme neben dem Docht (Bühneneinheiten).</summary>
    public readonly record struct Flammenstand(float Helle, float Hoehe, float X, float Z);

    /// <summary>
    /// Das Flackern der Kerze nach <paramref name="zeit"/> Sekunden. Sie atmet langsam, und alle paar Sekunden neigt ein leichter Luftzug die Flamme zur Seite; dann wird sie
    /// niedriger und dunkler und richtet sich wieder auf. Ruhig, ohne Sprünge (Nutzer, WU-21; Test). Flamme, Licht, Schatten und Wachs folgen alle diesem einen Stand.
    /// </summary>
    public static Flammenstand Flamme(double zeit)
    {
        // Drei langsame Wellen, deren Takte nie zusammenfallen
        float Welle(double tempo, double versatz)
        {
            var t = zeit * tempo + versatz;
            return (float)(0.5 * Math.Sin(t * 1.7) + 0.3 * Math.Sin(t * 3.9 + 1.1) + 0.2 * Math.Sin(t * 8.3 + 2.3));
        }
        var nummer = Math.Floor(zeit / Luftzugabstand);
        float Streu(double a) { var x = Math.Sin(nummer * 12.9898 + a) * 43758.5453; return (float)(x - Math.Floor(x)); }
        var seit = (float)(zeit - nummer * Luftzugabstand) - 0.5f - Streu(0.3) * (Luftzugabstand - 4.5f);
        var zug = seit <= 0 ? 0 : seit / 0.8f * MathF.Exp(1 - seit / 0.8f); // steigt in 0,8 s an, klingt in gut zwei Sekunden ab
        zug *= zug * (0.5f + 0.5f * Streu(1.7));
        var (seite, tiefe) = MathF.SinCos(Streu(2.9) * 2 * MathF.PI);
        return new(1 + 0.05f * Welle(1.15, 2.6) - 0.08f * zug, 1 + 0.06f * Welle(0.8, 5.2) - 0.12f * zug, 0.035f * Welle(1, 0) + 0.11f * seite * zug, 0.03f * Welle(0.93, 4) + 0.11f * tiefe * zug);
    }

    private const float Luftzugabstand = 7f;

    /// <summary>Wie weit die Kerze nach dem Anzünden ist: Helligkeit und Höhe der Flamme (1: sie brennt ganz) und wie weit ihr Licht schon über den Tisch reicht (0 bis 1).</summary>
    public readonly record struct Zuendstand(float Helle, float Hoehe, float Weite);

    /// <summary>So lange liegt der Tisch nach dem Laden im Dunkeln, so lange braucht die Kerze danach, bis sie ganz brennt (Nutzer, WU-24: zusammen 2 bis 3 Sekunden).</summary>
    public const float Dunkelzeit = 0.6f, Anzuendzeit = 2f;

    /// <summary>
    /// Die Kerze geht an, <paramref name="seit"/> Sekunden nach dem Zünden (davor: dunkel). Der Docht flammt auf, die Flamme wird noch einmal klein, bis der Talg schmilzt, und
    /// wächst dann zu voller Größe; dabei breitet sich das Licht von der Kerze her über den Tisch aus. Ohne Sprünge (Test).
    /// </summary>
    public static Zuendstand Anzuenden(float seit) => new(
        Kurve(seit, (0, 0), (0.35f, 0.4f), (0.75f, 0.24f), (Anzuendzeit, 1)),
        Kurve(seit, (0, 0), (0.35f, 0.62f), (0.75f, 0.42f), (Anzuendzeit, 1)),
        Kurve(seit, (0, 0), (Anzuendzeit, 1)));

    /// <summary>Weich durch die Stützpunkte: an jedem hält die Kurve kurz inne, davor und dahinter bleibt sie stehen.</summary>
    private static float Kurve(float t, params (float T, float W)[] punkte)
    {
        if (t <= punkte[0].T) return punkte[0].W;
        for (var i = 1; i < punkte.Length; i++)
            if (t < punkte[i].T)
            {
                var k = (t - punkte[i - 1].T) / (punkte[i].T - punkte[i - 1].T);
                return punkte[i - 1].W + (punkte[i].W - punkte[i - 1].W) * k * k * (3 - 2 * k);
            }
        return punkte[^1].W;
    }

    /// <summary>Nach „Weiter“ (Nutzer, WU-25): So lange dauert die Fahrt auf den Stadtplan, so lange schiebt sich davon das Brett nach hinten, so weit und mit so viel Drehung.</summary>
    public const float Planfahrt = 3f, Schubzeit = 1.4f, Schubweg = 3.9f, SchubdrehungGrad = -5f;

    /// <summary>Der Blick am Ende der Fahrt: nah und fast senkrecht über dem Plan.</summary>
    public const float PlanAbstand = 2.3f, PlanNeigung = 80f;

    /// <summary>Wie weit das Brett (0 bis 1) und die Kamera (0 bis 1) auf der Fahrt nach <paramref name="zeit"/> Sekunden sind. Beide fahren sanft an und ab.</summary>
    public static (float Brett, float Kamera) Fahrtstand(float zeit) => (Kurve(zeit, (0, 0), (Schubzeit, 1)), Kurve(zeit, (0.1f, 0), (Planfahrt, 1)));

    /// <summary>
    /// Wie weit die Kamera mindestens vom Blickpunkt weg sein muss, damit alle Punkte im Bild liegen. Punkte in Achsen der Kamera, vom Blickpunkt aus (Z zur Kamera hin);
    /// <paramref name="halbBreit"/> und <paramref name="halbHoch"/>: Tangens des halben Bildwinkels; <paramref name="anteil"/>: bis zu welchem Teil des halben Bildes (1 = Bildrand).
    /// </summary>
    public static float AbstandFuer(IEnumerable<Vector3> punkte, float halbBreit, float halbHoch, float anteil) =>
        punkte.Max(p => p.Z + MathF.Max(MathF.Abs(p.X) / (halbBreit * anteil), MathF.Abs(p.Y) / (halbHoch * anteil)));
}
