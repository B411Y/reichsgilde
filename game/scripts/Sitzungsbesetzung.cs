using Reichsgilde.Core.Politik;
using Reichsgilde.Core.Wirtschaft;

namespace Reichsgilde;

/// <summary>Wer in der sichtbaren Ratssitzung auf dem Stuhl eines Amtes sitzt (Stadtansicht.Ratssitzung.cs). Ohne Godot, damit ein Test es mitübersetzen kann.</summary>
public static class Sitzungsbesetzung
{
    /// <summary>
    /// Wer zu diesem Punkt auf dem Stuhl eines Amtes sitzt (Name null: niemand): nach der Auszählung einer Wahl der Gewählte, sonst wer dort abstimmt, bei einer Wahl der bisherige
    /// Inhaber unter den Kandidaten, sonst der heutige Inhaber. So stimmt auch die Wiederholung einer älteren Sitzung, in der andere auf den Stühlen saßen.
    /// </summary>
    public static (string? Name, Konto? Haus) Besetzung(Amt amt, Sitzungspunkt? punkt, bool ausgezaehlt)
    {
        var gewaehlt = punkt?.Amt == amt ? punkt.Ergebnis?.Gewaehlt : null;
        if (ausgezaehlt && gewaehlt is not null)
            return (gewaehlt, punkt!.Ergebnis!.Zaehlung.FirstOrDefault(z => z.Kandidat == gewaehlt)?.Haus);
        if (punkt?.Stimmen.FirstOrDefault(x => x.Sitz == amt) is { } stimme) return (stimme.Name, stimme.Haus);
        if (punkt?.Amt == amt && punkt.Kandidaten.FirstOrDefault(k => k.IstAmtsinhaber) is { } bisher) return (bisher.Name, bisher.Haus);
        if (gewaehlt is not null && amt.Inhaber == gewaehlt) return (null, null); // vor der Auszählung, ohne bisherigen Inhaber unter den Kandidaten: der Stuhl bleibt leer
        return amt.IstBesetzt ? (amt.Inhaber, amt.Konto) : (null, null);
    }
}
