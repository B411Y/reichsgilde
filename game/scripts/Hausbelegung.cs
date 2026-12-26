using Reichsgilde.Core;
using Reichsgilde.Core.Buerger;

namespace Reichsgilde;

/// <summary>
/// Wer ist gerade in welchem Haus? Ein Durchlauf über die Einwohner für alle Häuser zusammen, statt <c>Einwohnerschaft.ImHaus</c> je Haus (das jedes Mal alle
/// Einwohner prüft). Gemerkt werden je Haus nur die ersten zwei, in der Reihenfolge der Einwohner – mehr zeigen die Fenster nicht
/// (Stadtansicht.Fenstersilhouetten.cs). Liest den Kern nur; ohne Godot, damit ein Test es prüfen kann (HausbelegungTests.cs).
/// </summary>
public static class Hausbelegung
{
    /// <param name="einwohner">Alle Einwohner.</param>
    /// <param name="jetzt">Die Spielminute (<c>Spielzeit.VergangeneMinuten</c>), nicht die Uhrzeit.</param>
    /// <param name="belegung">Wird geleert und gefüllt; Häuser ohne jemanden fehlen.</param>
    public static void ErsteZwei(IReadOnlyList<Einwohner> einwohner, long jetzt, Dictionary<int, (Einwohner Erster, Einwohner? Zweiter)> belegung)
    {
        belegung.Clear();
        foreach (var e in einwohner)
        {
            if (e.Wo(jetzt) is not { Ort: Stadtort.Heim } a) continue;
            if (!belegung.TryGetValue(a.Haus, out var da)) belegung[a.Haus] = (e, null);
            else if (da.Zweiter is null) belegung[a.Haus] = (da.Erster, e);
        }
    }
}
