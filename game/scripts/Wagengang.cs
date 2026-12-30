namespace Reichsgilde;

/// <summary>
/// Wie der Verkäufer morgens in seinen Verkaufswagen kommt und abends wieder heraus (MK-16 A, Nutzer 28.12.2026), ohne Godot: Er geht neben dem Wagen bis an die Leiter, blendet
/// dort aus und auf seinem Platz im Wagen ein; erst danach öffnen sich die Klappen. Abends läuft dieselbe Folge rückwärts, zuerst schließen die Klappen.
/// </summary>
internal static class Wagengang
{
    /// <summary>Dauer einer Blende und des Wegs an die Leiter (Sekunden bei Tempo 1).</summary>
    internal const float Blende = 0.6f, Weg = Laenge / Gehtempo.Gehen;
    /// <summary>Der Weg neben dem Wagen bis vor die Leiter (Meter).</summary>
    internal const float Laenge = 2.4f;
    /// <summary>Die ganze Folge; am Ende steht der Verkäufer im Wagen, und die Klappen öffnen sich.</summary>
    internal const float Dauer = 3 * Blende + Weg;

    /// <summary>Schreibt den Stand der Folge fort: hinein bis <see cref="Dauer"/>, heraus bis 0.</summary>
    internal static float Weiter(float stand, bool hinein, double sekunden) =>
        Math.Clamp(stand + (hinein ? 1 : -1) * (float)sekunden, 0f, Dauer);

    /// <summary>
    /// Was gerade zu sehen ist: Deckkraft (0 bis 1), ob er im Wagen steht, wie weit er vor der Leiter noch weg ist (Meter), ob er geht und ob die Klappen offen sind.
    /// </summary>
    internal static (float Deckkraft, bool Innen, float VorLeiter, bool Geht, bool Offen) Bei(float stand) => stand switch
    {
        <= 0 => (0, false, Laenge, false, false),
        < Blende => (stand / Blende, false, Laenge, false, false),
        < Blende + Weg => (1, false, Laenge * (1 - (stand - Blende) / Weg), true, false),
        < 2 * Blende + Weg => (1 - (stand - Blende - Weg) / Blende, false, 0, false, false),
        < Dauer => ((stand - 2 * Blende - Weg) / Blende, true, 0, false, false),
        _ => (1, true, 0, false, true),
    };
}
