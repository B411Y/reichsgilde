namespace Reichsgilde;

/// <summary>
/// Überfallbild (W-3 Paket 9, Nutzer 21.12.2026: „leere Einfahrt aus dem Umland, kein Kampf, Ladung stadtauswärts … sichtbar“; Nachtrag 21.12.2026:
/// „Überfälle werden nicht direkt an den Tormauern gemacht … sondern eher weiter draußen im Umland“).
/// Der Kern würfelt den Überfall auf der Fahrt Markt → Umland schon bei der Abfahrt am Markt und leert die Ladung sofort. Das Bild hält dann die
/// zuletzt gezeigte Ladung (samt Plane und Geleit), bis der Karren draußen an der Überfallstelle ist (<see cref="UeberfallMeter"/>): ein gutes Stück
/// draußen auf dem Weg, außer Sicht- und Bogenschussweite der Torwache, spätestens kurz vor dem Hof. Stadteinwärts fällt der Wurf am Hof im Umland:
/// dort gibt es nichts zu halten, der Karren kommt leer an.
/// Nur Bild, ohne Godot: keine Ware wird erfunden (gehalten wird nur, was schon zu sehen war), Kern und Zufall bleiben unberührt.
/// </summary>
public static class Raubbild
{
    /// <summary>
    /// So weit (Spielmeter Luftlinie) liegt die Überfallstelle mindestens von der nächsten Stadtmauer: etwa eine Bogenschussweite (Langbogen rund 229 m)
    /// im Maßstab der Karten (Köln rund 1 : 9,65), außer Sicht- und Schussweite der Torwache (Recherche Astra 21.12.2026, `n4/begleitschutz/ueberfallort`).
    /// </summary>
    public const float MauerAbstand = 25f;

    /// <summary>Auf offener Straße liegt die Stelle bei etwa diesem Anteil des Weges vom Tor zum Hof.</summary>
    public const float AnteilDesAussenwegs = 2f / 3f;

    /// <summary>So weit (Meter Weg) vor dem Hofhalt liegt die Stelle spätestens.</summary>
    public const float VorDemHof = 5f;

    /// <summary>
    /// Die Überfallstelle als Meter vom Hof aus (so zählt die Darstellung den Weg: 0 = Hof). <paramref name="torMeter"/>: wo der Weg die Mauer
    /// schneidet (Meter vom Hof); null = keine Mauer auf dem Weg, dann gibt es keine Stelle (es gilt der Kern). <paramref name="mauerAbstandBei"/>:
    /// Luftlinie von der Stelle (Meter vom Hof) zur nächsten Mauer. Erst bei zwei Dritteln des Außenwegs, dann weiter hinaus, bis die Mauer
    /// mindestens <see cref="MauerAbstand"/> entfernt ist; spätestens <see cref="VorDemHof"/> vor dem Hof.
    /// </summary>
    public static float? UeberfallMeter(float? torMeter, Func<float, float> mauerAbstandBei)
    {
        if (torMeter is not { } tor || tor <= 0) return null;
        var spaetestens = Math.Min(VorDemHof, tor / 2);
        for (var m = MathF.Round(tor * (1 - AnteilDesAussenwegs)); m > spaetestens; m -= 1f)
            if (mauerAbstandBei(m) >= MauerAbstand) return m;
        return spaetestens;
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
