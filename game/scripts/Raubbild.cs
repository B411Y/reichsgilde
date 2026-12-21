namespace Reichsgilde;

/// <summary>
/// Überfallbild (W-3 Paket 9, Nutzer 21.12.2026: „leere Einfahrt aus dem Umland, kein Kampf, Ladung stadtauswärts bis hinter das Tor sichtbar“).
/// Der Kern würfelt den Überfall auf der Fahrt Markt → Umland schon bei der Abfahrt am Markt und leert die Ladung sofort. Das Bild hält dann die
/// zuletzt gezeigte Ladung (samt Plane und Geleit), bis der Karren die Mauer hinter sich hat; erst draußen, wo der Überfall geschieht, ist er leer.
/// Stadteinwärts fällt der Wurf am Hof im Umland: dort gibt es nichts zu halten, der Karren kommt leer an.
/// Nur Bild, ohne Godot: keine Ware wird erfunden (gehalten wird nur, was schon zu sehen war), Kern und Zufall bleiben unberührt.
/// </summary>
public static class Raubbild
{
    /// <summary>
    /// Wie viele Ladungssorten das Bild zeigt, und was es weiter hält (0 = nichts gehalten, es gilt der Kern).
    /// </summary>
    /// <param name="gehalten">Bisher gehaltene Sorten (0 = keine).</param>
    /// <param name="gezeigt">Im letzten Bild gezeigte Sorten (-1 = noch nie gezeigt, z. B. neu gebaut oder Spielstand geladen).</param>
    /// <param name="kern">Sorten, die der Kern jetzt geladen hat.</param>
    /// <param name="raubGemeldet">Der Kern hat gerade einen gelungenen Überfall auf diesen Karren eingetragen.</param>
    /// <param name="stadtauswaerts">Der Karren fährt vom Markt zu seinem Betrieb im Umland (gewohnter Weg, keine Sonderfahrt).</param>
    /// <param name="inDerStadt">Der Karren steht noch innerhalb der Mauer (ohne Mauer: false, dann gilt der Kern).</param>
    /// <param name="neu">Das Bild wurde gerade neu gesetzt (neu gebaut, aus einer Sonderfahrt zurück).</param>
    public static (int Zeigen, int Halten) Schritt(int gehalten, int gezeigt, int kern, bool raubGemeldet, bool stadtauswaerts, bool inDerStadt, bool neu)
    {
        var bleibt = !neu && kern == 0 && stadtauswaerts && inDerStadt;
        if (gehalten > 0) return bleibt ? (gehalten, gehalten) : (kern, 0);
        if (bleibt && raubGemeldet && gezeigt > 0) return (gezeigt, gezeigt);
        return (kern, 0);
    }
}
