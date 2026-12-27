using System.Collections.Generic;

namespace Reichsgilde;

/// <summary>Ergebnis einer Rechnung in Schritten (Aufzählung der Schrittnamen). Steht erst nach dem letzten Schritt fest.</summary>
internal sealed class Ergebnis<T>
{
    internal T Wert = default!;
}

internal static class Schrittfolge
{
    /// <summary>Alle Schritte in einem Zug, für jeden, der das Ergebnis sofort braucht (Editor, Räume, Porträt).</summary>
    internal static void Durchlaufen(this IEnumerable<string> schritte)
    {
        foreach (var _ in schritte) { }
    }
}

/// <summary>
/// Einmal gerechnete Teile, die sich alle Figuren teilen. Hinein kommt nur Fertiges. Braucht jemand ein Teil sofort, während es anderswo noch in
/// Schritten entsteht, rechnet er es für sich in einem Zug; wer zuerst fertig ist, legt ab, der andere übernimmt dessen Stück. Ohne Godot (KleiderAblageTests.cs).
/// </summary>
internal sealed class Einmalvorrat<TSchluessel, TWert> where TSchluessel : notnull
{
    private readonly Dictionary<TSchluessel, TWert> _teile = new();

    internal bool Da(TSchluessel schluessel, out TWert wert) => _teile.TryGetValue(schluessel, out wert!);
    internal TWert Ablegen(TSchluessel schluessel, TWert wert) => _teile.TryAdd(schluessel, wert) ? wert : _teile[schluessel];
    internal void Leeren() => _teile.Clear();
}
