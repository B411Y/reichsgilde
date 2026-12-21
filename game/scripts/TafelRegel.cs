namespace Reichsgilde;

/// <summary>Wann eine Betriebstafel offen bleibt (ohne Godot, getestet in <c>TafelRegelTests</c>).</summary>
public static class TafelRegel
{
    /// <summary>
    /// Offen, solange es den Betrieb gibt. Innenraum-Tafeln nur für Betriebe in der Stadt; Karren-Tafeln (Transport, Laden, Karren)
    /// auch für Umlandbetriebe, deren Karren ebenso fahren.
    /// </summary>
    public static bool BleibtOffen(bool karrenTafel, bool inDerStadt, bool gibtEs) => gibtEs && (karrenTafel || inDerStadt);
}
