using Reichsgilde.Core.Zeit;
namespace Reichsgilde.Core.Wirtschaft;

/// <summary>
/// Das Jahr, dessen Löhne gerade offen sind (Nutzer 22.12.2026: der Lohn zählt ab der Einstellung) – eine Rechnung für Arbeiter, Wächter und
/// Hauswächter. „ab“ ist die Spielminute der Einstellung in diesem Jahr; null heißt seit Jahresbeginn (auch in älteren Spielständen).
/// </summary>
/// <param name="Jetzt">Die Uhr in Spielminuten.</param>
/// <param name="AltesOffen">Zum Jahreswechsel: Die Uhr steht schon auf dem neuen Jahr, aber die Löhne des alten sind noch nicht gezahlt.</param>
internal readonly record struct Lohnjahr(long Jetzt, bool AltesOffen)
{
    /// <summary>Die erste Minute des Jahres, dessen Löhne offen sind.</summary>
    private long Beginn => Jetzt - Jetzt % Spielzeit.MinutenProTag - (AltesOffen ? Spielzeit.MinutenProTag : 0);

    /// <summary>Lohnbeginn für jemanden, der jetzt anfängt: diese Minute, zum Jahresbeginn null (das ganze Jahr).</summary>
    public long? AbJetzt => Jetzt > Beginn ? Jetzt : null;

    /// <summary>Anteil des Jahreslohns von der Einstellung bis jetzt (Entlassen, Kündigung, Betriebsverkauf).</summary>
    public double BisHeute(long? ab) => Anteil(ab, Jetzt);

    /// <summary>Anteil des Jahreslohns von der Einstellung bis zum Jahresende (1 = das ganze Jahr).</summary>
    public double BisJahresende(long? ab) => Anteil(ab, Beginn + Spielzeit.MinutenProTag);

    private double Anteil(long? ab, long bis) => (bis - Math.Max(ab ?? long.MinValue, Beginn)) / (double)Spielzeit.MinutenProTag;
}
