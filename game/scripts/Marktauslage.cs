namespace Reichsgilde;

/// <summary>
/// Welche Ware auf welchem Marktstand liegt (ohne Godot, <c>MarktauslageTests</c>). Nur Darstellung: Handel und Preise kennen keine Stände.
/// </summary>
public static class Marktauslage
{
    /// <summary>
    /// Belegt die Stände eines Platzes neu; <paramref name="staende"/> in der Reihenfolge der Anker, null = leer. Zuerst die Waren, die Häuser verkauft
    /// haben, dann die Grundversorgung, beide nach Wert (bei gleichem Wert nach dem Namen). Ein Stand behält seine Auslage, solange es sie gibt; eine
    /// verkaufte Ware verdrängt bei Bedarf die kleinste Grundversorgung. Nur mit <paramref name="zweitstaende"/> (Ringplatz, zwölf Stände) liegen die
    /// reichlichsten Waren auf einem zweiten Stand.
    /// </summary>
    public static string?[] Verteilen(IReadOnlyList<string?> staende, IReadOnlyDictionary<string, double> verkauft, IReadOnlyDictionary<string, double> versorgung, bool zweitstaende)
    {
        var neu = staende.Select(s => s is not null && (verkauft.ContainsKey(s) || versorgung.ContainsKey(s)) ? s : null).ToArray();
        // Verkaufte Ware zuerst: freier Stand, sonst der mit der kleinsten Grundversorgung (nicht der eines anderen Verkaufs)
        foreach (var ware in NachWert(verkauft))
        {
            if (neu.Contains(ware)) continue;
            var platz = Array.IndexOf(neu, null);
            if (platz < 0)
                platz = Enumerable.Range(0, neu.Length).Where(i => !verkauft.ContainsKey(neu[i]!))
                                  .OrderBy(i => neu.Count(s => s == neu[i]) > 1 ? 0 : 1) // zuerst eine Ware, die noch auf einem zweiten Stand liegt
                                  .ThenBy(i => versorgung.GetValueOrDefault(neu[i]!)).DefaultIfEmpty(-1).First();
            if (platz < 0) break;
            neu[platz] = ware;
        }
        // Die übrigen Stände füllt die Grundversorgung, die größte zuerst; am Ringplatz danach noch einmal für den zweiten Stand
        for (var runde = 1; runde <= (zweitstaende ? 2 : 1); runde++)
            foreach (var ware in NachWert(versorgung))
            {
                if (neu.Count(s => s == ware) >= runde) continue;
                var frei = Array.IndexOf(neu, null);
                if (frei < 0) return neu;
                neu[frei] = ware;
            }
        return neu;
    }

    private static IEnumerable<string> NachWert(IReadOnlyDictionary<string, double> waren) =>
        waren.OrderByDescending(x => x.Value).ThenBy(x => x.Key, StringComparer.Ordinal).Select(x => x.Key);
}
