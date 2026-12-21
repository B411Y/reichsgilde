namespace Reichsgilde;

/// <summary>
/// Überfallbild (W-3 Paket 9, Nutzer 21.12.2026: „leere Einfahrt aus dem Umland, kein Kampf, Ladung stadtauswärts … sichtbar“; Nachtrag 21.12.2026:
/// „Überfälle werden nicht direkt an den Tormauern gemacht … sondern eher weiter draußen im Umland“).
/// Der Kern würfelt den Überfall auf der Fahrt Markt → Umland schon bei der Abfahrt am Markt und leert die Ladung sofort. Das Bild hält dann die
/// zuletzt gezeigte Ladung (samt Plane und Geleit), bis der Karren draußen an der Überfallstelle ist (<see cref="UeberfallMeter"/>): ein gutes Stück
/// hinter dem Tor, außer Sicht- und Bogenschussweite der Torwache, spätestens kurz vor dem Hof. Stadteinwärts fällt der Wurf am Hof im Umland:
/// dort gibt es nichts zu halten, der Karren kommt leer an.
/// Nur Bild, ohne Godot: keine Ware wird erfunden (gehalten wird nur, was schon zu sehen war), Kern und Zufall bleiben unberührt.
/// </summary>
public static class Raubbild
{
    /// <summary>So weit (Meter auf dem Weg) hinter dem Tor liegt die Überfallstelle mindestens; der Rest der Recherche steht in der Bereichsdatei.</summary>
    public const float AbstandZumTor = 120f;

    /// <summary>So weit (Meter) vor dem Hof liegt die Überfallstelle spätestens – auf kurzen Umlandwegen kommt der Karren sonst schon beladen an.</summary>
    public const float VorDemHof = 25f;

    /// <summary>
    /// Die Überfallstelle als Meter vom Hof aus (so zählt die Darstellung den Weg: 0 = Hof). <paramref name="torMeter"/>: wo der Weg die Mauer
    /// schneidet (Meter vom Hof); null = keine Mauer auf dem Weg, dann gibt es keine Stelle (es gilt der Kern).
    /// </summary>
    public static float? UeberfallMeter(float? torMeter, float abstand = AbstandZumTor, float vorDemHof = VorDemHof)
    {
        if (torMeter is not { } tor || tor <= 0) return null;
        var stelle = tor - abstand;
        var spaetestens = Math.Min(vorDemHof, tor / 2); // sehr kurze Wege: auf halber Strecke zwischen Tor und Hof
        return Math.Max(stelle, spaetestens);
    }

    /// <summary>
    /// Wie viele Ladungssorten das Bild zeigt, und was es weiter hält (0 = nichts gehalten, es gilt der Kern).
    /// </summary>
    /// <param name="gehalten">Bisher gehaltene Sorten (0 = keine).</param>
    /// <param name="gezeigt">Im letzten Bild gezeigte Sorten (-1 = noch nie gezeigt, z. B. neu gebaut oder Spielstand geladen).</param>
    /// <param name="kern">Sorten, die der Kern jetzt geladen hat.</param>
    /// <param name="raubGemeldet">Der Kern hat gerade einen gelungenen Überfall auf diesen Karren eingetragen.</param>
    /// <param name="stadtauswaerts">Der Karren fährt vom Markt zu seinem Betrieb im Umland (gewohnter Weg, keine Sonderfahrt).</param>
    /// <param name="vorDerStelle">Der Karren hat die Überfallstelle noch nicht erreicht (ohne Mauer bzw. Stelle: false, dann gilt der Kern).</param>
    /// <param name="neu">Das Bild wurde gerade neu gesetzt (neu gebaut, aus einer Sonderfahrt zurück).</param>
    public static (int Zeigen, int Halten) Schritt(int gehalten, int gezeigt, int kern, bool raubGemeldet, bool stadtauswaerts, bool vorDerStelle, bool neu)
    {
        var bleibt = !neu && kern == 0 && stadtauswaerts && vorDerStelle;
        if (gehalten > 0) return bleibt ? (gehalten, gehalten) : (kern, 0);
        if (bleibt && raubGemeldet && gezeigt > 0) return (gezeigt, gezeigt);
        return (kern, 0);
    }
}
